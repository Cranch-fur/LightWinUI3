using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Windows.Forms;






namespace LightWinUI3
{
    /* The rounded, bordered surface of flyouts: combo box lists, date and time pickers. */
    [ToolboxItem(false)]
    public class LightPopupPanel : Panel, ILightSurface
    {
        public LightPopupPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.Padding = new Padding(4);
            this.BackColor = Theme.Palette.FlyoutBackground;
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
            this.BackColor = Theme.Palette.FlyoutBackground;
            this.Invalidate();
        }


        public Color SurfaceColor
        {
            get { return Theme.Palette.FlyoutBackground; }
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            Rendering.Prepare(e.Graphics);
            using (Pen pen = new Pen(Theme.Palette.FlyoutStroke, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }

            base.OnPaint(e);
        }
    }






    /* A borderless popup window that closes on outside clicks, Escape and focus loss. */
    [ToolboxItem(false)]
    public class LightDropDown : ToolStripDropDown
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

        private readonly ToolStripControlHost host;


        public LightDropDown(Control content)
        {
            this.AutoSize = false;
            this.Padding = Padding.Empty;
            this.Margin = Padding.Empty;
            this.DropShadowEnabled = true;

            this.host = new ToolStripControlHost(content);
            this.host.AutoSize = false;
            this.host.Margin = Padding.Empty;
            this.host.Padding = Padding.Empty;
            this.Items.Add(this.host);

            this.ResizeTo(content.Size);
        }


        public Control Content
        {
            get { return this.host.Control; }
        }


        public void ResizeTo(Size size)
        {
            this.host.Size = size;
            this.Size = size;
        }


        /* Opens below the owner, or above it when there is no room left on the screen. */
        public void ShowBelow(Control owner, int gap)
        {
            Rectangle screen = Screen.FromControl(owner).WorkingArea;
            Point below = owner.PointToScreen(new Point(0, owner.Height + gap));

            if (below.Y + this.Height > screen.Bottom)
                this.Show(owner, new Point(0, -this.Height - gap));
            else
                this.Show(owner, new Point(0, owner.Height + gap));

            this.Content.Focus();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyWindowFrame(this.Handle, true);
        }
    }






    /* Items of combo boxes and similar controls. Strings typed in the designer are stored here. */
    public class LightItemCollection : Collection<object>
    {
        private readonly Action changed;


        internal LightItemCollection(Action changed)
        {
            this.changed = changed;
        }


        public void AddRange(IEnumerable<object> items)
        {
            foreach (object item in items)
                this.Items.Add(item);

            this.changed();
        }


        protected override void InsertItem(int index, object item)
        {
            base.InsertItem(index, item);
            this.changed();
        }


        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            this.changed();
        }


        /* Same as Add but returns the index, like ComboBox.ObjectCollection.Add. */
        public new int Add(object item)
        {
            this.InsertItem(this.Count, item);
            return this.Count - 1;
        }


        /* Reorders the items without raising the change callback, the owner handles the new order. */
        internal void Sort(Comparison<object> comparison)
        {
            List<object> sorted = new List<object>(this.Items);
            sorted.Sort(comparison);
            this.Items.Clear();

            foreach (object item in sorted)
                this.Items.Add(item);
        }


        protected override void SetItem(int index, object item)
        {
            base.SetItem(index, item);
            this.changed();
        }


        protected override void ClearItems()
        {
            base.ClearItems();
            this.changed();
        }
    }






    [ToolboxBitmap(typeof(ListBox))]
    public class LightListBox : ListBox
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
        private int pressedIndex = -1;
        private int forcedHotIndex = -1;
        private bool checkBoxes = false;
        private readonly HashSet<int> checkedIndices = new HashSet<int>();
        private readonly ListColors colors = new ListColors();
        private bool isExtentSet = false;
        private bool isExtentPending = false;

        private const int LB_ADDSTRING = 0x0180;
        private const int LB_INSERTSTRING = 0x0181;
        private const int LB_DELETESTRING = 0x0182;
        private const int LB_RESETCONTENT = 0x0184;


        [Category("Appearance")]
        [Description("Shows a check box in front of every item, like CheckedListBox.")]
        [DefaultValue(false)]
        public bool CheckBoxes
        {
            get { return this.checkBoxes; }
            set
            {
                this.checkBoxes = value;
                this.UpdateExtent();
                this.Invalidate();
            }
        }


        /*
            * The width the horizontal scroll bar scrolls over. Owner drawn lists aren't measured by Windows, so with HorizontalScrollbar on
            * it follows the widest item by itself until it's set.
        */
        [Category("Behavior")]
        [Description("The width the horizontal scroll bar scrolls over; 0 follows the widest item.")]
        [DefaultValue(0)]
        public new int HorizontalExtent
        {
            get { return base.HorizontalExtent; }
            set
            {
                this.isExtentSet = value > 0;
                if (this.isExtentSet)
                    base.HorizontalExtent = value;
                else
                    this.UpdateExtent();
            }
        }


        [Category("Behavior")]
        [Description("Whether clicking an item toggles its check box.")]
        [DefaultValue(true)]
        public bool CheckOnClick { get; set; } = true;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ListColors Colors
        {
            get { return this.colors; }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ForcedHotIndex
        {
            get { return this.forcedHotIndex; }
            set
            {
                this.forcedHotIndex = value;
                this.Invalidate();
            }
        }


        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public new DrawMode DrawMode
        {
            get { return base.DrawMode; }
            set { base.DrawMode = value; }
        }


        [Browsable(false)]
        public int[] CheckedIndices
        {
            get { return this.checkedIndices.Where(index => index < this.Items.Count).OrderBy(index => index).ToArray(); }
        }


        [Category("Behavior")]
        public event ItemCheckEventHandler ItemCheck;






        public LightListBox()
        {
            base.DrawMode = DrawMode.OwnerDrawFixed;
            this.BorderStyle = BorderStyle.None;
            this.IntegralHeight = false;
            this.ItemHeight = 36;
            this.ApplyColors();

            Theme.Changed += Theme_Changed;
            this.colors.Changed += Colors_Changed;
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.Invalidate();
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


        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            this.ApplyColors();
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ItemHeight = (int)Math.Round(36 * this.ScaleFactor);
            Theme.ApplyNativeTheme(this);
            this.UpdateExtent();
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.UpdateExtent();
        }


        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            this.UpdateExtent();
        }


        /* Items change through list box messages: the widest item is measured again once they're all in. */
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == LB_ADDSTRING || m.Msg == LB_INSERTSTRING || m.Msg == LB_DELETESTRING || m.Msg == LB_RESETCONTENT)
                this.ScheduleExtent();
        }


        private void ScheduleExtent()
        {
            if (this.isExtentSet || this.HorizontalScrollbar == false || this.isExtentPending || this.IsHandleCreated == false)
                return;

            this.isExtentPending = true;
            this.BeginInvoke(new Action(this.UpdateExtent));
        }


        /* The widest item as OnDrawItem lays it out: margins, the check box, the text. */
        private void UpdateExtent()
        {
            this.isExtentPending = false;
            if (this.isExtentSet || this.HorizontalScrollbar == false || this.IsDisposed || this.IsHandleCreated == false)
                return;

            float scale = this.ScaleFactor;
            int widest = 0;
            foreach (object item in this.Items)
                widest = Math.Max(widest, TextRenderer.MeasureText(this.GetItemText(item), this.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width);

            int extent = 0;
            if (widest > 0)
                extent = widest + (int)Math.Ceiling((4f + 12f + 8f + 4f + (this.checkBoxes ? 28f : 0f)) * scale) + 2;

            if (base.HorizontalExtent != extent)
                base.HorizontalExtent = extent;
        }






        public bool GetItemChecked(int index)
        {
            return this.checkedIndices.Contains(index);
        }


        public void SetItemChecked(int index, bool value)
        {
            if (index < 0 || index >= this.Items.Count || this.GetItemChecked(index) == value)
                return;

            ItemCheckEventArgs args = new ItemCheckEventArgs(index, value ? CheckState.Checked : CheckState.Unchecked, value ? CheckState.Unchecked : CheckState.Checked);
            ItemCheckEventHandler handler = this.ItemCheck;
            if (handler != null)
                handler(this, args);

            if (args.NewValue == CheckState.Unchecked)
                this.checkedIndices.Remove(index);
            else
                this.checkedIndices.Add(index);

            this.InvalidateItem(index);
        }


        private void InvalidateItem(int index)
        {
            if (index >= 0 && index < this.Items.Count)
                this.Invalidate(this.GetItemRectangle(index));
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int index = this.IndexFromPoint(e.Location);
            if (index == this.hotIndex)
                return;

            this.InvalidateItem(this.hotIndex);
            this.hotIndex = index;
            this.InvalidateItem(this.hotIndex);
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            this.InvalidateItem(this.hotIndex);
            this.hotIndex = -1;
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
                return;

            this.pressedIndex = this.IndexFromPoint(e.Location);
            this.InvalidateItem(this.pressedIndex);
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            int index = this.IndexFromPoint(e.Location);
            if (this.checkBoxes && this.CheckOnClick && index >= 0 && index == this.pressedIndex)
                this.SetItemChecked(index, !this.GetItemChecked(index));

            this.InvalidateItem(this.pressedIndex);
            this.pressedIndex = -1;
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (this.checkBoxes && e.KeyCode == Keys.Space && this.SelectedIndex >= 0)
                this.SetItemChecked(this.SelectedIndex, !this.GetItemChecked(this.SelectedIndex));
        }


        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            this.Invalidate();
        }


        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Color surface = this.BackColor;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, e.Bounds);
            }

            if (e.Index < 0 || e.Index >= this.Items.Count)
                return;

            Rendering.Prepare(graphics);
            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            bool isEnabled = this.Enabled;
            bool isSelected = (e.State & DrawItemState.Selected) != 0;
            bool isHot = e.Index == this.hotIndex || e.Index == this.forcedHotIndex;
            bool isPressed = e.Index == this.pressedIndex && isHot;

            RectangleF item = new RectangleF(e.Bounds.X + 4f * scale, e.Bounds.Y + 2f * scale, e.Bounds.Width - 8f * scale, e.Bounds.Height - 4f * scale);
            Color fill = Glyphs.GetItemFill(isSelected, isHot, isPressed, isEnabled, this.colors.ItemFill);
            Rendering.FillRoundedRectangle(graphics, fill, item, Rendering.ControlCornerRadius * scale);

            if (isSelected)
                Glyphs.DrawSelectionIndicator(graphics, item, isEnabled, scale, this.colors.Indicator);

            Color background = Rendering.Compose(fill, surface);
            float x = item.X + 12f * scale;

            if (this.checkBoxes)
            {
                float size = 20f * scale;
                RectangleF box = new RectangleF(x, item.Y + (item.Height - size) / 2f, size, size);
                VisualState boxState = isPressed ? VisualState.Pressed : isHot ? VisualState.PointerOver : VisualState.Rest;
                Glyphs.DrawCheckBox(graphics, box, this.GetItemChecked(e.Index) ? CheckState.Checked : CheckState.Unchecked, boxState, isEnabled, background, scale);
                x += size + 8f * scale;
            }

            Rectangle textRect = new Rectangle((int)x, e.Bounds.Y, (int)(item.Right - x - 8f * scale), e.Bounds.Height);
            Color text = Glyphs.GetItemText(isEnabled ? palette.TextPrimary : palette.TextDisabled, isSelected, isHot, isPressed, isEnabled, this.colors.ItemText);
            Rendering.DrawText(graphics, this.GetItemText(this.Items[e.Index]), this.Font, textRect, text, background, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            if ((e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0 && this.Focused && this.ShowFocusCues)
                Rendering.DrawFocusVisual(graphics, item, Rendering.ControlCornerRadius * scale, scale);
        }
    }






    /*
        * ComboBox drawn by LightWinUI3 with a rounded list popup.
        * IsEditable adds a text field: typed text completes to the first matching item and Enter accepts free text.
        * LightSystemComboBox is the variant based on the native combo box.
    */
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("Items")]
    [ToolboxBitmap(typeof(ComboBox))]
    public partial class LightComboBox : LightControl
    {
        private readonly LightItemCollection items;
        private readonly LightListPopup popup = new LightListPopup();
        private readonly ComboBoxColors colors = new ComboBoxColors();
        private TextBox textBox = null;
        private int selectedIndex = -1;
        private bool isEditable = false;
        private bool isChevronHot = false;
        private bool isTypingCharacter = false;
        private bool isUpdatingText = false;


        [Category("Data")]
        [Description("The choices of the combo box.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(UITypeEditor))]
        [Localizable(true)]
        public LightItemCollection Items
        {
            get { return this.items; }
        }


        [Category("Behavior")]
        [Description("Adds a text field, so values that aren't in the list can be typed.")]
        [DefaultValue(false)]
        public bool IsEditable
        {
            get { return this.isEditable; }
            set
            {
                if (this.isEditable == value)
                    return;

                this.isEditable = value;
                this.UpdateTextBox();
                this.Invalidate();
            }
        }


        [Category("Appearance")]
        [Description("Grey hint shown while nothing is selected or typed.")]
        [DefaultValue("")]
        [Localizable(true)]
        public string PlaceholderText { get; set; } = "";


        [Category("Behavior")]
        [Description("How many items the list shows before it scrolls.")]
        [DefaultValue(10)]
        public int MaxDropDownItems { get; set; } = 10;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ComboBoxColors Colors
        {
            get { return this.colors; }
        }


        protected override StateColors TextStateColors
        {
            get { return this.colors.Text; }
        }


        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get { return this.selectedIndex; }
            set
            {
                int index = value < -1 || value >= this.items.Count ? -1 : value;
                if (index == this.selectedIndex)
                    return;

                this.selectedIndex = index;

                if (this.textBox != null && index >= 0)
                    this.SetTextBoxText(this.GetItemText(this.items[index]), false);

                this.Invalidate();
                this.OnSelectedIndexChanged(EventArgs.Empty);
            }
        }


        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Bindable(true)]
        public object SelectedItem
        {
            get { return this.selectedIndex >= 0 ? this.items[this.selectedIndex] : null; }
            set { this.SelectedIndex = value == null ? -1 : this.items.IndexOf(value); }
        }


        /* The selected item's text, or the typed text of an editable combo box. */
        [Browsable(false)]
        [EditorBrowsable(EditorBrowsableState.Always)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public override string Text
        {
            get
            {
                if (this.textBox != null)
                    return this.textBox.Text;

                if (this.items == null)
                    return "";

                return this.SelectedItem == null ? "" : this.GetItemText(this.SelectedItem);
            }
            set
            {
                int index = this.FindExact(value);

                if (this.textBox != null)
                    this.SetTextBoxText(value ?? "", false);

                this.SelectedIndex = index;
            }
        }


        [Browsable(false)]
        public bool DroppedDown
        {
            get { return this.popup.IsOpen; }
            set
            {
                if (value)
                    this.OpenDropDown();
                else
                    this.popup.Dismiss();
            }
        }


        [Category("Behavior")]
        public event EventHandler SelectedIndexChanged;


        [Category("Behavior")]
        public event EventHandler DropDown;


        [Category("Behavior")]
        public event EventHandler DropDownClosed;


        /* Raised when Enter is pressed in an editable combo box, also for text that isn't in the list. */
        [Category("Action")]
        public event EventHandler TextSubmitted;






        public LightComboBox()
        {
            SetStyle(ControlStyles.Selectable, true);
            this.items = new LightItemCollection(Items_Changed);
            this.popup.ItemChosen += Popup_ItemChosen;
            this.popup.PopupClosed += Popup_PopupClosed;
            this.popup.Colors = this.colors.DropDown;
            this.colors.Changed += ComboBoxColors_Changed;
        }


        private void ComboBoxColors_Changed(object sender, EventArgs e)
        {
            this.UpdateTextBoxColors();
            this.Invalidate();
        }


        /* An open list counts as focused, the box shows the same colors as a focused text box. */
        private ColorState GetBoxColorState()
        {
            bool isFocused = this.textBox != null ? this.IsTextFocused : this.popup.IsOpen;
            return ColorStates.ForInput(this.IsEnabled, isFocused, this.CurrentState == VisualState.PointerOver);
        }


        /* Legacy sizes the control like a WinForms ComboBox, Modern like WinUI 3. */
        [Category("Layout")]
        [Description("Legacy sizes the control like a WinForms ComboBox: 23 pixels tall with Segoe UI 9, at least the text and 7 pixels. Modern uses the WinUI 3 size: always 32 pixels tall. A control placed from the Toolbox starts Modern, one created in code starts Legacy.")]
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
            get { return this.IsModern ? new Size(200, 32) : new Size(121, 23); }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                this.popup.Dispose();

            base.Dispose(disposing);
        }


        private void Items_Changed()
        {
            if (this.sorted)
                this.SortItems();

            if (this.selectedIndex >= this.items.Count)
                this.SelectedIndex = -1;

            this.Invalidate();
        }


        protected virtual void OnSelectedIndexChanged(EventArgs e)
        {
            EventHandler handler = this.SelectedIndexChanged;
            if (handler != null)
                handler(this, e);

            this.OnSelectedValueChanged(EventArgs.Empty);
        }


        /* Legacy: as short as a WinForms ComboBox with the same font, the text and 7 pixels, or taller. Modern: always the WinUI 32 pixels. */
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, this.IsModern ? this.DipInt(32) : Math.Max(height, this.FontHeight + this.DipInt(7)), specified);
        }


        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            this.SetBoundsCore(this.Left, this.Top, this.Width, this.Height, BoundsSpecified.Size);
        }


        private int FindExact(string text)
        {
            for (int i = 0; i < this.items.Count; i++)
            {
                if (string.Equals(this.GetItemText(this.items[i]), text, StringComparison.CurrentCultureIgnoreCase))
                    return i;
            }

            return -1;
        }


        private int FindPrefix(string text)
        {
            for (int i = 0; i < this.items.Count; i++)
            {
                if (this.GetItemText(this.items[i]).StartsWith(text, StringComparison.CurrentCultureIgnoreCase))
                    return i;
            }

            return -1;
        }






        /* The edit box of an editable combo box, created on demand. */
        private void UpdateTextBox()
        {
            if (this.isEditable && this.textBox == null)
            {
                this.textBox = new TextBox();
                this.textBox.BorderStyle = BorderStyle.None;
                this.textBox.Text = this.SelectedItem == null ? "" : this.GetItemText(this.SelectedItem);
                this.textBox.TextChanged += TextBox_TextChanged;
                this.textBox.KeyDown += TextBox_KeyDown;
                this.textBox.KeyPress += TextBox_KeyPress;
                this.textBox.GotFocus += TextBox_FocusChanged;
                this.textBox.LostFocus += TextBox_FocusChanged;
                this.textBox.MouseEnter += TextBox_MouseEnter;
                this.textBox.HandleCreated += TextBox_HandleCreated;
                this.textBox.MaxLength = this.maxLength;
                this.Controls.Add(this.textBox);
                this.UpdateTextBoxColors();
                this.PerformLayout();
            }
            else if (this.isEditable == false && this.textBox != null)
            {
                this.Controls.Remove(this.textBox);
                this.textBox.Dispose();
                this.textBox = null;
            }
        }


        private bool IsTextFocused
        {
            get { return this.textBox != null && (this.textBox.Focused || this.ForceFocusVisual); }
        }


        private void SetTextBoxText(string text, bool selectAll)
        {
            this.isUpdatingText = true;
            this.textBox.Text = text;
            this.isUpdatingText = false;

            if (selectAll)
                this.textBox.SelectAll();
            else
                this.textBox.SelectionStart = this.textBox.TextLength;
        }


        private void TextBox_HandleCreated(object sender, EventArgs e)
        {
            Theme.ApplyNativeTheme(this.textBox);
            this.ApplyPlaceholder();
        }


        private void ApplyPlaceholder()
        {
            if (this.textBox == null || this.textBox.IsHandleCreated == false)
                return;

            try
            {
                Native.USER32.SendMessage(this.textBox.Handle, Native.USER32.EM_SETCUEBANNER, new IntPtr(1), this.PlaceholderText);
            }
            catch
            {
                /* Not supported by this system, the box simply shows no hint. */
            }
        }


        private void TextBox_FocusChanged(object sender, EventArgs e)
        {
            this.UpdateTextBoxColors();
            this.Invalidate();
        }


        private void TextBox_MouseEnter(object sender, EventArgs e)
        {
            this.OnMouseEnter(e);
        }


        private void TextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            this.isTypingCharacter = char.IsControl(e.KeyChar) == false;
        }


        /* Typing completes the text to the first item that starts with it, the completed part stays selected. */
        private void TextBox_TextChanged(object sender, EventArgs e)
        {
            if (this.isUpdatingText)
                return;

            string typed = this.textBox.Text;
            int match = typed.Length > 0 ? this.FindPrefix(typed) : -1;

            if (this.isTypingCharacter && match >= 0)
            {
                string completed = this.GetItemText(this.items[match]);
                if (completed.Length > typed.Length)
                {
                    this.isUpdatingText = true;
                    this.textBox.Text = typed + completed.Substring(typed.Length);
                    this.textBox.Select(typed.Length, completed.Length - typed.Length);
                    this.isUpdatingText = false;
                }
            }

            this.isTypingCharacter = false;

            if (this.popup.IsOpen && match >= 0)
                this.popup.HotIndex = match;

            this.OnTextUpdate(EventArgs.Empty);
            this.OnTextChanged(EventArgs.Empty);
        }


        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && this.popup.IsOpen == false)
            {
                this.SubmitText();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if ((e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.F4)
            {
                this.OpenDropDown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && this.selectedIndex < this.items.Count - 1)
            {
                this.SelectByUser(this.selectedIndex + 1);
                this.textBox.SelectAll();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && this.selectedIndex > 0)
            {
                this.SelectByUser(this.selectedIndex - 1);
                this.textBox.SelectAll();
                e.Handled = true;
            }
        }


        private void SubmitText()
        {
            int index = this.FindExact(this.textBox.Text);
            if (index >= 0)
                this.SetTextBoxText(this.GetItemText(this.items[index]), true);

            this.SelectedIndex = index;

            EventHandler handler = this.TextSubmitted;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }


        private void UpdateTextBoxColors()
        {
            if (this.textBox == null)
                return;

            Palette palette = this.Palette;
            Color background = Rendering.Compose(this.GetEditableFill(), this.SurfaceColor);
            this.textBox.BackColor = background;
            this.textBox.ForeColor = Rendering.Compose(this.colors.Text.Resolve(this.GetBoxColorState(), this.GetTextColor(this.IsEnabled ? palette.TextPrimary : palette.TextDisabled)), background);
        }


        protected override void OnVisualStateChanged()
        {
            base.OnVisualStateChanged();
            this.UpdateTextBoxColors();
        }


        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();

            if (this.textBox != null)
                Theme.ApplyNativeTheme(this.textBox);

            this.UpdateTextBoxColors();
        }


        protected override void OnEnabledChanged(EventArgs e)
        {
            if (this.textBox != null)
                this.textBox.TabStop = this.IsEnabled;

            base.OnEnabledChanged(e);
        }


        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);

            if (this.textBox != null)
                this.textBox.Focus();
        }


        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            if (this.textBox == null)
                return;

            int left = this.DipInt(11);
            int height = this.textBox.PreferredHeight;
            this.textBox.SetBounds(left, (this.Height - height) / 2, Math.Max(1, this.ChevronBounds.Left - left - this.DipInt(4)), height);
        }






        private Rectangle ChevronBounds
        {
            get
            {
                int width = this.DipInt(32);
                int height = this.DipInt(24);
                return new Rectangle(this.Width - width - this.DipInt(4), (this.Height - height) / 2, width, height);
            }
        }


        private void OpenDropDown()
        {
            if (this.popup.IsOpen || this.items.Count == 0 || this.IsEnabled == false)
                return;

            this.popup.Items = this.items;
            this.popup.ListWidth = Math.Max(this.Width, this.DropDownWidth);
            this.popup.ItemText = this.GetItemText;
            this.popup.MaxVisibleItems = this.MaxDropDownItems;
            this.popup.ItemFont = this.Font;
            this.popup.IsTextInput = this.textBox != null;
            this.popup.SelectedIndex = this.textBox != null && this.selectedIndex < 0 ? this.FindPrefix(this.textBox.Text) : this.selectedIndex;
            this.popup.ShowBelow(this, this.DipInt(2));
            this.Invalidate();

            EventHandler handler = this.DropDown;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }


        private void Popup_ItemChosen(object sender, int index)
        {
            this.SelectByUser(index);

            if (this.textBox != null)
            {
                this.SetTextBoxText(this.GetItemText(this.items[index]), true);
                this.textBox.Focus();
            }
        }


        private void Popup_PopupClosed(object sender, EventArgs e)
        {
            this.Invalidate();

            EventHandler handler = this.DropDownClosed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool isHot = this.textBox != null && this.ChevronBounds.Contains(e.Location);
            if (isHot != this.isChevronHot)
            {
                this.isChevronHot = isHot;
                this.Invalidate();
            }
        }


        protected override void OnMouseLeave(EventArgs e)
        {
            if (this.textBox != null && this.ClientRectangle.Contains(this.PointToClient(Cursor.Position)))
                return;

            base.OnMouseLeave(e);
            this.isChevronHot = false;
            this.Invalidate();
        }


        /* A click toggles the list; in an editable combo box only the chevron does, the rest of the box focuses the text. */
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button != MouseButtons.Left || this.ClientRectangle.Contains(e.Location) == false)
                return;

            if (this.textBox != null && this.ChevronBounds.Contains(e.Location) == false)
            {
                this.textBox.Focus();
                return;
            }

            if (this.popup.IsOpen)
                this.popup.Dismiss();
            else
                this.OpenDropDown();
        }


        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down)
                return true;

            return base.IsInputKey(keyData);
        }


        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                this.OpenDropDown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && this.selectedIndex < this.items.Count - 1)
            {
                this.SelectByUser(this.selectedIndex + 1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up && this.selectedIndex > 0)
            {
                this.SelectByUser(this.selectedIndex - 1);
                e.Handled = true;
            }
        }


        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            /*
                * Like the WinForms ComboBox, the wheel changes the selection whenever it reaches the control, focused or not.
                * Windows 10 and later send it to the control under the pointer, so another window taking the focus doesn't stop it.
            */
            if (this.popup.IsOpen || this.items.Count == 0)
                return;

            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null)
            {
                if (handled.Handled)
                    return;

                handled.Handled = true;
            }

            if (e.Delta < 0 && this.selectedIndex < this.items.Count - 1)
                this.SelectByUser(this.selectedIndex + 1);
            else if (e.Delta > 0 && this.selectedIndex > 0)
                this.SelectByUser(this.selectedIndex - 1);
        }


        /* The open list as it would appear on screen, for previews. */
        public Bitmap RenderDropDownPreview(int hotIndex)
        {
            using (LightListPopup preview = new LightListPopup())
            {
                preview.Items = this.items;
                preview.ListWidth = this.Width;
                preview.MaxVisibleItems = this.MaxDropDownItems;
                preview.ItemFont = this.Font;
                preview.SelectedIndex = this.selectedIndex;
                preview.HotIndex = hotIndex;
                preview.Colors = this.colors.DropDown;
                return preview.RenderPreview(this);
            }
        }






        private Color GetEditableFill()
        {
            Palette palette = this.Palette;
            Color fill;

            if (this.IsEnabled == false)
                fill = palette.ControlFillDisabled;
            else if (this.IsTextFocused)
                fill = palette.ControlFillInputActive;
            else
                fill = this.CurrentState == VisualState.PointerOver ? palette.ControlFillSecondary : palette.ControlFillDefault;

            return this.colors.Fill.Resolve(this.GetBoxColorState(), fill);
        }


        protected override void OnPaint(PaintEventArgs e)
        {
            if (this.textBox != null)
            {
                this.PaintEditable(e.Graphics);
                return;
            }

            bool isOpen = this.popup.IsOpen;
            ColorState colorState = this.GetBoxColorState();
            PaintDropDownFrame(this, e.Graphics, this.CurrentState, isOpen, this.IsFocusVisible, this.colors.Fill, this.colors.Border, this.colors.Glyph, colorState);

            Palette palette = this.Palette;
            bool hasSelection = this.selectedIndex >= 0;
            string text = hasSelection ? this.GetItemText(this.items[this.selectedIndex]) : this.PlaceholderText;
            Color color = this.IsEnabled == false ? palette.TextDisabled : hasSelection ? this.GetTextColor(palette.TextPrimary) : palette.TextSecondary;
            color = this.colors.Text.Resolve(colorState, color);

            Color fill;
            Color borderTop;
            Color borderBottom;
            Color textColor;
            LightButton.GetColors(palette, ButtonStyle.Standard, isOpen ? VisualState.Pressed : this.CurrentState, this.IsEnabled, out fill, out borderTop, out borderBottom, out textColor);
            fill = this.colors.Fill.Resolve(colorState, fill);

            Rectangle textRect = new Rectangle(this.DipInt(11), 0, this.Width - this.DipInt(48), this.Height);
            Rendering.DrawText(e.Graphics, text, this.Font, textRect, color, Rendering.Compose(fill, this.SurfaceColor), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }


        /* An editable combo box looks like a text box with a chevron button inside. */
        private void PaintEditable(Graphics graphics)
        {
            Rendering.Prepare(graphics);

            Palette palette = this.Palette;
            RectangleF bounds = new RectangleF(0f, 0f, this.Width, this.Height);
            float radius = this.Dip(Rendering.ControlCornerRadius);
            Color fill = this.GetEditableFill();
            ColorState colorState = this.GetBoxColorState();
            Color border = this.colors.Border.GetColor(colorState);

            Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
            Rendering.DrawRoundedRectangle(graphics, border.IsEmpty ? palette.ControlStrokeDefault : border, bounds, radius, Math.Max(1f, this.ScaleFactor));

            if (this.IsTextFocused && this.IsEnabled)
                Rendering.DrawBottomEdge(graphics, border.IsEmpty ? palette.AccentDefault : border, bounds, radius, this.Dip(2f));
            else if (this.IsEnabled)
                Rendering.DrawBottomEdge(graphics, border.IsEmpty ? palette.ControlStrongStrokeDefault : border, bounds, radius, Math.Max(1f, this.ScaleFactor));

            Rectangle chevron = this.ChevronBounds;
            bool isPressed = this.popup.IsOpen;
            bool isHot = this.isChevronHot || this.ForcedState == VisualState.PointerOver;
            Color chevronFill = this.IsEnabled == false ? Color.Transparent : isPressed ? palette.SubtleFillTertiary : isHot ? palette.SubtleFillSecondary : Color.Transparent;
            Rendering.FillRoundedRectangle(graphics, chevronFill, chevron, radius);

            Color background = Rendering.Compose(chevronFill, Rendering.Compose(fill, this.SurfaceColor));
            Color glyph = Rendering.Compose(this.colors.Glyph.Resolve(colorState, this.IsEnabled ? palette.TextSecondary : palette.TextDisabled), background);
            Rendering.DrawChevron(graphics, new PointF(chevron.X + chevron.Width / 2f, chevron.Y + chevron.Height / 2f + (isPressed ? this.Dip(1f) : 0f)), this.Dip(10f), ChevronDirection.Down, glyph, this.Dip(1.2f));
        }


        /* The button-like frame with a chevron shared by combo boxes and pickers. */
        internal static void PaintDropDownFrame(LightControl control, Graphics graphics, VisualState state, bool isOpen, bool isFocusVisible, StateColors fillColors, StateColors borderColors, StateColors glyphColors, ColorState colorState)
        {
            Rendering.Prepare(graphics);

            Palette palette = Theme.Palette;
            float scale = control.DeviceDpi / 96f;
            RectangleF bounds = new RectangleF(0f, 0f, control.Width, control.Height);
            float radius = Rendering.ControlCornerRadius * scale;

            Color fill;
            Color borderTop;
            Color borderBottom;
            Color text;
            LightButton.GetColors(palette, ButtonStyle.Standard, isOpen ? VisualState.Pressed : state, DesignTime.IsEnabled(control), out fill, out borderTop, out borderBottom, out text);
            LightButton.ApplyColors(fillColors, borderColors, glyphColors, colorState, ref fill, ref borderTop, ref borderBottom, ref text);

            Rendering.FillRoundedRectangle(graphics, fill, bounds, radius);
            Rendering.DrawElevationBorder(graphics, bounds, radius, borderTop, borderBottom, scale);

            /* The glyph colors arrive in place of the text colors, the frame draws no text. */
            Color background = Rendering.Compose(fill, Rendering.GetSurfaceColor(control.Parent));
            Color glyph = Rendering.Compose(glyphColors.Resolve(colorState, DesignTime.IsEnabled(control) ? palette.TextSecondary : palette.TextDisabled), background);
            PointF center = new PointF(control.Width - 20f * scale, control.Height / 2f + (isOpen ? 1f * scale : 0f));
            Rendering.DrawChevron(graphics, center, 10f * scale, ChevronDirection.Down, glyph, 1.2f * scale);

            if (isFocusVisible)
                Rendering.DrawFocusVisual(graphics, bounds, radius, scale);
        }
    }






    /*
        * The native ComboBox in theme colors: dark on Windows 10 1809 and later, owner drawn list items in the WinUI style.
        * Every native feature (DropDownStyle, AutoComplete, data binding) keeps working. LightComboBox is the variant drawn by LightWinUI3.
    */
    [ToolboxBitmap(typeof(ComboBox))]
    public class LightSystemComboBox : ComboBox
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

        private readonly ListColors colors = new ListColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ListColors Colors
        {
            get { return this.colors; }
        }


        public LightSystemComboBox()
        {
            this.DrawMode = DrawMode.OwnerDrawFixed;
            this.FlatStyle = FlatStyle.Flat;
            this.ItemHeight = 24;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
            this.colors.Changed += Colors_Changed;
        }


        private void Colors_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            this.Invalidate();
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
            Theme.ApplyNativeComboBoxTheme(this);
            this.Invalidate();
        }


        private void ApplyColors()
        {
            Palette palette = Theme.Palette;
            Color surface = Rendering.GetSurfaceColor(this.Parent);
            this.BackColor = Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.Enabled), palette.ControlFillDefault), surface);
            this.ForeColor = Rendering.Compose(palette.TextPrimary, this.BackColor);
        }


        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            this.ApplyColors();
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ItemHeight = (int)Math.Round(24 * this.ScaleFactor);
            Theme.ApplyNativeComboBoxTheme(this);
        }


        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Graphics graphics = e.Graphics;
            Palette palette = Theme.Palette;
            float scale = this.ScaleFactor;
            bool isEditPart = (e.State & DrawItemState.ComboBoxEdit) != 0;
            Color surface = isEditPart ? this.BackColor : palette.FlyoutBackground;

            using (SolidBrush brush = new SolidBrush(surface))
            {
                graphics.FillRectangle(brush, e.Bounds);
            }

            if (e.Index < 0 || e.Index >= this.Items.Count)
                return;

            Rendering.Prepare(graphics);
            bool isSelected = (e.State & DrawItemState.Selected) != 0 && isEditPart == false;
            Color fill = Color.Transparent;

            if (isSelected)
            {
                RectangleF item = new RectangleF(e.Bounds.X + 2f * scale, e.Bounds.Y + 1f * scale, e.Bounds.Width - 4f * scale, e.Bounds.Height - 2f * scale);
                fill = this.colors.ItemFill.Resolve(ColorStates.ForItem(this.Enabled, true, false, false), palette.SubtleFillSecondary);
                Rendering.FillRoundedRectangle(graphics, fill, item, Rendering.ControlCornerRadius * scale);
                Glyphs.DrawSelectionIndicator(graphics, item, this.Enabled, scale, this.colors.Indicator);
            }

            Rectangle textRect = new Rectangle(e.Bounds.X + (int)(isEditPart ? 2f * scale : 12f * scale), e.Bounds.Y, e.Bounds.Width - (int)(16f * scale), e.Bounds.Height);
            Color text = Glyphs.GetItemText(this.Enabled ? palette.TextPrimary : palette.TextDisabled, isSelected, false, false, this.Enabled, this.colors.ItemText);
            Rendering.DrawText(graphics, this.GetItemText(this.Items[e.Index]), this.Font, textRect, text, Rendering.Compose(fill, surface), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
