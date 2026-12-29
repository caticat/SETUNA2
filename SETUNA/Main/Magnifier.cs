using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SETUNA.Main
{
    public partial class Magnifier : Form
    {
        private Point pixel;
        private const int Cell = 10;

        public Magnifier()
        {
            InitializeComponent();
            ShowInTaskbar = false;
            BackColor = label1.BackColor = Color.FromArgb(34, 38, 46);
            label1.ForeColor = Color.White;
            int width = Math.Max(230, label1.Font.Height * 18);
            width = width / 20 * 20 + Cell;
            pictureBox1.Bounds = new Rectangle(2, 2, width, 110);
            label1.Bounds = new Rectangle(2, 113, width, label1.Font.Height * 3 + 10);
            ClientSize = new Size(width + 4, label1.Bottom + 2);
            pictureBox1.Paint += PaintPixels;
        }

        protected override bool ShowWithoutActivation => true;

        private static Point Local(Point p)
        {
            var bounds = CaptureForm.TargetScreen.Bounds;
            return new Point(Math.Max(0, Math.Min(bounds.Width - 1, p.X - bounds.X)),
                Math.Max(0, Math.Min(bounds.Height - 1, p.Y - bounds.Y)));
        }

        internal static Color Sample(Point p)
        {
            var local = Local(p);
            return ((Bitmap)CaptureForm.ImgSnap).GetPixel(local.X, local.Y);
        }

        internal static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public void SetText(int x, int y, int width, int height)
        {
            var bounds = CaptureForm.TargetScreen.Bounds;
            var p = new Point(x, y);
            pixel = Local(p);
            var c = Sample(p);
            label1.Text = $"X {x}  Y {y}   {width} × {height}\nRGB {c.R}, {c.G}, {c.B}   {Hex(c)}\nC 复制颜色   方向键微调";
            Location = new Point(x + Width + 20 < bounds.Right ? x + 18 : x - Width - 18,
                y + Height + 20 < bounds.Bottom ? y + 18 : y - Height - 18);
            pictureBox1.Invalidate();
        }

        private void PaintPixels(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            var rect = pictureBox1.ClientRectangle;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(CaptureForm.ImgSnap, rect, pixel.X - rect.Width / Cell / 2,
                pixel.Y - rect.Height / Cell / 2, rect.Width / Cell, rect.Height / Cell, GraphicsUnit.Pixel);
            var center = new Rectangle((rect.Width - Cell) / 2, (rect.Height - Cell) / 2, Cell, Cell);
            g.DrawRectangle(Pens.White, center);
            g.DrawRectangle(Pens.Black, Rectangle.Inflate(center, 1, 1));
        }

        private void Magnifier_VisibleChanged(object sender, EventArgs e)
        {
            if (Visible) TopMost = true;
        }
    }
}
