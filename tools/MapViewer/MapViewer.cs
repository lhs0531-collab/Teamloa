// 마지막왕국 클라이언트 맵(.map) 뷰어. 서버 프로젝트와 무관한 단독 실행 파일이다.
// 빌드: 같은 폴더의 build.bat (.NET Framework 4.x 내장 csc, C# 5 문법만 사용)
//
// 파일 형식 (모두 little-endian)
//  .map  "ATZMAP1"(16) "MAP"(16) 폭(i32) 높이(i32) 타일셋명(16) 오브젝트셋명(16) 오브젝트수(i32)
//        셀[높이][폭] 4바이트: [0..2] 타일그룹 키, [3] 그룹 안 타일 번호
//        오브젝트[n] 32바이트: x(i32) y(i32) 쓰레기(8) 이름(8) 미사용(8)  ※ (x, y)는 오브젝트 아래쪽 줄의 왼쪽 칸
//  .til  "ATZTIL1"(8) 그룹수(i32), 그룹마다: 키(4) 종류(i32) 열(i32) 행(i32) 32(i32) 24(i32)
//        RGB555 픽셀[열*행][24][32], 통행불가 플래그[열*행]
//  .obj  "ATZOBJ1"(8) 개수(i32), 개수마다: 이름(16) tw th 폭 높이 offX offY(i32 x6)
//        RGB555 픽셀[높이][폭] (0 = 투명), 통행불가 플래그[th][tw] (마지막 줄이 기준 칸 줄)
//
// 맵 파일에는 실제 타일셋 이름이 들어 있지 않다(전부 HpTile.Til). 서버 Map2.cs의 Mapsizes1 표를 쓰고,
// 표에 없는 맵은 셀과 오브젝트가 가장 많이 맞는 타일셋을 고른다.
//
// 명령줄: LKMapViewer.exe [클라이언트폴더]
//         LKMapViewer.exe --export <클라이언트폴더> <맵파일명> <출력.png> [LK|VV|PS|Weak|Bone]
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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

    static class Bin
    {
        public static readonly Encoding Kor = Encoding.GetEncoding(949);

        public static string Str(byte[] d, int off, int len)
        {
            int n = 0;
            while (n < len && off + n < d.Length && d[off + n] != 0) n++;
            return Kor.GetString(d, off, n);
        }

        // 고정 길이에서 잘려 반쪽만 남은 마지막 2바이트 문자는 버린다 (예: "중오위2끝"이 8바이트로 잘린 경우).
        public static string StrTrimmed(byte[] d, int off, int len)
        {
            int n = 0;
            while (n < len && d[off + n] != 0)
            {
                if (d[off + n] >= 0x81)
                {
                    if (n + 1 >= len || d[off + n + 1] == 0) break;
                    n += 2;
                }
                else n++;
            }
            return Kor.GetString(d, off, n);
        }

        public static int I32(byte[] d, int off) { return BitConverter.ToInt32(d, off); }

        static readonly int[] lut = BuildLut();

        static int[] BuildLut()
        {
            var t = new int[65536];
            for (int v = 0; v < 65536; v++)
            {
                int r = (v >> 10) & 31, g = (v >> 5) & 31, b = v & 31;
                r = (r << 3) | (r >> 2); g = (g << 3) | (g >> 2); b = (b << 3) | (b >> 2);
                t[v] = unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
            }
            return t;
        }

        public static int Rgb(ushort v) { return lut[v]; }
    }

    // ───────────────────────── 파일 형식 ─────────────────────────

    class TileGroup
    {
        public int Key, Kind, Cols, Rows;
        public ushort[][] Tiles;
        public byte[] Attrs;
    }

    class TileSet
    {
        public const int TW = 32, TH = 24;
        public readonly Dictionary<int, TileGroup> Groups = new Dictionary<int, TileGroup>();

        public static TileSet Load(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (Bin.Str(d, 0, 8) != "ATZTIL1") throw new InvalidDataException(path + ": ATZTIL1 파일이 아닙니다");
            var ts = new TileSet();
            int cnt = Bin.I32(d, 8), p = 12;
            for (int i = 0; i < cnt; i++)
            {
                var g = new TileGroup();
                g.Key = d[p] | (d[p + 1] << 8) | (d[p + 2] << 16);
                g.Kind = Bin.I32(d, p + 4);
                g.Cols = Bin.I32(d, p + 8);
                g.Rows = Bin.I32(d, p + 12);
                int w = Bin.I32(d, p + 16), h = Bin.I32(d, p + 20);
                if (w != TW || h != TH) throw new InvalidDataException(path + ": 타일 크기가 32x24가 아닙니다 (그룹 " + i + ")");
                p += 24;
                int n = g.Cols * g.Rows;
                g.Tiles = new ushort[n][];
                for (int t = 0; t < n; t++)
                {
                    g.Tiles[t] = new ushort[TW * TH];
                    Buffer.BlockCopy(d, p, g.Tiles[t], 0, TW * TH * 2);
                    p += TW * TH * 2;
                }
                g.Attrs = new byte[n];
                Buffer.BlockCopy(d, p, g.Attrs, 0, n);
                p += n;
                if (!ts.Groups.ContainsKey(g.Key)) ts.Groups.Add(g.Key, g);
            }
            return ts;
        }
    }

    class ObjDef
    {
        public string Name;
        public int TW, TH, W, H, OX, OY;
        public ushort[] Px;
        public byte[] Attrs;
    }

    class ObjSet
    {
        public readonly List<ObjDef> List = new List<ObjDef>();
        readonly Dictionary<string, ObjDef> byName = new Dictionary<string, ObjDef>();
        readonly Dictionary<string, ObjDef> findCache = new Dictionary<string, ObjDef>();

        public static ObjSet Load(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (Bin.Str(d, 0, 8) != "ATZOBJ1") throw new InvalidDataException(path + ": ATZOBJ1 파일이 아닙니다");
            var os = new ObjSet();
            int cnt = Bin.I32(d, 8), p = 12;
            for (int i = 0; i < cnt; i++)
            {
                var o = new ObjDef();
                o.Name = Bin.Str(d, p, 16);
                o.TW = Bin.I32(d, p + 16); o.TH = Bin.I32(d, p + 20);
                o.W = Bin.I32(d, p + 24); o.H = Bin.I32(d, p + 28);
                o.OX = Bin.I32(d, p + 32); o.OY = Bin.I32(d, p + 36);
                p += 40;
                o.Px = new ushort[o.W * o.H];
                Buffer.BlockCopy(d, p, o.Px, 0, o.W * o.H * 2);
                p += o.W * o.H * 2;
                o.Attrs = new byte[o.TW * o.TH];
                Buffer.BlockCopy(d, p, o.Attrs, 0, o.Attrs.Length);
                p += o.Attrs.Length;
                os.List.Add(o);
                if (!os.byName.ContainsKey(o.Name)) os.byName.Add(o.Name, o);
            }
            return os;
        }

        // 맵에는 이름이 8바이트까지만 저장되므로 앞부분 일치로도 찾는다 (서버 Map2.cs와 같은 방식).
        public ObjDef Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            ObjDef o;
            if (byName.TryGetValue(name, out o)) return o;
            if (findCache.TryGetValue(name, out o)) return o;
            o = List.FirstOrDefault(x => x.Name.StartsWith(name, StringComparison.Ordinal))
                ?? List.FirstOrDefault(x => x.Name.Contains(name));
            findCache[name] = o;
            return o;
        }
    }

    class MapObj
    {
        public int X, Y;
        public string Name;
    }

    class MapFile
    {
        public string FileName;
        public int W, H;
        public uint[] Cells;
        public List<MapObj> Objs = new List<MapObj>();

        public static MapFile Load(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            string magic = d.Length >= 16 ? Bin.Str(d, 0, 16) : "";
            if (magic == "ATZMAP2")
                throw new InvalidDataException(Path.GetFileName(path) + ": 구버전 ATZMAP2 형식(셀당 12바이트)은 지원하지 않습니다.\n서버에서 쓰지 않는 맵입니다 (main, mine1, soccer2, vv0).");
            if (d.Length < 76 || magic != "ATZMAP1") throw new InvalidDataException(Path.GetFileName(path) + ": ATZMAP1 파일이 아닙니다");
            var m = new MapFile();
            m.FileName = Path.GetFileName(path);
            m.W = Bin.I32(d, 32); m.H = Bin.I32(d, 36);
            int n = Bin.I32(d, 72);
            if (m.W <= 0 || m.H <= 0 || 76L + (long)m.W * m.H * 4 + n * 32L > d.Length)
                throw new InvalidDataException(m.FileName + ": 크기 정보가 파일 길이와 맞지 않습니다");
            m.Cells = new uint[m.W * m.H];
            Buffer.BlockCopy(d, 76, m.Cells, 0, m.Cells.Length * 4);
            int p = 76 + m.Cells.Length * 4;
            for (int i = 0; i < n; i++, p += 32)
                m.Objs.Add(new MapObj { X = Bin.I32(d, p), Y = Bin.I32(d, p + 4), Name = Bin.StrTrimmed(d, p + 16, 8) });
            return m;
        }
    }

    // ───────────────────────── 타일셋 묶음 ─────────────────────────

    class Theme
    {
        public string Id, Label, TilFile, ObjFile;
        public TileSet Til;
        public ObjSet Obj;
        public string Error;
        public bool Ok { get { return Til != null && Obj != null; } }

        public Theme(string id, string label, string til, string obj) { Id = id; Label = label; TilFile = til; ObjFile = obj; }
    }

    class Client
    {
        public string Root, MapDir;
        public List<Theme> Themes = new List<Theme>
        {
            new Theme("LK",   "LK (일반)",           "LkTil.Til",   "LkObj.Obj"),
            new Theme("VV",   "VV (지구라트)",       "VV.Til",      "vv.obj"),
            new Theme("PS",   "PS (독방)",           "pstil.til",   "psobj.obj"),
            new Theme("Weak", "Weak (동굴·광산)",    "weaktil.til", "weakobj.obj"),
            new Theme("Bone", "Bone",                "bonetil.Til", "boneobj.Obj"),
        };

        // 서버 model/World/Map2.cs 의 Mapsizes1 표
        static readonly Dictionary<string, string> known = BuildKnown();
        static Dictionary<string, string> BuildKnown()
        {
            var k = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in ("bone01:Bone cave:Weak cave1:Weak cave2:Weak cave3:Weak miner0:Weak miner1:Weak miner2:Weak miner3:Weak " +
                               "qweak1:Weak qweak2:Weak qweak3:Weak qweak4:Weak qweak5:Weak vv1:VV vv2:VV vv3:VV vv4:VV vv5:VV " +
                               "ps01:PS ps02:PS ps03:PS prison:PS").Split(' '))
            {
                var kv = s.Split(':');
                k[kv[0] + ".map"] = kv[1];
            }
            return k;
        }

        // 서버 코드에서 쓰는 맵 이름 (참고용 표시)
        public static readonly Dictionary<string, string> Names = BuildNames();
        static Dictionary<string, string> BuildNames()
        {
            var k = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string s = "21=마을1-21 22=마을1-22 23=마을1-23 31=마을1-31 32=마을1-32 33=마을1-33 41=마을1-41 42=마을1-42 43=마을1-43 " +
                       "51=마을1-51 52=마을1-52 53=마을1-53 1000=보물섬 anold=대장간 loen=시약상 cave=동굴1층 cave1=동굴2층 cave2=동굴3층 " +
                       "ebox2x2=대전장 ebox4x4=큰대전장 elevel=터 erest=휴게실 esoccer=축구장 estart1=가보자 estart2=초보 estart3=빅건2 " +
                       "estart4=빅건1·스콜피온 golem=골렘 miner0=광산0·아발론 miner1=광산1 miner2=광산2 miner3=광산3 prison=독방 qweak=퀘스트 " +
                       "skel1=스켈1 skel2=스켈2 skel3=스켈3 skel4=스켈4 skel5=스켈5 vv1=지구라트1 vv2=지구라트2 vv3=지구라트3 vv4=지구라트4 vv5=지구라트5 " +
                       "weakly1=위클리1 weakly2=위클리2 weakly3=위클리3 weakly4=위클리4 weakly5=위클리5 miro1=미로1";
            foreach (var p in s.Split(' '))
            {
                var kv = p.Split('=');
                k[kv[0] + ".map"] = kv[1];
            }
            return k;
        }

        public static string FindRoot(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            if (Directory.Exists(Path.Combine(dir, "map"))) return dir;
            if (Path.GetFileName(dir).Equals("map", StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(dir);
            return null;
        }

        public static Client Open(string root)
        {
            var c = new Client();
            c.Root = root;
            c.MapDir = Path.Combine(root, "map");
            foreach (var t in c.Themes)
            {
                try
                {
                    t.Til = TileSet.Load(Locate(root, t.TilFile));
                    t.Obj = ObjSet.Load(Locate(root, t.ObjFile));
                }
                catch (Exception e)
                {
                    t.Til = null; t.Obj = null;
                    t.Error = e.Message;
                }
            }
            return c;
        }

        static string Locate(string root, string file)
        {
            foreach (var dir in new[] { Path.Combine(root, "tiles"), root })
            {
                string p = Path.Combine(dir, file);
                if (File.Exists(p)) return p;
            }
            throw new FileNotFoundException(file + " 파일을 찾을 수 없습니다");
        }

        public string[] MapFiles()
        {
            return Directory.GetFiles(MapDir)
                .Where(f => f.EndsWith(".map", StringComparison.OrdinalIgnoreCase))
                .Select(Path.GetFileName)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public Theme ById(string id) { return Themes.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase)); }

        public Theme Detect(MapFile m, out bool fromTable)
        {
            string id;
            fromTable = known.TryGetValue(m.FileName, out id) || IsLkByDefault(m.FileName, out id);
            if (fromTable)
            {
                var t = ById(id);
                if (t != null && t.Ok) return t;
                fromTable = false;
            }
            Theme best = null; long bestScore = -1;
            foreach (var t in Themes)
            {
                if (!t.Ok) continue;
                long s = Score(m, t);
                if (s > bestScore) { bestScore = s; best = t; }
            }
            return best;
        }

        // 서버 표에서 LK로 지정된 맵 (표에 있는 나머지는 전부 LK)
        static readonly HashSet<string> lkMaps = new HashSet<string>(
            ("erest loen anold weakly1 weakly2 weakly3 weakly4 weakly5 skel1 skel2 skel3 skel4 skel5 21 22 23 31 32 33 41 42 43 51 52 53 elevel " +
             "010map 020map 030map 040map 050map 060map 061map 070map 071map 080map 081map ivillage ipigmy1 ipigmy2 ipigmy3 izomby1 izomby2 izomby3 " +
             "iskel1 iskel2 iskel3 ibut1 ibut2 ibut3 imummy1 imummy2 imummy3 istone1 istone2 istone3 istone4 estart estart1 estart2 estart3 estart4 " +
             "golem golem1 golem2 golem3 golem12 great miro1 Viking 1000 qweak ebox2x2 ebox4x4 esoccer sell").Split(' ').Select(s => s + ".map"),
            StringComparer.OrdinalIgnoreCase);

        static bool IsLkByDefault(string file, out string id)
        {
            id = lkMaps.Contains(file) ? "LK" : null;
            return id != null;
        }

        static long Score(MapFile m, Theme t)
        {
            long s = 0;
            foreach (uint c in m.Cells)
            {
                TileGroup g;
                if (t.Til.Groups.TryGetValue((int)(c & 0xFFFFFF), out g) && (c >> 24) < g.Tiles.Length) s++;
            }
            foreach (var o in m.Objs)
                if (t.Obj.Find(o.Name) != null) s += 4;
            return s;
        }
    }

    // ───────────────────────── 렌더링 ─────────────────────────

    class Rendered : IDisposable
    {
        public MapFile Map;
        public Theme Theme;
        public Bitmap Image;
        public bool[] Wall;          // 칸별 통행불가 (타일 + 오브젝트)
        public bool[] TileWall;      // 타일만의 통행불가
        public int[] ObjAt;          // 칸을 차지한 오브젝트 번호 (Map.Objs 인덱스), 없으면 -1
        public ObjDef[] Defs;        // Map.Objs 와 같은 순서
        public int MissingTiles, MissingObjs, WallCount;

        public void Dispose() { if (Image != null) Image.Dispose(); Image = null; }
    }

    static class Renderer
    {
        const int TW = TileSet.TW, TH = TileSet.TH;

        public static unsafe Rendered Render(MapFile m, Theme t, bool drawObjects)
        {
            var r = new Rendered { Map = m, Theme = t };
            int W = m.W, H = m.H, pw = W * TW, ph = H * TH;
            r.Wall = new bool[W * H];
            r.TileWall = new bool[W * H];
            r.ObjAt = Enumerable.Repeat(-1, W * H).ToArray();
            r.Defs = m.Objs.Select(o => t.Obj.Find(o.Name)).ToArray();
            r.Image = new Bitmap(pw, ph, PixelFormat.Format32bppRgb);

            BitmapData bd = r.Image.LockBits(new Rectangle(0, 0, pw, ph), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                int* bmp = (int*)bd.Scan0;
                int stride = bd.Stride / 4;

                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        uint c = m.Cells[y * W + x];
                        int idx = (int)(c >> 24);
                        TileGroup g;
                        int* dst = bmp + y * TH * stride + x * TW;
                        if (t.Til.Groups.TryGetValue((int)(c & 0xFFFFFF), out g) && idx < g.Tiles.Length)
                        {
                            ushort[] px = g.Tiles[idx];
                            for (int yy = 0; yy < TH; yy++)
                            {
                                int* row = dst + yy * stride;
                                int o = yy * TW;
                                for (int xx = 0; xx < TW; xx++) row[xx] = Bin.Rgb(px[o + xx]);
                            }
                            if (g.Attrs[idx] != 0) r.TileWall[y * W + x] = r.Wall[y * W + x] = true;
                        }
                        else
                        {
                            r.MissingTiles++;
                            for (int yy = 0; yy < TH; yy++)
                                for (int xx = 0; xx < TW; xx++)
                                    dst[yy * stride + xx] = (((xx >> 3) + (yy >> 3)) & 1) == 0 ? unchecked((int)0xFFFF00FF) : unchecked((int)0xFF400040);
                        }
                    }

                // 아래쪽(y가 큰) 오브젝트가 위에 그려지도록 정렬
                var order = Enumerable.Range(0, m.Objs.Count).OrderBy(i => m.Objs[i].Y).ThenBy(i => m.Objs[i].X).ToArray();
                foreach (int i in order)
                {
                    MapObj o = m.Objs[i];
                    ObjDef d = r.Defs[i];
                    if (d == null) { r.MissingObjs++; continue; }

                    for (int ry = 0; ry < d.TH; ry++)
                        for (int rx = 0; rx < d.TW; rx++)
                        {
                            int cx = o.X + rx, cy = o.Y - (d.TH - 1 - ry);
                            if (cx < 0 || cy < 0 || cx >= W || cy >= H) continue;
                            r.ObjAt[cy * W + cx] = i;
                            if (d.Attrs[ry * d.TW + rx] != 0) r.Wall[cy * W + cx] = true;
                        }

                    if (!drawObjects) continue;
                    int ox = o.X * TW + d.OX, oy = o.Y * TH + d.OY;
                    for (int yy = 0; yy < d.H; yy++)
                    {
                        int py = oy + yy;
                        if (py < 0 || py >= ph) continue;
                        int* row = bmp + py * stride;
                        int src = yy * d.W;
                        for (int xx = 0; xx < d.W; xx++)
                        {
                            int pxx = ox + xx;
                            if (pxx < 0 || pxx >= pw) continue;
                            ushort v = d.Px[src + xx];
                            if (v != 0) row[pxx] = Bin.Rgb(v);
                        }
                    }
                }
            }
            finally
            {
                r.Image.UnlockBits(bd);
            }
            r.WallCount = r.Wall.Count(b => b);
            return r;
        }
    }

    static class Cli
    {
        public static int Export(string[] a)
        {
            try
            {
                string root = Client.FindRoot(a[1]) ?? a[1];
                var c = Client.Open(root);
                var m = MapFile.Load(Path.Combine(c.MapDir, a[2]));
                bool fromTable;
                Theme t = a.Length >= 5 ? c.ById(a[4]) : c.Detect(m, out fromTable);
                if (t == null || !t.Ok) { Console.Error.WriteLine("타일셋을 불러올 수 없습니다"); return 1; }
                using (var r = Renderer.Render(m, t, true))
                {
                    r.Image.Save(a[3], ImageFormat.Png);
                    Console.WriteLine("{0} {1}x{2} 타일셋={3} 오브젝트={4} 없는타일={5} 없는오브젝트={6} 통행불가칸={7}",
                        m.FileName, m.W, m.H, t.Id, m.Objs.Count, r.MissingTiles, r.MissingObjs, r.WallCount);
                }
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
        public Rendered Data;
        public bool ShowWalls, ShowGrid, ShowObjBox;
        public float Zoom = 1f;
        public PointF Offset;               // 화면 왼쪽 위에 오는 맵 픽셀 좌표
        public Point Hover = new Point(-1, -1);
        public Point Marker = new Point(-1, -1);
        public event EventHandler HoverChanged, ZoomChanged;

        Bitmap scaled; float scaledZoom; Bitmap scaledSrc;
        Point dragStart; PointF dragOffset; bool dragging;

        public static readonly float[] Zooms = { 0.0625f, 0.09375f, 0.125f, 0.1875f, 0.25f, 0.375f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f, 4f, 6f, 8f };

        public MapCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.FromArgb(40, 40, 44);
        }

        public void SetData(Rendered r, bool keepView)
        {
            Data = r;
            DropScaled();
            if (!keepView) Fit();
            Invalidate();
        }

        void DropScaled()
        {
            if (scaled != null) scaled.Dispose();
            scaled = null; scaledSrc = null;
        }

        public void Fit()
        {
            if (Data == null || Width < 10 || Height < 10) return;
            float z = Math.Min((float)Width / Data.Image.Width, (float)Height / Data.Image.Height);
            Zoom = Zooms.LastOrDefault(s => s <= z);
            if (Zoom == 0) Zoom = Zooms[0];
            Offset = new PointF(Data.Image.Width / 2f - Width / 2f / Zoom, Data.Image.Height / 2f - Height / 2f / Zoom);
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
            Offset = new PointF(cx * TileSet.TW + TileSet.TW / 2f - Width / 2f / Zoom, cy * TileSet.TH + TileSet.TH / 2f - Height / 2f / Zoom);
            Marker = new Point(cx, cy);
            Invalidate();
            if (ZoomChanged != null) ZoomChanged(this, EventArgs.Empty);
        }

        PointF ToMap(Point p) { return new PointF(Offset.X + p.X / Zoom, Offset.Y + p.Y / Zoom); }

        RectangleF CellRect(int x, int y)
        {
            return new RectangleF((x * TileSet.TW - Offset.X) * Zoom, (y * TileSet.TH - Offset.Y) * Zoom, TileSet.TW * Zoom, TileSet.TH * Zoom);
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
            if (Data != null)
            {
                PointF mp = ToMap(e.Location);
                int cx = (int)Math.Floor(mp.X / TileSet.TW), cy = (int)Math.Floor(mp.Y / TileSet.TH);
                if (cx >= 0 && cy >= 0 && cx < Data.Map.W && cy < Data.Map.H) h = new Point(cx, cy);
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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            if (Data == null || Data.Image == null) return;

            Bitmap img = Data.Image;
            float scale = Zoom;
            // 축소 보기는 미리 줄인 이미지를 써서 계단 현상과 지연을 줄인다
            if (Zoom < 1f)
            {
                if (scaled == null || scaledZoom != Zoom || scaledSrc != img)
                {
                    DropScaled();
                    int sw = Math.Max(1, (int)Math.Round(img.Width * Zoom)), sh = Math.Max(1, (int)Math.Round(img.Height * Zoom));
                    scaled = new Bitmap(sw, sh, PixelFormat.Format32bppRgb);
                    using (var sg = Graphics.FromImage(scaled))
                    {
                        sg.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        sg.DrawImage(img, new Rectangle(0, 0, sw, sh));
                    }
                    scaledZoom = Zoom; scaledSrc = img;
                }
                img = scaled;
                scale = 1f;
            }

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            float imgScale = Zoom / scale;   // 맵 픽셀 → 그릴 이미지 픽셀
            RectangleF view = new RectangleF(Offset.X * imgScale, Offset.Y * imgScale, Width / scale, Height / scale);
            RectangleF src = RectangleF.Intersect(view, new RectangleF(0, 0, img.Width, img.Height));
            if (src.Width > 0 && src.Height > 0)
            {
                RectangleF dst = new RectangleF((src.X - view.X) * scale, (src.Y - view.Y) * scale, src.Width * scale, src.Height * scale);
                g.DrawImage(img, dst, src, GraphicsUnit.Pixel);
            }
            g.PixelOffsetMode = PixelOffsetMode.Default;

            int x0 = Math.Max(0, (int)Math.Floor(Offset.X / TileSet.TW)), y0 = Math.Max(0, (int)Math.Floor(Offset.Y / TileSet.TH));
            int x1 = Math.Min(Data.Map.W - 1, (int)Math.Floor((Offset.X + Width / Zoom) / TileSet.TW));
            int y1 = Math.Min(Data.Map.H - 1, (int)Math.Floor((Offset.Y + Height / Zoom) / TileSet.TH));

            if (ShowWalls)
            {
                var tileRects = new List<RectangleF>();
                var objRects = new List<RectangleF>();
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int i = y * Data.Map.W + x;
                        if (!Data.Wall[i]) continue;
                        (Data.TileWall[i] ? tileRects : objRects).Add(CellRect(x, y));
                    }
                using (var b = new SolidBrush(Color.FromArgb(110, 255, 40, 40)))
                    if (tileRects.Count > 0) g.FillRectangles(b, tileRects.ToArray());
                using (var b = new SolidBrush(Color.FromArgb(110, 255, 150, 0)))
                    if (objRects.Count > 0) g.FillRectangles(b, objRects.ToArray());
            }

            if (ShowObjBox && Zoom >= 0.25f)
            {
                using (var pen = new Pen(Color.FromArgb(200, 0, 220, 255)))
                    for (int i = 0; i < Data.Map.Objs.Count; i++)
                    {
                        var o = Data.Map.Objs[i];
                        var d = Data.Defs[i];
                        if (o.X < x0 - 12 || o.X > x1 + 12 || o.Y < y0 - 2 || o.Y > y1 + 16) continue;
                        if (d == null)
                        {
                            RectangleF rr = CellRect(o.X, o.Y);
                            g.DrawLine(Pens.Magenta, rr.Left, rr.Top, rr.Right, rr.Bottom);
                            g.DrawLine(Pens.Magenta, rr.Right, rr.Top, rr.Left, rr.Bottom);
                            continue;
                        }
                        RectangleF a = CellRect(o.X, o.Y - d.TH + 1);
                        g.DrawRectangle(pen, a.X, a.Y, d.TW * TileSet.TW * Zoom, d.TH * TileSet.TH * Zoom);
                    }
            }

            if (ShowGrid && TileSet.TH * Zoom >= 6)
            {
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255)))
                {
                    for (int x = x0; x <= x1 + 1; x++)
                    {
                        float sx = (x * TileSet.TW - Offset.X) * Zoom;
                        g.DrawLine(pen, sx, (y0 * TileSet.TH - Offset.Y) * Zoom, sx, ((y1 + 1) * TileSet.TH - Offset.Y) * Zoom);
                    }
                    for (int y = y0; y <= y1 + 1; y++)
                    {
                        float sy = (y * TileSet.TH - Offset.Y) * Zoom;
                        g.DrawLine(pen, (x0 * TileSet.TW - Offset.X) * Zoom, sy, ((x1 + 1) * TileSet.TW - Offset.X) * Zoom, sy);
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
                int oi = Data.ObjAt[Hover.Y * Data.Map.W + Hover.X];
                if (oi >= 0 && Data.Defs[oi] != null)
                {
                    var o = Data.Map.Objs[oi]; var d = Data.Defs[oi];
                    RectangleF a = CellRect(o.X, o.Y - d.TH + 1);
                    using (var pen = new Pen(Color.FromArgb(220, 0, 255, 120)) { DashStyle = DashStyle.Dash })
                        g.DrawRectangle(pen, a.X, a.Y, d.TW * TileSet.TW * Zoom, d.TH * TileSet.TH * Zoom);
                }
                RectangleF r = CellRect(Hover.X, Hover.Y);
                g.DrawRectangle(Pens.White, r.X, r.Y, r.Width, r.Height);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DropScaled();
            base.Dispose(disposing);
        }
    }

    // Windows 탐색기 형식의 폴더 선택 창 (IFileOpenDialog + FOS_PICKFOLDERS).
    // FolderBrowserDialog와 달리 주소 표시줄과 경로 입력칸이 있다. 취소하면 null.
    static class FolderPicker
    {
        const uint FOS_PICKFOLDERS = 0x20, FOS_FORCEFILESYSTEM = 0x40, FOS_PATHMUSTEXIST = 0x800;
        const uint SIGDN_FILESYSPATH = 0x80058000;
        const int ERROR_CANCELLED = unchecked((int)0x800704C7);

        public static string Show(IWin32Window owner, string title, string initialDir)
        {
            var dlg = (IFileDialog)new FileOpenDialogCom();
            try
            {
                uint opts;
                dlg.GetOptions(out opts);
                dlg.SetOptions(opts | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
                dlg.SetTitle(title);
                if (!string.IsNullOrEmpty(initialDir) && Directory.Exists(initialDir))
                {
                    try
                    {
                        IShellItem folder;
                        Guid iid = typeof(IShellItem).GUID;
                        SHCreateItemFromParsingName(initialDir, IntPtr.Zero, ref iid, out folder);
                        dlg.SetFolder(folder);
                    }
                    catch (COMException) { }   // 시작 폴더를 못 정해도 창은 띄운다
                }

                int hr = dlg.Show(owner != null ? owner.Handle : IntPtr.Zero);
                if (hr == ERROR_CANCELLED) return null;
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);

                IShellItem result;
                dlg.GetResult(out result);
                string path;
                result.GetDisplayName(SIGDN_FILESYSPATH, out path);
                return path;
            }
            finally
            {
                Marshal.ReleaseComObject(dlg);
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItem item);

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class FileOpenDialogCom { }

        // 메서드 순서는 COM 인터페이스 정의 순서와 같아야 한다 (뒤쪽 안 쓰는 메서드는 생략).
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint count, IntPtr filterSpec);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }
    }

    class MainForm : Form
    {
        Client client;
        Rendered current;
        MapFile currentMap;

        readonly ListBox list = new ListBox();
        readonly TextBox filter = new TextBox();
        readonly MapCanvas canvas = new MapCanvas();
        readonly ToolStripComboBox themeBox = new ToolStripComboBox();
        readonly ToolStripButton objBtn = new ToolStripButton("오브젝트") { CheckOnClick = true, Checked = true };
        readonly ToolStripButton wallBtn = new ToolStripButton("통행불가") { CheckOnClick = true };
        readonly ToolStripButton gridBtn = new ToolStripButton("격자") { CheckOnClick = true };
        readonly ToolStripButton boxBtn = new ToolStripButton("오브젝트 범위") { CheckOnClick = true };
        readonly ToolStripTextBox gotoBox = new ToolStripTextBox { Width = 70, ToolTipText = "x,y (Enter)", BorderStyle = BorderStyle.FixedSingle };
        readonly ToolStripStatusLabel mapInfo = new ToolStripStatusLabel();
        readonly ToolStripStatusLabel hoverInfo = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        readonly ToolStripStatusLabel zoomInfo = new ToolStripStatusLabel();
        readonly ToolStripLabel rootLabel = new ToolStripLabel();
        string[] allMaps = new string[0];

        static string ConfigPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LKMapViewer", "lastdir.txt"); }
        }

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
            themeBox.Width = 150;
            themeBox.SelectedIndexChanged += delegate { if (currentMap != null) Rerender(true); };
            objBtn.CheckedChanged += delegate { if (currentMap != null) Rerender(true); };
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

            tools.Items.AddRange(new ToolStripItem[]
            {
                openBtn, new ToolStripSeparator(),
                new ToolStripLabel("타일셋"), themeBox, new ToolStripSeparator(),
                objBtn, wallBtn, gridBtn, boxBtn, new ToolStripSeparator(),
                new ToolStripLabel("좌표"), gotoBox, gotoBtn, new ToolStripSeparator(),
                fitBtn, oneBtn, saveBtn, new ToolStripSeparator(), rootLabel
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
            themeBox.Width = (int)(150 * dpi);
            gotoBox.Width = (int)(70 * dpi);

            Shown += delegate
            {
                string root = Client.FindRoot(argDir) ?? Client.FindRoot(LoadLastDir()) ?? Client.FindRoot(AppDomain.CurrentDomain.BaseDirectory);
                if (root != null) OpenClient(root); else PickFolder();
            };
        }

        static string LoadLastDir()
        {
            try { return File.Exists(ConfigPath) ? File.ReadAllText(ConfigPath).Trim() : null; }
            catch { return null; }
        }

        static void SaveLastDir(string dir)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                File.WriteAllText(ConfigPath, dir);
            }
            catch { }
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
                client = Client.Open(root);
            }
            finally { Cursor = Cursors.Default; }

            SaveLastDir(root);
            rootLabel.Text = root;

            themeBox.Items.Clear();
            themeBox.Items.Add("자동");
            foreach (var t in client.Themes) themeBox.Items.Add(t.Ok ? t.Label : t.Label + " (없음)");
            themeBox.SelectedIndex = 0;

            var bad = client.Themes.Where(t => !t.Ok).ToList();
            if (bad.Count > 0)
                MessageBox.Show(this, "일부 타일셋을 불러오지 못했습니다.\n\n" + string.Join("\n", bad.Select(t => t.Id + ": " + t.Error)),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            allMaps = client.MapFiles();
            FillList();
        }

        static string Display(string file)
        {
            string n;
            return Client.Names.TryGetValue(file, out n) ? file + "  " + n : file;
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
                int i = list.FindStringExact(Display(sel));
                if (i >= 0) list.SelectedIndex = i;   // 같은 맵이라 OpenSelected는 다시 읽지 않는다
            }
        }

        void OpenSelected()
        {
            if (client == null || list.SelectedItem == null) return;
            string file = ((string)list.SelectedItem).Split(new[] { "  " }, StringSplitOptions.None)[0];
            if (currentMap != null && currentMap.FileName == file) return;
            try
            {
                currentMap = MapFile.Load(Path.Combine(client.MapDir, file));
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            canvas.Marker = new Point(-1, -1);
            Rerender(false);
        }

        void Rerender(bool keepView)
        {
            if (currentMap == null) return;
            bool fromTable = false;
            Theme t;
            if (themeBox.SelectedIndex <= 0) t = client.Detect(currentMap, out fromTable);
            else t = client.Themes[themeBox.SelectedIndex - 1];
            if (t == null || !t.Ok)
            {
                MessageBox.Show(this, "사용할 수 있는 타일셋이 없습니다.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Cursor = Cursors.WaitCursor;
            Rendered r;
            try { r = Renderer.Render(currentMap, t, objBtn.Checked); }
            catch (Exception e)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "그리기 실패: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = Cursors.Default;

            var old = current;
            current = r;
            canvas.SetData(r, keepView);
            if (old != null) old.Dispose();

            string how = themeBox.SelectedIndex <= 0 ? (fromTable ? "서버 표" : "자동 추정") : "직접 선택";
            mapInfo.Text = string.Format("{0}  {1}×{2}  오브젝트 {3}  타일셋 {4}({5})  통행불가 {6}칸{7}",
                currentMap.FileName, currentMap.W, currentMap.H, currentMap.Objs.Count, t.Id, how, r.WallCount,
                r.MissingTiles + r.MissingObjs > 0 ? string.Format("  ⚠ 없는 타일 {0} · 없는 오브젝트 {1}", r.MissingTiles, r.MissingObjs) : "");
            Text = "마지막왕국 맵 뷰어 - " + Display(currentMap.FileName);
            UpdateHover();
        }

        void UpdateHover()
        {
            var r = current;
            Point h = canvas.Hover;
            if (r == null || h.X < 0) { hoverInfo.Text = ""; return; }
            int i = h.Y * r.Map.W + h.X;
            uint c = r.Map.Cells[i];
            var sb = new StringBuilder();
            sb.AppendFormat("({0}, {1})   셀 {2:X2} {3:X2} {4:X2} {5:X2}", h.X, h.Y, c & 0xFF, (c >> 8) & 0xFF, (c >> 16) & 0xFF, c >> 24);
            TileGroup g;
            if (r.Theme.Til.Groups.TryGetValue((int)(c & 0xFFFFFF), out g))
                sb.AppendFormat("   그룹 {0}x{1} 종류{2} #{3}", g.Cols, g.Rows, g.Kind, c >> 24);
            else sb.Append("   (타일셋에 없는 타일)");
            if (r.Wall[i]) sb.Append(r.TileWall[i] ? "   ■ 통행불가(타일)" : "   ■ 통행불가(오브젝트)");
            int oi = r.ObjAt[i];
            if (oi >= 0)
            {
                var o = r.Map.Objs[oi]; var d = r.Defs[oi];
                sb.AppendFormat("   오브젝트 '{0}' @({1}, {2})", d != null ? d.Name : o.Name, o.X, o.Y);
                if (d != null) sb.AppendFormat(" {0}x{1}칸", d.TW, d.TH);
            }
            hoverInfo.Text = sb.ToString();
        }

        void GoTo()
        {
            if (current == null) return;
            var parts = gotoBox.Text.Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
            int x, y;
            if (parts.Length != 2 || !int.TryParse(parts[0], out x) || !int.TryParse(parts[1], out y)
                || x < 0 || y < 0 || x >= current.Map.W || y >= current.Map.H)
            {
                MessageBox.Show(this, string.Format("좌표를 x,y 형식으로 입력하세요 (0~{0}, 0~{1}).", current.Map.W - 1, current.Map.H - 1),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            canvas.CenterOn(x, y);
        }

        void SavePng()
        {
            if (current == null) return;
            using (var dlg = new SaveFileDialog { Filter = "PNG 이미지|*.png", FileName = Path.GetFileNameWithoutExtension(current.Map.FileName) + ".png" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { current.Image.Save(dlg.FileName, ImageFormat.Png); }
                catch (Exception e) { MessageBox.Show(this, "저장 실패: " + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (current != null && canvas.Focused)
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
