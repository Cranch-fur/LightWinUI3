using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* Whether the channel boxes of LightColorPicker edit red, green and blue, or hue, saturation and value. */
    public enum ColorChannelMode
    {
        Rgb,
        Hsv,
    }






    /* Hue in degrees, saturation and value from 0 to 1. Kept apart from Color, so a grey still remembers the hue it was picked with. */
    internal struct HsvColor
    {
        public double Hue;
        public double Saturation;
        public double Value;


        public HsvColor(double hue, double saturation, double value)
        {
            this.Hue = hue;
            this.Saturation = saturation;
            this.Value = value;
        }


        public Color ToColor(int alpha)
        {
            double hue = ((this.Hue % 360d) + 360d) % 360d / 60d;
            double chroma = this.Value * this.Saturation;
            double x = chroma * (1d - Math.Abs(hue % 2d - 1d));
            double m = this.Value - chroma;
            double r = 0d;
            double g = 0d;
            double b = 0d;

            switch ((int)Math.Floor(hue))
            {
                case 0: r = chroma; g = x; break;
                case 1: r = x; g = chroma; break;
                case 2: g = chroma; b = x; break;
                case 3: g = x; b = chroma; break;
                case 4: r = x; b = chroma; break;
                default: r = chroma; b = x; break;
            }

            return Color.FromArgb(Clamp(alpha), Clamp((int)Math.Round((r + m) * 255d)), Clamp((int)Math.Round((g + m) * 255d)), Clamp((int)Math.Round((b + m) * 255d)));
        }


        /* A grey has no hue and black no saturation either, those are taken from the previous color so the spectrum doesn't jump. */
        public static HsvColor FromColor(Color color, HsvColor previous)
        {
            double r = color.R / 255d;
            double g = color.G / 255d;
            double b = color.B / 255d;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;
            double hue = previous.Hue;

            if (delta > 0d)
            {
                if (max == r)
                    hue = 60d * (((g - b) / delta) % 6d);
                else if (max == g)
                    hue = 60d * ((b - r) / delta + 2d);
                else
                    hue = 60d * ((r - g) / delta + 4d);

                hue = (hue + 360d) % 360d;
            }

            double saturation = max <= 0d ? previous.Saturation : delta / max;
            return new HsvColor(hue, saturation, max);
        }


        private static int Clamp(int value)
        {
            return Math.Max(0, Math.Min(255, value));
        }
    }






    /*
        * The WinUI ColorPicker: a spectrum of hue and saturation, a slider for the value, one for the opacity, a preview,
        * and boxes for the channels and the hex code. It also stands in for ColorEdit and ColorPicker of ImGui.
        * Every part can be hidden with the Is...Visible properties of the WinUI control.
    */
    [DefaultEvent("ColorChanged")]
    [DefaultProperty("Color")]
    [ToolboxBitmap(typeof(ColorDialog))]
    public class LightColorPicker : LightControl
    {
        private enum Part
        {
            None,
            Spectrum,
            ValueSlider,
            AlphaSlider,
            RgbButton,
            HsvButton,
        }


        private readonly ColorPickerColors colors = new ColorPickerColors();
        private readonly LightTextBox hexBox = new LightTextBox();
        private readonly LightNumberBox[] channelBoxes = new LightNumberBox[4];
        private HsvColor hsv = new HsvColor(0d, 1d, 1d);
        private int alpha = 255;
        private Color previousColor = Color.Empty;
        private bool isAlphaEnabled = false;
        private bool isColorSpectrumVisible = true;
        private bool isColorPreviewVisible = true;
        private bool isColorSliderVisible = true;
        private bool isAlphaSliderVisible = true;
        private bool isColorChannelTextInputVisible = true;
        private bool isHexInputVisible = true;
        private ColorChannelMode channelMode = ColorChannelMode.Rgb;
        private Part hotPart = Part.None;
        private Part draggedPart = Part.None;
        private bool isSyncing = false;
        private Bitmap spectrumCache = null;
        private double spectrumCacheValue = -1d;


        [Category("Appearance")]
        [Description("The picked color.")]
        [Bindable(true)]
        public Color Color
        {
            get { return this.hsv.ToColor(this.isAlphaEnabled ? this.alpha : 255); }
            set
            {
                if (value.IsEmpty || value.ToArgb() == this.Color.ToArgb())
                    return;

                this.hsv = HsvColor.FromColor(value, this.hsv);
                this.alpha = value.A;
                this.OnColorChangedInternal(true);
            }
        }


        private bool ShouldSerializeColor()
        {
            return this.Color.ToArgb() != Color.Red.ToArgb();
        }


        private void ResetColor()
        {
            this.Color = Color.Red;
        }


        [Category("Appearance")]
        [Description("The color before the change, shown above the new one in the preview. Empty shows the new color alone.")]
        [DefaultValue(typeof(Color), "")]
        public Color PreviousColor
        {
            get { return this.previousColor; }
            set
            {
                this.previousColor = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Whether the color has an opacity: the opacity slider and box show and Color keeps its alpha.")]
        [DefaultValue(false)]
        [RefreshProperties(RefreshProperties.All)]
        public bool IsAlphaEnabled
        {
            get { return this.isAlphaEnabled; }
            set
            {
                this.isAlphaEnabled = value;
                this.UpdateLayoutAndSize();
                this.OnColorChangedInternal(false);
            }
        }


        [Category("Appearance")]
        [Description("Whether the square of hue and saturation shows.")]
        [DefaultValue(true)]
        public bool IsColorSpectrumVisible
        {
            get { return this.isColorSpectrumVisible; }
            set
            {
                this.isColorSpectrumVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Appearance")]
        [Description("Whether the preview of the new color, and the previous one, shows beside the spectrum.")]
        [DefaultValue(true)]
        public bool IsColorPreviewVisible
        {
            get { return this.isColorPreviewVisible; }
            set
            {
                this.isColorPreviewVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Appearance")]
        [Description("Whether the slider of the value, from black to the full color, shows.")]
        [DefaultValue(true)]
        public bool IsColorSliderVisible
        {
            get { return this.isColorSliderVisible; }
            set
            {
                this.isColorSliderVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Appearance")]
        [Description("Whether the opacity slider shows, while IsAlphaEnabled is on.")]
        [DefaultValue(true)]
        public bool IsAlphaSliderVisible
        {
            get { return this.isAlphaSliderVisible; }
            set
            {
                this.isAlphaSliderVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Appearance")]
        [Description("Whether the boxes of the channels show, with the RGB and HSV switch.")]
        [DefaultValue(true)]
        public bool IsColorChannelTextInputVisible
        {
            get { return this.isColorChannelTextInputVisible; }
            set
            {
                this.isColorChannelTextInputVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Appearance")]
        [Description("Whether the box with the hex code of the color shows.")]
        [DefaultValue(true)]
        public bool IsHexInputVisible
        {
            get { return this.isHexInputVisible; }
            set
            {
                this.isHexInputVisible = value;
                this.UpdateLayoutAndSize();
            }
        }


        [Category("Behavior")]
        [Description("Whether the channel boxes edit red, green and blue, or hue, saturation and value.")]
        [DefaultValue(ColorChannelMode.Rgb)]
        public ColorChannelMode ChannelMode
        {
            get { return this.channelMode; }
            set
            {
                this.channelMode = value;
                this.UpdateChannelRanges();
                this.SyncInputs();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ColorPickerColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        [Category("Action")]
        public event EventHandler ColorChanged;


        public LightColorPicker()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.ContainerControl, true);
            this.colors.Changed += Colors_Changed;

            this.hexBox.Sizing = ControlSizing.Modern;
            this.hexBox.MaxLength = 9;
            this.hexBox.KeyDown += HexBox_KeyDown;
            this.hexBox.Leave += HexBox_Leave;
            this.Controls.Add(this.hexBox);

            for (int i = 0; i < this.channelBoxes.Length; i++)
            {
                LightNumberBox box = new LightNumberBox();
                box.Sizing = ControlSizing.Modern;
                box.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden;
                box.IsDraggable = true;
                box.DragSpeed = 1m;
                box.ValueChanged += ChannelBox_ValueChanged;
                this.channelBoxes[i] = box;
            }

            /* Added once all exist: adding a control lays the picker out, which places every box. */
            this.Controls.AddRange(this.channelBoxes);

            this.UpdateChannelRanges();
            this.SyncInputs();
            this.UpdateLayoutAndSize();
        }


        protected override Size DefaultSize
        {
            get { return new Size(312, 560); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.spectrumCache != null)
            {
                this.spectrumCache.Dispose();
                this.spectrumCache = null;
            }

            base.Dispose(disposing);
        }


        protected virtual void OnColorChanged(EventArgs e)
        {
            EventHandler handler = this.ColorChanged;
            if (handler != null)
                handler(this, e);
        }


        private void OnColorChangedInternal(bool raise)
        {
            this.SyncInputs();
            this.Invalidate();

            if (raise)
                this.OnColorChanged(EventArgs.Empty);
        }


        private bool HasAlpha
        {
            get { return this.isAlphaEnabled; }
        }


        private int ChannelCount
        {
            get { return this.HasAlpha ? 4 : 3; }
        }






        /* Sizes in device independent pixels, the WinUI ones. */
        private const int previewWidth = 44;
        private const int gap = 12;
        private const int sliderHeight = 32;
        private const int rowHeight = 32;
        private const int rowGap = 8;
        private const int channelBoxWidth = 120;


        private int PreviewArea
        {
            get { return this.isColorPreviewVisible ? this.DipInt(previewWidth + gap) : 0; }
        }


        private Rectangle SpectrumBounds
        {
            get
            {
                if (this.isColorSpectrumVisible == false)
                    return Rectangle.Empty;

                int width = Math.Max(this.DipInt(64), this.Width - this.PreviewArea);
                return new Rectangle(0, 0, width, Math.Min(width, this.DipInt(256)));
            }
        }


        /* The preview stands beside the spectrum, or alone at its height when the spectrum is hidden. */
        private Rectangle PreviewBounds
        {
            get
            {
                if (this.isColorPreviewVisible == false)
                    return Rectangle.Empty;

                Rectangle spectrum = this.SpectrumBounds;
                if (spectrum.IsEmpty)
                    return new Rectangle(0, 0, this.Width, this.DipInt(44));

                return new Rectangle(spectrum.Right + this.DipInt(gap), 0, this.DipInt(previewWidth), spectrum.Height);
            }
        }


        private int SpectrumBottom
        {
            get
            {
                int bottom = Math.Max(this.SpectrumBounds.Bottom, this.PreviewBounds.Bottom);
                return bottom > 0 ? bottom + this.DipInt(rowGap) : 0;
            }
        }


        private Rectangle ValueSliderBounds
        {
            get { return this.isColorSliderVisible ? new Rectangle(0, this.SpectrumBottom, this.Width, this.DipInt(sliderHeight)) : new Rectangle(0, this.SpectrumBottom, this.Width, 0); }
        }


        private Rectangle AlphaSliderBounds
        {
            get
            {
                Rectangle value = this.ValueSliderBounds;
                int top = value.Height > 0 ? value.Bottom + this.DipInt(rowGap) : value.Top;
                bool isVisible = this.HasAlpha && this.isAlphaSliderVisible;
                return new Rectangle(0, top, this.Width, isVisible ? this.DipInt(sliderHeight) : 0);
            }
        }


        private int InputsTop
        {
            get
            {
                Rectangle alphaSlider = this.AlphaSliderBounds;
                return alphaSlider.Height > 0 ? alphaSlider.Bottom + this.DipInt(gap) : alphaSlider.Top + this.DipInt(gap - rowGap);
            }
        }


        /* The RGB and HSV switch, two segments the width of a channel box together. */
        private Rectangle GetModeButtonBounds(ColorChannelMode mode)
        {
            if (this.isColorChannelTextInputVisible == false)
                return Rectangle.Empty;

            int width = this.DipInt(channelBoxWidth) / 2;
            int left = mode == ColorChannelMode.Rgb ? 0 : width;
            return new Rectangle(left, this.InputsTop, width, this.DipInt(rowHeight));
        }


        private Rectangle HexBounds
        {
            get
            {
                if (this.isHexInputVisible == false)
                    return Rectangle.Empty;

                int left = this.isColorChannelTextInputVisible ? this.DipInt(channelBoxWidth + rowGap) : 0;
                return new Rectangle(left, this.InputsTop, Math.Max(this.DipInt(48), this.Width - left), this.DipInt(rowHeight));
            }
        }


        private int ChannelsTop
        {
            get
            {
                bool hasRow = this.isColorChannelTextInputVisible || this.isHexInputVisible;
                return this.InputsTop + (hasRow ? this.DipInt(rowHeight + rowGap) : 0);
            }
        }


        private Rectangle GetChannelBounds(int index)
        {
            return new Rectangle(0, this.ChannelsTop + index * this.DipInt(rowHeight + rowGap), this.DipInt(channelBoxWidth), this.DipInt(rowHeight));
        }


        public override Size GetPreferredSize(Size proposedSize)
        {
            int height = this.InputsTop;
            if (this.isColorChannelTextInputVisible || this.isHexInputVisible)
                height += this.DipInt(rowHeight);

            if (this.isColorChannelTextInputVisible)
                height += this.ChannelCount * this.DipInt(rowHeight + rowGap);

            if (this.isColorChannelTextInputVisible == false && this.isHexInputVisible == false)
                height = Math.Max(0, this.InputsTop - this.DipInt(gap));

            return new Size(this.Width, Math.Max(this.DipInt(32), height));
        }


        /* The height always fits the parts that are shown, the width is free. */
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, height, specified);

            if (this.channelBoxes[0] != null)
            {
                int needed = this.GetPreferredSize(Size.Empty).Height;
                if (this.Height != needed)
                    base.SetBoundsCore(x, y, width, needed, specified);
            }
        }


        private void UpdateLayoutAndSize()
        {
            if (this.channelBoxes[0] == null)
                return;

            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
            this.PerformLayout();
            this.Invalidate();
        }


        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            this.UpdateLayoutAndSize();
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.hexBox.Font = this.Font;
            foreach (LightNumberBox box in this.channelBoxes)
                box.Font = this.Font;

            this.PerformLayout();
        }


        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            if (this.channelBoxes[0] == null)
                return;

            Rectangle hex = this.HexBounds;
            this.hexBox.Visible = hex.IsEmpty == false;
            if (hex.IsEmpty == false)
                this.hexBox.SetBounds(hex.X, hex.Y, hex.Width, hex.Height);

            for (int i = 0; i < this.channelBoxes.Length; i++)
            {
                bool isVisible = this.isColorChannelTextInputVisible && i < this.ChannelCount;
                this.channelBoxes[i].Visible = isVisible;
                if (isVisible)
                {
                    Rectangle bounds = this.GetChannelBounds(i);
                    this.channelBoxes[i].SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
                }
            }
        }






        /* Ranges of the boxes: 0 to 255 for red, green and blue, degrees for the hue, percents for the rest and the opacity. */
        private void UpdateChannelRanges()
        {
            for (int i = 0; i < this.channelBoxes.Length; i++)
            {
                LightNumberBox box = this.channelBoxes[i];
                decimal maximum = i == 3 ? 100m : this.channelMode == ColorChannelMode.Rgb ? 255m : i == 0 ? 359m : 100m;
                this.isSyncing = true;
                box.Minimum = 0m;
                box.Maximum = maximum;
                this.isSyncing = false;
            }
        }


        private string[] ChannelNames
        {
            get
            {
                return this.channelMode == ColorChannelMode.Rgb
                    ? new string[] { "Red", "Green", "Blue", "Opacity" }
                    : new string[] { "Hue", "Saturation", "Value", "Opacity" };
            }
        }


        private string HexText
        {
            get
            {
                Color color = this.Color;
                string rgb = color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
                return "#" + (this.HasAlpha ? color.A.ToString("X2") : "") + rgb;
            }
        }


        /* Writes the color into the boxes without the boxes writing back. */
        private void SyncInputs()
        {
            if (this.channelBoxes[0] == null)
                return;

            this.isSyncing = true;
            try
            {
                Color color = this.Color;
                if (this.channelMode == ColorChannelMode.Rgb)
                {
                    this.channelBoxes[0].Value = color.R;
                    this.channelBoxes[1].Value = color.G;
                    this.channelBoxes[2].Value = color.B;
                }
                else
                {
                    this.channelBoxes[0].Value = (decimal)Math.Round(this.hsv.Hue) % 360m;
                    this.channelBoxes[1].Value = (decimal)Math.Round(this.hsv.Saturation * 100d);
                    this.channelBoxes[2].Value = (decimal)Math.Round(this.hsv.Value * 100d);
                }

                this.channelBoxes[3].Value = (decimal)Math.Round(this.alpha * 100d / 255d);

                if (this.hexBox.Focused == false)
                    this.hexBox.Text = this.HexText;
            }
            finally
            {
                this.isSyncing = false;
            }
        }


        private void ChannelBox_ValueChanged(object sender, EventArgs e)
        {
            if (this.isSyncing)
                return;

            if (this.channelMode == ColorChannelMode.Rgb)
            {
                Color color = Color.FromArgb((int)this.channelBoxes[0].Value, (int)this.channelBoxes[1].Value, (int)this.channelBoxes[2].Value);
                this.hsv = HsvColor.FromColor(color, this.hsv);
            }
            else
            {
                this.hsv = new HsvColor((double)this.channelBoxes[0].Value, (double)this.channelBoxes[1].Value / 100d, (double)this.channelBoxes[2].Value / 100d);
            }

            this.alpha = (int)Math.Round((double)this.channelBoxes[3].Value * 255d / 100d);
            this.OnColorChangedInternal(true);
        }


        private void HexBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            this.CommitHex();
            this.hexBox.SelectAll();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }


        private void HexBox_Leave(object sender, EventArgs e)
        {
            this.CommitHex();
        }


        /* #RGB, #RRGGBB and #AARRGGBB are understood, with or without the #. Anything else puts the current code back. */
        private void CommitHex()
        {
            string text = this.hexBox.Text.Trim().TrimStart('#');
            if (text.Length == 3)
                text = new string(new char[] { text[0], text[0], text[1], text[1], text[2], text[2] });

            uint parsed;
            if ((text.Length == 6 || text.Length == 8) && uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed))
            {
                int value = unchecked((int)parsed);
                Color color = text.Length == 6 ? Color.FromArgb(255, (value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF) : Color.FromArgb(value);
                if (this.HasAlpha == false)
                    color = Color.FromArgb(255, color);

                this.Color = color;
            }

            this.hexBox.Text = this.HexText;
        }






        private Part HitTest(Point point)
        {
            if (this.SpectrumBounds.Contains(point))
                return Part.Spectrum;

            if (this.ValueSliderBounds.Contains(point))
                return Part.ValueSlider;

            if (this.AlphaSliderBounds.Contains(point))
                return Part.AlphaSlider;

            if (this.GetModeButtonBounds(ColorChannelMode.Rgb).Contains(point))
                return Part.RgbButton;

            if (this.GetModeButtonBounds(ColorChannelMode.Hsv).Contains(point))
                return Part.HsvButton;

            return Part.None;
        }


        /* The tracks of the sliders leave room for half a thumb at each end, like LightSlider. */
        private RectangleF GetTrack(Rectangle slider)
        {
            float radius = this.Dip(10f);
            float thickness = this.Dip(12f);
            return new RectangleF(slider.X + radius, slider.Y + (slider.Height - thickness) / 2f, Math.Max(1f, slider.Width - radius * 2f), thickness);
        }


        private void ApplyPointer(Part part, Point point)
        {
            if (part == Part.Spectrum)
            {
                Rectangle spectrum = this.SpectrumBounds;
                double x = Math.Max(0d, Math.Min(1d, (point.X - spectrum.X) / (double)Math.Max(1, spectrum.Width - 1)));
                double y = Math.Max(0d, Math.Min(1d, (point.Y - spectrum.Y) / (double)Math.Max(1, spectrum.Height - 1)));
                this.hsv.Hue = x * 359.999d;
                this.hsv.Saturation = 1d - y;
            }
            else if (part == Part.ValueSlider || part == Part.AlphaSlider)
            {
                RectangleF track = this.GetTrack(part == Part.ValueSlider ? this.ValueSliderBounds : this.AlphaSliderBounds);
                double fraction = Math.Max(0d, Math.Min(1d, (point.X - track.X) / track.Width));
                if (part == Part.ValueSlider)
                    this.hsv.Value = fraction;
                else
                    this.alpha = (int)Math.Round(fraction * 255d);
            }
            else
                return;

            this.OnColorChangedInternal(true);
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left || this.IsEnabled == false)
                return;

            Part part = this.HitTest(e.Location);
            if (part == Part.RgbButton || part == Part.HsvButton)
            {
                this.ChannelMode = part == Part.RgbButton ? ColorChannelMode.Rgb : ColorChannelMode.Hsv;
                return;
            }

            this.draggedPart = part;
            this.ApplyPointer(part, e.Location);
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.draggedPart != Part.None)
            {
                this.ApplyPointer(this.draggedPart, e.Location);
                return;
            }

            Part hot = this.HitTest(e.Location);
            if (hot != this.hotPart)
            {
                this.hotPart = hot;
                this.Invalidate();
            }
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.draggedPart = Part.None;
            this.Invalidate();
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotPart = Part.None;
            this.Invalidate();
        }


        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (this.Capture == false)
                this.draggedPart = Part.None;
        }


        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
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


        /* With the picker focused, the arrows move across the spectrum, and with Shift they change the value. */
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            bool isShift = e.Shift;
            switch (e.KeyCode)
            {
                case Keys.Left:
                    this.hsv.Hue = Math.Max(0d, this.hsv.Hue - 3d);
                    break;
                case Keys.Right:
                    this.hsv.Hue = Math.Min(359.999d, this.hsv.Hue + 3d);
                    break;
                case Keys.Up:
                    if (isShift)
                        this.hsv.Value = Math.Min(1d, this.hsv.Value + 0.02d);
                    else
                        this.hsv.Saturation = Math.Min(1d, this.hsv.Saturation + 0.02d);
                    break;
                case Keys.Down:
                    if (isShift)
                        this.hsv.Value = Math.Max(0d, this.hsv.Value - 0.02d);
                    else
                        this.hsv.Saturation = Math.Max(0d, this.hsv.Saturation - 0.02d);
                    break;
                default:
                    return;
            }

            e.Handled = true;
            this.OnColorChangedInternal(true);
        }






        /* The spectrum at the current value: hue from left to right, saturation from top to bottom. Built again when the value changes. */
        private Bitmap GetSpectrum(Size size)
        {
            if (this.spectrumCache != null && this.spectrumCache.Size == size && Math.Abs(this.spectrumCacheValue - this.hsv.Value) < 1e-6)
                return this.spectrumCache;

            if (this.spectrumCache != null)
                this.spectrumCache.Dispose();

            Bitmap bitmap = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height), PixelFormat.Format32bppArgb);
            BitmapData data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int[] pixels = new int[bitmap.Width * bitmap.Height];

            for (int y = 0; y < bitmap.Height; y++)
            {
                double saturation = 1d - y / (double)Math.Max(1, bitmap.Height - 1);
                for (int x = 0; x < bitmap.Width; x++)
                {
                    double hue = x / (double)Math.Max(1, bitmap.Width - 1) * 359.999d;
                    pixels[y * bitmap.Width + x] = new HsvColor(hue, saturation, this.hsv.Value).ToColor(255).ToArgb();
                }
            }

            /* Rows of a bitmap can be wider than the pixels, they're copied one by one. */
            for (int y = 0; y < bitmap.Height; y++)
                Marshal.Copy(pixels, y * bitmap.Width, data.Scan0 + y * data.Stride, bitmap.Width);

            bitmap.UnlockBits(data);
            this.spectrumCache = bitmap;
            this.spectrumCacheValue = this.hsv.Value;
            return bitmap;
        }


        /* The grey and white squares that show through transparent colors. */
        internal static void FillChecker(Graphics graphics, RectangleF bounds, float cell)
        {
            using (SolidBrush light = new SolidBrush(Color.White))
            using (SolidBrush dark = new SolidBrush(Color.FromArgb(0xCC, 0xCC, 0xCC)))
            {
                graphics.FillRectangle(light, bounds);
                for (float y = bounds.Top; y < bounds.Bottom; y += cell)
                {
                    for (float x = bounds.Left; x < bounds.Right; x += cell)
                    {
                        bool isDark = ((int)((x - bounds.Left) / cell) + (int)((y - bounds.Top) / cell)) % 2 == 1;
                        if (isDark)
                            graphics.FillRectangle(dark, x, y, Math.Min(cell, bounds.Right - x), Math.Min(cell, bounds.Bottom - y));
                    }
                }
            }
        }


        /* A color over the checker squares in a rounded shape, the way swatches show transparency. */
        internal static void FillSwatch(Graphics graphics, Color color, RectangleF bounds, float radius, float cell)
        {
            using (GraphicsPath path = Rendering.CreateRoundedRectangle(bounds, radius))
            {
                GraphicsState state = graphics.Save();
                graphics.SetClip(path, CombineMode.Intersect);

                if (color.A < 255)
                    FillChecker(graphics, bounds, cell);

                using (SolidBrush brush = new SolidBrush(color))
                {
                    graphics.FillRectangle(brush, bounds);
                }

                graphics.Restore(state);
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            ColorState state = ColorStates.ForSurface(isEnabled);
            Color border = this.colors.Border.Resolve(state, palette.ControlStrokeSecondary);
            float radius = this.Dip(Rendering.ControlCornerRadius);
            float stroke = Math.Max(1f, this.ScaleFactor);
            Color color = this.Color;

            Rectangle spectrum = this.SpectrumBounds;
            if (spectrum.IsEmpty == false)
            {
                Bitmap bitmap = this.GetSpectrum(spectrum.Size);
                using (GraphicsPath path = Rendering.CreateRoundedRectangle(spectrum, radius))
                using (TextureBrush brush = new TextureBrush(bitmap, WrapMode.Clamp))
                {
                    brush.TranslateTransform(spectrum.X, spectrum.Y);
                    graphics.FillPath(brush, path);
                }

                if (isEnabled == false)
                    Rendering.FillRoundedRectangle(graphics, Color.FromArgb(0x99, this.SurfaceColor), spectrum, radius);

                Rendering.DrawRoundedRectangle(graphics, border, spectrum, radius, stroke);

                PointF selection = new PointF(spectrum.X + (float)(this.hsv.Hue / 359.999d) * (spectrum.Width - 1), spectrum.Y + (float)(1d - this.hsv.Saturation) * (spectrum.Height - 1));
                this.PaintRing(graphics, selection, this.hsv.ToColor(255));
            }

            Rectangle preview = this.PreviewBounds;
            if (preview.IsEmpty == false)
            {
                float cell = this.Dip(6f);
                if (this.previousColor.IsEmpty)
                    FillSwatch(graphics, color, preview, radius, cell);
                else
                {
                    RectangleF top = new RectangleF(preview.X, preview.Y, preview.Width, preview.Height / 2f);
                    RectangleF bottom = new RectangleF(preview.X, preview.Y + preview.Height / 2f, preview.Width, preview.Height / 2f);
                    using (GraphicsPath path = Rendering.CreateRoundedRectangle(preview, radius))
                    {
                        GraphicsState clip = graphics.Save();
                        graphics.SetClip(path, CombineMode.Intersect);
                        FillSwatch(graphics, this.previousColor, top, 0f, cell);
                        FillSwatch(graphics, color, bottom, 0f, cell);
                        graphics.Restore(clip);
                    }
                }

                if (isEnabled == false)
                    Rendering.FillRoundedRectangle(graphics, Color.FromArgb(0x99, this.SurfaceColor), preview, radius);

                Rendering.DrawRoundedRectangle(graphics, border, preview, radius, stroke);
            }

            Rectangle valueSlider = this.ValueSliderBounds;
            if (valueSlider.Height > 0)
            {
                RectangleF track = this.GetTrack(valueSlider);
                Color full = new HsvColor(this.hsv.Hue, this.hsv.Saturation, 1d).ToColor(255);
                this.PaintGradientTrack(graphics, track, Color.Black, full, false, border);
                this.PaintSliderThumb(graphics, track, (float)this.hsv.Value, this.hsv.ToColor(255), Part.ValueSlider);
            }

            Rectangle alphaSlider = this.AlphaSliderBounds;
            if (alphaSlider.Height > 0)
            {
                RectangleF track = this.GetTrack(alphaSlider);
                Color opaque = this.hsv.ToColor(255);
                this.PaintGradientTrack(graphics, track, Color.FromArgb(0, opaque), opaque, true, border);
                this.PaintSliderThumb(graphics, track, this.alpha / 255f, color, Part.AlphaSlider);
            }

            this.PaintModeButtons(graphics);
            this.PaintChannelNames(graphics, state);

            if (this.IsFocusVisible && spectrum.IsEmpty == false)
                Rendering.DrawFocusVisual(graphics, RectangleF.Inflate(spectrum, this.Dip(3f), this.Dip(3f)), radius, this.ScaleFactor);
        }


        /* The selection on the spectrum: a ring in black or white, whichever stands out from the color under it. */
        private void PaintRing(Graphics graphics, PointF center, Color under)
        {
            bool isLight = under.R * 0.299f + under.G * 0.587f + under.B * 0.114f > 150f;
            Color ring = isLight ? Color.Black : Color.White;
            Color outline = isLight ? Color.FromArgb(0x80, 255, 255, 255) : Color.FromArgb(0x80, 0, 0, 0);
            float size = this.Dip(this.draggedPart == Part.Spectrum ? 9f : 8f);

            Rendering.DrawCircle(graphics, outline, center, size + this.Dip(1f), this.Dip(1f));
            Rendering.DrawCircle(graphics, ring, center, size, this.Dip(2f));
        }


        private void PaintGradientTrack(Graphics graphics, RectangleF track, Color from, Color to, bool hasChecker, Color border)
        {
            float radius = track.Height / 2f;
            using (GraphicsPath path = Rendering.CreateRoundedRectangle(track, radius))
            {
                GraphicsState state = graphics.Save();
                graphics.SetClip(path, CombineMode.Intersect);

                if (hasChecker)
                    FillChecker(graphics, track, track.Height / 2f);

                RectangleF brushBounds = RectangleF.Inflate(track, 1f, 0f);
                using (LinearGradientBrush brush = new LinearGradientBrush(brushBounds, from, to, LinearGradientMode.Horizontal))
                {
                    graphics.FillRectangle(brush, track);
                }

                if (this.IsEnabled == false)
                {
                    using (SolidBrush veil = new SolidBrush(Color.FromArgb(0x99, this.SurfaceColor)))
                    {
                        graphics.FillRectangle(veil, track);
                    }
                }

                graphics.Restore(state);
            }

            Rendering.DrawRoundedRectangle(graphics, border, track, radius, Math.Max(1f, this.ScaleFactor));
        }


        /* A raised disc like the thumb of LightSlider, with the color at its place inside. */
        private void PaintSliderThumb(Graphics graphics, RectangleF track, float fraction, Color inside, Part part)
        {
            Palette palette = this.Palette;
            PointF center = new PointF(track.X + track.Width * Math.Max(0f, Math.Min(1f, fraction)), track.Y + track.Height / 2f);
            float outer = this.Dip(10f);
            bool isPressed = this.draggedPart == part || (this.ForcedState == VisualState.Pressed && part == Part.ValueSlider);
            bool isHot = isPressed == false && (this.hotPart == part || (this.ForcedState == VisualState.PointerOver && part == Part.ValueSlider));
            Color disc = palette.ControlSolidFill;

            Rendering.FillCircle(graphics, disc, center, outer);
            Rendering.DrawElevationBorder(graphics, new RectangleF(center.X - outer, center.Y - outer, outer * 2f, outer * 2f), outer, palette.ControlStrokeDefault, palette.ControlStrokeSecondary, this.ScaleFactor);

            float inner = this.Dip(isPressed ? 5f : isHot ? 7f : 6f);
            RectangleF dot = new RectangleF(center.X - inner, center.Y - inner, inner * 2f, inner * 2f);
            FillSwatch(graphics, this.IsEnabled ? inside : palette.AccentDisabled, dot, inner, inner / 2f);
            Rendering.DrawCircle(graphics, palette.ControlStrokeSecondary, center, inner, Math.Max(1f, this.ScaleFactor));
        }


        /* The RGB and HSV switch: two halves of one rounded box, the chosen one filled with the accent. */
        private void PaintModeButtons(Graphics graphics)
        {
            Rectangle rgb = this.GetModeButtonBounds(ColorChannelMode.Rgb);
            if (rgb.IsEmpty)
                return;

            Palette palette = this.Palette;
            Rectangle hsvBounds = this.GetModeButtonBounds(ColorChannelMode.Hsv);
            RectangleF whole = RectangleF.Union(rgb, hsvBounds);
            float radius = this.Dip(Rendering.ControlCornerRadius);
            bool isEnabled = this.IsEnabled;

            Rendering.FillRoundedRectangle(graphics, isEnabled ? palette.ControlFillDefault : palette.ControlFillDisabled, whole, radius);
            Rendering.DrawElevationBorder(graphics, whole, radius, palette.ControlStrokeDefault, isEnabled ? palette.ControlStrokeSecondary : palette.ControlStrokeDefault, this.ScaleFactor);

            foreach (ColorChannelMode mode in new ColorChannelMode[] { ColorChannelMode.Rgb, ColorChannelMode.Hsv })
            {
                Rectangle bounds = mode == ColorChannelMode.Rgb ? rgb : hsvBounds;
                RectangleF inner = RectangleF.Inflate(bounds, -this.Dip(3f), -this.Dip(3f));
                bool isSelected = mode == this.channelMode;
                bool isHot = (mode == ColorChannelMode.Rgb ? Part.RgbButton : Part.HsvButton) == this.hotPart;
                Color fill = isSelected ? (isEnabled ? palette.AccentDefault : palette.AccentDisabled) : isHot && isEnabled ? palette.SubtleFillSecondary : Color.Transparent;
                Rendering.FillRoundedRectangle(graphics, fill, inner, this.Dip(3f));

                Color background = Rendering.Compose(fill, Rendering.Compose(palette.ControlFillDefault, this.SurfaceColor));
                Color text = isSelected ? (isEnabled ? palette.TextOnAccentPrimary : palette.TextOnAccentDisabled) : isEnabled ? palette.TextPrimary : palette.TextDisabled;
                Rendering.DrawText(graphics, mode == ColorChannelMode.Rgb ? "RGB" : "HSV", this.Font, Rectangle.Round(inner), Rendering.Compose(text, background), background, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }


        /* Each box has its channel's name on its right, like the WinUI ColorPicker. */
        private void PaintChannelNames(Graphics graphics, ColorState state)
        {
            if (this.isColorChannelTextInputVisible == false)
                return;

            Palette palette = this.Palette;
            Color text = this.colors.Text.Resolve(state, this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled));
            string[] names = this.ChannelNames;

            for (int i = 0; i < this.ChannelCount; i++)
            {
                Rectangle box = this.GetChannelBounds(i);
                Rectangle bounds = new Rectangle(box.Right + this.DipInt(rowGap), box.Y, Math.Max(1, this.Width - box.Right - this.DipInt(rowGap)), box.Height);
                string name = i == 3 || this.channelMode == ColorChannelMode.Hsv && i > 0 ? names[i] + " (%)" : names[i];
                Rendering.DrawText(graphics, name, this.Font, bounds, text, this.SurfaceColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }






    /*
        * A button showing a color swatch that opens a LightColorPicker in a flyout, the ColorPickerButton of the Windows Community Toolkit.
        * Its ColorButton look also covers ColorButton and ColorEdit of ImGui. The color changes live while it's picked.
    */
    [DefaultEvent("ColorChanged")]
    [DefaultProperty("Color")]
    [ToolboxBitmap(typeof(ColorDialog))]
    public class LightColorPickerButton : LightControl
    {
        private readonly ColorPickerButtonColors colors = new ColorPickerButtonColors();
        private readonly LightColorPicker picker = new LightColorPicker();
        private readonly LightFlyout flyout = new LightFlyout();
        private Color color = Color.Red;
        private bool showColorText = false;


        [Category("Appearance")]
        [Description("The picked color.")]
        [Bindable(true)]
        public Color Color
        {
            get { return this.color; }
            set
            {
                if (value.IsEmpty || value.ToArgb() == this.color.ToArgb())
                    return;

                this.color = this.picker.IsAlphaEnabled ? value : Color.FromArgb(255, value);
                this.Invalidate();
                this.OnColorChanged(EventArgs.Empty);
            }
        }


        private bool ShouldSerializeColor()
        {
            return this.color.ToArgb() != Color.Red.ToArgb();
        }


        private void ResetColor()
        {
            this.Color = Color.Red;
        }


        [Category("Behavior")]
        [Description("Whether the color has an opacity, the picker then shows its opacity slider and box.")]
        [DefaultValue(false)]
        public bool IsAlphaEnabled
        {
            get { return this.picker.IsAlphaEnabled; }
            set
            {
                this.picker.IsAlphaEnabled = value;
                if (value == false)
                    this.Color = Color.FromArgb(255, this.color);
            }
        }


        [Category("Appearance")]
        [Description("Whether the hex code of the color is written beside the swatch, like ColorEdit of ImGui.")]
        [DefaultValue(false)]
        public bool ShowColorText
        {
            get { return this.showColorText; }
            set
            {
                this.showColorText = value;
                this.Invalidate();
            }
        }


        /* The picker in the flyout, for the settings the button doesn't pass on. */
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LightColorPicker ColorPicker
        {
            get { return this.picker; }
        }


        [Browsable(false)]
        public bool IsDropDownOpen
        {
            get { return this.flyout.IsOpen; }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ColorPickerButtonColors Colors
        {
            get { return this.colors; }
        }


        [Category("Action")]
        public event EventHandler ColorChanged;


        public LightColorPickerButton()
        {
            SetStyle(ControlStyles.Selectable, true);
            this.colors.Changed += Colors_Changed;

            this.picker.Width = 312;
            this.picker.ColorChanged += Picker_ColorChanged;
            this.flyout.Content = this.picker;
            this.flyout.Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft;
            this.flyout.Closed += Flyout_Closed;
        }


        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms Button: 75 by 23 pixels. Modern uses the WinUI 3 size: 32 pixels tall. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(72, 32) : new Size(75, 23); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.flyout.Dispose();
                this.picker.Dispose();
            }

            base.Dispose(disposing);
        }


        protected virtual void OnColorChanged(EventArgs e)
        {
            EventHandler handler = this.ColorChanged;
            if (handler != null)
                handler(this, e);
        }


        private void Picker_ColorChanged(object sender, EventArgs e)
        {
            this.Color = this.picker.Color;
        }


        private void Flyout_Closed(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        /* Opens the picker below the button, the current color is also shown as the previous one. */
        public void ShowDropDown()
        {
            if (this.IsEnabled == false)
                return;

            this.picker.Font = this.Font;
            this.picker.Width = this.DipInt(312);
            this.picker.Color = this.color;
            this.picker.PreviousColor = this.color;
            this.flyout.ShowAt(this);
            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left && this.ClientRectangle.Contains(e.Location) && this.flyout.WasJustClosedFrom(this) == false)
                this.ShowDropDown();
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down))
            {
                this.ShowDropDown();
                e.Handled = true;
            }
        }


        /* The flyout with the picker in it, as it would appear on screen, for previews. */
        public Bitmap RenderDropDownPreview(Control owner)
        {
            this.picker.Font = this.Font;
            this.picker.Width = (int)Math.Round(312 * owner.DeviceDpi / 96f);
            this.picker.Color = this.color;
            this.picker.PreviousColor = this.color;
            return this.flyout.RenderPreview(owner);
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            VisualState state = this.flyout.IsOpen ? VisualState.Pressed : this.CurrentState;
            bool isEnabled = this.IsEnabled;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);

            Color fill;
            Color borderTop;
            Color borderBottom;
            Color text;
            LightButton.GetColors(palette, ButtonStyle.Standard, state, isEnabled, out fill, out borderTop, out borderBottom, out text);
            ColorState colorState = ColorStates.ForButton(isEnabled, state == VisualState.Pressed, state == VisualState.PointerOver);
            fill = this.colors.Fill.Resolve(colorState, fill);
            Color border = this.colors.Border.GetColor(colorState);
            if (border.IsEmpty == false)
            {
                borderTop = border;
                borderBottom = border;
            }

            Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
            Rendering.DrawElevationBorder(graphics, bounds, radius, borderTop, borderBottom, this.ScaleFactor);

            /* The chevron keeps 28 pixels on the right, the swatch takes the rest, or a square of it beside the hex code. */
            float chevronArea = this.Dip(28f);
            float inset = this.Dip(4f);
            float swatchHeight = this.Height - inset * 2f;
            float swatchWidth = this.showColorText ? swatchHeight * 1.5f : Math.Max(swatchHeight, this.Width - chevronArea - inset);
            RectangleF swatch = new RectangleF(inset, inset, swatchWidth, swatchHeight);
            Color shown = isEnabled ? this.color : Color.FromArgb(this.color.A / 3, this.color);
            LightColorPicker.FillSwatch(graphics, shown, swatch, this.Dip(2f), this.Dip(4f));
            Rendering.DrawRoundedRectangle(graphics, palette.ControlStrokeSecondary, swatch, this.Dip(2f), Math.Max(1f, this.ScaleFactor));

            Color background = Rendering.Compose(fill, this.SurfaceColor);

            if (this.showColorText)
            {
                string code = "#" + (this.picker.IsAlphaEnabled ? this.color.A.ToString("X2") : "") + this.color.R.ToString("X2") + this.color.G.ToString("X2") + this.color.B.ToString("X2");
                Rectangle textBounds = new Rectangle((int)(swatch.Right + this.Dip(8f)), 0, (int)Math.Max(1f, this.Width - swatch.Right - this.Dip(8f) - chevronArea), this.Height);
                Rendering.DrawText(graphics, code, this.Font, textBounds, text, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            Color glyph = this.colors.Glyph.Resolve(colorState, isEnabled ? palette.TextSecondary : palette.TextDisabled);
            PointF center = new PointF(this.Width - chevronArea / 2f, this.Height / 2f);
            Rendering.DrawChevron(graphics, center, this.Dip(10f), ChevronDirection.Down, Rendering.Compose(glyph, background), this.Dip(1.2f));

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, bounds, radius, this.ScaleFactor);
        }
    }
}
