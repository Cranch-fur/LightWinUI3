using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* Where the tick marks of a LightSlider are drawn, the values of the WinUI TickPlacement. */
    public enum TickPlacement
    {
        None,
        TopLeft,
        BottomRight,
        Outside,
        Inline,
    }






    /* What a LightSlider snaps to while it's moved: StepFrequency, or the ticks of TickFrequency. */
    public enum SliderSnapsTo
    {
        StepValues,
        Ticks,
    }






    /*
        * The WinUI Slider: a click moves the thumb straight to the pointer, values can have decimals.
        * Beyond WinUI it can label its ticks, draw minor ticks between them and color the ticks the thumb has passed.
        * LightTrackBar is the WinForms TrackBar in the same look.
    */
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("Value")]
    [DefaultBindingProperty("Value")]
    [ToolboxBitmap(typeof(TrackBar))]
    public partial class LightSlider : LightControl
    {
        private readonly SliderColors colors = new SliderColors();
        private double minimum = 0d;
        private double maximum = 100d;
        private double value = 0d;
        private double stepFrequency = 1d;
        private double tickFrequency = 0d;
        private double minorTickFrequency = 0d;
        private SliderSnapsTo snapsTo = SliderSnapsTo.StepValues;
        private TickPlacement tickPlacement = TickPlacement.BottomRight;
        private Orientation orientation = Orientation.Horizontal;
        private bool isDirectionReversed = false;
        private bool isThumbToolTipEnabled = false;
        private string thumbToolTipFormat = "";
        private string header = "";
        private bool showTickLabels = false;
        private string tickLabelFormat = "";
        private bool highlightPassedTicks = false;
        private bool isDragging = false;
        private LightToolTipPopup thumbToolTip = null;


        [Category("Behavior")]
        [Description("The position of the thumb, between Minimum and Maximum.")]
        [DefaultValue(0d)]
        [Bindable(true)]
        public double Value
        {
            get { return this.value; }
            set
            {
                double clamped = Math.Max(this.minimum, Math.Min(this.maximum, value));
                if (clamped == this.value)
                    return;

                this.value = clamped;
                this.Invalidate();
                this.UpdateThumbToolTip();
                this.OnValueChanged(EventArgs.Empty);
            }
        }


        [Category("Behavior")]
        [Description("The lowest value.")]
        [DefaultValue(0d)]
        [RefreshProperties(RefreshProperties.All)]
        public double Minimum
        {
            get { return this.minimum; }
            set
            {
                this.minimum = value;
                this.maximum = Math.Max(this.maximum, value);
                this.Value = this.value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The highest value.")]
        [DefaultValue(100d)]
        [RefreshProperties(RefreshProperties.All)]
        public double Maximum
        {
            get { return this.maximum; }
            set
            {
                this.maximum = value;
                this.minimum = Math.Min(this.minimum, value);
                this.Value = this.value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("How far the arrow keys and the mouse wheel move the thumb.")]
        [DefaultValue(1d)]
        public double SmallChange { get; set; } = 1d;


        [Category("Behavior")]
        [Description("How far Page Up and Page Down move the thumb.")]
        [DefaultValue(10d)]
        public double LargeChange { get; set; } = 10d;


        [Category("Behavior")]
        [Description("The steps the value snaps to while the slider is moved, 0 lets it take any value.")]
        [DefaultValue(1d)]
        public double StepFrequency
        {
            get { return this.stepFrequency; }
            set { this.stepFrequency = Math.Max(0d, value); }
        }


        [Category("Behavior")]
        [Description("Whether moving the slider snaps to StepFrequency or to the ticks of TickFrequency.")]
        [DefaultValue(SliderSnapsTo.StepValues)]
        public SliderSnapsTo SnapsTo
        {
            get { return this.snapsTo; }
            set { this.snapsTo = value; }
        }


        [Category("Appearance")]
        [Description("Distance between two tick marks, 0 for no ticks.")]
        [DefaultValue(0d)]
        public double TickFrequency
        {
            get { return this.tickFrequency; }
            set
            {
                this.tickFrequency = Math.Max(0d, value);
                this.EnsureRoom();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Where the ticks are drawn: above or left, below or right, on both sides, across the track or nowhere.")]
        [DefaultValue(TickPlacement.BottomRight)]
        public TickPlacement TickPlacement
        {
            get { return this.tickPlacement; }
            set
            {
                this.tickPlacement = value;
                this.EnsureRoom();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Horizontal or vertical, a vertical slider has Minimum at the bottom.")]
        [DefaultValue(Orientation.Horizontal)]
        public Orientation Orientation
        {
            get { return this.orientation; }
            set
            {
                if (this.orientation == value)
                    return;

                this.orientation = value;
                if (this.IsHandleCreated)
                    this.Size = new Size(this.Height, this.Width);

                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Puts Maximum on the left, or at the bottom of a vertical slider. The arrow keys follow the direction on screen.")]
        [DefaultValue(false)]
        public bool IsDirectionReversed
        {
            get { return this.isDirectionReversed; }
            set
            {
                this.isDirectionReversed = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Shows the value in a bubble above the thumb while it's dragged.")]
        [DefaultValue(false)]
        public bool IsThumbToolTipEnabled
        {
            get { return this.isThumbToolTipEnabled; }
            set { this.isThumbToolTipEnabled = value; }
        }


        [Category("Behavior")]
        [Description("A .NET number format for the value bubble, e.g. 0.0 or 0'%'. Empty shows as many decimals as StepFrequency has.")]
        [DefaultValue("")]
        public string ThumbToolTipFormat
        {
            get { return this.thumbToolTipFormat; }
            set { this.thumbToolTipFormat = value ?? ""; }
        }


        [Category("Appearance")]
        [Description("Text above the slider, empty for none.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string Header
        {
            get { return this.header; }
            set
            {
                this.header = value ?? "";
                this.EnsureRoom();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Distance between the short ticks drawn between the ticks of TickFrequency, 0 for none.")]
        [DefaultValue(0d)]
        public double MinorTickFrequency
        {
            get { return this.minorTickFrequency; }
            set
            {
                this.minorTickFrequency = Math.Max(0d, value);
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Writes the value under every tick of TickFrequency, or above it when the ticks are on top. Without ticks Minimum and Maximum are labeled.")]
        [DefaultValue(false)]
        public bool ShowTickLabels
        {
            get { return this.showTickLabels; }
            set
            {
                this.showTickLabels = value;
                this.EnsureRoom();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("A .NET number format for the tick labels, e.g. 0 or 0'°'. Empty writes the value as it is.")]
        [DefaultValue("")]
        public string TickLabelFormat
        {
            get { return this.tickLabelFormat; }
            set
            {
                this.tickLabelFormat = value ?? "";
                this.EnsureRoom();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Draws the ticks and labels the thumb has passed in the color of the filled track.")]
        [DefaultValue(false)]
        public bool HighlightPassedTicks
        {
            get { return this.highlightPassedTicks; }
            set
            {
                this.highlightPassedTicks = value;
                this.Invalidate();
            }
        }


        [Category("Action")]
        public event EventHandler ValueChanged;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public SliderColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Header; }
        }


        public LightSlider()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.Selectable, true);
        }


        /* Legacy sizes the control like a WinForms TrackBar, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms TrackBar: 104 pixels wide. Modern uses the WinUI 3 size: 200 pixels wide. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(200, 32) : new Size(104, 32); }
        }


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        private bool IsVertical
        {
            get { return this.orientation == Orientation.Vertical; }
        }


        private float ThumbRadius
        {
            get { return this.Dip(10f); }
        }


        private Font LabelFont
        {
            get { return ResourceFonts.Resolve(this, Typography.GetFont(TextStyle.Caption)); }
        }


        private int HeaderHeight
        {
            get { return this.header.Length == 0 ? 0 : Rendering.MeasureText(this.header, this.Font).Height + this.DipInt(4); }
        }


        /* Labels go on the side of the ticks, below or right unless the ticks are only on top. */
        private bool AreLabelsBefore
        {
            get { return this.tickPlacement == TickPlacement.TopLeft; }
        }


        /* Room the labels need across the track: their height beside a horizontal slider, their width beside a vertical one. */
        private int LabelRoom
        {
            get
            {
                if (this.showTickLabels == false)
                    return 0;

                if (this.IsVertical == false)
                    return this.LabelFont.Height + this.DipInt(2);

                int width = 0;
                foreach (double tick in this.GetTicks(this.tickFrequency, true))
                    width = Math.Max(width, Rendering.MeasureText(this.FormatTickLabel(tick), this.LabelFont).Width);

                return width + this.DipInt(4);
            }
        }


        /* The middle of the track across it: the 32 pixel band of the track with the labels beside it, centered in the control below the header. */
        private float Across
        {
            get
            {
                int band = this.DipInt(32);
                int labels = this.LabelRoom;
                int header = this.IsVertical ? 0 : this.HeaderHeight;
                int total = header + band + labels;
                float offset = Math.Max(0f, ((this.IsVertical ? this.Width : this.Height) - total) / 2f);
                return offset + header + (this.AreLabelsBefore ? labels : 0) + band / 2f;
            }
        }


        private float TrackStart
        {
            get { return this.ThumbRadius; }
        }


        /* A vertical slider leaves the header room at the top. */
        private float TrackLength
        {
            get
            {
                float length = this.IsVertical ? this.Height - this.HeaderHeight : this.Width;
                return Math.Max(1f, length - this.ThumbRadius * 2f);
            }
        }


        /* Position along the track, from the left or from the bottom, mirrored by IsDirectionReversed. */
        private float PositionOf(double position)
        {
            double fraction = this.maximum == this.minimum ? 0d : (position - this.minimum) / (this.maximum - this.minimum);
            if (this.isDirectionReversed)
                fraction = 1d - fraction;

            return this.TrackStart + this.TrackLength * (float)fraction;
        }


        private PointF ToPoint(float position, float across)
        {
            return this.IsVertical ? new PointF(across, this.Height - position) : new PointF(position, across);
        }


        private double ValueAt(Point point)
        {
            float position = this.IsVertical ? this.Height - point.Y : point.X;
            double fraction = Math.Max(0f, Math.Min(1f, (position - this.TrackStart) / this.TrackLength));
            if (this.isDirectionReversed)
                fraction = 1d - fraction;

            return this.minimum + fraction * (this.maximum - this.minimum);
        }


        /* Rounds to the nearest step, or tick with SnapsTo Ticks, counted from Minimum. */
        private double Snap(double position)
        {
            double step = this.snapsTo == SliderSnapsTo.Ticks && this.tickFrequency > 0d ? this.tickFrequency : this.stepFrequency;
            if (step <= 0d)
                return position;

            double snapped = this.minimum + Math.Round((position - this.minimum) / step) * step;
            return Math.Round(Math.Max(this.minimum, Math.Min(this.maximum, snapped)), 10);
        }


        /* The values of the ticks every frequency steps from Minimum, with Maximum always included when it's asked for. */
        private List<double> GetTicks(double frequency, bool isMaximumIncluded)
        {
            List<double> ticks = new List<double>();
            double range = this.maximum - this.minimum;
            if (range <= 0d)
                return ticks;

            if (frequency <= 0d)
            {
                ticks.Add(this.minimum);
                ticks.Add(this.maximum);
                return ticks;
            }

            int count = (int)Math.Min(10000d, Math.Floor(range / frequency + 1e-9));
            for (int i = 0; i <= count; i++)
                ticks.Add(Math.Round(this.minimum + i * frequency, 10));

            if (isMaximumIncluded && Math.Abs(ticks[ticks.Count - 1] - this.maximum) > 1e-9)
                ticks.Add(this.maximum);

            return ticks;
        }


        private string FormatTickLabel(double tick)
        {
            return this.tickLabelFormat.Length == 0 ? tick.ToString(CultureInfo.CurrentCulture) : tick.ToString(this.tickLabelFormat, CultureInfo.CurrentCulture);
        }


        /* The value as the bubble shows it, by default with as many decimals as StepFrequency. */
        private string FormatThumbValue()
        {
            if (this.thumbToolTipFormat.Length > 0)
                return this.value.ToString(this.thumbToolTipFormat, CultureInfo.CurrentCulture);

            string step = this.stepFrequency.ToString(CultureInfo.InvariantCulture);
            int dot = step.IndexOf('.');
            int decimals = dot < 0 || step.Contains("E") ? 0 : step.Length - dot - 1;
            return this.value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
        }


        /* While there's a header or tick labels, the slider grows to show them, in the designer as well. Without them it can be sized freely. */
        private void EnsureRoom()
        {
            this.RequestAutoSize();
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.EnsureRoom();
        }


        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            this.EnsureRoom();
        }


        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (this.header.Length > 0 || this.showTickLabels)
            {
                Size needed = this.GetPreferredSize(Size.Empty);
                if (this.IsVertical)
                    width = Math.Max(width, needed.Width);
                else
                    height = Math.Max(height, needed.Height);
            }

            base.SetBoundsCore(x, y, width, height, specified);
        }


        public override Size GetPreferredSize(Size proposedSize)
        {
            int across = this.DipInt(32) + this.LabelRoom;
            if (this.IsVertical)
                return new Size(across, Math.Max(this.Height, this.HeaderHeight + this.DipInt(64)));

            return new Size(Math.Max(this.Width, this.DipInt(64)), across + this.HeaderHeight);
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
                return;

            this.isDragging = true;
            this.SetValueByUser(this.Snap(this.ValueAt(e.Location)));
            this.UpdateThumbToolTip();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.isDragging)
                this.SetValueByUser(this.Snap(this.ValueAt(e.Location)));
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.isDragging = false;
            this.HideThumbToolTip();
        }


        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (this.Capture == false && this.isDragging)
            {
                this.isDragging = false;
                this.HideThumbToolTip();
            }
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            /* Like the WinForms TrackBar, the wheel moves the slider whenever it reaches the control, focused or not. */
            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null)
            {
                if (handled.Handled)
                    return;

                handled.Handled = true;
            }

            this.SetValueByUser(this.Snap(this.value + (e.Delta > 0 ? this.SmallChange : -this.SmallChange)));
        }


        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }


        /* The arrow keys move the thumb the way they point, so IsDirectionReversed turns their effect around. */
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            double direction = this.isDirectionReversed ? -1d : 1d;
            switch (e.KeyCode)
            {
                case Keys.Right:
                case Keys.Up:
                    this.SetValueByUser(this.Snap(this.value + this.SmallChange * direction));
                    break;
                case Keys.Left:
                case Keys.Down:
                    this.SetValueByUser(this.Snap(this.value - this.SmallChange * direction));
                    break;
                case Keys.PageUp:
                    this.SetValueByUser(this.Snap(this.value + this.LargeChange));
                    break;
                case Keys.PageDown:
                    this.SetValueByUser(this.Snap(this.value - this.LargeChange));
                    break;
                case Keys.Home:
                    this.SetValueByUser(this.minimum);
                    break;
                case Keys.End:
                    this.SetValueByUser(this.maximum);
                    break;
            }
        }


        private void UpdateThumbToolTip()
        {
            if (this.isThumbToolTipEnabled == false || this.isDragging == false || this.IsHandleCreated == false)
                return;

            if (this.thumbToolTip == null)
                this.thumbToolTip = new LightToolTipPopup();

            PointF center = this.ToPoint(this.PositionOf(this.value), this.Across);
            Point anchor = this.PointToScreen(new Point((int)Math.Round(center.X), (int)Math.Round(center.Y - this.ThumbRadius)));
            this.thumbToolTip.TipText = this.FormatThumbValue();
            this.thumbToolTip.ShowAbove(this, anchor, this.DipInt(4));
        }


        private void HideThumbToolTip()
        {
            if (this.thumbToolTip != null)
                this.thumbToolTip.Dismiss();
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            VisualState state = this.CurrentState;
            bool isEnabled = this.IsEnabled;
            float across = this.Across;
            float thickness = this.Dip(4f);
            float thumb = this.PositionOf(this.value);
            float start = this.PositionOf(this.minimum);
            ColorState surfaceState = ColorStates.ForSurface(isEnabled);
            ColorState thumbState = ColorStates.ForButton(isEnabled, state == VisualState.Pressed || this.isDragging, state == VisualState.PointerOver);

            if (this.header.Length > 0)
            {
                Color headerColor = this.colors.Header.Resolve(surfaceState, this.GetTextColor(isEnabled ? palette.TextPrimary : palette.TextDisabled));
                int top = this.IsVertical ? 0 : (int)Math.Round(across - this.DipInt(32) / 2f - (this.AreLabelsBefore ? this.LabelRoom : 0) - this.HeaderHeight);
                Rendering.DrawText(graphics, this.header, this.Font, new Rectangle(0, top, this.Width, this.HeaderHeight), headerColor, this.SurfaceColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            Color trackColor = this.colors.Track.Resolve(surfaceState, isEnabled ? palette.ControlStrongFillDefault : palette.ControlStrongFillDisabled);
            Color fillColor = this.colors.Value.Resolve(surfaceState, isEnabled ? palette.AccentDefault : palette.AccentDisabled);
            this.FillTrack(graphics, trackColor, this.TrackStart, this.TrackStart + this.TrackLength, across, thickness);
            this.FillTrack(graphics, fillColor, Math.Min(start, thumb), Math.Max(start, thumb), across, thickness);

            this.PaintTicks(graphics, across, surfaceState, trackColor, fillColor);

            /* The thumb: a raised disc with an accent dot that grows on hover and shrinks while pressed. */
            PointF center = this.ToPoint(thumb, across);
            float outer = this.ThumbRadius;
            Color thumbColor = this.colors.Thumb.Resolve(thumbState, palette.ControlSolidFill);
            Rendering.FillCircle(graphics, thumbColor, center, outer);
            Rendering.DrawElevationBorder(graphics, new RectangleF(center.X - outer, center.Y - outer, outer * 2f, outer * 2f), outer, palette.ControlStrokeDefault, palette.ControlStrokeSecondary, this.ScaleFactor);

            float inner = isEnabled == false ? 6f : state == VisualState.Pressed || this.isDragging ? 5f : state == VisualState.PointerOver ? 7f : 6f;
            Color innerColor = isEnabled == false ? palette.AccentDisabled : state == VisualState.Pressed ? palette.AccentTertiary : state == VisualState.PointerOver ? palette.AccentSecondary : palette.AccentDefault;
            innerColor = this.colors.ThumbCenter.Resolve(thumbState, innerColor);
            Rendering.FillCircle(graphics, Rendering.Compose(innerColor, thumbColor), center, this.Dip(inner));

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, new RectangleF(0f, 0f, this.Width, this.Height), this.Dip(Rendering.ControlCornerRadius), this.ScaleFactor);
        }


        /* Major ticks every TickFrequency, minor ones every MinorTickFrequency between them, and the labels beside the major ticks. */
        private void PaintTicks(Graphics graphics, float across, ColorState surfaceState, Color trackColor, Color fillColor)
        {
            Palette palette = this.Palette;
            Color tickColor = this.colors.Tick.Resolve(surfaceState, trackColor);
            Color labelColor = this.colors.TickLabel.Resolve(surfaceState, this.IsEnabled ? palette.TextSecondary : palette.TextDisabled);
            bool hasTicks = this.tickPlacement != TickPlacement.None && this.tickFrequency > 0d && this.maximum > this.minimum;

            if (hasTicks)
            {
                List<double> majors = this.GetTicks(this.tickFrequency, false);

                if (this.minorTickFrequency > 0d)
                {
                    foreach (double tick in this.GetTicks(this.minorTickFrequency, false))
                    {
                        bool isMajor = majors.Exists(major => Math.Abs(major - tick) < 1e-9);
                        if (isMajor == false)
                            this.PaintTick(graphics, tick, across, false, this.TickColorOf(tick, tickColor, fillColor));
                    }
                }

                foreach (double tick in majors)
                    this.PaintTick(graphics, tick, across, true, this.TickColorOf(tick, tickColor, fillColor));
            }

            if (this.showTickLabels == false || this.maximum <= this.minimum)
                return;

            Font font = this.LabelFont;
            float labelStart = this.AreLabelsBefore ? across - this.Dip(16f) - this.Dip(2f) : across + this.Dip(16f) + this.Dip(2f);

            foreach (double tick in this.GetTicks(hasTicks ? this.tickFrequency : 0d, false))
            {
                string text = this.FormatTickLabel(tick);
                Size size = Rendering.MeasureText(text, font);
                float position = this.PositionOf(tick);
                Color color = this.TickColorOf(tick, labelColor, fillColor);
                Rectangle bounds;

                if (this.IsVertical)
                {
                    float y = this.Height - position - size.Height / 2f;
                    float x = this.AreLabelsBefore ? labelStart - size.Width : labelStart;
                    bounds = new Rectangle((int)Math.Round(x), (int)Math.Round(y), size.Width, size.Height);
                }
                else
                {
                    float x = Math.Max(0f, Math.Min(this.Width - size.Width, position - size.Width / 2f));
                    float y = this.AreLabelsBefore ? labelStart - size.Height : labelStart;
                    bounds = new Rectangle((int)Math.Round(x), (int)Math.Round(y), size.Width, size.Height);
                }

                Rendering.DrawText(graphics, text, font, bounds, color, this.SurfaceColor, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }


        /* With HighlightPassedTicks, the ticks from Minimum up to the value take the color of the filled track. */
        private Color TickColorOf(double tick, Color normal, Color passed)
        {
            return this.highlightPassedTicks && tick <= this.value + 1e-9 ? passed : normal;
        }


        /* Outside ticks start 8 pixels from the middle of the track, minor ones are half as long. Inline ticks cross the track. */
        private void PaintTick(Graphics graphics, double tick, float across, bool isMajor, Color color)
        {
            float position = this.PositionOf(tick);
            float length = this.Dip(isMajor ? 4f : 2f);
            float width = Math.Max(1f, this.ScaleFactor);

            using (SolidBrush brush = new SolidBrush(color))
            {
                if (this.tickPlacement == TickPlacement.Inline)
                {
                    float half = this.Dip(isMajor ? 5f : 3f);
                    graphics.FillRectangle(brush, this.TickRect(position, across - half, width, half * 2f));
                    return;
                }

                if (this.tickPlacement == TickPlacement.TopLeft || this.tickPlacement == TickPlacement.Outside)
                    graphics.FillRectangle(brush, this.TickRect(position, across - this.Dip(8f) - length, width, length));

                if (this.tickPlacement == TickPlacement.BottomRight || this.tickPlacement == TickPlacement.Outside)
                    graphics.FillRectangle(brush, this.TickRect(position, across + this.Dip(8f), width, length));
            }
        }


        private RectangleF TickRect(float position, float start, float width, float length)
        {
            PointF point = this.ToPoint(position, start);
            return this.IsVertical
                ? new RectangleF(start, point.Y - width / 2f, length, width)
                : new RectangleF(point.X - width / 2f, start, width, length);
        }


        private void FillTrack(Graphics graphics, Color color, float from, float to, float across, float thickness)
        {
            if (to <= from)
                return;

            RectangleF rect = this.IsVertical
                ? new RectangleF(across - thickness / 2f, this.Height - to, thickness, to - from)
                : new RectangleF(from, across - thickness / 2f, to - from, thickness);

            Rendering.FillRoundedRectangle(graphics, color, rect, thickness / 2f);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.thumbToolTip != null)
            {
                this.thumbToolTip.Dispose();
                this.thumbToolTip = null;
            }

            base.Dispose(disposing);
        }
    }







    public enum ProgressState
    {
        Normal,
        Paused,
        Error,
    }






    [ToolboxBitmap(typeof(ProgressBar))]
    public partial class LightProgressBar : LightControl
    {
        private readonly ProgressBarColors colors = new ProgressBarColors();
        private int minimum = 0;
        private int maximum = 100;
        private int value = 0;
        private bool isIndeterminate = false;
        private ProgressState state = ProgressState.Normal;
        private readonly AnimatedValue displayedValue;


        [Category("Behavior")]
        [Description("Progress between Minimum and Maximum.")]
        [DefaultValue(0)]
        [Bindable(true)]
        public int Value
        {
            get { return this.value; }
            set
            {
                this.value = Math.Max(this.minimum, Math.Min(this.maximum, value));
                this.displayedValue.Set(this.Fraction, this.IsAnimated);
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [DefaultValue(0)]
        public int Minimum
        {
            get { return this.minimum; }
            set
            {
                this.minimum = value;
                this.maximum = Math.Max(this.maximum, value);
                this.Value = this.value;
            }
        }


        [Category("Behavior")]
        [DefaultValue(100)]
        public int Maximum
        {
            get { return this.maximum; }
            set
            {
                this.maximum = value;
                this.minimum = Math.Min(this.minimum, value);
                this.Value = this.value;
            }
        }


        [Category("Behavior")]
        [Description("Shows endless motion instead of a value, for work of unknown length.")]
        [DefaultValue(false)]
        public bool IsIndeterminate
        {
            get { return this.isIndeterminate; }
            set
            {
                this.isIndeterminate = value;
                this.UpdateAnimation();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Paused shows the bar in the caution color, Error in the critical color.")]
        [DefaultValue(ProgressState.Normal)]
        public ProgressState State
        {
            get { return this.state; }
            set
            {
                this.state = value;
                this.UpdateAnimation();
                this.Invalidate();
            }
        }


        /* A fixed point of the indeterminate animation from 0 to 1, used by previews. -1 animates normally. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ForcedPhase { get; set; } = -1f;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ProgressBarColors Colors
        {
            get { return this.colors; }
        }


        public LightProgressBar()
        {
            this.colors.Changed += Colors_Changed;
            this.displayedValue = new AnimatedValue(this, 0f);
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
        }


        /* Legacy sizes the control like a WinForms ProgressBar, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms ProgressBar: 100 by 23 pixels. Modern uses the WinUI 3 size: the thin WinUI bar, 200 by 4 pixels. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(200, 4) : new Size(100, 23); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Animator.Unsubscribe(Animator_Frame);

            base.Dispose(disposing);
        }


        private float Fraction
        {
            get { return this.maximum == this.minimum ? 0f : (float)(this.value - this.minimum) / (this.maximum - this.minimum); }
        }


        private void UpdateAnimation()
        {
            if (this.isIndeterminate && this.state == ProgressState.Normal && this.DesignMode == false && this.Visible)
                Animator.Subscribe(Animator_Frame);
            else
                Animator.Unsubscribe(Animator_Frame);
        }


        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            this.UpdateAnimation();
        }


        private void Animator_Frame(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            float center = this.Height / 2f;
            float thickness = Math.Min(this.Height, this.Dip(3f));
            float width = this.Width;

            ColorState colorState = ColorStates.ForSurface(this.IsEnabled);
            Color indicator = this.IsEnabled == false ? palette.AccentDisabled : this.state == ProgressState.Paused ? palette.Caution : this.state == ProgressState.Error ? palette.Critical : palette.AccentDefault;
            StateColors indicatorColors = this.state == ProgressState.Paused ? this.colors.PausedIndicator : this.state == ProgressState.Error ? this.colors.ErrorIndicator : this.colors.Indicator;
            indicator = indicatorColors.Resolve(colorState, indicator);

            /* Determinate bars show a thin track, indeterminate ones only the moving segment. */
            if (this.isIndeterminate == false)
            {
                float trackThickness = Math.Max(1f, (float)Math.Floor(this.ScaleFactor));
                using (SolidBrush brush = new SolidBrush(this.colors.Track.Resolve(colorState, palette.ControlStrongStrokeDefault)))
                {
                    graphics.FillRectangle(brush, 0f, center - trackThickness / 2f, width, trackThickness);
                }

                float filled = width * this.displayedValue.Value;
                if (filled > 0f)
                    Rendering.FillRoundedRectangle(graphics, indicator, new RectangleF(0f, center - thickness / 2f, filled, thickness), thickness / 2f);

                return;
            }

            if (this.state != ProgressState.Normal)
            {
                Rendering.FillRoundedRectangle(graphics, indicator, new RectangleF(0f, center - thickness / 2f, width, thickness), thickness / 2f);
                return;
            }

            /* Two segments chase each other across the bar, the second one faster and wider, as in WinUI. */
            float phase = this.ForcedPhase >= 0f ? this.ForcedPhase : (Animator.Clock % 2000) / 2000f;
            this.PaintSegment(graphics, indicator, phase * 1.6f - 0.4f, 0.4f, center, thickness);
            this.PaintSegment(graphics, indicator, ((phase + 0.45f) % 1f) * 1.9f - 0.9f, 0.6f, center, thickness);
        }


        private void PaintSegment(Graphics graphics, Color color, float start, float length, float center, float thickness)
        {
            float from = Math.Max(0f, start) * this.Width;
            float to = Math.Min(1f, start + length) * this.Width;

            if (to - from > 1f)
                Rendering.FillRoundedRectangle(graphics, color, new RectangleF(from, center - thickness / 2f, to - from, thickness), thickness / 2f);
        }
    }






    [ToolboxBitmap(typeof(ProgressBar))]
    public class LightProgressRing : LightControl
    {
        private readonly ProgressRingColors colors = new ProgressRingColors();
        private bool isActive = true;
        private bool isIndeterminate = true;
        private int value = 0;


        [Category("Behavior")]
        [Description("Whether the ring is shown and spinning.")]
        [DefaultValue(true)]
        public bool IsActive
        {
            get { return this.isActive; }
            set
            {
                this.isActive = value;
                this.UpdateAnimation();
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Spins endlessly when true, shows Value out of 100 when false.")]
        [DefaultValue(true)]
        public bool IsIndeterminate
        {
            get { return this.isIndeterminate; }
            set
            {
                this.isIndeterminate = value;
                this.UpdateAnimation();
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Progress from 0 to 100 when the ring isn't indeterminate.")]
        [DefaultValue(0)]
        public int Value
        {
            get { return this.value; }
            set
            {
                this.value = Math.Max(0, Math.Min(100, value));
                this.Invalidate();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ForcedPhase { get; set; } = -1f;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ProgressRingColors Colors
        {
            get { return this.colors; }
        }


        public LightProgressRing()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
        }


        protected override Size DefaultSize
        {
            get { return new Size(32, 32); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Animator.Unsubscribe(Animator_Frame);

            base.Dispose(disposing);
        }


        private void UpdateAnimation()
        {
            if (this.isActive && this.isIndeterminate && this.DesignMode == false && this.Visible)
                Animator.Subscribe(Animator_Frame);
            else
                Animator.Unsubscribe(Animator_Frame);
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.UpdateAnimation();
        }


        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            this.UpdateAnimation();
        }


        private void Animator_Frame(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            if (this.isActive == false)
                return;

            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            float size = Math.Min(this.Width, this.Height);
            float thickness = Math.Max(2f, size / 8f);
            RectangleF ring = new RectangleF((this.Width - size) / 2f + thickness / 2f, (this.Height - size) / 2f + thickness / 2f, size - thickness, size - thickness);
            ColorState colorState = ColorStates.ForSurface(this.IsEnabled);
            Color color = this.colors.Indicator.Resolve(colorState, this.IsEnabled ? palette.AccentDefault : palette.AccentDisabled);

            using (Pen pen = new Pen(color, thickness))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                if (this.isIndeterminate == false)
                {
                    using (Pen track = new Pen(this.colors.Track.Resolve(colorState, palette.ControlStrongStrokeDisabled), thickness))
                    {
                        graphics.DrawEllipse(track, ring);
                    }

                    if (this.value > 0)
                        graphics.DrawArc(pen, ring, -90f, 360f * this.value / 100f);

                    return;
                }

                /* The arc keeps turning while its length breathes between short and long. */
                float phase = this.ForcedPhase >= 0f ? this.ForcedPhase : (Animator.Clock % 1600) / 1600f;
                float sweep = 30f + 220f * (float)(0.5 - 0.5 * Math.Cos(phase * Math.PI * 2.0));
                float start = phase * 720f - 90f;
                graphics.DrawArc(pen, ring, start, sweep);
            }
        }
    }






    /* A scroll bar that stays thin until the pointer comes near, as in WinUI. */
    [DefaultEvent("Scroll")]
    [ToolboxBitmap(typeof(VScrollBar))]
    public partial class LightScrollBar : LightControl
    {
        private readonly ScrollBarColors colors = new ScrollBarColors();
        private enum ScrollPart
        {
            None,
            Decrease,
            Increase,
            TrackBefore,
            TrackAfter,
            Thumb,
        }


        private int minimum = 0;
        private int maximum = 100;
        private int value = 0;
        private int largeChange = 10;
        private Orientation orientation = Orientation.Vertical;
        private ScrollPart pressedPart = ScrollPart.None;
        private float dragOffset = 0f;
        private readonly AnimatedValue expansion;
        private readonly Timer repeatTimer = new Timer();

        /* Set when the bar stands in for the native scroll bar of another window: the color behind it, and no thumb while nothing scrolls. */
        internal Color overlayBackground = Color.Empty;
        internal bool hidesFullThumb = false;


        [Category("Behavior")]
        [DefaultValue(0)]
        [Bindable(true)]
        public int Value
        {
            get { return this.value; }
            set
            {
                int clamped = Math.Max(this.minimum, Math.Min(this.MaximumValue, value));
                if (clamped == this.value)
                    return;

                this.value = clamped;
                this.Invalidate();
                this.OnValueChanged(EventArgs.Empty);
            }
        }


        [Category("Behavior")]
        [DefaultValue(0)]
        public int Minimum
        {
            get { return this.minimum; }
            set
            {
                this.minimum = value;
                this.Value = this.value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [DefaultValue(100)]
        public int Maximum
        {
            get { return this.maximum; }
            set
            {
                this.maximum = value;
                this.Value = this.value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Change made by the arrow buttons.")]
        [DefaultValue(1)]
        public int SmallChange { get; set; } = 1;


        [Category("Behavior")]
        [Description("Change made by clicking the track, also the size of the thumb relative to the range.")]
        [DefaultValue(10)]
        public int LargeChange
        {
            get { return this.largeChange; }
            set
            {
                this.largeChange = Math.Max(1, value);
                this.Value = this.value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [DefaultValue(Orientation.Vertical)]
        public Orientation Orientation
        {
            get { return this.orientation; }
            set
            {
                if (this.orientation == value)
                    return;

                this.orientation = value;
                if (this.IsHandleCreated)
                    this.Size = new Size(this.Height, this.Width);

                this.Invalidate();
            }
        }


        [Category("Action")]
        public event ScrollEventHandler Scroll;


        [Category("Action")]
        public event EventHandler ValueChanged;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ScrollBarColors Colors
        {
            get { return this.colors; }
        }


        public LightScrollBar()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
            this.expansion = new AnimatedValue(this, 0f);
            this.repeatTimer.Tick += RepeatTimer_Tick;
        }


        /* Legacy sizes the control like a WinForms scroll bar, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms scroll bar: 17 by 80 pixels. Modern uses the WinUI 3 size: 16 by 160 pixels. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(16, 160) : new Size(17, 80); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                this.repeatTimer.Dispose();

            base.Dispose(disposing);
        }


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        internal bool IsDragging
        {
            get { return this.pressedPart == ScrollPart.Thumb; }
        }


        /* Takes the state of a native scroll bar without raising Scroll or ValueChanged. */
        internal void SetState(int minimum, int maximum, int largeChange, int value)
        {
            largeChange = Math.Max(1, largeChange);
            maximum = Math.Max(minimum, maximum);
            if (this.minimum == minimum && this.maximum == maximum && this.largeChange == largeChange && this.value == value)
                return;

            this.minimum = minimum;
            this.maximum = maximum;
            this.largeChange = largeChange;
            this.value = Math.Max(this.minimum, Math.Min(this.MaximumValue, value));
            this.Invalidate();
        }


        private bool CanScroll
        {
            get { return this.maximum - this.minimum + 1 > this.largeChange; }
        }


        /* A covered window with a light background in a dark theme, or the other way round, gets the bar colors of its own brightness. */
        private bool IsOnLight
        {
            get
            {
                Color behind = this.BehindColor;
                return behind.R * 0.299f + behind.G * 0.587f + behind.B * 0.114f > 128f;
            }
        }


        private bool IsOffTheme
        {
            get { return this.overlayBackground.IsEmpty == false && this.IsOnLight == Theme.IsDark; }
        }


        private Color OffThemeThumb
        {
            get
            {
                if (this.IsEnabled == false)
                    return this.IsOnLight ? Color.FromArgb(0x5C, 0, 0, 0) : Color.FromArgb(0x5D, 0xFF, 0xFF, 0xFF);

                return this.IsOnLight ? Color.FromArgb(0x72, 0, 0, 0) : Color.FromArgb(0x8B, 0xFF, 0xFF, 0xFF);
            }
        }


        private Color BehindColor
        {
            get { return this.overlayBackground.IsEmpty ? this.SurfaceColor : this.overlayBackground; }
        }


        /* Like the native scroll bar the thumb stops LargeChange - 1 before Maximum. */
        private int MaximumValue
        {
            get { return Math.Max(this.minimum, this.maximum - this.largeChange + 1); }
        }


        private bool IsVertical
        {
            get { return this.orientation == Orientation.Vertical; }
        }


        private float Length
        {
            get { return this.IsVertical ? this.Height : this.Width; }
        }


        private float ArrowLength
        {
            get { return this.Dip(16f); }
        }


        private void GetThumb(out float start, out float length)
        {
            MeasureThumb(this.Length, this.ArrowLength, this.Dip(24f), this.minimum, this.maximum, this.largeChange, this.value, out start, out length);
        }


        /* Where the thumb starts along a bar of the given length, arrows included, and how long it is. Shared with the list of LightComboBox. */
        internal static void MeasureThumb(float barLength, float arrowLength, float minimumLength, int minimum, int maximum, int largeChange, int value, out float start, out float length)
        {
            float track = Math.Max(1f, barLength - arrowLength * 2f);
            int range = Math.Max(1, maximum - minimum + 1);
            int maximumValue = Math.Max(minimum, maximum - largeChange + 1);

            length = Math.Max(minimumLength, Math.Min(track, track * largeChange / range));
            float fraction = maximumValue == minimum ? 0f : (float)(value - minimum) / (maximumValue - minimum);
            start = arrowLength + (track - length) * fraction;
        }


        private ScrollPart HitTest(Point point)
        {
            float position = this.IsVertical ? point.Y : point.X;
            float start;
            float length;
            this.GetThumb(out start, out length);

            if (position < this.ArrowLength)
                return ScrollPart.Decrease;

            if (position > this.Length - this.ArrowLength)
                return ScrollPart.Increase;

            if (position < start)
                return ScrollPart.TrackBefore;

            if (position > start + length)
                return ScrollPart.TrackAfter;

            return ScrollPart.Thumb;
        }


        private void ApplyPart(ScrollPart part)
        {
            int oldValue = this.value;
            ScrollEventType type;

            switch (part)
            {
                case ScrollPart.Decrease:
                    this.Value -= this.SmallChange;
                    type = ScrollEventType.SmallDecrement;
                    break;
                case ScrollPart.Increase:
                    this.Value += this.SmallChange;
                    type = ScrollEventType.SmallIncrement;
                    break;
                case ScrollPart.TrackBefore:
                    this.Value -= this.largeChange;
                    type = ScrollEventType.LargeDecrement;
                    break;
                case ScrollPart.TrackAfter:
                    this.Value += this.largeChange;
                    type = ScrollEventType.LargeIncrement;
                    break;
                default:
                    return;
            }

            this.RaiseScroll(type, oldValue);
        }


        private void RaiseScroll(ScrollEventType type, int oldValue)
        {
            ScrollEventHandler handler = this.Scroll;
            if (handler != null)
                handler(this, new ScrollEventArgs(type, oldValue, this.value, this.IsVertical ? ScrollOrientation.VerticalScroll : ScrollOrientation.HorizontalScroll));
        }






        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            this.expansion.Set(1f, this.IsAnimated);
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            if (this.pressedPart == ScrollPart.None)
                this.expansion.Set(0f, this.IsAnimated);
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
                return;

            this.pressedPart = this.HitTest(e.Location);

            if (this.pressedPart == ScrollPart.Thumb)
            {
                float start;
                float length;
                this.GetThumb(out start, out length);
                this.dragOffset = (this.IsVertical ? e.Y : e.X) - start;
                return;
            }

            this.ApplyPart(this.pressedPart);
            this.repeatTimer.Interval = 400;
            this.repeatTimer.Start();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.pressedPart != ScrollPart.Thumb)
                return;

            float start;
            float length;
            this.GetThumb(out start, out length);

            float track = Math.Max(1f, this.Length - this.ArrowLength * 2f - length);
            float fraction = ((this.IsVertical ? e.Y : e.X) - this.dragOffset - this.ArrowLength) / track;
            int oldValue = this.value;
            this.Value = this.minimum + (int)Math.Round(Math.Max(0f, Math.Min(1f, fraction)) * (this.MaximumValue - this.minimum));

            if (oldValue != this.value)
                this.RaiseScroll(ScrollEventType.ThumbTrack, oldValue);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (this.pressedPart == ScrollPart.Thumb)
                this.RaiseScroll(ScrollEventType.EndScroll, this.value);

            this.pressedPart = ScrollPart.None;
            this.repeatTimer.Stop();

            if (this.ClientRectangle.Contains(e.Location) == false)
                this.expansion.Set(0f, this.IsAnimated);
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            int oldValue = this.value;
            this.Value -= Math.Sign(e.Delta) * this.SmallChange * SystemInformation.MouseWheelScrollLines;
            this.RaiseScroll(e.Delta > 0 ? ScrollEventType.SmallDecrement : ScrollEventType.SmallIncrement, oldValue);
        }


        private void RepeatTimer_Tick(object sender, EventArgs e)
        {
            this.repeatTimer.Interval = 50;

            ScrollPart part = this.HitTest(this.PointToClient(Cursor.Position));
            if (part == this.pressedPart)
                this.ApplyPart(part);
        }






        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            if (this.hidesFullThumb && this.CanScroll == false)
                return;

            Palette palette = this.Palette;
            float expanded = this.ForcedState == VisualState.Rest ? 0f : this.ForcedState != VisualState.Auto ? 1f : this.expansion.Value;
            ColorState colorState = ColorStates.ForSurface(this.IsEnabled);
            float start;
            float length;
            this.GetThumb(out start, out length);

            Color trackBase = this.colors.Track.Resolve(colorState, this.IsOffTheme ? (this.IsOnLight ? Color.FromArgb(249, 249, 249) : Color.FromArgb(44, 44, 44)) : palette.FlyoutBackground);
            Color arrowBase = this.colors.Arrow.Resolve(colorState, this.IsOffTheme ? this.OffThemeThumb : palette.ControlStrongFillDefault);
            Color arrow = Rendering.Compose(arrowBase, Rendering.Compose(trackBase, this.BehindColor));
            Color thumbColor = this.colors.Thumb.Resolve(colorState, this.IsOffTheme ? this.OffThemeThumb : this.IsEnabled ? palette.ControlStrongFillDefault : palette.ControlStrongFillDisabled);

            PaintBar(graphics, new RectangleF(0f, 0f, this.Width, this.Height), this.IsVertical, expanded, start, length, this.ArrowLength, trackBase, arrow, thumbColor, this.ScaleFactor);
        }


        /*
            * Paints a WinUI scroll bar into bounds, shared with the list of LightComboBox. Expanded runs from 0, a thin thumb at rest,
            * to 1, the track, the arrows and a wider thumb. The arrow color is opaque, it fades in with the track.
        */
        internal static void PaintBar(Graphics graphics, RectangleF bounds, bool isVertical, float expanded, float thumbStart, float thumbLength, float arrowLength, Color track, Color arrow, Color thumb, float scale)
        {
            float across = isVertical ? bounds.Width : bounds.Height;
            float thickness = (2f + 4f * expanded) * scale;

            if (expanded > 0.01f)
            {
                Rendering.FillRoundedRectangle(graphics, Color.FromArgb((int)(track.A * expanded), track), bounds, 6f * scale);

                Color arrowColor = Color.FromArgb((int)(255 * expanded), arrow);
                float half = arrowLength / 2f;

                if (isVertical)
                {
                    FillArrow(graphics, new PointF(bounds.X + across / 2f, bounds.Y + half), ChevronDirection.Up, arrowColor, scale);
                    FillArrow(graphics, new PointF(bounds.X + across / 2f, bounds.Bottom - half), ChevronDirection.Down, arrowColor, scale);
                }
                else
                {
                    FillArrow(graphics, new PointF(bounds.X + half, bounds.Y + across / 2f), ChevronDirection.Left, arrowColor, scale);
                    FillArrow(graphics, new PointF(bounds.Right - half, bounds.Y + across / 2f), ChevronDirection.Right, arrowColor, scale);
                }
            }

            /* The thin thumb rests near the outer edge, the expanded one sits in the middle. */
            float offset = (across - thickness) / 2f + (across / 2f - 4f * scale) * (1f - expanded) * 0.5f;
            RectangleF thumbBounds = isVertical
                                            ? new RectangleF(bounds.X + offset, bounds.Y + thumbStart, thickness, thumbLength)
                                            : new RectangleF(bounds.X + thumbStart, bounds.Y + offset, thumbLength, thickness);

            Rendering.FillRoundedRectangle(graphics, thumb, thumbBounds, thickness / 2f);
        }


        private static void FillArrow(Graphics graphics, PointF center, ChevronDirection direction, Color color, float scale)
        {
            float size = 4f * scale;
            PointF[] points;

            switch (direction)
            {
                case ChevronDirection.Up:
                    points = new PointF[] { new PointF(center.X, center.Y - size / 2f), new PointF(center.X + size, center.Y + size / 2f), new PointF(center.X - size, center.Y + size / 2f) };
                    break;
                case ChevronDirection.Down:
                    points = new PointF[] { new PointF(center.X - size, center.Y - size / 2f), new PointF(center.X + size, center.Y - size / 2f), new PointF(center.X, center.Y + size / 2f) };
                    break;
                case ChevronDirection.Left:
                    points = new PointF[] { new PointF(center.X - size / 2f, center.Y), new PointF(center.X + size / 2f, center.Y - size), new PointF(center.X + size / 2f, center.Y + size) };
                    break;
                default:
                    points = new PointF[] { new PointF(center.X - size / 2f, center.Y - size), new PointF(center.X + size / 2f, center.Y), new PointF(center.X - size / 2f, center.Y + size) };
                    break;
            }

            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillPolygon(brush, points);
            }
        }
    }
}
