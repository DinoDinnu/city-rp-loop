using UnityEngine;

namespace MobileRP.UI
{
    /// <summary>
    /// Static accessibility settings applied globally. Other systems read these values.
    /// </summary>
    public static class AccessibilitySettings
    {
        public enum ColorBlindType
        {
            Off = 0,
            Protanopia = 1,
            Deuteranopia = 2,
            Tritanopia = 3
        }

        private static float _textSizeScale = 1f;
        private static ColorBlindType _colorBlindMode = ColorBlindType.Off;
        private static bool _hapticsEnabled = true;

        public static float TextSizeScale
        {
            get => _textSizeScale;
            set => _textSizeScale = Mathf.Clamp(value, 0.5f, 2f);
        }

        public static ColorBlindType ColorBlindMode
        {
            get => _colorBlindMode;
            set => _colorBlindMode = value;
        }

        public static bool HapticsEnabled
        {
            get => _hapticsEnabled;
            set => _hapticsEnabled = value;
        }
    }
}
