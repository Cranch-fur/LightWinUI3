using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;






namespace LightWinUI3
{
    public enum SurfaceLevel
    {
        Base,
        Secondary,
        Tertiary,
        Layer,
    }






    /* A plain background panel in one of the window background colors. */
    [ToolboxBitmap(typeof(Panel))]
    public class LightPanel : Panel, ILightSurface
    {
        [Category("Appearance")]
        [Description("A font family from the project's .ttf, .otf or .ttc files: Build Action \"Embedded resource\", the Resources page of the project properties, or a Fonts folder next to the program. Used instead of Font's family, Font's size and style still count. Empty uses Font as it is.")]
        [DefaultValue("")]
        [TypeConverter(typeof(ResourceFontConverter))]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string ResourceFont
        {
            get { return ResourceFonts.GetFamily(this); }
            set { ResourceFonts.SetFamily(this, value); }
        }


        /* Declared here so the designer asks this class whether to write Font (it looks for ShouldSerializeFont beside the property). */
        public override Font Font
        {
            get { return base.Font; }
            set { base.Font = value; }
        }


        /* The font ResourceFont put in isn't written into the designer's code, ResourceFont puts it back. */
        internal bool ShouldSerializeFont()
        {
            return ResourceFonts.ShouldSerializeFont(this);
        }

        private SurfaceLevel level = SurfaceLevel.Base;
        private readonly PanelColors colors = new PanelColors();
        private readonly DesignEnabledTracker designTracker;


        [Category("Appearance")]
        [Description("Base is the window background, Layer the slightly lighter area behind page content.")]
        [DefaultValue(SurfaceLevel.Base)]
        public SurfaceLevel Level
        {
            get { return this.level; }
            set
            {
                this.level = value;
                this.ApplyColors();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public override Color BackColor
        {
            get { return base.BackColor; }
            set { base.BackColor = value; }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public PanelColors Colors
        {
            get { return this.colors; }
        }


        public LightPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            this.ApplyColors();
            this.designTracker = new DesignEnabledTracker(this, this.DesignEnabled_Changed);
            Theme.Changed += Theme_Changed;
            this.colors.Changed += Colors_Changed;
        }


        /* Controls inside compose their colors over this surface, so the whole theme is applied again. */
        private void Colors_Changed(object sender, EventArgs e)
        {
            Theme.Refresh();
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                this.designTracker.Detach();
            }

            base.Dispose(disposing);
        }


        public override ISite Site
        {
            get { return base.Site; }
            set
            {
                base.Site = value;
                this.designTracker.Attach(value);
            }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            Theme.ApplyNativeTheme(this);
        }


        private void DesignEnabled_Changed()
        {
            this.ApplyColors();
            this.Invalidate(true);
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyNativeTheme(this);
        }


        public Color SurfaceColor
        {
            get
            {
                Palette palette = Theme.Palette;
                Color theme;

                switch (this.level)
                {
                    case SurfaceLevel.Secondary:
                        theme = palette.SolidBackgroundSecondary;
                        break;
                    case SurfaceLevel.Tertiary:
                        theme = palette.SolidBackgroundTertiary;
                        break;
                    case SurfaceLevel.Layer:
                        theme = Rendering.Compose(palette.LayerFill, palette.SolidBackgroundBase);
                        break;
                    default:
                        theme = palette.SolidBackgroundBase;
                        break;
                }

                return Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(DesignTime.IsEnabled(this)), theme), theme);
            }
        }


        private void ApplyColors()
        {
            this.BackColor = this.SurfaceColor;
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.BackColor);
            this.Invalidate(true);
        }
    }






    /* GroupBox in the WinUI card look: a rounded, slightly raised area with an optional header. */
    [ToolboxBitmap(typeof(GroupBox))]
    public class LightCard : Panel, ILightSurface
    {
        [Category("Appearance")]
        [Description("A font family from the project's .ttf, .otf or .ttc files: Build Action \"Embedded resource\", the Resources page of the project properties, or a Fonts folder next to the program. Used instead of Font's family, Font's size and style still count. Empty uses Font as it is.")]
        [DefaultValue("")]
        [TypeConverter(typeof(ResourceFontConverter))]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string ResourceFont
        {
            get { return ResourceFonts.GetFamily(this); }
            set { ResourceFonts.SetFamily(this, value); }
        }


        /* Declared here so the designer asks this class whether to write Font (it looks for ShouldSerializeFont beside the property). */
        public override Font Font
        {
            get { return base.Font; }
            set { base.Font = value; }
        }


        /* The font ResourceFont put in isn't written into the designer's code, ResourceFont puts it back. */
        internal bool ShouldSerializeFont()
        {
            return ResourceFonts.ShouldSerializeFont(this);
        }

        private ControlSizing sizing = ControlSizing.Legacy;
        private string header = "";
        private TextStyle headerStyle = TextStyle.Subtitle;
        private readonly CardColors colors;
        private readonly DesignEnabledTracker designTracker;


        [Category("Appearance")]
        [Description("Title shown at the top of the card, leave empty for none.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string Header
        {
            get { return this.header; }
            set
            {
                this.header = value ?? "";
                this.PerformLayout();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Text style of the header.")]
        [DefaultValue(TextStyle.Subtitle)]
        public TextStyle HeaderStyle
        {
            get { return this.headerStyle; }
            set
            {
                this.headerStyle = value;
                this.PerformLayout();
                this.Invalidate();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public override Color BackColor
        {
            get { return base.BackColor; }
            set { base.BackColor = value; }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public CardColors Colors
        {
            get { return this.colors; }
        }


        public LightCard()
        {
            this.colors = this.CreateColors();
            this.colors.Changed += Colors_Changed;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            this.Padding = new Padding(16);
            this.designTracker = new DesignEnabledTracker(this, this.DesignEnabled_Changed);
            Theme.Changed += Theme_Changed;
        }


        /* Expanders bring their own colors with the extra header parts. */
        protected virtual CardColors CreateColors()
        {
            return new CardColors();
        }


        /* Controls inside compose their colors over this surface, so the whole theme is applied again. */
        private void Colors_Changed(object sender, EventArgs e)
        {
            Theme.Refresh();
        }


        /* Legacy sizes the card like a WinForms Panel, Modern like a WinUI 3 card. */
        [Category("Layout")]
        [Description("Legacy starts the card at the size of a WinForms Panel, 200 by 100 pixels. Modern starts it at 320 by 200 pixels. A card placed from the Toolbox starts Modern, one created in code starts Legacy.")]
        [RefreshProperties(RefreshProperties.All)]
        public ControlSizing Sizing
        {
            get { return this.sizing; }
            set
            {
                if (this.sizing == value)
                    return;

                Size oldDefault = this.DefaultSize;
                this.sizing = value;
                Size newDefault = this.DefaultSize;

                int width = this.Width == oldDefault.Width ? newDefault.Width : this.Width;
                int height = this.Height == oldDefault.Height ? newDefault.Height : this.Height;
                this.Size = new Size(width, height);
                this.Invalidate();
            }
        }


        /* Always written, so a card placed as Modern and one kept Legacy both open the way they were saved. */
        private bool ShouldSerializeSizing()
        {
            return true;
        }


        protected override Size DefaultSize
        {
            get { return this.sizing == ControlSizing.Modern ? new Size(320, 200) : new Size(200, 100); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                this.designTracker.Detach();
            }

            base.Dispose(disposing);
        }


        public override ISite Site
        {
            get { return base.Site; }
            set
            {
                base.Site = value;
                this.designTracker.Attach(value);

                if (DesignTime.IsPlacedInDesigner(value))
                    this.Sizing = ControlSizing.Modern;
            }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.SurfaceColor);
            this.Invalidate(true);
        }


        private void DesignEnabled_Changed()
        {
            this.Invalidate(true);
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.SurfaceColor);
        }


        protected float ScaleFactor
        {
            get { return this.DeviceDpi / 96f; }
        }


        public Color SurfaceColor
        {
            get { return Rendering.Compose(this.CardFill, Rendering.GetSurfaceColor(this.Parent)); }
        }


        protected Color CardFill
        {
            get { return this.colors.Fill.Resolve(ColorStates.ForSurface(DesignTime.IsEnabled(this)), Theme.Palette.CardBackground); }
        }


        protected Color CardText
        {
            get { return this.colors.Text.Resolve(ColorStates.ForSurface(DesignTime.IsEnabled(this)), DesignTime.IsEnabled(this) ? Theme.Palette.TextPrimary : Theme.Palette.TextDisabled); }
        }


        /* Height taken by the header, children are laid out below it. */
        protected virtual int HeaderHeight
        {
            get
            {
                if (this.header.Length == 0)
                    return 0;

                return Rendering.MeasureText(this.header, ResourceFonts.Resolve(this, Typography.GetFont(this.headerStyle))).Height + (int)Math.Round(12 * this.ScaleFactor);
            }
        }


        public override Rectangle DisplayRectangle
        {
            get
            {
                Rectangle rect = base.DisplayRectangle;
                int header = this.HeaderHeight;
                return new Rectangle(rect.X, rect.Y + header, rect.Width, Math.Max(0, rect.Height - header));
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = Rendering.OverlayCornerRadius * scale;

            Rendering.FillRoundedRectangle(graphics, this.CardFill, bounds, radius);
            Rendering.DrawRoundedRectangle(graphics, this.colors.Border.Resolve(ColorStates.ForSurface(DesignTime.IsEnabled(this)), palette.CardStroke), bounds, radius, Math.Max(1f, scale));

            this.PaintHeader(graphics);
            base.OnPaint(e);
        }


        protected virtual void PaintHeader(Graphics graphics)
        {
            if (this.header.Length == 0)
                return;

            Rectangle headerRect = new Rectangle(this.Padding.Left, this.Padding.Top, this.Width - this.Padding.Horizontal, this.HeaderHeight);
            Rendering.DrawText(graphics, this.header, ResourceFonts.Resolve(this, Typography.GetFont(this.headerStyle)), headerRect, this.CardText, this.SurfaceColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }






    /* A card whose content folds away behind its header. */
    [ToolboxBitmap(typeof(GroupBox))]
    public class LightExpander : LightCard
    {
        private bool isExpanded = true;
        private int expandedHeight = 200;
        private bool isHeaderHot = false;
        private bool isHeaderPressed = false;


        [Category("Appearance")]
        [Description("Whether the content is shown.")]
        [DefaultValue(true)]
        public bool IsExpanded
        {
            get { return this.isExpanded; }
            set
            {
                if (this.isExpanded == value)
                    return;

                if (value == false)
                    this.expandedHeight = this.Height;

                this.isExpanded = value;
                this.Height = value ? this.expandedHeight : this.CollapsedHeight;
                this.Invalidate();
                this.OnExpandedChanged(EventArgs.Empty);
            }
        }


        [Category("Behavior")]
        public event EventHandler ExpandedChanged;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public new ExpanderColors Colors
        {
            get { return (ExpanderColors)base.Colors; }
        }


        public LightExpander()
        {
            this.HeaderStyle = TextStyle.Body;
            this.Header = "Expander";
            this.Cursor = Cursors.Default;
        }


        protected override CardColors CreateColors()
        {
            return new ExpanderColors();
        }


        protected virtual void OnExpandedChanged(EventArgs e)
        {
            EventHandler handler = this.ExpandedChanged;
            if (handler != null)
                handler(this, e);
        }


        private int CollapsedHeight
        {
            get { return (int)Math.Round(48 * this.ScaleFactor); }
        }


        protected override int HeaderHeight
        {
            get { return this.CollapsedHeight - this.Padding.Top + (int)Math.Round(8 * this.ScaleFactor); }
        }


        private Rectangle HeaderBounds
        {
            get { return new Rectangle(0, 0, this.Width, this.CollapsedHeight); }
        }


        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (this.isExpanded == false)
                height = this.CollapsedHeight;

            base.SetBoundsCore(x, y, width, height, specified);
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool isHot = this.HeaderBounds.Contains(e.Location);
            if (isHot != this.isHeaderHot)
            {
                this.isHeaderHot = isHot;
                this.Invalidate(this.HeaderBounds);
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.isHeaderHot = false;
            this.isHeaderPressed = false;
            this.Invalidate(this.HeaderBounds);
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left && this.HeaderBounds.Contains(e.Location))
            {
                this.isHeaderPressed = true;
                this.Invalidate(this.HeaderBounds);
            }
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (this.isHeaderPressed && this.HeaderBounds.Contains(e.Location))
                this.IsExpanded = !this.isExpanded;

            this.isHeaderPressed = false;
            this.Invalidate(this.HeaderBounds);
        }


        protected override void PaintHeader(Graphics graphics)
        {
            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            Rectangle header = this.HeaderBounds;

            ExpanderColors colors = this.Colors;
            ColorState surfaceState = ColorStates.ForSurface(DesignTime.IsEnabled(this));
            Color fill = this.isHeaderPressed ? palette.SubtleFillTertiary : this.isHeaderHot ? palette.SubtleFillSecondary : Color.Transparent;
            fill = colors.HeaderFill.Resolve(ColorStates.ForButton(DesignTime.IsEnabled(this), this.isHeaderPressed, this.isHeaderHot), fill);
            Rendering.FillRoundedRectangle(graphics, fill, new RectangleF(header.X, header.Y, header.Width, header.Height), Rendering.OverlayCornerRadius * scale);

            if (this.isExpanded)
            {
                using (Pen pen = new Pen(colors.Divider.Resolve(surfaceState, palette.CardStroke), Math.Max(1f, scale)))
                {
                    graphics.DrawLine(pen, 0, header.Bottom, this.Width, header.Bottom);
                }
            }

            Color background = Rendering.Compose(fill, this.SurfaceColor);
            Rectangle textRect = new Rectangle(this.Padding.Left, 0, this.Width - this.Padding.Horizontal - (int)(32 * scale), header.Height);
            Rendering.DrawText(graphics, this.Header, ResourceFonts.Resolve(this, Typography.GetFont(this.HeaderStyle)), textRect, this.CardText, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            PointF center = new PointF(this.Width - 24f * scale, header.Height / 2f);
            Rendering.DrawChevron(graphics, center, 10f * scale, this.isExpanded ? ChevronDirection.Up : ChevronDirection.Down, Rendering.Compose(colors.Glyph.Resolve(surfaceState, palette.TextSecondary), background), 1.2f * scale);
        }
    }






    public enum TextLevel
    {
        Primary,
        Secondary,
        Tertiary,
        Disabled,
        Accent,
    }






    /* Label with the WinUI type ramp and text colors. */
    [ToolboxBitmap(typeof(Label))]
    public class LightLabel : Label
    {
        [Category("Appearance")]
        [Description("A font family from the project's .ttf, .otf or .ttc files: Build Action \"Embedded resource\", the Resources page of the project properties, or a Fonts folder next to the program. Used instead of Font's family, Font's size and style still count. Empty uses Font as it is.")]
        [DefaultValue("")]
        [TypeConverter(typeof(ResourceFontConverter))]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string ResourceFont
        {
            get { return ResourceFonts.GetFamily(this); }
            set { ResourceFonts.SetFamily(this, value); }
        }


        /* Declared here so the designer asks this class whether to write Font (it looks for ShouldSerializeFont beside the property). */
        public override Font Font
        {
            get { return base.Font; }
            set { base.Font = value; }
        }


        /* The font ResourceFont put in isn't written into the designer's code, ResourceFont puts it back. */
        internal bool ShouldSerializeFont()
        {
            return ResourceFonts.ShouldSerializeFont(this);
        }

        private TextStyle textStyle = TextStyle.Inherit;
        private TextLevel textLevel = TextLevel.Primary;
        private readonly LabelColors colors = new LabelColors();
        private readonly DesignEnabledTracker designTracker;


        [Category("Appearance")]
        [Description("A style of the WinUI type ramp, Inherit uses the Font property.")]
        [DefaultValue(TextStyle.Inherit)]
        public TextStyle TextStyle
        {
            get { return this.textStyle; }
            set
            {
                this.textStyle = value;
                this.AdjustSize();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Primary for most text, Secondary and Tertiary for less important text, Accent for highlighted text.")]
        [DefaultValue(TextLevel.Primary)]
        public TextLevel TextLevel
        {
            get { return this.textLevel; }
            set
            {
                this.textLevel = value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public LabelColors Colors
        {
            get { return this.colors; }
        }


        /* Colors.Text.Default under another name, only Colors.Text.Default is written to the designer file. SystemColors.ControlText counts as no color. */
        [Category("Appearance")]
        [Description("The text color, same as Colors.Text.Default. Empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [RefreshProperties(RefreshProperties.Repaint)]
        public override Color ForeColor
        {
            get { return this.colors.Text.Default.IsEmpty ? base.ForeColor : this.colors.Text.Default; }
            set { this.colors.Text.Default = Rendering.IsDefaultTextColor(value) ? Color.Empty : value; }
        }


        public override void ResetForeColor()
        {
            this.colors.Text.Default = Color.Empty;
            base.ResetForeColor();
        }


        public LightLabel()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
            this.BackColor = Color.Transparent;
            this.designTracker = new DesignEnabledTracker(this, this.Invalidate);
            Theme.Changed += Theme_Changed;
            this.colors.Changed += Colors_Changed;
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                this.designTracker.Detach();
            }

            base.Dispose(disposing);
        }


        public override ISite Site
        {
            get { return base.Site; }
            set
            {
                base.Site = value;
                this.designTracker.Attach(value);
            }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        private Font EffectiveFont
        {
            get { return this.textStyle == TextStyle.Inherit ? this.Font : ResourceFonts.Resolve(this, Typography.GetFont(this.textStyle)); }
        }


        private void AdjustSize()
        {
            if (this.AutoSize)
                this.Size = this.GetPreferredSize(Size.Empty);
        }


        /* Like Label, an auto sized label stays on one line unless MaximumSize limits its width, then it wraps and grows in height. */
        private int WrapWidth
        {
            get { return this.AutoSize && this.MaximumSize.Width > 0 ? this.MaximumSize.Width - this.Padding.Horizontal : 0; }
        }


        public override Size GetPreferredSize(Size proposedSize)
        {
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            Size constraint = proposedSize.Width > 1 && this.AutoSize == false ? new Size(proposedSize.Width, int.MaxValue) : Size.Empty;

            if (this.WrapWidth > 0)
                constraint = new Size(this.WrapWidth, int.MaxValue);

            if (constraint != Size.Empty)
                flags |= TextFormatFlags.WordBreak;

            string text = string.IsNullOrEmpty(this.Text) ? " " : this.Text;
            Size size = TextRenderer.MeasureText(text, this.EffectiveFont, constraint, flags);
            return new Size(size.Width + this.Padding.Horizontal, size.Height + this.Padding.Vertical);
        }


        private Color GetTextColor()
        {
            return this.colors.Text.Resolve(ColorStates.ForSurface(DesignTime.IsEnabled(this)), this.GetThemeTextColor());
        }


        private Color GetThemeTextColor()
        {
            Palette palette = Theme.Palette;

            if (DesignTime.IsEnabled(this) == false)
                return palette.TextDisabled;

            switch (this.textLevel)
            {
                case TextLevel.Secondary:
                    return palette.TextSecondary;
                case TextLevel.Tertiary:
                    return palette.TextTertiary;
                case TextLevel.Disabled:
                    return palette.TextDisabled;
                case TextLevel.Accent:
                    return palette.AccentTextPrimary;
                default:
                    return palette.TextPrimary;
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            TextFormatFlags flags = TextFormatFlags.NoPadding;
            ContentAlignment align = this.TextAlign;

            if (align == ContentAlignment.TopCenter || align == ContentAlignment.MiddleCenter || align == ContentAlignment.BottomCenter)
                flags |= TextFormatFlags.HorizontalCenter;
            else if (align == ContentAlignment.TopRight || align == ContentAlignment.MiddleRight || align == ContentAlignment.BottomRight)
                flags |= TextFormatFlags.Right;

            if (align == ContentAlignment.MiddleLeft || align == ContentAlignment.MiddleCenter || align == ContentAlignment.MiddleRight)
                flags |= TextFormatFlags.VerticalCenter;
            else if (align == ContentAlignment.BottomLeft || align == ContentAlignment.BottomCenter || align == ContentAlignment.BottomRight)
                flags |= TextFormatFlags.Bottom;

            if (this.AutoSize == false || this.WrapWidth > 0)
                flags |= TextFormatFlags.WordBreak;

            if (this.AutoEllipsis)
                flags |= TextFormatFlags.EndEllipsis;

            if (this.UseMnemonic == false)
                flags |= TextFormatFlags.NoPrefix;

            Rectangle bounds = new Rectangle(this.Padding.Left, this.Padding.Top, this.Width - this.Padding.Horizontal, this.Height - this.Padding.Vertical);
            TextRenderer.DrawText(e.Graphics, this.Text, this.EffectiveFont, bounds, Rendering.Compose(this.GetTextColor(), Rendering.GetSurfaceColor(this.Parent)), flags);
        }
    }






    public enum InfoBarSeverity
    {
        Informational,
        Success,
        Warning,
        Error,
    }






    /* A message strip for status and errors inside a page, like the WinUI InfoBar. */
    [ToolboxBitmap(typeof(Label))]
    public class LightInfoBar : LightControl
    {
        private InfoBarSeverity severity = InfoBarSeverity.Informational;
        private string title = "";
        private string message = "";
        private bool isClosable = true;
        private bool isCloseHot = false;
        private bool isClosePressed = false;
        private readonly InfoBarColors colors = new InfoBarColors();


        [Category("Appearance")]
        [DefaultValue(InfoBarSeverity.Informational)]
        public InfoBarSeverity Severity
        {
            get { return this.severity; }
            set
            {
                this.severity = value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Bold text at the start of the bar.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string Title
        {
            get { return this.title; }
            set
            {
                this.title = value ?? "";
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("The message shown after the title.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string Message
        {
            get { return this.message; }
            set
            {
                this.message = value ?? "";
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Whether the bar shows a close button, closing hides it.")]
        [DefaultValue(true)]
        public bool IsClosable
        {
            get { return this.isClosable; }
            set
            {
                this.isClosable = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        public event EventHandler Closed;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public InfoBarColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        public LightInfoBar()
        {
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
            this.colors.Changed += Colors_Changed;
        }


        protected override Size DefaultSize
        {
            get { return new Size(480, 48); }
        }


        private Rectangle CloseBounds
        {
            get
            {
                int size = this.DipInt(32);
                return new Rectangle(this.Width - size - this.DipInt(8), (this.Height - size) / 2, size, size);
            }
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool isHot = this.isClosable && this.CloseBounds.Contains(e.Location);
            if (isHot != this.isCloseHot)
            {
                this.isCloseHot = isHot;
                this.Invalidate();
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.isCloseHot = false;
            this.isClosePressed = false;
            this.Invalidate();
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.isClosePressed = this.isCloseHot;
            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (this.isClosePressed && this.CloseBounds.Contains(e.Location))
            {
                this.Visible = false;

                EventHandler handler = this.Closed;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }

            this.isClosePressed = false;
            this.Invalidate();
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);

            Color background;
            Color iconColor;
            switch (this.severity)
            {
                case InfoBarSeverity.Success:
                    background = palette.SuccessBackground;
                    iconColor = palette.Success;
                    break;
                case InfoBarSeverity.Warning:
                    background = palette.CautionBackground;
                    iconColor = palette.Caution;
                    break;
                case InfoBarSeverity.Error:
                    background = palette.CriticalBackground;
                    iconColor = palette.Critical;
                    break;
                default:
                    background = palette.AttentionBackground;
                    iconColor = palette.AccentDefault;
                    break;
            }

            ColorState colorState = ColorStates.ForSurface(this.IsEnabled);
            Color text = this.colors.Text.Resolve(colorState, this.GetTextColor(palette.TextPrimary));
            background = this.colors.Fill.Resolve(colorState, background);
            iconColor = this.colors.Icon.Resolve(colorState, iconColor);

            Rendering.FillRoundedRectangle(graphics, background, bounds, radius);
            Rendering.DrawRoundedRectangle(graphics, this.colors.Border.Resolve(colorState, palette.CardStroke), bounds, radius, Math.Max(1f, this.ScaleFactor));

            Color surface = Rendering.Compose(background, this.SurfaceColor);
            PointF iconCenter = new PointF(this.Dip(24f), this.Height / 2f);
            float iconRadius = this.Dip(8f);
            Rendering.FillCircle(graphics, iconColor, iconCenter, iconRadius);
            PaintSeverityGlyph(graphics, iconCenter, Rendering.Compose(palette.TextOnAccentPrimary, iconColor), this.severity, this.ScaleFactor);

            int x = this.DipInt(48);
            int right = this.isClosable ? this.CloseBounds.Left - this.DipInt(8) : this.Width - this.DipInt(16);
            Font titleFont = ResourceFonts.Resolve(this, Typography.GetFont(TextStyle.BodyStrong));
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

            if (this.title.Length > 0)
            {
                Size titleSize = Rendering.MeasureText(this.title, titleFont);
                Rendering.DrawText(graphics, this.title, titleFont, new Rectangle(x, 0, Math.Max(0, right - x), this.Height), text, surface, flags);
                x += titleSize.Width + this.DipInt(12);
            }

            if (x < right)
                Rendering.DrawText(graphics, this.message, this.Font, new Rectangle(x, 0, right - x, this.Height), text, surface, flags);

            if (this.isClosable)
            {
                Rectangle close = this.CloseBounds;
                Color closeFill = this.isClosePressed ? palette.SubtleFillTertiary : this.isCloseHot ? palette.SubtleFillSecondary : Color.Transparent;
                Rendering.FillRoundedRectangle(graphics, closeFill, close, radius);

                PointF center = new PointF(close.X + close.Width / 2f, close.Y + close.Height / 2f);
                Rendering.DrawCross(graphics, center, this.Dip(8f), Rendering.Compose(text, Rendering.Compose(closeFill, surface)), this.Dip(1.2f));
            }
        }


        /* The mark inside the severity circle, also drawn by the icons of LightToolTip. */
        internal static void PaintSeverityGlyph(Graphics graphics, PointF center, Color color, InfoBarSeverity severity, float scale)
        {
            float width = 1.5f * scale;

            switch (severity)
            {
                case InfoBarSeverity.Success:
                    float size = 16f * scale;
                    Rendering.DrawCheckMark(graphics, new RectangleF(center.X - size / 2f, center.Y - size / 2f, size, size), color, width);
                    break;

                case InfoBarSeverity.Error:
                    Rendering.DrawCross(graphics, center, 6f * scale, color, width);
                    break;

                default:
                    /* An "i" for information, an "!" for warnings: the same stroke and dot, flipped. */
                    bool isWarning = severity == InfoBarSeverity.Warning;
                    float direction = isWarning ? 1f : -1f;
                    using (Pen pen = new Pen(color, width))
                    {
                        pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        graphics.DrawLine(pen, center.X, center.Y - direction * 4f * scale, center.X, center.Y + direction * scale);
                    }

                    Rendering.FillCircle(graphics, color, new PointF(center.X, center.Y + direction * 3.5f * scale), scale);
                    break;
            }
        }
    }
}
