using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using SNSRModLoader;
#if MOD_ENTRY
using ModPlugin = ItsFrosti.SpeedrunningMod.Loader;
#else
using ModPlugin = ItsFrosti.SpeedrunningMod.Plugin;
using HarmonyLib;
using UnityEngine;
using ItsFrosti.SpeedrunningMod.Seeds;
using ItsFrosti.SpeedrunningMod.RunTracking;
#if MODERN
using ItsFrosti.SpeedrunningMod.Seeds.October2025;
#else
using ItsFrosti.SpeedrunningMod.Seeds.Ruleset8;
using ItsFrosti.SpeedrunningMod.Ui;
#endif
#endif

[assembly: AssemblyTitle(ModPlugin.PluginName)]
[assembly: AssemblyProduct(ModPlugin.PluginName)]
[assembly: AssemblyVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyFileVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyInformationalVersion(ModPlugin.PluginVersion)]
[assembly: AssemblyDescription("BetterRNG and Race Mod for Subnautica using SNSRModLoader | September 2018 and October 2025.")]
[assembly: AssemblyCopyright("Copyright © 2026 ItsFrosti")]
[assembly: ComVisible(false)]

namespace ItsFrosti.SpeedrunningMod
{
    // Only the outer assembly advertises a plugin to SNSRModLoader.
#if MOD_ENTRY
    [SNSRModLoader(PluginId, PluginName, PluginVersion,
        AutomaticUpdate = Loader.AutomaticUpdateEnabled,
        UpdateRepository = Loader.UpdateRepository,
        UpdateManifestUrl = Loader.UpdateManifestUrl)]
    [TargetVersions(GameVersion.September2018, GameVersion.October2025)]
    [Conflicts("ItsFrosti.SpeedrunRandomizer", "Speedrun Randomizer")]
    [Conflicts("ItsFrosti.SeededMod", "Seeded Mod")]
    public sealed class Loader : SNSRModLoader.Plugin
#else
    public sealed class Plugin : SNSRModLoader.Plugin
#endif
    {
        public const string PluginId = "ItsFrosti.SpeedrunningMod";
        public const string PluginName = "BetterRNG, Practice & Race";
        public const bool AutomaticUpdateEnabled = true;
        public const string UpdateRepository = "ItsFrostyYo/SubnauticaSpeedrunningMod";
        public const string UpdateManifestUrl = "https://raw.githubusercontent.com/" + UpdateRepository + "/main/dist/mod-update.xml";
        public const string PluginVersion = "1.7.1";

#if MOD_ENTRY
        // Load only the runtime built against the active game's Unity libraries.
        private SNSRModLoader.Plugin runtime;
        public override void Load(PluginContext context)
        {
            if (context.GameVersion != GameVersion.September2018 && context.GameVersion != GameVersion.October2025)
                throw new NotSupportedException("Unsupported game version.");
            string name = context.GameVersion.ToString();
            using (var stream = typeof(Loader).Assembly.GetManifestResourceStream(name + ".dll"))
            using (var reader = new BinaryReader(stream))
            {
                var assembly = Assembly.Load(reader.ReadBytes(checked((int)stream.Length)));
                var entry = assembly.GetType("ItsFrosti.SpeedrunningMod.Plugin", true);
                runtime = (SNSRModLoader.Plugin)Activator.CreateInstance(entry);
            }
            try { runtime.Load(context); }
            catch { Unload(); throw; }
        }
        public override void Unload()
        {
            var current = runtime;
            runtime = null;
            if (current != null) current.Unload();
        }
#elif MODERN
        // October 2025
        private GameObject host;
        internal static bool IsShuttingDown { get; private set; }
        internal static HarmonyLib.Harmony Harmony { get { return OctoberSession.Context.Harmony; } }
        internal static PluginLogger Logger { get { return OctoberSession.Context.Logger; } }
        public override void Load(PluginContext context)
        {
            OctoberSession.Context = context;
            IsShuttingDown = false;
            OctoberSession.LoadPool();
            WorldPatches.Install();
            ModBetterRngRuntimeHost.Install(context.Harmony);
            ModFishSchoolHookRuntime.EnsureInstalled();
            context.Harmony.PatchAll(typeof(Plugin).Assembly);
            host = new GameObject("October Singleplayer Race");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<SceneCleanerPreserve>();
            host.AddComponent<SingleplayerRunRuntimeHost>();
            PrecursorTeleporter.TeleportEventStart += SingleplayerRunRuntimeHost.BeginPortal;
            PrecursorTeleporter.TeleportEventEnd += SingleplayerRunRuntimeHost.EndPortal;
            context.Logger.Info("October Race v1 loaded. Offline singleplayer only.");
        }
        public override void Unload()
        {
            IsShuttingDown = true;
            PrecursorTeleporter.TeleportEventStart -= SingleplayerRunRuntimeHost.BeginPortal;
            PrecursorTeleporter.TeleportEventEnd -= SingleplayerRunRuntimeHost.EndPortal;
            OctoberSession.Context.Harmony.UnpatchSelf();
            if (host) UnityEngine.Object.DestroyImmediate(host);
            Menu.Clear();
            OctoberSession.Reset();
            WorldPatches.Clear();
        }
#else
        // September 2018
        internal static PluginLogger Logger { get; private set; }
        internal static Harmony Harmony { get; private set; }
        internal static ModServerApiClient Server { get; private set; }
        private GameObject host;
        private static Plugin activePlugin;
        internal static bool IsShuttingDown { get; private set; }
        internal static void Shutdown() { if (activePlugin != null) activePlugin.Unload(); }

        public override void Load(PluginContext context)
        {
            Logger = context.Logger;
            activePlugin = this;
            IsShuttingDown = false;
            NativeHttp.Initialize();
            Harmony = context.Harmony;
            RaceService.Initialize(context);
            Practice.PracticeSettings.Initialize(context);
            KeyboardMenuBindings.Initialize(context);
            RaceAccount.Initialize(context);
            Server = new ModServerApiClient(RaceService.ApiUrl);
            host = new GameObject(PluginId);
            UnityEngine.Object.DontDestroyOnLoad(host);
            // SceneCleaner removes even DontDestroyOnLoad roots on return to menu.
            host.AddComponent<SceneCleanerPreserve>();
            host.AddComponent<PluginRuntime>();
            ModSeedRuntimeHost.Install(context);
            SeedPatches.Install();
            ModSeedRuntimeHost.EnsureStartupHooksInstalled();
            ModRankedMatchmakingRuntimeHost.Install(context);
            ModPrivateRaceRoomRuntimeHost.Install(context);
            SingleplayerRunRuntimeHost.Install(context);
            Harmony.PatchAll(typeof(Plugin).Assembly);
            Practice.PracticeRuntime.Install();
            Practice.CustomCommands.Attach(Player.main);
            context.Logger.Info("Subnautica Speedrunning Mod Loaded");
        }

        public override void Unload()
        {
            if (IsShuttingDown) return;
            IsShuttingDown = true;
            // Cancel transport before resetting state. Workers are background threads;
            // quitting never waits for HTTP responses or attempts another request.
            Cleanup(NativeHttp.Shutdown);
            Cleanup(FreecamSession.RestoreNormalTime);
            Cleanup(Practice.PracticeRuntime.Unload);
            Cleanup(Practice.CustomCommands.Unload);
            Cleanup(KeyboardMenuNavigation.Reset);
            Cleanup(KeyboardMenuBindings.Unload);
            Cleanup(RaceAccount.Shutdown);
            Cleanup(ModRankedMatchmakingRuntimeHost.Shutdown);
            Cleanup(ModPrivateRaceRoomRuntimeHost.Shutdown);
            Cleanup(ModPrivateRaceCountdownRuntimeHost.Shutdown);
            Cleanup(SingleplayerRunRuntimeHost.Unload);
            Cleanup(Ruleset8RaceSession.Reset);
            Cleanup(ModClientSessionMode.ResetForMainMenu);
            Cleanup(ModOverlayRuntime.Unload);
            Cleanup(MainMenuUI.Unload);
            Cleanup(ModHardcoreQuitRuntime.Unload);
            if (host != null) Cleanup(delegate { UnityEngine.Object.DestroyImmediate(host); });
            host = null;
            activePlugin = null;
        }

        private static void Cleanup(Action action)
        {
            try { action(); }
            catch (Exception ex) { Logger.Warning("Plugin shutdown cleanup failed: " + ex.Message); }
        }

        internal static void LogError(string message, Exception error = null)
        {
            Logger.Error(error == null ? message : message + " " + error);
        }

        internal static void StartGame(GameMode mode)
        {
            var menu = uGUI_MainMenu.main;
            if (menu == null) throw new InvalidOperationException("The main menu is unavailable.");
            menu.OnHome();
            menu.ShowPrimaryOptions(true);
            switch (mode)
            {
                case GameMode.Creative: menu.OnButtonCreative(); break;
                case GameMode.Hardcore: menu.OnButtonHardcore(); break;
                case GameMode.Survival: menu.OnButtonSurvival(); break;
                default: throw new ArgumentOutOfRangeException("mode");
            }
        }
#endif
    }

#if !MOD_ENTRY && !MODERN
    internal sealed class PluginRuntime : MonoBehaviour
    {
        private void OnApplicationQuit() { Plugin.Shutdown(); }
        private void LateUpdate() { if (!Plugin.IsShuttingDown) FreecamSession.LateUpdate(); }

        private void Update()
        {
            if (Plugin.IsShuttingDown) return;
            NativeHttp.Update();
            RaceAccount.Update();
            ModRankedMatchmakingRuntimeHost.Update();
            ModPrivateRaceRoomRuntimeHost.Update();
            Practice.PracticeRuntime.Update();
            SingleplayerRunRuntimeHost.Update();
            MainMenuUI.Update();
        }

    }
#endif
}
