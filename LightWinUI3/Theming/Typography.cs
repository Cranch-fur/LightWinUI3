using System;
using System.Collections.Generic;
using System.Drawing;






namespace LightWinUI3
{
    /* The WinUI type ramp, Inherit keeps the font of the control. */
    public enum TextStyle
    {
        Inherit,
        Caption,
        Body,
        BodyStrong,
        BodyLarge,
        Subtitle,
        Title,
        TitleLarge,
        Display,
    }






    public static class Typography
    {
        private static readonly Dictionary<TextStyle, Font> fonts = new Dictionary<TextStyle, Font>();
        private static string textFamily = null;
        private static string strongFamily = null;
        private static string displayFamily = null;
        private static bool isStrongBold = false;
        private static string fontFamily = null;
        private static float bodySize = DefaultBodySize;

        /* WinUI's body text: 14 pixels at 96 DPI. */
        public const float DefaultBodySize = 10.5f;


        /* Raised when FontFamily or BodySize changes, LightWinUI3 controls redraw and forms take the new body font. */
        public static event EventHandler Changed;


        /*
            * The family of every text style, loaded from a font file (see LightFonts) or installed. Null uses the system's: Segoe UI Variable, Segoe UI or the dialog font.
            * Strong and display text use the family's Semibold face when there is one ("Inter SemiBold" for "Inter"), otherwise its bold.
        */
        public static string FontFamily
        {
            get { return fontFamily; }
            set
            {
                string family = string.IsNullOrEmpty(value) ? null : value;
                if (string.Equals(family, fontFamily, StringComparison.OrdinalIgnoreCase))
                    return;

                fontFamily = family;
                Reset();
            }
        }


        /* The size of body text in points, every other style keeps its WinUI proportion to it. */
        public static float BodySize
        {
            get { return bodySize; }
            set
            {
                float size = value > 0f ? value : DefaultBodySize;
                if (size == bodySize)
                    return;

                bodySize = size;
                Reset();
            }
        }


        /* Both at once, with a single Changed. */
        public static void SetFont(string family, float size)
        {
            fontFamily = string.IsNullOrEmpty(family) ? null : family;
            bodySize = size > 0f ? size : DefaultBodySize;
            Reset();
        }


        /* The old fonts are left to the controls that still hold them. */
        private static void Reset()
        {
            fonts.Clear();
            textFamily = null;

            EventHandler handler = Changed;
            if (handler != null)
                handler(null, EventArgs.Empty);
        }


        /*
            * Windows 11 ships Segoe UI Variable, Windows Vista to 10 ship Segoe UI.
            * Under Wine neither is installed, the system dialog font is used instead.
        */
        private static void ResolveFamilies()
        {
            if (textFamily != null)
                return;

            isStrongBold = false;

            if (fontFamily != null && LightFonts.FindFamily(fontFamily) != null)
            {
                textFamily = LightFonts.FindFamily(fontFamily).Name;
                strongFamily = FindFamily(textFamily + " Semibold", textFamily + " SemiBold", textFamily + " Semi Bold", textFamily + " Medium");
                displayFamily = strongFamily;
            }
            else
            {
                string fallback = SystemFonts.MessageBoxFont.FontFamily.Name;

                textFamily = FindFamily("Segoe UI Variable Text", "Segoe UI", fallback);
                displayFamily = FindFamily("Segoe UI Variable Display Semibold", "Segoe UI Semibold", null);
                strongFamily = FindFamily("Segoe UI Variable Text Semibold", "Segoe UI Semibold", null);
            }

            if (strongFamily == null)
            {
                strongFamily = textFamily;
                isStrongBold = true;
            }

            if (displayFamily == null)
                displayFamily = strongFamily;
        }


        private static string FindFamily(params string[] names)
        {
            foreach (string name in names)
            {
                System.Drawing.FontFamily family = LightFonts.FindFamily(name);
                if (family != null)
                    return family.Name;
            }

            return null;
        }






        public static Font Body
        {
            get { return GetFont(TextStyle.Body); }
        }


        public static Font GetFont(TextStyle style)
        {
            if (style == TextStyle.Inherit)
                style = TextStyle.Body;

            Font font;
            if (fonts.TryGetValue(style, out font))
                return font;

            ResolveFamilies();
            font = CreateFont(style);
            fonts[style] = font;
            return font;
        }


        /* WinUI sizes in pixels at 96 DPI converted to points: Caption 12, Body 14, Body large 18, Subtitle 20, Title 28, Title large 40, Display 68. */
        private static Font CreateFont(TextStyle style)
        {
            float scale = bodySize / DefaultBodySize;

            switch (style)
            {
                case TextStyle.Caption:
                    return LightFonts.CreateFont(textFamily, 9f * scale, FontStyle.Regular);
                case TextStyle.BodyStrong:
                    return CreateStrongFont(strongFamily, 10.5f * scale);
                case TextStyle.BodyLarge:
                    return LightFonts.CreateFont(textFamily, 13.5f * scale, FontStyle.Regular);
                case TextStyle.Subtitle:
                    return CreateStrongFont(displayFamily, 15f * scale);
                case TextStyle.Title:
                    return CreateStrongFont(displayFamily, 21f * scale);
                case TextStyle.TitleLarge:
                    return CreateStrongFont(displayFamily, 30f * scale);
                case TextStyle.Display:
                    return CreateStrongFont(displayFamily, 51f * scale);
                default:
                    return LightFonts.CreateFont(textFamily, 10.5f * scale, FontStyle.Regular);
            }
        }


        private static Font CreateStrongFont(string family, float size)
        {
            return LightFonts.CreateFont(family, size, isStrongBold ? FontStyle.Bold : FontStyle.Regular);
        }
    }
}
