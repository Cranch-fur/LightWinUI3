using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

using LightWinUI3.Native;






namespace LightWinUI3
{
    /*
        * Text input controls keep a native, borderless edit box inside, so typing, selection, IME and clipboard behave exactly like Windows.
        * The host paints the WinUI frame around it and keeps the edit box colors in sync with the state.
    */
    [DefaultEvent("TextChanged")]
    public abstract partial class LightInputHost : LightControl
    {
        private readonly TextBoxBase innerBox;
        private Color lastInnerBackColor = Color.Empty;


        protected LightInputHost(TextBoxBase innerBox)
        {
            this.innerBox = innerBox;
            this.innerBox.BorderStyle = BorderStyle.None;
            this.innerBox.TabStop = true;

            this.innerBox.GotFocus += InnerBox_FocusChanged;
            this.innerBox.LostFocus += InnerBox_FocusChanged;
            this.innerBox.MouseEnter += InnerBox_MouseEnter;
            this.innerBox.MouseLeave += InnerBox_MouseLeave;
            this.innerBox.TextChanged += InnerBox_TextChanged;
            this.innerBox.KeyDown += InnerBox_KeyDown;
            this.innerBox.KeyPress += InnerBox_KeyPress;
            this.HookInnerBoxEvents();
            this.innerBox.KeyUp += InnerBox_KeyUp;
            this.innerBox.Click += InnerBox_Click;
            this.innerBox.DoubleClick += InnerBox_DoubleClick;
            this.innerBox.HandleCreated += InnerBox_HandleCreated;

            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
            this.Controls.Add(this.innerBox);
            this.UpdateInnerColors();
        }


        /* Legacy sizes the control like a WinForms TextBox, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms TextBox: 23 pixels tall with Segoe UI 9, at least the text and 7 pixels. Modern uses the WinUI 3 size: 32 pixels tall at least. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
        [RefreshProperties(RefreshProperties.All)]
        public ControlSizing Sizing
        {
            get { return this.SizingMode; }
            set { this.SetSizing(value); }
        }


        /* Always written, so a control placed as Modern and one kept Legacy both open the way they were saved. */
        private bool ShouldSerializeSizing()
        {
            return true;
        }


        protected override bool HasSizing
        {
            get { return true; }
        }


        protected override Size DefaultSize
        {
            get { return this.IsModern ? new Size(240, 32) : new Size(100, 23); }
        }


        protected TextBoxBase InnerBox
        {
            get { return this.innerBox; }
        }


        /* Width kept free on the right side for buttons drawn by derived controls. */
        protected virtual int ReservedRight
        {
            get { return 0; }
        }


        protected virtual bool IsMultiline
        {
            get { return this.innerBox != null && this.innerBox.Multiline; }
        }


        protected bool IsInputFocused
        {
            get { return this.innerBox.Focused || this.ForceFocusVisual; }
        }


        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Category("Appearance")]
        [Description("The text in the box.")]
        public override string Text
        {
            get { return this.innerBox == null ? base.Text : this.innerBox.Text; }
            set
            {
                if (this.innerBox == null)
                    base.Text = value;
                else
                    this.innerBox.Text = value;
            }
        }


        [Category("Behavior")]
        [Description("Whether the text can be selected and copied but not changed.")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get { return this.innerBox.ReadOnly; }
            set
            {
                this.innerBox.ReadOnly = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The longest text that can be typed in.")]
        [DefaultValue(32767)]
        public virtual int MaxLength
        {
            get { return this.innerBox.MaxLength; }
            set { this.innerBox.MaxLength = value; }
        }


        [Browsable(false)]
        public int SelectionStart
        {
            get { return this.innerBox.SelectionStart; }
            set { this.innerBox.SelectionStart = value; }
        }


        [Browsable(false)]
        public int SelectionLength
        {
            get { return this.innerBox.SelectionLength; }
            set { this.innerBox.SelectionLength = value; }
        }


        public void SelectAll()
        {
            this.innerBox.SelectAll();
        }


        public void Clear()
        {
            this.innerBox.Clear();
        }


        public new bool Focus()
        {
            return this.innerBox.Focus();
        }


        public override bool Focused
        {
            get { return this.innerBox != null && this.innerBox.Focused; }
        }






        private void InnerBox_HandleCreated(object sender, EventArgs e)
        {
            Theme.ApplyNativeTheme(this.innerBox);
        }


        private void InnerBox_FocusChanged(object sender, EventArgs e)
        {
            this.OnVisualStateChanged();
        }


        private void InnerBox_MouseEnter(object sender, EventArgs e)
        {
            this.OnMouseEnter(e);
        }


        private void InnerBox_MouseLeave(object sender, EventArgs e)
        {
            /* Moving from the frame onto the edit box must not count as leaving the control. */
            if (this.ClientRectangle.Contains(this.PointToClient(Cursor.Position)) == false)
                this.OnMouseLeave(e);
        }


        private void InnerBox_TextChanged(object sender, EventArgs e)
        {
            this.OnTextChanged(e);
        }


        private void InnerBox_KeyDown(object sender, KeyEventArgs e)
        {
            this.OnKeyDown(e);
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            if (this.ClientRectangle.Contains(this.PointToClient(Cursor.Position)) && this.innerBox.Visible)
                return;

            base.OnMouseLeave(e);
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.innerBox.Focus();
        }


        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            this.innerBox.Focus();
        }


        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            Theme.ApplyNativeTheme(this.innerBox);
            this.UpdateInnerColors();
        }


        protected override void OnVisualStateChanged()
        {
            base.OnVisualStateChanged();

            if (this.innerBox != null)
                this.UpdateInnerColors();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            if (this.innerBox != null)
                this.UpdateInnerColors();
        }


        protected override void OnEnabledChanged(EventArgs e)
        {
            /*
                * A disabled native edit box ignores its colors and turns grey.
                * It's made read only and unfocusable instead, which looks the same as WinUI.
            */
            if (this.innerBox != null)
            {
                this.innerBox.Enabled = true;
                this.innerBox.TabStop = this.IsEnabled;
            }

            base.OnEnabledChanged(e);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);

            if (this.innerBox == null)
                return;

            this.innerBox.Font = this.Font;

            /* A new font changes the smallest height of a single line box. */
            if (this.IsMultiline == false)
                this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);

            this.PerformLayout();
        }






        /* The parts of the optional colors the box paints, each kind of box hands over its own. */
        protected abstract InputStateColors FillColors { get; }


        protected abstract InputStateColors BorderColors { get; }


        protected abstract InputStateColors TextColors { get; }


        protected override StateColors TextStateColors
        {
            get { return this.TextColors; }
        }


        protected ColorState GetInputColorState()
        {
            return ColorStates.ForInput(this.IsEnabled, this.IsInputFocused, this.CurrentState == VisualState.PointerOver);
        }


        protected void InputColors_Changed(object sender, EventArgs e)
        {
            this.UpdateInnerColors();
            this.Invalidate();
        }


        protected Color GetFillColor()
        {
            Palette palette = this.Palette;
            Color fill;

            if (this.IsEnabled == false)
                fill = palette.ControlFillDisabled;
            else if (this.IsInputFocused)
                fill = palette.ControlFillInputActive;
            else
                fill = this.CurrentState == VisualState.PointerOver ? palette.ControlFillSecondary : palette.ControlFillDefault;

            return this.FillColors.Resolve(this.GetInputColorState(), fill);
        }


        private void UpdateInnerColors()
        {
            Palette palette = this.Palette;
            Color background = Rendering.Compose(this.GetFillColor(), this.SurfaceColor);

            if (background != this.lastInnerBackColor)
            {
                this.lastInnerBackColor = background;
                this.innerBox.BackColor = background;
            }

            this.innerBox.ForeColor = Rendering.Compose(this.TextColors.Resolve(this.GetInputColorState(), this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled)), background);

            if (this.IsEnabled == false && this.innerBox.Focused && this.Parent != null)
                this.Parent.SelectNextControl(this, true, true, true, true);
        }


        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            if (this.innerBox == null)
                return;

            int left = this.DipInt(11);
            int right = this.DipInt(11) + this.ReservedRight;
            int width = Math.Max(1, this.Width - left - right);

            if (this.IsMultiline)
            {
                int top = this.DipInt(6);
                this.innerBox.SetBounds(left, top, width, Math.Max(1, this.Height - top - this.DipInt(8)));
            }
            else
            {
                int height = this.innerBox.PreferredHeight;
                this.innerBox.SetBounds(left, (this.Height - height) / 2, width, height);
            }
        }


        /* Legacy: the height of a WinForms TextBox with the same font, the text and 7 pixels. Modern: the WinUI 32 pixels. A single line box can be taller, not shorter. */
        protected int MinimumLineHeight
        {
            get { return this.IsModern ? Math.Max(this.DipInt(32), this.innerBox.PreferredHeight + this.DipInt(12)) : this.innerBox.PreferredHeight + this.DipInt(7); }
        }


        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            /* The base constructor sets the size before the edit box exists. */
            if (this.innerBox != null && this.IsMultiline == false)
                height = Math.Max(height, this.MinimumLineHeight);

            base.SetBoundsCore(x, y, width, height, specified);
        }



        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);
            bool isFocused = this.IsInputFocused && this.IsEnabled;

            /* A border color replaces the outline and the line along the bottom. */
            Color border = this.BorderColors.GetColor(this.GetInputColorState());

            Rendering.FillRoundedRectangle(graphics, this.GetFillColor(), bounds, radius);
            Rendering.DrawRoundedRectangle(graphics, border.IsEmpty ? palette.ControlStrokeDefault : border, bounds, radius, Math.Max(1f, this.ScaleFactor));

            if (isFocused)
                Rendering.DrawBottomEdge(graphics, border.IsEmpty ? palette.AccentDefault : border, bounds, radius, this.Dip(2f));
            else if (this.IsEnabled)
                Rendering.DrawBottomEdge(graphics, border.IsEmpty ? palette.ControlStrongStrokeDefault : border, bounds, radius, Math.Max(1f, this.ScaleFactor));

            this.PaintAdornments(graphics);
        }


        /* Derived controls draw their own buttons here. */
        protected virtual void PaintAdornments(Graphics graphics)
        {
        }
    }






    [ToolboxBitmap(typeof(TextBox))]
    public partial class LightTextBox : LightInputHost
    {
        private string placeholderText = "";
        private readonly InputColors colors = new InputColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public InputColors Colors
        {
            get { return this.colors; }
        }


        protected override InputStateColors FillColors
        {
            get { return this.colors.Fill; }
        }


        protected override InputStateColors BorderColors
        {
            get { return this.colors.Border; }
        }


        protected override InputStateColors TextColors
        {
            get { return this.colors.Text; }
        }


        public LightTextBox() : base(new TextBox())
        {
            this.colors.Changed += InputColors_Changed;
            this.InnerBox.HandleCreated += TextBox_HandleCreated;
            this.TextBox.TextAlignChanged += TextBox_TextAlignChanged;
        }


        private TextBox TextBox
        {
            get { return (TextBox)this.InnerBox; }
        }


        [Category("Appearance")]
        [Description("Grey hint shown while the box is empty. Single-line boxes only.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string PlaceholderText
        {
            get { return this.placeholderText; }
            set
            {
                this.placeholderText = value ?? "";
                this.ApplyPlaceholder();
            }
        }


        [Category("Behavior")]
        [Description("Hides the text behind the system password character.")]
        [DefaultValue(false)]
        public bool UseSystemPasswordChar
        {
            get { return this.TextBox.UseSystemPasswordChar; }
            set { this.TextBox.UseSystemPasswordChar = value; }
        }


        [Category("Behavior")]
        [Description("Hides the text behind this character, leave empty to show the text.")]
        [DefaultValue('\0')]
        public char PasswordChar
        {
            get { return this.TextBox.PasswordChar; }
            set { this.TextBox.PasswordChar = value; }
        }


        [Category("Behavior")]
        [Description("Whether the text can span several lines.")]
        [DefaultValue(false)]
        public bool Multiline
        {
            get { return this.TextBox.Multiline; }
            set
            {
                this.TextBox.Multiline = value;

                if (value && this.Height <= this.MinimumLineHeight)
                    this.Height = this.DipInt(96);
                else if (value == false)
                    this.Height = this.MinimumLineHeight;

                this.PerformLayout();
            }
        }


        [Category("Behavior")]
        [Description("Whether Enter starts a new line in a multiline box instead of clicking the default button.")]
        [DefaultValue(false)]
        public bool AcceptsReturn
        {
            get { return this.TextBox.AcceptsReturn; }
            set { this.TextBox.AcceptsReturn = value; }
        }


        [Category("Behavior")]
        [Description("Whether Tab types a tab character in a multiline box.")]
        [DefaultValue(false)]
        public bool AcceptsTab
        {
            get { return this.TextBox.AcceptsTab; }
            set { this.TextBox.AcceptsTab = value; }
        }


        [Category("Appearance")]
        [Description("Scroll bars shown by a multiline box.")]
        [DefaultValue(ScrollBars.None)]
        public ScrollBars ScrollBars
        {
            get { return this.TextBox.ScrollBars; }
            set { this.TextBox.ScrollBars = value; }
        }


        [Category("Behavior")]
        [Description("Whether long lines wrap in a multiline box.")]
        [DefaultValue(true)]
        public bool WordWrap
        {
            get { return this.TextBox.WordWrap; }
            set { this.TextBox.WordWrap = value; }
        }


        [Category("Appearance")]
        [Description("Alignment of the text inside the box.")]
        [DefaultValue(HorizontalAlignment.Left)]
        public HorizontalAlignment TextAlign
        {
            get { return this.TextBox.TextAlign; }
            set { this.TextBox.TextAlign = value; }
        }


        [Category("Behavior")]
        [Description("Converts typed letters to upper or lower case.")]
        [DefaultValue(CharacterCasing.Normal)]
        public CharacterCasing CharacterCasing
        {
            get { return this.TextBox.CharacterCasing; }
            set { this.TextBox.CharacterCasing = value; }
        }


        private void TextBox_HandleCreated(object sender, EventArgs e)
        {
            this.ApplyPlaceholder();
        }


        /* EM_SETCUEBANNER with wParam 1 keeps the hint visible while the box is focused but still empty, as in WinUI. */
        private void ApplyPlaceholder()
        {
            if (this.TextBox.IsHandleCreated == false)
                return;

            try
            {
                USER32.SendMessage(this.TextBox.Handle, USER32.EM_SETCUEBANNER, new IntPtr(1), this.placeholderText);
            }
            catch
            {
                /* Not supported by this system, the box simply shows no hint. */
            }
        }
    }






    [ToolboxBitmap(typeof(RichTextBox))]
    public partial class LightRichTextBox : LightInputHost
    {
        private readonly InputColors colors = new InputColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public InputColors Colors
        {
            get { return this.colors; }
        }


        protected override InputStateColors FillColors
        {
            get { return this.colors.Fill; }
        }


        protected override InputStateColors BorderColors
        {
            get { return this.colors.Border; }
        }


        protected override InputStateColors TextColors
        {
            get { return this.colors.Text; }
        }


        public LightRichTextBox() : base(new RichTextBox())
        {
            this.colors.Changed += InputColors_Changed;
            this.RichTextBox.LinkClicked += RichTextBox_LinkClicked;
            this.RichTextBox.SelectionChanged += RichTextBox_SelectionChanged;
            this.HookRichTextBoxEvents();
            this.RichTextBox.Multiline = true;
        }


        protected override Size DefaultSize
        {
            get { return this.IsModern ? new Size(240, 120) : new Size(100, 96); }
        }


        protected override bool IsMultiline
        {
            get { return true; }
        }


        [Browsable(false)]
        public RichTextBox RichTextBox
        {
            get { return (RichTextBox)this.InnerBox; }
        }


        [Category("Appearance")]
        [Description("The formatted text, in Rich Text Format.")]
        [DefaultValue("")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Rtf
        {
            get { return this.RichTextBox.Rtf; }
            set { this.RichTextBox.Rtf = value; }
        }


        [Category("Behavior")]
        [Description("Whether long lines wrap.")]
        [DefaultValue(true)]
        public bool WordWrap
        {
            get { return this.RichTextBox.WordWrap; }
            set { this.RichTextBox.WordWrap = value; }
        }


        [Category("Appearance")]
        [Description("Scroll bars shown when the text doesn't fit.")]
        [DefaultValue(RichTextBoxScrollBars.Both)]
        public RichTextBoxScrollBars ScrollBars
        {
            get { return this.RichTextBox.ScrollBars; }
            set { this.RichTextBox.ScrollBars = value; }
        }


        [Category("Behavior")]
        [Description("Whether web addresses are underlined and clickable.")]
        [DefaultValue(true)]
        public bool DetectUrls
        {
            get { return this.RichTextBox.DetectUrls; }
            set { this.RichTextBox.DetectUrls = value; }
        }
    }






    [ToolboxBitmap(typeof(MaskedTextBox))]
    public partial class LightMaskedTextBox : LightInputHost
    {
        private readonly InputColors colors = new InputColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public InputColors Colors
        {
            get { return this.colors; }
        }


        protected override InputStateColors FillColors
        {
            get { return this.colors.Fill; }
        }


        protected override InputStateColors BorderColors
        {
            get { return this.colors.Border; }
        }


        protected override InputStateColors TextColors
        {
            get { return this.colors.Text; }
        }


        public LightMaskedTextBox() : base(new MaskedTextBox())
        {
            this.colors.Changed += InputColors_Changed;
            this.MaskedTextBox.MaskInputRejected += MaskedTextBox_MaskInputRejected;
            this.MaskedTextBox.TypeValidationCompleted += MaskedTextBox_TypeValidationCompleted;
            this.HookMaskedTextBoxEvents();
        }


        private MaskedTextBox MaskedTextBox
        {
            get { return (MaskedTextBox)this.InnerBox; }
        }


        protected override bool IsMultiline
        {
            get { return false; }
        }


        [Category("Behavior")]
        [Description("The input mask, e.g. 00/00/0000 for a date. See MaskedTextBox.Mask for the characters.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string Mask
        {
            get { return this.MaskedTextBox.Mask; }
            set { this.MaskedTextBox.Mask = value; }
        }


        [Category("Appearance")]
        [Description("Character shown where input is still missing.")]
        [DefaultValue('_')]
        public char PromptChar
        {
            get { return this.MaskedTextBox.PromptChar; }
            set { this.MaskedTextBox.PromptChar = value; }
        }


        [Category("Behavior")]
        [Description("Which literals and prompts the Text property includes.")]
        [DefaultValue(MaskFormat.IncludeLiterals)]
        public MaskFormat TextMaskFormat
        {
            get { return this.MaskedTextBox.TextMaskFormat; }
            set { this.MaskedTextBox.TextMaskFormat = value; }
        }


        [Browsable(false)]
        public bool MaskCompleted
        {
            get { return this.MaskedTextBox.MaskCompleted; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public override int MaxLength
        {
            get { return base.MaxLength; }
            set { base.MaxLength = value; }
        }
    }






    /* Where LightNumberBox shows its up and down buttons, the values of the WinUI NumberBoxSpinButtonPlacementMode it has. */
    public enum NumberBoxSpinButtonPlacementMode
    {
        Hidden,
        Inline,
    }






    /* The edit box inside LightNumberBox: while the number can be dragged, a press is held back until it's clear whether it starts a drag or a click. */
    internal sealed class NumberTextBox : TextBox
    {
        public LightNumberBox Owner { get; set; }


        protected override void WndProc(ref Message m)
        {
            if (this.Owner != null && this.Owner.HandleEditMessage(ref m))
                return;

            base.WndProc(ref m);
        }
    }






    /*
        * NumericUpDown in the WinUI NumberBox look, with compact up and down buttons inside the box.
        * With IsDraggable, dragging across the box changes the number like the drag fields of ImGui, a click without moving starts typing.
    */
    [DefaultEvent("ValueChanged")]
    [ToolboxBitmap(typeof(NumericUpDown))]
    public partial class LightNumberBox : LightInputHost
    {
        private enum SpinPart
        {
            None,
            Up,
            Down,
        }


        private decimal value = 0m;
        private decimal minimum = 0m;
        private decimal maximum = 100m;
        private decimal increment = 1m;
        private int decimalPlaces = 0;
        private SpinPart hotPart = SpinPart.None;
        private SpinPart pressedPart = SpinPart.None;
        private readonly Timer repeatTimer = new Timer();
        private readonly NumberBoxColors colors = new NumberBoxColors();
        private NumberBoxSpinButtonPlacementMode spinButtonPlacement = NumberBoxSpinButtonPlacementMode.Inline;
        private bool isDraggable = false;
        private decimal dragSpeed = 1m;
        private bool isDragArmed = false;
        private bool isDragging = false;
        private Point dragOrigin = Point.Empty;
        private int dragStartX = 0;
        private decimal dragStartValue = 0m;
        private decimal dragFactor = 1m;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public NumberBoxColors Colors
        {
            get { return this.colors; }
        }


        protected override InputStateColors FillColors
        {
            get { return this.colors.Fill; }
        }


        protected override InputStateColors BorderColors
        {
            get { return this.colors.Border; }
        }


        protected override InputStateColors TextColors
        {
            get { return this.colors.Text; }
        }


        /* 120 wide like a NumericUpDown, or the WinUI size in Modern sizing. */
        protected override Size DefaultSize
        {
            get { return this.IsModern ? new Size(240, 32) : new Size(120, 23); }
        }


        public LightNumberBox() : base(new NumberTextBox())
        {
            ((NumberTextBox)this.InnerBox).Owner = this;
            this.colors.Changed += InputColors_Changed;
            this.repeatTimer.Tick += RepeatTimer_Tick;
            this.InnerBox.LostFocus += InnerBox_LostFocus;
            this.InnerBox.KeyDown += NumberBox_KeyDown;
            this.InnerBox.MouseWheel += NumberBox_MouseWheel;
            this.UpdateText();
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                this.repeatTimer.Dispose();

            base.Dispose(disposing);
        }


        protected override bool IsMultiline
        {
            get { return false; }
        }


        protected override int ReservedRight
        {
            get { return this.HasSpinButtons ? this.DipInt(52) : 0; }
        }


        private bool HasSpinButtons
        {
            get { return this.spinButtonPlacement == NumberBoxSpinButtonPlacementMode.Inline; }
        }


        [Category("Appearance")]
        [Description("Inline shows the up and down buttons inside the box, Hidden leaves the whole box to the number.")]
        [DefaultValue(NumberBoxSpinButtonPlacementMode.Inline)]
        public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
        {
            get { return this.spinButtonPlacement; }
            set
            {
                if (this.spinButtonPlacement == value)
                    return;

                this.spinButtonPlacement = value;
                this.hotPart = SpinPart.None;
                this.PerformLayout();
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Whether dragging the pointer left or right across the box changes the number, while it isn't being typed in. A click without moving starts typing.")]
        [DefaultValue(false)]
        public bool IsDraggable
        {
            get { return this.isDraggable; }
            set
            {
                this.isDraggable = value;
                this.CancelDrag();
            }
        }


        [Category("Behavior")]
        [Description("How much the number changes for every pixel the pointer is dragged. Shift drags ten times faster, Ctrl ten times slower.")]
        [DefaultValue(typeof(decimal), "1")]
        public decimal DragSpeed
        {
            get { return this.dragSpeed; }
            set { this.dragSpeed = Math.Max(0m, value); }
        }


        /* Raised when a drag that changed the number ends, like IsItemDeactivatedAfterEdit in ImGui. */
        [Category("Action")]
        public event EventHandler DragCompleted;


        protected virtual void OnDragCompleted(EventArgs e)
        {
            EventHandler handler = this.DragCompleted;
            if (handler != null)
                handler(this, e);
        }


        /* Whether a press would start a drag: the number can be dragged and isn't being typed in. */
        private bool CanStartDrag
        {
            get { return this.isDraggable && this.IsEnabled && this.ReadOnly == false && this.InnerBox.Focused == false; }
        }


        [Category("Appearance")]
        [Description("The current number.")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal Value
        {
            get { return this.value; }
            set
            {
                /* The designer may set Value before Minimum and Maximum, it's clamped in EndInit. */
                if (this.isInitializing)
                {
                    this.value = value;
                    return;
                }

                decimal clamped = Math.Max(this.minimum, Math.Min(this.maximum, Math.Round(value, this.decimalPlaces)));
                if (clamped == this.value)
                {
                    this.UpdateText();
                    return;
                }

                this.value = clamped;
                this.UpdateText();
                this.OnValueChanged(EventArgs.Empty);
            }
        }


        [Category("Data")]
        [Description("The smallest allowed number.")]
        [DefaultValue(typeof(decimal), "0")]
        public decimal Minimum
        {
            get { return this.minimum; }
            set
            {
                this.minimum = value;
                if (this.maximum < value)
                    this.maximum = value;

                this.Value = this.value;
            }
        }


        [Category("Data")]
        [Description("The largest allowed number.")]
        [DefaultValue(typeof(decimal), "100")]
        public decimal Maximum
        {
            get { return this.maximum; }
            set
            {
                this.maximum = value;
                if (this.minimum > value)
                    this.minimum = value;

                this.Value = this.value;
            }
        }


        [Category("Data")]
        [Description("How much the buttons, arrow keys and mouse wheel change the number.")]
        [DefaultValue(typeof(decimal), "1")]
        public decimal Increment
        {
            get { return this.increment; }
            set { this.increment = value; }
        }


        [Category("Data")]
        [Description("Digits shown after the decimal point.")]
        [DefaultValue(0)]
        public int DecimalPlaces
        {
            get { return this.decimalPlaces; }
            set
            {
                this.decimalPlaces = Math.Max(0, Math.Min(10, value));
                this.Value = this.value;
            }
        }


        [Category("Action")]
        public event EventHandler ValueChanged;


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get { return base.Text; }
            set { base.Text = value; }
        }






        private void ArmDrag()
        {
            this.isDragArmed = true;
            this.isDragging = false;
            this.dragOrigin = Cursor.Position;
        }


        /* The drag starts once the pointer moved as far as Windows asks before a drag, until then the press may still be a click. */
        private void UpdateDrag()
        {
            if (this.isDragArmed == false)
                return;

            Point position = Cursor.Position;
            decimal factor = (Control.ModifierKeys & Keys.Shift) != 0 ? 10m : (Control.ModifierKeys & Keys.Control) != 0 ? 0.1m : 1m;

            if (this.isDragging == false)
            {
                if (Math.Abs(position.X - this.dragOrigin.X) < SystemInformation.DragSize.Width)
                    return;

                this.isDragging = true;
                this.CommitText();
                this.dragStartX = position.X;
                this.dragStartValue = this.value;
                this.dragFactor = factor;
            }

            /* A modifier pressed or released halfway starts counting again from here, so the number doesn't jump. */
            if (factor != this.dragFactor)
            {
                this.dragStartX = position.X;
                this.dragStartValue = this.value;
                this.dragFactor = factor;
            }

            this.Value = this.dragStartValue + (position.X - this.dragStartX) * this.dragSpeed * factor;
        }


        /* A release without a drag was a click: it starts typing with the number selected. */
        private void EndDrag()
        {
            if (this.isDragArmed == false)
                return;

            bool wasDragging = this.isDragging;
            this.isDragArmed = false;
            this.isDragging = false;

            if (wasDragging)
                this.OnDragCompleted(EventArgs.Empty);
            else
            {
                this.InnerBox.Focus();
                this.InnerBox.SelectAll();
            }
        }


        private void CancelDrag()
        {
            this.isDragArmed = false;
            this.isDragging = false;
        }


        private const int WM_SETCURSOR = 0x0020;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int WM_CAPTURECHANGED = 0x0215;


        /* Messages of the edit box: true when they belong to a drag and the edit box must not see them. */
        internal bool HandleEditMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_LBUTTONDOWN:
                case WM_LBUTTONDBLCLK:
                    if (this.CanStartDrag == false)
                        return false;

                    this.ArmDrag();
                    this.InnerBox.Capture = true;
                    return true;

                case WM_MOUSEMOVE:
                    if (this.isDragArmed == false)
                        return false;

                    this.UpdateDrag();
                    return true;

                case WM_LBUTTONUP:
                    if (this.isDragArmed == false)
                        return false;

                    this.InnerBox.Capture = false;
                    this.EndDrag();
                    return true;

                case WM_CAPTURECHANGED:
                    if (this.isDragArmed && m.LParam != this.InnerBox.Handle)
                        this.EndDrag();

                    return false;

                case WM_SETCURSOR:
                    if (this.CanStartDrag == false)
                        return false;

                    Cursor.Current = Cursors.SizeWE;
                    m.Result = new IntPtr(1);
                    return true;
            }

            return false;
        }


        public void UpButton()
        {
            this.CommitText();
            this.Value = this.value + this.increment;
        }


        public void DownButton()
        {
            this.CommitText();
            this.Value = this.value - this.increment;
        }


        private void UpdateText()
        {
            this.InnerBox.Text = this.FormatValue(this.value);
        }


        /* Typed text only becomes the value when focus leaves or Enter is pressed, invalid text is reverted. */
        private void CommitText()
        {
            decimal parsed;
            if (this.TryParseValue(this.InnerBox.Text, out parsed))
                this.Value = parsed;
            else
                this.UpdateText();
        }


        private void InnerBox_LostFocus(object sender, EventArgs e)
        {
            this.CommitText();
        }


        private void NumberBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up && this.InterceptArrowKeys)
            {
                this.UpButton();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && this.InterceptArrowKeys)
            {
                this.DownButton();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                this.CommitText();
                this.InnerBox.SelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }


        private void NumberBox_MouseWheel(object sender, MouseEventArgs e)
        {
            if (this.InnerBox.Focused == false)
                return;

            if (e.Delta > 0)
                this.UpButton();
            else if (e.Delta < 0)
                this.DownButton();
        }






        private RectangleF GetPartBounds(SpinPart part)
        {
            /* 24 pixel buttons, smaller in a box shorter than the WinUI 32 pixels. */
            float size = Math.Min(this.Dip(24f), this.Height - this.Dip(4f));
            float top = (this.Height - size) / 2f;
            float right = this.Width - this.Dip(4f);

            if (part == SpinPart.Down)
                return new RectangleF(right - size, top, size, size);

            return new RectangleF(right - size * 2f - this.Dip(2f), top, size, size);
        }


        private SpinPart HitTest(Point point)
        {
            if (this.HasSpinButtons == false)
                return SpinPart.None;

            if (GetPartBounds(SpinPart.Up).Contains(point))
                return SpinPart.Up;

            if (GetPartBounds(SpinPart.Down).Contains(point))
                return SpinPart.Down;

            return SpinPart.None;
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.isDragArmed)
            {
                this.UpdateDrag();
                return;
            }

            SpinPart part = this.HitTest(e.Location);
            if (part != this.hotPart)
            {
                this.hotPart = part;
                this.Invalidate();
            }

            /* The frame around the edit box drags as well, the arrows show it. */
            Cursor cursor = part == SpinPart.None && this.CanStartDrag ? Cursors.SizeWE : Cursors.Default;
            if (this.Cursor != cursor)
                this.Cursor = cursor;
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotPart = SpinPart.None;
            this.Invalidate();
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            SpinPart part = this.HitTest(e.Location);
            if (part == SpinPart.None && e.Button == MouseButtons.Left && this.CanStartDrag)
            {
                this.ArmDrag();
                return;
            }

            if (part == SpinPart.None || e.Button != MouseButtons.Left || this.IsEnabled == false)
            {
                base.OnMouseDown(e);
                return;
            }

            this.InnerBox.Focus();
            this.pressedPart = part;
            this.Step();

            /* Holding the button repeats after a short delay, like the native spin buttons. */
            this.repeatTimer.Interval = 400;
            this.repeatTimer.Start();
            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.EndDrag();
            this.repeatTimer.Stop();
            this.pressedPart = SpinPart.None;
            this.Invalidate();
        }


        private void RepeatTimer_Tick(object sender, EventArgs e)
        {
            this.repeatTimer.Interval = 60;

            if (this.pressedPart == this.hotPart)
                this.Step();
        }


        private void Step()
        {
            if (this.pressedPart == SpinPart.Up)
                this.UpButton();
            else if (this.pressedPart == SpinPart.Down)
                this.DownButton();
        }


        protected override void PaintAdornments(Graphics graphics)
        {
            if (this.HasSpinButtons == false)
                return;

            this.PaintPart(graphics, SpinPart.Up, ChevronDirection.Up);
            this.PaintPart(graphics, SpinPart.Down, ChevronDirection.Down);
        }


        private void PaintPart(Graphics graphics, SpinPart part, ChevronDirection direction)
        {
            Palette palette = this.Palette;
            RectangleF bounds = this.GetPartBounds(part);
            bool isPressed = this.pressedPart == part && this.hotPart == part;
            bool isHot = this.hotPart == part || (this.ForcedState == VisualState.PointerOver && part == SpinPart.Up);

            Color fill = this.IsEnabled == false ? Color.Transparent : isPressed ? palette.SubtleFillTertiary : isHot ? palette.SubtleFillSecondary : Color.Transparent;
            Rendering.FillRoundedRectangle(graphics, fill, bounds, this.Dip(Rendering.ControlCornerRadius));

            Color background = Rendering.Compose(this.GetFillColor(), this.SurfaceColor);
            Color glyph = Rendering.Compose(this.colors.Glyph.Resolve(this.GetInputColorState(), this.IsEnabled ? (isPressed ? palette.TextTertiary : palette.TextSecondary) : palette.TextDisabled), background);
            PointF center = new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
            Rendering.DrawChevron(graphics, center, this.Dip(10f), direction, glyph, this.Dip(1.2f));
        }
    }
}
