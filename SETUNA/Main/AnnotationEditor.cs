using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace SETUNA.Main
{
    internal sealed class AnnotationEditor : Form
    {
        private readonly Bitmap source;
        private readonly bool capturing;
        private readonly float zoom;
        private readonly Point origin;
        private readonly FlowLayoutPanel bar = new FlowLayoutPanel();
        private readonly List<Button> tools = new List<Button>();
        private readonly Stack<State> undo = new Stack<State>(), redo = new Stack<State>();
        private MarkTool tool;
        private Color ink = Color.FromArgb(240, 55, 65);
        private int stroke = 3, fontSize = 22;
        private int selected = -1;
        private Point start;
        private State state, before;
        private bool resize, editing;
        private int handle = -1;
        private Button editText, deleteButton;
        private Button palette, thickness, sizeButton, undoButton, redoButton;
        private bool alternate;

        // Completed marks are shared between snapshots. Replace a mark before editing it.
        private sealed class State
        {
            public Rectangle Crop;
            public List<Annotation> Marks;
            public State Copy() => new State { Crop = Crop, Marks = new List<Annotation>(Marks) };
        }

        public Rectangle Crop => state.Crop;
        private Annotation Active => selected < 0 ? null : state.Marks[selected];
        private int Grip => Math.Max(5, (int)(6 / zoom));

        public AnnotationEditor(Bitmap image, Rectangle screen, Rectangle crop, List<Annotation> marks = null)
        {
            source = image;
            capturing = marks == null;
            state = new State { Crop = crop, Marks = marks ?? new List<Annotation>() };
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen;
            ShowInTaskbar = false;
            TopMost = DoubleBuffered = KeyPreview = true;
            BackColor = Color.FromArgb(27, 30, 37);
            zoom = capturing ? 1 : Math.Min(1f, Math.Min((Width - 24f) / source.Width, (Height - 112f) / source.Height));
            origin = new Point((int)((Width - source.Width * zoom) / 2), (int)((Height - source.Height * zoom) / 2));
            BuildBar();
            Choose(state.Marks.Count == 0 ? MarkTool.矩形 : MarkTool.选择);
            Shown += (s, e) => PlaceBar();
        }

        private Button Add(string label, Action click)
        {
            var button = new Button { Text = label, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ForeColor = Color.White, BackColor = bar.BackColor, FlatStyle = FlatStyle.Flat,
                Margin = new Padding(1), Padding = new Padding(3, 4, 3, 4), TabStop = false };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => click();
            bar.Controls.Add(button);
            return button;
        }

        private void BuildBar()
        {
            bar.BackColor = Color.FromArgb(44, 48, 59);
            bar.Font = new Font("Microsoft YaHei UI", 9);
            bar.Padding = new Padding(4);
            bar.AutoSize = true;
            bar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            bar.MaximumSize = new Size(Width - 16, 0);
            Controls.Add(bar);
            foreach (MarkTool kind in Enum.GetValues(typeof(MarkTool)))
                if (capturing || kind != MarkTool.选区)
                    tools.Add(Add(kind.ToString(), () => Choose(kind)));
            palette = Add("● 颜色", PickColor);
            thickness = Add("", () => Pick(thickness, new[] { 1, 2, 3, 5, 8, 12 }, n =>
            {
                stroke = n;
                Change(m => m.Stroke = n);
            }));
            sizeButton = Add("", () => Pick(sizeButton, new[] { 12, 16, 18, 22, 28, 36, 48, 64, 96 }, n =>
            {
                fontSize = n;
                Change(m => { m.FontSize = n; m.Measure(); });
            }));
            undoButton = Add("撤销", () => Step(undo, redo));
            redoButton = Add("重做", () => Step(redo, undo));
            editText = Add("改文字", EditText);
            deleteButton = Add("删除", Delete);
            Add("复制", () => Export(false));
            Add("保存", () => Export(true));
            Add("取消", Close);
            Add(capturing ? "贴图" : "完成", Finish).BackColor = Color.FromArgb(29, 110, 235);
        }

        private void SetInk(Color color)
        {
            ink = color;
            Change(m => m.Color = ink);
        }

        private void PickColor()
        {
            var menu = new ContextMenuStrip { ShowImageMargin = false };
            foreach (var color in new[] { Color.Crimson, Color.DarkOrange, Color.Gold, Color.LimeGreen,
                Color.DodgerBlue, Color.MediumPurple, Color.Black, Color.White })
            {
                var item = menu.Items.Add("██████", null, (s, e) => SetInk(color));
                item.ForeColor = color;
                item.BackColor = Color.FromArgb(44, 48, 59);
            }
            menu.Items.Add("自定义…", null, (s, e) =>
            {
                using (var dialog = new ColorDialog { Color = ink, FullOpen = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) SetInk(dialog.Color);
            });
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(palette, 0, palette.Height);
        }

        private void Pick(Button owner, int[] values, Action<int> apply)
        {
            var menu = new ContextMenuStrip();
            foreach (int n in values) menu.Items.Add(n + " px", null, (s, e) => apply(n));
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(owner, 0, owner.Height);
        }

        private void Choose(MarkTool next)
        {
            tool = next;
            selected = -1;
            Cursor = tool == MarkTool.选择 ? Cursors.Default : Cursors.Cross;
            RefreshTools();
        }

        private void RefreshTools()
        {
            for (int i = 0; i < tools.Count; i++)
                tools[i].BackColor = i == (int)tool ? Color.RoyalBlue : bar.BackColor;
            palette.ForeColor = ink;
            palette.BackColor = ink.GetBrightness() < .32 ? Color.WhiteSmoke : bar.BackColor;
            thickness.Text = "粗 " + stroke;
            sizeButton.Text = "字 " + fontSize;
            editText.Visible = Active?.Tool == MarkTool.文字;
            deleteButton.Enabled = Active != null;
            undoButton.Enabled = undo.Count > 0;
            redoButton.Enabled = redo.Count > 0;
            PlaceBar();
            Invalidate();
        }

        private void PlaceBar()
        {
            int x = origin.X + (int)(Crop.Right * zoom) - bar.Width;
            int bottom = origin.Y + (int)(Crop.Bottom * zoom) + 10;
            int top = origin.Y + (int)(Crop.Top * zoom) - bar.Height - 10;
            int y = bottom + bar.Height <= Height ? bottom : top >= 0 ? top : Height - bar.Height - 6;
            bar.Location = new Point(Math.Max(4, Math.Min(Width - bar.Width - 4, x)),
                alternate ? (y < Height / 2 ? Height - bar.Height - 6 : 6) : y);
        }

        private void BeginEdit()
        {
            before = state;
            state = state.Copy();
        }

        private void Commit()
        {
            undo.Push(before);
            before = null;
            redo.Clear();
            RefreshTools();
        }

        private void Change(Action<Annotation> apply)
        {
            if (Active == null) { RefreshTools(); return; }
            BeginEdit();
            state.Marks[selected] = Active.Copy();
            apply(Active);
            Commit();
        }

        private void EditText()
        {
            if (Active?.Tool != MarkTool.文字) return;
            var value = AskText(Active.Text);
            if (value != null) Change(m => { m.Text = value; m.Measure(); });
        }

        private void Delete()
        {
            if (Active == null) return;
            BeginEdit();
            state.Marks.RemoveAt(selected);
            selected = -1;
            Commit();
        }

        private void Step(Stack<State> from, Stack<State> to)
        {
            if (from.Count == 0) return;
            to.Push(state);
            state = from.Pop();
            selected = -1;
            RefreshTools();
        }

        private Point Pixel(Point p) => new Point(Math.Max(0, Math.Min(source.Width, (int)((p.X - origin.X) / zoom))),
            Math.Max(0, Math.Min(source.Height, (int)((p.Y - origin.Y) / zoom))));

        private int HandleAt(Point p) => Active == null ? -1 :
            Array.FindIndex(Active.Handles(), h => GripAt(h).Contains(p));

        private int MarkAt(Point p)
        {
            if (!Crop.Contains(p)) return -1;
            int hit = state.Marks.FindLastIndex(m => m.Hit(p, Grip, false));
            return hit >= 0 ? hit : state.Marks.FindLastIndex(m => m.Hit(p, Grip, true));
        }

        private Point[] CropCorners() => new[] { Crop.Location, new Point(Crop.Right, Crop.Top),
            new Point(Crop.Left, Crop.Bottom), new Point(Crop.Right, Crop.Bottom) };

        private Rectangle GripAt(Point p) => new Rectangle(p.X - Grip, p.Y - Grip, Grip * 2, Grip * 2);

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || before != null) return;
            start = Pixel(e.Location);
            resize = false;
            bool pick = tool != MarkTool.选区 && (tool == MarkTool.选择 || !ModifierKeys.HasFlag(Keys.Control));
            handle = pick ? HandleAt(start) : -1;
            int hit = pick ? MarkAt(start) : -1;
            editing = handle >= 0 || hit >= 0;
            if (editing || tool == MarkTool.选择)
            {
                if (handle < 0) selected = hit;
                if (Active == null) { RefreshTools(); return; }
                ink = Active.Color;
                stroke = Active.Stroke;
                fontSize = Active.FontSize;
                RefreshTools();
                if (e.Clicks == 2 && Active.Tool == MarkTool.文字)
                {
                    EditText();
                    return;
                }
                BeginEdit();
            }
            else if (tool == MarkTool.选区)
            {
                var corners = CropCorners();
                int corner = Array.FindIndex(corners, p => GripAt(p).Contains(start));
                resize = !Crop.Contains(start) || corner >= 0;
                if (corner >= 0) start = corners[3 - corner];
                BeginEdit();
            }
            else
            {
                if (!Crop.Contains(start)) return;
                var mark = new Annotation { Tool = tool, A = start, B = start, Stroke = stroke, FontSize = fontSize, Color = ink };
                if (tool == MarkTool.文字)
                {
                    mark.Text = AskText("");
                    if (mark.Text == null) return;
                    mark.Measure();
                }
                if (tool == MarkTool.序号)
                    mark.Text = (state.Marks.Where(m => m.Tool == tool).Select(m => int.Parse(m.Text)).DefaultIfEmpty().Max() + 1).ToString();
                if (tool == MarkTool.画笔) mark.Path.Add(start);
                BeginEdit();
                selected = state.Marks.Count;
                state.Marks.Add(mark);
                if (tool == MarkTool.文字 || tool == MarkTool.序号) { Commit(); return; }
            }
            Capture = true;
            Invalidate();
        }

        private void DragTo(Point p)
        {
            int dx = p.X - start.X, dy = p.Y - start.Y;
            if (tool == MarkTool.选区)
            {
                var rect = before.Crop;
                if (resize) rect = Annotation.Between(start, p);
                else rect.Offset(Math.Max(-rect.Left, Math.Min(source.Width - rect.Right, dx)),
                    Math.Max(-rect.Top, Math.Min(source.Height - rect.Bottom, dy)));
                if (rect.Width >= 10 && rect.Height >= 10) state.Crop = rect;
            }
            else if (editing)
            {
                state.Marks[selected] = before.Marks[selected].Copy();
                if (handle >= 0) Active.Resize(p, handle);
                else Active.Move(dx, dy);
            }
            else
            {
                Active.B = p;
                if (tool == MarkTool.画笔 && Active.Path.Last() != p) Active.Path.Add(p);
            }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var p = Pixel(e.Location);
            if (before != null) { DragTo(p); return; }
            if (tool == MarkTool.选区) return;
            var grip = HandleAt(p);
            Cursor = grip >= 0 ? (grip == 0 || grip == 3 ? Cursors.SizeNWSE : Cursors.SizeNESW)
                : MarkAt(p) >= 0 ? Cursors.SizeAll : tool == MarkTool.选择 ? Cursors.Default : Cursors.Cross;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (before == null || e.Button != MouseButtons.Left) return;
            DragTo(Pixel(e.Location));
            if (editing && Pixel(e.Location) == start)
            {
                state = before;
                before = null;
                Invalidate();
            }
            else if (!editing && tool != MarkTool.选区 && tool != MarkTool.画笔 && Active.A == Active.B)
                CancelDrag();
            else Commit();
            Capture = false;
        }

        private void CancelDrag()
        {
            state = before;
            before = null;
            selected = -1;
            Capture = false;
            RefreshTools();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && before != null) CancelDrag();
            base.OnMouseCaptureChanged(e);
        }

        private string AskText(string initial)
        {
            using (var dialog = new Form { Text = "文字标注", StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(380, 144), MinimizeBox = false, MaximizeBox = false,
                FormBorderStyle = FormBorderStyle.FixedDialog, ShowInTaskbar = false })
            {
                var input = new TextBox { Multiline = true, AcceptsReturn = true, Text = initial,
                    Bounds = new Rectangle(10, 10, 360, 90), ScrollBars = ScrollBars.Vertical };
                var ok = new Button { Text = "确定", Bounds = new Rectangle(290, 108, 80, 28), DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "取消", Bounds = new Rectangle(200, 108, 80, 28), DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { input, ok, cancel });
                dialog.CancelButton = cancel;
                return dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(input.Text) ? input.Text : null;
            }
        }

        private void DrawMarks(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (var mark in state.Marks) mark.Draw(g, source);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TranslateTransform(origin.X, origin.Y);
            g.ScaleTransform(zoom, zoom);
            g.DrawImageUnscaled(source, 0, 0);
            var saved = g.Save();
            g.ExcludeClip(Crop);
            using (var shade = new SolidBrush(Color.FromArgb(135, 0, 0, 0)))
                g.FillRectangle(shade, 0, 0, source.Width, source.Height);
            g.Restore(saved);
            var clip = g.Save();
            g.SetClip(Crop, CombineMode.Intersect);
            DrawMarks(g);
            g.Restore(clip);
            using (var line = new Pen(Color.DeepSkyBlue, 1 / zoom))
            {
                g.DrawRectangle(line, Crop);
                if (tool == MarkTool.选区)
                    foreach (var corner in CropCorners())
                        g.FillRectangle(Brushes.DeepSkyBlue, GripAt(corner));
                if (Active != null && before == null)
                {
                    line.DashStyle = DashStyle.Dash;
                    g.DrawRectangle(line, Active.Bounds);
                    line.DashStyle = DashStyle.Solid;
                    foreach (var corner in Active.Handles())
                    {
                        g.FillRectangle(Brushes.White, GripAt(corner));
                        g.DrawRectangle(line, GripAt(corner));
                    }
                }
            }
        }

        internal Bitmap Render()
        {
            var output = new Bitmap(Crop.Width, Crop.Height);
            using (var g = Graphics.FromImage(output))
            {
                g.TranslateTransform(-Crop.X, -Crop.Y);
                g.DrawImageUnscaled(source, 0, 0);
                DrawMarks(g);
            }
            return output;
        }

        private void Export(bool save)
        {
            try
            {
                using (var output = Render())
                {
                    if (save)
                    {
                        using (var picker = new SaveFileDialog { Filter = "PNG 图片|*.png", DefaultExt = "png",
                            FileName = "P-SETUNA_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") })
                        {
                            if (picker.ShowDialog(this) != DialogResult.OK) return;
                            output.Save(picker.FileName, ImageFormat.Png);
                        }
                    }
                    else Clipboard.SetImage(output);
                }
                if (capturing) Close();
                else Finish();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "导出失败"); }
        }

        private void Finish() => DialogResult = DialogResult.OK;

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (before != null)
            {
                if (key == Keys.Escape) CancelDrag();
                return true;
            }
            switch (key)
            {
                case Keys.Escape: Close(); break;
                case Keys.Enter: Finish(); break;
                case Keys.F2: EditText(); break;
                case Keys.Back: case Keys.Delete: Delete(); break;
                case Keys.Control | Keys.Z: Step(undo, redo); break;
                case Keys.Control | Keys.Y: Step(redo, undo); break;
                case Keys.Control | Keys.C: Export(false); break;
                case Keys.Control | Keys.S: Export(true); break;
                case Keys.Tab: alternate = !alternate; PlaceBar(); break;
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                    var delta = new Point(key == Keys.Left ? -1 : key == Keys.Right ? 1 : 0,
                        key == Keys.Up ? -1 : key == Keys.Down ? 1 : 0);
                    if (tool == MarkTool.选区)
                    {
                        BeginEdit();
                        start = Point.Empty;
                        resize = false;
                        DragTo(delta);
                        Commit();
                    }
                    else Change(m => m.Move(delta.X, delta.Y));
                    break;
                default: return base.ProcessCmdKey(ref msg, key);
            }
            return true;
        }

        private void ApplyTo(ScrapBase scrap)
        {
            using (var output = Render()) scrap.Image = output;
            if (state.Marks.Count == 0) return;
            scrap.Original = source.Clone(Crop, PixelFormat.Format32bppArgb);
            scrap.Marks = state.Marks.Select(m =>
            {
                var copy = m.Copy();
                copy.Move(-Crop.X, -Crop.Y);
                return copy;
            }).ToList();
        }

        private bool RunEditor(Form owner)
        {
            Layer.LayerManager.Instance.SuspendRefresh();
            try { return ShowDialog(owner) == DialogResult.OK; }
            finally { Layer.LayerManager.Instance.ResumeRefresh(); }
        }

        internal static void Edit(ScrapBase scrap)
        {
            if (scrap == null || scrap.IsDisposed || scrap.Image == null) return;
            using (var image = new Bitmap(scrap.Original ?? scrap.Image))
            using (var editor = new AnnotationEditor(image, Screen.FromControl(scrap).Bounds,
                new Rectangle(Point.Empty, image.Size), scrap.Marks ?? new List<Annotation>()))
                if (editor.RunEditor(scrap) && !scrap.IsDisposed)
                    editor.ApplyTo(scrap);
        }

        internal static void CaptureSelection(ScrapBook book, Rectangle crop)
        {
            var screen = CaptureForm.TargetScreen.Bounds;
            crop.Offset(-screen.X, -screen.Y);
            crop.Intersect(new Rectangle(Point.Empty, screen.Size));
            if (crop.Width < 1 || crop.Height < 1) return;
            using (var editor = new AnnotationEditor((Bitmap)CaptureForm.ImgSnap, screen, crop))
            {
                if (!editor.RunEditor(null)) return;
                var scrap = new ScrapBase();
                editor.ApplyTo(scrap);
                var bounds = editor.Crop;
                bounds.Offset(screen.Location);
                scrap.Bounds = bounds;
                book.AddScrapThenDo(scrap);
            }
        }
    }
}
