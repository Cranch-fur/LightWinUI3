using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;






namespace LightWinUI3
{
    /*
        * A slider with two thumbs that pick a range, the RangeSelector of the Windows Community Toolkit and the range drags of ImGui.
        * A click on the track moves the nearer thumb there, dragging between the thumbs moves the whole range.
        * The arrow keys move the thumb that was used last, Tab and Shift+Tab inside the control switch between the two.
    */
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("RangeStart")]
    [ToolboxBitmap(typeof(TrackBar))]
    public class LightRangeSlider : LightControl
    {
        private enum Thumb
        {
            None,
            Start,
            End,
            Range,
        }


        private readonly RangeSliderColors colors = new RangeSliderColors();
        private double minimum = 0d;
        private double maximum = 100d;
        private double rangeStart = 0d;
        private double rangeEnd = 100d;
        private double stepFrequency = 1d;
        private double minimumRange = 0d;
        private string header = "";
        private bool isThumbToolTipEnabled = true;
        private string thumbToolTipFormat = "";
        private Thumb hotThumb = Thumb.None;
        private Thumb draggedThumb = Thumb.None;
        private Thumb activeThumb = Thumb.Start;
        private double dragOffset = 0d;
        private bool hasDragChanged = false;
        private LightToolTipPopup thumbToolTip = null;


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
                this.SetRange(this.rangeStart, this.rangeEnd, false);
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
                this.SetRange(this.rangeStart, this.rangeEnd, false);
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The value of the left thumb, the start of the range.")]
        [DefaultValue(0d)]
        [Bindable(true)]
        [RefreshProperties(RefreshProperties.All)]
        public double RangeStart
        {
            get { return this.rangeStart; }
            set { this.SetRange(value, Math.Max(this.rangeEnd, value), false); }
        }


        [Category("Behavior")]
        [Description("The value of the right thumb, the end of the range.")]
        [DefaultValue(100d)]
        [Bindable(true)]
        [RefreshProperties(RefreshProperties.All)]
        public double RangeEnd
        {
            get { return this.rangeEnd; }
            set { this.SetRange(Math.Min(this.rangeStart, value), value, false); }
        }


        [Category("Behavior")]
        [Description("The steps the thumbs snap to while they are moved, 0 lets them take any value.")]
        [DefaultValue(1d)]
        public double StepFrequency
        {
            get { return this.stepFrequency; }
            set { this.stepFrequency = Math.Max(0d, value); }
        }


        [Category("Behavior")]
        [Description("The smallest distance the user can leave between the two thumbs.")]
        [DefaultValue(0d)]
        public double MinimumRange
        {
            get { return this.minimumRange; }
            set
            {
                this.minimumRange = Math.Max(0d, value);
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("How far the arrow keys and the mouse wheel move a thumb.")]
        [DefaultValue(1d)]
        public double SmallChange { get; set; } = 1d;


        [Category("Behavior")]
        [Description("How far Page Up and Page Down move a thumb.")]
        [DefaultValue(10d)]
        public double LargeChange { get; set; } = 10d;


        [Category("Appearance")]
        [Description("Text shown above the track, leave empty for none.")]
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


        [Category("Behavior")]
        [Description("Whether a bubble with the value shows above the thumb while it's dragged.")]
        [DefaultValue(true)]
        public bool IsThumbToolTipEnabled
        {
            get { return this.isThumbToolTipEnabled; }
            set
            {
                this.isThumbToolTipEnabled = value;
                if (value == false)
                    this.HideThumbToolTip();
            }
        }


        [Category("Behavior")]
        [Description("A .NET format string for the value in the bubble, e.g. F1 or 0'%'. Empty shows as many decimals as StepFrequency.")]
        [DefaultValue("")]
        public string ThumbToolTipFormat
        {
            get { return this.thumbToolTipFormat; }
            set { this.thumbToolTipFormat = value ?? ""; }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public RangeSliderColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Header; }
        }


        /* Raised when RangeStart or RangeEnd changes, from code or by the user. */
        [Category("Action")]
        public event EventHandler ValueChanged;


        /* Raised when the user moved a thumb or the range, not when the values are set from code. */
        [Category("Behavior")]
        public event EventHandler Scroll;


        /* Raised when the pointer lets go of a thumb or the range it moved. */
        [Category("Action")]
        public event EventHandler ThumbDragCompleted;


        public LightRangeSlider()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.Selectable, true);
        }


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


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.thumbToolTip != null)
            {
                this.thumbToolTip.Dispose();
                this.thumbToolTip = null;
            }

            base.Dispose(disposing);
        }


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnScroll(EventArgs e)
        {
            EventHandler handler = this.Scroll;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnThumbDragCompleted(EventArgs e)
        {
            EventHandler handler = this.ThumbDragCompleted;
            if (handler != null)
                handler(this, e);
        }


        /* Sets both ends at once, clamped to Minimum and Maximum. Raises ValueChanged once when either end changed. */
        public void SetRange(double start, double end)
        {
            this.SetRange(start, end, false);
        }


        private void SetRange(double start, double end, bool isByUser)
        {
            start = Math.Max(this.minimum, Math.Min(this.maximum, start));
            end = Math.Max(start, Math.Max(this.minimum, Math.Min(this.maximum, end)));

            if (start == this.rangeStart && end == this.rangeEnd)
                return;

            this.rangeStart = start;
            this.rangeEnd = end;
            this.Invalidate();
            this.UpdateThumbToolTip();
            this.OnValueChanged(EventArgs.Empty);

            if (isByUser)
            {
                this.hasDragChanged = true;
                this.OnScroll(EventArgs.Empty);
            }
        }


        /* Moves one thumb the way the user asked, never past the other one minus MinimumRange. */
        private void MoveThumbByUser(Thumb thumb, double target)
        {
            double gap = Math.Min(this.minimumRange, this.maximum - this.minimum);

            if (thumb == Thumb.Start)
                this.SetRange(Math.Min(this.Snap(target), this.rangeEnd - gap), this.rangeEnd, true);
            else if (thumb == Thumb.End)
                this.SetRange(this.rangeStart, Math.Max(this.Snap(target), this.rangeStart + gap), true);
        }


        /* Moves the whole range, its width stays the same and it stops at either end. */
        private void MoveRangeByUser(double newStart)
        {
            double width = this.rangeEnd - this.rangeStart;
            double start = Math.Max(this.minimum, Math.Min(this.maximum - width, this.Snap(newStart)));
            this.SetRange(start, start + width, true);
        }






        private float ThumbRadius
        {
            get { return this.Dip(10f); }
        }


        private int HeaderHeight
        {
            get { return this.header.Length == 0 ? 0 : Rendering.MeasureText(this.header, this.Font).Height + this.DipInt(4); }
        }


        /* The middle of the track: the 32 pixel band below the header, centered in the control. */
        private float Across
        {
            get
            {
                int band = this.DipInt(32);
                int header = this.HeaderHeight;
                float offset = Math.Max(0f, (this.Height - header - band) / 2f);
                return offset + header + band / 2f;
            }
        }


        private float TrackStart
        {
            get { return this.ThumbRadius; }
        }


        private float TrackLength
        {
            get { return Math.Max(1f, this.Width - this.ThumbRadius * 2f); }
        }


        private bool IsRightToLeft
        {
            get { return this.RightToLeft == RightToLeft.Yes; }
        }


        private float PositionOf(double value)
        {
            double fraction = this.maximum == this.minimum ? 0d : (value - this.minimum) / (this.maximum - this.minimum);
            if (this.IsRightToLeft)
                fraction = 1d - fraction;

            return this.TrackStart + this.TrackLength * (float)fraction;
        }


        private double ValueAt(int x)
        {
            double fraction = Math.Max(0f, Math.Min(1f, (x - this.TrackStart) / this.TrackLength));
            if (this.IsRightToLeft)
                fraction = 1d - fraction;

            return this.minimum + fraction * (this.maximum - this.minimum);
        }


        private double Snap(double value)
        {
            if (this.stepFrequency <= 0d)
                return value;

            double snapped = this.minimum + Math.Round((value - this.minimum) / this.stepFrequency) * this.stepFrequency;
            return Math.Round(Math.Max(this.minimum, Math.Min(this.maximum, snapped)), 10);
        }


        /* A thumb under the pointer wins, the one drawn on top first. Between the thumbs is the range, anywhere else is nothing. */
        private Thumb HitTest(Point point)
        {
            float across = this.Across;
            float radius = this.ThumbRadius;
            if (Math.Abs(point.Y - across) > radius)
                return Thumb.None;

            float start = this.PositionOf(this.rangeStart);
            float end = this.PositionOf(this.rangeEnd);
            bool isOnStart = Math.Abs(point.X - start) <= radius;
            bool isOnEnd = Math.Abs(point.X - end) <= radius;

            /* Thumbs on top of each other: the side the pointer is on decides, so both can still be pulled apart. */
            if (isOnStart && isOnEnd)
                return (point.X < (start + end) / 2f) != this.IsRightToLeft ? Thumb.Start : Thumb.End;

            if (isOnEnd)
                return Thumb.End;

            if (isOnStart)
                return Thumb.Start;

            if (point.X > Math.Min(start, end) && point.X < Math.Max(start, end))
                return Thumb.Range;

            return Thumb.None;
        }


        private string FormatValue(double value)
        {
            if (this.thumbToolTipFormat.Length > 0)
                return value.ToString(this.thumbToolTipFormat, CultureInfo.CurrentCulture);

            string step = this.stepFrequency.ToString(CultureInfo.InvariantCulture);
            int dot = step.IndexOf('.');
            int decimals = dot < 0 || step.Contains("E") ? 0 : step.Length - dot - 1;
            return value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture);
        }


        /* While there's a header, the control grows to show it, in the designer as well. */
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


        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (this.header.Length > 0)
                height = Math.Max(height, this.GetPreferredSize(Size.Empty).Height);

            base.SetBoundsCore(x, y, width, height, specified);
        }


        public override Size GetPreferredSize(Size proposedSize)
        {
            return new Size(Math.Max(this.Width, this.DipInt(64)), this.DipInt(32) + this.HeaderHeight);
        }






        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.draggedThumb == Thumb.Range)
                this.MoveRangeByUser(this.ValueAt(e.X) - this.dragOffset);
            else if (this.draggedThumb != Thumb.None)
                this.MoveThumbByUser(this.draggedThumb, this.ValueAt(e.X));

            Thumb hot = this.draggedThumb != Thumb.None ? this.draggedThumb : this.HitTest(e.Location);
            if (hot != this.hotThumb)
            {
                this.hotThumb = hot;
                this.Invalidate();
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            if (this.draggedThumb == Thumb.None)
            {
                this.hotThumb = Thumb.None;
                this.Invalidate();
            }
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left || this.IsEnabled == false)
                return;

            this.hasDragChanged = false;
            Thumb hit = this.HitTest(e.Location);

            if (hit == Thumb.Range)
            {
                this.draggedThumb = Thumb.Range;
                this.dragOffset = this.ValueAt(e.X) - this.rangeStart;
                return;
            }

            /* A click away from the thumbs moves the nearer one to the pointer, like a click on the WinUI slider. */
            if (hit == Thumb.None)
            {
                double value = this.ValueAt(e.X);
                hit = Math.Abs(value - this.rangeStart) <= Math.Abs(value - this.rangeEnd) ? Thumb.Start : Thumb.End;
                if (value > this.rangeEnd)
                    hit = Thumb.End;
                else if (value < this.rangeStart)
                    hit = Thumb.Start;

                this.MoveThumbByUser(hit, value);
            }

            this.draggedThumb = hit;
            this.activeThumb = hit;
            this.hotThumb = hit;
            this.UpdateThumbToolTip();
            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.EndDrag();
        }


        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (this.Capture == false)
                this.EndDrag();
        }


        private void EndDrag()
        {
            if (this.draggedThumb == Thumb.None)
                return;

            this.draggedThumb = Thumb.None;
            this.HideThumbToolTip();
            this.Invalidate();

            if (this.hasDragChanged)
                this.OnThumbDragCompleted(EventArgs.Empty);
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null)
            {
                if (handled.Handled)
                    return;

                handled.Handled = true;
            }

            this.StepActiveThumb(e.Delta > 0 ? this.SmallChange : -this.SmallChange);
        }


        private void StepActiveThumb(double change)
        {
            if (this.activeThumb == Thumb.End)
                this.MoveThumbByUser(Thumb.End, this.rangeEnd + change);
            else
                this.MoveThumbByUser(Thumb.Start, this.rangeStart + change);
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


        /* Tab moves from the start thumb to the end thumb before it leaves the control, Shift+Tab the other way. */
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Tab && this.activeThumb != Thumb.End)
            {
                this.activeThumb = Thumb.End;
                this.Invalidate();
                return true;
            }

            if (keyData == (Keys.Tab | Keys.Shift) && this.activeThumb == Thumb.End)
            {
                this.activeThumb = Thumb.Start;
                this.Invalidate();
                return true;
            }

            return base.ProcessDialogKey(keyData);
        }


        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);

            /* Tabbing in lands on the thumb nearest to where focus came from. */
            if (Control.MouseButtons == MouseButtons.None)
                this.activeThumb = (Control.ModifierKeys & Keys.Shift) != 0 ? Thumb.End : Thumb.Start;
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            double direction = this.IsRightToLeft ? -1d : 1d;
            switch (e.KeyCode)
            {
                case Keys.Right:
                case Keys.Up:
                    this.StepActiveThumb(this.SmallChange * (e.KeyCode == Keys.Right ? direction : 1d));
                    break;
                case Keys.Left:
                case Keys.Down:
                    this.StepActiveThumb(-this.SmallChange * (e.KeyCode == Keys.Left ? direction : 1d));
                    break;
                case Keys.PageUp:
                    this.StepActiveThumb(this.LargeChange);
                    break;
                case Keys.PageDown:
                    this.StepActiveThumb(-this.LargeChange);
                    break;
                case Keys.Home:
                    this.MoveThumbByUser(this.activeThumb == Thumb.End ? Thumb.End : Thumb.Start, this.minimum);
                    break;
                case Keys.End:
                    this.MoveThumbByUser(this.activeThumb == Thumb.End ? Thumb.End : Thumb.Start, this.maximum);
                    break;
            }
        }


        private void UpdateThumbToolTip()
        {
            if (this.isThumbToolTipEnabled == false || this.draggedThumb == Thumb.None || this.IsHandleCreated == false)
                return;

            if (this.thumbToolTip == null)
                this.thumbToolTip = new LightToolTipPopup();

            /* Dragging the range shows both ends in one bubble over its middle. */
            float x;
            if (this.draggedThumb == Thumb.Range)
            {
                x = (this.PositionOf(this.rangeStart) + this.PositionOf(this.rangeEnd)) / 2f;
                this.thumbToolTip.TipText = this.FormatValue(this.rangeStart) + " – " + this.FormatValue(this.rangeEnd);
            }
            else
            {
                double value = this.draggedThumb == Thumb.End ? this.rangeEnd : this.rangeStart;
                x = this.PositionOf(value);
                this.thumbToolTip.TipText = this.FormatValue(value);
            }

            Point anchor = this.PointToScreen(new Point((int)Math.Round(x), (int)Math.Round(this.Across - this.ThumbRadius)));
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
            bool isEnabled = this.IsEnabled;
            float across = this.Across;
            float thickness = this.Dip(4f);
            ColorState surfaceState = ColorStates.ForSurface(isEnabled);

            if (this.header.Length > 0)
            {
                Color headerColor = this.colors.Header.Resolve(surfaceState, this.GetTextColor(isEnabled ? palette.TextPrimary : palette.TextDisabled));
                int top = (int)Math.Round(across - this.DipInt(32) / 2f - this.HeaderHeight);
                Rendering.DrawText(graphics, this.header, this.Font, new Rectangle(0, top, this.Width, this.HeaderHeight), headerColor, this.SurfaceColor, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            float start = this.PositionOf(this.rangeStart);
            float end = this.PositionOf(this.rangeEnd);
            Color trackColor = this.colors.Track.Resolve(surfaceState, isEnabled ? palette.ControlStrongFillDefault : palette.ControlStrongFillDisabled);
            Color fillColor = this.colors.Value.Resolve(surfaceState, isEnabled ? palette.AccentDefault : palette.AccentDisabled);

            this.FillTrack(graphics, trackColor, this.TrackStart, this.TrackStart + this.TrackLength, across, thickness);
            this.FillTrack(graphics, fillColor, Math.Min(start, end), Math.Max(start, end), across, thickness);

            /* The thumb that was used last is drawn on top, so it's the one picked up when both sit at the same place. */
            if (this.activeThumb == Thumb.End)
            {
                this.PaintThumb(graphics, Thumb.Start, start, across);
                this.PaintThumb(graphics, Thumb.End, end, across);
            }
            else
            {
                this.PaintThumb(graphics, Thumb.End, end, across);
                this.PaintThumb(graphics, Thumb.Start, start, across);
            }

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, new RectangleF(0f, 0f, this.Width, this.Height), this.Dip(Rendering.ControlCornerRadius), this.ScaleFactor);
        }


        /* A raised disc with an accent dot that grows on hover and shrinks while pressed, like the thumb of LightSlider. */
        private void PaintThumb(Graphics graphics, Thumb thumb, float position, float across)
        {
            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            VisualState forced = this.ForcedState;
            bool isPressed = this.draggedThumb == thumb || this.draggedThumb == Thumb.Range || (forced == VisualState.Pressed && thumb == this.activeThumb);
            bool isHot = isPressed == false && (this.hotThumb == thumb || this.hotThumb == Thumb.Range || (forced == VisualState.PointerOver && thumb == this.activeThumb));
            if (forced == VisualState.Rest)
            {
                isPressed = false;
                isHot = false;
            }

            ColorState thumbState = ColorStates.ForButton(isEnabled, isPressed, isHot);
            PointF center = new PointF(position, across);
            float outer = this.ThumbRadius;

            Color thumbColor = this.colors.Thumb.Resolve(thumbState, palette.ControlSolidFill);
            Rendering.FillCircle(graphics, thumbColor, center, outer);
            Rendering.DrawElevationBorder(graphics, new RectangleF(center.X - outer, center.Y - outer, outer * 2f, outer * 2f), outer, palette.ControlStrokeDefault, palette.ControlStrokeSecondary, this.ScaleFactor);

            float inner = isEnabled == false ? 6f : isPressed ? 5f : isHot ? 7f : 6f;
            Color innerColor = isEnabled == false ? palette.AccentDisabled : isPressed ? palette.AccentTertiary : isHot ? palette.AccentSecondary : palette.AccentDefault;
            innerColor = this.colors.ThumbCenter.Resolve(thumbState, innerColor);
            Rendering.FillCircle(graphics, Rendering.Compose(innerColor, thumbColor), center, this.Dip(inner));
        }


        private void FillTrack(Graphics graphics, Color color, float from, float to, float across, float thickness)
        {
            if (to <= from)
                return;

            Rendering.FillRoundedRectangle(graphics, color, new RectangleF(from, across - thickness / 2f, to - from, thickness), thickness / 2f);
        }
    }
}
