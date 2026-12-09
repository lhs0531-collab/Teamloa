// 마지막왕국 클라이언트 맵(.map) 뷰어. 서버 프로젝트와 무관한 단독 실행 파일이다.
// 빌드: 같은 폴더의 build.bat (.NET Framework 4.x 내장 csc, C# 5 문법만 사용)
//
// 1편(ATZ*1)과 2편(ATZ*2) 형식을 모두 읽는다. 형식 설명은 Formats.cs, 그리기는 Render.cs.
// 1편은 맵에 타일셋 이름이 없어(전부 HpTile.Til) 서버 Map2.cs의 Mapsizes1 표를 쓰고, 표에 없으면 내용으로 추정한다.
// 2편은 파일 이름 규칙으로 정하고, 규칙에 없으면 내용으로 추정한다.
//
// 명령줄: LKMapViewer.exe [클라이언트폴더]
//         LKMapViewer.exe --export <클라이언트폴더> <맵파일명> <출력.png> [타일셋 ID]
//         LKMapViewer.exe --to-v1 <2편폴더> <맵파일명> <1편폴더> <출력.map>     2편 맵을 1편 형식으로 (Convert.cs)
//         LKMapViewer.exe --export-set <2편폴더> <맵파일명> <출력폴더>          타일셋 + 맵 세트를 1편 형식으로 (Export.cs)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LKMapViewer
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 4 && args[0] == "--export")
                return Cli.Export(args);
            if (args.Length >= 5 && args[0] == "--to-v1")
                return Cli.ToV1(args);
            if (args.Length >= 4 && args[0] == "--export-set")
                return Cli.ExportSet(args);

            // 배율 확대로 타일이 흐려지지 않도록 DPI를 직접 처리한다
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
    }

    // 마지막으로 연 폴더와 예전에 연 폴더들 (%LOCALAPPDATA%\LKMapViewer)
    static class Config
    {
        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LKMapViewer"); } }

        public static string LastDir()
        {
            try { string p = Path.Combine(Dir, "lastdir.txt"); return File.Exists(p) ? File.ReadAllText(p).Trim() : null; }
            catch { return null; }
        }

        public static List<string> Recent()
        {
            try
            {
                string p = Path.Combine(Dir, "recent.txt");
                return File.Exists(p) ? File.ReadAllLines(p).Select(s => s.Trim()).Where(s => s.Length > 0).ToList() : new List<string>();
            }
            catch { return new List<string>(); }
        }

        public static void Remember(string root)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Path.Combine(Dir, "lastdir.txt"), root);
            }
            catch { }
            AddRecent(root);
        }

        public static void AddRecent(string root)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var list = Recent().Where(s => !string.Equals(s, root, StringComparison.OrdinalIgnoreCase)).ToList();
                list.Insert(0, root);
                File.WriteAllLines(Path.Combine(Dir, "recent.txt"), list.Take(10).ToArray());
            }
            catch { }
        }
    }

    static class Cli
    {
        public static int Export(string[] a)
        {
            try
            {
                string root = Client.FindRoot(a[1]) ?? a[1];
                var c = Client.Open(root, Config.Recent());
                var m = MapFile.Load(Path.Combine(c.MapDir, a[2]));
                string how;
                Theme t = a.Length >= 5 ? c.Themes.FirstOrDefault(x => x.Ok && x.Version == m.Version && x.Id.Equals(a[4], StringComparison.OrdinalIgnoreCase))
                                        : c.Detect(m, out how);
                if (t == null) { Console.Error.WriteLine("이 맵에 쓸 타일셋이 없습니다"); return 1; }
                var v = new MapView(m, t, true, true);
                float scale = v.ExportScale();
                using (var bmp = v.RenderWhole(scale, false))
                    bmp.Save(a[3], ImageFormat.Png);
                Console.WriteLine("{0} {1}편 {2}x{3} 타일셋={4} 오브젝트={5} 지붕={6} 없는타일={7} 없는오브젝트={8} 통행불가칸={9} 배율={10:0.###}",
                    m.FileName, m.Version, m.W, m.H, t.Id, m.ObjectCount, m.RoofCount, v.MissingTiles, v.MissingObjs, v.WallCount, scale);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }

        public static int ExportSet(string[] a)
        {
            try
            {
                string root = Client.FindRoot(a[1]) ?? a[1];
                var c = Client.Open(root, new string[0]);
                var m = MapFile.Load(Path.Combine(c.MapDir, a[2]));
                string how;
                Theme t = c.Detect(m, out how);
                if (m.Version != 2 || t == null) { Console.Error.WriteLine("2편 형식 맵과 2편 타일셋이 필요합니다"); return 1; }
                var maps = SetExporter.MapsOf(c, t, null);
                var r = SetExporter.Run(c, t, maps, a[3], null);
                Console.WriteLine(r.Report());
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }

        public static int ToV1(string[] a)
        {
            try
            {
                string root = Client.FindRoot(a[1]) ?? a[1];
                var c = Client.Open(root, new string[0]);
                var m = MapFile.Load(Path.Combine(c.MapDir, a[2]));
                string how;
                Theme src = c.Detect(m, out how);
                if (m.Version != 2 || src == null) { Console.Error.WriteLine("2편 형식 맵과 2편 타일셋이 필요합니다"); return 1; }
                var v1 = Client.LoadThemes(Client.FindRoot(a[3]) ?? a[3], 1);
                double coverage;
                Theme dst = V1Converter.PickTarget(m, src, v1, out coverage);
                string why = V1Converter.WhyNot(m, src, dst, coverage);
                if (why != null) { Console.Error.WriteLine(why); return 1; }
                var r = V1Converter.Convert(m, src, dst);
                File.WriteAllBytes(a[4], r.Data);
                Console.WriteLine("{0} ({1}) → {2}", m.FileName, src.Id, a[4]);
                Console.WriteLine(r.Report());
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e.Message);
                return 1;
            }
        }
    }

    // ───────────────────────── 화면 ─────────────────────────

    class MapCanvas : Control
    {
        public MapView View;
        public bool ShowWalls, ShowGrid, ShowObjBox;
        public float Zoom = 1f;
        public PointF Offset;               // 화면 왼쪽 위에 오는 맵 픽셀 좌표
        public Point Hover = new Point(-1, -1);
        public Point Marker = new Point(-1, -1);
        public event EventHandler HoverChanged, ZoomChanged;

        public static readonly float[] Zooms = { 0.03125f, 0.046875f, 0.0625f, 0.09375f, 0.125f, 0.1875f, 0.25f, 0.375f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f, 4f, 6f, 8f };

        readonly ChunkCache cache = new ChunkCache(Zooms);
        readonly SolidBrush pending = new SolidBrush(Color.FromArgb(52, 52, 58));
        Point dragStart; PointF dragOffset; bool dragging;
        int invalidateQueued;

        public MapCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.FromArgb(40, 40, 44);
            cache.Ready += OnChunkReady;
        }

        // 작업 스레드에서 불린다: 다시 그리기를 한 번만 예약한다
        void OnChunkReady()
        {
            if (System.Threading.Interlocked.Exchange(ref invalidateQueued, 1) == 1) return;
            try
            {
                if (IsHandleCreated && !IsDisposed)
                    BeginInvoke((Action)delegate { invalidateQueued = 0; Invalidate(); });
            }
            catch (InvalidOperationException) { }   // 창이 닫히는 중 (ObjectDisposedException 포함)
        }

        public void SetData(MapView v, bool keepView)
        {
            View = v;
            cache.Reset(v);
            if (!keepView) Fit();
            Invalidate();
        }

        public void Fit()
        {
            if (View == null || Width < 10 || Height < 10) return;
            float z = Math.Min((float)Width / View.PixelW, (float)Height / View.PixelH);
            Zoom = Zooms.LastOrDefault(s => s <= z);
            if (Zoom == 0) Zoom = Zooms[0];
            Offset = new PointF(View.PixelW / 2f - Width / 2f / Zoom, View.PixelH / 2f - Height / 2f / Zoom);
            Invalidate();
            if (ZoomChanged != null) ZoomChanged(this, EventArgs.Empty);
        }

        public void SetZoom(float z, Point anchor)
        {
            PointF mp = ToMap(anchor);
            Zoom = z;
            Offset = new PointF(mp.X - anchor.X / Zoom, mp.Y - anchor.Y / Zoom);
            Invalidate();
            if (ZoomChanged != null) ZoomChanged(this, EventArgs.Empty);
        }

        public void CenterOn(int cx, int cy)
        {
            if (Zoom < 1f) Zoom = 1f;
            Offset = new PointF(cx * MapView.TW + MapView.TW / 2f - Width / 2f / Zoom, cy * MapView.TH + MapView.TH / 2f - Height / 2f / Zoom);
            Marker = new Point(cx, cy);
            Invalidate();
            if (ZoomChanged != null) ZoomChanged(this, EventArgs.Empty);
        }

        PointF ToMap(Point p) { return new PointF(Offset.X + p.X / Zoom, Offset.Y + p.Y / Zoom); }

        RectangleF CellRect(int x, int y)
        {
            return new RectangleF((x * MapView.TW - Offset.X) * Zoom, (y * MapView.TH - Offset.Y) * Zoom, MapView.TW * Zoom, MapView.TH * Zoom);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Middle)
            {
                dragging = true; dragStart = e.Location; dragOffset = Offset;
                Cursor = Cursors.SizeAll;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Cursor = Cursors.Default;
            base.OnMouseUp(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Offset = new PointF(dragOffset.X - (e.X - dragStart.X) / Zoom, dragOffset.Y - (e.Y - dragStart.Y) / Zoom);
                Invalidate();
            }
            Point h = new Point(-1, -1);
            if (View != null)
            {
                PointF mp = ToMap(e.Location);
                int cx = (int)Math.Floor(mp.X / MapView.TW), cy = (int)Math.Floor(mp.Y / MapView.TH);
                if (cx >= 0 && cy >= 0 && cx < View.Map.W && cy < View.Map.H) h = new Point(cx, cy);
            }
            if (h != Hover)
            {
                Hover = h;
                Invalidate();
                if (HoverChanged != null) HoverChanged(this, EventArgs.Empty);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (Hover.X >= 0)
            {
                Hover = new Point(-1, -1);
                Invalidate();
                if (HoverChanged != null) HoverChanged(this, EventArgs.Empty);
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int i = Array.IndexOf(Zooms, Zoom);
            if (i < 0) i = Array.FindLastIndex(Zooms, z => z <= Zoom);
            if (i < 0) i = 0;
            i = Math.Max(0, Math.Min(Zooms.Length - 1, i + (e.Delta > 0 ? 1 : -1)));
            SetZoom(Zooms[i], e.Location);
            base.OnMouseWheel(e);
        }

        int Level()
        {
            if (Zoom >= 1f) return ChunkCache.FullLevel;
            int i = Array.IndexOf(Zooms, Zoom);
            return i >= 0 ? i : ChunkCache.FullLevel;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (View == null) return;

            int level = Level();
            int cx0 = Math.Max(0, (int)Math.Floor(Offset.X / MapView.ChunkW)), cy0 = Math.Max(0, (int)Math.Floor(Offset.Y / MapView.ChunkH));
            int cx1 = Math.Min(View.ChunksX - 1, (int)Math.Floor((Offset.X + Width / Zoom) / MapView.ChunkW));
            int cy1 = Math.Min(View.ChunksY - 1, (int)Math.Floor((Offset.Y + Height / Zoom) / MapView.ChunkH));

            var keys = new List<KeyValuePair<long, float>>();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float mx = Width / 2f, my = Height / 2f;

            lock (cache.Sync)
            {
                for (int cy = cy0; cy <= cy1; cy++)
                    for (int cx = cx0; cx <= cx1; cx++)
                    {
                        Rectangle rc = View.ChunkRect(cx, cy);
                        int ix0 = (int)Math.Floor((rc.X - Offset.X) * Zoom), iy0 = (int)Math.Floor((rc.Y - Offset.Y) * Zoom);
                        int ix1 = (int)Math.Floor((rc.Right - Offset.X) * Zoom), iy1 = (int)Math.Floor((rc.Bottom - Offset.Y) * Zoom);
                        var dest = new Rectangle(ix0, iy0, Math.Max(1, ix1 - ix0), Math.Max(1, iy1 - iy0));

                        long key = ChunkCache.Key(level, ShowWalls, cx, cy);
                        float dx = (ix0 + ix1) / 2f - mx, dy = (iy0 + iy1) / 2f - my;
                        keys.Add(new KeyValuePair<long, float>(key, dx * dx + dy * dy));

                        Bitmap b = cache.Get(key);
                        if (b == null)
                        {
                            // 아직 없으면 다른 배율로 그려 둔 것을 임시로 쓴다
                            b = cache.Get(ChunkCache.Key(ChunkCache.FullLevel, ShowWalls, cx, cy));
                            for (int l = Zooms.Length - 1; b == null && l >= 0; l--)
                                if (Zooms[l] < 1f) b = cache.Get(ChunkCache.Key(l, ShowWalls, cx, cy));
                        }
                        if (b == null) { g.FillRectangle(pending, dest); continue; }
                        DrawPart(g, b, dest);
                    }
            }
            cache.Want(keys.OrderBy(k => k.Value).Select(k => k.Key).ToList());
            g.PixelOffsetMode = PixelOffsetMode.Default;

            int x0 = Math.Max(0, (int)Math.Floor(Offset.X / MapView.TW)), y0 = Math.Max(0, (int)Math.Floor(Offset.Y / MapView.TH));
            int x1 = Math.Min(View.Map.W - 1, (int)Math.Floor((Offset.X + Width / Zoom) / MapView.TW));
            int y1 = Math.Min(View.Map.H - 1, (int)Math.Floor((Offset.Y + Height / Zoom) / MapView.TH));

            if (ShowObjBox && Zoom >= 0.25f)
            {
                using (var pen = new Pen(Color.FromArgb(200, 0, 220, 255)))
                using (var roofPen = new Pen(Color.FromArgb(200, 255, 220, 0)))
                    for (int i = 0; i < View.Map.Objs.Count; i++)
                    {
                        var o = View.Map.Objs[i];
                        var d = View.Defs[i];
                        if (o.X < x0 - 12 || o.X > x1 + 12 || o.Y < y0 - 2 || o.Y > y1 + 16) continue;
                        if (d == null)
                        {
                            RectangleF rr = CellRect(o.X, o.Y);
                            g.DrawLine(Pens.Magenta, rr.Left, rr.Top, rr.Right, rr.Bottom);
                            g.DrawLine(Pens.Magenta, rr.Right, rr.Top, rr.Left, rr.Bottom);
                            continue;
                        }
                        RectangleF a = CellRect(o.X, o.Y - d.TH + 1);
                        g.DrawRectangle(o.Roof ? roofPen : pen, a.X, a.Y, d.TW * MapView.TW * Zoom, d.TH * MapView.TH * Zoom);
                    }
            }

            if (ShowGrid && MapView.TH * Zoom >= 6)
            {
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255)))
                {
                    for (int x = x0; x <= x1 + 1; x++)
                    {
                        float sx = (x * MapView.TW - Offset.X) * Zoom;
                        g.DrawLine(pen, sx, (y0 * MapView.TH - Offset.Y) * Zoom, sx, ((y1 + 1) * MapView.TH - Offset.Y) * Zoom);
                    }
                    for (int y = y0; y <= y1 + 1; y++)
                    {
                        float sy = (y * MapView.TH - Offset.Y) * Zoom;
                        g.DrawLine(pen, (x0 * MapView.TW - Offset.X) * Zoom, sy, ((x1 + 1) * MapView.TW - Offset.X) * Zoom, sy);
                    }
                }
            }

            if (Marker.X >= 0)
            {
                RectangleF r = CellRect(Marker.X, Marker.Y);
                using (var pen = new Pen(Color.Yellow, 2f))
                    g.DrawRectangle(pen, r.X - 1, r.Y - 1, Math.Max(4, r.Width) + 2, Math.Max(4, r.Height) + 2);
            }

            if (Hover.X >= 0)
            {
                int oi = View.ObjAt[Hover.Y * View.Map.W + Hover.X];
                if (oi >= 0 && View.Defs[oi] != null)
                {
                    var o = View.Map.Objs[oi]; var d = View.Defs[oi];
                    RectangleF a = CellRect(o.X, o.Y - d.TH + 1);
                    using (var pen = new Pen(Color.FromArgb(220, 0, 255, 120)) { DashStyle = DashStyle.Dash })
                        g.DrawRectangle(pen, a.X, a.Y, d.TW * MapView.TW * Zoom, d.TH * MapView.TH * Zoom);
                }
                RectangleF r = CellRect(Hover.X, Hover.Y);
                g.DrawRectangle(Pens.White, r.X, r.Y, r.Width, r.Height);
            }
        }

        // 비트맵 b를 dest에 맞춰 그리되, 화면 밖 부분은 원본에서 잘라 낸다 (크게 확대했을 때 느려지지 않게)
        void DrawPart(Graphics g, Bitmap b, Rectangle dest)
        {
            Rectangle vis = Rectangle.Intersect(dest, ClientRectangle);
            if (vis.Width <= 0 || vis.Height <= 0) return;
            float sx = (float)b.Width / dest.Width, sy = (float)b.Height / dest.Height;
            var src = new RectangleF((vis.X - dest.X) * sx, (vis.Y - dest.Y) * sy, vis.Width * sx, vis.Height * sy);
            g.DrawImage(b, vis, src, GraphicsUnit.Pixel);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { cache.Dispose(); pending.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // 오래 걸리는 작업을 작업 스레드에서 돌리고, 그동안 취소 버튼이 있는 작은 창을 띄운다. 취소했으면 true.
    static class Progress
    {
        public static bool Run(IWin32Window owner, string message, Action<Func<bool>> work)
        {
            bool cancel = false;
            using (var f = new Form
            {
                Text = "마지막왕국 맵 뷰어", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                ControlBox = false, ShowInTaskbar = false, Font = new Font("맑은 고딕", 9f), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(16)
            })
            {
                var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Dock = DockStyle.Fill };
                var label = new Label { Text = message, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
                var bar = new ProgressBar { Style = ProgressBarStyle.Marquee, Width = 320, Height = 16, Margin = new Padding(0, 0, 0, 10) };
                var btn = new Button { Text = "취소", AutoSize = true, Anchor = AnchorStyles.Right };
                btn.Click += delegate { cancel = true; btn.Enabled = false; label.Text = "취소하는 중…"; };
                panel.Controls.AddRange(new Control[] { label, bar, btn });
                f.Controls.Add(panel);
                f.Shown += delegate
                {
                    var t = new System.Threading.Thread(() =>
                    {
                        work(() => cancel);
                        try { f.BeginInvoke((Action)f.Close); } catch (InvalidOperationException) { }
                    }) { IsBackground = true };
                    t.Start();
                };
                f.ShowDialog(owner);
            }
            return cancel;
        }
    }

    class MainForm : Form
    {
        Client client;
        MapView view;
        MapFile currentMap;
        readonly List<Theme> shownThemes = new List<Theme>();

        readonly ListBox list = new ListBox();
        readonly TextBox filter = new TextBox();
        readonly MapCanvas canvas = new MapCanvas();
        readonly ToolStripComboBox themeBox = new ToolStripComboBox();
        readonly ToolStripButton objBtn = new ToolStripButton("오브젝트") { CheckOnClick = true, Checked = true };
        readonly ToolStripButton roofBtn = new ToolStripButton("지붕") { CheckOnClick = true, Checked = true, Enabled = false, ToolTipText = "2편 맵의 지붕 레이어" };
        readonly ToolStripButton wallBtn = new ToolStripButton("통행불가") { CheckOnClick = true, ToolTipText = "빨강: 타일(1편)  주황: 오브젝트(1편)  보라: 맵 속성(2편)" };
        readonly ToolStripButton gridBtn = new ToolStripButton("격자") { CheckOnClick = true };
        readonly ToolStripButton boxBtn = new ToolStripButton("오브젝트 범위") { CheckOnClick = true };
        readonly ToolStripTextBox gotoBox = new ToolStripTextBox { Width = 70, ToolTipText = "x,y (Enter)", BorderStyle = BorderStyle.FixedSingle };
        readonly ToolStripStatusLabel mapInfo = new ToolStripStatusLabel();
        readonly ToolStripStatusLabel hoverInfo = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        readonly ToolStripStatusLabel zoomInfo = new ToolStripStatusLabel();
        readonly ToolStripLabel rootLabel = new ToolStripLabel();
        readonly ToolStripButton setBtn = new ToolStripButton("타일셋 포함 내보내기…") { Enabled = false, ToolTipText = "이 맵의 타일셋과 그 타일셋을 쓰는 모든 맵을 1편 형식 한 세트(클라이언트·서버 폴더 구조)로 내보냅니다" };
        readonly ToolStripButton v1Btn = new ToolStripButton("1편 형식으로 저장…") { Enabled = false, ToolTipText = "2편 맵을 1편 타일셋을 가리키는 1편 맵 파일로 바꿔 저장합니다" };
        List<Theme> v1Themes;          // 2편 폴더를 볼 때 변환에 쓰는 1편 타일셋 (한 번 읽어 둔다)
        string[] allMaps = new string[0];
        bool suppressSelect;

        public MainForm(string argDir)
        {
            Text = "마지막왕국 맵 뷰어";
            Font = new Font("맑은 고딕", 9f);
            float dpi;
            using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
            Size = new Size((int)(1280 * dpi), (int)(860 * dpi));
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
            var openBtn = new ToolStripButton("클라이언트 폴더…");
            openBtn.Click += delegate { PickFolder(); };
            themeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            themeBox.AutoSize = false;
            themeBox.SelectedIndexChanged += delegate { if (currentMap != null) Rerender(true); };
            objBtn.CheckedChanged += delegate { if (currentMap != null) Rerender(true); };
            roofBtn.CheckedChanged += delegate { if (currentMap != null) Rerender(true); };
            wallBtn.CheckedChanged += delegate { canvas.ShowWalls = wallBtn.Checked; canvas.Invalidate(); };
            gridBtn.CheckedChanged += delegate { canvas.ShowGrid = gridBtn.Checked; canvas.Invalidate(); };
            boxBtn.CheckedChanged += delegate { canvas.ShowObjBox = boxBtn.Checked; canvas.Invalidate(); };
            var gotoBtn = new ToolStripButton("이동");
            gotoBtn.Click += delegate { GoTo(); };
            gotoBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { GoTo(); e.SuppressKeyPress = true; } };
            var fitBtn = new ToolStripButton("맞춤");
            fitBtn.Click += delegate { canvas.Fit(); };
            var oneBtn = new ToolStripButton("1:1");
            oneBtn.Click += delegate { canvas.SetZoom(1f, new Point(canvas.Width / 2, canvas.Height / 2)); };
            var saveBtn = new ToolStripButton("PNG 저장…");
            saveBtn.Click += delegate { SavePng(); };
            v1Btn.Click += delegate { SaveAsV1(); };
            setBtn.Click += delegate { ExportSet(); };

            tools.Items.AddRange(new ToolStripItem[]
            {
                openBtn, new ToolStripSeparator(),
                new ToolStripLabel("타일셋"), themeBox, new ToolStripSeparator(),
                objBtn, roofBtn, wallBtn, gridBtn, boxBtn, new ToolStripSeparator(),
                new ToolStripLabel("좌표"), gotoBox, gotoBtn, new ToolStripSeparator(),
                fitBtn, oneBtn, saveBtn, v1Btn, setBtn, new ToolStripSeparator(), rootLabel
            });

            var status = new StatusStrip();
            status.Items.AddRange(new ToolStripItem[] { mapInfo, hoverInfo, zoomInfo });

            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
            filter.Dock = DockStyle.Top;
            filter.TextChanged += delegate { FillList(); };
            list.Dock = DockStyle.Fill;
            list.IntegralHeight = false;
            list.SelectedIndexChanged += delegate { OpenSelected(); };
            split.Panel1.Controls.Add(list);
            split.Panel1.Controls.Add(filter);
            canvas.Dock = DockStyle.Fill;
            canvas.HoverChanged += delegate { UpdateHover(); };
            canvas.ZoomChanged += delegate { zoomInfo.Text = string.Format("{0:0.###}배", canvas.Zoom); };
            split.Panel2.Controls.Add(canvas);

            Controls.Add(split);
            Controls.Add(tools);
            Controls.Add(status);
            split.SplitterDistance = (int)(230 * dpi);
            themeBox.Width = (int)(190 * dpi);
            gotoBox.Width = (int)(70 * dpi);

            Shown += delegate
            {
                string root = Client.FindRoot(argDir) ?? Client.FindRoot(Config.LastDir()) ?? Client.FindRoot(AppDomain.CurrentDomain.BaseDirectory);
                if (root != null) OpenClient(root); else PickFolder();
            };
        }

        void PickFolder()
        {
            const string title = "마지막왕국 클라이언트 폴더 (map 폴더가 있는 곳)를 고르세요";
            string selected;
            try
            {
                // 탐색기 형식 창: 주소 표시줄과 경로 입력칸이 있다
                selected = FolderPicker.Show(this, title, client != null ? client.Root : null);
            }
            catch (Exception)
            {
                // 탐색기 형식 창을 띄울 수 없는 환경이면 예전 창을 쓴다
                using (var dlg = new FolderBrowserDialog { Description = title })
                {
                    if (client != null) dlg.SelectedPath = client.Root;
                    selected = dlg.ShowDialog(this) == DialogResult.OK ? dlg.SelectedPath : null;
                }
            }
            if (selected == null) return;

            string root = Client.FindRoot(selected);
            if (root == null)
            {
                MessageBox.Show(this, "선택한 폴더에 map 폴더가 없습니다.\n" + selected, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            OpenClient(root);
        }

        void OpenClient(string root)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                client = Client.Open(root, Config.Recent());
            }
            catch (Exception e)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "폴더를 열지 못했습니다: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally { Cursor = Cursors.Default; }

            Config.Remember(root);
            rootLabel.Text = root;

            shownThemes.Clear();
            shownThemes.AddRange(client.Themes.Where(t => t.Ok));
            themeBox.Items.Clear();
            themeBox.Items.Add("자동");
            foreach (var t in shownThemes) themeBox.Items.Add(t.Display);
            themeBox.SelectedIndex = 0;

            var bad = client.Themes.Where(t => !t.Ok).ToList();
            if (bad.Count > 0 || shownThemes.Count == 0)
                MessageBox.Show(this, (shownThemes.Count == 0 ? "타일셋을 하나도 찾지 못했습니다.\n\n" : "일부 타일셋을 읽지 못했습니다.\n\n") +
                    string.Join("\n", bad.Select(t => t.Id + ": " + t.Error)), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            currentMap = null;
            allMaps = client.MapFiles();
            FillList();
        }

        string Display(string file)
        {
            string n, s = file;
            int v;
            if (client != null && client.MapVersions.TryGetValue(file, out v))
            {
                if (v == 2) s += "  [2편]";
                else if (v == 0) s += "  [알 수 없는 형식]";
            }
            if (Client.Names.TryGetValue(file, out n)) s += "  " + n;
            return s;
        }

        void FillList()
        {
            string f = filter.Text.Trim();
            string sel = currentMap != null ? currentMap.FileName : null;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var m in allMaps)
            {
                string d = Display(m);
                if (f.Length == 0 || d.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0) list.Items.Add(d);
            }
            list.EndUpdate();
            if (sel != null)
            {
                suppressSelect = true;
                list.SelectedIndex = list.FindStringExact(Display(sel));
                suppressSelect = false;
            }
        }

        void OpenSelected()
        {
            if (suppressSelect || client == null || list.SelectedItem == null) return;
            string file = ((string)list.SelectedItem).Split(new[] { "  " }, StringSplitOptions.None)[0];
            if (currentMap != null && currentMap.FileName == file) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                currentMap = MapFile.Load(Path.Combine(client.MapDir, file));
            }
            catch (Exception e)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = Cursors.Default;
            canvas.Marker = new Point(-1, -1);
            Rerender(false);
        }

        void Rerender(bool keepView)
        {
            if (currentMap == null) return;
            string how;
            Theme t;
            if (themeBox.SelectedIndex <= 0) t = client.Detect(currentMap, out how);
            else { t = shownThemes[themeBox.SelectedIndex - 1]; how = "직접 선택"; }

            if (t == null)
            {
                MessageBox.Show(this, string.Format("{0}은(는) {1}편 형식인데, 이 폴더(와 예전에 연 폴더)에서 {1}편 타일셋을 찾지 못했습니다.\n{1}편 클라이언트 폴더를 한 번 열어 두면 빌려 와서 그립니다.",
                    currentMap.FileName, currentMap.Version), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (t.Version != currentMap.Version)
            {
                MessageBox.Show(this, string.Format("{0}은(는) {1}편 형식이라 {2}편 타일셋({3})으로는 그릴 수 없습니다.", currentMap.FileName, currentMap.Version, t.Version, t.Id),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            roofBtn.Enabled = currentMap.RoofCount > 0;
            v1Btn.Enabled = currentMap.Version == 2;
            setBtn.Enabled = currentMap.Version == 2;
            Cursor = Cursors.WaitCursor;
            MapView v;
            try { v = new MapView(currentMap, t, objBtn.Checked, roofBtn.Checked); }
            catch (Exception e)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "그리기 실패: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = Cursors.Default;

            view = v;
            canvas.SetData(v, keepView);

            var sb = new StringBuilder();
            sb.AppendFormat("{0}  {1}편  {2}×{3}  오브젝트 {4}", currentMap.FileName, currentMap.Version, currentMap.W, currentMap.H, currentMap.ObjectCount);
            if (currentMap.RoofCount > 0) sb.AppendFormat("  지붕 {0}", currentMap.RoofCount);
            sb.AppendFormat("  타일셋 {0}({1})  통행불가 {2}칸", t.Id, how, v.WallCount);
            if (v.MissingTiles + v.MissingObjs > 0) sb.AppendFormat("  ⚠ 없는 타일 {0} · 없는 오브젝트 {1}", v.MissingTiles, v.MissingObjs);
            mapInfo.Text = sb.ToString();
            Text = "마지막왕국 맵 뷰어 - " + Display(currentMap.FileName);
            UpdateHover();
        }

        void UpdateHover()
        {
            var v = view;
            Point h = canvas.Hover;
            if (v == null || h.X < 0) { hoverInfo.Text = ""; return; }
            var m = v.Map;
            int i = h.Y * m.W + h.X;
            int key, idx;
            m.TileRef(i, out key, out idx);
            TileGroup g;
            var sb = new StringBuilder();
            sb.AppendFormat("({0}, {1})", h.X, h.Y);
            if (m.Version == 1)
            {
                uint c = m.Cells[i];
                sb.AppendFormat("   셀 {0:X2} {1:X2} {2:X2} {3:X2}", c & 0xFF, (c >> 8) & 0xFF, (c >> 16) & 0xFF, c >> 24);
            }
            else
                sb.AppendFormat("   셀 {0:X8} {1:X8} {2:X8}   바닥 {3}:{4}", m.Cells[i], m.ObjWord[i], m.AttrWord[i], key, idx);

            int okey, oidx;
            bool hasOverlay = m.Overlay(i, out okey, out oidx);
            if (m.IsEmpty(key)) sb.Append("   (빈 칸)");
            else if (v.Theme.Til.Find(key, idx, out g) != null)
                sb.AppendFormat("   그룹 {0}x{1}{2} 종류{3}", g.Cols, g.Rows, g.Variants > 1 ? "x" + g.Variants : "", g.Kind);
            else sb.Append("   (타일셋에 없는 타일)");

            if (hasOverlay) sb.AppendFormat("   덧그림 {0}:{1}{2}", okey, oidx, v.Theme.Til.Find(okey, oidx, out g) == null ? "(없음)" : "");
            switch (v.WallKind[i])
            {
                case 1: sb.Append("   ■ 통행불가(타일)"); break;
                case 2: sb.Append("   ■ 통행불가(오브젝트)"); break;
                case 3: sb.AppendFormat("   ■ 통행불가(속성 {0})", m.Attr(i)); break;
            }
            int oi = v.ObjAt[i];
            if (oi >= 0)
            {
                var o = m.Objs[oi]; var d = v.Defs[oi];
                sb.AppendFormat("   오브젝트 '{0}' @({1}, {2})", d != null ? d.Name : o.Name, o.X, o.Y);
                if (d != null) sb.AppendFormat(" {0}x{1}칸", d.TW, d.TH);
            }
            if (m.Version == 2)
            {
                int rid = (int)((m.AttrWord[i] >> 8) & 0xFFFF);
                if (rid != 0) sb.AppendFormat("   지붕 #{0}", rid);
            }
            hoverInfo.Text = sb.ToString();
        }

        void GoTo()
        {
            if (view == null) return;
            var parts = gotoBox.Text.Split(new[] { ',', ' ', '/', ':' }, StringSplitOptions.RemoveEmptyEntries);
            int x, y;
            if (parts.Length != 2 || !int.TryParse(parts[0], out x) || !int.TryParse(parts[1], out y)
                || x < 0 || y < 0 || x >= view.Map.W || y >= view.Map.H)
            {
                MessageBox.Show(this, string.Format("좌표를 x,y 형식으로 입력하세요 (0~{0}, 0~{1}).", view.Map.W - 1, view.Map.H - 1),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            canvas.CenterOn(x, y);
        }

        void SavePng()
        {
            if (view == null) return;
            float scale = view.ExportScale();
            if (scale < 1f && MessageBox.Show(this, string.Format("맵이 커서 원래 크기({0}×{1}픽셀)로는 저장할 수 없습니다.\n{2:0}%로 줄여서 저장할까요?",
                    view.PixelW, view.PixelH, scale * 100), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;
            using (var dlg = new SaveFileDialog { Filter = "PNG 이미지|*.png", FileName = Path.GetFileNameWithoutExtension(view.Map.FileName) + ".png" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Cursor = Cursors.WaitCursor;
                try
                {
                    using (var bmp = view.RenderWhole(scale, wallBtn.Checked))
                        bmp.Save(dlg.FileName, ImageFormat.Png);
                }
                catch (Exception e) { MessageBox.Show(this, "저장 실패: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
                finally { Cursor = Cursors.Default; }
            }
        }

        // 1편 타일셋: 지금 폴더 → 예전에 연 폴더 → 직접 고른 폴더 순으로 찾는다
        List<Theme> FindV1Themes()
        {
            var list = client.Themes.Where(t => t.Ok && t.Version == 1).ToList();
            if (list.Count > 0) return list;
            if (v1Themes != null && v1Themes.Count > 0) return v1Themes;
            foreach (var root in Config.Recent())
            {
                list = Client.LoadThemes(root, 1);
                if (list.Count > 0) return v1Themes = list;
            }
            MessageBox.Show(this, "1편 타일셋이 필요합니다. 마지막왕국1 클라이언트 폴더를 골라 주세요.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            string picked;
            try { picked = FolderPicker.Show(this, "마지막왕국1 클라이언트 폴더를 고르세요", null); }
            catch (Exception) { picked = null; }
            string r = Client.FindRoot(picked);
            if (r == null) return new List<Theme>();
            list = Client.LoadThemes(r, 1);
            if (list.Count > 0) { Config.AddRecent(r); v1Themes = list; }
            return list;
        }

        void SaveAsV1()
        {
            if (view == null || currentMap == null || currentMap.Version != 2) return;
            Cursor = Cursors.WaitCursor;
            var v1 = FindV1Themes();
            Cursor = Cursors.Default;
            if (v1.Count == 0)
            {
                MessageBox.Show(this, "1편 타일셋을 찾지 못해 바꿀 수 없습니다.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 1편에 없는 타일셋이면 시작하지 않는다 (예전에는 비슷한 그림을 끝없이 찾느라 멈춘 것처럼 보였다)
            double coverage;
            Theme dst;
            Cursor = Cursors.WaitCursor;
            try { dst = V1Converter.PickTarget(currentMap, view.Theme, v1, out coverage); }
            finally { Cursor = Cursors.Default; }
            string why = V1Converter.WhyNot(currentMap, view.Theme, dst, coverage);
            if (why != null)
            {
                MessageBox.Show(this, why, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ConvertResult r = null;
            Exception error = null;
            var map = currentMap; var src = view.Theme;
            bool cancelled = Progress.Run(this, "1편 형식으로 바꾸는 중… (" + map.FileName + ")", isCancelled =>
            {
                try { r = V1Converter.Convert(map, src, dst, isCancelled); }
                catch (OperationCanceledException) { }
                catch (Exception e) { error = e; }
            });
            if (cancelled || (r == null && error == null)) return;
            if (error != null)
            {
                MessageBox.Show(this, "바꾸기 실패: " + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (r.TilesNear + r.ObjectsDropped > 0 &&
                MessageBox.Show(this, "1편 타일셋에 같은 그림이 없는 부분이 있습니다. 그래도 저장할까요?\n\n" + r.Report(), Text,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
                return;

            using (var dlg = new SaveFileDialog
            {
                Filter = "1편 맵 파일|*.map",
                Title = "1편 형식으로 저장 (기존 1편 맵을 덮어쓰지 않도록 주의)",
                FileName = Path.GetFileNameWithoutExtension(currentMap.FileName).ToLowerInvariant() + "_lk2.map",
                OverwritePrompt = true
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { File.WriteAllBytes(dlg.FileName, r.Data); }
                catch (Exception e)
                {
                    MessageBox.Show(this, "저장 실패: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                MessageBox.Show(this, "저장했습니다: " + dlg.FileName + "\n\n" + r.Report(), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        string lastExportDir;

        void ExportSet()
        {
            if (view == null || currentMap == null || currentMap.Version != 2) return;
            Theme theme = view.Theme;
            string outDir;
            try { outDir = FolderPicker.Show(this, "세트를 내보낼 폴더를 고르세요 (그 안에 '" + theme.Id + "_1편' 폴더가 생깁니다)", lastExportDir); }
            catch (Exception)
            {
                using (var dlg = new FolderBrowserDialog { Description = "세트를 내보낼 폴더를 고르세요" })
                    outDir = dlg.ShowDialog(this) == DialogResult.OK ? dlg.SelectedPath : null;
            }
            if (outDir == null) return;
            lastExportDir = outDir;
            string target = Path.Combine(outDir, theme.Id + "_1편");
            if (Directory.Exists(target) && MessageBox.Show(this, target + "\n폴더가 이미 있습니다. 같은 이름의 파일을 덮어쓸까요?", Text,
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
                return;

            ExportResult r = null;
            Exception error = null;
            var c = client;
            bool cancelled = Progress.Run(this, "'" + theme.Id + "' 타일셋과 맵을 1편 형식으로 내보내는 중…", isCancelled =>
            {
                try
                {
                    var maps = SetExporter.MapsOf(c, theme, isCancelled);
                    r = SetExporter.Run(c, theme, maps, outDir, isCancelled);
                }
                catch (OperationCanceledException) { }
                catch (Exception e) { error = e; }
            });
            if (cancelled || (r == null && error == null)) return;
            if (error != null)
            {
                MessageBox.Show(this, "내보내기 실패: " + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            MessageBox.Show(this, r.Report(), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (view != null && canvas.Focused)
            {
                float step = 200f / canvas.Zoom;
                PointF o = canvas.Offset;
                switch (keyData)
                {
                    case Keys.Left: canvas.Offset = new PointF(o.X - step, o.Y); canvas.Invalidate(); return true;
                    case Keys.Right: canvas.Offset = new PointF(o.X + step, o.Y); canvas.Invalidate(); return true;
                    case Keys.Up: canvas.Offset = new PointF(o.X, o.Y - step); canvas.Invalidate(); return true;
                    case Keys.Down: canvas.Offset = new PointF(o.X, o.Y + step); canvas.Invalidate(); return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
