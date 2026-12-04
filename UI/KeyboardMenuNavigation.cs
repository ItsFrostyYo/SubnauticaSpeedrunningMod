using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    internal static class KeyboardMenuNavigation
    {
        private static readonly KeyboardMenuSelectionState state = new KeyboardMenuSelectionState();
        private static readonly FieldInfo InputStates = AccessTools.Field(typeof(GameInput), "inputStates");
        private static readonly FieldInfo InputFlags = AccessTools.Field(typeof(GameInput).GetNestedType("InputState", BindingFlags.NonPublic), "flags");
        private static readonly FieldInfo ClearInput = AccessTools.Field(typeof(GameInput), "clearInput");
        private static readonly FieldInfo UsingController = AccessTools.Field(typeof(GamepadInputModule), "usingController");
        private static readonly Func<string, int> InputIndex = (Func<string, int>)Delegate.CreateDelegate(typeof(Func<string, int>), AccessTools.Method(typeof(GameInput), "GetInputIndex"));
        private static readonly Action<GamepadInputModule> ProcessInput = (Action<GamepadInputModule>)Delegate.CreateDelegate(typeof(Action<GamepadInputModule>), AccessTools.Method(typeof(GamepadInputModule), "ProcessInput"));
        private static readonly Dictionary<string, int> inputIndices = new Dictionary<string, int>();
        private static int refreshedFrame = -1;
        private static bool processing, directionDown, cursorHidden, previousCursorVisible;
        private static Vector2 direction;
        private static uGUI_PDA owner;

        private static int Flags(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            var states = InputStates.GetValue(null) as Array;
            if (states == null) return 0;
            int index;
            if (!inputIndices.TryGetValue(name, out index))
            {
                index = InputIndex(name);
                if (index < 0) return 0;
                inputIndices[name] = index;
            }
            return index < states.Length ? Convert.ToInt32(InputFlags.GetValue(states.GetValue(index))) : 0;
        }

        private static bool CanNavigate(out uGUI_PDA pda)
        {
            pda = uGUI_PDA.main;
            var fps = FPSInputModule.current;
            if (pda == null || fps == null || GamepadInputModule.current == null || !pda.gameObject.activeInHierarchy ||
                fps.lastGroup != pda || !(pda.currentTab is uGUI_InventoryTab) || !pda.focused ||
                uGUI.main == null || uGUI.main.loading.IsLoading || ItemDragManager.isDragging ||
                GameInput.GetPrimaryDevice() == GameInput.Device.Controller || GameInput.IsScanningInput() ||
                (bool)ClearInput.GetValue(null)) return false;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                var input = EventSystem.current.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
                if (input != null && input.isFocused) return false;
            }
            // Do not take over a native click/drag that began in mouse mode.
            if (!state.Active)
            {
                PointerEventData pointer;
                if (fps.GetPointerDataFromInputModule(out pointer) && pointer != null &&
                    (pointer.pointerPress != null || pointer.dragging)) return false;
            }
            return true;
        }

        private static void Release()
        {
            if (state.Active)
            {
                var module = GamepadInputModule.current;
                if (module != null && GameInput.GetPrimaryDevice() != GameInput.Device.Controller)
                {
                    var grid = module.GetCurrentGrid();
                    if (grid != null) grid.DeselectItem();
                    UsingController.SetValue(module, false);
                    module.isControlling = false;
                }
            }
            state.Reset(); owner = null;
            if (cursorHidden)
            {
                if (GameInput.GetPrimaryDevice() != GameInput.Device.Controller) Cursor.visible = previousCursorVisible;
                cursorHidden = false;
            }
        }

        private static void RefreshIntent()
        {
            if (refreshedFrame == Time.frameCount) return;
            refreshedFrame = Time.frameCount;
            uGUI_PDA pda;
            if (!CanNavigate(out pda)) { Release(); return; }
            if (owner != null && owner != pda) Release();
            int up = Flags(KeyboardMenuBindings.Get(0, 0)) | Flags(KeyboardMenuBindings.Get(0, 1));
            int down = Flags(KeyboardMenuBindings.Get(1, 0)) | Flags(KeyboardMenuBindings.Get(1, 1));
            int left = Flags(KeyboardMenuBindings.Get(2, 0)) | Flags(KeyboardMenuBindings.Get(2, 1));
            int right = Flags(KeyboardMenuBindings.Get(3, 0)) | Flags(KeyboardMenuBindings.Get(3, 1));
            directionDown = ((up | down | left | right) & 1) != 0;
            direction = new Vector2(((right & 4) != 0 ? 1f : 0f) - ((left & 4) != 0 ? 1f : 0f),
                ((down & 4) != 0 ? 1f : 0f) - ((up & 4) != 0 ? 1f : 0f));
            bool wasActive = state.Active;
            bool active = state.Update(true, directionDown, ((up | down | left | right) & 4) != 0,
                Time.unscaledTime, Input.mousePosition.x, Input.mousePosition.y, Mathf.Max(8f, Screen.height / 90f));
            if (!active)
            {
                // Release must still deselect the previous native grid.
                if (wasActive)
                {
                    var module = GamepadInputModule.current;
                    var grid = module.GetCurrentGrid();
                    if (grid != null) grid.DeselectItem();
                    UsingController.SetValue(module, false); module.isControlling = false;
                }
                Release(); return;
            }
            owner = pda;
        }

        internal static void Reset() { Release(); refreshedFrame = -1; processing = false; direction = Vector2.zero; directionDown = false; }

        private static void HideCursor()
        {
            if (!cursorHidden) { previousCursorVisible = Cursor.visible; cursorHidden = true; }
            Cursor.visible = false;
        }

        [HarmonyPatch(typeof(FPSInputModule), "ProcessMouseEvent")]
        private static class MouseDispatch
        {
            private static bool Prefix()
            {
                RefreshIntent();
                // Native selection dispatch consumes LeftHand/RightHand once;
                // suppress the cursor raycast path so one click cannot do both.
                return !state.Active;
            }
        }

        [HarmonyPatch(typeof(GamepadInputModule), "LateUpdate")]
        private static class SelectionDispatch
        {
            private static bool Prefix(GamepadInputModule __instance)
            {
                RefreshIntent();
                if (!state.Active) return true;
                UsingController.SetValue(__instance, true);
                __instance.isControlling = true;
                if (__instance.GetCurrentGrid() == null && owner != null && owner.currentTab != null)
                    __instance.SetCurrentGrid(owner.currentTab.GetInitialGrid());
                processing = true;
                try
                {
                    // Native ProcessInput supplies repeat delay, cross-grid
                    // movement, selector, tooltip and item button dispatch.
                    ProcessInput(__instance);
                    if (Inventory.main != null) Inventory.main.UpdateContainers();
                }
                finally { processing = false; }
                HideCursor();
                return false;
            }
        }

        [HarmonyPatch(typeof(GameInput), "GetUIDirection")]
        private static class NavigationDirection
        {
            private static bool Prefix(ref bool buttonDown, ref Vector2 __result)
            {
                if (!processing) return true;
                buttonDown = directionDown; __result = direction;
                return false;
            }
        }

        [HarmonyPatch(typeof(uGUI_PDA), "OnDeselect")]
        private static class PdaClosed { private static void Prefix() { Reset(); } }

        [HarmonyPatch(typeof(UWE.Utils), "UpdateCusorLockState")]
        private static class CursorVisibility
        {
            private static void Postfix() { if (state.Active && owner != null) HideCursor(); }
        }
    }
}
