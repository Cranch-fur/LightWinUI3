using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* Where a LightFlyout opens next to its target, the values of the WinUI FlyoutPlacementMode it has. */
    public enum FlyoutPlacementMode
    {
        Auto,
        Top,
        Bottom,
        Left,
        Right,
        TopEdgeAlignedLeft,
        TopEdgeAlignedRight,
        BottomEdgeAlignedLeft,
        BottomEdgeAlignedRight,
    }






    /* The surface of a flyout: the WinUI flyout background with its outline, holding the content with padding around it. */
    [ToolboxItem(false)]
    internal sealed class LightFlyoutPresenter : Panel, ILightSurface
    {
        private readonly FlyoutColors colors;


        public LightFlyoutPresenter(FlyoutColors colors)
        {
            this.colors = colors;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.BackColor = this.SurfaceColor;
            Theme.Changed += Theme_Changed;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Theme.Changed -= Theme_Changed;

            base.Dispose(disposing);
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
        }


        public void ApplyColors()
        {
            this.BackColor = this.SurfaceColor;
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.BackColor);
            this.Invalidate(true);
        }


        public Color SurfaceColor
        {
            get
            {
                Color theme = Theme.Palette.FlyoutBackground;
                return Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(true), theme), theme);
            }
        }


        public Color BorderColor
        {
            get { return Rendering.Compose(this.colors.Border.Resolve(ColorStates.ForSurface(true), Theme.Palette.FlyoutStroke), this.SurfaceColor); }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            using (Pen pen = new Pen(this.BorderColor, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }

            base.OnPaint(e);
        }
    }






    /* The window of a flyout: rounded like the WinUI flyouts on Windows 11, and kept open while a popup opened from its content is clicked. */
    [ToolboxItem(false)]
    internal sealed class LightFlyoutDropDown : LightDropDown
    {
        public LightFlyoutDropDown(Control content) : base(content)
        {
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyWindowFrame(this.Handle, false);
        }


        protected override void OnClosing(ToolStripDropDownClosingEventArgs e)
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && LightPopupWindow.IsOverOpenPopup(Cursor.Position))
                e.Cancel = true;

            base.OnClosing(e);
        }
    }






    /*
        * A popup that holds any controls, opened next to a target control, the WinUI Flyout. Clicks outside and Escape close it.
        * Put the controls on a panel of the form and pick it as Content, then turn on "ShowsFlyout on ..." for the controls that open it,
        * or call ShowAt yourself. The panel is hidden on the form while the program runs and moves into the flyout when it opens.
    */
    [ToolboxBitmap(typeof(ContextMenuStrip))]
    [DefaultProperty("Content")]
    [DefaultEvent("Opening")]
    [ProvideProperty("ShowsFlyout", typeof(Control))]
    public class LightFlyout : Component, IExtenderProvider
    {
        private readonly HashSet<Control> attachedControls = new HashSet<Control>();
        private readonly FlyoutColors colors = new FlyoutColors();
        private Control content = null;
        private Control contentParent = null;
        private int contentIndex = -1;
        private LightFlyoutPresenter presenter = null;
        private LightFlyoutDropDown dropDown = null;
        private FlyoutPlacementMode placement = FlyoutPlacementMode.Auto;
        private Padding contentPadding = new Padding(16);
        private Color contentBackColor = Color.Empty;
        private Control closedTarget = null;
        private int closedTick = 0;


        [Category("Data")]
        [Description("The control shown inside the flyout, usually a panel holding the others. It's hidden on the form while the program runs.")]
        [DefaultValue(null)]
        public Control Content
        {
            get { return this.content; }
            set
            {
                if (this.content == value)
                    return;

                this.Hide();
                this.RestoreContent();
                this.content = value;

                if (value != null && this.IsDesignMode == false)
                    value.Visible = false;
            }
        }


        [Category("Layout")]
        [Description("Where the flyout opens beside its target. Auto opens it below, or above when there is no room on the screen.")]
        [DefaultValue(FlyoutPlacementMode.Auto)]
        public FlyoutPlacementMode Placement
        {
            get { return this.placement; }
            set { this.placement = value; }
        }


        [Category("Layout")]
        [Description("Space between the edge of the flyout and its content. WinUI flyouts keep 16 pixels.")]
        public Padding ContentPadding
        {
            get { return this.contentPadding; }
            set { this.contentPadding = value; }
        }


        private bool ShouldSerializeContentPadding()
        {
            return this.contentPadding != new Padding(16);
        }


        private void ResetContentPadding()
        {
            this.contentPadding = new Padding(16);
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FlyoutColors Colors
        {
            get { return this.colors; }
        }


        /* The control the flyout was opened from. */
        [Browsable(false)]
        public Control Target { get; private set; }


        [Browsable(false)]
        public bool IsOpen
        {
            get { return this.dropDown != null && this.dropDown.Visible; }
        }


        /* Raised before the flyout opens, set Cancel to keep it closed or fill in the content. */
        [Category("Behavior")]
        public event CancelEventHandler Opening;


        [Category("Behavior")]
        public event EventHandler Opened;


        [Category("Behavior")]
        public event EventHandler Closed;


        public LightFlyout()
        {
            this.colors.Changed += Colors_Changed;
        }


        public LightFlyout(IContainer container) : this()
        {
            container.Add(this);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (Control control in this.attachedControls.ToArray())
                    this.SetShowsFlyout(control, false);

                this.Hide();
                this.RestoreContent();

                if (this.dropDown != null)
                    this.dropDown.Dispose();

                if (this.presenter != null)
                    this.presenter.Dispose();
            }

            base.Dispose(disposing);
        }


        private bool IsDesignMode
        {
            get { return this.Site != null && this.Site.DesignMode; }
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            if (this.presenter != null)
                this.presenter.ApplyColors();
        }






        public bool CanExtend(object extendee)
        {
            return extendee is Control && (extendee is Form) == false;
        }


        [DefaultValue(false)]
        [Category("Behavior")]
        [Description("Whether clicking the control, or pressing Enter or Space on it, opens this flyout beside it.")]
        public bool GetShowsFlyout(Control control)
        {
            return this.attachedControls.Contains(control);
        }


        public void SetShowsFlyout(Control control, bool value)
        {
            if (value == this.attachedControls.Contains(control))
                return;

            if (value)
            {
                this.attachedControls.Add(control);
                control.Click += Control_Click;
            }
            else
            {
                this.attachedControls.Remove(control);
                control.Click -= Control_Click;
            }
        }


        private void Control_Click(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            if (this.IsOpen && this.Target == control)
                this.Hide();
            else if (this.WasJustClosedFrom(control) == false)
                this.ShowAt(control);
        }


        /*
            * Pressing the target while the flyout is open closes it before the click arrives, the click must not open it again.
            * True right after the flyout closed because the pointer pressed on that target.
        */
        internal bool WasJustClosedFrom(Control target)
        {
            return this.closedTarget == target && unchecked(Environment.TickCount - this.closedTick) < 300;
        }






        public void ShowAt(Control target)
        {
            this.ShowAt(target, this.placement);
        }


        /* Opens the flyout beside the target, kept inside the screen. */
        public void ShowAt(Control target, FlyoutPlacementMode placementMode)
        {
            if (target == null || this.content == null || this.IsDesignMode)
                return;

            CancelEventArgs args = new CancelEventArgs();
            CancelEventHandler opening = this.Opening;
            if (opening != null)
                opening(this, args);

            if (args.Cancel)
                return;

            if (this.IsOpen)
                this.dropDown.Close(ToolStripDropDownCloseReason.CloseCalled);

            this.Target = target;
            this.HostContent(target);

            Size size = this.presenter.Size;
            this.dropDown.ResizeTo(size);
            this.dropDown.Show(this.GetLocation(target, placementMode, size));
            if (this.content.SelectNextControl(null, true, true, true, false) == false)
                this.content.Focus();

            EventHandler opened = this.Opened;
            if (opened != null)
                opened(this, EventArgs.Empty);
        }


        public void Hide()
        {
            if (this.IsOpen)
                this.dropDown.Close(ToolStripDropDownCloseReason.CloseCalled);
        }


        /* Moves the content from the form into the presenter, sized to the content with ContentPadding around it. */
        private void HostContent(Control target)
        {
            float scale = target.DeviceDpi / 96f;

            if (this.presenter == null)
            {
                this.presenter = new LightFlyoutPresenter(this.colors);
                this.dropDown = new LightFlyoutDropDown(this.presenter);
                this.dropDown.Closed += DropDown_Closed;
            }

            if (this.content.Parent != this.presenter)
            {
                this.contentParent = this.content.Parent;
                this.contentIndex = this.contentParent == null ? -1 : this.contentParent.Controls.GetChildIndex(this.content);

                if (this.contentParent != null)
                    this.contentParent.Controls.Remove(this.content);

                this.presenter.Controls.Add(this.content);
            }

            this.MatchContentBackground(this.presenter);

            Padding padding = new Padding((int)Math.Round(this.contentPadding.Left * scale), (int)Math.Round(this.contentPadding.Top * scale), (int)Math.Round(this.contentPadding.Right * scale), (int)Math.Round(this.contentPadding.Bottom * scale));
            this.content.Location = new Point(padding.Left, padding.Top);
            this.content.Visible = true;
            this.presenter.Size = new Size(this.content.Width + padding.Horizontal, this.content.Height + padding.Vertical);
            this.presenter.ApplyColors();
        }


        /* The content goes back to the form it came from, hidden, when the flyout is disposed or gets another content. */
        private void RestoreContent()
        {
            if (this.content == null || this.presenter == null || this.content.Parent != this.presenter)
                return;

            this.presenter.Controls.Remove(this.content);
            this.content.Visible = false;
            this.RestoreContentBackground();

            if (this.contentParent != null && this.contentParent.IsDisposed == false)
            {
                this.contentParent.Controls.Add(this.content);
                if (this.contentIndex >= 0)
                    this.contentParent.Controls.SetChildIndex(this.content, this.contentIndex);
            }

            this.contentParent = null;
        }


        /*
            * A panel without a background of its own, like a plain Panel, takes the flyout's while it's inside, so it doesn't show as a grey box.
            * LightWinUI3 surfaces and transparent controls are left as they are.
        */
        private void MatchContentBackground(LightFlyoutPresenter host)
        {
            if (this.content is ILightSurface || this.content.BackColor.A < 255)
                return;

            if (this.contentBackColor.IsEmpty)
                this.contentBackColor = this.content.BackColor;

            this.content.BackColor = host.SurfaceColor;
        }


        private void RestoreContentBackground()
        {
            if (this.contentBackColor.IsEmpty)
                return;

            this.content.BackColor = this.contentBackColor;
            this.contentBackColor = Color.Empty;
        }


        private void DropDown_Closed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            bool isOnTarget = this.Target != null && this.Target.IsHandleCreated && this.Target.RectangleToScreen(this.Target.ClientRectangle).Contains(Cursor.Position);
            this.closedTarget = e.CloseReason == ToolStripDropDownCloseReason.AppClicked && isOnTarget ? this.Target : null;
            this.closedTick = Environment.TickCount;

            EventHandler handler = this.Closed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }


        /* The screen position for the placement, turned to the other side of the target when that side has no room. */
        private Point GetLocation(Control target, FlyoutPlacementMode mode, Size size)
        {
            Rectangle anchor = target.RectangleToScreen(target.ClientRectangle);
            Rectangle screen = Screen.FromControl(target).WorkingArea;
            int gap = (int)Math.Round(4 * target.DeviceDpi / 96f);
            int centerX = anchor.Left + (anchor.Width - size.Width) / 2;
            int centerY = anchor.Top + (anchor.Height - size.Height) / 2;
            int below = anchor.Bottom + gap;
            int above = anchor.Top - gap - size.Height;
            bool hasRoomBelow = below + size.Height <= screen.Bottom;
            bool hasRoomAbove = above >= screen.Top;
            Point location;

            switch (mode)
            {
                case FlyoutPlacementMode.Top:
                    location = new Point(centerX, hasRoomAbove || hasRoomBelow == false ? above : below);
                    break;
                case FlyoutPlacementMode.Bottom:
                    location = new Point(centerX, hasRoomBelow || hasRoomAbove == false ? below : above);
                    break;
                case FlyoutPlacementMode.TopEdgeAlignedLeft:
                    location = new Point(anchor.Left, hasRoomAbove || hasRoomBelow == false ? above : below);
                    break;
                case FlyoutPlacementMode.TopEdgeAlignedRight:
                    location = new Point(anchor.Right - size.Width, hasRoomAbove || hasRoomBelow == false ? above : below);
                    break;
                case FlyoutPlacementMode.BottomEdgeAlignedRight:
                    location = new Point(anchor.Right - size.Width, hasRoomBelow || hasRoomAbove == false ? below : above);
                    break;
                case FlyoutPlacementMode.Left:
                    {
                        int left = anchor.Left - gap - size.Width;
                        location = new Point(left >= screen.Left ? left : anchor.Right + gap, centerY);
                        break;
                    }
                case FlyoutPlacementMode.Right:
                    {
                        int right = anchor.Right + gap;
                        location = new Point(right + size.Width <= screen.Right ? right : anchor.Left - gap - size.Width, centerY);
                        break;
                    }
                default:
                    location = new Point(anchor.Left, hasRoomBelow || hasRoomAbove == false ? below : above);
                    break;
            }

            int x = Math.Max(screen.Left, Math.Min(location.X, screen.Right - size.Width));
            int y = Math.Max(screen.Top, Math.Min(location.Y, screen.Bottom - size.Height));
            return new Point(x, y);
        }






        /*
            * The flyout as it would appear on screen, rounded corners and shadow included, for previews and screenshots.
            * The content is lent to a presenter on the owner for the capture and given back afterwards.
        */
        public Bitmap RenderPreview(Control owner)
        {
            if (this.content == null)
                throw new InvalidOperationException("The flyout has no Content.");

            float scale = owner.DeviceDpi / 96f;
            Control parent = this.content.Parent;
            int index = parent == null ? -1 : parent.Controls.GetChildIndex(this.content);
            Point location = this.content.Location;
            bool wasVisible = this.content.Visible;

            using (LightFlyoutPresenter preview = new LightFlyoutPresenter(this.colors))
            {
                Padding padding = new Padding((int)Math.Round(this.contentPadding.Left * scale), (int)Math.Round(this.contentPadding.Top * scale), (int)Math.Round(this.contentPadding.Right * scale), (int)Math.Round(this.contentPadding.Bottom * scale));
                preview.Size = new Size(this.content.Width + padding.Horizontal, this.content.Height + padding.Vertical);
                preview.Location = new Point(0, 0);
                owner.Controls.Add(preview);

                try
                {
                    if (parent != null)
                        parent.Controls.Remove(this.content);

                    preview.Controls.Add(this.content);
                    this.MatchContentBackground(preview);
                    this.content.Location = new Point(padding.Left, padding.Top);
                    this.content.Visible = true;
                    preview.ApplyColors();
                    preview.CreateControl();
                    Application.DoEvents();

                    using (Bitmap surface = new Bitmap(preview.Width, preview.Height))
                    {
                        preview.DrawToBitmap(surface, new Rectangle(Point.Empty, surface.Size));
                        return ComposePreview(surface, preview.BorderColor, scale);
                    }
                }
                finally
                {
                    preview.Controls.Remove(this.content);
                    this.RestoreContentBackground();
                    owner.Controls.Remove(preview);
                    this.content.Location = location;
                    this.content.Visible = wasVisible;

                    if (parent != null && parent.IsDisposed == false)
                    {
                        parent.Controls.Add(this.content);
                        if (index >= 0)
                            parent.Controls.SetChildIndex(this.content, index);
                    }
                }
            }
        }


        /* Cuts a captured surface to the rounded flyout shape and puts the soft shadow of the LightWinUI3 popups around it. */
        internal static Bitmap ComposePreview(Bitmap surface, Color border, float scale)
        {
            int margin = (int)Math.Round(12f * scale);
            float radius = Rendering.OverlayCornerRadius * scale;
            Bitmap result = new Bitmap(surface.Width + margin * 2, surface.Height + margin * 2, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(result))
            {
                Rendering.Prepare(graphics);
                RectangleF bounds = new RectangleF(margin, margin, surface.Width, surface.Height);

                int strength = Theme.IsDark ? 9 : 5;
                for (int i = margin; i >= 1; i--)
                {
                    float progress = 1f - (float)i / margin;
                    int alpha = (int)Math.Round(strength * progress * progress);
                    if (alpha <= 0)
                        continue;

                    RectangleF layer = RectangleF.Inflate(new RectangleF(bounds.X, bounds.Y + 2f * scale, bounds.Width, bounds.Height), i * 0.75f, i * 0.75f);
                    Rendering.FillRoundedRectangle(graphics, Color.FromArgb(alpha, 0, 0, 0), layer, radius + i * 0.75f);
                }

                using (GraphicsPath path = Rendering.CreateRoundedRectangle(bounds, radius))
                using (TextureBrush brush = new TextureBrush(surface, WrapMode.Clamp))
                {
                    brush.TranslateTransform(margin, margin);
                    graphics.FillPath(brush, path);
                }

                Rendering.DrawRoundedRectangle(graphics, border, bounds, radius, Math.Max(1f, (float)Math.Floor(scale)));
            }

            return result;
        }
    }
}
