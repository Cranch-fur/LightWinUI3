using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

using LightWinUI3.Native;






namespace LightWinUI3
{
    /* ListView whose details view is drawn in the WinUI look, the other views keep native drawing in theme colors. */
    [ToolboxBitmap(typeof(ListView))]
    public class LightListView : ListView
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

        private ListViewItem hotItem = null;
        private readonly ListViewColors colors = new ListViewColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ListViewColors Colors
        {
            get { return this.colors; }
        }


        public LightListView()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            this.OwnerDraw = true;
            this.View = View.Details;
            this.FullRowSelect = true;
            this.BorderStyle = BorderStyle.None;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Theme.Changed -= Theme_Changed;

            base.Dispose(disposing);
        }


        private float ScaleFactor
        {
            get { return this.DeviceDpi / 96f; }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.ApplyNativeTheme();
            this.Invalidate();
        }


        private void ApplyColors()
        {
            Color surface = Rendering.GetSurfaceColor(this.Parent);
            this.BackColor = Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.Enabled), surface), surface);
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.BackColor);
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.Invalidate();
        }


        /* The header control is a separate window, "DarkMode_ItemsView" darkens the area right of the last column. */
        private void ApplyNativeTheme()
        {
            if (this.IsHandleCreated == false)
                return;

            Theme.ApplyNativeTheme(this);
            IntPtr header = USER32.SendMessage(this.Handle, USER32.LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
            Theme.ApplyNativeTheme(header, Theme.IsDark ? "DarkMode_ItemsView" : "ItemsView");
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ApplyNativeTheme();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            ListViewItem item = this.GetItemAt(e.X, e.Y);
            if (item == this.hotItem)
                return;

            if (this.hotItem != null && this.hotItem.ListView == this)
                this.Invalidate(this.hotItem.Bounds);

            this.hotItem = item;

            if (item != null)
                this.Invalidate(item.Bounds);
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            if (this.hotItem != null && this.hotItem.ListView == this)
                this.Invalidate(this.hotItem.Bounds);

            this.hotItem = null;
        }


        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            Palette palette = Theme.Palette;
            Color surface = this.BackColor;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }

            ColorState colorState = ColorStates.ForSurface(this.Enabled);
            using (Pen pen = new Pen(Rendering.Compose(this.colors.Divider.Resolve(colorState, palette.DividerStroke), surface)))
            {
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }

            int padding = (int)Math.Round(12 * this.ScaleFactor);
            Rectangle textRect = new Rectangle(e.Bounds.X + padding, e.Bounds.Y, e.Bounds.Width - padding * 2, e.Bounds.Height);
            Rendering.DrawText(e.Graphics, e.Header.Text, this.Font, textRect, this.colors.HeaderText.Resolve(colorState, palette.TextSecondary), surface, GetAlignmentFlags(e.Header.TextAlign) | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }


        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            if (this.View != View.Details)
            {
                e.DrawDefault = true;
                return;
            }

            Graphics graphics = e.Graphics;
            float scale = this.ScaleFactor;
            Color surface = this.BackColor;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, e.Bounds);
            }

            Rendering.Prepare(graphics);
            bool isSelected = e.Item.Selected;
            bool isHot = e.Item == this.hotItem;
            RectangleF row = new RectangleF(e.Bounds.X + 4f * scale, e.Bounds.Y + 1f * scale, e.Bounds.Width - 8f * scale, e.Bounds.Height - 2f * scale);

            Rendering.FillRoundedRectangle(graphics, Glyphs.GetItemFill(isSelected, isHot, false, this.Enabled, this.colors.ItemFill), row, Rendering.ControlCornerRadius * scale);

            if (isSelected)
                Glyphs.DrawSelectionIndicator(graphics, row, this.Enabled, scale, this.colors.Indicator);
        }


        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            if (this.View != View.Details)
            {
                e.DrawDefault = true;
                return;
            }

            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            bool isHot = e.Item == this.hotItem;
            Color background = Rendering.Compose(Glyphs.GetItemFill(e.Item.Selected, isHot, false, this.Enabled, this.colors.ItemFill), this.BackColor);
            Color text = this.Enabled == false ? palette.TextDisabled : e.ColumnIndex == 0 ? palette.TextPrimary : palette.TextSecondary;
            text = Glyphs.GetItemText(text, e.Item.Selected, isHot, false, this.Enabled, this.colors.ItemText);

            int padding = (int)Math.Round(12 * scale);
            Rectangle textRect = new Rectangle(e.Bounds.X + padding, e.Bounds.Y, Math.Max(0, e.Bounds.Width - padding * 2), e.Bounds.Height);
            HorizontalAlignment align = e.Header != null ? e.Header.TextAlign : HorizontalAlignment.Left;

            Rendering.DrawText(e.Graphics, e.SubItem.Text, this.Font, textRect, text, background, GetAlignmentFlags(align) | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }


        private static TextFormatFlags GetAlignmentFlags(HorizontalAlignment align)
        {
            if (align == HorizontalAlignment.Center)
                return TextFormatFlags.HorizontalCenter;

            return align == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left;
        }
    }






    /* TreeView with WinUI rows: rounded selection, accent indicator and chevrons instead of plus signs. */
    [ToolboxBitmap(typeof(TreeView))]
    public class LightTreeView : TreeView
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

        private readonly TreeViewColors colors = new TreeViewColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public TreeViewColors Colors
        {
            get { return this.colors; }
        }


        public LightTreeView()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            this.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            this.FullRowSelect = true;
            this.HotTracking = true;
            this.ShowLines = false;
            this.BorderStyle = BorderStyle.None;
            this.ItemHeight = 32;
            this.Indent = 20;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Theme.Changed -= Theme_Changed;

            base.Dispose(disposing);
        }


        private float ScaleFactor
        {
            get { return this.DeviceDpi / 96f; }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            Theme.ApplyNativeTheme(this);
            this.Invalidate();
        }


        private void ApplyColors()
        {
            Color surface = Rendering.GetSurfaceColor(this.Parent);
            this.BackColor = Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.Enabled), surface), surface);
            this.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, this.BackColor);
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.Invalidate();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ItemHeight = (int)Math.Round(32 * this.ScaleFactor);
            this.Indent = (int)Math.Round(20 * this.ScaleFactor);
            Theme.ApplyNativeTheme(this);
        }


        protected override void OnDrawNode(DrawTreeNodeEventArgs e)
        {
            if (e.Bounds.Height <= 0)
                return;

            Graphics graphics = e.Graphics;
            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            Color surface = this.BackColor;
            Rectangle rowBounds = new Rectangle(0, e.Bounds.Y, this.ClientSize.Width, e.Bounds.Height);

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, rowBounds);
            }

            Rendering.Prepare(graphics);
            bool isSelected = (e.State & TreeNodeStates.Selected) != 0;
            bool isHot = (e.State & TreeNodeStates.Hot) != 0;
            bool isEnabled = this.Enabled;
            RectangleF row = new RectangleF(4f * scale, rowBounds.Y + 2f * scale, rowBounds.Width - 8f * scale, rowBounds.Height - 4f * scale);

            Color fill = Glyphs.GetItemFill(isSelected, isHot, false, isEnabled, this.colors.ItemFill);
            Rendering.FillRoundedRectangle(graphics, fill, row, Rendering.ControlCornerRadius * scale);

            if (isSelected)
                Glyphs.DrawSelectionIndicator(graphics, row, isEnabled, scale, this.colors.Indicator);

            /* The chevron sits where the native plus/minus button is, so clicking it still expands the node. */
            Color background = Rendering.Compose(fill, surface);
            int level = this.ShowRootLines ? e.Node.Level + 1 : e.Node.Level;
            float glyphCenter = (level - 0.5f) * this.Indent + 6f * scale;

            if (e.Node.Nodes.Count > 0 && level > 0)
            {
                PointF center = new PointF(glyphCenter, rowBounds.Y + rowBounds.Height / 2f);
                Rendering.DrawChevron(graphics, center, 8f * scale, e.Node.IsExpanded ? ChevronDirection.Down : ChevronDirection.Right, Rendering.Compose(this.colors.Glyph.Resolve(ColorStates.ForSurface(isEnabled), isEnabled ? palette.TextSecondary : palette.TextDisabled), background), 1.2f * scale);
            }

            int textX = (int)(level * this.Indent + 10f * scale);
            Rectangle textRect = new Rectangle(textX, rowBounds.Y, Math.Max(0, rowBounds.Width - textX - (int)(8 * scale)), rowBounds.Height);
            Color text = Glyphs.GetItemText(isEnabled ? palette.TextPrimary : palette.TextDisabled, isSelected, isHot, false, isEnabled, this.colors.ItemText);
            Rendering.DrawText(graphics, e.Node.Text, e.Node.NodeFont ?? this.Font, textRect, text, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }






    /* DataGridView restyled through its own style properties, so every feature of the grid keeps working. */
    [ToolboxBitmap(typeof(DataGridView))]
    public class LightDataGridView : DataGridView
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

        private readonly DataGridViewColors colors = new DataGridViewColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public DataGridViewColors Colors
        {
            get { return this.colors; }
        }


        public LightDataGridView()
        {
            this.colors.Changed += Colors_Changed;
            this.BorderStyle = BorderStyle.None;
            this.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            this.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            this.RowHeadersVisible = false;
            this.EnableHeadersVisualStyles = false;
            this.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.ColumnHeadersHeight = 36;
            this.RowTemplate.Height = 32;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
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
            this.ApplyNativeTheme();
            this.Invalidate();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ApplyNativeTheme();
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.Invalidate();
        }


        /* The grid's scroll bars are separate native windows. */
        private void ApplyNativeTheme()
        {
            Theme.ApplyNativeTheme(this.HorizontalScrollBar);
            Theme.ApplyNativeTheme(this.VerticalScrollBar);
        }


        private void ApplyColors()
        {
            Palette palette = Theme.Palette;
            ColorState colorState = ColorStates.ForSurface(this.Enabled);
            Color parent = Rendering.GetSurfaceColor(this.Parent);
            Color surface = Rendering.Compose(this.colors.Fill.Resolve(colorState, parent), parent);
            Color selection = Rendering.Compose(this.colors.SelectionFill.Resolve(colorState, palette.SubtleFillSecondary), surface);
            Color text = Rendering.Compose(this.colors.Text.Resolve(colorState, palette.TextPrimary), surface);
            Color selectionText = Rendering.Compose(this.colors.SelectionText.Resolve(colorState, palette.TextPrimary), selection);
            Color headerText = Rendering.Compose(this.colors.HeaderText.Resolve(colorState, palette.TextSecondary), parent);

            this.BackgroundColor = parent;
            this.GridColor = Rendering.Compose(this.colors.Grid.Resolve(colorState, palette.DividerStroke), surface);

            this.DefaultCellStyle.BackColor = surface;
            this.DefaultCellStyle.ForeColor = text;
            this.DefaultCellStyle.SelectionBackColor = selection;
            this.DefaultCellStyle.SelectionForeColor = selectionText;
            this.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

            this.ColumnHeadersDefaultCellStyle.BackColor = parent;
            this.ColumnHeadersDefaultCellStyle.ForeColor = headerText;
            this.ColumnHeadersDefaultCellStyle.SelectionBackColor = parent;
            this.ColumnHeadersDefaultCellStyle.SelectionForeColor = headerText;
            this.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

            this.RowHeadersDefaultCellStyle.BackColor = surface;
            this.RowHeadersDefaultCellStyle.ForeColor = text;
            this.RowHeadersDefaultCellStyle.SelectionBackColor = selection;
            this.RowHeadersDefaultCellStyle.SelectionForeColor = selectionText;
        }
    }






    /* TabControl with WinUI style tabs: plain text headers and an accent line under the selected one. */
    [ToolboxBitmap(typeof(TabControl))]
    public class LightTabControl : TabControl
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

        private int hotIndex = -1;
        private readonly TabControlColors colors = new TabControlColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public TabControlColors Colors
        {
            get { return this.colors; }
        }


        public LightTabControl()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.Padding = new Point(14, 8);
            Theme.Changed += Theme_Changed;
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Theme.Changed -= Theme_Changed;

            base.Dispose(disposing);
        }


        private float ScaleFactor
        {
            get { return this.DeviceDpi / 96f; }
        }


        private Color Surface
        {
            get { return Rendering.GetSurfaceColor(this.Parent); }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyPageColors();
            this.Invalidate();
        }


        /* Controls on the pages compose their colors over the page, so the whole theme is applied again. */
        private void Colors_Changed(object sender, EventArgs e)
        {
            Theme.Refresh();
        }


        private void ApplyPageColors()
        {
            Color surface = this.Surface;
            Color page = Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.Enabled), surface), surface);

            foreach (TabPage tabPage in this.TabPages)
            {
                tabPage.UseVisualStyleBackColor = false;
                tabPage.BackColor = page;
                tabPage.ForeColor = Rendering.Compose(Theme.Palette.TextPrimary, page);
            }
        }


        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            this.ApplyPageColors();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyPageColors();
        }


        private int HeaderHeight
        {
            get { return this.TabCount > 0 ? this.GetTabRect(0).Bottom + (int)Math.Round(4 * this.ScaleFactor) : this.ItemSize.Height; }
        }


        /* Pages fill everything under the tab headers, without the native 3D border. */
        public override Rectangle DisplayRectangle
        {
            get
            {
                int header = this.HeaderHeight;
                return new Rectangle(0, header, this.Width, Math.Max(0, this.Height - header));
            }
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int index = -1;
            for (int i = 0; i < this.TabCount; i++)
            {
                if (this.GetTabRect(i).Contains(e.Location))
                    index = i;
            }

            if (index != this.hotIndex)
            {
                this.hotIndex = index;
                this.Invalidate(new Rectangle(0, 0, this.Width, this.HeaderHeight));
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.hotIndex = -1;
            this.Invalidate(new Rectangle(0, 0, this.Width, this.HeaderHeight));
        }


        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            this.Invalidate();
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            Color surface = this.Surface;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, this.ClientRectangle);
            }

            Rendering.Prepare(graphics);

            for (int i = 0; i < this.TabCount; i++)
            {
                Rectangle tab = this.GetTabRect(i);
                bool isSelected = i == this.SelectedIndex;
                bool isHot = i == this.hotIndex;

                RectangleF item = new RectangleF(tab.X + 2f * scale, tab.Y + 2f * scale, tab.Width - 4f * scale, tab.Height - 4f * scale);
                ColorState tabState = ColorStates.ForItem(this.Enabled, isSelected, false, isHot);
                Color fill = this.colors.TabFill.Resolve(tabState, this.Enabled && isHot && isSelected == false ? palette.SubtleFillSecondary : Color.Transparent);
                Rendering.FillRoundedRectangle(graphics, fill, item, Rendering.ControlCornerRadius * scale);

                Color text = this.colors.TabText.Resolve(tabState, this.Enabled == false ? palette.TextDisabled : isSelected || isHot ? palette.TextPrimary : palette.TextSecondary);
                Font font = isSelected ? ResourceFonts.Resolve(this, Typography.GetFont(TextStyle.BodyStrong)) : this.Font;
                Rendering.DrawText(graphics, this.TabPages[i].Text, font, tab, text, Rendering.Compose(fill, surface), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

                if (isSelected)
                {
                    float width = 16f * scale;
                    float height = 3f * scale;
                    RectangleF indicator = new RectangleF(tab.X + (tab.Width - width) / 2f, tab.Bottom - height - 1f * scale, width, height);
                    Rendering.FillRoundedRectangle(graphics, this.colors.Indicator.Resolve(ColorStates.ForSurface(this.Enabled), this.Enabled ? palette.AccentDefault : palette.AccentDisabled), indicator, height / 2f);
                }

                if (isSelected && this.Focused && this.ShowFocusCues)
                    Rendering.DrawFocusVisual(graphics, item, Rendering.ControlCornerRadius * scale, scale);
            }
        }
    }






    /* SplitContainer with a thin divider line and theme colored panels. */
    [ToolboxBitmap(typeof(SplitContainer))]
    public class LightSplitContainer : SplitContainer
    {
        private bool isSplitterHot = false;
        private readonly SplitContainerColors colors = new SplitContainerColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public SplitContainerColors Colors
        {
            get { return this.colors; }
        }


        public LightSplitContainer()
        {
            this.colors.Changed += Colors_Changed;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            this.SplitterWidth = 5;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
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
            this.Invalidate();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        private void ApplyColors()
        {
            Color surface = Rendering.GetSurfaceColor(this.Parent);
            this.BackColor = surface;
            this.Panel1.BackColor = surface;
            this.Panel2.BackColor = surface;
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.Invalidate();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool isHot = this.SplitterRectangle.Contains(e.Location);
            if (isHot != this.isSplitterHot)
            {
                this.isSplitterHot = isHot;
                this.Invalidate(this.SplitterRectangle);
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.isSplitterHot = false;
            this.Invalidate(this.SplitterRectangle);
        }


        /* The splitter shows its Pressed color while it's dragged. */
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            this.Invalidate(this.SplitterRectangle);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            this.Invalidate(this.SplitterRectangle);
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Palette palette = Theme.Palette;
            Rectangle splitter = this.SplitterRectangle;
            Color surface = this.BackColor;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, splitter);
            }

            Color theme = this.isSplitterHot ? palette.ControlStrongStrokeDefault : palette.DividerStroke;
            Color line = Rendering.Compose(this.colors.Splitter.Resolve(ColorStates.ForButton(this.Enabled, this.isSplitterHot && Control.MouseButtons == MouseButtons.Left, this.isSplitterHot), theme), surface);
            using (Pen pen = new Pen(line, this.isSplitterHot ? 2f : 1f))
            {
                if (this.Orientation == Orientation.Vertical)
                {
                    float x = splitter.X + splitter.Width / 2f;
                    graphics.DrawLine(pen, x, splitter.Top, x, splitter.Bottom);
                }
                else
                {
                    float y = splitter.Y + splitter.Height / 2f;
                    graphics.DrawLine(pen, splitter.Left, y, splitter.Right, y);
                }
            }
        }
    }
}
