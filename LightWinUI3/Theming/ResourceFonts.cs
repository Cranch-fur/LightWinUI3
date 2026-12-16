using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;






namespace LightWinUI3
{
    /*
        * The ResourceFont property of every LightWinUI3 control with text: a family from the program's font files (see LightFonts) used
        * instead of the family of the control's Font, whose size and style still count. Empty leaves Font as it is.
        *
        * The family is put into the control's Font, so everything that draws with it, and the native boxes inside text inputs, use it.
        * Text a control draws in one of the WinUI text styles (a card's header, a label's TextStyle) goes through Resolve.
        * When Font is set again (the designer's code, code of the program), the family goes back in. A control whose size came from its
        * parent keeps following the parent's size and style.
    */
    internal static class ResourceFonts
    {
        private sealed class State
        {
            public string Family = string.Empty;
            public bool IsApplied;
            public bool IsApplying;

            /* The font this put into the control, and whether its size and style are the parent's (the control's Font wasn't set). */
            public Font Own;
            public bool IsAmbient = true;
            public Control WatchedParent;
            public EventHandler ParentFontChanged;
            public readonly Dictionary<long, Font> Styled = new Dictionary<long, Font>();
        }


        private static readonly ConditionalWeakTable<Control, State> states = new ConditionalWeakTable<Control, State>();






        public static string GetFamily(Control control)
        {
            State state;
            return states.TryGetValue(control, out state) ? state.Family : string.Empty;
        }


        public static void SetFamily(Control control, string family)
        {
            family = (family ?? string.Empty).Trim();

            State state;
            if (states.TryGetValue(control, out state) == false)
            {
                if (family.Length == 0)
                    return;

                state = new State();
                states.Add(control, state);
                control.FontChanged += Control_FontChanged;
                control.ParentChanged += Control_ParentChanged;
                control.HandleCreated += Control_Changed;
                control.Disposed += Control_Disposed;
                LightFonts.Changed += new FontsChangedHandler(control).Handle;
            }

            if (string.Equals(state.Family, family, StringComparison.Ordinal))
                return;

            state.Family = family;
            ClearStyled(state);

            if (family.Length == 0)
                Restore(control, state);
            else
                Apply(control, state);

            control.Invalidate(true);
        }


        /*
            * Whether the designer writes the control's Font into the form's code: not when it's the font ResourceFont made from the parent's
            * size, so the control keeps following its parent; as WinForms decides otherwise.
        */
        public static bool ShouldSerializeFont(Control control)
        {
            State state;
            if (states.TryGetValue(control, out state) && state.IsAmbient && state.Own != null && ReferenceEquals(control.Font, state.Own))
                return false;

            MethodInfo method = typeof(Control).GetMethod("ShouldSerializeFont", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null);
            return method == null || (bool)method.Invoke(control, null);
        }


        /* A font in one of the WinUI text styles, in the control's family when it has one. */
        public static Font Resolve(Control control, Font font)
        {
            State state;
            if (font == null || states.TryGetValue(control, out state) == false || state.Family.Length == 0)
                return font;

            if (string.Equals(font.FontFamily.Name, state.Family, StringComparison.OrdinalIgnoreCase))
                return font;

            if (LightFonts.FindFamily(state.Family) == null)
                return font;

            long key = (long)Math.Round(font.SizeInPoints * 100f) << 8 | (long)font.Style;
            Font styled;
            if (state.Styled.TryGetValue(key, out styled) == false)
            {
                styled = LightFonts.CreateFont(state.Family, font.SizeInPoints, font.Style);
                state.Styled[key] = styled;
            }

            return styled;
        }






        /* LightFonts.Changed is static: the handler holds the control weakly so a forgotten control can still be collected. */
        private sealed class FontsChangedHandler
        {
            private readonly WeakReference reference;


            public FontsChangedHandler(Control control)
            {
                this.reference = new WeakReference(control);
            }


            public void Handle(object sender, EventArgs e)
            {
                Control control = this.reference.Target as Control;
                if (control == null || control.IsDisposed)
                {
                    LightFonts.Changed -= this.Handle;
                    return;
                }

                State state;
                if (states.TryGetValue(control, out state) && state.Family.Length > 0 && state.IsApplied == false)
                {
                    ClearStyled(state);
                    Apply(control, state);
                    control.Invalidate(true);
                }
            }
        }


        /* Font set by someone else: its size and style are kept from now on, the family goes back in. */
        private static void Control_FontChanged(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            State state;
            if (states.TryGetValue(control, out state) == false || state.IsApplying || state.Family.Length == 0)
                return;

            if (ReferenceEquals(control.Font, state.Own) == false)
                state.IsAmbient = IsFontSet(control) == false;

            Apply(control, state);
        }


        private static void Control_ParentChanged(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            State state;
            if (states.TryGetValue(control, out state) == false)
                return;

            WatchParent(control, state);
            if (state.Family.Length > 0)
            {
                ClearStyled(state);
                Apply(control, state);
                control.Invalidate(true);
            }
        }


        private static void WatchParent(Control control, State state)
        {
            if (state.WatchedParent == control.Parent)
                return;

            if (state.WatchedParent != null)
                state.WatchedParent.FontChanged -= state.ParentFontChanged;

            if (state.ParentFontChanged == null)
                state.ParentFontChanged = new ParentFontHandler(control).Handle;

            state.WatchedParent = control.Parent;
            if (state.WatchedParent != null)
                state.WatchedParent.FontChanged += state.ParentFontChanged;
        }


        /* A parent's font changed: a control following the parent's size takes the new one. */
        private sealed class ParentFontHandler
        {
            private readonly Control control;


            public ParentFontHandler(Control control)
            {
                this.control = control;
            }


            public void Handle(object sender, EventArgs e)
            {
                State state;
                if (this.control.IsDisposed == false && states.TryGetValue(this.control, out state) && state.IsAmbient && state.Family.Length > 0)
                    Apply(this.control, state);
            }
        }


        /* Whether the control's Font was set rather than taken from its parent, as the designer sees it. */
        private static bool IsFontSet(Control control)
        {
            PropertyDescriptor property = TypeDescriptor.GetProperties(control)["Font"];
            return property != null && property.ShouldSerializeValue(control);
        }


        /* Placed on a form or given a window: the fonts of the form's project may be found now. */
        private static void Control_Changed(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            State state;
            if (states.TryGetValue(control, out state) && state.Family.Length > 0 && state.IsApplied == false)
            {
                ClearStyled(state);
                Apply(control, state);
                control.Invalidate(true);
            }
        }


        private static void Control_Disposed(object sender, EventArgs e)
        {
            Control control = (Control)sender;
            State state;
            if (states.TryGetValue(control, out state))
                ClearStyled(state);

            if (state != null && state.WatchedParent != null)
                state.WatchedParent.FontChanged -= state.ParentFontChanged;

            control.FontChanged -= Control_FontChanged;
            control.ParentChanged -= Control_ParentChanged;
            control.HandleCreated -= Control_Changed;
            control.Disposed -= Control_Disposed;
        }






        private static void Apply(Control control, State state)
        {
            LoadProjectFonts(control);

            /* Not loaded yet: the control keeps its font until the family turns up. */
            FontFamily family = LightFonts.FindFamily(state.Family);
            state.IsApplied = family != null;
            if (family == null)
                return;

            WatchParent(control, state);

            Font current = control.Font;
            if (ReferenceEquals(current, state.Own) == false && IsFontSet(control))
                state.IsAmbient = false;

            /* The size and style to keep: the parent's while the control follows it, otherwise the control's own. */
            Font basis = current;
            if (state.IsAmbient)
                basis = control.Parent != null ? control.Parent.Font : Control.DefaultFont;

            if (string.Equals(current.FontFamily.Name, family.Name, StringComparison.OrdinalIgnoreCase) && Math.Abs(current.SizeInPoints - basis.SizeInPoints) < 0.01f && current.Style == basis.Style)
                return;

            state.IsApplying = true;
            try
            {
                state.Own = LightFonts.CreateFont(state.Family, basis.SizeInPoints, basis.Style);
                control.Font = state.Own;
            }
            finally
            {
                state.IsApplying = false;
            }
        }


        /* Emptied: back to the family the parent gives, at the size and style the control had. */
        private static void Restore(Control control, State state)
        {
            if (state.IsApplied == false)
                return;

            state.IsApplied = false;
            Font current = control.Font;
            Font ambient = control.Parent != null ? control.Parent.Font : Control.DefaultFont;

            state.IsApplying = true;
            try
            {
                if (state.IsAmbient)
                    control.ResetFont();
                else
                    control.Font = new Font(ambient.FontFamily, current.SizeInPoints, current.Style);
            }
            finally
            {
                state.IsApplying = false;
            }
        }


        /*
            * The fonts of the projects the control comes from: the program's own are found by LightFonts, a form in a class library or
            * a control in Visual Studio's designer, where the program isn't running, need their assembly read.
        */
        private static void LoadProjectFonts(Control control)
        {
            ISite site = control.Site;
            if (site != null && site.DesignMode)
                ResourceFontConverter.LoadDesignerProject(site);

            for (Control part = control; part != null; part = part.Parent)
            {
                LightFonts.AddResources(part.GetType().Assembly);
                if (part.Site != null && part.Site.DesignMode)
                    ResourceFontConverter.LoadDesignerProject(part.Site);
            }
        }


        private static void ClearStyled(State state)
        {
            foreach (Font font in state.Styled.Values)
                font.Dispose();

            state.Styled.Clear();
        }
    }
}
