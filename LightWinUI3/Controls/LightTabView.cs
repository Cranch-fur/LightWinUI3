using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Design;






namespace LightWinUI3
{
    /* How wide the tabs of a LightTabView are, the values of the WinUI TabViewWidthMode it has. */
    public enum TabViewWidthMode
    {
        Equal,
        SizeToContent,
    }


    /* When the close buttons of the tabs show, the values of the WinUI TabViewCloseButtonOverlayMode. Auto shows them always, as in WinUI. */
    public enum TabViewCloseButtonOverlayMode
    {
        Auto,
        OnPointerOver,
        Always,
    }






    /* Raised before a tab closes. The tab is removed and disposed unless Cancel is set. */
    public class TabViewTabCloseRequestedEventArgs : CancelEventArgs
    {
        public TabViewTabCloseRequestedEventArgs(LightTabViewItem item)
        {
            this.Item = item;
        }


        public LightTabViewItem Item { get; private set; }
    }






    /* One page of a LightTabView: its tab shows Text and Image, the controls on it show while the tab is selected. */
    [ToolboxItem(false)]
    [DefaultProperty("Text")]
    [Designer(typeof(ScrollableControlDesigner))]
    public class LightTabViewItem : Panel, ILightSurface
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

        private bool isClosable = true;
        private Image image = null;


        public LightTabViewItem()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            Theme.Changed += Theme_Changed;
        }


        public LightTabViewItem(string text) : this()
        {
            this.Text = text;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Theme.Changed -= Theme_Changed;

            base.Dispose(disposing);
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
        }


        /* The text of the tab, which Panel hides. */
        [Browsable(true)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        [Category("Appearance")]
        [Description("The text of the tab.")]
        [Localizable(true)]
        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                this.Invalidate();
                this.NotifyOwner();
            }
        }


        [Category("Behavior")]
        [Description("Whether the tab has a close button and Ctrl+F4 closes it.")]
        [DefaultValue(true)]
        public bool IsClosable
        {
            get { return this.isClosable; }
            set
            {
                this.isClosable = value;
                this.NotifyOwner();
            }
        }


        [Category("Appearance")]
        [Description("A 16 by 16 picture shown before the text of the tab.")]
        [DefaultValue(null)]
        public Image Image
        {
            get { return this.image; }
            set
            {
                this.image = value;
                this.NotifyOwner();
            }
        }


        /* The tab view places the pages itself, like TabControl does with TabPage. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Point Location
        {
            get { return base.Location; }
            set { base.Location = value; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new Size Size
        {
            get { return base.Size; }
            set { base.Size = value; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override DockStyle Dock
        {
            get { return base.Dock; }
            set { base.Dock = value; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override AnchorStyles Anchor
        {
            get { return base.Anchor; }
            set { base.Anchor = value; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new bool Visible
        {
            get { return base.Visible; }
            set { base.Visible = value; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public override Color BackColor
        {
            get { return base.BackColor; }
            set { base.BackColor = value; }
        }


        [Browsable(false)]
        public LightTabView TabView
        {
            get { return this.Parent as LightTabView; }
        }


        public Color SurfaceColor
        {
            get
            {
                LightTabView owner = this.TabView;
                return owner != null ? owner.ContentColor : Theme.Palette.SolidBackgroundTertiary;
            }
        }


        internal void ApplyColors()
        {
            Color surface = this.SurfaceColor;
            if (this.BackColor != surface)
                this.BackColor = surface;

            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, surface);
            this.Invalidate(true);
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        private void NotifyOwner()
        {
            LightTabView owner = this.TabView;
            if (owner != null)
                owner.OnItemChanged();
        }


        public override string ToString()
        {
            return "LightTabViewItem: " + this.Text;
        }
    }






    /* The pages of a LightTabView, in the order of their tabs. They are the tab view's controls, this collection only keeps them in order. */
    public sealed class LightTabViewItemCollection : IList<LightTabViewItem>
    {
        private readonly LightTabView owner;


        internal LightTabViewItemCollection(LightTabView owner)
        {
            this.owner = owner;
        }


        private List<LightTabViewItem> Items
        {
            get { return this.owner.Controls.OfType<LightTabViewItem>().ToList(); }
        }


        public int Count
        {
            get { return this.Items.Count; }
        }


        public bool IsReadOnly
        {
            get { return false; }
        }


        public LightTabViewItem this[int index]
        {
            get { return this.Items[index]; }
            set
            {
                this.RemoveAt(index);
                this.Insert(index, value);
            }
        }


        /* Adds a page with a tab showing the text, and returns it to put controls on. */
        public LightTabViewItem Add(string text)
        {
            LightTabViewItem item = new LightTabViewItem(text);
            this.Add(item);
            return item;
        }


        public void Add(LightTabViewItem item)
        {
            this.owner.Controls.Add(item);
        }


        public void Insert(int index, LightTabViewItem item)
        {
            List<LightTabViewItem> items = this.Items;
            this.owner.Controls.Add(item);

            if (index < items.Count)
                this.owner.Controls.SetChildIndex(item, this.owner.Controls.GetChildIndex(items[index]));
        }


        public bool Remove(LightTabViewItem item)
        {
            if (this.owner.Controls.Contains(item) == false)
                return false;

            this.owner.Controls.Remove(item);
            return true;
        }


        public void RemoveAt(int index)
        {
            this.owner.Controls.Remove(this.Items[index]);
        }


        public void Clear()
        {
            foreach (LightTabViewItem item in this.Items)
                this.owner.Controls.Remove(item);
        }


        public int IndexOf(LightTabViewItem item)
        {
            return this.Items.IndexOf(item);
        }


        public bool Contains(LightTabViewItem item)
        {
            return this.Items.Contains(item);
        }


        public void CopyTo(LightTabViewItem[] array, int arrayIndex)
        {
            this.Items.CopyTo(array, arrayIndex);
        }


        public IEnumerator<LightTabViewItem> GetEnumerator()
        {
            return this.Items.GetEnumerator();
        }


        IEnumerator IEnumerable.GetEnumerator()
        {
            return this.GetEnumerator();
        }
    }






    /*
        * The WinUI TabView: tabs that can be closed, added with a + button and dragged into another order, above pages of controls.
        * Too many tabs shrink down to their smallest width, then the strip scrolls with buttons at its ends and the mouse wheel.
        * Ctrl+Tab and Ctrl+Shift+Tab switch tabs, Ctrl+F4 closes the selected one. In Visual Studio, the smart tag adds and removes tabs.
    */
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [ToolboxBitmap(typeof(TabControl))]
    [Designer(typeof(LightTabViewDesigner))]
    public class LightTabView : LightControl
    {
        private sealed class TabLayout
        {
            public LightTabViewItem Item;
            public Rectangle Bounds;
            public Rectangle CloseBounds;
        }


        private enum StripPart
        {
            None,
            Tab,
            Close,
            Add,
            ScrollLeft,
            ScrollRight,
        }


        private readonly TabViewColors colors = new TabViewColors();
        private readonly LightTabViewItemCollection tabItems;
        private LightTabViewItem selectedItem = null;
        private TabViewWidthMode tabWidthMode = TabViewWidthMode.Equal;
        private TabViewCloseButtonOverlayMode closeButtonOverlayMode = TabViewCloseButtonOverlayMode.Auto;
        private bool isAddTabButtonVisible = true;
        private bool canReorderTabs = true;
        private int scrollOffset = 0;
        private LightTabViewItem hotItem = null;
        private StripPart hotPart = StripPart.None;
        private LightTabViewItem pressedItem = null;
        private StripPart pressedPart = StripPart.None;
        private bool isDraggingTab = false;
        private bool hasReordered = false;
        private int dragOffset = 0;
        private int pressX = 0;
        private LightTabViewItem forcedHotItem = null;


        [Category("Behavior")]
        [Description("The index of the selected tab, -1 when there are none.")]
        [DefaultValue(-1)]
        public int SelectedIndex
        {
            get { return this.selectedItem == null ? -1 : this.tabItems.IndexOf(this.selectedItem); }
            set
            {
                List<LightTabViewItem> items = this.tabItems.ToList();
                this.SelectedItem = value >= 0 && value < items.Count ? items[value] : null;
            }
        }


        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LightTabViewItem SelectedItem
        {
            get { return this.selectedItem; }
            set
            {
                if (value != null && value.Parent != this)
                    return;

                if (value == this.selectedItem)
                    return;

                this.selectedItem = value;
                this.UpdatePages();
                this.EnsureTabVisible(value);
                this.Invalidate();
                this.OnSelectedIndexChanged(EventArgs.Empty);
            }
        }


        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LightTabViewItemCollection TabItems
        {
            get { return this.tabItems; }
        }


        [Category("Appearance")]
        [Description("Equal gives every tab the same width, between 100 and 240 pixels. SizeToContent makes each tab as wide as its text.")]
        [DefaultValue(TabViewWidthMode.Equal)]
        public TabViewWidthMode TabWidthMode
        {
            get { return this.tabWidthMode; }
            set
            {
                this.tabWidthMode = value;
                this.OnItemChanged();
            }
        }


        [Category("Appearance")]
        [Description("When the close buttons show: always (Auto and Always), or only on the selected tab and the tab under the pointer.")]
        [DefaultValue(TabViewCloseButtonOverlayMode.Auto)]
        public TabViewCloseButtonOverlayMode CloseButtonOverlayMode
        {
            get { return this.closeButtonOverlayMode; }
            set
            {
                this.closeButtonOverlayMode = value;
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Whether the + button shows after the tabs. It raises AddTabButtonClick, where a new tab is usually added.")]
        [DefaultValue(true)]
        public bool IsAddTabButtonVisible
        {
            get { return this.isAddTabButtonVisible; }
            set
            {
                this.isAddTabButtonVisible = value;
                this.OnItemChanged();
            }
        }


        [Category("Behavior")]
        [Description("Whether tabs can be dragged into another order.")]
        [DefaultValue(true)]
        public bool CanReorderTabs
        {
            get { return this.canReorderTabs; }
            set { this.canReorderTabs = value; }
        }


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public TabViewColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.TabText; }
        }


        /* A tab drawn as if the pointer were over it, for previews and screenshots. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public LightTabViewItem ForcedHotItem
        {
            get { return this.forcedHotItem; }
            set
            {
                this.forcedHotItem = value;
                this.Invalidate();
            }
        }


        [Category("Behavior")]
        public event EventHandler SelectedIndexChanged;


        /* Raised when the close button of a tab or Ctrl+F4 asks to close it. The tab closes unless Cancel is set. */
        [Category("Action")]
        public event EventHandler<TabViewTabCloseRequestedEventArgs> TabCloseRequested;


        [Category("Action")]
        public event EventHandler AddTabButtonClick;


        /* Raised when a tab was dragged into another place. */
        [Category("Action")]
        public event EventHandler TabReordered;


        public LightTabView()
        {
            SetStyle(ControlStyles.Selectable, true);
            SetStyle(ControlStyles.ContainerControl, true);
            this.tabItems = new LightTabViewItemCollection(this);
            this.colors.Changed += TabViewColors_Changed;
        }


        protected override Size DefaultSize
        {
            get { return new Size(400, 300); }
        }


        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = this.SelectedIndexChanged;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnTabCloseRequested(TabViewTabCloseRequestedEventArgs e)
        {
            EventHandler<TabViewTabCloseRequestedEventArgs> handler = this.TabCloseRequested;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnAddTabButtonClick(EventArgs e)
        {
            EventHandler handler = this.AddTabButtonClick;
            if (handler != null)
                handler(this, e);
        }


        protected virtual void OnTabReordered(EventArgs e)
        {
            EventHandler handler = this.TabReordered;
            if (handler != null)
                handler(this, e);
        }


        private void TabViewColors_Changed(object sender, EventArgs e)
        {
            foreach (LightTabViewItem item in this.tabItems)
                item.ApplyColors();

            this.Invalidate();
        }


        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();

            foreach (LightTabViewItem item in this.tabItems)
                item.ApplyColors();
        }


        /* The background of the pages and of the selected tab, the third WinUI background over whatever is behind the tab view. */
        internal Color ContentColor
        {
            get
            {
                Color theme = Theme.Palette.SolidBackgroundTertiary;
                return Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.IsEnabled), theme), this.SurfaceColor);
            }
        }


        /* Closes a tab the way its close button does: TabCloseRequested first, then the tab is removed and disposed. */
        public bool CloseTab(LightTabViewItem item)
        {
            if (item == null || item.Parent != this)
                return false;

            TabViewTabCloseRequestedEventArgs args = new TabViewTabCloseRequestedEventArgs(item);
            this.OnTabCloseRequested(args);
            if (args.Cancel || item.Parent != this)
                return false;

            this.Controls.Remove(item);
            item.Dispose();
            return true;
        }






        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);

            LightTabViewItem item = e.Control as LightTabViewItem;
            if (item == null)
                return;

            item.ApplyColors();

            if (this.selectedItem == null)
                this.SelectedItem = item;
            else
                this.UpdatePages();

            this.OnItemChanged();
        }


        /* A removed selected tab hands the selection to the tab after it, or before it when it was the last. */
        protected override void OnControlRemoved(ControlEventArgs e)
        {
            base.OnControlRemoved(e);

            LightTabViewItem item = e.Control as LightTabViewItem;
            if (item == null)
                return;

            item.Visible = true;

            if (this.hotItem == item)
                this.hotItem = null;

            if (item == this.selectedItem)
            {
                List<LightTabViewItem> items = this.tabItems.ToList();
                this.selectedItem = null;
                LightTabViewItem next = items.Count == 0 ? null : items[Math.Min(items.Count - 1, Math.Max(0, this.lastSelectedIndex))];
                this.SelectedItem = next;

                if (next == null)
                    this.OnSelectedIndexChanged(EventArgs.Empty);
            }

            this.OnItemChanged();
        }


        private int lastSelectedIndex = 0;


        /* Only the selected page shows, filling the area below the tabs inside the outline. */
        private void UpdatePages()
        {
            Rectangle content = this.PageBounds;
            this.lastSelectedIndex = Math.Max(0, this.SelectedIndex);

            foreach (LightTabViewItem item in this.tabItems)
            {
                item.Bounds = content;
                item.Visible = item == this.selectedItem;
            }
        }


        internal void OnItemChanged()
        {
            this.ClampScroll();
            this.EnsureTabVisible(this.selectedItem);
            this.Invalidate();
        }


        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            this.UpdatePages();
            this.ClampScroll();
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.OnItemChanged();
        }






        private int StripHeight
        {
            get { return this.DipInt(40); }
        }


        private Rectangle ContentBounds
        {
            get { return new Rectangle(0, this.StripHeight, this.Width, Math.Max(0, this.Height - this.StripHeight)); }
        }


        private Rectangle PageBounds
        {
            get
            {
                int border = Math.Max(1, (int)Math.Floor(this.ScaleFactor));
                Rectangle content = this.ContentBounds;
                return new Rectangle(content.X + border, content.Y + border, Math.Max(0, content.Width - border * 2), Math.Max(0, content.Height - border * 2));
            }
        }


        private int TabTop
        {
            get { return this.DipInt(8); }
        }


        private int TabHeight
        {
            get { return this.StripHeight - this.TabTop; }
        }


        private int StripInset
        {
            get { return this.DipInt(8); }
        }


        private int ButtonWidth
        {
            get { return this.DipInt(32); }
        }


        private int ScrollButtonWidth
        {
            get { return this.DipInt(24); }
        }


        private int TabNaturalWidth(LightTabViewItem item)
        {
            int width = this.DipInt(12) + Rendering.MeasureText(item.Text, this.Font).Width + this.DipInt(12);
            if (item.Image != null)
                width += this.DipInt(16 + 8);

            if (item.IsClosable)
                width += this.DipInt(28);

            return Math.Max(this.DipInt(48), width);
        }


        /* Width of every tab before scrolling: Equal splits the room between them within 100 and 240 pixels. */
        private List<int> GetTabWidths(int room)
        {
            List<LightTabViewItem> items = this.tabItems.ToList();
            if (this.tabWidthMode == TabViewWidthMode.SizeToContent)
                return items.Select(item => Math.Min(this.DipInt(240), this.TabNaturalWidth(item))).ToList();

            int count = Math.Max(1, items.Count);
            int width = Math.Max(this.DipInt(100), Math.Min(this.DipInt(240), room / count));
            return items.Select(item => width).ToList();
        }


        /* Room for the tabs between the inset, the + button and, when the tabs don't fit, the scroll buttons. */
        private void GetStripRoom(out int left, out int right, out bool isOverflowing)
        {
            left = this.StripInset;
            right = this.Width - this.StripInset - (this.isAddTabButtonVisible ? this.ButtonWidth + this.DipInt(4) : 0);
            int total = this.GetTabWidths(right - left).Sum();
            isOverflowing = total > right - left;

            if (isOverflowing)
            {
                left += this.ScrollButtonWidth;
                right -= this.ScrollButtonWidth;
            }
        }


        private List<TabLayout> GetLayout()
        {
            int left;
            int right;
            bool isOverflowing;
            this.GetStripRoom(out left, out right, out isOverflowing);

            List<LightTabViewItem> items = this.tabItems.ToList();
            List<int> widths = this.GetTabWidths(right - left);
            List<TabLayout> layout = new List<TabLayout>();
            int x = left - this.scrollOffset;
            int closeSize = this.DipInt(24);

            for (int i = 0; i < items.Count; i++)
            {
                Rectangle bounds = new Rectangle(x, this.TabTop, widths[i], this.TabHeight);
                if (items[i] == this.pressedItem && this.isDraggingTab)
                    bounds.Offset(this.dragOffset, 0);

                Rectangle close = items[i].IsClosable
                    ? new Rectangle(bounds.Right - this.DipInt(4) - closeSize, bounds.Y + (bounds.Height - closeSize) / 2, closeSize, closeSize)
                    : Rectangle.Empty;

                layout.Add(new TabLayout { Item = items[i], Bounds = this.Mirror(bounds), CloseBounds = this.Mirror(close) });
                x += widths[i];
            }

            return layout;
        }


        /* The tabs end where the + button starts, also when they're scrolled. */
        private Rectangle TabsClip
        {
            get
            {
                int left;
                int right;
                bool isOverflowing;
                this.GetStripRoom(out left, out right, out isOverflowing);
                return this.Mirror(new Rectangle(left, 0, Math.Max(0, right - left), this.StripHeight + 1));
            }
        }


        private Rectangle AddButtonBounds
        {
            get
            {
                if (this.isAddTabButtonVisible == false)
                    return Rectangle.Empty;

                int left;
                int right;
                bool isOverflowing;
                this.GetStripRoom(out left, out right, out isOverflowing);

                int total = this.GetTabWidths(right - left).Sum();
                int x = isOverflowing ? right + this.ScrollButtonWidth + this.DipInt(4) : left + total + this.DipInt(4);
                int height = this.DipInt(24);
                return this.Mirror(new Rectangle(x, this.TabTop + (this.TabHeight - height) / 2, this.ButtonWidth, height));
            }
        }


        private Rectangle GetScrollButtonBounds(bool isLeft)
        {
            int left;
            int right;
            bool isOverflowing;
            this.GetStripRoom(out left, out right, out isOverflowing);
            if (isOverflowing == false)
                return Rectangle.Empty;

            int height = this.DipInt(24);
            int x = isLeft ? left - this.ScrollButtonWidth : right;
            return this.Mirror(new Rectangle(x, this.TabTop + (this.TabHeight - height) / 2, this.ScrollButtonWidth, height));
        }


        private Rectangle Mirror(Rectangle bounds)
        {
            if (this.RightToLeft != RightToLeft.Yes || bounds.IsEmpty)
                return bounds;

            return new Rectangle(this.Width - bounds.Right, bounds.Y, bounds.Width, bounds.Height);
        }


        private int MaximumScroll
        {
            get
            {
                int left;
                int right;
                bool isOverflowing;
                this.GetStripRoom(out left, out right, out isOverflowing);
                return Math.Max(0, this.GetTabWidths(right - left).Sum() - (right - left));
            }
        }


        private void ClampScroll()
        {
            this.scrollOffset = Math.Max(0, Math.Min(this.MaximumScroll, this.scrollOffset));
        }


        private void EnsureTabVisible(LightTabViewItem item)
        {
            if (item == null)
                return;

            int left;
            int right;
            bool isOverflowing;
            this.GetStripRoom(out left, out right, out isOverflowing);

            List<int> widths = this.GetTabWidths(right - left);
            int index = this.tabItems.IndexOf(item);
            if (index < 0)
                return;

            int start = widths.Take(index).Sum();
            int end = start + widths[index];

            if (start < this.scrollOffset)
                this.scrollOffset = start;
            else if (end > this.scrollOffset + (right - left))
                this.scrollOffset = end - (right - left);

            this.ClampScroll();
        }


        private void ScrollBy(int delta)
        {
            this.scrollOffset += delta;
            this.ClampScroll();
            this.Invalidate();
        }


        private StripPart HitTest(Point point, out LightTabViewItem item)
        {
            item = null;

            if (this.AddButtonBounds.Contains(point))
                return StripPart.Add;

            if (this.GetScrollButtonBounds(true).Contains(point))
                return StripPart.ScrollLeft;

            if (this.GetScrollButtonBounds(false).Contains(point))
                return StripPart.ScrollRight;

            if (this.TabsClip.Contains(point) == false)
                return StripPart.None;

            foreach (TabLayout tab in this.GetLayout())
            {
                if (tab.Bounds.Contains(point) == false)
                    continue;

                item = tab.Item;
                return tab.CloseBounds.Contains(point) && this.IsCloseButtonShown(tab.Item) ? StripPart.Close : StripPart.Tab;
            }

            return StripPart.None;
        }


        private bool IsCloseButtonShown(LightTabViewItem item)
        {
            if (item.IsClosable == false)
                return false;

            if (this.closeButtonOverlayMode != TabViewCloseButtonOverlayMode.OnPointerOver)
                return true;

            return item == this.selectedItem || item == this.hotItem || item == this.forcedHotItem;
        }


        /* In Visual Studio the strip takes clicks to pick a tab, the designer keeps the rest. */
        internal bool IsInStrip(Point point)
        {
            return point.Y < this.StripHeight;
        }






        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (this.pressedPart == StripPart.Tab && this.pressedItem != null && this.canReorderTabs && this.DesignMode == false)
            {
                if (this.isDraggingTab == false && Math.Abs(e.X - this.pressX) >= SystemInformation.DragSize.Width)
                    this.isDraggingTab = true;

                if (this.isDraggingTab)
                {
                    this.DragTab(e.X);
                    return;
                }
            }

            LightTabViewItem item;
            StripPart part = this.HitTest(e.Location, out item);
            if (part != this.hotPart || item != this.hotItem)
            {
                this.hotPart = part;
                this.hotItem = item;
                this.Invalidate();
            }
        }


        /*
            * The dragged tab follows the pointer. Once its middle passes the middle of a neighbour, the two swap places in the order
            * and the pointer's starting point moves by the neighbour's width, so the tab stays under the pointer.
        */
        private void DragTab(int x)
        {
            this.dragOffset = x - this.pressX;
            List<TabLayout> layout = this.GetLayout();
            int index = layout.FindIndex(tab => tab.Item == this.pressedItem);
            int direction = this.RightToLeft == RightToLeft.Yes ? -1 : 1;

            if (index >= 0)
            {
                Rectangle dragged = layout[index].Bounds;
                int center = dragged.Left + dragged.Width / 2;
                int nextIndex = index + 1;
                int previousIndex = index - 1;

                if (nextIndex < layout.Count && (center - (layout[nextIndex].Bounds.Left + layout[nextIndex].Bounds.Width / 2)) * direction > 0)
                    this.MoveTab(layout[nextIndex], 1, direction);
                else if (previousIndex >= 0 && (center - (layout[previousIndex].Bounds.Left + layout[previousIndex].Bounds.Width / 2)) * direction < 0)
                    this.MoveTab(layout[previousIndex], -1, direction);
            }

            this.Invalidate();
        }


        private void MoveTab(TabLayout neighbour, int step, int direction)
        {
            List<LightTabViewItem> items = this.tabItems.ToList();
            int index = items.IndexOf(this.pressedItem);
            int target = index + step;
            this.Controls.SetChildIndex(this.pressedItem, this.Controls.GetChildIndex(items[target]));

            this.pressX += neighbour.Bounds.Width * step * direction;
            this.dragOffset -= neighbour.Bounds.Width * step * direction;
            this.hasReordered = true;
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotItem = null;
            this.hotPart = StripPart.None;
            this.Invalidate();
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (this.IsEnabled == false)
                return;

            LightTabViewItem item;
            StripPart part = this.HitTest(e.Location, out item);

            /* The middle button closes a tab, like in browsers. */
            if (e.Button == MouseButtons.Middle && item != null && item.IsClosable && this.DesignMode == false)
            {
                this.CloseTab(item);
                return;
            }

            if (e.Button != MouseButtons.Left)
                return;

            this.pressedPart = part;
            this.pressedItem = item;
            this.pressX = e.X;
            this.dragOffset = 0;
            this.isDraggingTab = false;
            this.hasReordered = false;

            if (part == StripPart.Tab)
                this.SelectedItem = item;
            else if (part == StripPart.ScrollLeft || part == StripPart.ScrollRight)
                this.ScrollBy((part == StripPart.ScrollLeft ? -1 : 1) * this.DipInt(100) * (this.RightToLeft == RightToLeft.Yes ? -1 : 1));

            this.Invalidate();
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button != MouseButtons.Left)
                return;

            LightTabViewItem item;
            StripPart part = this.HitTest(e.Location, out item);
            StripPart pressed = this.pressedPart;
            LightTabViewItem pressedTab = this.pressedItem;
            bool hasReordered = this.hasReordered;

            this.pressedPart = StripPart.None;
            this.pressedItem = null;
            this.isDraggingTab = false;
            this.dragOffset = 0;
            this.hasReordered = false;
            this.Invalidate();

            if (hasReordered)
                this.OnTabReordered(EventArgs.Empty);

            if (this.DesignMode || part != pressed)
                return;

            if (part == StripPart.Close && item == pressedTab)
                this.CloseTab(item);
            else if (part == StripPart.Add)
                this.OnAddTabButtonClick(EventArgs.Empty);
        }


        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (this.Capture == false && this.isDraggingTab)
            {
                this.isDraggingTab = false;
                this.dragOffset = 0;
                this.pressedPart = StripPart.None;
                this.pressedItem = null;
                this.Invalidate();
            }
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            if (this.IsInStrip(e.Location) && this.MaximumScroll > 0)
                this.ScrollBy(-Math.Sign(e.Delta) * this.DipInt(60));
        }


        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Home || keyData == Keys.End)
                return true;

            return base.IsInputKey(keyData);
        }


        /* With the strip focused, the arrows, Home and End move between the tabs, Delete closes one. */
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            int count = this.tabItems.Count;
            if (count == 0)
                return;

            int index = this.SelectedIndex;
            int forward = this.RightToLeft == RightToLeft.Yes ? -1 : 1;

            switch (e.KeyCode)
            {
                case Keys.Right:
                    this.SelectedIndex = Math.Max(0, Math.Min(count - 1, index + forward));
                    break;
                case Keys.Left:
                    this.SelectedIndex = Math.Max(0, Math.Min(count - 1, index - forward));
                    break;
                case Keys.Home:
                    this.SelectedIndex = 0;
                    break;
                case Keys.End:
                    this.SelectedIndex = count - 1;
                    break;
                case Keys.Delete:
                    if (this.selectedItem != null && this.selectedItem.IsClosable)
                        this.CloseTab(this.selectedItem);
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }


        /* Ctrl+Tab, Ctrl+Shift+Tab and Ctrl+F4 work anywhere inside the tab view, like in browsers and Visual Studio. */
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            int count = this.tabItems.Count;
            if (count > 0)
            {
                if (keyData == (Keys.Control | Keys.Tab))
                {
                    this.SelectedIndex = (this.SelectedIndex + 1) % count;
                    return true;
                }

                if (keyData == (Keys.Control | Keys.Shift | Keys.Tab))
                {
                    this.SelectedIndex = (this.SelectedIndex - 1 + count) % count;
                    return true;
                }

                if (keyData == (Keys.Control | Keys.F4) && this.selectedItem != null && this.selectedItem.IsClosable)
                {
                    this.CloseTab(this.selectedItem);
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }






        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            ColorState surfaceState = ColorStates.ForSurface(isEnabled);
            Color behind = this.SurfaceColor;
            Color strip = this.colors.StripFill.Resolve(surfaceState, Color.Transparent);
            Color stripSurface = Rendering.Compose(strip, behind);
            Color content = this.ContentColor;
            Color border = Rendering.Compose(this.colors.Border.Resolve(surfaceState, palette.CardStroke), content);
            int stroke = Math.Max(1, (int)Math.Floor(this.ScaleFactor));

            if (strip.A > 0)
            {
                using (SolidBrush brush = new SolidBrush(strip))
                {
                    graphics.FillRectangle(brush, 0, 0, this.Width, this.StripHeight);
                }
            }

            /* The pages' area with its outline, the selected tab is drawn over the top line and joins it. */
            Rectangle contentBounds = this.ContentBounds;
            using (SolidBrush brush = new SolidBrush(content))
            {
                graphics.FillRectangle(brush, contentBounds);
            }

            using (Pen pen = new Pen(border, stroke))
            {
                pen.Alignment = PenAlignment.Inset;
                graphics.DrawRectangle(pen, contentBounds.X, contentBounds.Y, contentBounds.Width - stroke, contentBounds.Height - stroke);
            }

            /* The feet of the selected tab reach a little past the tabs, unless the strip scrolls and the scroll buttons are there. */
            List<TabLayout> layout = this.GetLayout();
            Rectangle clip = this.TabsClip;
            int overhang = this.MaximumScroll > 0 ? 0 : this.DipInt(8);
            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(clip.X - overhang, clip.Y, clip.Width + overhang * 2, clip.Height + stroke), CombineMode.Intersect);

            TabLayout selected = null;
            for (int i = 0; i < layout.Count; i++)
            {
                if (layout[i].Item == this.selectedItem)
                {
                    selected = layout[i];
                    continue;
                }

                this.PaintTab(graphics, layout[i], false, stripSurface);

                /* A divider after a tab when neither it nor the next one is selected or under the pointer. */
                TabLayout next = i + 1 < layout.Count ? layout[i + 1] : null;
                bool isQuiet = this.IsHot(layout[i].Item) == false && (next == null || (next.Item != this.selectedItem && this.IsHot(next.Item) == false));
                if (isQuiet && next != null)
                {
                    int height = this.DipInt(16);
                    int x = this.RightToLeft == RightToLeft.Yes ? layout[i].Bounds.Left : layout[i].Bounds.Right - stroke;
                    using (SolidBrush brush = new SolidBrush(Rendering.Compose(palette.DividerStroke, stripSurface)))
                    {
                        graphics.FillRectangle(brush, x, layout[i].Bounds.Y + (layout[i].Bounds.Height - height) / 2, stroke, height);
                    }
                }
            }

            if (selected != null)
                this.PaintTab(graphics, selected, true, content);

            graphics.Restore(state);

            this.PaintStripButton(graphics, StripPart.ScrollLeft, this.GetScrollButtonBounds(true), stripSurface);
            this.PaintStripButton(graphics, StripPart.ScrollRight, this.GetScrollButtonBounds(false), stripSurface);
            this.PaintStripButton(graphics, StripPart.Add, this.AddButtonBounds, stripSurface);

            if (this.IsFocusVisible && selected != null)
                Rendering.DrawFocusVisual(graphics, RectangleF.Inflate(selected.Bounds, -this.Dip(2f), -this.Dip(2f)), this.Dip(Rendering.ControlCornerRadius), this.ScaleFactor);
        }


        private bool IsHot(LightTabViewItem item)
        {
            return item != null && (item == this.hotItem || item == this.forcedHotItem);
        }


        /*
            * The selected tab has the pages' color, rounded top corners and small outward curves at its feet that flow into the pages,
            * outlined on every side but the bottom. Other tabs only get a rounded fill under the pointer.
        */
        private void PaintTab(Graphics graphics, TabLayout tab, bool isSelected, Color background)
        {
            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            bool isHot = this.IsHot(tab.Item) && this.hotPart != StripPart.Close;
            bool isPressed = tab.Item == this.pressedItem && this.pressedPart == StripPart.Tab;
            Rectangle bounds = tab.Bounds;
            float top = this.Dip(Rendering.OverlayCornerRadius);
            float foot = this.Dip(4f);
            float stroke = Math.Max(1f, (float)Math.Floor(this.ScaleFactor));
            ColorState itemState = ColorStates.ForItem(isEnabled, isSelected, isPressed, isHot);
            Color fill;

            if (isSelected)
            {
                fill = background;
                using (GraphicsPath shape = CreateSelectedTabPath(bounds, top, foot, true))
                using (GraphicsPath outline = CreateSelectedTabPath(bounds, top, foot, false))
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(Rendering.Compose(this.colors.Border.Resolve(ColorStates.ForSurface(isEnabled), palette.CardStroke), fill), stroke))
                {
                    graphics.FillPath(brush, shape);
                    graphics.DrawPath(pen, outline);
                }
            }
            else
            {
                Color theme = isEnabled == false ? Color.Transparent : isPressed ? palette.SubtleFillTertiary : isHot ? palette.SubtleFillSecondary : Color.Transparent;
                Color tabFill = this.colors.TabFill.Resolve(itemState, theme);
                RectangleF area = new RectangleF(bounds.X + stroke, bounds.Y + this.Dip(2f), bounds.Width - stroke * 2f, bounds.Height - this.Dip(4f));
                Rendering.FillRoundedRectangle(graphics, tabFill, area, this.Dip(Rendering.ControlCornerRadius));
                fill = Rendering.Compose(tabFill, background);
            }

            /* Picture, text and close button, mirrored for right to left. */
            bool isRightToLeft = this.RightToLeft == RightToLeft.Yes;
            int x = isRightToLeft ? bounds.Right - this.DipInt(12) : bounds.Left + this.DipInt(12);
            Image image = tab.Item.Image;

            if (image != null)
            {
                int size = this.DipInt(16);
                Rectangle imageBounds = new Rectangle(isRightToLeft ? x - size : x, bounds.Y + (bounds.Height - size) / 2, size, size);
                if (isEnabled)
                    graphics.DrawImage(image, imageBounds);
                else
                    ControlPaint.DrawImageDisabled(graphics, image, imageBounds.X, imageBounds.Y, fill);

                x += (size + this.DipInt(8)) * (isRightToLeft ? -1 : 1);
            }

            bool hasClose = this.IsCloseButtonShown(tab.Item);
            int end = hasClose ? (isRightToLeft ? tab.CloseBounds.Right + this.DipInt(4) : tab.CloseBounds.Left - this.DipInt(4)) : (isRightToLeft ? bounds.Left + this.DipInt(12) : bounds.Right - this.DipInt(12));
            Rectangle textBounds = isRightToLeft ? new Rectangle(end, bounds.Y, Math.Max(0, x - end), bounds.Height) : new Rectangle(x, bounds.Y, Math.Max(0, end - x), bounds.Height);
            Color themeText = isEnabled == false ? palette.TextDisabled : isSelected || isHot ? palette.TextPrimary : palette.TextSecondary;
            Color text = this.colors.TabText.Resolve(itemState, this.GetTextColor(themeText));
            TextFormatFlags alignment = isRightToLeft ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left;
            Rendering.DrawText(graphics, tab.Item.Text, this.Font, textBounds, Rendering.Compose(text, fill), fill, alignment | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if (hasClose)
            {
                bool isCloseHot = this.hotPart == StripPart.Close && this.hotItem == tab.Item;
                bool isClosePressed = isCloseHot && this.pressedPart == StripPart.Close && this.pressedItem == tab.Item;
                Color closeFill = isEnabled == false ? Color.Transparent : isClosePressed ? palette.SubtleFillTertiary : isCloseHot ? palette.SubtleFillSecondary : Color.Transparent;
                Rendering.FillRoundedRectangle(graphics, closeFill, tab.CloseBounds, this.Dip(Rendering.ControlCornerRadius));

                ColorState glyphState = ColorStates.ForButton(isEnabled, isClosePressed, isCloseHot);
                Color glyph = this.colors.Glyph.Resolve(glyphState, isEnabled ? (isClosePressed ? palette.TextTertiary : palette.TextSecondary) : palette.TextDisabled);
                PointF center = new PointF(tab.CloseBounds.X + tab.CloseBounds.Width / 2f, tab.CloseBounds.Y + tab.CloseBounds.Height / 2f);
                Rendering.DrawCross(graphics, center, this.Dip(8f), Rendering.Compose(glyph, Rendering.Compose(closeFill, fill)), this.Dip(1f));
            }
        }


        private static GraphicsPath CreateSelectedTabPath(Rectangle bounds, float top, float foot, bool isClosed)
        {
            float x = bounds.X;
            float y = bounds.Y;
            float right = bounds.Right;
            float bottom = bounds.Bottom;
            top = Math.Min(top, Math.Min(bounds.Width / 2f, bounds.Height / 2f));

            GraphicsPath path = new GraphicsPath();
            path.AddArc(x - foot * 2f, bottom - foot * 2f, foot * 2f, foot * 2f, 90f, -90f);
            path.AddArc(x, y, top * 2f, top * 2f, 180f, 90f);
            path.AddArc(right - top * 2f, y, top * 2f, top * 2f, 270f, 90f);
            path.AddArc(right, bottom - foot * 2f, foot * 2f, foot * 2f, 180f, -90f);

            /* The fill reaches a pixel into the pages, so it covers their top line under the tab. */
            if (isClosed)
            {
                path.AddLine(right + foot, bottom + 1f, x - foot, bottom + 1f);
                path.CloseFigure();
            }

            return path;
        }


        /* The + button and the scroll chevrons: subtle buttons that fill under the pointer. */
        private void PaintStripButton(Graphics graphics, StripPart part, Rectangle bounds, Color background)
        {
            if (bounds.IsEmpty)
                return;

            Palette palette = this.Palette;
            bool isEnabled = this.IsEnabled;
            bool isHot = this.hotPart == part;
            bool isPressed = isHot && this.pressedPart == part;
            Color fill = isEnabled == false ? Color.Transparent : isPressed ? palette.SubtleFillTertiary : isHot ? palette.SubtleFillSecondary : Color.Transparent;
            Rendering.FillRoundedRectangle(graphics, fill, bounds, this.Dip(Rendering.ControlCornerRadius));

            ColorState state = ColorStates.ForButton(isEnabled, isPressed, isHot);
            Color glyph = this.colors.Glyph.Resolve(state, isEnabled ? (isPressed ? palette.TextTertiary : palette.TextSecondary) : palette.TextDisabled);
            glyph = Rendering.Compose(glyph, Rendering.Compose(fill, background));
            PointF center = new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);

            if (part == StripPart.Add)
            {
                float half = this.Dip(5f);
                using (Pen pen = new Pen(glyph, this.Dip(1.2f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    graphics.DrawLine(pen, center.X - half, center.Y, center.X + half, center.Y);
                    graphics.DrawLine(pen, center.X, center.Y - half, center.X, center.Y + half);
                }

                return;
            }

            bool pointsLeft = (part == StripPart.ScrollLeft) != (this.RightToLeft == RightToLeft.Yes);
            Rendering.DrawChevron(graphics, center, this.Dip(10f), pointsLeft ? ChevronDirection.Left : ChevronDirection.Right, glyph, this.Dip(1.2f));
        }
    }






    /*
        * Visual Studio: clicks on the strip pick a tab, only pages can be dropped on the tab view,
        * and the smart tag and the context menu add and remove tabs.
    */
    internal sealed class LightTabViewDesigner : ParentControlDesigner
    {
        private DesignerVerbCollection verbs = null;


        private LightTabView TabView
        {
            get { return (LightTabView)this.Control; }
        }


        public override DesignerVerbCollection Verbs
        {
            get
            {
                if (this.verbs == null)
                {
                    this.verbs = new DesignerVerbCollection();
                    this.verbs.Add(new DesignerVerb("Add tab", AddTab_Click));
                    this.verbs.Add(new DesignerVerb("Remove tab", RemoveTab_Click));
                }

                return this.verbs;
            }
        }


        public override bool CanParent(Control control)
        {
            return control is LightTabViewItem;
        }


        protected override bool GetHitTest(Point point)
        {
            return this.TabView.IsInStrip(this.TabView.PointToClient(point));
        }


        public override void InitializeNewComponent(IDictionary defaultValues)
        {
            base.InitializeNewComponent(defaultValues);
            this.AddTab();
            this.AddTab();
        }


        private void AddTab_Click(object sender, EventArgs e)
        {
            this.AddTab();
        }


        private void AddTab()
        {
            IDesignerHost host = (IDesignerHost)this.GetService(typeof(IDesignerHost));
            if (host == null)
                return;

            using (DesignerTransaction transaction = host.CreateTransaction("Add tab"))
            {
                MemberDescriptor controls = TypeDescriptor.GetProperties(this.TabView)["Controls"];
                this.RaiseComponentChanging(controls);

                LightTabViewItem item = (LightTabViewItem)host.CreateComponent(typeof(LightTabViewItem));
                item.Text = "Tab " + (this.TabView.TabItems.Count + 1);
                this.TabView.Controls.Add(item);
                this.TabView.SelectedItem = item;

                this.RaiseComponentChanged(controls, null, null);
                transaction.Commit();
            }
        }


        private void RemoveTab_Click(object sender, EventArgs e)
        {
            LightTabViewItem item = this.TabView.SelectedItem;
            IDesignerHost host = (IDesignerHost)this.GetService(typeof(IDesignerHost));
            if (item == null || host == null)
                return;

            using (DesignerTransaction transaction = host.CreateTransaction("Remove tab"))
            {
                MemberDescriptor controls = TypeDescriptor.GetProperties(this.TabView)["Controls"];
                this.RaiseComponentChanging(controls);
                host.DestroyComponent(item);
                this.RaiseComponentChanged(controls, null, null);
                transaction.Commit();
            }
        }
    }
}
