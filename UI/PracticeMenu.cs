using UnityEngine;
using UnityEngine.UI;
using ItsFrosti.SpeedrunningMod.Practice;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    internal static partial class MainMenuUI
    {
        private const string PracticeTemplatesGroup = "ModPracticeTemplates";
        private static void AddPracticeButton(uGUI_MainMenu menu, MainMenuRightSide right, Button play)
        {
            var race = FindPrimaryButton("ButtonRanked");
            var root = Object.Instantiate(play.gameObject, play.transform.parent, false);
            root.name = "ButtonPractice";
            root.transform.SetSiblingIndex(race != null ? race.transform.GetSiblingIndex() : play.transform.GetSiblingIndex());
            RemoveLocalizationComponents(root);
            SetButtonLabel(root, "Practice");
            var button = root.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(delegate
            {
                if (ModPrivateRaceRoomRuntimeHost.IsRoomActive)
                {
                    ErrorMessage.AddMessage("Leave the private race room before starting practice.");
                    return;
                }
                right.OpenGroup(PracticeTemplatesGroup);
                SelectPrimaryButton(menu, button);
            });
            ResetMainMenuButtonVisualState(root);
        }

        private static void EnsurePracticeTemplateGroup(MainMenuRightSide right)
        {
            var source = FindGroup(right, "SavedGames");
            if (source == null) return;
            var group = Object.Instantiate(source, source.transform.parent, false);
            group.name = PracticeTemplatesGroup;
            group.SetActive(false);
            right.groups.Add(group);
            DisableSavedGameBehaviors(group);
            var content = group.transform.Find("Scroll View/Viewport/SavedGameAreaContent");
            var row = content.Find("NewGame");
            DestroySiblingRows(content, row);
            row.gameObject.SetActive(true);
            RemoveLocalizationComponents(row.gameObject);
            var button = row.GetComponentInChildren<Button>(true);
            SetButtonLabel(button.gameObject, "End Segment");
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(PracticeRuntime.StartEndSegment);
            ResetMainMenuButtonVisualState(row.gameObject);
            var quickdeath = Object.Instantiate(row.gameObject, content, false);
            quickdeath.name = "QEPQuickdeath";
            var quickdeathButton = quickdeath.GetComponentInChildren<Button>(true);
            SetButtonLabel(quickdeathButton.gameObject, "QEP Quickdeath");
            quickdeathButton.onClick = new Button.ButtonClickedEvent();
            quickdeathButton.onClick.AddListener(PracticeRuntime.StartQEPQuickdeath);
            ResetMainMenuButtonVisualState(quickdeath);
            SetPanelTitle(group, "Practice");
        }
    }
}
