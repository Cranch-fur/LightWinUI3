using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* Auto follows the mouse and keyboard, the other values pin a look for previews and screenshots. */
    public enum VisualState
    {
        Auto,
        Rest,
        PointerOver,
        Pressed,
    }






    /* Legacy sizes a control like its WinForms counterpart, Modern like the WinUI 3 control. */
    public enum ControlSizing
    {
        Legacy,
        Modern,
    }






    /* Base of the controls LightWinUI3 paints from scratch. Abstract, so it never shows in the Toolbox itself. */
    public abstract class LightControl : Control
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

        private bool isPointerOver = false;
        private bool isPressed = false;
        private VisualState forcedState = VisualState.Auto;
        private bool forceFocusVisual = false;
        private readonly DesignEnabledTracker designTracker;


        [Browsable(false)] // Hides it from the Properties window.
        [EditorBrowsable(EditorBrowsableState.Never)] // Hides it from IntelliSense.
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public VisualState ForcedState
        {
            get { return this.forcedState; }
            set
            {
                this.forcedState = value;
                this.OnVisualStateChanged();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ForceFocusVisual
        {
            get { return this.forceFocusVisual; }
            set
            {
                this.forceFocusVisual = value;
                this.OnVisualStateChanged();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public override Color BackColor
        {
            get { return base.BackColor; }
            set { base.BackColor = value; }
        }






        /*
            * ForeColor is Colors.Text.Default under another name, setting either one changes both.
            * Only Colors.Text.Default is written to the designer file, a ForeColor line of a converted form becomes it on the next save.
            * SystemColors.ControlText, the WinForms default, counts as no color, so converted forms keep following the theme.
        */
        [Category("Appearance")]
        [Description("The text color, same as Colors.Text.Default. Empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [RefreshProperties(RefreshProperties.Repaint)]
        public override Color ForeColor
        {
            get
            {
                StateColors text = this.TextStateColors;
                return text == null || text.Default.IsEmpty ? base.ForeColor : text.Default;
            }
            set
            {
                StateColors text = this.TextStateColors;
                if (text == null)
                    base.ForeColor = value;
                else
                    text.Default = Rendering.IsDefaultTextColor(value) ? Color.Empty : value;
            }
        }


        public override void ResetForeColor()
        {
            StateColors text = this.TextStateColors;
            if (text != null)
                text.Default = Color.Empty;

            base.ResetForeColor();
        }


        private bool rightToLeftLayout = false;


        /* Kept for the WinForms controls that have it, the controls mirror their layout from RightToLeft alone. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public virtual bool RightToLeftLayout
        {
            get { return this.rightToLeftLayout; }
            set
            {
                if (this.rightToLeftLayout == value)
                    return;

                this.rightToLeftLayout = value;
                EventHandler handler = this.RightToLeftLayoutChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public event EventHandler RightToLeftLayoutChanged;


        private ControlSizing sizing = ControlSizing.Legacy;


        /* The sizing of the controls that have a Sizing setting, Legacy until it's changed. */
        protected ControlSizing SizingMode
        {
            get { return this.sizing; }
        }


        protected bool IsModern
        {
            get { return this.sizing == ControlSizing.Modern; }
        }


        /*
            * Switches between the WinForms and the WinUI sizes. DefaultSize and the smallest height follow the sizing.
            * A width or height still at the default of the old sizing takes the default of the new one, a size set by hand stays.
        */
        protected void SetSizing(ControlSizing value)
        {
            if (this.sizing == value)
                return;

            Size oldDefault = this.DefaultSize;
            this.sizing = value;
            Size newDefault = this.DefaultSize;

            int width = this.Width == oldDefault.Width ? newDefault.Width : this.Width;
            int height = this.Height == oldDefault.Height ? newDefault.Height : this.Height;
            this.SetBoundsCore(this.Left, this.Top, width, height, BoundsSpecified.Size);

            this.OnSizingChanged();
            this.RequestAutoSize();
            this.Invalidate();
        }


        /*
            * True for the controls with a Sizing setting. They start Modern when placed from the Toolbox in Visual Studio,
            * and Legacy when created in code. The designer always writes the setting, so a form opens with the sizing it was saved with.
        */
        protected virtual bool HasSizing
        {
            get { return false; }
        }


        /* Lets a control update what depends on the sizing, like the default glyph of a check box. */
        protected virtual void OnSizingChanged()
        {
        }


        /* The text part of the control's Colors, null for controls without text. */
        protected virtual StateColors TextStateColors
        {
            get { return null; }
        }


        protected LightControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            this.designTracker = new DesignEnabledTracker(this, this.OnVisualStateChanged);

            Theme.Changed += Theme_Changed;
            Typography.Changed += Typography_Changed;
        }


        public override ISite Site
        {
            get { return base.Site; }
            set
            {
                base.Site = value;
                this.designTracker.Attach(value);

                if (this.HasSizing && DesignTime.IsPlacedInDesigner(value))
                    this.SetSizing(ControlSizing.Modern);
            }
        }


        /* Whether the control is painted enabled, in Visual Studio it follows the Enabled value of the Properties window. */
        protected bool IsEnabled
        {
            get { return DesignTime.IsEnabled(this); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                Typography.Changed -= Typography_Changed;
                this.designTracker.Detach();
            }

            base.Dispose(disposing);
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            if (this.IsDisposed == false)
                this.OnThemeChanged();
        }


        /* Text styles drawn from Typography change size and family with it. */
        private void Typography_Changed(object sender, EventArgs e)
        {
            if (this.IsDisposed)
                return;

            this.RequestAutoSize();
            this.Invalidate();
        }


        protected virtual void OnThemeChanged()
        {
            this.Invalidate();
        }


        protected virtual void OnVisualStateChanged()
        {
            this.Invalidate();
        }






        protected Palette Palette
        {
            get { return Theme.Palette; }
        }


        /* The solid color behind the control, used to compose translucent colors and text. */
        protected Color SurfaceColor
        {
            get { return Rendering.GetSurfaceColor(this.Parent); }
        }


        protected float ScaleFactor
        {
            get { return this.DeviceDpi / 96f; }
        }


        /* Converts a size in device independent pixels to pixels of the current monitor. */
        protected float Dip(float value)
        {
            return value * this.ScaleFactor;
        }


        protected int DipInt(float value)
        {
            return (int)Math.Round(value * this.ScaleFactor);
        }


        protected bool IsPointerOver
        {
            get { return this.isPointerOver; }
        }


        protected VisualState CurrentState
        {
            get
            {
                if (this.forcedState != VisualState.Auto)
                    return this.forcedState;

                if (this.isPressed)
                    return VisualState.Pressed;

                return this.isPointerOver ? VisualState.PointerOver : VisualState.Rest;
            }
        }


        /* The state the optional colors are picked for, checked controls use the Checked states. */
        protected ColorState GetColorState(bool isChecked)
        {
            VisualState state = this.CurrentState;
            return ColorStates.ForToggle(this.IsEnabled, state == VisualState.Pressed, state == VisualState.PointerOver, isChecked);
        }


        /* Colors.Text.Default, which also covers the other enabled states without their own color, otherwise the theme's color. */
        protected Color GetTextColor(Color themeColor)
        {
            StateColors text = this.TextStateColors;
            if (text == null || text.Default.IsEmpty || this.IsEnabled == false)
                return themeColor;

            return text.Default;
        }


        /* Repaints when one of the control's optional colors changes. */
        protected void Colors_Changed(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        protected bool IsFocusVisible
        {
            get { return this.forceFocusVisual || (this.Focused && this.ShowFocusCues); }
        }


        protected bool IsAnimated
        {
            get { return this.DesignMode == false && this.forcedState == VisualState.Auto; }
        }






        protected void SetPressed(bool isPressed)
        {
            if (this.isPressed == isPressed)
                return;

            this.isPressed = isPressed;
            this.OnVisualStateChanged();
        }


        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            this.isPointerOver = true;
            this.OnVisualStateChanged();
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.isPointerOver = false;
            this.OnVisualStateChanged();
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
                return;

            if (this.CanSelect)
                this.Focus();

            this.SetPressed(true);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left)
                this.SetPressed(false);
        }


        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (this.Capture == false)
                this.SetPressed(false);
        }


        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);

            if (this.IsEnabled == false)
            {
                this.isPressed = false;
                this.isPointerOver = false;
            }

            this.OnVisualStateChanged();
        }


        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            this.Invalidate();
        }


        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            this.SetPressed(false);
            this.Invalidate();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.Invalidate();
        }


        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            this.RequestAutoSize();
            this.Invalidate();
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.RequestAutoSize();
        }


        /* With AutoSize on, the parent's layout resizes the control to GetPreferredSize. */
        protected void RequestAutoSize()
        {
            if (this.AutoSize && this.Parent != null)
                this.Parent.PerformLayout(this, "Bounds");
        }
    }
}
