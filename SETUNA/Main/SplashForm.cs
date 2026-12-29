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
            Text = "Pan";
            Click += (s, e) => Close();
            SplashTimer.Tick += (s, e) => Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(ClientSize.Width / 480f, ClientSize.Height / 220f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(17, 26, 44));
            using (var accent = new Pen(Color.FromArgb(73, 226, 197), 6) {
                LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var title = new Font("Segoe UI", 54, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var details = new Font("Microsoft YaHei UI", 14, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
            {
                g.DrawLines(accent, new[] { new Point(65, 76), new Point(65, 52), new Point(89, 52) });
                g.DrawLines(accent, new[] { new Point(128, 91), new Point(128, 115), new Point(104, 115) });
                g.DrawLine(accent, 70, 110, 120, 60);
                g.DrawLines(accent, new[] { new Point(94, 60), new Point(120, 60), new Point(120, 86) });
                g.DrawString("Pan", title, Brushes.White, 153, 35);
                g.DrawString("截图   /   标注   /   贴图", details, accent.Brush, 161, 107);
                g.DrawString("v" + GetType().Assembly.GetName().Version, small, Brushes.LightSteelBlue, 365, 54);
                g.DrawLine(Pens.DarkSlateGray, 60, 155, 420, 155);
                g.DrawString("基于 tylearymf/SETUNA2 修改", details, Brushes.LightSteelBlue, 58, 173);
                g.DrawString("caticat/SETUNA2", small, Brushes.LightSteelBlue, 326, 176);
            }
        }
    }
}
