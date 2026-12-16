using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* MonthCalendar in the WinUI CalendarView look: one month at a time, today in accent, the selection outlined. */
    [DefaultEvent("DateSelected")]
    [ToolboxBitmap(typeof(MonthCalendar))]
    public partial class LightCalendar : LightControl
    {
        private readonly CalendarColors colors = new CalendarColors();
        private enum CalendarPart
        {
            None,
            Previous,
            Next,
            Day,
        }


        private DateTime selectedDate = DateTime.Today;
        private DateTime displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime minDate = new DateTime(1753, 1, 1);
        private DateTime maxDate = new DateTime(9998, 12, 31);
        private CalendarPart hotPart = CalendarPart.None;
        private DateTime hotDate = DateTime.MinValue;
        private bool isPartPressed = false;


        [Category("Behavior")]
        [Description("The selected day.")]
        [Bindable(true)]
        public DateTime SelectedDate
        {
            get { return this.selectedDate; }
            set
            {
                DateTime date = this.Clamp(value.Date);
                bool isChanged = date != this.selectedDate;
                this.selectedDate = date;
                this.displayMonth = new DateTime(date.Year, date.Month, 1);
                this.Invalidate();

                if (isChanged)
                    this.OnDateChanged(new DateRangeEventArgs(this.selectedDate, this.selectedDate));
            }
        }


        [Category("Behavior")]
        [Description("The earliest day that can be selected.")]
        public DateTime MinDate
        {
            get { return this.minDate; }
            set
            {
                this.minDate = value.Date;
                this.SelectedDate = this.selectedDate;
            }
        }


        [Category("Behavior")]
        [Description("The latest day that can be selected.")]
        public DateTime MaxDate
        {
            get { return this.maxDate; }
            set
            {
                this.maxDate = value.Date;
                this.SelectedDate = this.selectedDate;
            }
        }


        /* A day drawn hovered regardless of the mouse, for previews. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DateTime ForcedHotDate { get; set; } = DateTime.MinValue;


        [Category("Action")]
        public event DateRangeEventHandler DateChanged;


        /* Raised when a day is clicked or confirmed with Enter, even if it was already selected. */
        [Category("Action")]
        public event DateRangeEventHandler DateSelected;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public CalendarColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        public LightCalendar()
        {
            SetStyle(ControlStyles.Selectable, true);
            this.colors.Changed += Colors_Changed;
        }


        /* Legacy sizes the control like a WinForms MonthCalendar, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms MonthCalendar: 227 by 162 pixels. Modern uses the WinUI 3 size: 296 by 328 pixels. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(296, 328) : new Size(227, 162); }
        }


        private bool ShouldSerializeSelectedDate()
        {
            return false;
        }


        private bool ShouldSerializeMinDate()
        {
            return this.minDate != new DateTime(1753, 1, 1);
        }


        private bool ShouldSerializeMaxDate()
        {
            return this.maxDate != new DateTime(9998, 12, 31);
        }


        protected virtual void OnDateChanged(DateRangeEventArgs e)
        {
            DateRangeEventHandler handler = this.DateChanged;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnDateSelected(DateRangeEventArgs e)
        {
            DateRangeEventHandler handler = this.DateSelected;
            if (handler != null)
                handler(this, e);
        }


        private DateTime Clamp(DateTime date)
        {
            return date < this.minDate ? this.minDate : date > this.maxDate ? this.maxDate : date;
        }






        private RectangleF GetNavigationBounds(CalendarPart part)
        {
            float size = this.LayoutDip(32f);
            float top = this.LayoutDip(8f);
            float right = this.Width - this.LayoutDip(8f);

            return part == CalendarPart.Next ? new RectangleF(right - size, top, size, size) : new RectangleF(right - size * 2f - this.LayoutDip(4f), top, size, size);
        }


        /* The WinUI calendar is 296 by 328 pixels, a smaller one like the 227 by 162 of MonthCalendar scales its layout down, the text keeps its font. */
        private float LayoutScale
        {
            get { return Math.Max(0.4f, Math.Min(1f, Math.Min(this.Width / this.Dip(296f), this.Height / this.Dip(328f)))); }
        }


        private float LayoutDip(float value)
        {
            return this.Dip(value) * this.LayoutScale;
        }


        private float CellWidth
        {
            get { return (this.Width - this.LayoutDip(16f)) / 7f; }
        }


        private float CellHeight
        {
            get { return this.LayoutDip(40f); }
        }


        private float GridTop
        {
            get { return this.LayoutDip(80f); }
        }


        private DateTime FirstVisibleDay
        {
            get
            {
                DayOfWeek firstDayOfWeek = this.EffectiveFirstDayOfWeek;
                int offset = ((int)this.displayMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
                return this.displayMonth.AddDays(-offset);
            }
        }


        private RectangleF GetDayBounds(int index)
        {
            int column = index % 7;
            int row = index / 7;
            return new RectangleF(this.LayoutDip(8f) + column * this.CellWidth, this.GridTop + row * this.CellHeight, this.CellWidth, this.CellHeight);
        }


        private CalendarPart HitTest(Point point, out DateTime date)
        {
            date = DateTime.MinValue;

            if (this.GetNavigationBounds(CalendarPart.Previous).Contains(point))
                return CalendarPart.Previous;

            if (this.GetNavigationBounds(CalendarPart.Next).Contains(point))
                return CalendarPart.Next;

            for (int i = 0; i < 42; i++)
            {
                if (this.GetDayBounds(i).Contains(point))
                {
                    date = this.FirstVisibleDay.AddDays(i);
                    return CalendarPart.Day;
                }
            }

            return CalendarPart.None;
        }


        public void ShowMonth(DateTime month)
        {
            DateTime first = new DateTime(month.Year, month.Month, 1);
            if (first < new DateTime(this.minDate.Year, this.minDate.Month, 1) || first > this.maxDate)
                return;

            this.displayMonth = first;
            this.Invalidate();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            DateTime date;
            CalendarPart part = this.HitTest(e.Location, out date);
            if (part != this.hotPart || date != this.hotDate)
            {
                this.hotPart = part;
                this.hotDate = date;
                this.Invalidate();
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotPart = CalendarPart.None;
            this.hotDate = DateTime.MinValue;
            this.isPartPressed = false;
            this.Invalidate();
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.isPartPressed = e.Button == MouseButtons.Left && this.hotPart != CalendarPart.None;
            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            DateTime date;
            CalendarPart part = this.HitTest(e.Location, out date);

            if (this.isPartPressed && part == this.hotPart)
            {
                if (part == CalendarPart.Previous)
                    this.ShowMonth(this.displayMonth.AddMonths(-1));
                else if (part == CalendarPart.Next)
                    this.ShowMonth(this.displayMonth.AddMonths(1));
                else if (part == CalendarPart.Day && date >= this.minDate && date <= this.maxDate)
                {
                    this.SelectedDate = date;
                    this.OnDateSelected(new DateRangeEventArgs(this.selectedDate, this.selectedDate));
                }
            }

            this.isPartPressed = false;
            this.Invalidate();
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            this.ShowMonth(this.displayMonth.AddMonths(e.Delta > 0 ? -1 : 1));
        }


        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Enter:
                    return true;
                default:
                    return base.IsInputKey(keyData);
            }
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            switch (e.KeyCode)
            {
                case Keys.Left:
                    this.SelectedDate = this.selectedDate.AddDays(-1);
                    break;
                case Keys.Right:
                    this.SelectedDate = this.selectedDate.AddDays(1);
                    break;
                case Keys.Up:
                    this.SelectedDate = this.selectedDate.AddDays(-7);
                    break;
                case Keys.Down:
                    this.SelectedDate = this.selectedDate.AddDays(7);
                    break;
                case Keys.PageUp:
                    this.SelectedDate = this.selectedDate.AddMonths(-1);
                    break;
                case Keys.PageDown:
                    this.SelectedDate = this.selectedDate.AddMonths(1);
                    break;
                case Keys.Enter:
                    this.OnDateSelected(new DateRangeEventArgs(this.selectedDate, this.selectedDate));
                    break;
            }
        }






        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            Color surface = this.SurfaceColor;
            bool isEnabled = this.IsEnabled;
            CultureInfo culture = CultureInfo.CurrentCulture;
            ColorState surfaceState = ColorStates.ForSurface(isEnabled);
            Color headerText = this.colors.Text.Resolve(surfaceState, this.GetTextColor(isEnabled ? palette.TextPrimary : palette.TextDisabled));

            string month = this.displayMonth.ToString("Y", culture);
            Rectangle monthRect = Rectangle.Round(new RectangleF(this.LayoutDip(16f), this.LayoutDip(8f), this.Width - this.LayoutDip(100f), this.LayoutDip(32f)));
            Font monthFont = this.LayoutScale < 0.75f ? this.BoldFont : ResourceFonts.Resolve(this, Typography.GetFont(TextStyle.BodyStrong));
            Rendering.DrawText(graphics, month, monthFont, monthRect, headerText, surface, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoClipping);

            this.PaintNavigation(graphics, CalendarPart.Previous, ChevronDirection.Up, surface);
            this.PaintNavigation(graphics, CalendarPart.Next, ChevronDirection.Down, surface);

            string[] dayNames = culture.DateTimeFormat.ShortestDayNames;
            int firstDay = (int)this.EffectiveFirstDayOfWeek;
            for (int i = 0; i < 7; i++)
            {
                RectangleF cell = this.GetDayBounds(i);
                Rectangle nameRect = Rectangle.Round(new RectangleF(cell.X, this.LayoutDip(48f), cell.Width, this.LayoutDip(32f)));
                Rendering.DrawText(graphics, dayNames[(firstDay + i) % 7], this.Font, nameRect, headerText, surface, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoClipping);
            }

            DateTime first = this.FirstVisibleDay;
            DateTime hot = this.ForcedHotDate != DateTime.MinValue ? this.ForcedHotDate : this.hotPart == CalendarPart.Day ? this.hotDate : DateTime.MinValue;

            for (int i = 0; i < 42; i++)
            {
                DateTime day = first.AddDays(i);
                RectangleF cell = this.GetDayBounds(i);
                PointF center = new PointF(cell.X + cell.Width / 2f, cell.Y + cell.Height / 2f);
                float radius = Math.Min(cell.Width, cell.Height) / 2f - this.Dip(2f);
                bool isInMonth = day.Month == this.displayMonth.Month;
                bool isAvailable = day >= this.minDate && day <= this.maxDate && isEnabled;
                bool isToday = this.ShowTodayCircle && day == this.TodayDate;
                bool isSelected = day == this.selectedDate;
                bool isHot = day == hot && isAvailable;

                Color background = surface;
                ColorState dayState = ColorStates.ForButton(isAvailable, isHot && this.isPartPressed, isHot);
                Color text = this.colors.Text.Resolve(ColorStates.ForSurface(isAvailable), isAvailable == false ? palette.TextDisabled : isInMonth ? this.GetTextColor(palette.TextPrimary) : palette.TextSecondary);

                if (isToday)
                {
                    Color fill = isAvailable == false ? palette.AccentDisabled : isHot && this.isPartPressed ? palette.AccentTertiary : isHot ? palette.AccentSecondary : palette.AccentDefault;
                    fill = this.colors.TodayFill.Resolve(dayState, fill);
                    Rendering.FillCircle(graphics, fill, center, radius);
                    background = Rendering.Compose(fill, surface);
                    text = this.colors.TodayText.Resolve(ColorStates.ForSurface(isAvailable), palette.TextOnAccentPrimary);
                }
                else if (isHot)
                {
                    Color fill = this.colors.DayFill.Resolve(dayState, this.isPartPressed ? palette.SubtleFillTertiary : palette.SubtleFillSecondary);
                    Rendering.FillCircle(graphics, fill, center, radius);
                    background = Rendering.Compose(fill, surface);
                }

                if (isSelected)
                {
                    Rendering.DrawCircle(graphics, this.colors.Selection.Resolve(surfaceState, isEnabled ? palette.AccentDefault : palette.AccentDisabled), center, radius, Math.Max(1f, this.ScaleFactor));

                    if (isToday)
                        Rendering.DrawCircle(graphics, Rendering.Compose(palette.TextOnAccentPrimary, background), center, radius - this.Dip(2f), Math.Max(1f, this.ScaleFactor));
                }

                Rendering.DrawText(graphics, day.Day.ToString(culture), this.IsBoldedDate(day) ? this.BoldFont : this.Font, Rectangle.Round(cell), text, background, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, new RectangleF(0f, 0f, this.Width, this.Height), this.Dip(Rendering.OverlayCornerRadius), this.ScaleFactor);
        }


        private void PaintNavigation(Graphics graphics, CalendarPart part, ChevronDirection direction, Color surface)
        {
            Palette palette = this.Palette;
            RectangleF bounds = this.GetNavigationBounds(part);
            bool isHot = this.hotPart == part;

            Color fill = this.IsEnabled == false ? Color.Transparent : isHot && this.isPartPressed ? palette.SubtleFillTertiary : isHot ? palette.SubtleFillSecondary : Color.Transparent;
            Rendering.FillRoundedRectangle(graphics, fill, bounds, this.Dip(Rendering.ControlCornerRadius));

            Color glyphColor = this.colors.Glyph.Resolve(ColorStates.ForButton(this.IsEnabled, isHot && this.isPartPressed, isHot), this.IsEnabled ? palette.TextSecondary : palette.TextDisabled);
            Color glyph = Rendering.Compose(glyphColor, Rendering.Compose(fill, surface));
            Rendering.DrawChevron(graphics, new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f), this.LayoutDip(10f), direction, glyph, this.Dip(1.2f));
        }
    }






    /* DateTimePicker for dates in the WinUI CalendarDatePicker look, opening a calendar flyout. */
    [DefaultEvent("ValueChanged")]
    [ToolboxBitmap(typeof(DateTimePicker))]
    public partial class LightDatePicker : LightControl
    {
        private readonly PickerColors colors = new PickerColors();
        private DateTime value = DateTime.Today;
        private DateTimePickerFormat format = DateTimePickerFormat.Short;
        private string customFormat = "";
        private LightDropDown dropDown = null;
        private LightCalendar calendar = null;
        private bool isDropDownOpen = false;


        [Category("Behavior")]
        [Description("The selected date.")]
        [Bindable(true)]
        public DateTime Value
        {
            get { return this.value; }
            set
            {
                DateTime date = value.Date;
                if (date < this.MinDate)
                    date = this.MinDate;
                if (date > this.MaxDate)
                    date = this.MaxDate;

                if (date == this.value)
                    return;

                this.value = date;
                this.Invalidate();
                this.OnValueChanged(EventArgs.Empty);
            }
        }


        [Category("Behavior")]
        public DateTime MinDate { get; set; } = new DateTime(1753, 1, 1);


        [Category("Behavior")]
        public DateTime MaxDate { get; set; } = new DateTime(9998, 12, 31);


        [Category("Appearance")]
        [Description("Long or Short use the date formats of Windows, Custom uses CustomFormat.")]
        [DefaultValue(DateTimePickerFormat.Short)]
        public DateTimePickerFormat Format
        {
            get { return this.format; }
            set
            {
                bool isChanged = this.format != value;
                this.format = value;
                this.Invalidate();

                if (isChanged)
                    this.OnFormatChanged(EventArgs.Empty);
            }
        }


        [Category("Appearance")]
        [Description("A .NET date format string used when Format is Custom, e.g. dd MMMM yyyy.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string CustomFormat
        {
            get { return this.customFormat; }
            set
            {
                this.customFormat = value ?? "";
                this.Invalidate();
            }
        }


        [Category("Action")]
        public event EventHandler ValueChanged;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public PickerColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        public LightDatePicker()
        {
            SetStyle(ControlStyles.Selectable, true);
            this.colors.Changed += Colors_Changed;
        }


        /* Legacy sizes the control like a WinForms DateTimePicker, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms DateTimePicker: 23 pixels tall with Segoe UI 9, at least the text and 7 pixels. Modern uses the WinUI 3 size: always 32 pixels tall. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(200, 32) : new Size(200, 23); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.dropDown != null)
                this.dropDown.Dispose();

            base.Dispose(disposing);
        }


        private bool ShouldSerializeValue()
        {
            return false;
        }


        private bool ShouldSerializeMinDate()
        {
            return this.MinDate != new DateTime(1753, 1, 1);
        }


        private bool ShouldSerializeMaxDate()
        {
            return this.MaxDate != new DateTime(9998, 12, 31);
        }


        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = this.ValueChanged;
            if (handler != null)
                handler(this, e);
        }


        /* Legacy: as short as a WinForms DateTimePicker with the same font, the text and 7 pixels, or taller. Modern: always the WinUI 32 pixels. */
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, this.IsModern ? this.DipInt(32) : Math.Max(height, this.FontHeight + this.DipInt(7)), specified);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
        }


        private string FormattedValue
        {
            get
            {
                switch (this.format)
                {
                    case DateTimePickerFormat.Long:
                        return this.value.ToLongDateString();
                    case DateTimePickerFormat.Custom:
                        return string.IsNullOrEmpty(this.customFormat) ? this.value.ToShortDateString() : this.value.ToString(this.customFormat, CultureInfo.CurrentCulture);
                    case DateTimePickerFormat.Time:
                        return this.value.ToLongTimeString();
                    default:
                        return this.value.ToShortDateString();
                }
            }
        }






        private void OpenDropDown()
        {
            if (this.isDropDownOpen || this.IsEnabled == false)
                return;

            if (this.dropDown == null)
            {
                LightPopupPanel panel = new LightPopupPanel();
                this.calendar = new LightCalendar();
                this.calendar.Dock = DockStyle.Fill;
                this.calendar.Font = this.Font;
                this.calendar.DateSelected += Calendar_DateSelected;
                panel.Controls.Add(this.calendar);

                this.dropDown = new LightDropDown(panel);
                this.dropDown.Closed += DropDown_Closed;
            }

            this.calendar.MinDate = this.MinDate;
            this.calendar.MaxDate = this.MaxDate;
            this.calendar.SelectedDate = this.value;

            this.dropDown.ResizeTo(new Size(this.DipInt(296) + this.DipInt(8), this.DipInt(328) + this.DipInt(8)));
            this.isDropDownOpen = true;
            this.Invalidate();
            this.OnDropDown(EventArgs.Empty);
            this.dropDown.ShowBelow(this, this.DipInt(2));
        }


        private void Calendar_DateSelected(object sender, EventArgs e)
        {
            this.Value = this.calendar.SelectedDate;
            this.dropDown.Close();
        }


        private void DropDown_Closed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            this.isDropDownOpen = false;
            this.Invalidate();
            this.OnCloseUp(EventArgs.Empty);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button != MouseButtons.Left || this.ClientRectangle.Contains(e.Location) == false)
                return;

            if (this.ShowCheckBox && this.CheckBoxBounds.Contains(e.Location))
                this.Checked = this.Checked == false;
            else
                this.OpenDropDown();
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                this.OpenDropDown();
                e.Handled = true;
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            VisualState state = this.isDropDownOpen ? VisualState.Pressed : this.CurrentState;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);

            Color fill;
            Color borderTop;
            Color borderBottom;
            Color text;
            LightButton.GetColors(palette, ButtonStyle.Standard, state, this.IsEnabled, out fill, out borderTop, out borderBottom, out text);

            ColorState colorState = ColorStates.ForButton(this.IsEnabled, state == VisualState.Pressed, state == VisualState.PointerOver);
            text = this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled);
            LightButton.ApplyColors(this.colors.Fill, this.colors.Border, this.colors.Text, colorState, ref fill, ref borderTop, ref borderBottom, ref text);

            Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
            Rendering.DrawElevationBorder(graphics, bounds, radius, borderTop, borderBottom, this.ScaleFactor);

            Color background = Rendering.Compose(fill, this.SurfaceColor);
            int textLeft = this.DipInt(11);
            if (this.ShowCheckBox)
            {
                this.PaintCheckBox(graphics, background);
                textLeft = this.CheckBoxBounds.Right + this.DipInt(8);

                if (this.isChecked == false)
                    text = palette.TextDisabled;
            }

            Rectangle textRect = new Rectangle(textLeft, 0, this.Width - textLeft - this.DipInt(37), this.Height);
            Rendering.DrawText(graphics, this.FormattedValue, this.Font, textRect, text, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            /* Calendar glyph: a rounded page with a header line and two rings. */
            Color glyph = Rendering.Compose(this.colors.Glyph.Resolve(colorState, this.IsEnabled ? palette.TextSecondary : palette.TextDisabled), background);
            float size = this.Dip(14f);
            RectangleF page = new RectangleF(this.Width - this.Dip(20f) - size / 2f, (this.Height - size) / 2f + this.Dip(1f), size, size - this.Dip(1f));
            Rendering.DrawRoundedRectangle(graphics, glyph, page, this.Dip(2.5f), this.Dip(1.1f));

            using (Pen pen = new Pen(glyph, this.Dip(1.1f)))
            {
                float headerY = page.Y + this.Dip(4f);
                graphics.DrawLine(pen, page.X, headerY, page.Right, headerY);
                graphics.DrawLine(pen, page.X + size * 0.3f, page.Y - this.Dip(1.5f), page.X + size * 0.3f, page.Y + this.Dip(1.5f));
                graphics.DrawLine(pen, page.Right - size * 0.3f, page.Y - this.Dip(1.5f), page.Right - size * 0.3f, page.Y + this.Dip(1.5f));
            }

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, bounds, radius, this.ScaleFactor);
        }
    }






    /* DateTimePicker for times in the WinUI TimePicker look: hour, minute and AM/PM fields opening scrollable lists. */
    [DefaultEvent("TimeChanged")]
    [ToolboxBitmap(typeof(DateTimePicker))]
    public partial class LightTimePicker : LightControl
    {
        private readonly PickerColors colors = new PickerColors();
        private TimeSpan time = new TimeSpan(DateTime.Now.Hour, DateTime.Now.Minute, 0);
        private bool use24Hour = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");
        private int minuteIncrement = 1;
        private LightDropDown dropDown = null;
        private LightListBox hourList = null;
        private LightListBox minuteList = null;
        private LightListBox periodList = null;
        private bool isDropDownOpen = false;
        private bool isUpdatingLists = false;


        [Category("Behavior")]
        [Description("The selected time of day.")]
        [Bindable(true)]
        public TimeSpan Time
        {
            get { return this.time; }
            set
            {
                TimeSpan clamped = new TimeSpan(((value.Hours % 24) + 24) % 24, value.Minutes, 0);
                if (clamped == this.time)
                    return;

                this.time = clamped;
                this.Invalidate();
                this.OnTimeChanged(EventArgs.Empty);
            }
        }


        [Category("Appearance")]
        [Description("24-hour clock instead of AM/PM. Follows the Windows time format by default.")]
        public bool Use24Hour
        {
            get { return this.use24Hour; }
            set
            {
                this.use24Hour = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        [Description("Step between the minutes offered, e.g. 15 for quarter hours.")]
        [DefaultValue(1)]
        public int MinuteIncrement
        {
            get { return this.minuteIncrement; }
            set { this.minuteIncrement = Math.Max(1, Math.Min(30, value)); }
        }


        [Category("Action")]
        public event EventHandler TimeChanged;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public PickerColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        public LightTimePicker()
        {
            SetStyle(ControlStyles.Selectable, true);
            this.colors.Changed += Colors_Changed;
        }


        /* Legacy sizes the control like a WinForms DateTimePicker, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms DateTimePicker: 23 pixels tall with Segoe UI 9, at least the text and 7 pixels. Modern uses the WinUI 3 size: always 32 pixels tall. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(240, 32) : new Size(200, 23); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing && this.dropDown != null)
                this.dropDown.Dispose();

            base.Dispose(disposing);
        }


        private bool ShouldSerializeTime()
        {
            return false;
        }


        private bool ShouldSerializeUse24Hour()
        {
            return this.use24Hour != CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");
        }


        protected virtual void OnTimeChanged(EventArgs e)
        {
            EventHandler handler = this.TimeChanged;
            if (handler != null)
                handler(this, e);
        }


        /* Legacy: as short as a WinForms DateTimePicker with the same font, the text and 7 pixels, or taller. Modern: always the WinUI 32 pixels. */
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, this.IsModern ? this.DipInt(32) : Math.Max(height, this.FontHeight + this.DipInt(7)), specified);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
        }


        private int FieldCount
        {
            get { return this.use24Hour ? 2 : 3; }
        }


        private string[] GetFieldTexts()
        {
            CultureInfo culture = CultureInfo.CurrentCulture;

            if (this.use24Hour)
                return new string[] { this.time.Hours.ToString("00", culture), this.time.Minutes.ToString("00", culture) };

            int hour = this.time.Hours % 12 == 0 ? 12 : this.time.Hours % 12;
            string period = this.time.Hours < 12 ? culture.DateTimeFormat.AMDesignator : culture.DateTimeFormat.PMDesignator;
            return new string[] { hour.ToString(culture), this.time.Minutes.ToString("00", culture), string.IsNullOrEmpty(period) ? (this.time.Hours < 12 ? "AM" : "PM") : period };
        }






        private LightListBox CreateColumn(Control parent)
        {
            LightListBox list = new LightListBox();
            list.Dock = DockStyle.Left;
            list.Font = this.Font;
            list.SelectedIndexChanged += Column_SelectedIndexChanged;
            parent.Controls.Add(list);
            list.BringToFront();
            return list;
        }


        private void OpenDropDown()
        {
            if (this.isDropDownOpen || this.IsEnabled == false)
                return;

            if (this.dropDown == null)
            {
                LightPopupPanel panel = new LightPopupPanel();
                this.hourList = this.CreateColumn(panel);
                this.minuteList = this.CreateColumn(panel);
                this.periodList = this.CreateColumn(panel);

                this.dropDown = new LightDropDown(panel);
                this.dropDown.Closed += DropDown_Closed;
            }

            CultureInfo culture = CultureInfo.CurrentCulture;
            int columnWidth = (this.Width - this.DipInt(8)) / this.FieldCount;

            this.hourList.Items.Clear();
            for (int hour = 0; hour < (this.use24Hour ? 24 : 12); hour++)
                this.hourList.Items.Add(this.use24Hour ? hour.ToString("00", culture) : (hour == 0 ? 12 : hour).ToString(culture));

            this.minuteList.Items.Clear();
            for (int minute = 0; minute < 60; minute += this.minuteIncrement)
                this.minuteList.Items.Add(minute.ToString("00", culture));

            this.periodList.Items.Clear();
            this.periodList.Items.Add(string.IsNullOrEmpty(culture.DateTimeFormat.AMDesignator) ? "AM" : culture.DateTimeFormat.AMDesignator);
            this.periodList.Items.Add(string.IsNullOrEmpty(culture.DateTimeFormat.PMDesignator) ? "PM" : culture.DateTimeFormat.PMDesignator);
            this.periodList.Visible = this.use24Hour == false;

            this.hourList.Width = columnWidth;
            this.minuteList.Width = columnWidth;
            this.periodList.Width = columnWidth;

            this.isUpdatingLists = true;
            this.hourList.SelectedIndex = this.use24Hour ? this.time.Hours : this.time.Hours % 12;
            this.minuteList.SelectedIndex = Math.Min(this.minuteList.Items.Count - 1, this.time.Minutes / this.minuteIncrement);
            this.periodList.SelectedIndex = this.time.Hours < 12 ? 0 : 1;
            this.isUpdatingLists = false;

            this.dropDown.ResizeTo(new Size(this.Width, this.DipInt(36) * 7 + this.DipInt(8)));
            this.isDropDownOpen = true;
            this.Invalidate();
            this.OnDropDown(EventArgs.Empty);
            this.dropDown.ShowBelow(this, this.DipInt(2));
            this.hourList.Focus();
        }


        private void Column_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.isUpdatingLists || this.hourList.SelectedIndex < 0 || this.minuteList.SelectedIndex < 0)
                return;

            int hour = this.hourList.SelectedIndex;
            if (this.use24Hour == false && this.periodList.SelectedIndex == 1)
                hour += 12;

            this.Time = new TimeSpan(hour, this.minuteList.SelectedIndex * this.minuteIncrement, 0);
        }


        private void DropDown_Closed(object sender, ToolStripDropDownClosedEventArgs e)
        {
            this.isDropDownOpen = false;
            this.Invalidate();
            this.OnCloseUp(EventArgs.Empty);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left && this.ClientRectangle.Contains(e.Location))
                this.OpenDropDown();
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                this.OpenDropDown();
                e.Handled = true;
            }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            VisualState state = this.isDropDownOpen ? VisualState.Pressed : this.CurrentState;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);

            Color fill;
            Color borderTop;
            Color borderBottom;
            Color text;
            LightButton.GetColors(palette, ButtonStyle.Standard, state, this.IsEnabled, out fill, out borderTop, out borderBottom, out text);

            ColorState colorState = ColorStates.ForButton(this.IsEnabled, state == VisualState.Pressed, state == VisualState.PointerOver);
            text = this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled);
            LightButton.ApplyColors(this.colors.Fill, this.colors.Border, this.colors.Text, colorState, ref fill, ref borderTop, ref borderBottom, ref text);

            Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
            Rendering.DrawElevationBorder(graphics, bounds, radius, borderTop, borderBottom, this.ScaleFactor);

            Color background = Rendering.Compose(fill, this.SurfaceColor);
            string[] fields = this.GetFieldTexts();
            float fieldWidth = (float)this.Width / fields.Length;

            using (Pen divider = new Pen(Rendering.Compose(this.colors.Glyph.Resolve(colorState, palette.DividerStroke), background), Math.Max(1f, this.ScaleFactor)))
            {
                for (int i = 0; i < fields.Length; i++)
                {
                    Rectangle fieldRect = new Rectangle((int)(i * fieldWidth), 0, (int)fieldWidth, this.Height);
                    Rendering.DrawText(graphics, fields[i], this.Font, fieldRect, text, background, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

                    if (i > 0)
                        graphics.DrawLine(divider, i * fieldWidth, 0f, i * fieldWidth, this.Height);
                }
            }

            if (this.IsFocusVisible)
                Rendering.DrawFocusVisual(graphics, bounds, radius, this.ScaleFactor);
        }
    }
}
