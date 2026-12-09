// 마지막왕국 스프라이트 뷰어 (.atz). 1편·2편·포에버 클라이언트 폴더를 열어 캐릭터·몬스터·마법·아이템 그림을 본다.
//
//  왼쪽: 폴더 안 .atz 파일 목록 (이름 거르기)
//  가운데: 프레임 목록 (작은 그림). "한 줄 프레임 수"를 정하면 그 수만큼 끊어 줄을 바꾼다 (방향별 동작 보기)
//  오른쪽: 고른 프레임 크게 보기. 기준점(초록 +)에 맞춰 그리므로 재생하면 실제 게임처럼 제자리에서 움직인다.
//          재생 범위: 한 줄 프레임 수를 정했으면 고른 프레임이 있는 줄, 아니면 전체
//  저장: 현재 프레임 PNG, 전체를 기준점에 맞춘 시트 PNG
//
//  명령줄: LKSpriteViewer.exe --sheet <파일.atz> <out.png> [열 수]   (확인용)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LKSpriteViewer
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 3 && args[0] == "--sheet")
            {
                try
                {
                    var a = AtzFile.Load(args[1]);
                    int cols = args.Length >= 4 ? int.Parse(args[3]) : 10;
                    using (var b = a.Sheet(cols, 0, a.Frames.Count, Color.FromArgb(255, 0, 255))) b.Save(args[2], ImageFormat.Png);
                    Console.WriteLine("{0} {1} 프레임 {2} 범위 {3}{4}", Path.GetFileName(args[1]), a.Magic, a.Frames.Count, a.Bounds, a.WideByLength ? " (길이로 2바이트 판단)" : "");
                    return 0;
                }
                catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
            }
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
    }

    // 마지막으로 연 폴더 (%LOCALAPPDATA%\LKSpriteViewer\last.txt)
    static class Config
    {
        static string FilePath { get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LKSpriteViewer"), "last.txt"); } }
        public static string LastFolder
        {
            get { try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : null; } catch { return null; } }
            set { try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, value ?? ""); } catch { } }
        }
    }

    class MainForm : Form
    {
        readonly TextBox pathBox = new TextBox(), filterBox = new TextBox();
        readonly ListView files = new ListView();
        readonly FrameGrid grid = new FrameGrid();
        readonly Preview preview = new Preview();
        readonly NumericUpDown perRow = new NumericUpDown(), fps = new NumericUpDown(), zoom = new NumericUpDown();
        readonly ComboBox backBox = new ComboBox();
        readonly CheckBox playBox = new CheckBox(), anchorBox = new CheckBox();
        readonly Label info = new Label();
        readonly Timer timer = new Timer();
        readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
        List<string[]> allFiles = new List<string[]>();   // 상대 경로, 형식, 프레임 수, 크기
        string root;
        AtzFile current;

        public MainForm(string startPath)
        {
            Text = "마지막왕국 스프라이트 뷰어";
            Width = 1400; Height = 860;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            // ── 위쪽 도구 줄 ──
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(4), WrapContents = false };
            var open = new Button { Text = "폴더 열기…", AutoSize = true };
            open.Click += (s, e) => PickFolder();
            pathBox.Width = 420;
            pathBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; OpenFolder(pathBox.Text.Trim()); } };
            var go = new Button { Text = "열기", AutoSize = true };
            go.Click += (s, e) => OpenFolder(pathBox.Text.Trim());
            top.Controls.AddRange(new Control[] { open, pathBox, go, Gap(), Lbl("거르기"), filterBox, Gap(), Lbl("한 줄 프레임 수"), perRow, Gap(), Lbl("배율"), zoom,
                                                  Gap(), Lbl("배경"), backBox, Gap(), playBox, Lbl("FPS"), fps, Gap(), anchorBox });
            filterBox.Width = 120;
            filterBox.TextChanged += (s, e) => FillList();
            perRow.Minimum = 0; perRow.Maximum = 200; perRow.Width = 50;
            perRow.ValueChanged += (s, e) => { grid.PerRow = (int)perRow.Value; };
            zoom.Minimum = 1; zoom.Maximum = 8; zoom.Value = 2; zoom.Width = 40;
            zoom.ValueChanged += (s, e) => { preview.Zoom = (int)zoom.Value; preview.Invalidate(); };
            backBox.DropDownStyle = ComboBoxStyle.DropDownList; backBox.Width = 80;
            backBox.Items.AddRange(new object[] { "체크무늬", "검정", "회색", "흰색", "분홍" });
            backBox.SelectedIndex = 0;
            backBox.SelectedIndexChanged += (s, e) => { preview.Back = backBox.SelectedIndex; grid.Back = backBox.SelectedIndex; preview.Invalidate(); grid.Invalidate(); };
            playBox.Text = "재생"; playBox.AutoSize = true; playBox.Appearance = Appearance.Button;
            playBox.CheckedChanged += (s, e) => { timer.Enabled = playBox.Checked && current != null; };
            fps.Minimum = 1; fps.Maximum = 60; fps.Value = 8; fps.Width = 45;
            fps.ValueChanged += (s, e) => { timer.Interval = 1000 / (int)fps.Value; };
            anchorBox.Text = "기준점 표시"; anchorBox.AutoSize = true; anchorBox.Checked = true;
            anchorBox.CheckedChanged += (s, e) => { preview.ShowAnchor = anchorBox.Checked; preview.Invalidate(); };
            timer.Interval = 1000 / 8;
            timer.Tick += (s, e) => Step(1, true);

            // ── 왼쪽 파일 목록 ──
            files.Dock = DockStyle.Fill; files.View = View.Details; files.FullRowSelect = true; files.HideSelection = false; files.MultiSelect = false;
            files.Columns.Add("파일", 170); files.Columns.Add("형식", 50); files.Columns.Add("프레임", 55, HorizontalAlignment.Right); files.Columns.Add("KB", 55, HorizontalAlignment.Right);
            files.SelectedIndexChanged += (s, e) => { if (files.SelectedItems.Count > 0) LoadAtz((string)files.SelectedItems[0].Tag); };
            files.ColumnClick += (s, e) => SortBy(e.Column);

            // ── 가운데 프레임 목록, 오른쪽 크게 보기 ──
            grid.Dock = DockStyle.Fill;
            grid.Selected += i => Select(i);
            preview.Dock = DockStyle.Fill;
            info.Dock = DockStyle.Top; info.Height = 44; info.Padding = new Padding(4); info.Font = new Font(Font.FontFamily, 9.5f);
            var saveOne = new Button { Text = "이 프레임 PNG 저장…", AutoSize = true };
            saveOne.Click += (s, e) => SaveFrame();
            var saveSheet = new Button { Text = "전체 시트 PNG 저장…", AutoSize = true };
            saveSheet.Click += (s, e) => SaveSheet();
            var saveBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(2) };
            saveBar.Controls.AddRange(new Control[] { saveOne, saveSheet });
            var right = new Panel { Dock = DockStyle.Fill };
            right.Controls.Add(preview); right.Controls.Add(saveBar); right.Controls.Add(info);

            var split2 = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 500 };
            split2.Panel1.Controls.Add(grid);
            split2.Panel2.Controls.Add(right);
            var split1 = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 360, FixedPanel = FixedPanel.Panel1 };
            split1.Panel1.Controls.Add(files);
            split1.Panel2.Controls.Add(split2);

            var bar = new StatusStrip();
            bar.Items.Add(status);
            status.Text = "클라이언트 폴더를 여세요 (.atz 파일을 하위 폴더까지 찾습니다). ← → 프레임 이동, Space 재생";

            Controls.Add(split1); Controls.Add(top); Controls.Add(bar);
            Shown += (s, e) =>
            {
                split1.SplitterDistance = 360;
                split2.SplitterDistance = Math.Max(300, (split2.Width - 4) / 2);
                string start = startPath ?? Config.LastFolder;
                if (!string.IsNullOrEmpty(start))
                {
                    if (File.Exists(start)) { OpenFolder(Path.GetDirectoryName(start)); SelectFile(start); }
                    else if (Directory.Exists(start)) OpenFolder(start);
                }
            };
        }

        static Control Lbl(string t) { return new Label { Text = t, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }; }
        static Control Gap() { return new Label { Width = 8 }; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ActiveControl is TextBox || ActiveControl is NumericUpDown) return base.ProcessCmdKey(ref msg, keyData);
            if (keyData == Keys.Right) { Step(1, false); return true; }
            if (keyData == Keys.Left) { Step(-1, false); return true; }
            if (keyData == Keys.Space) { playBox.Checked = !playBox.Checked; return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void PickFolder()
        {
            string p = LKMapViewer.FolderPicker.Show(this, "스프라이트가 있는 클라이언트 폴더", Directory.Exists(pathBox.Text) ? pathBox.Text : null);
            if (p != null) OpenFolder(p);
        }

        void OpenFolder(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) { MessageBox.Show(this, "폴더가 없습니다: " + dir, Text); return; }
            root = Path.GetFullPath(dir).TrimEnd('\\');
            pathBox.Text = root;
            Config.LastFolder = root;
            Cursor = Cursors.WaitCursor;
            try
            {
                allFiles = new List<string[]>();
                foreach (var f in Directory.GetFiles(root, "*.atz", SearchOption.AllDirectories))
                {
                    int n;
                    string mg = AtzFile.Peek(f, out n);
                    if (mg == null) continue;
                    allFiles.Add(new[] { f.Substring(root.Length + 1), mg, n.ToString(), (new FileInfo(f).Length / 1024).ToString() });
                }
                allFiles.Sort((a, b) => string.Compare(a[0], b[0], StringComparison.OrdinalIgnoreCase));
                FillList();
                status.Text = string.Format("{0}: 스프라이트 {1}개", root, allFiles.Count);
            }
            catch (Exception e) { MessageBox.Show(this, e.Message, Text); }
            finally { Cursor = Cursors.Default; }
        }

        int sortCol = 0; bool sortDesc;
        void SortBy(int col)
        {
            sortDesc = col == sortCol && !sortDesc; sortCol = col;
            Comparison<string[]> cmp;
            if (col >= 2) cmp = (a, b) => long.Parse(a[col]).CompareTo(long.Parse(b[col]));
            else cmp = (a, b) => string.Compare(a[col], b[col], StringComparison.OrdinalIgnoreCase);
            allFiles.Sort((a, b) => sortDesc ? cmp(b, a) : cmp(a, b));
            FillList();
        }

        void FillList()
        {
            string f = filterBox.Text.Trim();
            files.BeginUpdate();
            files.Items.Clear();
            foreach (var r in allFiles)
            {
                if (f.Length > 0 && r[0].IndexOf(f, StringComparison.OrdinalIgnoreCase) < 0) continue;
                var it = new ListViewItem(r) { Tag = Path.Combine(root, r[0]) };
                files.Items.Add(it);
            }
            files.EndUpdate();
        }

        void SelectFile(string path)
        {
            foreach (ListViewItem it in files.Items)
                if (string.Equals((string)it.Tag, path, StringComparison.OrdinalIgnoreCase)) { it.Selected = true; it.EnsureVisible(); return; }
        }

        void LoadAtz(string path)
        {
            try
            {
                var a = AtzFile.Load(path);
                if (current != null) current.Dispose();
                current = a;
                grid.SetFile(a);
                preview.File = a;
                Select(0);
                timer.Enabled = playBox.Checked;
                status.Text = string.Format("{0}  {1}{2}  프레임 {3}  전체 범위 {4}×{5} (기준점에서 {6}, {7})",
                    Path.GetFileName(path), a.Magic, a.Wide ? " · 16비트 색" + (a.WideByLength ? " (길이로 판단)" : "") : " · 256색 팔레트",
                    a.Frames.Count, a.Bounds.Width, a.Bounds.Height, a.Bounds.X, a.Bounds.Y);
            }
            catch (Exception e)
            {
                if (current != null) current.Dispose();
                current = null; grid.SetFile(null); preview.File = null; preview.Invalidate();
                info.Text = "읽지 못했습니다: " + e.Message;
            }
        }

        void Select(int i)
        {
            if (current == null || current.Frames.Count == 0) { info.Text = "프레임 없음"; preview.Index = -1; preview.Invalidate(); return; }
            i = Math.Max(0, Math.Min(current.Frames.Count - 1, i));
            preview.Index = i; grid.Current = i;
            var f = current.Frames[i];
            int per = (int)perRow.Value;
            info.Text = string.Format("프레임 {0} / {1}{2}\n크기 {3}×{4}   기준점 ({5}, {6})",
                i, current.Frames.Count, per > 0 ? string.Format("   (줄 {0}, 줄 안 {1})", i / per, i % per) : "", f.W, f.H, f.OX, f.OY);
            preview.Invalidate(); grid.Invalidate(); grid.EnsureVisible(i);
        }

        // play: 재생이면 줄(한 줄 프레임 수) 안에서 돈다
        void Step(int d, bool play)
        {
            if (current == null || current.Frames.Count == 0) return;
            int n = current.Frames.Count, i = preview.Index < 0 ? 0 : preview.Index, per = (int)perRow.Value;
            if (play && per > 0)
            {
                int start = i / per * per, len = Math.Min(per, n - start);
                Select(start + ((i - start + d) % len + len) % len);
            }
            else Select(((i + d) % n + n) % n);
        }

        void SaveFrame()
        {
            if (current == null || preview.Index < 0) return;
            using (var dlg = new SaveFileDialog { Filter = "PNG|*.png", FileName = Path.GetFileNameWithoutExtension(current.Path) + "_" + preview.Index + ".png" })
                if (dlg.ShowDialog(this) == DialogResult.OK) current.Image(preview.Index).Save(dlg.FileName, ImageFormat.Png);
        }

        void SaveSheet()
        {
            if (current == null) return;
            int per = (int)perRow.Value;
            using (var dlg = new SaveFileDialog { Filter = "PNG|*.png", FileName = Path.GetFileNameWithoutExtension(current.Path) + "_sheet.png" })
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    using (var b = current.Sheet(per > 0 ? per : 10, 0, current.Frames.Count, Color.Transparent))
                        b.Save(dlg.FileName, ImageFormat.Png);
        }
    }

    static class Backs
    {
        public static void Fill(Graphics g, Rectangle rc, int kind)
        {
            switch (kind)
            {
                case 1: g.FillRectangle(Brushes.Black, rc); break;
                case 2: g.FillRectangle(Brushes.DimGray, rc); break;
                case 3: g.FillRectangle(Brushes.White, rc); break;
                case 4: using (var b = new SolidBrush(Color.FromArgb(255, 0, 255))) g.FillRectangle(b, rc); break;
                default:
                    using (var b = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.FromArgb(200, 200, 200), Color.FromArgb(245, 245, 245)))
                        g.FillRectangle(b, rc);
                    break;
            }
        }
    }

    // 프레임 작은 그림 목록. 칸 크기는 파일 전체 범위에 맞추고 기준점을 맞춰 그린다
    class FrameGrid : ScrollableControl
    {
        AtzFile file;
        public int Current = -1, Back;
        int perRow;
        public event Action<int> Selected;
        const int Label = 14, Pad = 4;

        public FrameGrid() { DoubleBuffered = true; AutoScroll = true; BackColor = SystemColors.Window; ResizeRedraw = true; }

        public int PerRow { set { perRow = value; Layout2(); } }

        public void SetFile(AtzFile f) { file = f; Current = -1; AutoScrollPosition = Point.Empty; Layout2(); }

        // 칸 크기: 전체 범위를 최대 96픽셀로 줄인다 (작으면 2배까지 키운다)
        float Zf { get { if (file == null) return 1; int m = Math.Max(1, Math.Max(file.Bounds.Width, file.Bounds.Height)); return Math.Min(2f, 96f / m); } }
        Size Cell { get { if (file == null) return new Size(1, 1); float s = Zf; return new Size((int)(file.Bounds.Width * s) + Pad * 2, (int)(file.Bounds.Height * s) + Pad * 2 + Label); } }
        int Cols { get { if (perRow > 0) return perRow; return Math.Max(1, (ClientSize.Width - 2) / Math.Max(1, Cell.Width)); } }

        void Layout2()
        {
            if (file == null) { AutoScrollMinSize = Size.Empty; Invalidate(); return; }
            int n = file.Frames.Count, cols = Cols;
            AutoScrollMinSize = new Size(cols * Cell.Width, (n + cols - 1) / cols * Cell.Height);
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); if (perRow == 0) Layout2(); }

        Rectangle CellRect(int i)
        {
            int cols = Cols; var c = Cell;
            return new Rectangle((i % cols) * c.Width + AutoScrollPosition.X, (i / cols) * c.Height + AutoScrollPosition.Y, c.Width, c.Height);
        }

        public void EnsureVisible(int i)
        {
            if (file == null || i < 0) return;
            var rc = CellRect(i);
            int y = -AutoScrollPosition.Y, x = -AutoScrollPosition.X;
            if (rc.Top < 0) y += rc.Top; else if (rc.Bottom > ClientSize.Height) y += rc.Bottom - ClientSize.Height;
            if (rc.Left < 0) x += rc.Left; else if (rc.Right > ClientSize.Width) x += rc.Right - ClientSize.Width;
            AutoScrollPosition = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            if (file == null) return;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float s = Zf;
            for (int i = 0; i < file.Frames.Count; i++)
            {
                var rc = CellRect(i);
                if (!rc.IntersectsWith(e.ClipRectangle)) continue;
                var box = new Rectangle(rc.X + Pad, rc.Y + Pad, rc.Width - Pad * 2, rc.Height - Pad * 2 - Label);
                Backs.Fill(g, box, Back);
                var f = file.Frames[i];
                if (f.W > 0 && f.H > 0)
                    g.DrawImage(file.Image(i), new RectangleF(box.X + (f.OX - file.Bounds.X) * s, box.Y + (f.OY - file.Bounds.Y) * s, f.W * s, f.H * s));
                if (i == Current) using (var p = new Pen(Color.Red, 2)) g.DrawRectangle(p, rc.X + 1, rc.Y + 1, rc.Width - 3, rc.Height - 3);
                TextRenderer.DrawText(g, i.ToString(), Font, new Rectangle(rc.X, rc.Bottom - Label - 2, rc.Width, Label), Color.Black, TextFormatFlags.HorizontalCenter);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (file == null) return;
            var c = Cell;
            int col = (e.X - AutoScrollPosition.X) / c.Width, row = (e.Y - AutoScrollPosition.Y) / c.Height;
            if (col < 0 || col >= Cols) return;
            int i = row * Cols + col;
            if (i >= 0 && i < file.Frames.Count && Selected != null) Selected(i);
        }
    }

    // 고른 프레임 크게 보기. 파일 전체 범위를 기준으로 그려 프레임을 넘겨도 기준점이 움직이지 않는다
    class Preview : Control
    {
        public AtzFile File;
        public int Index = -1, Zoom = 2, Back;
        public bool ShowAnchor = true;

        public Preview() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SystemColors.ControlDark; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            if (File == null || Index < 0 || Index >= File.Frames.Count) return;
            var b = File.Bounds;
            int z = Zoom;
            int w = Math.Max(1, b.Width) * z, h = Math.Max(1, b.Height) * z;
            int x0 = (ClientSize.Width - w) / 2, y0 = (ClientSize.Height - h) / 2;
            Backs.Fill(g, new Rectangle(x0, y0, w, h), Back);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            var f = File.Frames[Index];
            if (f.W > 0 && f.H > 0)
                g.DrawImage(File.Image(Index), new Rectangle(x0 + (f.OX - b.X) * z, y0 + (f.OY - b.Y) * z, f.W * z, f.H * z));
            using (var p = new Pen(Color.FromArgb(120, Color.Blue))) g.DrawRectangle(p, x0 + (f.OX - b.X) * z, y0 + (f.OY - b.Y) * z, f.W * z - 1, f.H * z - 1);
            if (ShowAnchor)
            {
                int ax = x0 - b.X * z, ay = y0 - b.Y * z;
                using (var p = new Pen(Color.Lime, 1))
                {
                    g.DrawLine(p, ax - 8, ay, ax + 8, ay);
                    g.DrawLine(p, ax, ay - 8, ax, ay + 8);
                }
            }
        }
    }
}
