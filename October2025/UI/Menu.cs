using HarmonyLib;
using ItsFrosti.SpeedrunningMod.Seeds.October2025;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

namespace ItsFrosti.SpeedrunningMod
{
    [HarmonyPatch(typeof(uGUI_MainMenu), "Start")]
    internal static class Menu
    {
        static MainMenuRightSide right;
        static MainMenuGroup home, race, modes, betterModes;
        static GameObject primary, better;
        static void Postfix(uGUI_MainMenu __instance)
        {
            if (right == __instance.rightSide && primary) return;
            OctoberSession.Reset();
            right = __instance.rightSide;
            var play = __instance.primaryOptions.transform.Find("PrimaryOptions/MenuButtons/ButtonPlay");
            primary = Object.Instantiate(play.gameObject, play.parent, false);
            primary.name = "ButtonRanked";
            primary.transform.SetSiblingIndex(play.GetSiblingIndex());
            Label(primary.GetComponentInChildren<TMP_Text>(true), "Race");
            Action(primary.GetComponent<Button>(), () => right.OpenGroup("Race"));

            // Keep both NewGame rows out of the native save sorter and refresh cleanup.
            var saved = right.groups.Find(g => g.name == "SavedGames").GetComponent<MainMenuLoadPanel>();
            var row = saved.savedGameArea.transform.Find("NewGame");
            better = Object.Instantiate(row.gameObject, row.parent, false);
            better.name = "NewGame";
            better.transform.SetSiblingIndex(row.GetSiblingIndex() + 1);
            Label(better.GetComponentInChildren<TMP_Text>(true), MenuText.BetterRng);
            Action(better.GetComponentInChildren<Button>(true), () => right.OpenGroup("OctoberBetterRng"));

            modes = ModePanel("OctoberModes", "Singleplayer Race", LaunchMode.FilteredRace, "Race");
            betterModes = ModePanel("OctoberBetterRng", "BetterRNG", LaunchMode.BetterRng, "SavedGames");

            // Native New Game rows, ordered like September's Choose Mode panel.
            race = Panel("Race", "Choose Mode");
            var content = race.transform.Find("Scroll View/Viewport/NewGameOptions");
            foreach (var b in Rows(race))
            {
                b.gameObject.SetActive(false);
                Object.Destroy(b.gameObject);
            }
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 0;
            layout.padding = new RectOffset();
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            string[] labels = { MenuText.Queue, MenuText.Host, MenuText.Join, MenuText.Solo };
            for (int i = 0; i < labels.Length; i++)
            {
                var option = Object.Instantiate(row.gameObject, content, false);
                option.name = "RaceOption" + i;
                var sizing = option.AddComponent<LayoutElement>();
                sizing.preferredHeight = sizing.minHeight = 80;
                var button = option.GetComponentInChildren<Button>(true);
                Label(button.GetComponentInChildren<TMP_Text>(true), labels[i]);
                if (i == 3) Action(button, () => right.OpenGroup("OctoberModes"));
                else Disable(button);
            }

            home = Panel("OctoberUpdate", "Update " + Plugin.PluginVersion);
            home.transform.Find("BackToDevNews").gameObject.SetActive(false);
            var panel = (RectTransform)home.transform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0.5f);
            panel.anchoredPosition = new Vector2(-18f, -34f);
            panel.sizeDelta = new Vector2(420f, 300f);
            panel.localScale = Vector3.one;
            home.transform.Find("Scroll View").gameObject.SetActive(false);
            var header = home.transform.Find("Header").GetComponent<TMP_Text>();
            PlaceText(header, 12f, 32f, 17);
            var text = Object.Instantiate(header, home.transform, false);
            text.name = "UpdateDescription";
            text.text = MenuText.OctoberUpdate;
            PlaceText(text, 54f, 196f, 14);
            right.OpenGroup(home.name);
        }
        static void PlaceText(TMP_Text label, float top, float height, int size)
        {
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(20, -top);
            rect.sizeDelta = new Vector2(-40, height);
            label.fontSize = size;
            label.enableAutoSizing = false;
            label.enableWordWrapping = true;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            label.color = Color.white;
        }
        static MainMenuGroup ModePanel(string name, string title, LaunchMode launch, string back)
        {
            var group = Panel(name, title);
            foreach (var button in Rows(group))
            {
                GameMode mode;
                if (button.name.Contains("Survival")) mode = GameMode.Survival;
                else if (button.name.Contains("Creative")) mode = GameMode.Creative;
                else if (button.name.Contains("Hardcore")) mode = GameMode.Hardcore;
                else { button.gameObject.SetActive(false); continue; }

                if (launch == LaunchMode.FilteredRace && OctoberSession.Pool(mode).Length == 0) Disable(button);
                else Action(button, () => Start(mode, launch));
            }
            Action(group.transform.Find("BackToDevNews").GetComponent<Button>(), () => right.OpenGroup(back));
            return group;
        }

        static MainMenuGroup Panel(string name, string title)
        {
            var source = right.groups.Find(g => g.name == "NewGame");
            var group = Object.Instantiate(source, source.transform.parent, false);
            group.name = name;
            group.gameObject.SetActive(false);
            right.groups.Add(group);
            Label(group.transform.Find("Header").GetComponent<TMP_Text>(), title);
            return group;
        }
        static Button[] Rows(MainMenuGroup group)
        {
            return group.transform.Find("Scroll View/Viewport/NewGameOptions").GetComponentsInChildren<Button>(true);
        }
        static void Label(TMP_Text text, string value)
        {
            var live = text.GetComponent<TranslationLiveUpdate>();
            if (live) Object.DestroyImmediate(live);
            text.text = value;
            text.enableAutoSizing = true;
            text.fontSizeMin = 13;
            text.fontSizeMax = text.fontSize;
        }
        static void Action(Button button, UnityEngine.Events.UnityAction action)
        {
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
        }
        static void Disable(Button button)
        {
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = false;
            var hover = button.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (hover) hover.enabled = false;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.gameObject.AddComponent<CanvasGroup>().alpha = 0.42f;
        }
        static void Start(GameMode mode, LaunchMode launch)
        {
            if (OctoberSession.Requested != LaunchMode.Vanilla) return;
            OctoberSession.Requested = launch;
            try
            {
                if (mode == GameMode.Creative) uGUI_MainMenu.main.OnButtonCreative();
                else if (mode == GameMode.Hardcore) uGUI_MainMenu.main.OnButtonHardcore();
                else uGUI_MainMenu.main.OnButtonSurvival();
            }
            finally { OctoberSession.Requested = LaunchMode.Vanilla; }
        }
        internal static void Clear()
        {
            foreach (var group in new[] { race, modes, betterModes, home })
                if (group && right) { right.groups.Remove(group); Object.Destroy(group.gameObject); }
            if (better) Object.Destroy(better);
            if (primary) Object.Destroy(primary);
            if (right) right.OpenGroup("Home");
            right = null;
        }

        [HarmonyPatch(typeof(MainMenuRightSide), "Start")]
        internal static class HomeReady
        {
            static void Postfix(MainMenuRightSide __instance)
            {
                if (__instance == right && home) right.OpenGroup(home.name);
            }
        }

        [HarmonyPatch(typeof(MainMenuRightSide), "OpenGroup")]
        internal static class RedirectHome
        {
            static void Prefix(MainMenuRightSide __instance, ref string __0)
            {
                if (__instance == right && home && __0 == "Home") __0 = home.name;
            }
        }
    }
}
