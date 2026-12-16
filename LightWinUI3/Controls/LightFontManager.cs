using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;






namespace LightWinUI3
{
    /*
        * A component without a window, like Timer: drop it on a form and every LightWinUI3 control uses one font.
        * Font picks an installed font, ResourceFont a font built into the program (see LightFonts), which wins when both are set.
        * It also gives controls without a ResourceFont property of their own (the WinForms ones) a "ResourceFont on lightFontManager1"
        * property, a built in font for that control alone. LightWinUI3 controls have ResourceFont themselves.
    */
    [ToolboxItem(true)]
    [ToolboxBitmap(typeof(FontDialog))]
    [DefaultProperty("ResourceFont")]
    [ProvideProperty("ResourceFont", typeof(Control))]
    [Description("Sets the font of every LightWinUI3 control, from the installed fonts or from font files in the project's resources, and of single controls.")]
    public class LightFontManager : Component, IExtenderProvider, ISupportInitialize
    {
        private readonly Dictionary<Control, string> controlFonts = new Dictionary<Control, string>();
        private Font font = null;
        private string resourceFont = string.Empty;
        private bool isApplicationWide = true;
        private ContainerControl containerControl = null;
        private bool isInitializing = false;
        private bool hasSetTypography = false;


        public LightFontManager()
        {
        }


        public LightFontManager(IContainer container)
        {
            if (container != null)
                container.Add(this);
        }






        [Category("Appearance")]
        [Description("An installed font for body text: its family and size, the other text styles keep their WinUI proportions. Empty keeps the system font, Segoe UI Variable on Windows 11.")]
        [DefaultValue(null)]
        public Font Font
        {
            get { return this.font; }
            set
            {
                this.font = value;
                this.Apply();
            }
        }


        [Category("Appearance")]
        [Description("A font family from .ttf, .otf or .ttc files in the project: Build Action \"Embedded resource\", the Resources page of the project properties, or a Fonts folder next to the program. Used instead of Font's family, Font's size still counts.")]
        [DefaultValue("")]
        [TypeConverter(typeof(ResourceFontConverter))]
        [RefreshProperties(RefreshProperties.Repaint)]
        public string ResourceFont
        {
            get { return this.resourceFont; }
            set
            {
                this.resourceFont = value ?? string.Empty;
                this.Apply();
            }
        }


        [Category("Behavior")]
        [Description("True sets the font of the whole program: every LightWinUI3 control in every window, menus and tool tips included. False sets it for this form only.")]
        [DefaultValue(true)]
        public bool ApplicationWide
        {
            get { return this.isApplicationWide; }
            set
            {
                this.isApplicationWide = value;
                this.Apply();
            }
        }


        /* The form whose font is set, filled in by the designer like ErrorProvider's. */
        [Category("Behavior")]
        [Description("The form whose font is set. The designer fills it in.")]
        [DefaultValue(null)]
        public ContainerControl ContainerControl
        {
            get { return this.containerControl; }
            set
            {
                this.containerControl = value;
                this.Apply();
            }
        }


        public override ISite Site
        {
            get { return base.Site; }
            set
            {
                base.Site = value;
                if (value == null || this.containerControl != null)
                    return;

                IDesignerHost host = value.GetService(typeof(IDesignerHost)) as IDesignerHost;
                if (host != null)
                    this.containerControl = host.RootComponent as ContainerControl;
            }
        }






        bool IExtenderProvider.CanExtend(object extendee)
        {
            return extendee is Control && extendee != this.containerControl && HasOwnResourceFont((Control)extendee) == false;
        }


        /* LightWinUI3 controls have the property themselves: setting it here (code written for 1.3.0) sets theirs. */
        private static bool HasOwnResourceFont(Control control)
        {
            return control.GetType().GetProperty("ResourceFont", typeof(string)) != null;
        }


        [Category("Appearance")]
        [Description("A font family from the project's font files for this control alone. Its Font property still sets the size and style.")]
        [DefaultValue("")]
        [TypeConverter(typeof(ResourceFontConverter))]
        [DisplayName("ResourceFont")]
        public string GetResourceFont(Control control)
        {
            if (control != null && HasOwnResourceFont(control))
                return ResourceFonts.GetFamily(control);

            string family;
            return control != null && this.controlFonts.TryGetValue(control, out family) ? family : string.Empty;
        }


        public void SetResourceFont(Control control, string family)
        {
            if (control == null)
                return;

            if (HasOwnResourceFont(control))
            {
                ResourceFonts.SetFamily(control, family);
                return;
            }

            if (string.IsNullOrEmpty(family))
            {
                bool hadFont = this.controlFonts.Remove(control);
                control.Disposed -= Control_Disposed;

                /* Back to the font the form gives it, at the size it had. */
                if (hadFont && this.isInitializing == false && control.Parent != null)
                    control.Font = new Font(control.Parent.Font.FontFamily, control.Font.Size, control.Font.Style);

                return;
            }

            if (this.controlFonts.ContainsKey(control) == false)
                control.Disposed += Control_Disposed;

            this.controlFonts[control] = family;

            if (this.isInitializing == false)
            {
                this.LoadProjectFonts();
                ApplyControlFont(control, family);
            }
        }


        private void Control_Disposed(object sender, EventArgs e)
        {
            this.controlFonts.Remove((Control)sender);
        }






        /* The designer sets every property between these two, the fonts are applied once at the end. */
        public void BeginInit()
        {
            this.isInitializing = true;
        }


        public void EndInit()
        {
            this.isInitializing = false;
            this.Apply();
        }


        /* Sets the fonts again, after code changed a control's Font for instance. */
        public void Apply()
        {
            if (this.isInitializing)
                return;

            this.LoadProjectFonts();

            bool hasFont = this.font != null || string.IsNullOrEmpty(this.resourceFont) == false;

            /* Emptied again, or narrowed to the form: the program goes back to the system font. */
            if (this.hasSetTypography && (hasFont == false || this.isApplicationWide == false))
            {
                Typography.SetFont(null, Typography.DefaultBodySize);
                this.hasSetTypography = false;
            }

            if (hasFont)
            {
                string family = string.IsNullOrEmpty(this.resourceFont) ? this.font.FontFamily.Name : this.resourceFont;
                float size = this.font != null ? this.font.SizeInPoints : Typography.DefaultBodySize;

                if (this.isApplicationWide)
                {
                    Typography.SetFont(family, size);
                    this.hasSetTypography = true;
                }

                if (this.containerControl != null)
                    this.containerControl.Font = this.isApplicationWide ? Typography.Body : LightFonts.CreateFont(family, size, FontStyle.Regular);
            }

            foreach (KeyValuePair<Control, string> pair in new List<KeyValuePair<Control, string>>(this.controlFonts))
                ApplyControlFont(pair.Key, pair.Value);
        }


        private static void ApplyControlFont(Control control, string family)
        {
            if (control.IsDisposed)
                return;

            Font current = control.Font;
            if (string.Equals(current.FontFamily.Name, family, StringComparison.OrdinalIgnoreCase) && LightFonts.IsLoaded(family))
                return;

            control.Font = LightFonts.CreateFont(family, current.Size, current.Style);
        }


        /* The fonts of the assembly the form was built in, which need not be the program's. */
        private void LoadProjectFonts()
        {
            if (this.containerControl != null)
                LightFonts.AddResources(this.containerControl.GetType().Assembly);

            ResourceFontConverter.LoadDesignerProject(this.Site);
        }
    }






    /* Lists the families of the project's font files in the Properties window, any other name can be typed. */
    public class ResourceFontConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }


        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return false;
        }


        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            LoadDesignerProject(context);

            List<string> names = new List<string>();
            names.Add(string.Empty);
            names.AddRange(LightFonts.FamilyNames);
            return new StandardValuesCollection(names);
        }


        /* In Visual Studio the program isn't running, its assembly is found through the form being designed. */
        internal static void LoadDesignerProject(IServiceProvider services)
        {
            if (services == null)
                return;

            try
            {
                IDesignerHost host = services.GetService(typeof(IDesignerHost)) as IDesignerHost;
                ITypeResolutionService types = services.GetService(typeof(ITypeResolutionService)) as ITypeResolutionService;
                if (host == null || types == null || string.IsNullOrEmpty(host.RootComponentClassName))
                    return;

                Type rootType = types.GetType(host.RootComponentClassName, false);
                if (rootType != null)
                    LightFonts.AddResources(rootType.Assembly);
            }
            catch (Exception)
            {
                /* Typing the family name still works. */
            }
        }
    }
}
