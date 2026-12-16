using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using LightWinUI3.Native;






namespace LightWinUI3
{
    /*
        * Covers the native scroll bars of text boxes, list boxes, tree views, list views and auto scrolling panels with LightScrollBar.
        * The native bars stay where they are and keep working, a WinUI bar is drawn over each one and drives it through its usual messages.
        * LightWinUI3 controls and every control in a LightForm get it on their own, Attach gives it to any other control.
    */
    public static class NativeScrollBars
    {
        private static readonly Dictionary<Control, ScrollBarSkin> skins = new Dictionary<Control, ScrollBarSkin>();


        /* Off keeps the system's own scroll bars, for controls attached later on. */
        public static bool Enabled { get; set; } = true;


        public static void Attach(Control control)
        {
            if (Enabled == false || control == null || control.IsDisposed || IsSkinnable(control) == false)
                return;

            /* A control whose handle is made again gets a new skin as well. */
            control.HandleCreated -= Control_HandleCreated;
            control.HandleCreated += Control_HandleCreated;

            if (control.IsHandleCreated == false)
                return;

            ScrollBarSkin skin;
            if (skins.TryGetValue(control, out skin))
            {
                skin.Sync(true);
                return;
            }

            skins[control] = new ScrollBarSkin(control);
        }


        public static void Detach(Control control)
        {
            if (control == null)
                return;

            control.HandleCreated -= Control_HandleCreated;

            ScrollBarSkin skin;
            if (skins.TryGetValue(control, out skin))
                skin.Release();
        }


        internal static void Forget(Control control)
        {
            skins.Remove(control);
        }


        private static void Control_HandleCreated(object sender, EventArgs e)
        {
            Attach(sender as Control);
        }


        /* Windows draw their own scroll bars only as part of their frame, scroll bar controls and top level windows are left alone. */
        private static bool IsSkinnable(Control control)
        {
            if (control is Form || control is ScrollBar || control is ComboBox || control is DataGridView || control is LightControl)
                return false;

            /* Visual Studio's designer must keep getting the clicks. */
            ISite site = control.Site;
            if (site != null && site.DesignMode)
                return false;

            for (Control parent = control.Parent; parent != null; parent = parent.Parent)
            {
                if (parent.Site != null && parent.Site.DesignMode)
                    return false;
            }

            return LicenseManager.UsageMode != LicenseUsageMode.Designtime;
        }
    }






    /* Watches one window: its messages tell when its scroll bars may have changed. */
    internal sealed class ScrollBarSkin : NativeWindow
    {
        private readonly Control target;
        private ScrollOverlayBar vertical;
        private ScrollOverlayBar horizontal;
        private bool isSyncing = false;


        public ScrollBarSkin(Control target)
        {
            this.target = target;
            this.AssignHandle(target.Handle);
            target.HandleDestroyed += Target_HandleDestroyed;
            target.ParentChanged += Target_ParentChanged;
            target.BackColorChanged += Target_BackColorChanged;
            this.Sync(true);
        }


        public void Release()
        {
            this.target.HandleDestroyed -= Target_HandleDestroyed;
            this.target.ParentChanged -= Target_ParentChanged;
            this.target.BackColorChanged -= Target_BackColorChanged;
            this.DestroyOverlays();

            if (this.Handle != IntPtr.Zero)
                this.ReleaseHandle();

            NativeScrollBars.Forget(this.target);
        }


        private void Target_HandleDestroyed(object sender, EventArgs e)
        {
            this.Release();
        }


        /* The bars are windows of the old parent, they are made again in the new one. */
        private void Target_ParentChanged(object sender, EventArgs e)
        {
            this.DestroyOverlays();
            this.Sync(true);
        }


        private void Target_BackColorChanged(object sender, EventArgs e)
        {
            this.Sync(true);
        }


        private void DestroyOverlays()
        {
            if (this.vertical != null)
                this.vertical.Dispose();

            if (this.horizontal != null)
                this.horizontal.Dispose();

            this.vertical = null;
            this.horizontal = null;
        }


        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            switch (m.Msg)
            {
                case USER32.WM_NCHITTEST:
                case USER32.WM_SETCURSOR:
                case USER32.WM_NCMOUSEMOVE:
                    return;
            }

            if (this.Handle != IntPtr.Zero)
                this.Sync(false);
        }






        public void Sync(bool isForced)
        {
            if (this.isSyncing || this.target.IsDisposed || this.target.IsHandleCreated == false)
                return;

            this.isSyncing = true;
            try
            {
                IntPtr handle = this.target.Handle;
                IntPtr parent = USER32.GetParent(handle);
                bool isShown = parent != IntPtr.Zero && USER32.IsWindowVisible(handle);
                int style = USER32.GetWindowLong(handle, USER32.GWL_STYLE);

                USER32.ScrollStruct.SCROLLBARINFO verticalInfo;
                USER32.ScrollStruct.SCROLLBARINFO horizontalInfo;
                bool hasVertical = isShown && (style & USER32.WS_VSCROLL) != 0 && GetBar(handle, USER32.OBJID_VSCROLL, out verticalInfo);
                bool hasHorizontal = isShown && (style & USER32.WS_HSCROLL) != 0 && GetBar(handle, USER32.OBJID_HSCROLL, out horizontalInfo);

                if (hasVertical)
                {
                    GetBar(handle, USER32.OBJID_VSCROLL, out verticalInfo);
                    USER32.ScrollStruct.RECT rect = verticalInfo.rcScrollBar;

                    /* The square between two bars belongs to the vertical one. */
                    if (hasHorizontal)
                    {
                        GetBar(handle, USER32.OBJID_HSCROLL, out horizontalInfo);
                        rect.bottom = Math.Max(rect.bottom, horizontalInfo.rcScrollBar.bottom);
                    }

                    this.Place(ref this.vertical, Orientation.Vertical, parent, rect, verticalInfo.rgstate[0], USER32.SB_VERT, isForced);
                }
                else
                    Hide(this.vertical);

                if (hasHorizontal)
                {
                    GetBar(handle, USER32.OBJID_HSCROLL, out horizontalInfo);
                    this.Place(ref this.horizontal, Orientation.Horizontal, parent, horizontalInfo.rcScrollBar, horizontalInfo.rgstate[0], USER32.SB_HORZ, isForced);
                }
                else
                    Hide(this.horizontal);
            }
            catch (EntryPointNotFoundException)
            {
                /* Systems without GetScrollBarInfo keep their native bars. */
            }
            finally
            {
                this.isSyncing = false;
            }
        }


        private static bool GetBar(IntPtr handle, int id, out USER32.ScrollStruct.SCROLLBARINFO info)
        {
            info = new USER32.ScrollStruct.SCROLLBARINFO();
            info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(USER32.ScrollStruct.SCROLLBARINFO));
            if (USER32.GetScrollBarInfo(handle, id, ref info) == false || info.rgstate == null)
                return false;

            int state = info.rgstate[0];
            return (state & (USER32.STATE_SYSTEM_INVISIBLE | USER32.STATE_SYSTEM_OFFSCREEN)) == 0
                && info.rcScrollBar.right > info.rcScrollBar.left
                && info.rcScrollBar.bottom > info.rcScrollBar.top;
        }


        private static void Hide(ScrollOverlayBar bar)
        {
            if (bar != null && bar.IsHandleCreated && USER32.IsWindowVisible(bar.Handle))
                USER32.SetWindowPos(bar.Handle, IntPtr.Zero, 0, 0, 0, 0, USER32.SWP_NOMOVE | USER32.SWP_NOSIZE | USER32.SWP_NOZORDER | USER32.SWP_NOACTIVATE | USER32.SWP_HIDEWINDOW);
        }


        /*
            * Whether the bar is over the target with nothing between them but the target's other bar. Each bar is checked for itself: when
            * the target was raised over both, the vertical bar goes back above it first and the horizontal one must still follow.
        */
        private bool IsJustAbove(ScrollOverlayBar bar)
        {
            IntPtr handle = USER32.GetWindow(this.target.Handle, USER32.GW_HWNDPREV);
            for (int i = 0; i < 2 && handle != IntPtr.Zero; i++)
            {
                if (handle == bar.Handle)
                    return true;

                bool isOtherBar = (this.vertical != null && this.vertical != bar && handle == this.vertical.Handle) || (this.horizontal != null && this.horizontal != bar && handle == this.horizontal.Handle);
                if (isOtherBar == false)
                    return false;

                handle = USER32.GetWindow(handle, USER32.GW_HWNDPREV);
            }

            return false;
        }


        private void Place(ref ScrollOverlayBar bar, Orientation orientation, IntPtr parent, USER32.ScrollStruct.RECT screenRect, int state, int barId, bool isForced)
        {
            if (bar != null && bar.ParentHandle != parent)
            {
                bar.Dispose();
                bar = null;
            }

            if (bar == null)
            {
                bar = new ScrollOverlayBar(this.target, parent, orientation);
                bar.Scroll += Bar_Scroll;
                bar.Create();
                isForced = true;
            }

            USER32.ScrollStruct.RECT rect = screenRect;
            USER32.MapWindowPoints(IntPtr.Zero, parent, ref rect, 2);
            Rectangle bounds = Rectangle.FromLTRB(rect.left, rect.top, rect.right, rect.bottom);

            /* Just above the target, so windows already over the target stay over the bar too. */
            IntPtr above = USER32.GetWindow(this.target.Handle, USER32.GW_HWNDPREV);
            bool isOrdered = this.IsJustAbove(bar);
            bool isVisible = USER32.IsWindowVisible(bar.Handle);

            if (isForced || isOrdered == false || isVisible == false || bar.LastBounds != bounds)
            {
                int flags = USER32.SWP_NOACTIVATE | USER32.SWP_SHOWWINDOW;
                if (isOrdered)
                    flags |= USER32.SWP_NOZORDER;

                USER32.SetWindowPos(bar.Handle, above == IntPtr.Zero ? USER32.HWND_TOP : above, bounds.X, bounds.Y, bounds.Width, bounds.Height, flags);
                bar.LastBounds = bounds;
            }

            Color background = this.target.BackColor;
            bar.overlayBackground = background.A == 255 ? background : Rendering.GetSurfaceColor(this.target);
            bar.Enabled = (state & USER32.STATE_SYSTEM_UNAVAILABLE) == 0 && this.target.Enabled;

            USER32.ScrollStruct.SCROLLINFO info = new USER32.ScrollStruct.SCROLLINFO();
            info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(USER32.ScrollStruct.SCROLLINFO));
            info.fMask = USER32.SIF_ALL;
            if (USER32.GetScrollInfo(this.target.Handle, barId, ref info))
            {
                /* While the thumb is dragged it stays under the pointer, the window catches up on release. */
                int position = bar.IsDragging ? bar.Value : info.nPos;
                bar.SetState(info.nMin, info.nMax, info.nPage <= 0 ? 1 : info.nPage, position);
            }

            if (isForced)
                bar.Invalidate();
        }






        private void Bar_Scroll(object sender, ScrollEventArgs e)
        {
            if (this.target.IsDisposed || this.target.IsHandleCreated == false)
                return;

            bool isVertical = e.ScrollOrientation == ScrollOrientation.VerticalScroll;
            IntPtr handle = this.target.Handle;
            int message = isVertical ? USER32.WM_VSCROLL : USER32.WM_HSCROLL;

            switch (e.Type)
            {
                case ScrollEventType.SmallDecrement:
                    Send(handle, message, USER32.SB_LINEUP, 0);
                    break;
                case ScrollEventType.SmallIncrement:
                    Send(handle, message, USER32.SB_LINEDOWN, 0);
                    break;
                case ScrollEventType.LargeDecrement:
                    Send(handle, message, USER32.SB_PAGEUP, 0);
                    break;
                case ScrollEventType.LargeIncrement:
                    Send(handle, message, USER32.SB_PAGEDOWN, 0);
                    break;
                case ScrollEventType.ThumbTrack:
                    this.ScrollTo(isVertical, e.NewValue, false);
                    break;
                case ScrollEventType.EndScroll:
                    this.ScrollTo(isVertical, e.NewValue, true);
                    break;
            }

            this.Sync(false);
        }


        /*
            * Panels, list views and very long lists read the thumb position from the native bar, which never moved, so they are scrolled another way.
            * Text boxes, list boxes and tree views take it from the message.
        */
        private void ScrollTo(bool isVertical, int position, bool isFinal)
        {
            IntPtr handle = this.target.Handle;
            int message = isVertical ? USER32.WM_VSCROLL : USER32.WM_HSCROLL;

            ScrollableControl scrollable = this.target as ScrollableControl;
            if (scrollable != null && scrollable.AutoScroll)
            {
                Point current = scrollable.AutoScrollPosition;
                scrollable.AutoScrollPosition = isVertical ? new Point(-current.X, position) : new Point(position, -current.Y);
                return;
            }

            ListView listView = this.target as ListView;
            if (listView != null)
            {
                USER32.ScrollStruct.SCROLLINFO info = new USER32.ScrollStruct.SCROLLINFO();
                info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(USER32.ScrollStruct.SCROLLINFO));
                info.fMask = USER32.SIF_POS;
                USER32.GetScrollInfo(handle, isVertical ? USER32.SB_VERT : USER32.SB_HORZ, ref info);

                int delta = position - info.nPos;
                if (delta == 0)
                    return;

                /* A details view scrolls by rows but LVM_SCROLL takes pixels. */
                if (isVertical && listView.View == View.Details && listView.Items.Count > 0)
                    delta *= Math.Max(1, listView.GetItemRect(0).Height);

                USER32.SendMessage(handle, USER32.LVM_SCROLL, isVertical ? IntPtr.Zero : (IntPtr)delta, isVertical ? (IntPtr)delta : IntPtr.Zero);
                return;
            }

            ListBox listBox = this.target as ListBox;
            if (listBox != null && isVertical)
            {
                listBox.TopIndex = position;
                return;
            }

            int bar = isVertical ? USER32.SB_VERT : USER32.SB_HORZ;

            /* A plain edit box scrolls by lines, exactly what its vertical bar counts. */
            if (this.target is TextBox && isVertical)
            {
                int lines = position - GetPosition(handle, bar);
                if (lines != 0)
                    USER32.SendMessage(handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)lines);

                return;
            }

            int clamped = Math.Max(0, Math.Min(0xFFFF, position));
            Send(handle, message, isFinal ? USER32.SB_THUMBPOSITION : USER32.SB_THUMBTRACK, clamped);

            /* Wine's controls, and Windows' past 65535, read the native thumb instead: a line at a time gets there as well. */
            if (GetPosition(handle, bar) != position)
                this.WalkTo(handle, message, bar, position);

            if (isFinal)
                Send(handle, message, USER32.SB_ENDSCROLL, 0);
        }


        private void WalkTo(IntPtr handle, int message, int bar, int position)
        {
            int current = GetPosition(handle, bar);
            if (current == position)
                return;

            /* Edit boxes stop updating their bars while redraw is off, so they are walked visibly. */
            bool isQuiet = (this.target is TextBoxBase) == false;
            if (isQuiet)
                USER32.SendMessage(handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);

            try
            {
                for (int step = 0; step < 10000 && current != position; step++)
                {
                    bool isDown = position > current;
                    Send(handle, message, isDown ? USER32.SB_LINEDOWN : USER32.SB_LINEUP, 0);

                    int next = GetPosition(handle, bar);
                    if (next == current || (isDown ? next > position : next < position))
                        break;

                    current = next;
                }
            }
            finally
            {
                if (isQuiet)
                {
                    USER32.SendMessage(handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                    this.target.Invalidate(true);
                }
            }
        }


        private const int WM_SETREDRAW = 0x000B;
        private const int EM_LINESCROLL = 0x00B6;


        private static int GetPosition(IntPtr handle, int bar)
        {
            USER32.ScrollStruct.SCROLLINFO info = new USER32.ScrollStruct.SCROLLINFO();
            info.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(USER32.ScrollStruct.SCROLLINFO));
            info.fMask = USER32.SIF_POS;
            USER32.GetScrollInfo(handle, bar, ref info);
            return info.nPos;
        }


        private static void Send(IntPtr handle, int message, int code, int position)
        {
            USER32.SendMessage(handle, message, (IntPtr)((position << 16) | (code & 0xFFFF)), IntPtr.Zero);
        }
    }






    /* A LightScrollBar living outside the WinForms control tree, as a bare child window of the target's parent. */
    internal sealed class ScrollOverlayBar : LightScrollBar
    {
        private readonly Control target;
        private readonly IntPtr parentHandle;


        public ScrollOverlayBar(Control target, IntPtr parentHandle, Orientation orientation)
        {
            this.target = target;
            this.parentHandle = parentHandle;
            this.Orientation = orientation;
            this.hidesFullThumb = true;
        }


        public IntPtr ParentHandle
        {
            get { return this.parentHandle; }
        }


        public Rectangle LastBounds { get; set; }


        public void Create()
        {
            this.CreateHandle();
        }


        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.Parent = this.parentHandle;
                parameters.Style = (parameters.Style | USER32.WS_CHILD) & ~USER32.WS_POPUP & ~0x10000000;
                parameters.ExStyle |= USER32.WS_EX_NOPARENTNOTIFY;
                return parameters;
            }
        }


        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color background = this.overlayBackground.IsEmpty ? Theme.Palette.SolidBackgroundBase : this.overlayBackground;
            using (SolidBrush brush = new SolidBrush(background))
            {
                e.Graphics.FillRectangle(brush, this.ClientRectangle);
            }
        }


        /* The wheel scrolls the window by its own amount. */
        protected override void WndProc(ref Message m)
        {
            if ((m.Msg == USER32.WM_MOUSEWHEEL || m.Msg == USER32.WM_MOUSEHWHEEL) && this.target.IsHandleCreated)
            {
                USER32.SendMessage(this.target.Handle, m.Msg, m.WParam, m.LParam);
                return;
            }

            base.WndProc(ref m);
        }
    }
}
