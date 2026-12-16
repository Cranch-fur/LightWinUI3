using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using LightWinUI3.Native;






namespace LightWinUI3
{
    /*
        * Fonts built into the program: .ttf, .otf and .ttc files from its resources or a Fonts folder next to it.
        * They are loaded for this process only, nothing is installed. GDI+ text and GDI text (TextRenderer, native edit boxes) both find them by family name.
        * The program's own resources are found by themselves: files with the Build Action "Embedded resource", and files added on the Resources page of the project properties.
    */
    public static class LightFonts
    {
        private static readonly PrivateFontCollection collection = new PrivateFontCollection();
        private static readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> loadedFonts = new HashSet<string>();
        private static readonly HashSet<Assembly> scannedAssemblies = new HashSet<Assembly>();
        private static bool isDefaultsLoaded = false;


        /* Raised when new families were loaded. */
        public static event EventHandler Changed;


        /* The names of the families loaded from font files, in the order they were loaded. */
        public static string[] FamilyNames
        {
            get
            {
                LoadDefaults();
                List<string> names = new List<string>(families.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);
                return names.ToArray();
            }
        }






        /* Loads a font file's bytes, true when it brought a family not loaded before. */
        public static bool Add(byte[] data)
        {
            if (IsFontData(data) == false)
                return false;

            string key = Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(data));
            if (loadedFonts.Add(key) == false)
                return false;

            /* Both GDI+ and GDI keep reading the memory, so it is never freed. */
            IntPtr memory = Marshal.AllocCoTaskMem(data.Length);
            Marshal.Copy(data, 0, memory, data.Length);

            int before = families.Count;
            try
            {
                collection.AddMemoryFont(memory, data.Length);
            }
            catch (Exception)
            {
                return false;
            }

            try
            {
                uint count = 0;
                GDI32.AddFontMemResourceEx(memory, (uint)data.Length, IntPtr.Zero, ref count);
            }
            catch (Exception)
            {
                /* Without GDI the font still draws through GDI+. */
            }

            foreach (FontFamily family in collection.Families)
            {
                if (families.ContainsKey(family.Name) == false)
                    families[family.Name] = family;
            }

            bool isNew = families.Count > before;
            if (isNew && Changed != null)
                Changed(null, EventArgs.Empty);

            return isNew;
        }


        public static bool AddFile(string path)
        {
            try
            {
                return Add(File.ReadAllBytes(path));
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }


        public static bool Add(Stream stream)
        {
            if (stream == null)
                return false;

            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return Add(memory.ToArray());
            }
        }


        /*
            * Every font in an assembly: embedded .ttf, .otf and .ttc files, and byte[] entries of its Properties.Resources classes.
            * Each assembly is read once.
        */
        public static void AddResources(Assembly assembly)
        {
            if (assembly == null || assembly.IsDynamic || scannedAssemblies.Add(assembly) == false)
                return;

            string[] names;
            try
            {
                names = assembly.GetManifestResourceNames();
            }
            catch (Exception)
            {
                return;
            }

            foreach (string name in names)
            {
                string lower = name.ToLowerInvariant();
                if (lower.EndsWith(".ttf") || lower.EndsWith(".otf") || lower.EndsWith(".ttc"))
                {
                    using (Stream stream = assembly.GetManifestResourceStream(name))
                    {
                        Add(stream);
                    }
                }
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types;
            }

            foreach (Type type in types)
            {
                if (type == null || type.Name != "Resources" || type.Namespace == null || type.Namespace.EndsWith("Properties") == false)
                    continue;

                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (property.PropertyType != typeof(byte[]) || property.GetIndexParameters().Length > 0)
                        continue;

                    try
                    {
                        Add(property.GetValue(null, null) as byte[]);
                    }
                    catch (Exception)
                    {
                        /* A resource that can't be read is skipped. */
                    }
                }
            }
        }


        /* The program's own resources and its Fonts folder, read the first time a font is asked for. */
        private static void LoadDefaults()
        {
            if (isDefaultsLoaded)
                return;

            isDefaultsLoaded = true;
            AddResources(Assembly.GetEntryAssembly());

            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts");
                if (Directory.Exists(folder))
                {
                    foreach (string path in Directory.GetFiles(folder))
                    {
                        string lower = path.ToLowerInvariant();
                        if (lower.EndsWith(".ttf") || lower.EndsWith(".otf") || lower.EndsWith(".ttc"))
                            AddFile(path);
                    }
                }
            }
            catch (Exception)
            {
                /* No folder access, the resources are enough. */
            }
        }


        /* TrueType, OpenType and font collection files begin with one of these. */
        private static bool IsFontData(byte[] data)
        {
            if (data == null || data.Length < 12)
                return false;

            uint tag = (uint)(data[0] << 24 | data[1] << 16 | data[2] << 8 | data[3]);
            return tag == 0x00010000 || tag == 0x4F54544F || tag == 0x74727565 || tag == 0x74746366;
        }






        /* Whether a family was loaded from a font file, not installed on the system. */
        public static bool IsLoaded(string familyName)
        {
            LoadDefaults();
            return familyName != null && families.ContainsKey(familyName);
        }


        /* A loaded family first, then an installed one, null when neither has the name. */
        public static FontFamily FindFamily(string familyName)
        {
            if (string.IsNullOrEmpty(familyName))
                return null;

            LoadDefaults();

            FontFamily family;
            if (families.TryGetValue(familyName, out family))
                return family;

            try
            {
                family = new FontFamily(familyName);
                if (string.Equals(family.Name, familyName, StringComparison.OrdinalIgnoreCase))
                    return family;

                family.Dispose();
            }
            catch (ArgumentException)
            {
                /* Not installed. */
            }

            return null;
        }


        /* A font of a loaded or installed family, in the closest style it has. Unknown names give the system's dialog font. */
        public static Font CreateFont(string familyName, float size, FontStyle style)
        {
            FontFamily family = FindFamily(familyName);
            if (family == null)
                return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style);

            if (family.IsStyleAvailable(style) == false)
            {
                FontStyle[] fallbacks = { style & ~FontStyle.Italic, FontStyle.Regular, FontStyle.Bold, FontStyle.Italic };
                foreach (FontStyle fallback in fallbacks)
                {
                    if (family.IsStyleAvailable(fallback))
                    {
                        style = fallback | (style & (FontStyle.Underline | FontStyle.Strikeout));
                        break;
                    }
                }
            }

            return new Font(family, size, style);
        }
    }
}
