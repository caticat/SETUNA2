using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace SETUNA.Main
{
    internal enum MarkTool { 选择, 矩形, 圆形, 箭头, 画笔, 文字, 马赛克, 序号, 选区 }

    internal sealed class Annotation
    {
        public MarkTool Tool;
        public Color Color;
        public int Stroke, FontSize;
        public string Text;
        public Point A, B;
        public List<Point> Path = new List<Point>();

        public Annotation Copy()
        {
            var copy = (Annotation)MemberwiseClone();
            copy.Path = new List<Point>(Path);
            return copy;
        }

        public static Rectangle Between(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y),
                Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        public Rectangle Bounds
        {
            get
            {
                if (Tool == MarkTool.画笔 && Path.Count > 0)
                    return Rectangle.FromLTRB(Path.Min(p => p.X), Path.Min(p => p.Y),
                        Path.Max(p => p.X), Path.Max(p => p.Y));
                if (Tool == MarkTool.序号)
                    return new Rectangle(A.X - FontSize, A.Y - FontSize, FontSize * 2, FontSize * 2);
                return Between(A, B);
            }
        }

        public void Move(int x, int y)
        {
            A.Offset(x, y);
            B.Offset(x, y);
            for (int i = 0; i < Path.Count; i++)
                Path[i] = new Point(Path[i].X + x, Path[i].Y + y);
        }

        public Point[] Handles()
        {
            if (Tool == MarkTool.箭头) return new[] { A, B };
            var r = Bounds;
            return new[] { r.Location, new Point(r.Right, r.Top), new Point(r.Left, r.Bottom), new Point(r.Right, r.Bottom) };
        }

        public bool Hit(Point p, int margin, bool interior)
        {
            var r = Bounds;
            margin += Stroke / 2;
            if (!Rectangle.Inflate(r, margin, margin).Contains(p)) return false;
            if (Tool == MarkTool.文字 || Tool == MarkTool.序号 || Tool == MarkTool.马赛克) return true;
            if (Tool == MarkTool.箭头 || Tool == MarkTool.画笔)
            {
                using (var pen = new Pen(Color, margin * 2))
                using (var line = new GraphicsPath())
                {
                    if (Tool == MarkTool.箭头) line.AddLine(A, B);
                    else if (Path.Count > 1) line.AddLines(Path.ToArray());
                    else return true;
                    return line.IsOutlineVisible(p, pen) || Handles().Any(h =>
                        Math.Abs(h.X - p.X) <= margin && Math.Abs(h.Y - p.Y) <= margin && Tool == MarkTool.箭头);
                }
            }
            if (Tool == MarkTool.矩形) return interior || !Rectangle.Inflate(r, -margin, -margin).Contains(p);
            using (var ellipse = new GraphicsPath())
            using (var pen = new Pen(Color, margin * 2))
            {
                ellipse.AddEllipse(r);
                return ellipse.IsOutlineVisible(p, pen) || (interior && ellipse.IsVisible(p));
            }
        }

        public void Resize(Point end, int handle)
        {
            var r = Bounds;
            if (Tool == MarkTool.箭头)
            {
                if (handle == 0) A = end; else B = end;
                return;
            }
            var anchor = Handles()[3 - handle];
            var target = Between(anchor, end);
            if (Tool == MarkTool.文字 || Tool == MarkTool.序号)
            {
                double sx = (double)target.Width / Math.Max(1, r.Width);
                double sy = (double)target.Height / Math.Max(1, r.Height);
                double factor = Math.Abs(sx - 1) > Math.Abs(sy - 1) ? sx : sy;
                FontSize = Math.Max(8, Math.Min(160, (int)Math.Round(FontSize * factor)));
                Measure();
                var current = Handles()[3 - handle];
                Move(anchor.X - current.X, anchor.Y - current.Y);
                return;
            }
            A = target.Location;
            B = new Point(Math.Max(A.X + 1, target.Right), Math.Max(A.Y + 1, target.Bottom));
            for (int i = 0; i < Path.Count; i++)
                Path[i] = new Point(A.X + (Path[i].X - A.X) * (B.X - A.X) / Math.Max(1, r.Width),
                    A.Y + (Path[i].Y - A.Y) * (B.Y - A.Y) / Math.Max(1, r.Height));
        }

        private Font MakeFont() => new Font("Microsoft YaHei UI", FontSize, FontStyle.Bold, GraphicsUnit.Pixel);

        public void Measure()
        {
            if (Tool != MarkTool.文字) return;
            using (var font = MakeFont())
            using (var bitmap = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bitmap))
                B = A + Size.Ceiling(g.MeasureString(Text, font));
        }

        public void Draw(Graphics g, Bitmap source)
        {
            var r = Bounds;
            using (var pen = new Pen(Color, Stroke) { LineJoin = LineJoin.Round })
            using (var brush = new SolidBrush(Color))
            {
                switch (Tool)
                {
                    case MarkTool.矩形: g.DrawRectangle(pen, r); break;
                    case MarkTool.圆形: g.DrawEllipse(pen, r); break;
                    case MarkTool.箭头:
                        if (A == B) break;
                        using (var cap = new AdjustableArrowCap(4, 5))
                        {
                            pen.CustomEndCap = cap;
                            g.DrawLine(pen, A, B);
                        }
                        break;
                    case MarkTool.画笔:
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        if (Path.Count > 1) g.DrawLines(pen, Path.ToArray());
                        else g.FillEllipse(brush, A.X - Stroke / 2, A.Y - Stroke / 2, Stroke, Stroke);
                        break;
                    case MarkTool.文字:
                        using (var font = MakeFont()) g.DrawString(Text, font, brush, A);
                        break;
                    case MarkTool.序号:
                        g.FillEllipse(brush, r);
                        using (var font = MakeFont())
                        using (var format = new StringFormat { Alignment = StringAlignment.Center,
                            LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                            g.DrawString(Text, font, Color.GetBrightness() > .65 ? Brushes.Black : Brushes.White, r, format);
                        break;
                    case MarkTool.马赛克:
                        r.Intersect(new Rectangle(Point.Empty, source.Size));
                        if (r.Width <= 0 || r.Height <= 0) break;
                        int block = Math.Max(8, Stroke * 4);
                        using (var small = new Bitmap(Math.Max(1, r.Width / block), Math.Max(1, r.Height / block)))
                        using (var sample = Graphics.FromImage(small))
                        {
                            sample.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            sample.DrawImage(source, new Rectangle(Point.Empty, small.Size), r, GraphicsUnit.Pixel);
                            var state = g.Save();
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(small, r, 0, 0, small.Width, small.Height, GraphicsUnit.Pixel);
                            g.Restore(state);
                        }
                        break;
                }
            }
        }
    }
}
