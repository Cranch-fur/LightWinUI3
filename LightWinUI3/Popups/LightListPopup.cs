using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* The rounded list of a combo box: owner drawn items, mouse wheel scrolling and keyboard navigation. */
    [ToolboxItem(false)]
    public class LightListPopup : LightPopupWindow
    {
        private enum BarPart
        {
            None,
            Decrease,
            Increase,
            TrackBefore,
            TrackAfter,
            Thumb,
        }


        private IList<object> items = new List<object>();
        private int selectedIndex = -1;
        private int hotIndex = -1;
        private int pressedIndex = -1;
        private int firstVisible = 0;
        private readonly AnimatedValue barExpansion;
        private readonly Timer repeatTimer = new Timer();
        private BarPart pressedBarPart = BarPart.None;
        private float dragOffset = 0f;
        private bool isRedrawPending = false;


        /* Raised when an item is clicked or confirmed with Enter. */
        public event EventHandler<int> ItemChosen;


        public LightListPopup()
        {
            this.barExpansion = new AnimatedValue(this, 0f);
            this.repeatTimer.Tick += RepeatTimer_Tick;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                this.repeatTimer.Dispose();

            base.Dispose(disposing);
        }


        public int ListWidth { get; set; } = 200;
        public int MaxVisibleItems { get; set; } = 10;
        public Font ItemFont { get; set; } = null;


        /* Turns an item into the text shown for it, null uses the item's ToString. */
        public Func<object, string> ItemText { get; set; } = null;


        /* Set when the owner has a text field, Space and Home/End then keep typing instead of moving in the list. */
        public bool IsTextInput { get; set; } = false;


        /* The optional colors of the list, the DropDown colors of the combo box that opens it. Null keeps the theme's. */
        public DropDownColors Colors { get; set; } = null;


        protected override Color BackgroundColor
        {
            get
            {
                Color theme = base.BackgroundColor;
                return this.Colors == null ? theme : Rendering.Compose(this.Colors.Fill.Resolve(ColorState.Default, theme), theme);
            }
        }


        protected override Color BorderColor
        {
            get { return this.Colors == null ? base.BorderColor : this.Colors.Border.Resolve(ColorState.Default, base.BorderColor); }
        }


        public IList<object> Items
        {
            get { return this.items; }
            set
            {
                this.items = value ?? new List<object>();
                this.hotIndex = -1;
                this.firstVisible = 0;
            }
        }


        public int SelectedIndex
        {
            get { return this.selectedIndex; }
            set
            {
                this.selectedIndex = value;
                this.HotIndex = value;
            }
        }


        /* The highlighted item, moved by the mouse and the arrow keys. */
        public int HotIndex
        {
            get { return this.hotIndex; }
            set
            {
                this.hotIndex = Math.Max(-1, Math.Min(this.items.Count - 1, value));
                this.EnsureVisible(this.hotIndex);
                this.Redraw();
            }
        }


        protected override bool ClosesOnOwnerClick
        {
            get { return false; }
        }


        private int ItemHeight
        {
            get { return this.DipInt(36f); }
        }


        private int Padding4
        {
            get { return this.DipInt(4f); }
        }


        private int VisibleCount
        {
            get { return Math.Max(1, Math.Min(this.items.Count, this.MaxVisibleItems)); }
        }


        private Font EffectiveFont
        {
            get { return this.ItemFont ?? Typography.Body; }
        }


        private bool IsScrollable
        {
            get { return this.items.Count > this.VisibleCount; }
        }


        private int MaximumFirstVisible
        {
            get { return Math.Max(0, this.items.Count - this.VisibleCount); }
        }


        /* The scroll bar along the right edge, as wide as LightScrollBar and inside the rounded corners. */
        private RectangleF BarBounds
        {
            get
            {
                float width = this.Dip(16f);
                return new RectangleF(this.ContentSize.Width - width - this.Dip(2f), this.Padding4, width, this.ContentSize.Height - this.Padding4 * 2f);
            }
        }


        private float BarArrowLength
        {
            get { return this.Dip(16f); }
        }


        protected override Size MeasureContent()
        {
            return new Size(this.ListWidth, this.VisibleCount * this.ItemHeight + this.Padding4 * 2);
        }


        private void EnsureVisible(int index)
        {
            if (index < 0)
                return;

            if (index < this.firstVisible)
                this.firstVisible = index;
            else if (index >= this.firstVisible + this.VisibleCount)
                this.firstVisible = index - this.VisibleCount + 1;
        }


        /* The thumb's top, from the top of the bar, and its length. The list scrolls like a scroll bar with one value per item and a page of VisibleCount. */
        private void GetThumb(out float start, out float length)
        {
            LightScrollBar.MeasureThumb(this.BarBounds.Height, this.BarArrowLength, this.Dip(24f), 0, this.items.Count - 1, this.VisibleCount, this.firstVisible, out start, out length);
        }


        private BarPart HitTestBar(Point point)
        {
            RectangleF bar = this.BarBounds;
            if (this.IsScrollable == false || bar.Contains(point) == false)
                return BarPart.None;

            float position = point.Y - bar.Top;
            float start;
            float length;
            this.GetThumb(out start, out length);

            if (position < this.BarArrowLength)
                return BarPart.Decrease;

            if (position > bar.Height - this.BarArrowLength)
                return BarPart.Increase;

            if (position < start)
                return BarPart.TrackBefore;

            if (position > start + length)
                return BarPart.TrackAfter;

            return BarPart.Thumb;
        }


        private void ScrollTo(int first)
        {
            first = Math.Max(0, Math.Min(this.MaximumFirstVisible, first));
            if (first == this.firstVisible)
                return;

            this.firstVisible = first;
            this.Redraw();
        }


        private void ApplyBarPart(BarPart part)
        {
            switch (part)
            {
                case BarPart.Decrease:
                    this.ScrollTo(this.firstVisible - 1);
                    break;
                case BarPart.Increase:
                    this.ScrollTo(this.firstVisible + 1);
                    break;
                case BarPart.TrackBefore:
                    this.ScrollTo(this.firstVisible - this.VisibleCount);
                    break;
                case BarPart.TrackAfter:
                    this.ScrollTo(this.firstVisible + this.VisibleCount);
                    break;
            }
        }


        /* Like LightScrollBar, the bar widens while the pointer is over it or its thumb is held. */
        private void UpdateBarExpansion(bool isOverBar)
        {
            this.barExpansion.Set(isOverBar || this.pressedBarPart != BarPart.None ? 1f : 0f, true);
        }


        private void RepeatTimer_Tick(object sender, EventArgs e)
        {
            this.repeatTimer.Interval = 50;

            Point client = this.PointToClient(Cursor.Position);
            Point point = new Point(client.X - this.ShadowMargin, client.Y - this.ShadowMargin);
            if (this.HitTestBar(point) == this.pressedBarPart)
                this.ApplyBarPart(this.pressedBarPart);
        }


        /* A layered window ignores WM_PAINT, so the frames of the bar's animation are drawn with Redraw, once per batch of invalidations. */
        protected override void OnInvalidated(InvalidateEventArgs e)
        {
            base.OnInvalidated(e);

            if (this.isRedrawPending || this.IsHandleCreated == false)
                return;

            this.isRedrawPending = true;
            this.BeginInvoke((MethodInvoker)delegate
            {
                this.isRedrawPending = false;
                this.Redraw();
            });
        }


        private int IndexAt(Point point)
        {
            if (point.X < 0 || point.X >= this.ContentSize.Width)
                return -1;

            int row = (point.Y - this.Padding4) / this.ItemHeight;
            if (point.Y < this.Padding4 || row >= this.VisibleCount)
                return -1;

            int index = this.firstVisible + row;
            return index < this.items.Count ? index : -1;
        }


        private void Choose(int index)
        {
            if (index < 0 || index >= this.items.Count)
                return;

            this.selectedIndex = index;
            this.Dismiss();

            EventHandler<int> handler = this.ItemChosen;
            if (handler != null)
                handler(this, index);
        }






        protected override void OnContentMouseMove(Point point)
        {
            /* While the thumb is held it follows the pointer, also outside the popup: Windows keeps the mouse captured until the button is released. */
            if (this.pressedBarPart == BarPart.Thumb)
            {
                float start;
                float length;
                this.GetThumb(out start, out length);

                RectangleF bar = this.BarBounds;
                float track = Math.Max(1f, bar.Height - this.BarArrowLength * 2f - length);
                float fraction = (point.Y - bar.Top - this.dragOffset - this.BarArrowLength) / track;
                this.ScrollTo((int)Math.Round(Math.Max(0f, Math.Min(1f, fraction)) * this.MaximumFirstVisible));
                return;
            }

            bool isOverBar = this.HitTestBar(point) != BarPart.None;
            this.UpdateBarExpansion(isOverBar);

            if (isOverBar || this.pressedBarPart != BarPart.None)
                return;

            int index = this.IndexAt(point);
            if (index != this.hotIndex && index >= 0)
            {
                this.hotIndex = index;
                this.Redraw();
            }
        }


        protected override void OnContentMouseDown(Point point, MouseButtons button)
        {
            BarPart part = button == MouseButtons.Left ? this.HitTestBar(point) : BarPart.None;
            if (part != BarPart.None)
            {
                this.pressedBarPart = part;
                this.pressedIndex = -1;
                this.Capture = true;

                if (part == BarPart.Thumb)
                {
                    float start;
                    float length;
                    this.GetThumb(out start, out length);
                    this.dragOffset = point.Y - this.BarBounds.Top - start;
                    return;
                }

                this.ApplyBarPart(part);
                this.repeatTimer.Interval = 400;
                this.repeatTimer.Start();
                return;
            }

            this.pressedIndex = button == MouseButtons.Left ? this.IndexAt(point) : -1;
            this.Redraw();
        }


        protected override void OnContentMouseUp(Point point, MouseButtons button)
        {
            /* A press that started on the bar never chooses an item, wherever it's released. */
            if (this.pressedBarPart != BarPart.None)
            {
                this.pressedBarPart = BarPart.None;
                this.repeatTimer.Stop();
                this.Capture = false;
                this.UpdateBarExpansion(this.HitTestBar(point) != BarPart.None);
                return;
            }

            int index = this.IndexAt(point);
            bool isClick = index >= 0 && index == this.pressedIndex;
            this.pressedIndex = -1;

            if (isClick)
                this.Choose(index);
            else
                this.Redraw();
        }


        protected override void OnContentMouseLeave()
        {
            if (this.pressedBarPart == BarPart.None)
                this.UpdateBarExpansion(false);
        }


        protected override void OnContentMouseWheel(int delta)
        {
            this.ScrollTo(this.firstVisible - Math.Sign(delta) * 3);
        }


        /* A list closed while its bar is held or wide opens again with the thin bar. */
        protected override void OnPopupClosed(EventArgs e)
        {
            this.pressedBarPart = BarPart.None;
            this.repeatTimer.Stop();
            this.barExpansion.Set(0f, false);

            base.OnPopupClosed(e);
        }


        protected override bool ProcessPopupKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Down:
                    this.HotIndex = this.hotIndex + 1;
                    return true;
                case Keys.Up:
                    this.HotIndex = Math.Max(0, this.hotIndex - 1);
                    return true;
                case Keys.PageDown:
                    this.HotIndex = this.hotIndex + this.VisibleCount;
                    return true;
                case Keys.PageUp:
                    this.HotIndex = Math.Max(0, this.hotIndex - this.VisibleCount);
                    return true;
                case Keys.Home:
                    if (this.IsTextInput)
                        return false;

                    this.HotIndex = 0;
                    return true;
                case Keys.End:
                    if (this.IsTextInput)
                        return false;

                    this.HotIndex = this.items.Count - 1;
                    return true;
                case Keys.Enter:
                    this.Choose(this.hotIndex);
                    return true;
                case Keys.Space:
                    if (this.IsTextInput)
                        return false;

                    this.Choose(this.hotIndex);
                    return true;
                case Keys.Tab:
                case Keys.F4:
                case Keys.Alt | Keys.Up:
                    this.Dismiss();
                    return keyData != Keys.Tab;
            }

            return base.ProcessPopupKey(keyData);
        }






        protected override void PaintContent(Graphics graphics, Rectangle bounds)
        {
            Rendering.Prepare(graphics);

            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            Color surface = this.BackgroundColor;
            int padding = this.Padding4;
            int itemHeight = this.ItemHeight;
            bool isScrollable = this.IsScrollable;
            RectangleF bar = this.BarBounds;

            for (int row = 0; row < this.VisibleCount; row++)
            {
                int index = this.firstVisible + row;
                if (index >= this.items.Count)
                    break;

                Rectangle itemBounds = new Rectangle(0, padding + row * itemHeight, bounds.Width, itemHeight);
                RectangleF item = new RectangleF(padding, itemBounds.Y + 2f * scale, bounds.Width - padding * 2, itemHeight - 4f * scale);
                bool isSelected = index == this.selectedIndex;
                bool isHot = index == this.hotIndex;
                bool isPressed = index == this.pressedIndex;

                ItemStateColors itemFill = this.Colors != null ? this.Colors.ItemFill : null;
                ItemStateColors itemText = this.Colors != null ? this.Colors.ItemText : null;
                Color fill = Glyphs.GetItemFill(isSelected, isHot, isPressed, true, itemFill);
                Rendering.FillRoundedRectangle(graphics, fill, item, Rendering.ControlCornerRadius * scale);

                if (isSelected)
                    Glyphs.DrawSelectionIndicator(graphics, item, true, scale, this.Colors != null ? this.Colors.Indicator : null);

                /* Text ends before the scroll bar, so the widened bar never covers a letter. */
                float textRight = isScrollable ? Math.Min(item.Right - 8f * scale, bar.Left - 2f * scale) : item.Right - 8f * scale;
                Rectangle textRect = new Rectangle((int)(item.X + 12f * scale), itemBounds.Y, (int)(textRight - item.X - 12f * scale), itemBounds.Height);
                Color text = Glyphs.GetItemText(palette.TextPrimary, isSelected, isHot, isPressed, true, itemText);
                Rendering.DrawText(graphics, this.ItemText != null ? this.ItemText(this.items[index]) : Convert.ToString(this.items[index]), this.EffectiveFont, textRect, text, Rendering.Compose(fill, surface), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            /* The WinUI scroll bar when not every item fits: a thin thumb at rest, track and arrows under the pointer. Its track is the list's own surface. */
            if (isScrollable)
            {
                float start;
                float length;
                this.GetThumb(out start, out length);

                Color arrow = Rendering.Compose(palette.ControlStrongFillDefault, surface);
                LightScrollBar.PaintBar(graphics, bar, true, this.barExpansion.Value, start, length, this.BarArrowLength, surface, arrow, palette.ControlStrongFillDefault, scale);
            }
        }
    }
}
