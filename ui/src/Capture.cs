using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TabBalanceUI
{
    internal static class Snapper
    {
        public static void Grab(Form f, string path)
        {
            f.Refresh();
            for (int i = 0; i < 8; i++) Application.DoEvents();
            using (Bitmap bmp = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }

        public static void GrabDialog(Form f, string path)
        {
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000, -32000);
            f.Show();
            for (int i = 0; i < 10; i++) Application.DoEvents();
            System.Threading.Thread.Sleep(120);
            Grab(f, path);
            f.Hide();
        }
    }
}
