// 마지막왕국 1편(ATZ*1)·2편(ATZ*2) 맵·타일·오브젝트 파일 읽기.
//
// ── 1편 ──────────────────────────────────────────────────────────────
//  .map  "ATZMAP1"(16) "MAP"(16) 폭(i32) 높이(i32) 타일셋명(16) 오브젝트셋명(16) 오브젝트수(i32)
//        셀[높이][폭] 4바이트: [0..2] 타일그룹 키, [3] 그룹 안 타일 번호
//        오브젝트[n] 32바이트: x(i32) y(i32) 미사용(8) 이름(16, 널 종료)  ※ (x, y)는 오브젝트 아래쪽 줄의 왼쪽 칸
//        (서버 Map2.cs는 이름을 앞 8바이트만 읽는다: "계단올라4-1"과 "계단올라1"을 구분하지 못함)
//  .til  "ATZTIL1"(8) 그룹수(i32), 그룹마다: 키(4) 종류(i32) 열(i32) 행(i32) 32(i32) 24(i32)
//        RGB555 픽셀[열*행][24][32], 통행불가 플래그[열*행]
//  .obj  "ATZOBJ1"(8) 개수(i32), 개수마다: 이름(16) tw th 폭 높이 offX offY(i32 x6)
//        RGB555 픽셀[높이][폭] (0 = 투명), 통행불가 플래그[th][tw] (마지막 줄이 기준 칸 줄)
//
// ── 2편 ──────────────────────────────────────────────────────────────
//  .map  "ATZMAP2"(16) 40(i32) 폭(i32) 높이(i32), 이어서 40×40칸 구역마다(행 우선) 머리 20바이트 + 셀[40][40]
//        셀 12바이트: w0 바닥 타일 ([0..1] 그룹 번호 0 = 빈 칸, [2] 그룹 안 이미지 번호, [3] 덧그림 그룹 번호 하위 8비트)
//                     w1 [0] 덧그림 그룹 번호 상위 8비트, [1] 덧그림 이미지 번호, [2..3] 오브젝트 번호 (0 = 없음)
//                     덧그림 = 바닥 위에 투명(0)을 빼고 겹쳐 그리는 두 번째 타일 (용암 가장자리 등, 주로 종류 2 그룹)
//                     w2 [1..2] 지붕 오브젝트 번호(*rof.obj), [3] 통행 속성 (0 = 통과, 그 밖 = 막힘)
//  .til  "ATZTIL2"(8) 그룹수(i32) 예약(4096), 그룹마다: 번호(u16) 0(u16) 종류(u8) 열 행 변형수 32 24(i32 x5)
//        플래그 영역(84) 쓰레기(4) RGB555 픽셀[열*행*변형수][24][32]
//  .obj  "ATZOBJ2"(8) 개수(i32), 개수마다: 번호 tw th 폭 높이 offX offY(i32 x7) 플래그 영역(276) 쓰레기(4)
//        RGB555 픽셀[높이][폭] (0 = 투명, 0x0421 = 반투명 그림자 / 2편·포에버는 0x001F)
//  맵에는 어느 타일셋을 쓰는지 들어 있지 않다. 파일 이름 규칙과 내용 일치 정도로 짝을 정한다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKMapViewer
{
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

        // 파일 앞 8바이트로 형식 판별: 1, 2, 모르면 0
        public static int Version(string path, string kind)
        {
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var b = new byte[8];
                    if (f.Read(b, 0, 8) < 8) return 0;
                    string s = Encoding.ASCII.GetString(b, 0, 7);
                    if (s == "ATZ" + kind + "1") return 1;
                    if (s == "ATZ" + kind + "2") return 2;
                }
            }
            catch (IOException) { }
            return 0;
        }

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

        public static void Check(bool ok, string path, string what)
        {
            if (!ok) throw new InvalidDataException(Path.GetFileName(path) + ": " + what);
        }
    }

    // ───────────────────────── 타일 ─────────────────────────

    class TileGroup
    {
        public int Key, Kind, Cols, Rows, Variants;
        public ushort[][] Tiles;   // 열*행*변형수 장
        public byte[] Attrs;       // 열*행
    }

    class TileSet
    {
        public const int TW = 32, TH = 24;
        public int Version;
        public readonly Dictionary<int, TileGroup> Groups = new Dictionary<int, TileGroup>();

        public static TileSet Load(string path) { return Load(File.ReadAllBytes(path), path); }

        public static TileSet Load(byte[] d, string path)
        {
            string magic = Bin.Str(d, 0, 8);
            var ts = new TileSet();
            if (magic == "ATZTIL1") { ts.Version = 1; ts.Load1(d, path); }
            else if (magic == "ATZTIL2") { ts.Version = 2; ts.Load2(d, path); }
            else throw new InvalidDataException(Path.GetFileName(path) + ": 타일 파일(ATZTIL1/2)이 아닙니다");
            return ts;
        }

        void Load1(byte[] d, string path)
        {
            int cnt = Bin.I32(d, 8), p = 12;
            for (int i = 0; i < cnt; i++)
            {
                var g = new TileGroup();
                g.Key = d[p] | (d[p + 1] << 8) | (d[p + 2] << 16);
                g.Kind = Bin.I32(d, p + 4);
                g.Cols = Bin.I32(d, p + 8);
                g.Rows = Bin.I32(d, p + 12);
                g.Variants = 1;
                Bin.Check(Bin.I32(d, p + 16) == TW && Bin.I32(d, p + 20) == TH, path, "타일 크기가 32x24가 아닙니다 (그룹 " + i + ")");
                p += 24;
                int n = g.Cols * g.Rows;
                p = ReadTiles(d, p, g, n);
                g.Attrs = new byte[n];
                Buffer.BlockCopy(d, p, g.Attrs, 0, n);
                p += n;
                if (!Groups.ContainsKey(g.Key)) Groups.Add(g.Key, g);
            }
            Bin.Check(p == d.Length, path, "파일 길이가 맞지 않습니다");
        }

        void Load2(byte[] d, string path)
        {
            int cnt = Bin.I32(d, 8), p = 12 + 4096;
            for (int i = 0; i < cnt; i++)
            {
                var g = new TileGroup();
                g.Key = d[p] | (d[p + 1] << 8);
                g.Kind = d[p + 4];
                g.Cols = Bin.I32(d, p + 5);
                g.Rows = Bin.I32(d, p + 9);
                g.Variants = Bin.I32(d, p + 13);
                Bin.Check(Bin.I32(d, p + 17) == TW && Bin.I32(d, p + 21) == TH, path, "타일 크기가 32x24가 아닙니다 (그룹 " + i + ")");
                int n = g.Cols * g.Rows;
                g.Attrs = new byte[n];
                Buffer.BlockCopy(d, p + 25, g.Attrs, 0, Math.Min(n, 84));
                p = ReadTiles(d, p + 113, g, n * g.Variants);
                if (!Groups.ContainsKey(g.Key)) Groups.Add(g.Key, g);
            }
            Bin.Check(p == d.Length, path, "파일 길이가 맞지 않습니다");
        }

        static int ReadTiles(byte[] d, int p, TileGroup g, int count)
        {
            g.Tiles = new ushort[count][];
            for (int t = 0; t < count; t++)
            {
                g.Tiles[t] = new ushort[TW * TH];
                Buffer.BlockCopy(d, p, g.Tiles[t], 0, TW * TH * 2);
                p += TW * TH * 2;
            }
            return p;
        }

        public ushort[] Find(int key, int idx, out TileGroup g)
        {
            if (Groups.TryGetValue(key, out g) && idx < g.Tiles.Length) return g.Tiles[idx];
            return null;
        }
    }

    // ───────────────────────── 오브젝트 ─────────────────────────

    class ObjDef
    {
        public string Name;
        public int Id;
        public int TW, TH, W, H, OX, OY;
        public ushort[] Px;
        public byte[] Attrs;
        public bool Shadow;        // ShadowKey 픽셀을 그림자로 그린다
        public ushort ShadowKey = 0x001F;   // 2편·포에버 0x001F, 1편 0x0421 (같은 그림을 비교해 확인. 1편 클라이언트는 0x001F를 파란색 그대로 그린다)
    }

    class ObjSet
    {
        public int Version;        // 1 = 이름으로 찾음, 2 = 번호로 찾음 (ATZOBJ2·ATZOBJ3)
        public int Format;         // 파일 형식 번호 (ATZOBJ1/2/3)
        public readonly List<ObjDef> List = new List<ObjDef>();
        readonly Dictionary<string, ObjDef> byName = new Dictionary<string, ObjDef>();
        readonly Dictionary<int, ObjDef> byId = new Dictionary<int, ObjDef>();
        readonly Dictionary<string, ObjDef> findCache = new Dictionary<string, ObjDef>();

        public static ObjSet Load(string path) { return Load(File.ReadAllBytes(path), path); }

        public static ObjSet Load(byte[] d, string path)
        {
            string magic = Bin.Str(d, 0, 8);
            var os = new ObjSet();
            if (magic == "ATZOBJ1") os.Version = os.Format = 1;
            else if (magic == "ATZOBJ2") os.Version = os.Format = 2;
            else if (magic == "ATZOBJ3") { os.Version = 2; os.Format = 3; }
            else throw new InvalidDataException(Path.GetFileName(path) + ": 오브젝트 파일(ATZOBJ1/2/3)이 아닙니다");

            int cnt = Bin.I32(d, 8), p = 12;
            for (int i = 0; i < cnt; i++)
            {
                var o = new ObjDef();
                int px;
                if (os.Version == 1)
                {
                    o.Name = Bin.Str(d, p, 16);
                    o.TW = Bin.I32(d, p + 16); o.TH = Bin.I32(d, p + 20);
                    o.W = Bin.I32(d, p + 24); o.H = Bin.I32(d, p + 28);
                    o.OX = Bin.I32(d, p + 32); o.OY = Bin.I32(d, p + 36);
                    px = p + 40;
                    o.Shadow = true; o.ShadowKey = 0x0421;   // 2편 석상3·기둥의 0x001F 자리가 1편에서는 모두 0x0421
                    o.Attrs = new byte[o.TW * o.TH];
                    Buffer.BlockCopy(d, px + o.W * o.H * 2, o.Attrs, 0, o.Attrs.Length);
                    p = px + o.W * o.H * 2 + o.Attrs.Length;
                }
                else if (os.Format == 3)
                {
                    // 포에버: 0(4) 번호(4) 애니메이션(1) tw 또는 간격(4) th(4) 프레임수(4) 연결번호(4) 0(4) 폭 높이 offX offY(4 x4)
                    //         플래그 영역(276) 쓰레기(4) 픽셀[프레임수][높이][폭]. 첫 프레임만 쓴다.
                    o.Id = Bin.I32(d, p + 4);
                    o.Name = "#" + o.Id;
                    bool anim = d[p + 8] != 0;
                    o.TH = Bin.I32(d, p + 13);
                    int frames = Bin.I32(d, p + 17);
                    o.W = Bin.I32(d, p + 29); o.H = Bin.I32(d, p + 33);
                    o.OX = Bin.I32(d, p + 37); o.OY = Bin.I32(d, p + 41);
                    o.TW = anim ? (o.W + 31) / 32 : Bin.I32(d, p + 9);
                    Bin.Check(frames >= 1 && o.TW >= 0 && o.TW * o.TH <= 276, path, "오브젝트 정보가 잘못되었습니다 (" + i + ")");
                    o.Attrs = new byte[o.TW * o.TH];
                    Buffer.BlockCopy(d, p + 45, o.Attrs, 0, o.Attrs.Length);
                    px = p + 329;
                    p = px + o.W * o.H * 2 * frames;
                    o.Shadow = true;
                }
                else
                {
                    o.Id = Bin.I32(d, p);
                    o.Name = "#" + o.Id;
                    o.TW = Bin.I32(d, p + 4); o.TH = Bin.I32(d, p + 8);
                    o.W = Bin.I32(d, p + 12); o.H = Bin.I32(d, p + 16);
                    o.OX = Bin.I32(d, p + 20); o.OY = Bin.I32(d, p + 24);
                    Bin.Check(o.TW * o.TH <= 276, path, "오브젝트 칸 수가 너무 큽니다 (" + i + ")");
                    o.Attrs = new byte[o.TW * o.TH];
                    Buffer.BlockCopy(d, p + 28, o.Attrs, 0, o.Attrs.Length);
                    px = p + 308;
                    p = px + o.W * o.H * 2;
                    o.Shadow = true;
                }
                Bin.Check(o.W > 0 && o.H > 0 && p <= d.Length, path, "오브젝트 정보가 잘못되었습니다 (" + i + ")");
                o.Px = new ushort[o.W * o.H];
                Buffer.BlockCopy(d, px, o.Px, 0, o.W * o.H * 2);
                os.List.Add(o);
                if (!os.byName.ContainsKey(o.Name)) os.byName.Add(o.Name, o);
                if (os.Version == 2 && !os.byId.ContainsKey(o.Id)) os.byId.Add(o.Id, o);
            }
            Bin.Check(p == d.Length, path, "파일 길이가 맞지 않습니다");
            return os;
        }

        // 1편 맵에는 이름이 8바이트까지만 저장되므로 앞부분 일치로도 찾는다 (서버 Map2.cs와 같은 방식).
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

        public ObjDef ById(int id)
        {
            ObjDef o;
            return byId.TryGetValue(id, out o) ? o : null;
        }
    }

    // ───────────────────────── 맵 ─────────────────────────

    class MapObj
    {
        public int X, Y;
        public string Name;    // 1편
        public int Id;         // 2편
        public bool Roof;      // 2편 지붕 레이어
    }

    class MapFile
    {
        public string FileName, Path;
        public int Version;
        public int W, H;
        public uint[] Cells;       // 바닥 타일 (1편 4바이트 셀 / 2편 w0)
        public uint[] ObjWord;     // 2편 w1
        public uint[] AttrWord;    // 2편 w2
        public List<MapObj> Objs = new List<MapObj>();

        public const int Block = 40;

        public static MapFile Load(string path)
        {
            var m = FromBytes(File.ReadAllBytes(path), System.IO.Path.GetFileName(path));
            m.Path = path;
            return m;
        }

        public static MapFile FromBytes(byte[] d, string fileName)
        {
            string magic = d.Length >= 16 ? Bin.Str(d, 0, 16) : "";
            var m = new MapFile();
            m.FileName = fileName;
            if (magic == "ATZMAP1") m.Load1(d);
            else if (magic == "ATZMAP2") m.Load2(d);
            else throw new InvalidDataException(m.FileName + ": 맵 파일(ATZMAP1/2)이 아닙니다");
            return m;
        }

        void Load1(byte[] d)
        {
            Version = 1;
            W = Bin.I32(d, 32); H = Bin.I32(d, 36);
            int n = Bin.I32(d, 72);
            Bin.Check(d.Length >= 76 && W > 0 && H > 0 && 76L + (long)W * H * 4 + n * 32L <= d.Length, FileName, "크기 정보가 파일 길이와 맞지 않습니다");
            Cells = new uint[W * H];
            Buffer.BlockCopy(d, 76, Cells, 0, Cells.Length * 4);
            int p = 76 + Cells.Length * 4;
            // 이름은 +16부터 16바이트 (널 뒤는 쓰레기). 서버 Map2.cs는 앞 8바이트만 읽는다.
            for (int i = 0; i < n; i++, p += 32)
                Objs.Add(new MapObj { X = Bin.I32(d, p), Y = Bin.I32(d, p + 4), Name = Bin.StrTrimmed(d, p + 16, 16) });
        }

        void Load2(byte[] d)
        {
            Version = 2;
            W = Bin.I32(d, 20); H = Bin.I32(d, 24);
            Bin.Check(W > 0 && H > 0 && W % Block == 0 && H % Block == 0, FileName, "맵 크기가 40의 배수가 아닙니다");
            int bw = W / Block, bh = H / Block;
            Bin.Check(28L + (long)bw * bh * (20 + Block * Block * 12) == d.Length, FileName, "크기 정보가 파일 길이와 맞지 않습니다");
            Cells = new uint[W * H];
            ObjWord = new uint[W * H];
            AttrWord = new uint[W * H];
            int p = 28;
            for (int b = 0; b < bw * bh; b++)
            {
                p += 20;   // 구역 머리 (지금까지 본 파일은 전부 0)
                int bx = (b % bw) * Block, by = (b / bw) * Block;
                for (int cy = 0; cy < Block; cy++)
                    for (int cx = 0; cx < Block; cx++, p += 12)
                    {
                        int i = (by + cy) * W + bx + cx;
                        Cells[i] = BitConverter.ToUInt32(d, p);
                        ObjWord[i] = BitConverter.ToUInt32(d, p + 4);
                        AttrWord[i] = BitConverter.ToUInt32(d, p + 8);
                    }
            }
            // 칸에 기록된 오브젝트·지붕을 목록으로 만든다 (행 우선이라 이미 y, x 순서)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    int oid = (int)(ObjWord[i] >> 16);
                    if (oid != 0) Objs.Add(new MapObj { X = x, Y = y, Id = oid, Name = "#" + oid });
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    int rid = (int)((AttrWord[i] >> 8) & 0xFFFF);
                    if (rid != 0) Objs.Add(new MapObj { X = x, Y = y, Id = rid, Name = "지붕#" + rid, Roof = true });
                }
        }

        // 2편 w0: [0..1] 그룹 번호 (0 = 빈 칸), [2] 그룹 안 이미지 번호, [3] 덧그림 그룹 번호 하위 8비트
        public void TileRef(int i, out int key, out int idx)
        {
            uint c = Cells[i];
            if (Version == 1) { key = (int)(c & 0xFFFFFF); idx = (int)(c >> 24); }
            else { key = (int)(c & 0xFFFF); idx = (int)((c >> 16) & 0xFF); }
        }

        public bool IsEmpty(int key) { return Version == 2 && key == 0; }

        // 2편 덧그림 타일 (없으면 false). 그룹 = w0[3] | w1[0] << 8, 번호 = w1[1]
        public bool Overlay(int i, out int key, out int idx)
        {
            key = 0; idx = 0;
            if (Version != 2) return false;
            key = (int)(Cells[i] >> 24) | (int)((ObjWord[i] & 0xFF) << 8);
            idx = (int)((ObjWord[i] >> 8) & 0xFF);
            return key != 0;
        }

        // 2편: 칸의 통행 속성 (0 = 통과)
        public int Attr(int i) { return Version == 2 ? (int)(AttrWord[i] >> 24) : 0; }

        public int ObjectCount { get { return Objs.Count(o => !o.Roof); } }
        public int RoofCount { get { return Objs.Count(o => o.Roof); } }
    }

    // ───────────────────────── 타일셋 묶음 ─────────────────────────

    class Theme
    {
        public string Id, Label, TilFile, ObjFile, RoofFile, Source;
        public int Version;
        public TileSet Til;
        public ObjSet Obj, Roof;
        public string Error;
        public bool Ok { get { return Til != null && Obj != null; } }

        public Theme(string id, string label, string til, string obj, string roof)
        {
            Id = id; Label = label; TilFile = til; ObjFile = obj; RoofFile = roof;
        }

        public string Display
        {
            get { return Label + (Version == 2 ? " · 2편" : "") + (Source != null ? " ← " + Source : ""); }
        }

        public Theme Clone() { return new Theme(Id, Label, TilFile, ObjFile, RoofFile); }
    }

    class Client
    {
        public string Root, MapDir;
        public List<Theme> Themes = new List<Theme>();
        public Dictionary<string, int> MapVersions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // 1편·2편에서 본 타일셋 묶음 + 폴더에서 찾은 "xxxtil.til / xxxobj.obj (/ xxxrof.obj)" 짝 (포에버의 m3fear 등).
        // 같은 이름이라도 폴더에 따라 1편 또는 2편 형식이다.
        static List<Theme> Definitions(string root)
        {
            var list = new List<Theme>
            {
                new Theme("LK",      "LK (일반)",          "LkTil.Til",    "LkObj.Obj",    null),
                new Theme("VV",      "VV (지구라트)",      "VV.Til",       "VV.Obj",       null),
                new Theme("PS",      "PS (독방)",          "pstil.til",    "psobj.obj",    null),
                new Theme("Weak",    "Weak (동굴·광산)",   "weaktil.til",  "weakobj.obj",  null),
                new Theme("Bone",    "Bone",               "bonetil.Til",  "boneobj.Obj",  null),
                new Theme("M2PS",    "M2PS",               "m2pstil.til",  "m2psobj.obj",  null),
                new Theme("M2Miner", "M2Miner (광산)",     "m2miner.til",  "m2miner.Obj",  null),
                new Theme("Neo",     "Neo (마을)",         "neotil.til",   "neoobj.obj",   "neorof.obj"),
                new Theme("M2Neo",   "M2Neo (마을)",       "m2neotil.til", "m2neoobj.obj", "m2neorof.obj"),
                new Theme("Warri",   "Warri (전쟁터)",     "warri.til",    "warri.Obj",    "warrirof.obj"),
            };
            var used = new HashSet<string>(list.SelectMany(t => new[] { t.TilFile, t.ObjFile, t.RoofFile }).Where(x => x != null), StringComparer.OrdinalIgnoreCase);
            foreach (var dir in SearchDirs(root))
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir))
                {
                    string name = System.IO.Path.GetFileName(f);
                    if (!name.EndsWith("til.til", StringComparison.OrdinalIgnoreCase) || used.Contains(name)) continue;
                    string prefix = name.Substring(0, name.Length - "til.til".Length);
                    string obj = prefix + "obj.obj", rof = prefix + "rof.obj";
                    if (prefix.Length == 0) continue;
                    if (!File.Exists(System.IO.Path.Combine(dir, obj)))
                    {
                        // 뷰어가 내보낸 1편 세트: 맵마다 "맵이름til.til" + 함께 쓰는 "세트obj.obj".
                        // 같은 이름의 맵(map\맵이름.map)에 놓인 오브젝트가 모두 들어 있는 obj 파일을 찾는다
                        string shared = SharedObjFor(root, dir, prefix);
                        if (shared == null || list.Any(t => t.Id.Equals(prefix, StringComparison.OrdinalIgnoreCase))) continue;
                        used.Add(name);
                        list.Add(new Theme(prefix, prefix, name, shared, null));
                        continue;
                    }
                    if (used.Contains(obj)) continue;
                    if (list.Any(t => t.Id.Equals(prefix, StringComparison.OrdinalIgnoreCase))) continue;
                    used.Add(name); used.Add(obj);
                    list.Add(new Theme(prefix, prefix, name, obj, File.Exists(System.IO.Path.Combine(dir, rof)) ? rof : null));
                }
            }
            return list;
        }

        static readonly Dictionary<string, KeyValuePair<DateTime, ObjSet>> objCache = new Dictionary<string, KeyValuePair<DateTime, ObjSet>>(StringComparer.OrdinalIgnoreCase);

        static ObjSet LoadObjCached(string path)
        {
            DateTime t = File.GetLastWriteTimeUtc(path);
            KeyValuePair<DateTime, ObjSet> kv;
            if (objCache.TryGetValue(path, out kv) && kv.Key == t) return kv.Value;
            var o = ObjSet.Load(path);
            objCache[path] = new KeyValuePair<DateTime, ObjSet>(t, o);
            return o;
        }

        static string SharedObjFor(string root, string dir, string mapName)
        {
            string mapPath = System.IO.Path.Combine(System.IO.Path.Combine(root, "map"), mapName + ".map");
            if (!File.Exists(mapPath)) return null;
            List<string> names;
            try
            {
                var m = MapFile.Load(mapPath);
                if (m.Version != 1) return null;
                names = m.Objs.Select(o => o.Name).Distinct().ToList();
            }
            catch (Exception) { return null; }
            string best = null; int bestMiss = int.MaxValue;
            foreach (var f in Directory.GetFiles(dir, "*obj.obj"))
            {
                ObjSet os;
                try { os = LoadObjCached(f); } catch (Exception) { continue; }
                if (os.Version != 1) continue;
                int miss = names.Count(n => os.Find(n) == null);
                if (miss < bestMiss) { bestMiss = miss; best = System.IO.Path.GetFileName(f); }
            }
            return bestMiss == 0 ? best : null;
        }

        static string[] SearchDirs(string root)
        {
            return new[] { System.IO.Path.Combine(root, "tiles"), root, System.IO.Path.Combine(root, "Data") };
        }

        // 서버 model/World/Map2.cs 의 Mapsizes1 표 (1편)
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

        // 서버 표에서 LK로 지정된 맵 (표에 있는 나머지는 전부 LK)
        static readonly HashSet<string> lkMaps = new HashSet<string>(
            ("erest loen anold weakly1 weakly2 weakly3 weakly4 weakly5 skel1 skel2 skel3 skel4 skel5 21 22 23 31 32 33 41 42 43 51 52 53 elevel " +
             "010map 020map 030map 040map 050map 060map 061map 070map 071map 080map 081map ivillage ipigmy1 ipigmy2 ipigmy3 izomby1 izomby2 izomby3 " +
             "iskel1 iskel2 iskel3 ibut1 ibut2 ibut3 imummy1 imummy2 imummy3 istone1 istone2 istone3 istone4 estart estart1 estart2 estart3 estart4 " +
             "golem golem1 golem2 golem3 golem12 great miro1 Viking 1000 qweak ebox2x2 ebox4x4 esoccer sell").Split(' ').Select(s => s + ".map"),
            StringComparer.OrdinalIgnoreCase);

        // 2편 맵 이름 → 타일셋 (작은 타일셋끼리는 내용만으로 구분되지 않아 이름으로 정한다)
        static readonly string[][] v2Rules =
        {
            new[] { "m2neosoul", "M2Neo" }, new[] { "neosoul", "Neo" }, new[] { "center", "Neo" }, new[] { "default", "Neo" },
            new[] { "warri", "Warri" }, new[] { "m2miner", "M2Miner" }, new[] { "m2ps", "M2PS" },
            new[] { "vv", "VV" }, new[] { "bone", "Bone" }, new[] { "prison", "PS" }, new[] { "ps", "PS" },
            new[] { "qweak", "Weak" }, new[] { "miner", "Weak" }, new[] { "ecell", "Weak" },
        };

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
            if (Directory.Exists(System.IO.Path.Combine(dir, "map"))) return dir;
            if (System.IO.Path.GetFileName(dir).Equals("map", StringComparison.OrdinalIgnoreCase)) return System.IO.Path.GetDirectoryName(dir);
            return null;
        }

        // root의 타일셋을 읽는다. root에 없는 형식의 맵이 있으면 otherRoots(예전에 연 폴더)에서 그 형식의 타일셋을 빌려 온다.
        public static Client Open(string root, IEnumerable<string> otherRoots)
        {
            var c = new Client();
            c.Root = root;
            c.MapDir = System.IO.Path.Combine(root, "map");
            foreach (var f in Directory.GetFiles(c.MapDir))
                if (f.EndsWith(".map", StringComparison.OrdinalIgnoreCase))
                    c.MapVersions[System.IO.Path.GetFileName(f)] = Bin.Version(f, "MAP");

            foreach (var t in Definitions(root))
                if (LoadTheme(t, root)) c.Themes.Add(t);

            foreach (int v in c.MapVersions.Values.Where(v => v != 0).Distinct().ToList())
            {
                if (c.Themes.Any(t => t.Version == v)) continue;
                foreach (var other in otherRoots ?? new string[0])
                {
                    if (string.Equals(other, root, StringComparison.OrdinalIgnoreCase) || FindRoot(other) == null) continue;
                    bool any = false;
                    foreach (var def in Definitions(other))
                    {
                        var t = def.Clone();
                        if (LoadTheme(t, other) && t.Version == v)
                        {
                            t.Source = System.IO.Path.GetFileName(other.TrimEnd('\\', '/'));
                            c.Themes.Add(t);
                            any = true;
                        }
                    }
                    if (any) break;
                }
            }
            return c;
        }

        // root에 있는 타일셋 중 version 형식인 것 (예: 2편 폴더를 보면서 1편 타일셋이 필요할 때)
        public static List<Theme> LoadThemes(string root, int version)
        {
            var list = new List<Theme>();
            if (FindRoot(root) == null) return list;
            foreach (var t in Definitions(root))
                if (LoadTheme(t, root) && t.Ok && t.Version == version)
                {
                    t.Source = System.IO.Path.GetFileName(root.TrimEnd('\\', '/'));
                    list.Add(t);
                }
            return list;
        }

        // 파일이 없으면 false. 파일이 있는데 읽지 못하면 Error를 채우고 true (목록에 "(오류)"로 보인다).
        static bool LoadTheme(Theme t, string root)
        {
            string til = Locate(root, t.TilFile), obj = Locate(root, t.ObjFile);
            if (til == null || obj == null) return false;
            try
            {
                t.Til = TileSet.Load(til);
                t.Obj = LoadObjCached(obj);
                t.Version = t.Til.Version;
                if (t.Obj.Version != t.Til.Version) throw new InvalidDataException(t.TilFile + "와 " + t.ObjFile + "의 형식(1편/2편)이 다릅니다");
                string roof = t.RoofFile != null ? Locate(root, t.RoofFile) : null;
                if (roof != null) t.Roof = ObjSet.Load(roof);
            }
            catch (Exception e)
            {
                t.Til = null; t.Obj = null; t.Roof = null;
                t.Error = e.Message;
            }
            return true;
        }

        static string Locate(string root, string file)
        {
            foreach (var dir in SearchDirs(root))
            {
                string p = System.IO.Path.Combine(dir, file);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        public string[] MapFiles()
        {
            return MapVersions.Keys.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public Theme Detect(MapFile m, out string how)
        {
            var usable = Themes.Where(t => t.Ok && t.Version == m.Version).ToList();
            how = "";
            if (usable.Count == 0) return null;

            string id = null;
            if (m.Version == 1)
            {
                if (!known.TryGetValue(m.FileName, out id) && lkMaps.Contains(m.FileName)) id = "LK";
                if (id != null) how = "서버 표";
                // 뷰어가 내보낸 세트: 맵 이름과 같은 타일셋 (맵이름til.til)
                string own = System.IO.Path.GetFileNameWithoutExtension(m.FileName);
                if (usable.Any(t => t.Id.Equals(own, StringComparison.OrdinalIgnoreCase)))
                {
                    id = usable.First(t => t.Id.Equals(own, StringComparison.OrdinalIgnoreCase)).Id;
                    how = "맵 전용 타일셋";
                }
            }
            else
            {
                string name = m.FileName.ToLowerInvariant();
                // 맵 이름이 타일셋 이름으로 시작하면 가장 긴 것 (m3beginerZomby → m3beginerZomby, m3fear1 → m3fear)
                var byPrefix = usable.Where(t => name.StartsWith(t.Id.ToLowerInvariant(), StringComparison.Ordinal))
                                     .OrderByDescending(t => t.Id.Length).FirstOrDefault();
                if (byPrefix != null) id = byPrefix.Id;
                else
                    foreach (var r in v2Rules)
                        if (name.StartsWith(r[0], StringComparison.Ordinal)) { id = r[1]; break; }
                if (id != null) how = "이름 규칙";
            }
            if (id != null)
            {
                var t = usable.FirstOrDefault(x => x.Id == id);
                if (t != null) return t;
            }

            how = "자동 추정";
            Theme best = null; long bestScore = -1;
            foreach (var t in usable)
            {
                long s = Score(m, t);
                if (s > bestScore) { bestScore = s; best = t; }
            }
            return best;
        }

        static long Score(MapFile m, Theme t)
        {
            long s = 0;
            TileGroup g;
            for (int i = 0; i < m.Cells.Length; i++)
            {
                int key, idx;
                m.TileRef(i, out key, out idx);
                if (m.IsEmpty(key) || t.Til.Find(key, idx, out g) != null) s++;
            }
            foreach (var o in m.Objs)
                if (Resolve(t, m, o) != null) s += 4;
            return s;
        }

        public static ObjDef Resolve(Theme t, MapFile m, MapObj o)
        {
            if (m.Version == 1) return t.Obj.Find(o.Name);
            ObjSet set = o.Roof ? t.Roof : t.Obj;
            return set != null ? set.ById(o.Id) : null;
        }
    }
}
