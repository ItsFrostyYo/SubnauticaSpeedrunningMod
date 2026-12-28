using UnityEngine;

namespace ItsFrosti.SpeedrunningMod.Ui
{
    internal static partial class ModOverlayRuntime
    {
        private static GUIStyle _categoryStyle, _topRightStyle, _timerOutlineStyle;
        private static Font _font;
        private static FontStyle _fontStyle;

        private static void DrawTopRightLabel(string text, int fontSize, float top, Color color)
        {
            GUIStyle style = GetTopRightStyle(fontSize, color);

            Vector2 size = style.CalcSize(new GUIContent(text));
            Rect rect = new Rect(Screen.width - size.x - 12f, top, size.x + 2f, size.y + 4f);
            if (fontSize != 42)
            {
                GUI.Label(rect, text, style);
                return;
            }
            if (_timerOutlineStyle == null)
            {
                _timerOutlineStyle = new GUIStyle(style);
                _timerOutlineStyle.normal.textColor = Color.black;
            }
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                    if (x != 0 || y != 0)
                        GUI.Label(new Rect(rect.x + x, rect.y + y, rect.width, rect.height), text, _timerOutlineStyle);
            GUI.Label(rect, text, style);
        }

        private static GUIStyle GetTopRightStyle(int fontSize, Color color)
        {
            if (fontSize == 18)
            {
                if (_categoryStyle == null)
                {
                    _categoryStyle = CreateBaseStyle(TextAnchor.UpperRight);
                    _categoryStyle.fontSize = 18;
                }
                _categoryStyle.normal.textColor = color;
                return _categoryStyle;
            }
            if (_topRightStyle == null)
            {
                _topRightStyle = CreateBaseStyle(TextAnchor.UpperRight);
            }
            _topRightStyle.fontSize = fontSize;
            _topRightStyle.normal.textColor = color;
            return _topRightStyle;
        }

        private static GUIStyle CreateBaseStyle(TextAnchor alignment)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = alignment;
            style.fontStyle = _fontStyle;
            style.richText = false;
            style.clipping = TextClipping.Overflow;
            style.wordWrap = false;

            if (_font != null)
            {
                style.font = _font;
            }

            return style;
        }

        internal static void DrawFrame(System.Action draw)
        {
            int previousDepth = GUI.depth;
            bool previousEnabled = GUI.enabled;
            GUI.depth = -10000;
            Color previous = GUI.color;
            Color previousContent = GUI.contentColor;
            Matrix4x4 previousMatrix = GUI.matrix;
            try
            {
                GUI.enabled = true;
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                GUI.matrix = Matrix4x4.identity;
                draw();
            }
            finally
            {
                GUI.depth = previousDepth;
                GUI.enabled = previousEnabled;
                GUI.color = previous;
                GUI.contentColor = previousContent;
                GUI.matrix = previousMatrix;
            }
        }
    }
}
