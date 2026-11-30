using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    // The legacy FPS input module raycasts only one canvas in the active input
    // group. Unity Dropdown adds independent list/blocker canvases, which need
    // to be routed explicitly while one of our practice controls is open.
    internal sealed class PracticeDropdownUi : MonoBehaviour
    {
        private static readonly FieldInfo ListField = AccessTools.Field(typeof(Dropdown), "m_Dropdown");
        private static readonly FieldInfo BlockerField = AccessTools.Field(typeof(Dropdown), "m_Blocker");
        private static readonly Color PanelColor = new Color(0.12f, 0.38f, 0.62f, 1f);
        private static PracticeDropdownUi active;
        private static int escapeFrame = -1;
        private Dropdown dropdown;
        private GameObject list, blocker;
        private Image nativeButtonImage;
        private Button nativeButton;

        internal static void Attach(Dropdown control)
        {
            var adapter = control.gameObject.GetComponent<PracticeDropdownUi>();
            if (adapter == null) adapter = control.gameObject.AddComponent<PracticeDropdownUi>();
            adapter.dropdown = control;
            var options = control.GetComponentInParent<uGUI_OptionsPanel>();
            if (options != null && options.buttonPrefab != null)
            {
                adapter.nativeButton = options.buttonPrefab.GetComponentInChildren<Button>(true);
                if (adapter.nativeButton != null) adapter.nativeButtonImage = adapter.nativeButton.targetGraphic as Image;
            }
            adapter.Style();
        }

        private void Style()
        {
            foreach (var translation in dropdown.GetComponentsInChildren<TranslationLiveUpdate>(true)) translation.enabled = false;
            var controlColors = dropdown.colors;
            controlColors.normalColor = PanelColor;
            controlColors.highlightedColor = new Color(0.08f, 0.35f, 0.55f, 1f);
            controlColors.pressedColor = new Color(0.12f, 0.45f, 0.66f, 1f);
            dropdown.colors = nativeButton != null ? nativeButton.colors : controlColors;
            var controlImage = dropdown.targetGraphic as Image;
            if (controlImage != null) StyleBackground(controlImage);
            if (dropdown.captionText != null) dropdown.captionText.color = Color.white;
            var template = dropdown.template;
            if (template == null) return;
            var background = template.GetComponent<Image>();
            if (background != null) StyleBackground(background);
            foreach (var image in template.GetComponentsInChildren<Image>(true))
                if (image.GetComponentInParent<Toggle>() == null)
                    StyleBackground(image);
            foreach (var text in template.GetComponentsInChildren<Text>(true))
            {
                text.color = Color.white;
                text.raycastTarget = false;
                if (dropdown.captionText != null)
                {
                    text.font = dropdown.captionText.font;
                    text.fontSize = dropdown.captionText.fontSize;
                    text.fontStyle = dropdown.captionText.fontStyle;
                }
            }
            foreach (var toggle in template.GetComponentsInChildren<Toggle>(true))
            {
                if (toggle.targetGraphic != null) toggle.targetGraphic.color = Color.white;
                var colors = toggle.colors;
                colors.normalColor = Color.clear;
                colors.highlightedColor = new Color(0.12f, 0.55f, 0.8f, 0.85f);
                colors.pressedColor = new Color(0.08f, 0.4f, 0.65f, 1f);
                toggle.colors = colors;
                if (toggle.graphic != null) toggle.graphic.color = new Color(1f, 0.8f, 0.35f, 1f);
            }
        }

        private void StyleBackground(Image image)
        {
            float alpha = image.color.a;
            if (nativeButtonImage != null && nativeButtonImage.sprite != null)
            {
                image.sprite = nativeButtonImage.sprite;
                image.type = nativeButtonImage.type;
                image.material = nativeButtonImage.material;
                Color color = nativeButtonImage.color;
                if (image != dropdown.targetGraphic && nativeButton != null) color *= nativeButton.colors.normalColor;
                color.a *= alpha;
                image.color = color;
            }
            else image.color = new Color(PanelColor.r, PanelColor.g, PanelColor.b, alpha);
        }

        private static bool HasOpenList
        {
            get { return active != null && active.list != null && active.list.activeInHierarchy && active.dropdown.IsActive(); }
        }

        private void Update()
        {
            if (active == this && Input.GetKeyDown(KeyCode.Escape)) CloseWithEscape();
        }

        private static void CloseWithEscape()
        {
            escapeFrame = Time.frameCount;
            if (active != null) active.dropdown.Hide();
        }

        private void OnDisable()
        {
            if (active == this)
            {
                // Dropdown.OnDisable destroys its list and blocker immediately.
                active = null;
                list = blocker = null;
            }
        }

        private static void Raycast(GameObject root, PointerEventData data, List<RaycastResult> results)
        {
            if (root == null) return;
            foreach (var raycaster in root.GetComponentsInChildren<GraphicRaycaster>())
                if (raycaster.IsActive()) raycaster.Raycast(data, results);
        }

        private static void PrepareRaycasters(GameObject root, Dropdown owner)
        {
            if (root == null) return;
            var parentRaycaster = owner.GetComponentInParent<uGUI_GraphicRaycaster>();
            foreach (var original in root.GetComponentsInChildren<GraphicRaycaster>(true))
            {
                if (original is uGUI_GraphicRaycaster) continue;
                var target = original.gameObject;
                bool ignoreReversed = original.ignoreReversedGraphics;
                var blocking = original.blockingObjects;
                // Subnautica uses a separate GUI camera. The stock raycaster
                // may use Camera.main instead for these generated canvases.
                Object.DestroyImmediate(original);
                var native = target.AddComponent<uGUI_GraphicRaycaster>();
                native.guiCameraSpace = parentRaycaster == null || parentRaycaster.guiCameraSpace;
                native.ignoreReversedGraphics = ignoreReversed;
                native.blockingObjects = blocking;
            }
        }

        [HarmonyPatch(typeof(Dropdown), "Show")]
        private static class ShowPatch
        {
            private static void Prefix(Dropdown __instance)
            {
                var adapter = __instance.GetComponent<PracticeDropdownUi>();
                if (adapter == null) return;
                if (active != null && active != adapter) active.dropdown.Hide();
                adapter.Style();
            }
            private static void Postfix(Dropdown __instance)
            {
                var adapter = __instance.GetComponent<PracticeDropdownUi>();
                if (adapter == null) return;
                adapter.list = (GameObject)ListField.GetValue(__instance);
                adapter.blocker = (GameObject)BlockerField.GetValue(__instance);
                PrepareRaycasters(adapter.list, __instance);
                PrepareRaycasters(adapter.blocker, __instance);
                if (adapter.list != null) active = adapter;
            }
        }

        [HarmonyPatch(typeof(Dropdown), "Hide")]
        private static class HidePatch
        {
            private static void Postfix(Dropdown __instance)
            {
                if (active != null && active.dropdown == __instance) active = null;
            }
        }

        [HarmonyPatch(typeof(uGUI_InputGroup), "Raycast")]
        private static class PopupInputPatch
        {
            private static bool Prefix(PointerEventData eventData, List<RaycastResult> raycastResults, ref bool __result)
            {
                if (!HasOpenList) return true;
                Raycast(active.list, eventData, raycastResults);
                Raycast(active.blocker, eventData, raycastResults);
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(uGUI_InputGroup), "Update")]
        private static class EscapePatch
        {
            private static bool Prefix()
            {
                if (!Input.GetKeyDown(KeyCode.Escape)) return true;
                if (HasOpenList) CloseWithEscape();
                // Consume the key for this frame so it closes the popup rather
                // than also dismissing its parent options/pause input group.
                return escapeFrame != Time.frameCount;
            }
        }
    }
}
