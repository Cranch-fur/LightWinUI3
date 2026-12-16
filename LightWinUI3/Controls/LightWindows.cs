using System;
using System.ComponentModel;
using System.Drawing;
using System.Media;
using System.Windows.Forms;






namespace LightWinUI3
{
    /*
        * Base form of LightWinUI3 windows: theme background and text colors, dark title bar and rounded corners where Windows supports them.
        * Native child windows (scroll bars, panels with AutoScroll) are themed as well.
    */
    public class LightForm : Form, ILightSurface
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

        private readonly FormColors colors = new FormColors();
        private Font appliedBody;


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public FormColors Colors
        {
            get { return this.colors; }
        }


        public LightForm()
        {
            this.appliedBody = Typography.Body;
            this.Font = this.appliedBody;
            this.ApplyColors();
            Theme.Changed += Theme_Changed;
            Typography.Changed += Typography_Changed;
            this.colors.Changed += Colors_Changed;
        }


        /* Controls in the window compose their colors over its background, so the whole theme is applied again. */
        private void Colors_Changed(object sender, EventArgs e)
        {
            Theme.Refresh();
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Theme.Changed -= Theme_Changed;
                Typography.Changed -= Typography_Changed;
            }

            base.Dispose(disposing);
        }


        /* A window still on the body font moves to the new one, a font chosen for it stays. */
        private void Typography_Changed(object sender, EventArgs e)
        {
            if (this.IsDisposed)
                return;

            if (this.Font.Equals(this.appliedBody))
            {
                this.appliedBody = Typography.Body;
                this.Font = this.appliedBody;
            }

            this.Invalidate(true);
        }


        public Color SurfaceColor
        {
            get
            {
                Color theme = Theme.Palette.SolidBackgroundBase;
                return Rendering.Compose(this.colors.Fill.Resolve(ColorStates.ForSurface(this.Enabled), theme), theme);
            }
        }


        private void Theme_Changed(object sender, EventArgs e)
        {
            this.ApplyColors();
            Theme.ApplyWindowFrame(this, false);
            ApplyNativeThemeRecursive(this);
            this.Invalidate(true);
        }


        private void ApplyColors()
        {
            Palette palette = Theme.Palette;
            Color surface = this.SurfaceColor;
            this.BackColor = surface;
            this.ForeColor = Rendering.Compose(this.colors.Text.Resolve(ColorStates.ForSurface(this.Enabled), palette.TextPrimary), surface);
        }


        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyWindowFrame(this, false);
            Theme.ApplyNativeTheme(this);
        }


        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyNativeThemeRecursive(this);
        }


        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            ApplyNativeThemeRecursive(e.Control);
        }


        private static void ApplyNativeThemeRecursive(Control control)
        {
            if (control is ScrollableControl || control is TextBoxBase || control is ListBox || control is ListView || control is TreeView)
                Theme.ApplyNativeTheme(control);

            foreach (Control child in control.Controls)
                ApplyNativeThemeRecursive(child);
        }
    }






    /* MessageBox in the WinUI ContentDialog look. */
    public static class LightMessageBox
    {
        public static string OkText { get; set; } = "OK";
        public static string CancelText { get; set; } = "Cancel";
        public static string YesText { get; set; } = "Yes";
        public static string NoText { get; set; } = "No";
        public static string AbortText { get; set; } = "Abort";
        public static string RetryText { get; set; } = "Retry";
        public static string IgnoreText { get; set; } = "Ignore";

        /*
            * A font family from the program's font files (see LightFonts) for the message and the buttons, and for the title when
            * TitleResourceFont is empty. Empty keeps the program's font.
        */
        public static string ResourceFont { get; set; } = string.Empty;

        /* A font family from the program's font files for the title alone. Empty uses ResourceFont. */
        public static string TitleResourceFont { get; set; } = string.Empty;


        public static DialogResult Show(string text)
        {
            return Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
        }


        public static DialogResult Show(string text, string caption)
        {
            return Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
        }


        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons)
        {
            return Show(null, text, caption, buttons, MessageBoxIcon.None);
        }


        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, text, caption, buttons, icon);
        }


        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            using (LightDialog dialog = new LightDialog(caption, text, buttons))
            {
                PlaySound(icon);
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }


        private static void PlaySound(MessageBoxIcon icon)
        {
            switch (icon)
            {
                case MessageBoxIcon.Error:
                    SystemSounds.Hand.Play();
                    break;
                case MessageBoxIcon.Warning:
                    SystemSounds.Exclamation.Play();
                    break;
                case MessageBoxIcon.Information:
                    SystemSounds.Asterisk.Play();
                    break;
                case MessageBoxIcon.Question:
                    SystemSounds.Question.Play();
                    break;
            }
        }
    }






    /* The dialog window behind LightMessageBox: a title and message above a strip of buttons. */
    [ToolboxItem(false)]
    public class LightDialog : LightForm
    {
        private readonly LightLabel titleLabel = new LightLabel();
        private readonly LightLabel messageLabel = new LightLabel();
        private readonly LightPanel buttonStrip = new LightPanel();
        private readonly LightPanel contentArea = new LightPanel();
        private readonly bool hasTitle;


        public LightDialog(string title, string message, MessageBoxButtons buttons)
        {
            this.hasTitle = string.IsNullOrEmpty(title) == false;
            this.Text = string.Empty;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.AutoScaleDimensions = new SizeF(96f, 96f);

            this.contentArea.Level = SurfaceLevel.Layer;
            this.contentArea.Dock = DockStyle.Fill;
            this.contentArea.Padding = new Padding(24, 24, 24, 16);

            this.titleLabel.AutoSize = false;
            this.titleLabel.TextStyle = TextStyle.Subtitle;
            this.titleLabel.Text = title;
            this.titleLabel.Dock = DockStyle.Top;
            this.titleLabel.Padding = new Padding(0, 0, 0, 12);
            this.titleLabel.Visible = this.hasTitle;

            this.messageLabel.AutoSize = false;
            this.messageLabel.Text = message;
            this.messageLabel.Dock = DockStyle.Fill;

            this.contentArea.Controls.Add(this.messageLabel);
            this.contentArea.Controls.Add(this.titleLabel);

            /* The window's font reaches the message and the buttons; the title draws in its own text style, so it's given the family too. */
            this.ResourceFont = LightMessageBox.ResourceFont;
            this.titleLabel.ResourceFont = string.IsNullOrEmpty(LightMessageBox.TitleResourceFont) ? LightMessageBox.ResourceFont : LightMessageBox.TitleResourceFont;

            this.buttonStrip.Dock = DockStyle.Bottom;
            this.buttonStrip.Height = 80;
            this.buttonStrip.Padding = new Padding(24);
            this.buttonStrip.Paint += ButtonStrip_Paint;

            this.CreateButtons(buttons);

            this.Controls.Add(this.contentArea);
            this.Controls.Add(this.buttonStrip);

            this.ClientSize = this.MeasureClientSize(message);
        }


        private Size MeasureClientSize(string message)
        {
            int width = 448;
            int textWidth = width - this.contentArea.Padding.Horizontal;
            Size text = TextRenderer.MeasureText(message ?? "", this.Font, new Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

            int title = 0;
            if (this.hasTitle)
            {
                title = this.titleLabel.GetPreferredSize(new Size(textWidth, 0)).Height;
                this.titleLabel.Height = title;
            }

            return new Size(width, Math.Max(160, this.contentArea.Padding.Vertical + title + text.Height + this.buttonStrip.Height + 8));
        }


        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.FitToContent();
        }


        /* The title's height and the window's height for the text as it will be drawn: wrapped at the real width, in the real fonts, at the window's DPI. */
        private void FitToContent()
        {
            int textWidth = Math.Max(1, this.contentArea.ClientSize.Width - this.contentArea.Padding.Horizontal);

            int title = 0;
            if (this.hasTitle)
            {
                title = this.titleLabel.GetPreferredSize(new Size(textWidth, 0)).Height;
                this.titleLabel.Height = title;
            }

            Size text = TextRenderer.MeasureText(string.IsNullOrEmpty(this.messageLabel.Text) ? " " : this.messageLabel.Text, this.messageLabel.Font, new Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int minimum = (int)Math.Round(160 * this.DeviceDpi / 96f);
            int spare = (int)Math.Round(8 * this.DeviceDpi / 96f);
            int height = Math.Max(minimum, this.contentArea.Padding.Vertical + title + text.Height + this.buttonStrip.Height + spare);

            if (height != this.ClientSize.Height)
            {
                this.ClientSize = new Size(this.ClientSize.Width, height);
                if (this.Owner != null)
                    this.CenterToParent();
            }
        }


        private void ButtonStrip_Paint(object sender, PaintEventArgs e)
        {
            using (Pen pen = new Pen(Rendering.Compose(Theme.Palette.CardStroke, this.buttonStrip.SurfaceColor)))
            {
                e.Graphics.DrawLine(pen, 0, 0, this.buttonStrip.Width, 0);
            }
        }


        private void CreateButtons(MessageBoxButtons buttons)
        {
            switch (buttons)
            {
                case MessageBoxButtons.OKCancel:
                    this.AddButtons(new[] { LightMessageBox.OkText, LightMessageBox.CancelText }, new[] { DialogResult.OK, DialogResult.Cancel });
                    break;
                case MessageBoxButtons.YesNo:
                    this.AddButtons(new[] { LightMessageBox.YesText, LightMessageBox.NoText }, new[] { DialogResult.Yes, DialogResult.No });
                    break;
                case MessageBoxButtons.YesNoCancel:
                    this.AddButtons(new[] { LightMessageBox.YesText, LightMessageBox.NoText, LightMessageBox.CancelText }, new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel });
                    break;
                case MessageBoxButtons.RetryCancel:
                    this.AddButtons(new[] { LightMessageBox.RetryText, LightMessageBox.CancelText }, new[] { DialogResult.Retry, DialogResult.Cancel });
                    break;
                case MessageBoxButtons.AbortRetryIgnore:
                    this.AddButtons(new[] { LightMessageBox.AbortText, LightMessageBox.RetryText, LightMessageBox.IgnoreText }, new[] { DialogResult.Abort, DialogResult.Retry, DialogResult.Ignore });
                    break;
                default:
                    this.AddButtons(new[] { LightMessageBox.OkText }, new[] { DialogResult.OK });
                    break;
            }
        }


        /* Buttons share the strip equally, the first one is the accent button, as in ContentDialog. */
        private void AddButtons(string[] texts, DialogResult[] results)
        {
            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = texts.Length;
            table.RowCount = 1;
            table.BackColor = Color.Transparent;

            for (int i = 0; i < texts.Length; i++)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / texts.Length));

                LightButton button = new LightButton();
                button.Text = texts[i];
                button.DialogResult = results[i];
                button.Style = i == 0 ? ButtonStyle.Accent : ButtonStyle.Standard;
                button.Dock = DockStyle.Fill;
                button.Margin = new Padding(i == 0 ? 0 : 4, 0, i == texts.Length - 1 ? 0 : 4, 0);
                table.Controls.Add(button, i, 0);

                if (i == 0)
                    this.AcceptButton = button;

                if (results[i] == DialogResult.Cancel || results[i] == DialogResult.No && texts.Length == 2 || texts.Length == 1)
                    this.CancelButton = button;
            }

            this.buttonStrip.Controls.Add(table);
        }
    }






    /* The native ToolTip in the WinUI flyout colors. LightToolTip is the variant with rounded corners drawn by LightWinUI3. */
    [ToolboxBitmap(typeof(ToolTip))]
    public class LightSystemToolTip : ToolTip
    {
        private readonly ToolTipColors colors = new ToolTipColors();


        [Category("Appearance")]
        [Description("Colors that replace the theme's in single states, every color left empty follows the theme.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public ToolTipColors Colors
        {
            get { return this.colors; }
        }


        public LightSystemToolTip()
        {
            this.Init();
        }


        public LightSystemToolTip(IContainer container) : base(container)
        {
            this.Init();
        }


        private void Init()
        {
            this.OwnerDraw = true;
            this.Draw += LightSystemToolTip_Draw;
            this.Popup += LightSystemToolTip_Popup;
        }


        private void LightSystemToolTip_Popup(object sender, PopupEventArgs e)
        {
            string text = this.GetToolTip(e.AssociatedControl);
            Size size = TextRenderer.MeasureText(text, Typography.Body, new Size(320, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            e.ToolTipSize = new Size(size.Width + 18, size.Height + 14);
        }


        private void LightSystemToolTip_Draw(object sender, DrawToolTipEventArgs e)
        {
            Palette palette = Theme.Palette;
            Color background = Rendering.Compose(this.colors.Fill.Resolve(ColorState.Default, palette.FlyoutBackground), palette.FlyoutBackground);
            Color border = this.colors.Border.Resolve(ColorState.Default, palette.FlyoutStroke);
            Color text = this.colors.Text.Resolve(ColorState.Default, palette.TextPrimary);

            using (SolidBrush brush = new SolidBrush(background))
            using (Pen pen = new Pen(border))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
                e.Graphics.DrawRectangle(pen, 0, 0, e.Bounds.Width - 1, e.Bounds.Height - 1);
            }

            Rectangle textRect = new Rectangle(9, 7, e.Bounds.Width - 18, e.Bounds.Height - 14);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, Typography.Body, textRect, Rendering.Compose(text, background), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }
}
