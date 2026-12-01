using System;
using System.IO;
using System.Text;
using System.Threading;
using LitJson;
using SNSRModLoader;
using UnityEngine;
using UnityEngine.UI;

namespace ItsFrosti.SpeedrunningMod
{
    internal static class RaceAccount
    {
        private static readonly object Sync = new object(), RefreshSync = new object();
        private static string path, access = "", refresh = "", playerId = "", displayName = "", steamId = "", status = "Signed out";
        private static long expires;
        private static int busy, epoch;
        private static SettingsFile preferences;
        private static bool autoEnabled, autoAttempted, refreshEditor;
        private static float nextSteamCheck;
        private static Text statusText;
        private static InputField nameEditor;
        private static GameObject signInRow;

        internal static bool Enabled { get { return true; } }
        internal static string PlayerId { get { lock (Sync) return playerId; } }
        internal static string DisplayName { get { lock (Sync) return displayName; } }
        private static string Url(string path) { return RaceService.ApiUrl.TrimEnd('/') + path; }
        private static string Read(JsonData data, string name)
        { return data != null && data.IsObject && data.Keys.Contains(name) && data[name] != null ? data[name].ToString() : ""; }
        private static bool InRaceOrRoom
        { get { return ModPrivateRaceRoomRuntimeHost.IsRoomActive || ModRankedMatchmakingRuntimeHost.IsBusy || !string.IsNullOrEmpty(ModClientSessionMode.RankedMultiplayerMatchId); } }

        internal static void Initialize(PluginContext context)
        {
            // Browser sign-in has been retired; remove its obsolete local session.
            try
            {
                string legacy = context.GetSettingsPath("account-session.dat");
                if (File.Exists(legacy)) File.Delete(legacy);
                if (File.Exists(legacy + ".tmp")) File.Delete(legacy + ".tmp");
            }
            catch (Exception error) { LogFailure("legacy session cleanup", error); }
            path = context.GetSettingsPath("steam-account-session.dat");
            preferences = new SettingsFile(context.GetSettingsPath("account.ini"));
            autoEnabled = preferences.Get("AutoSignInWithSteam", true) && !preferences.Get("SignedOut", false);
            autoAttempted = false;
            nextSteamCheck = 0; status = "Signed out"; refreshEditor = true;
            if (!preferences.Get("SignedOut", false) && File.Exists(path))
            {
                byte[] clear = null;
                try
                {
                    clear = SessionProtection.Unprotect(File.ReadAllBytes(path), Encoding.UTF8.GetBytes(Plugin.PluginId));
                    Apply(JsonMapper.ToObject(Encoding.UTF8.GetString(clear)), false);
                }
                catch { status = "Stored Steam session unavailable. Launch with Steam and sign in again."; }
                finally { if (clear != null) Array.Clear(clear, 0, clear.Length); }
            }
        }

        private static long Expiry(string token)
        {
            try
            {
                string value = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
                value = value.PadRight((value.Length + 3) / 4 * 4, '=');
                long result;
                return long.TryParse(Read(JsonMapper.ToObject(Encoding.UTF8.GetString(Convert.FromBase64String(value))), "exp"), out result) ? result : 0;
            }
            catch { return 0; }
        }

        private static void LogFailure(string action, Exception error)
        {
            var http = error as NativeHttpFailure;
            Plugin.Logger.Warning("Steam account " + action + " failed: " + error.GetType().Name +
                (http == null ? "" : " HTTP " + http.StatusCode) + ". No session data logged.");
        }

        private static string SessionJson()
        {
            var text = new StringBuilder(); var writer = new JsonWriter(text);
            writer.WriteObjectStart();
            writer.WritePropertyName("accessToken"); writer.Write(access);
            writer.WritePropertyName("refreshToken"); writer.Write(refresh);
            writer.WritePropertyName("playerId"); writer.Write(playerId);
            writer.WritePropertyName("displayName"); writer.Write(displayName);
            writer.WritePropertyName("steamId"); writer.Write(steamId);
            writer.WriteObjectEnd(); return text.ToString();
        }

        private static void SaveSession()
        {
            var bytes = SessionProtection.Protect(Encoding.UTF8.GetBytes(SessionJson()), Encoding.UTF8.GetBytes(Plugin.PluginId));
            string temporary = path + ".tmp";
            File.WriteAllBytes(temporary, bytes);
            if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
        }

        private static void Apply(JsonData data, bool save)
        {
            string nextAccess = Read(data, "accessToken"), nextRefresh = Read(data, "refreshToken"), nextPlayer = Read(data, "playerId"), nextSteam = Read(data, "steamId");
            if (nextAccess.Length == 0 || nextRefresh.Length == 0 || nextPlayer.Length == 0 || !SteamIdentity.IsValid(nextSteam))
                throw new InvalidOperationException("Steam sign-in returned an incomplete session.");
            lock (Sync)
            {
                access = nextAccess; refresh = nextRefresh; playerId = nextPlayer; steamId = nextSteam;
                displayName = Read(data, "displayName"); expires = Expiry(access);
                status = "Signed in as " + displayName; refreshEditor = true;
                if (save)
                {
                    try { SaveSession(); }
                    catch (Exception error) { status += " (this game session only)"; LogFailure("persistence", error); }
                }
            }
        }

        internal static string Bearer()
        {
            lock (RefreshSync)
            {
                string savedRefresh, savedSteam; int version;
                lock (Sync)
                {
                    if (refresh.Length == 0) throw new InvalidOperationException("Sign in with Steam in Options > Practice & Race first.");
                    if (expires > (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds + 120) return access;
                    savedRefresh = refresh; savedSteam = steamId; version = epoch;
                }
                var data = JsonMapper.ToObject(NativeHttp.Send(Url("/api/auth/refresh"), "POST", AccountProtocol.StringRequest("refreshToken", savedRefresh)));
                lock (Sync)
                {
                    if (version != epoch) throw new OperationCanceledException("Account changed.");
                    if (Read(data, "steamId") != savedSteam) throw new InvalidOperationException("Steam session account mismatch.");
                    Apply(data, true); return access;
                }
            }
        }

        internal static void SignIn()
        {
            if (InRaceOrRoom) { status = "Leave the race, room or queue before switching accounts."; return; }
            string currentSteam, currentName;
            if (!SteamIdentity.TryRead(out currentSteam, out currentName))
            { status = "Steam account unavailable. Launch the game with Steam open and signed in to link an account."; return; }
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            int version = Interlocked.Increment(ref epoch);
            lock (Sync) { status = "Signing in with Steam..."; }
            string payload = AccountProtocol.SteamRequest(currentSteam, currentName);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var data = JsonMapper.ToObject(NativeHttp.Send(Url("/api/auth/steam"), "POST", payload));
                    lock (Sync)
                    {
                        if (version != epoch) return;
                        if (Read(data, "steamId") != currentSteam) throw new InvalidOperationException("Steam sign-in account mismatch.");
                        Apply(data, true);
                        autoEnabled = true;
                        preferences.Set("AutoSignInWithSteam", true); preferences.Set("SignedOut", false); preferences.Save();
                    }
                    Plugin.Logger.Info("Steam account linked. Session contents are not logged.");
                }
                catch (Exception error)
                {
                    LogFailure("sign-in", error);
                    lock (Sync) if (version == epoch) status = "Steam sign-in could not connect. Please retry.";
                }
                finally { lock (Sync) if (version == epoch) Interlocked.Exchange(ref busy, 0); }
            });
        }

        private static void SignOut()
        {
            if (InRaceOrRoom) { status = "Leave the race, room or queue before signing out."; return; }
            lock (Sync)
            {
                epoch++; access = refresh = playerId = displayName = steamId = ""; expires = 0;
                Interlocked.Exchange(ref busy, 0);
                autoEnabled = false; autoAttempted = true; refreshEditor = true; status = "Signed out";
                try
                {
                    preferences.Set("AutoSignInWithSteam", false); preferences.Set("SignedOut", true); preferences.Save();
                    if (File.Exists(path)) File.Delete(path);
                }
                catch (Exception error) { LogFailure("sign-out persistence", error); }
            }
        }

        private static void SaveName()
        {
            if (InRaceOrRoom) { status = "Leave the race, room or queue before changing your username."; return; }
            if (PlayerId.Length == 0 || nameEditor == null) { status = "Sign in with Steam first."; return; }
            string name = nameEditor.text.Trim();
            if (name.Length == 0 || name.Length > 24) { status = "Username must contain 1–24 characters."; return; }
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            int version = epoch; status = "Saving username...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var data = JsonMapper.ToObject(NativeHttp.Send(Url("/api/account/profile"), "POST", AccountProtocol.StringRequest("displayName", name), Bearer()));
                    lock (Sync)
                    {
                        if (version != epoch) return;
                        if (Read(data, "id") != playerId) throw new InvalidOperationException("Profile account mismatch.");
                        displayName = Read(data, "displayName"); SaveSession();
                        status = "Signed in as " + displayName; refreshEditor = true;
                    }
                }
                catch (Exception error) { LogFailure("username update", error); lock (Sync) if (version == epoch) status = "Could not save username. Please retry."; }
                finally { lock (Sync) if (version == epoch) Interlocked.Exchange(ref busy, 0); }
            });
        }

        internal static void AddOptions(uGUI_OptionsPanel panel, int tab)
        {
            string label = "Account: " + status;
            panel.AddHeading(tab, label);
            foreach (var text in panel.GetComponentsInChildren<Text>(true)) if (text.text == label) statusText = text;
            signInRow = panel.AddItem(tab, panel.buttonPrefab);
            var signInLabel = signInRow.GetComponentInChildren<Text>(true);
            signInLabel.text = "Sign in with Steam";
            foreach (var translation in signInRow.GetComponentsInChildren<TranslationLiveUpdate>(true)) translation.translationKey = "Sign in with Steam";
            signInRow.GetComponentInChildren<Button>(true).onClick.AddListener(SignIn);
            signInRow.SetActive(PlayerId.Length == 0);
            panel.AddButton(tab, "Sign out", SignOut);
            panel.AddHeading(tab, "Mod Username");
            // Convert the prefab before AddItem registers its selectable/navigation.
            var template = UnityEngine.Object.Instantiate(panel.buttonPrefab);
            template.SetActive(false);
            var button = template.GetComponentInChildren<Button>(true);
            var textLabel = button.GetComponentInChildren<Text>(true);
            var background = button.targetGraphic; var colors = button.colors;
            var navigation = button.navigation;
            foreach (var translation in template.GetComponentsInChildren<TranslationLiveUpdate>(true)) translation.enabled = false;
            var fieldRoot = button.gameObject;
            UnityEngine.Object.DestroyImmediate(button);
            var field = fieldRoot.AddComponent<InputField>();
            field.targetGraphic = background; field.colors = colors; field.navigation = navigation;
            field.textComponent = textLabel; field.characterLimit = 24;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Color.white; field.customCaretColor = true;
            textLabel.supportRichText = false; textLabel.raycastTarget = false; textLabel.alignment = TextAnchor.MiddleLeft;
            var row = panel.AddItem(tab, template);
            nameEditor = row.GetComponentInChildren<InputField>(true);
            nameEditor.text = DisplayName; refreshEditor = true;
            row.SetActive(true);
            UnityEngine.Object.Destroy(template);
            panel.AddButton(tab, "Save username", SaveName);
        }

        internal static void Update()
        {
            lock (Sync)
            {
                if (statusText != null) statusText.text = "Account: " + status;
                if (signInRow != null && signInRow.activeSelf != (playerId.Length == 0)) signInRow.SetActive(playerId.Length == 0);
                if (nameEditor != null)
                {
                    nameEditor.interactable = playerId.Length != 0;
                    if (refreshEditor && !nameEditor.isFocused) { nameEditor.text = displayName; refreshEditor = false; }
                }
            }
            if (!autoEnabled || autoAttempted || PlayerId.Length != 0 || Time.realtimeSinceStartup < nextSteamCheck) return;
            nextSteamCheck = Time.realtimeSinceStartup + 2;
            string id, name;
            if (!SteamIdentity.TryRead(out id, out name)) return;
            autoAttempted = true;
            SignIn();
        }

        internal static void Shutdown()
        {
            lock (Sync) { epoch++; access = refresh = playerId = displayName = steamId = ""; }
            statusText = null; nameEditor = null; signInRow = null;
        }
    }
}
