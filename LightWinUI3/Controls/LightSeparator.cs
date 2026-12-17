using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;






namespace LightWinUI3
{
    /*
        * A thin line between groups of controls, horizontal or vertical, the WinUI divider.
        * A horizontal separator can carry a Header, written at the start, middle or end of the line, like the ImGui SeparatorText.
    */
    [DefaultProperty("Header")]
    [ToolboxBitmap(typeof(Label))]
    public class LightSeparator : LightControl
    {
        private readonly SeparatorColors colors = new SeparatorColors();
        private Orientation orientation = Orientation.Horizontal;
        private string header = "";
        private HorizontalAlignment headerAlignment = HorizontalAlignment.Left;
        private int headerSpacing = 8;


        [Category("Appearance")]
        [Description("Horizontal draws the line across the control, Vertical draws it from top to bottom.")]
        [DefaultValue(Orientation.Horizontal)]
        [RefreshProperties(RefreshProperties.All)]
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

                this.RequestAutoSize();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Text written on the line, leave empty for a plain line. Horizontal separators only.")]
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
        [Description("Where the Header sits on the line: at its start, in its middle or at its end.")]
        [DefaultValue(HorizontalAlignment.Left)]
        [Localizable(true)]
        public HorizontalAlignment HeaderAlignment
        {
            get { return this.headerAlignment; }
            set
            {
                this.headerAlignment = value;
                this.Invalidate();
            }
        }


        [Category("Layout")]
        [Description("Pixels of free line between the Header and the line on each side of it.")]
        [DefaultValue(8)]
        public int HeaderSpacing
        {
            get { return this.headerSpacing; }
            set
            {
                this.headerSpacing = Math.Max(0, value);
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public SeparatorColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        public LightSeparator()
        {
            SetStyle(ControlStyles.Selectable, false);
            this.TabStop = false;
            this.colors.Changed += Colors_Changed;
        }


        protected override Size DefaultSize
        {
            get { return new Size(200, 16); }
        }


        private bool IsVertical
        {
            get { return this.orientation == Orientation.Vertical; }
        }


        private bool HasHeader
        {
            get { return this.header.Length > 0 && this.IsVertical == false; }
        }


        /* A separator with a Header is at least as tall as its text, in the designer as well. */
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
            if (this.HasHeader)
                height = Math.Max(height, Rendering.MeasureText(this.header, this.Font).Height);

            base.SetBoundsCore(x, y, width, height, specified);
        }


        public override Size GetPreferredSize(Size proposedSize)
        {
            if (this.IsVertical)
                return new Size(this.DipInt(16), Math.Max(this.Height, this.DipInt(16)));

            int height = this.HasHeader ? Rendering.MeasureText(this.header, this.Font).Height : this.DipInt(16);
            return new Size(Math.Max(this.Width, this.DipInt(16)), height);
        }






        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Palette palette = this.Palette;
            ColorState state = ColorStates.ForSurface(this.IsEnabled);
            Color line = Rendering.Compose(this.colors.Line.Resolve(state, palette.DividerStroke), this.SurfaceColor);
            int thickness = Math.Max(1, (int)Math.Floor(this.ScaleFactor));

            /* The line is snapped to whole pixels, an anti-aliased hairline would look blurred. */
            using (SolidBrush brush = new SolidBrush(line))
            {
                if (this.IsVertical)
                {
                    graphics.FillRectangle(brush, (this.Width - thickness) / 2, 0, thickness, this.Height);
                    return;
                }

                int y = (this.Height - thickness) / 2;
                if (this.HasHeader == false)
                {
                    graphics.FillRectangle(brush, 0, y, this.Width, thickness);
                    return;
                }

                Color text = this.colors.Text.Resolve(state, this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled));
                Size size = Rendering.MeasureText(this.header, this.Font);
                int spacing = this.DipInt(this.headerSpacing);
                int width = Math.Min(size.Width, this.Width);
                int left;

                switch (this.headerAlignment)
                {
                    case HorizontalAlignment.Center:
                        left = (this.Width - width) / 2;
                        break;
                    case HorizontalAlignment.Right:
                        left = this.Width - width;
                        break;
                    default:
                        left = 0;
                        break;
                }

                if (this.RightToLeft == RightToLeft.Yes)
                    left = this.Width - left - width;

                /* The line runs on both sides of the text, with HeaderSpacing kept free around it. */
                if (left - spacing > 0)
                    graphics.FillRectangle(brush, 0, y, left - spacing, thickness);

                int after = left + width + spacing;
                if (after < this.Width)
                    graphics.FillRectangle(brush, after, y, this.Width - after, thickness);

                Rectangle textBounds = new Rectangle(left, (this.Height - size.Height) / 2, width, size.Height);
                Rendering.DrawText(graphics, this.header, this.Font, textBounds, text, this.SurfaceColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
