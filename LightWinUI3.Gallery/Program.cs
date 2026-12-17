using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;






namespace LightWinUI3.Gallery
{
    internal static class Program
    {
        static void ExceptionHandler(object sender, ThreadExceptionEventArgs e)
        {
            LightMessageBox.Show(e.Exception.ToString(), "LightWinUI3 Gallery Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }




        /*
            * LightWinUI3.Gallery.exe                        - opens the gallery.
            * LightWinUI3.Gallery.exe --export <folder>      - writes PreviewSheet_Dark.png and PreviewSheet_Light.png to the folder and exits.
            * LightWinUI3.Gallery.exe --export-docs <folder> - writes the README pictures, one per group and theme, to the folder and exits.
        */
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += new ThreadExceptionEventHandler(ExceptionHandler);


            if (args.Length >= 1 && args[0] == "--export")
            {
                string folder = args.Length >= 2 ? args[1] : Environment.CurrentDirectory;
                Directory.CreateDirectory(folder);
                PreviewSheet.ExportAll(folder);
                return 0;
            }


            if (args.Length >= 1 && args[0] == "--export-docs")
            {
                string folder = args.Length >= 2 ? args[1] : Environment.CurrentDirectory;
                Directory.CreateDirectory(folder);
                PreviewSheet.ExportDocs(folder);
                return 0;
            }


            Application.Run(new MainForm());
            return 0;
        }
    }
}
