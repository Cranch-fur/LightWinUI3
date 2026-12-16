using System;
using System.Runtime.InteropServices;






namespace LightWinUI3.Native
{
    internal static class NTDLL
    {
        public static class Struct
        {
            /*
                * https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/ns-wdm-_osversioninfow
                * LayoutKind.Sequential - fields are laid out in memory in the order they are declared.
                * CharSet.Unicode - the service pack string is marshaled as UTF-16.
            */
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            public struct OSVERSIONINFOW
            {
                public uint dwOSVersionInfoSize;
                public uint dwMajorVersion;
                public uint dwMinorVersion;
                public uint dwBuildNumber;
                public uint dwPlatformId;
                [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
                public string szCSDVersion;
            }
        }


        /*
            * https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-rtlgetversion
            * Unlike Environment.OSVersion, it reports the real Windows version even when the application has no compatibility manifest.
        */
        [DllImport("ntdll.dll")]
        public static extern int RtlGetVersion(ref Struct.OSVERSIONINFOW lpVersionInformation);
    }






    internal static partial class USER32
    {
        public static class Struct
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct POINT
            {
                public int x;
                public int y;
            }


            [StructLayout(LayoutKind.Sequential)]
            public struct SIZE
            {
                public int cx;
                public int cy;
            }


            /*
                * https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-blendfunction
                * Pack = 1 - the four bytes are packed without padding, as the native structure is.
            */
            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            public struct BLENDFUNCTION
            {
                public byte BlendOp;
                public byte BlendFlags;
                public byte SourceConstantAlpha;
                public byte AlphaFormat;
            }
        }


        public const int EM_SETCUEBANNER = 0x1501;
        public const int WM_THEMECHANGED = 0x031A;
        public const int LVM_GETHEADER = 0x101F;

        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int WM_NCHITTEST = 0x0084;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCRBUTTONDOWN = 0x00A4;

        public const int MA_NOACTIVATE = 3;
        public const int HTTRANSPARENT = -1;

        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int ULW_ALPHA = 0x00000002;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;


        /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getdc */
        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);


        /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-releasedc */
        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);


        /*
            * https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-updatelayeredwindow
            * Puts a 32-bit bitmap with per-pixel alpha on screen as the whole window, which gives popups smooth rounded corners and a soft shadow.
        */
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Struct.POINT pptDst, ref Struct.SIZE psize, IntPtr hdcSrc, ref Struct.POINT pptSrc, int crKey, ref Struct.BLENDFUNCTION pblend, int dwFlags);


        /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendmessagew */
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);


        /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendmessagew */
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }






    internal static partial class GDI32
    {
        /* https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-createcompatibledc */
        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);


        /* https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-deletedc */
        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);


        /* https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-selectobject */
        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);


        /* https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-deleteobject */
        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr ho);
    }






    internal static class DWMAPI
    {
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWA_CAPTION_COLOR = 35;
        public const int DWMWA_COLOR_DEFAULT = unchecked((int)0xFFFFFFFF);

        public const int DWMWCP_ROUND = 2;
        public const int DWMWCP_ROUNDSMALL = 3;


        /*
            * https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/nf-dwmapi-dwmsetwindowattribute
            * Attributes a Windows version doesn't know are rejected with an error code, nothing else happens.
        */
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);
    }






    internal static class UXTHEME
    {
        /*
            * https://learn.microsoft.com/en-us/windows/win32/api/uxtheme/nf-uxtheme-setwindowtheme
            * "DarkMode_Explorer" gives native scroll bars and lists their dark look on Windows 10 1809 and later, older versions ignore it.
        */
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);
    }
}
