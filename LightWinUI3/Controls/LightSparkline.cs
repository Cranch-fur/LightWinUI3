using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* How LightSparkline draws its values. */
    public enum SparklineStyle
    {
        Line,
        Area,
        Bars,
    }






    /*
        * A small chart of a series of numbers, for a trend beside other controls: the PlotLines and PlotHistogram of ImGui.
        * Values can be set at once or added one by one, MaximumCount then keeps the newest ones, like a frame time graph.
        * Hovering a value shows it in a tool tip.
    */
    [DefaultProperty("ChartStyle")]
    [ToolboxBitmap(typeof(PictureBox))]
    public class LightSparkline : LightControl
    {
        private readonly List<double> values = new List<double>();
        private readonly SparklineColors colors = new SparklineColors();
        private SparklineStyle chartStyle = SparklineStyle.Line;
        private double minimum = double.NaN;
        private double maximum = double.NaN;
        private int maximumCount = 0;
        private string overlayText = "";
        private string valueFormat = "";
        private bool showFrame = true;
        private bool showLastValueMarker = true;
        private int hotIndex = -1;
        private LightToolTipPopup valueToolTip = null;


        [Category("Appearance")]
        [Description("Line joins the values, Area fills below the line as well, Bars draws one bar per value.")]
        [DefaultValue(SparklineStyle.Line)]
        public SparklineStyle ChartStyle
        {
            get { return this.chartStyle; }
            set
            {
                this.chartStyle = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The value at the bottom of the chart. NaN takes the smallest value, or 0 for bars of positive values.")]
        [DefaultValue(double.NaN)]
        public double Minimum
        {
            get { return this.minimum; }
            set
            {
                this.minimum = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The value at the top of the chart. NaN takes the largest value.")]
        [DefaultValue(double.NaN)]
        public double Maximum
        {
            get { return this.maximum; }
            set
            {
                this.maximum = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("The most values kept, AddValue drops the oldest beyond it. 0 keeps every value.")]
        [DefaultValue(0)]
        public int MaximumCount
        {
            get { return this.maximumCount; }
            set
            {
                this.maximumCount = Math.Max(0, value);
                this.TrimValues();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Text written in the top left corner of the chart, e.g. its name or the current value.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string OverlayText
        {
            get { return this.overlayText; }
            set
            {
                this.overlayText = value ?? "";
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("A .NET format string for the values in the tool tip, e.g. F1 or 0' ms'. Empty shows them as they are.")]
        [DefaultValue("")]
        public string ValueFormat
        {
            get { return this.valueFormat; }
            set { this.valueFormat = value ?? ""; }
        }


        [Category("Appearance")]
        [Description("Whether the chart sits in a rounded frame, like a text box. Without it the chart covers the whole control.")]
        [DefaultValue(true)]
        public bool ShowFrame
        {
            get { return this.showFrame; }
            set
            {
                this.showFrame = value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Whether the newest value of a line or area gets a dot.")]
        [DefaultValue(true)]
        public bool ShowLastValueMarker
        {
            get { return this.showLastValueMarker; }
            set
            {
                this.showLastValueMarker = value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public SparklineColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        /* The values from the oldest to the newest. */
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double[] Values
        {
            get { return this.values.ToArray(); }
            set { this.SetValues(value); }
        }


        [Browsable(false)]
        public int Count
        {
            get { return this.values.Count; }
        }


        public LightSparkline()
        {
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
            this.colors.Changed += Colors_Changed;
        }


        protected override Size DefaultSize
        {
            get { return new Size(200, 48); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.valueToolTip != null)
            {
                this.valueToolTip.Dispose();
                this.valueToolTip = null;
            }

            base.Dispose(disposing);
        }


        /* Replaces every value, MaximumCount keeps the newest ones. */
        public void SetValues(IEnumerable<double> newValues)
        {
            this.values.Clear();
            if (newValues != null)
                this.values.AddRange(newValues);

            this.TrimValues();
            this.hotIndex = -1;
            this.Invalidate();
        }


        /* Appends a value as the newest, the oldest falls off when MaximumCount is reached. */
        public void AddValue(double value)
        {
            this.values.Add(value);
            this.TrimValues();
            this.Invalidate();
        }


        public void ClearValues()
        {
            this.values.Clear();
            this.hotIndex = -1;
            this.Invalidate();
        }


        private void TrimValues()
        {
            if (this.maximumCount > 0 && this.values.Count > this.maximumCount)
                this.values.RemoveRange(0, this.values.Count - this.maximumCount);

            if (this.hotIndex >= this.values.Count)
                this.hotIndex = -1;
        }






        /* The area the values are drawn in, inside the frame's padding. */
        private RectangleF PlotBounds
        {
            get
            {
                float padding = this.showFrame ? this.Dip(6f) : this.Dip(2f);
                float top = padding;

                /* The overlay text keeps the top of the chart for itself. */
                if (this.overlayText.Length > 0)
                    top += this.OverlayFont.Height;

                return new RectangleF(padding, top, Math.Max(1f, this.Width - padding * 2f), Math.Max(1f, this.Height - top - padding));
            }
        }


        private Font OverlayFont
        {
            get { return ResourceFonts.Resolve(this, Typography.GetFont(TextStyle.Caption)); }
        }


        /* Only finite values count, NaN and infinity leave a gap. */
        private void GetScale(out double low, out double high)
        {
            List<double> finite = this.values.Where(value => double.IsNaN(value) == false && double.IsInfinity(value) == false).ToList();
            low = double.IsNaN(this.minimum) ? (finite.Count == 0 ? 0d : finite.Min()) : this.minimum;
            high = double.IsNaN(this.maximum) ? (finite.Count == 0 ? 1d : finite.Max()) : this.maximum;

            /* Bars grow from zero when every value is positive, so their heights compare. */
            if (this.chartStyle == SparklineStyle.Bars && double.IsNaN(this.minimum) && low > 0d)
                low = 0d;

            if (high <= low)
            {
                high = low + 1d;
                low -= 1d;
            }
        }


        private float YOf(double value, RectangleF plot, double low, double high)
        {
            double fraction = (value - low) / (high - low);
            fraction = Math.Max(0d, Math.Min(1d, fraction));
            return plot.Bottom - (float)(fraction * plot.Height);
        }


        /* Lines spread the values from edge to edge, bars give each value a slot of the same width. */
        private float XOf(int index, RectangleF plot)
        {
            if (this.chartStyle == SparklineStyle.Bars)
                return plot.Left + plot.Width * (index + 0.5f) / Math.Max(1, this.values.Count);

            if (this.values.Count <= 1)
                return plot.Left + plot.Width / 2f;

            return plot.Left + plot.Width * index / (this.values.Count - 1);
        }


        private int IndexAt(int x)
        {
            if (this.values.Count == 0)
                return -1;

            RectangleF plot = this.PlotBounds;
            int index;
            if (this.chartStyle == SparklineStyle.Bars)
                index = (int)Math.Floor((x - plot.Left) / plot.Width * this.values.Count);
            else
                index = (int)Math.Round((x - plot.Left) / plot.Width * (this.values.Count - 1));

            return Math.Max(0, Math.Min(this.values.Count - 1, index));
        }


        private string FormatValue(double value)
        {
            return this.valueFormat.Length == 0 ? value.ToString(CultureInfo.CurrentCulture) : value.ToString(this.valueFormat, CultureInfo.CurrentCulture);
        }






        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int index = this.IsEnabled ? this.IndexAt(e.X) : -1;
            if (index == this.hotIndex)
                return;

            this.hotIndex = index;
            this.Invalidate();
            this.UpdateValueToolTip();
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotIndex = -1;
            this.Invalidate();

            if (this.valueToolTip != null)
                this.valueToolTip.Dismiss();
        }


        /* Index and value of the value under the pointer, like the tool tip of PlotLines. */
        private void UpdateValueToolTip()
        {
            if (this.hotIndex < 0 || this.IsHandleCreated == false)
            {
                if (this.valueToolTip != null)
                    this.valueToolTip.Dismiss();

                return;
            }

            if (this.valueToolTip == null)
                this.valueToolTip = new LightToolTipPopup();

            double low;
            double high;
            this.GetScale(out low, out high);
            RectangleF plot = this.PlotBounds;
            double value = this.values[this.hotIndex];
            float y = double.IsNaN(value) ? plot.Top : this.YOf(value, plot, low, high);

            this.valueToolTip.TipText = this.hotIndex.ToString(CultureInfo.CurrentCulture) + ": " + this.FormatValue(value);
            this.valueToolTip.ShowAbove(this, this.PointToScreen(new Point((int)Math.Round(this.XOf(this.hotIndex, plot)), (int)Math.Round(Math.Min(y, plot.Top)))), this.DipInt(6));
        }






        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            ColorState state = ColorStates.ForSurface(isEnabled);
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);
            Color fill = this.colors.Fill.Resolve(state, this.showFrame ? palette.ControlFillDefault : Color.Transparent);

            if (this.showFrame)
            {
                Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
                Rendering.DrawRoundedRectangle(graphics, this.colors.Border.Resolve(state, palette.ControlStrokeDefault), bounds, radius, Math.Max(1f, this.ScaleFactor));
            }

            Color background = Rendering.Compose(fill, this.SurfaceColor);

            if (this.overlayText.Length > 0)
            {
                float padding = this.showFrame ? this.Dip(6f) : this.Dip(2f);
                Color text = this.colors.Text.Resolve(state, this.GetTextColor(isEnabled ? palette.TextSecondary : palette.TextDisabled));
                Rectangle textBounds = new Rectangle((int)padding, (int)padding - this.DipInt(2), this.Width - (int)(padding * 2f), this.OverlayFont.Height);
                Rendering.DrawText(graphics, this.overlayText, this.OverlayFont, textBounds, text, background, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            if (this.values.Count == 0)
                return;

            RectangleF plot = this.PlotBounds;
            double low;
            double high;
            this.GetScale(out low, out high);

            Color line = this.colors.Line.Resolve(state, isEnabled ? palette.AccentDefault : palette.AccentDisabled);
            line = Rendering.Compose(line, background);

            if (this.chartStyle == SparklineStyle.Bars)
                this.PaintBars(graphics, plot, low, high, line, background);
            else
                this.PaintLine(graphics, plot, low, high, line, background, state);
        }


        /* Bars of a third of their slot apart at most, from the zero line or the bottom, the one under the pointer in the hover color. */
        private void PaintBars(Graphics graphics, RectangleF plot, double low, double high, Color color, Color background)
        {
            Palette palette = this.Palette;
            float slot = plot.Width / this.values.Count;
            float gap = Math.Min(this.Dip(2f), slot / 3f);
            float baseline = this.YOf(Math.Max(low, Math.Min(high, 0d)), plot, low, high);
            Color hot = Rendering.Compose(this.colors.Marker.Resolve(ColorStates.ForSurface(this.IsEnabled), palette.AccentSecondary), background);

            for (int i = 0; i < this.values.Count; i++)
            {
                double value = this.values[i];
                if (double.IsNaN(value) || double.IsInfinity(value))
                    continue;

                float y = this.YOf(value, plot, low, high);
                float top = Math.Min(y, baseline);
                float height = Math.Max(Math.Max(1f, this.ScaleFactor), Math.Abs(baseline - y));
                RectangleF bar = new RectangleF(plot.Left + slot * i + gap / 2f, top, Math.Max(1f, slot - gap), height);
                Color barColor = i == this.hotIndex ? Color.FromArgb(0xB3, hot) : color;

                Rendering.FillRoundedRectangle(graphics, barColor, bar, Math.Min(this.Dip(2f), bar.Width / 2f));
            }
        }


        /* One line per run of finite values, so a NaN leaves a gap, the area below each run, and dots on the newest and the hovered value. */
        private void PaintLine(Graphics graphics, RectangleF plot, double low, double high, Color color, Color background, ColorState state)
        {
            List<List<PointF>> runs = new List<List<PointF>>();
            List<PointF> run = null;

            for (int i = 0; i < this.values.Count; i++)
            {
                double value = this.values[i];
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    run = null;
                    continue;
                }

                if (run == null)
                {
                    run = new List<PointF>();
                    runs.Add(run);
                }

                run.Add(new PointF(this.XOf(i, plot), this.YOf(value, plot, low, high)));
            }

            if (this.chartStyle == SparklineStyle.Area)
            {
                Color area = this.colors.Area.Resolve(state, Color.FromArgb(0x40, color));
                using (SolidBrush brush = new SolidBrush(area))
                {
                    foreach (List<PointF> points in runs.Where(item => item.Count > 1))
                    {
                        using (GraphicsPath path = new GraphicsPath())
                        {
                            path.AddLine(points[0].X, plot.Bottom, points[0].X, points[0].Y);
                            path.AddLines(points.ToArray());
                            path.AddLine(points[points.Count - 1].X, points[points.Count - 1].Y, points[points.Count - 1].X, plot.Bottom);
                            path.CloseFigure();
                            graphics.FillPath(brush, path);
                        }
                    }
                }
            }

            using (Pen pen = new Pen(color, this.Dip(1.5f)))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                foreach (List<PointF> points in runs)
                {
                    if (points.Count > 1)
                        graphics.DrawLines(pen, points.ToArray());
                }
            }

            Color marker = Rendering.Compose(this.colors.Marker.Resolve(state, color), background);
            int last = this.values.Count - 1;

            if (this.showLastValueMarker)
                this.PaintMarker(graphics, last, plot, low, high, marker, background);

            if (this.hotIndex >= 0 && this.hotIndex != last)
                this.PaintMarker(graphics, this.hotIndex, plot, low, high, marker, background);
        }


        /* A dot with a ring of the background around it, so it stands out from the line. */
        private void PaintMarker(Graphics graphics, int index, RectangleF plot, double low, double high, Color color, Color background)
        {
            double value = this.values[index];
            if (double.IsNaN(value) || double.IsInfinity(value))
                return;

            PointF center = new PointF(this.XOf(index, plot), this.YOf(value, plot, low, high));
            Rendering.FillCircle(graphics, background, center, this.Dip(4f));
            Rendering.FillCircle(graphics, color, center, this.Dip(2.5f));
        }
    }
}
