using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SETUNA.Main
{
    public partial class SplashForm : BaseForm
    {
        public SplashForm()
        {
            InitializeComponent();
            Text = "P-SETUNA";
            Click += (s, e) => Close();
            SplashTimer.Tick += (s, e) => Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(ClientSize.Width / 480f, ClientSize.Height / 220f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(17, 26, 44));
            using (var title = new Font("Segoe UI", 39, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var details = new Font("Microsoft YaHei UI", 14, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
            {
                g.DrawImage(Brand.Mascot, 28, 6, 144, 144);
                g.DrawString("P-SETUNA", title, Brushes.White, 180, 35);
                g.DrawString("截图   /   标注   /   贴图", details, Brushes.LightSkyBlue, 186, 96);
                g.DrawString("v" + GetType().Assembly.GetName().Version, small, Brushes.LightSteelBlue, 371, 100);
                g.DrawLine(Pens.DarkSlateGray, 60, 155, 420, 155);
                g.DrawString("基于 tylearymf/SETUNA2 修改", details, Brushes.LightSteelBlue, 58, 173);
                g.DrawString("by pan", small, Brushes.LightSteelBlue, 380, 176);
            }
        }
    }
}
