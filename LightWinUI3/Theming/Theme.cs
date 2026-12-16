using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

using LightWinUI3.Native;






namespace LightWinUI3
{
    public enum ThemeMode
    {
        System,
        Light,
        Dark,
        Black
    }






    public static class Theme
    {
        private static ThemeMode mode = ThemeMode.System;
        private static Color? accentColor = null;
        private static Palette palette = null;
        private static bool isSystemListenerAttached = false;
        private static bool wasSystemDark = false;


        /* Raised after the palette changed, every LightWinUI3 control repaints itself on it. */
        public static event EventHandler Changed;


        /* System follows the Windows "app mode" setting on Windows 10 and later, older versions are always light. */
        public static ThemeMode Mode
        {
            get { return mode; }
            set
            {
                if (mode == value)
                    return;

                mode = value;
                Refresh();
            }
        }


        /* Null keeps the WinUI default accent of the current theme. */
        public static Color? AccentColor
        {
            get { return accentColor; }
            set
            {
                accentColor = value;
                Refresh();
            }
        }


        public static Palette Palette
        {
            get
            {
                if (palette == null)
                    palette = CreatePalette();

                return palette;
            }
        }


        public static bool IsDark
        {
            get { return Palette.IsDark; }
        }






        public static void Refresh()
        {
            palette = CreatePalette();

            EventHandler handler = Changed;
            if (handler != null)
                handler(null, EventArgs.Empty);
        }


        private static Palette CreatePalette()
        {
            AttachSystemListener();

            wasSystemDark = IsSystemDark();

            if (mode == ThemeMode.Black)
                return Palette.CreateBlack(accentColor);

            bool isDark = mode == ThemeMode.Dark || (mode == ThemeMode.System && wasSystemDark && IsDesigner == false);
            return isDark ? Palette.CreateDark(accentColor) : Palette.CreateLight(accentColor);
        }


        private static void AttachSystemListener()
        {
            /* The designer stays light whatever Windows uses, so it never listens, which keeps the designer process out of system broadcasts. */
            if (isSystemListenerAttached || IsDesigner)
                return;

            isSystemListenerAttached = true;
            try
            {
                SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            }
            catch
            {
                /* Without system events the theme simply stops following Windows until Refresh() is called. */
            }
        }


        private static void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (mode != ThemeMode.System || e.Category != UserPreferenceCategory.General)
                return;

            if (IsSystemDark() != wasSystemDark)
                Refresh();
        }






        private static bool? isDesigner = null;


        /*
            * The Visual Studio designer draws forms in their light system colors whatever Windows uses.
            * System mode stays light there, otherwise a dark Windows would paint white text on the light design surface.
        */
        public static bool IsDesigner
        {
            get
            {
                if (isDesigner == null)
                    isDesigner = DetectDesigner();

                return isDesigner.Value;
            }
        }


        private static bool DetectDesigner()
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return true;

            try
            {
                using (Process process = Process.GetCurrentProcess())
                {
                    string name = process.ProcessName;

                    /* devenv hosts the .NET Framework designer, DesignToolsServer the out-of-process one of .NET. */
                    return string.Equals(name, "devenv", StringComparison.OrdinalIgnoreCase) || name.StartsWith("DesignToolsServer", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }


        public static bool IsSystemDark()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch
            {
                return false;
            }
        }


        /* The accent color picked in Windows settings, null on Windows 7 and 8 or when it can't be read. */
        public static Color? GetSystemAccentColor()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    object value = key == null ? null : key.GetValue("AccentColor");
                    if ((value is int) == false)
                        return null;

                    /* Stored as 0xAABBGGRR. */
                    int abgr = (int)value;
                    return Color.FromArgb(255, abgr & 0xFF, (abgr >> 8) & 0xFF, (abgr >> 16) & 0xFF);
                }
            }
            catch
            {
                return null;
            }
        }


        public static Version GetWindowsVersion()
        {
            try
            {
                NTDLL.Struct.OSVERSIONINFOW info = new NTDLL.Struct.OSVERSIONINFOW();
                info.dwOSVersionInfoSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NTDLL.Struct.OSVERSIONINFOW));

                if (NTDLL.RtlGetVersion(ref info) == 0)
                    return new Version((int)info.dwMajorVersion, (int)info.dwMinorVersion, (int)info.dwBuildNumber);
            }
            catch
            {
                /* Wine and stripped down systems may lack the export, the managed value is good enough there. */
            }

            return Environment.OSVersion.Version;
        }






        /*
            * Gives native windows (scroll bars, list views, tree views, text boxes) the look of the current theme.
            * Dark mode needs Windows 10 1809 or later, older versions keep their usual look.
        */
        public static void ApplyNativeTheme(Control control)
        {
            if (control == null)
                return;

            /* The WinUI bars go over the native ones, which still get the theme for the moment before they are covered. */
            NativeScrollBars.Attach(control);

            if (control.IsHandleCreated == false)
                return;

            ApplyNativeTheme(control.Handle, IsDark ? "DarkMode_Explorer" : "Explorer");
        }


        /* Native combo boxes have their own dark theme class. */
        public static void ApplyNativeComboBoxTheme(Control control)
        {
            if (control == null || control.IsHandleCreated == false)
                return;

            ApplyNativeTheme(control.Handle, IsDark ? "DarkMode_CFD" : null);
        }


        internal static void ApplyNativeTheme(IntPtr handle, string themeName)
        {
            if (handle == IntPtr.Zero)
                return;

            try
            {
                UXTHEME.SetWindowTheme(handle, themeName, null);
                USER32.SendMessage(handle, USER32.WM_THEMECHANGED, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                /* uxtheme.dll is missing on some Wine prefixes, native windows keep their look. */
            }
        }


        /* Dark title bar on Windows 10 1809 and later, rounded corners and a black title bar for the black theme on Windows 11. */
        public static void ApplyWindowFrame(Form form, bool isPopup)
        {
            if (form == null || form.IsHandleCreated == false)
                return;

            ApplyWindowFrame(form.Handle, isPopup);
        }


        internal static void ApplyWindowFrame(IntPtr handle, bool isPopup)
        {
            if (handle == IntPtr.Zero)
                return;

            try
            {
                int isDark = IsDark ? 1 : 0;
                if (DWMAPI.DwmSetWindowAttribute(handle, DWMAPI.DWMWA_USE_IMMERSIVE_DARK_MODE, ref isDark, sizeof(int)) != 0)
                    DWMAPI.DwmSetWindowAttribute(handle, DWMAPI.DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref isDark, sizeof(int));

                int corners = isPopup ? DWMAPI.DWMWCP_ROUNDSMALL : DWMAPI.DWMWCP_ROUND;
                DWMAPI.DwmSetWindowAttribute(handle, DWMAPI.DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int));

                /* COLORREF black, or the default caption color for every other theme. */
                int captionColor = mode == ThemeMode.Black ? 0x00000000 : DWMAPI.DWMWA_COLOR_DEFAULT;
                DWMAPI.DwmSetWindowAttribute(handle, DWMAPI.DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
            }
            catch
            {
                /* Desktop composition is unavailable (Windows 7 basic theme, Wine), the frame keeps its look. */
            }
        }
    }
}
