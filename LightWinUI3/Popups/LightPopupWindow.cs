using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

using LightWinUI3.Native;






namespace LightWinUI3
{
    /*
        * A borderless popup drawn entirely by LightWinUI3 and shown as a layered window with per-pixel alpha.
        * That gives smooth rounded corners and a soft shadow on Windows 7 and later, independent of the Windows version.
        * Popups never take focus: the window that opened them keeps the keyboard, keys reach the popup through a message filter.
    */
    [ToolboxItem(false)]
    public abstract class LightPopupWindow : Form
    {
        private static readonly List<LightPopupWindow> openPopups = new List<LightPopupWindow>();
        private static PopupMessageFilter messageFilter = null;

        private Control owner = null;
        private Form ownerForm = null;
        private Size contentSize = Size.Empty;
        private float scale = 1f;
        private bool isOpen = false;


        /* Raised when the popup was hidden, whatever the reason. */
        public event EventHandler PopupClosed;


        protected LightPopupWindow()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.AutoScaleMode = AutoScaleMode.None;
            Theme.Changed += Theme_Changed;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                this.Dismiss();
            }

            base.Dispose(disposing);
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.Redraw();
        }


        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= USER32.WS_EX_LAYERED | USER32.WS_EX_TOOLWINDOW | USER32.WS_EX_NOACTIVATE | USER32.WS_EX_TOPMOST;
                return parameters;
            }
        }


        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }






        /* The popup that opened this one, e.g. the menu of a sub menu. */
        [Browsable(false)]
        public LightPopupWindow ParentPopup { get; set; }


        [Browsable(false)]
        public Control OwnerControl
        {
            get { return this.owner; }
        }


        [Browsable(false)]
        public bool IsOpen
        {
            get { return this.isOpen; }
        }


        /* Light dismiss: clicks outside, Escape and the owner window losing focus close the popup. */
        protected virtual bool IsLightDismiss
        {
            get { return true; }
        }


        /* Whether clicking the owner control closes the popup, or is left to the owner (e.g. a combo box toggling its list). */
        protected virtual bool ClosesOnOwnerClick
        {
            get { return true; }
        }


        /* Popups that don't react to the mouse let every click through, like tool tips. */
        protected virtual bool IsHitTestVisible
        {
            get { return true; }
        }


        protected float ScaleFactor
        {
            get { return this.scale; }
        }


        protected float Dip(float value)
        {
            return value * this.scale;
        }


        protected int DipInt(float value)
        {
            return (int)Math.Round(value * this.scale);
        }


        protected virtual int ShadowMargin
        {
            get { return this.DipInt(12f); }
        }


        protected virtual float CornerRadius
        {
            get { return this.Dip(Rendering.OverlayCornerRadius); }
        }


        protected virtual Color BackgroundColor
        {
            get { return Theme.Palette.FlyoutBackground; }
        }


        protected virtual Color BorderColor
        {
            get { return Theme.Palette.FlyoutStroke; }
        }


        protected Size ContentSize
        {
            get { return this.contentSize; }
        }


        /* Screen bounds of the visible popup, without the shadow around it. */
        public Rectangle ContentScreenBounds
        {
            get
            {
                int margin = this.ShadowMargin;
                return new Rectangle(this.Left + margin, this.Top + margin, this.contentSize.Width, this.contentSize.Height);
            }
        }


        /* Size of the popup content in pixels of the owner's monitor. */
        protected abstract Size MeasureContent();


        /* Paints the content on an opaque background, bounds start at 0, 0. */
        protected abstract void PaintContent(Graphics graphics, Rectangle bounds);






        private void Prepare(Control owner)
        {
            this.owner = owner;
            this.scale = owner == null ? 1f : owner.DeviceDpi / 96f;
            this.contentSize = this.MeasureContent();
        }


        /* Opens the popup with its content's top left corner at the given screen point, kept inside the screen. */
        public void ShowAt(Control owner, Point screenLocation)
        {
            this.Prepare(owner);

            Rectangle screen = Screen.FromPoint(screenLocation).WorkingArea;
            int x = Math.Max(screen.Left, Math.Min(screenLocation.X, screen.Right - this.contentSize.Width));
            int y = Math.Max(screen.Top, Math.Min(screenLocation.Y, screen.Bottom - this.contentSize.Height));

            this.Open(new Point(x, y));
        }


        /* Opens centered above a point on the screen, or below it when there is no room above. */
        public void ShowAbove(Control owner, Point screenAnchor, int gap)
        {
            this.Prepare(owner);

            Rectangle screen = Screen.FromPoint(screenAnchor).WorkingArea;
            int y = screenAnchor.Y - gap - this.contentSize.Height;
            if (y < screen.Top)
                y = screenAnchor.Y + gap;

            int x = Math.Max(screen.Left, Math.Min(screenAnchor.X - this.contentSize.Width / 2, screen.Right - this.contentSize.Width));
            this.Open(new Point(x, y));
        }


        /* Opens below the owner, or above it when there is no room on the screen. */
        public void ShowBelow(Control owner, int gap)
        {
            this.Prepare(owner);

            Rectangle ownerBounds = owner.RectangleToScreen(owner.ClientRectangle);
            Rectangle screen = Screen.FromControl(owner).WorkingArea;
            int y = ownerBounds.Bottom + gap;

            if (y + this.contentSize.Height > screen.Bottom && ownerBounds.Top - gap - this.contentSize.Height >= screen.Top)
                y = ownerBounds.Top - gap - this.contentSize.Height;

            int x = Math.Max(screen.Left, Math.Min(ownerBounds.Left, screen.Right - this.contentSize.Width));
            this.Open(new Point(x, y));
        }


        private void Open(Point contentLocation)
        {
            int margin = this.ShadowMargin;
            this.Bounds = new Rectangle(contentLocation.X - margin, contentLocation.Y - margin, this.contentSize.Width + margin * 2, this.contentSize.Height + margin * 2);

            Form form = this.owner == null ? null : this.owner.FindForm();
            if (form != this.ownerForm)
            {
                this.DetachOwnerForm();
                this.ownerForm = form;

                if (form != null)
                {
                    form.Deactivate += OwnerForm_Changed;
                    form.Move += OwnerForm_Changed;
                    form.Resize += OwnerForm_Changed;
                }
            }

            IntPtr handle = this.Handle;
            this.isOpen = true;
            this.Redraw();

            if (this.Visible == false)
                this.Show();

            if (openPopups.Contains(this) == false)
                openPopups.Add(this);

            if (messageFilter == null)
            {
                messageFilter = new PopupMessageFilter();
                Application.AddMessageFilter(messageFilter);
            }
        }


        private void DetachOwnerForm()
        {
            if (this.ownerForm == null)
                return;

            this.ownerForm.Deactivate -= OwnerForm_Changed;
            this.ownerForm.Move -= OwnerForm_Changed;
            this.ownerForm.Resize -= OwnerForm_Changed;
            this.ownerForm = null;
        }


        private void OwnerForm_Changed(object sender, EventArgs e)
        {
            if (this.IsLightDismiss && this.isOpen)
                DismissAll();
        }


        /* Hides the popup and every popup opened from it. The window is kept for the next time. */
        public void Dismiss()
        {
            foreach (LightPopupWindow child in openPopups.Where(popup => popup.ParentPopup == this).ToArray())
                child.Dismiss();

            if (this.isOpen == false)
                return;

            this.isOpen = false;
            openPopups.Remove(this);

            if (this.IsHandleCreated)
                this.Hide();

            if (openPopups.Count == 0 && messageFilter != null)
            {
                Application.RemoveMessageFilter(messageFilter);
                messageFilter = null;
            }

            this.OnPopupClosed(EventArgs.Empty);
        }


        /* Whether a point on the screen is over an open popup that takes the mouse, e.g. the list of a combo box inside a flyout. */
        internal static bool IsOverOpenPopup(Point screenPoint)
        {
            return openPopups.Any(popup => popup.IsHitTestVisible && popup.ContentScreenBounds.Contains(screenPoint));
        }


        public static void DismissAll()
        {
            foreach (LightPopupWindow popup in openPopups.Where(item => item.IsLightDismiss).ToArray())
                popup.Dismiss();
        }


        protected virtual void OnPopupClosed(EventArgs e)
        {
            EventHandler handler = this.PopupClosed;
            if (handler != null)
                handler(this, e);
        }


        /* Measures again and redraws in place, e.g. after the content changed size. */
        public void Relayout()
        {
            if (this.isOpen == false)
                return;

            Point location = this.ContentScreenBounds.Location;
            this.contentSize = this.MeasureContent();
            this.Open(location);
        }






        /* Renders the popup as it would appear on screen, shadow included, for previews and screenshots. */
        public Bitmap RenderPreview(Control owner)
        {
            this.Prepare(owner);
            return this.RenderBitmap();
        }


        public void Redraw()
        {
            if (this.isOpen == false || this.IsHandleCreated == false)
                return;

            using (Bitmap bitmap = this.RenderBitmap())
            {
                this.UpdateLayered(bitmap);
            }
        }


        private Bitmap RenderBitmap()
        {
            int margin = this.ShadowMargin;
            Size size = this.contentSize;
            Bitmap result = new Bitmap(Math.Max(1, size.Width + margin * 2), Math.Max(1, size.Height + margin * 2), PixelFormat.Format32bppArgb);

            /*
                * Content is drawn on an opaque bitmap first, so GDI text keeps its ClearType quality.
                * It's then cut to the rounded shape with an anti-aliased fill.
            */
            using (Bitmap content = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), PixelFormat.Format32bppRgb))
            {
                using (Graphics graphics = Graphics.FromImage(content))
                {
                    graphics.Clear(this.BackgroundColor);
                    this.PaintContent(graphics, new Rectangle(Point.Empty, size));
                }

                using (Graphics graphics = Graphics.FromImage(result))
                {
                    Rendering.Prepare(graphics);
                    RectangleF bounds = new RectangleF(margin, margin, size.Width, size.Height);
                    float radius = this.CornerRadius;

                    this.PaintShadow(graphics, bounds, radius, margin);

                    using (GraphicsPath path = Rendering.CreateRoundedRectangle(bounds, radius))
                    using (TextureBrush brush = new TextureBrush(content, WrapMode.Clamp))
                    {
                        brush.TranslateTransform(margin, margin);
                        graphics.FillPath(brush, path);
                    }

                    Rendering.DrawRoundedRectangle(graphics, this.BorderColor, bounds, radius, Math.Max(1f, (float)Math.Floor(this.scale)));
                }
            }

            return result;
        }


        /* Layers of faint rounded rectangles add up to a soft shadow, a little stronger below the popup. */
        private void PaintShadow(Graphics graphics, RectangleF bounds, float radius, int margin)
        {
            if (margin <= 0)
                return;

            int strength = Theme.IsDark ? 9 : 5;
            float offset = this.Dip(2f);

            for (int i = margin; i >= 1; i--)
            {
                float progress = 1f - (float)i / margin;
                int alpha = (int)Math.Round(strength * progress * progress);
                if (alpha <= 0)
                    continue;

                RectangleF layer = RectangleF.Inflate(new RectangleF(bounds.X, bounds.Y + offset, bounds.Width, bounds.Height), i * 0.75f, i * 0.75f);
                Rendering.FillRoundedRectangle(graphics, Color.FromArgb(alpha, 0, 0, 0), layer, radius + i * 0.75f);
            }
        }


        private void UpdateLayered(Bitmap bitmap)
        {
            IntPtr screenDc = USER32.GetDC(IntPtr.Zero);
            IntPtr memoryDc = GDI32.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            IntPtr oldBitmap = GDI32.SelectObject(memoryDc, hBitmap);

            try
            {
                USER32.Struct.SIZE size = new USER32.Struct.SIZE();
                size.cx = bitmap.Width;
                size.cy = bitmap.Height;

                USER32.Struct.POINT source = new USER32.Struct.POINT();
                USER32.Struct.POINT destination = new USER32.Struct.POINT();
                destination.x = this.Left;
                destination.y = this.Top;

                USER32.Struct.BLENDFUNCTION blend = new USER32.Struct.BLENDFUNCTION();
                blend.BlendOp = USER32.AC_SRC_OVER;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = USER32.AC_SRC_ALPHA;

                USER32.UpdateLayeredWindow(this.Handle, screenDc, ref destination, ref size, memoryDc, ref source, 0, ref blend, USER32.ULW_ALPHA);
            }
            finally
            {
                GDI32.SelectObject(memoryDc, oldBitmap);
                GDI32.DeleteObject(hBitmap);
                GDI32.DeleteDC(memoryDc);
                USER32.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }






        protected override void WndProc(ref Message m)
        {
            if (m.Msg == USER32.WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(USER32.MA_NOACTIVATE);
                return;
            }

            if (m.Msg == USER32.WM_NCHITTEST)
            {
                /* The shadow and hit test invisible popups let the mouse through to whatever is below. */
                Point point = new Point((short)(m.LParam.ToInt64() & 0xFFFF), (short)((m.LParam.ToInt64() >> 16) & 0xFFFF));
                if (this.IsHitTestVisible == false || this.ContentScreenBounds.Contains(point) == false)
                {
                    m.Result = new IntPtr(USER32.HTTRANSPARENT);
                    return;
                }
            }

            base.WndProc(ref m);
        }


        private Point ToContent(Point point)
        {
            int margin = this.ShadowMargin;
            return new Point(point.X - margin, point.Y - margin);
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            this.OnContentMouseMove(this.ToContent(e.Location));
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.OnContentMouseDown(this.ToContent(e.Location), e.Button);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.OnContentMouseUp(this.ToContent(e.Location), e.Button);
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.OnContentMouseLeave();
        }


        protected virtual void OnContentMouseMove(Point point)
        {
        }


        protected virtual void OnContentMouseDown(Point point, MouseButtons button)
        {
        }


        protected virtual void OnContentMouseUp(Point point, MouseButtons button)
        {
        }


        protected virtual void OnContentMouseLeave()
        {
        }


        protected virtual void OnContentMouseWheel(int delta)
        {
        }


        /* Returns true when the key was used by the popup, it then doesn't reach the focused control. */
        protected virtual bool ProcessPopupKey(Keys keyData)
        {
            if (keyData == Keys.Escape && this.IsLightDismiss)
            {
                this.Dismiss();
                return true;
            }

            return false;
        }






        /* Watches the whole application while popups are open: outside clicks, keys and the mouse wheel. */
        private sealed class PopupMessageFilter : IMessageFilter
        {
            public bool PreFilterMessage(ref Message m)
            {
                switch (m.Msg)
                {
                    case USER32.WM_LBUTTONDOWN:
                    case USER32.WM_RBUTTONDOWN:
                    case USER32.WM_MBUTTONDOWN:
                    case USER32.WM_NCLBUTTONDOWN:
                    case USER32.WM_NCRBUTTONDOWN:
                        this.HandleClick();
                        return false;

                    case USER32.WM_KEYDOWN:
                    case USER32.WM_SYSKEYDOWN:
                        return this.HandleKey((Keys)m.WParam.ToInt32() | Control.ModifierKeys);

                    case USER32.WM_MOUSEWHEEL:
                        return this.HandleWheel((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
                }

                return false;
            }


            private void HandleClick()
            {
                Point cursor = Cursor.Position;

                if (openPopups.Any(popup => popup.IsHitTestVisible && popup.ContentScreenBounds.Contains(cursor)))
                    return;

                foreach (LightPopupWindow popup in openPopups.Where(item => item.IsLightDismiss).ToArray())
                {
                    bool isOnOwner = popup.owner != null && popup.owner.IsHandleCreated && popup.owner.RectangleToScreen(popup.owner.ClientRectangle).Contains(cursor);
                    if (isOnOwner && popup.ClosesOnOwnerClick == false)
                        continue;

                    popup.Dismiss();
                }
            }


            /* The most recently opened popup gets the keys first, e.g. a sub menu before its parent menu. */
            private bool HandleKey(Keys keyData)
            {
                for (int i = openPopups.Count - 1; i >= 0; i--)
                {
                    if (openPopups[i].IsLightDismiss)
                        return openPopups[i].ProcessPopupKey(keyData);
                }

                return false;
            }


            private bool HandleWheel(int delta)
            {
                Point cursor = Cursor.Position;
                LightPopupWindow target = openPopups.LastOrDefault(popup => popup.IsHitTestVisible && popup.ContentScreenBounds.Contains(cursor));

                if (target == null)
                    return false;

                target.OnContentMouseWheel(delta);
                return true;
            }
        }
    }
}
