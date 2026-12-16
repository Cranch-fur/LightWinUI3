using System;
using System.Runtime.InteropServices;






namespace LightWinUI3.Native
{
    /* The scroll bar and window placement functions the scroll bar skin uses. */
    internal static partial class USER32
    {
        public static class ScrollStruct
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct RECT
            {
                public int left;
                public int top;
                public int right;
                public int bottom;
            }


            /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-scrollinfo */
            [StructLayout(LayoutKind.Sequential)]
            public struct SCROLLINFO
            {
                public int cbSize;
                public int fMask;
                public int nMin;
                public int nMax;
                public int nPage;
                public int nPos;
                public int nTrackPos;
            }


            /* https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-scrollbarinfo - rgstate[0] is the bar itself. */
            [StructLayout(LayoutKind.Sequential)]
            public struct SCROLLBARINFO
            {
                public int cbSize;
                public RECT rcScrollBar;
                public int dxyLineButton;
                public int xyThumbTop;
                public int xyThumbBottom;
                public int reserved;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
                public int[] rgstate;
            }
        }


        public const int SB_HORZ = 0;
        public const int SB_VERT = 1;
        public const int SIF_RANGE = 0x0001;
        public const int SIF_PAGE = 0x0002;
        public const int SIF_POS = 0x0004;
        public const int SIF_ALL = 0x0017;

        public const int SB_LINEUP = 0;
        public const int SB_LINEDOWN = 1;
        public const int SB_PAGEUP = 2;
        public const int SB_PAGEDOWN = 3;
        public const int SB_THUMBPOSITION = 4;
        public const int SB_THUMBTRACK = 5;
        public const int SB_ENDSCROLL = 8;

        public const int OBJID_HSCROLL = unchecked((int)0xFFFFFFFA);
        public const int OBJID_VSCROLL = unchecked((int)0xFFFFFFFB);
        public const int STATE_SYSTEM_UNAVAILABLE = 0x00000001;
        public const int STATE_SYSTEM_INVISIBLE = 0x00008000;
        public const int STATE_SYSTEM_OFFSCREEN = 0x00010000;

        public const int WM_HSCROLL = 0x0114;
        public const int WM_VSCROLL = 0x0115;
        public const int WM_MOUSEHWHEEL = 0x020E;
        public const int WM_SETCURSOR = 0x0020;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_NCMOUSEMOVE = 0x00A0;
        public const int LVM_SCROLL = 0x1014;
        public const int LVM_GETITEMRECT = 0x100E;

        public const int GWL_STYLE = -16;
        public const int WS_CHILD = 0x40000000;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_VSCROLL = 0x00200000;
        public const int WS_HSCROLL = 0x00100000;
        public const int WS_EX_NOPARENTNOTIFY = 0x00000004;

        public const int GW_HWNDPREV = 3;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public const int SWP_NOSIZE = 0x0001;
        public const int SWP_NOMOVE = 0x0002;
        public const int SWP_NOZORDER = 0x0004;
        public const int SWP_NOACTIVATE = 0x0010;
        public const int SWP_SHOWWINDOW = 0x0040;
        public const int SWP_HIDEWINDOW = 0x0080;


        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetScrollInfo(IntPtr hwnd, int nBar, ref ScrollStruct.SCROLLINFO lpsi);


        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetScrollBarInfo(IntPtr hwnd, int idObject, ref ScrollStruct.SCROLLBARINFO psbi);


        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, int uFlags);


        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, int uCmd);


        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);


        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);


        [DllImport("user32.dll")]
        public static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, ref ScrollStruct.RECT lpPoints, int cPoints);


        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);


        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref ScrollStruct.RECT lParam);
    }






    /* Loads font files for this process only, so text drawn with GDI (TextRenderer, native edit boxes) finds them by name. */
    internal static partial class GDI32
    {
        [DllImport("gdi32.dll")]
        public static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, ref uint pcFonts);
    }
}
