using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* One number box of LightVectorBox, with the color mark of its axis inside its left edge like the color markers of ImGui. */
    [ToolboxItem(false)]
    internal sealed class VectorComponentBox : LightNumberBox
    {
        public Color Marker { get; set; } = Color.Empty;


        protected override void PaintAdornments(Graphics graphics)
        {
            base.PaintAdornments(graphics);

            if (this.Marker.IsEmpty)
                return;

            float height = Math.Max(this.Dip(8f), this.Height - this.Dip(14f));
            RectangleF bar = new RectangleF(this.Dip(4f), (this.Height - height) / 2f, this.Dip(3f), height);
            Color color = this.IsEnabled ? this.Marker : Color.FromArgb(this.Marker.A / 3, this.Marker);
            Rendering.FillRoundedRectangle(graphics, color, bar, this.Dip(1.5f));
        }
    }






    /*
        * Two to four number boxes in a row for the parts of a vector, a point or a color, like InputFloat3 and DragFloat3 of ImGui.
        * The boxes can be dragged to change their number, a click types into them. Each one has the color of its axis: X red, Y green, Z blue.
    */
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("X")]
    [ToolboxBitmap(typeof(NumericUpDown))]
    public class LightVectorBox : LightControl
    {
        private static readonly string[] defaultNames = new string[] { "X", "Y", "Z", "W" };

        private readonly VectorComponentBox[] boxes = new VectorComponentBox[4];
        private readonly VectorBoxColors colors = new VectorBoxColors();
        private int components = 3;
        private string[] componentNames = null;
        private Color[] componentColors = null;
        private bool showComponentNames = true;
        private bool showAxisColors = true;
        private bool isUpdating = false;


        [Category("Appearance")]
        [Description("How many numbers the vector has, 2 to 4.")]
        [DefaultValue(3)]
        [RefreshProperties(RefreshProperties.All)]
        public int Components
        {
            get { return this.components; }
            set
            {
                this.components = Math.Max(2, Math.Min(4, value));

                for (int i = 0; i < this.boxes.Length; i++)
                    this.boxes[i].Visible = i < this.components;

                this.PerformLayout();
                this.Invalidate();
            }
        }


        [Category("Data")]
        [Description("The first number.")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal X
        {
            get { return this.boxes[0].Value; }
            set { this.boxes[0].Value = value; }
        }


        [Category("Data")]
        [Description("The second number.")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal Y
        {
            get { return this.boxes[1].Value; }
            set { this.boxes[1].Value = value; }
        }


        [Category("Data")]
        [Description("The third number, shown with Components 3 or 4.")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal Z
        {
            get { return this.boxes[2].Value; }
            set { this.boxes[2].Value = value; }
        }


        [Category("Data")]
        [Description("The fourth number, shown with Components 4.")]
        [DefaultValue(typeof(decimal), "0")]
        [Bindable(true)]
        public decimal W
        {
            get { return this.boxes[3].Value; }
            set { this.boxes[3].Value = value; }
        }


        /* The shown numbers in order, as many as Components. */
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public decimal[] Values
        {
            get { return this.boxes.Take(this.components).Select(box => box.Value).ToArray(); }
            set
            {
                if (value == null)
                    return;

                this.SetValues(value);
            }
        }


        [Category("Data")]
        [Description("The smallest allowed number, for every part.")]
        [DefaultValue(typeof(decimal), "-1000000")]
        public decimal Minimum
        {
            get { return this.boxes[0].Minimum; }
            set { this.ForEachBox(box => box.Minimum = value); }
        }


        [Category("Data")]
        [Description("The largest allowed number, for every part.")]
        [DefaultValue(typeof(decimal), "1000000")]
        public decimal Maximum
        {
            get { return this.boxes[0].Maximum; }
            set { this.ForEachBox(box => box.Maximum = value); }
        }


        [Category("Data")]
        [Description("Digits shown after the decimal point.")]
        [DefaultValue(2)]
        public int DecimalPlaces
        {
            get { return this.boxes[0].DecimalPlaces; }
            set { this.ForEachBox(box => box.DecimalPlaces = value); }
        }


        [Category("Data")]
        [Description("How much the arrow keys and the mouse wheel change a number.")]
        [DefaultValue(typeof(decimal), "0.1")]
        public decimal Increment
        {
            get { return this.boxes[0].Increment; }
            set { this.ForEachBox(box => box.Increment = value); }
        }


        [Category("Behavior")]
        [Description("Whether dragging the pointer left or right across a box changes its number. A click without moving starts typing.")]
        [DefaultValue(true)]
        public bool IsDraggable
        {
            get { return this.boxes[0].IsDraggable; }
            set { this.ForEachBox(box => box.IsDraggable = value); }
        }


        [Category("Behavior")]
        [Description("How much a number changes for every pixel the pointer is dragged. Shift drags ten times faster, Ctrl ten times slower.")]
        [DefaultValue(typeof(decimal), "0.01")]
        public decimal DragSpeed
        {
            get { return this.boxes[0].DragSpeed; }
            set { this.ForEachBox(box => box.DragSpeed = value); }
        }


        [Category("Appearance")]
        [Description("Inline shows up and down buttons inside every box, Hidden leaves the boxes to the numbers.")]
        [DefaultValue(NumberBoxSpinButtonPlacementMode.Hidden)]
        public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
        {
            get { return this.boxes[0].SpinButtonPlacementMode; }
            set { this.ForEachBox(box => box.SpinButtonPlacementMode = value); }
        }


        [Category("Appearance")]
        [Description("The names written in front of the boxes, X, Y, Z and W when empty. R, G, B and A suit a color, for instance.")]
        [Localizable(true)]
        public string[] ComponentNames
        {
            get { return this.componentNames == null ? (string[])defaultNames.Clone() : (string[])this.componentNames.Clone(); }
            set
            {
                this.componentNames = value == null || value.Length == 0 ? null : (string[])value.Clone();
                this.PerformLayout();
                this.Invalidate();
            }
        }


        private bool ShouldSerializeComponentNames()
        {
            return this.componentNames != null;
        }


        private void ResetComponentNames()
        {
            this.ComponentNames = null;
        }


        [Category("Appearance")]
        [Description("Whether the names of the parts are written in front of the boxes.")]
        [DefaultValue(true)]
        public bool ShowComponentNames
        {
            get { return this.showComponentNames; }
            set
            {
                this.showComponentNames = value;
                this.PerformLayout();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Whether each box shows the color of its axis inside its left edge: X red, Y green, Z blue, W grey, or ComponentColors.")]
        [DefaultValue(true)]
        public bool ShowAxisColors
        {
            get { return this.showAxisColors; }
            set
            {
                this.showAxisColors = value;
                this.UpdateMarkers();
            }
        }


        [Category("Appearance")]
        [Description("Colors of the marks of the parts, in order. Empty uses the theme's red, green, blue and grey.")]
        public Color[] ComponentColors
        {
            get { return this.componentColors == null ? new Color[0] : (Color[])this.componentColors.Clone(); }
            set
            {
                this.componentColors = value == null || value.Length == 0 ? null : (Color[])value.Clone();
                this.UpdateMarkers();
            }
        }


        private bool ShouldSerializeComponentColors()
        {
            return this.componentColors != null;
        }


        private void ResetComponentColors()
        {
            this.ComponentColors = null;
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public VectorBoxColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Label; }
        }


        /* Raised when any of the numbers changes. */
        [Category("Action")]
        public event EventHandler ValueChanged;


        /* Raised when a drag that changed one of the numbers ends. */
        [Category("Action")]
        public event EventHandler DragCompleted;


        public LightVectorBox()
        {
            SetStyle(ControlStyles.Selectable, false);
            SetStyle(ControlStyles.ContainerControl, true);
            this.TabStop = false;

            for (int i = 0; i < this.boxes.Length; i++)
            {
                VectorComponentBox box = new VectorComponentBox();
                box.Minimum = -1000000m;
                box.Maximum = 1000000m;
                box.DecimalPlaces = 2;
                box.Increment = 0.1m;
                box.IsDraggable = true;
                box.DragSpeed = 0.01m;
                box.SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden;
                box.TabIndex = i;
                box.Visible = i < this.components;
                box.ValueChanged += Box_ValueChanged;
                box.DragCompleted += Box_DragCompleted;
                this.boxes[i] = box;
            }

            this.Controls.AddRange(this.boxes);
            this.colors.Changed += VectorBoxColors_Changed;
            this.UpdateMarkers();
        }


        [Category("Layout")]
        [Description("Legacy sizes the boxes like a WinForms NumericUpDown: 23 pixels tall with Segoe UI 9. Modern uses the WinUI 3 size: 32 pixels tall. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(360, 32) : new Size(240, 23); }
        }


        protected override void OnSizingChanged()
        {
            base.OnSizingChanged();
            this.ForEachBox(box => box.Sizing = this.SizingMode);
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
            this.PerformLayout();
        }


        /* Sets the numbers in order, the ones past Components are kept. ValueChanged is raised once. */
        public void SetValues(params decimal[] values)
        {
            if (values == null)
                return;

            bool changed = false;
            this.isUpdating = true;

            try
            {
                for (int i = 0; i < Math.Min(values.Length, this.boxes.Length); i++)
                {
                    decimal old = this.boxes[i].Value;
                    this.boxes[i].Value = values[i];
                    changed |= old != this.boxes[i].Value;
                }
            }
            finally
            {
                this.isUpdating = false;
            }

            if (changed)
                this.OnValueChanged(EventArgs.Empty);
        }


        /* The number box of one part, for settings the vector box doesn't pass on. */
        public LightNumberBox GetBox(int index)
        {
            return this.boxes[index];
        }


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnDragCompleted(EventArgs e)
        {
            EventHandler handler = this.DragCompleted;
            if (handler != null)
                handler(this, e);
        }


        private void Box_ValueChanged(object sender, EventArgs e)
        {
            if (this.isUpdating == false)
                this.OnValueChanged(EventArgs.Empty);
        }


        private void Box_DragCompleted(object sender, EventArgs e)
        {
            this.OnDragCompleted(EventArgs.Empty);
        }


        private void ForEachBox(Action<VectorComponentBox> action)
        {
            foreach (VectorComponentBox box in this.boxes)
                action(box);
        }


        /* The vector box's colors go to every number box, one part of the colors at a time. */
        private void VectorBoxColors_Changed(object sender, EventArgs e)
        {
            this.ForEachBox(box =>
            {
                CopyColors(this.colors.Fill, box.Colors.Fill);
                CopyColors(this.colors.Border, box.Colors.Border);
                CopyColors(this.colors.Text, box.Colors.Text);
            });

            this.Invalidate();
        }


        private static void CopyColors(InputStateColors source, InputStateColors target)
        {
            target.Default = source.Default;
            target.Hovered = source.Hovered;
            target.Focused = source.Focused;
            target.Disabled = source.Disabled;
        }


        private string GetName(int index)
        {
            string[] names = this.componentNames ?? defaultNames;
            return index < names.Length ? names[index] ?? "" : "";
        }


        /* The theme's axis colors: red, green and blue of the status colors, which read well on both backgrounds, and grey. */
        private Color GetAxisColor(int index)
        {
            if (this.componentColors != null && index < this.componentColors.Length && this.componentColors[index].IsEmpty == false)
                return this.componentColors[index];

            bool isDark = Theme.IsDark;
            switch (index)
            {
                case 0:
                    return isDark ? Color.FromArgb(0xFF, 0x99, 0xA4) : Color.FromArgb(0xC4, 0x2B, 0x1C);
                case 1:
                    return isDark ? Color.FromArgb(0x6C, 0xCB, 0x5F) : Color.FromArgb(0x0F, 0x7B, 0x0F);
                case 2:
                    return isDark ? Color.FromArgb(0x60, 0xCD, 0xFF) : Color.FromArgb(0x00, 0x5F, 0xB8);
                default:
                    return isDark ? Color.FromArgb(0xA0, 0xA0, 0xA0) : Color.FromArgb(0x70, 0x70, 0x70);
            }
        }


        private void UpdateMarkers()
        {
            for (int i = 0; i < this.boxes.Length; i++)
            {
                this.boxes[i].Marker = this.showAxisColors ? this.GetAxisColor(i) : Color.Empty;
                this.boxes[i].Invalidate();
            }
        }


        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            this.UpdateMarkers();
        }






        /* Width taken by the widest name and the space after it, the same for every part so the boxes line up. */
        private int NameWidth
        {
            get
            {
                if (this.showComponentNames == false)
                    return 0;

                int width = 0;
                for (int i = 0; i < this.components; i++)
                {
                    string name = this.GetName(i);
                    if (name.Length > 0)
                        width = Math.Max(width, Rendering.MeasureText(name, this.Font).Width);
                }

                return width == 0 ? 0 : width + this.DipInt(6);
            }
        }


        private int Spacing
        {
            get { return this.DipInt(8); }
        }


        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            /* The base constructor sets the size before the boxes exist. */
            if (this.boxes[0] != null)
                height = Math.Max(height, this.boxes[0].Height);

            base.SetBoundsCore(x, y, width, height, specified);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.ForEachBox(box => box.Font = this.Font);
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
            this.PerformLayout();
        }


        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            if (this.boxes[0] == null)
                return;

            int nameWidth = this.NameWidth;
            int spacing = this.Spacing;
            int available = this.Width - spacing * (this.components - 1);
            int boxWidth = Math.Max(this.DipInt(24), available / this.components - nameWidth);
            int x = 0;

            for (int i = 0; i < this.components; i++)
            {
                int left = this.RightToLeft == RightToLeft.Yes ? this.Width - x - nameWidth - boxWidth : x + nameWidth;
                this.boxes[i].SetBounds(left, 0, boxWidth, this.Height);
                x += nameWidth + boxWidth + spacing;
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            if (this.showComponentNames == false)
                return;

            Palette palette = this.Palette;
            ColorState state = ColorStates.ForSurface(this.IsEnabled);
            Color text = this.colors.Label.Resolve(state, this.GetTextColor(this.IsEnabled ? palette.TextSecondary : palette.TextDisabled));
            int nameWidth = this.NameWidth;

            for (int i = 0; i < this.components; i++)
            {
                string name = this.GetName(i);
                if (name.Length == 0)
                    continue;

                Rectangle box = this.boxes[i].Bounds;
                Rectangle bounds = this.RightToLeft == RightToLeft.Yes
                    ? new Rectangle(box.Right + this.DipInt(6), 0, nameWidth - this.DipInt(6), this.Height)
                    : new Rectangle(box.Left - nameWidth, 0, nameWidth - this.DipInt(6), this.Height);

                Rendering.DrawText(e.Graphics, name, this.Font, bounds, text, this.SurfaceColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }
    }
}
