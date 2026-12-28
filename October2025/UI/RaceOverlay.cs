using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    internal static partial class ModOverlayRuntime
    {
        private static float nextRefresh;
        private static readonly Color validColor = new Color(0.35f, 1f, 0.45f, 1f);

        internal static void DrawTimer(string label, string time, bool finished)
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 1f;
                var template = ModOverlayUiUtility.FindTemplateText();
                var font = template && template.font ? template.font : GUI.skin.label.font;
                var style = template ? template.fontStyle : FontStyle.Normal;
                if (_font != font || _fontStyle != style)
                {
                    _font = font;
                    _fontStyle = style;
                    _categoryStyle = _timerOutlineStyle = _topRightStyle = null;
                }
            }
            if (_font && _font.dynamic)
            {
                _font.RequestCharactersInTexture(label, 18, _fontStyle);
                _font.RequestCharactersInTexture(time, 42, _fontStyle);
            }
            DrawTopRightLabel(label, 18, 12f, finished ? validColor : Color.white);
            DrawTopRightLabel(time, 42, 40f, Color.white);
        }
    }
}
