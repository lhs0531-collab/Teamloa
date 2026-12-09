// 맵을 32×32칸 조각 단위로 그린다. 큰 맵(2편 neosoul 1000×1000 = 32000×24000픽셀)은 한 장으로 그릴 수 없어서,
// 화면에 보이는 조각만 백그라운드 스레드에서 그리고 캐시에 둔다.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading;

namespace LKMapViewer
{
    // 맵 + 타일셋을 묶어 그리기에 필요한 정보를 미리 계산해 둔 것. 만든 뒤에는 바뀌지 않아 여러 스레드에서 읽어도 된다.
    class MapView
    {
        public const int TW = TileSet.TW, TH = TileSet.TH;
        public const int ChunkCells = 32, ChunkW = ChunkCells * TW, ChunkH = ChunkCells * TH;

        public readonly MapFile Map;
        public readonly Theme Theme;
        public readonly bool DrawObjects, DrawRoofs;
        public readonly ObjDef[] Defs;       // Map.Objs 와 같은 순서
        public readonly byte[] WallKind;     // 0 통과, 1 타일, 2 오브젝트, 3 맵 속성(2편)
        public readonly int[] ObjAt;         // 칸을 차지한 오브젝트 (Map.Objs 인덱스), 없으면 -1. 지붕 제외
        public readonly int ChunksX, ChunksY;
        public int MissingTiles, MissingObjs, WallCount;
        readonly List<int>[] chunkObjs;      // 조각마다 겹치는 오브젝트 (그리는 순서)

        public int PixelW { get { return Map.W * TW; } }
        public int PixelH { get { return Map.H * TH; } }

        public MapView(MapFile m, Theme t, bool drawObjects, bool drawRoofs)
        {
            Map = m; Theme = t; DrawObjects = drawObjects; DrawRoofs = drawRoofs;
            int W = m.W, H = m.H;
            WallKind = new byte[W * H];
            ObjAt = Enumerable.Repeat(-1, W * H).ToArray();
            Defs = m.Objs.Select(o => Client.Resolve(t, m, o)).ToArray();

            TileGroup g;
            for (int i = 0; i < W * H; i++)
            {
                int key, idx;
                m.TileRef(i, out key, out idx);
                if (m.IsEmpty(key)) { }
                else if (t.Til.Find(key, idx, out g) == null) MissingTiles++;
                else if (m.Version == 1 && g.Attrs[idx] != 0) WallKind[i] = 1;
                if (m.Overlay(i, out key, out idx) && t.Til.Find(key, idx, out g) == null) MissingTiles++;
                if (m.Version == 2 && m.Attr(i) != 0) WallKind[i] = 3;
            }

            // 그리는 순서: 오브젝트를 (y, x) 순으로, 그다음 지붕을 (y, x) 순으로
            var order = Enumerable.Range(0, m.Objs.Count)
                .OrderBy(i => m.Objs[i].Roof ? 1 : 0).ThenBy(i => m.Objs[i].Y).ThenBy(i => m.Objs[i].X).ToArray();

            ChunksX = (W + ChunkCells - 1) / ChunkCells;
            ChunksY = (H + ChunkCells - 1) / ChunkCells;
            chunkObjs = new List<int>[ChunksX * ChunksY];

            foreach (int i in order)
            {
                MapObj o = m.Objs[i];
                ObjDef d = Defs[i];
                if (d == null) { MissingObjs++; continue; }

                if (!o.Roof)
                    for (int ry = 0; ry < d.TH; ry++)
                        for (int rx = 0; rx < d.TW; rx++)
                        {
                            int cx = o.X + rx, cy = o.Y - (d.TH - 1 - ry);
                            if (cx < 0 || cy < 0 || cx >= W || cy >= H) continue;
                            ObjAt[cy * W + cx] = i;
                            if (m.Version == 1 && d.Attrs[ry * d.TW + rx] != 0 && WallKind[cy * W + cx] == 0) WallKind[cy * W + cx] = 2;
                        }

                if (o.Roof ? !drawRoofs : !drawObjects) continue;
                int px0 = o.X * TW + d.OX, py0 = o.Y * TH + d.OY;
                int c0 = Math.Max(0, Floor(px0, ChunkW)), c1 = Math.Min(ChunksX - 1, Floor(px0 + d.W - 1, ChunkW));
                int r0 = Math.Max(0, Floor(py0, ChunkH)), r1 = Math.Min(ChunksY - 1, Floor(py0 + d.H - 1, ChunkH));
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        int k = r * ChunksX + c;
                        if (chunkObjs[k] == null) chunkObjs[k] = new List<int>();
                        chunkObjs[k].Add(i);
                    }
            }
            WallCount = WallKind.Count(b => b != 0);
        }

        static int Floor(int a, int b) { return a >= 0 ? a / b : -((-a + b - 1) / b); }

        public Rectangle ChunkRect(int cx, int cy)
        {
            int x = cx * ChunkW, y = cy * ChunkH;
            return new Rectangle(x, y, Math.Min(ChunkW, PixelW - x), Math.Min(ChunkH, PixelH - y));
        }

        static readonly int[] wallColors = { 0, unchecked((int)0xFFFF2828), unchecked((int)0xFFFF9600), unchecked((int)0xFFE03CFF) };

        // 조각 하나를 실제 크기로 그린다.
        public unsafe Bitmap RenderChunk(int cx, int cy, bool walls)
        {
            Rectangle rc = ChunkRect(cx, cy);
            var bmp = new Bitmap(rc.Width, rc.Height, PixelFormat.Format32bppRgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, rc.Width, rc.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                int* buf = (int*)bd.Scan0;
                int stride = bd.Stride / 4, bw = rc.Width, bh = rc.Height;
                int W = Map.W;
                int x0 = cx * ChunkCells, y0 = cy * ChunkCells;
                int x1 = Math.Min(Map.W, x0 + ChunkCells), y1 = Math.Min(Map.H, y0 + ChunkCells);
                TileGroup g;

                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        int key, idx;
                        Map.TileRef(y * W + x, out key, out idx);
                        ushort[] px = Theme.Til.Find(key, idx, out g);
                        int* dst = buf + (y - y0) * TH * stride + (x - x0) * TW;
                        if (px != null)
                        {
                            for (int yy = 0; yy < TH; yy++)
                            {
                                int* row = dst + yy * stride;
                                int o = yy * TW;
                                for (int xx = 0; xx < TW; xx++) row[xx] = Bin.Rgb(px[o + xx]);
                            }
                        }
                        else if (Map.IsEmpty(key))
                        {
                            for (int yy = 0; yy < TH; yy++)
                                for (int xx = 0; xx < TW; xx++)
                                    dst[yy * stride + xx] = unchecked((int)0xFF000000);
                        }
                        else
                        {
                            for (int yy = 0; yy < TH; yy++)
                                for (int xx = 0; xx < TW; xx++)
                                    dst[yy * stride + xx] = (((xx >> 3) + (yy >> 3)) & 1) == 0 ? unchecked((int)0xFFFF00FF) : unchecked((int)0xFF400040);
                        }

                        // 2편 덧그림 타일: 투명(0)을 빼고 바닥 위에 겹친다
                        if (Map.Overlay(y * W + x, out key, out idx))
                        {
                            ushort[] op = Theme.Til.Find(key, idx, out g);
                            if (op != null)
                                for (int yy = 0; yy < TH; yy++)
                                {
                                    int* row = dst + yy * stride;
                                    int o = yy * TW;
                                    for (int xx = 0; xx < TW; xx++) { ushort v = op[o + xx]; if (v != 0) row[xx] = Bin.Rgb(v); }
                                }
                        }
                    }

                var list = chunkObjs[cy * ChunksX + cx];
                if (list != null)
                    foreach (int i in list)
                    {
                        MapObj o = Map.Objs[i];
                        ObjDef d = Defs[i];
                        int ox = o.X * TW + d.OX - rc.X, oy = o.Y * TH + d.OY - rc.Y;
                        int ys = Math.Max(0, -oy), ye = Math.Min(d.H, bh - oy);
                        int xs = Math.Max(0, -ox), xe = Math.Min(d.W, bw - ox);
                        for (int yy = ys; yy < ye; yy++)
                        {
                            int* row = buf + (oy + yy) * stride + ox;
                            int src = yy * d.W;
                            for (int xx = xs; xx < xe; xx++)
                            {
                                ushort v = d.Px[src + xx];
                                if (v == 0) continue;
                                if (v == d.ShadowKey && d.Shadow) row[xx] = unchecked((int)0xFF000000) | ((row[xx] >> 1) & 0x7F7F7F);
                                else row[xx] = Bin.Rgb(v);
                            }
                        }
                    }

                if (walls)
                    for (int y = y0; y < y1; y++)
                        for (int x = x0; x < x1; x++)
                        {
                            int k = WallKind[y * W + x];
                            if (k == 0) continue;
                            int c = wallColors[k];
                            int cr = (c >> 16) & 255, cg = (c >> 8) & 255, cb = c & 255;
                            int* dst = buf + (y - y0) * TH * stride + (x - x0) * TW;
                            for (int yy = 0; yy < TH; yy++)
                            {
                                int* row = dst + yy * stride;
                                for (int xx = 0; xx < TW; xx++)
                                {
                                    int p = row[xx];
                                    int r = (((p >> 16) & 255) * 55 + cr * 45) / 100;
                                    int gg = (((p >> 8) & 255) * 55 + cg * 45) / 100;
                                    int b = ((p & 255) * 55 + cb * 45) / 100;
                                    row[xx] = unchecked((int)0xFF000000) | (r << 16) | (gg << 8) | b;
                                }
                            }
                        }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
            return bmp;
        }

        // 맵 전체를 한 장으로 (scale배로) 그린다. 너무 크면 호출 측에서 scale을 줄인다.
        public Bitmap RenderWhole(float scale, bool walls)
        {
            int ow = Math.Max(1, (int)Math.Round(PixelW * scale)), oh = Math.Max(1, (int)Math.Round(PixelH * scale));
            var outBmp = new Bitmap(ow, oh, PixelFormat.Format32bppRgb);
            using (var g = Graphics.FromImage(outBmp))
            {
                g.InterpolationMode = scale < 1f ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                for (int cy = 0; cy < ChunksY; cy++)
                    for (int cx = 0; cx < ChunksX; cx++)
                        using (var chunk = RenderChunk(cx, cy, walls))
                        {
                            Rectangle rc = ChunkRect(cx, cy);
                            int dx0 = (int)Math.Round(rc.X * scale), dy0 = (int)Math.Round(rc.Y * scale);
                            int dx1 = (int)Math.Round(rc.Right * scale), dy1 = (int)Math.Round(rc.Bottom * scale);
                            if (dx1 > dx0 && dy1 > dy0)
                                g.DrawImage(chunk, new Rectangle(dx0, dy0, dx1 - dx0, dy1 - dy0), 0, 0, rc.Width, rc.Height, GraphicsUnit.Pixel);
                        }
            }
            return outBmp;
        }

        // PNG로 저장할 때의 배율: 한 장이 64M픽셀(약 256MB)을 넘지 않게 줄인다.
        public float ExportScale()
        {
            double px = (double)PixelW * PixelH;
            const double limit = 64.0 * 1024 * 1024;
            return px <= limit ? 1f : (float)Math.Sqrt(limit / px);
        }
    }

    // 조각 캐시. 화면(UI 스레드)이 원하는 조각을 알려 주면 작업 스레드가 그려 넣는다.
    // 비트맵은 UI 스레드가 lock 안에서만 쓰고, 오래된 조각을 지우는 것도 lock 안에서 하므로 그리는 도중에 사라지지 않는다.
    sealed class ChunkCache : IDisposable
    {
        public const int FullLevel = 31;

        class Entry { public long Key; public Bitmap Bmp; }

        readonly object sync = new object();
        readonly Dictionary<long, LinkedListNode<Entry>> map = new Dictionary<long, LinkedListNode<Entry>>();
        readonly LinkedList<Entry> lru = new LinkedList<Entry>();
        readonly List<long> queue = new List<long>();
        HashSet<long> wanted = new HashSet<long>();
        long pixels;
        const long Budget = 48L * 1024 * 1024;     // 픽셀 수 (약 192MB)

        MapView view;
        float[] zooms;
        int generation;
        readonly Thread worker;
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        volatile bool stopping;

        public event Action Ready;

        public ChunkCache(float[] zooms)
        {
            this.zooms = zooms;
            worker = new Thread(Work) { IsBackground = true, Name = "ChunkRenderer" };
            worker.Start();
        }

        public static long Key(int level, bool walls, int cx, int cy)
        {
            return ((long)level << 48) | ((walls ? 1L : 0L) << 44) | ((long)(uint)cy << 22) | (long)(uint)cx;
        }

        public object Sync { get { return sync; } }

        public void Reset(MapView v)
        {
            lock (sync)
            {
                generation++;
                view = v;
                foreach (var e in lru) e.Bmp.Dispose();
                lru.Clear(); map.Clear(); queue.Clear(); wanted.Clear();
                pixels = 0;
            }
        }

        // lock(Sync) 안에서 부른다
        public Bitmap Get(long key)
        {
            LinkedListNode<Entry> n;
            if (!map.TryGetValue(key, out n)) return null;
            lru.Remove(n); lru.AddFirst(n);
            return n.Value.Bmp;
        }

        // 화면에 필요한 조각 목록 (가까운 것부터). 없는 것은 그리도록 맡긴다.
        public void Want(List<long> keys)
        {
            lock (sync)
            {
                wanted = new HashSet<long>(keys);
                queue.Clear();
                foreach (long k in keys) if (!map.ContainsKey(k)) queue.Add(k);
                Evict();
            }
            if (queue.Count > 0) signal.Set();
        }

        void Evict()
        {
            var n = lru.Last;
            while (pixels > Budget && n != null)
            {
                var prev = n.Previous;
                if (!wanted.Contains(n.Value.Key))
                {
                    pixels -= (long)n.Value.Bmp.Width * n.Value.Bmp.Height;
                    n.Value.Bmp.Dispose();
                    map.Remove(n.Value.Key);
                    lru.Remove(n);
                }
                n = prev;
            }
        }

        void Work()
        {
            while (!stopping)
            {
                long key = 0; MapView v = null; int gen = 0; bool got = false;
                lock (sync)
                {
                    while (queue.Count > 0)
                    {
                        key = queue[0];
                        queue.RemoveAt(0);
                        if (wanted.Contains(key) && !map.ContainsKey(key)) { got = true; v = view; gen = generation; break; }
                    }
                }
                if (!got || v == null) { signal.WaitOne(500); continue; }

                Bitmap bmp = null;
                try { bmp = Render(v, key); }
                catch (Exception) { bmp = null; }
                if (bmp == null) continue;

                bool used = false;
                lock (sync)
                {
                    if (gen == generation && !map.ContainsKey(key))
                    {
                        var node = lru.AddFirst(new Entry { Key = key, Bmp = bmp });
                        map[key] = node;
                        pixels += (long)bmp.Width * bmp.Height;
                        Evict();
                        used = true;
                    }
                }
                if (!used) bmp.Dispose();
                else if (Ready != null) Ready();
            }
        }

        Bitmap Render(MapView v, long key)
        {
            int level = (int)(key >> 48);
            bool walls = ((key >> 44) & 1) != 0;
            int cy = (int)((key >> 22) & 0x3FFFFF), cx = (int)(key & 0x3FFFFF);
            Bitmap full = v.RenderChunk(cx, cy, walls);
            if (level == FullLevel) return full;

            float z = zooms[level];
            int sw = Math.Max(1, (int)Math.Round(full.Width * z)), sh = Math.Max(1, (int)Math.Round(full.Height * z));
            var small = new Bitmap(sw, sh, PixelFormat.Format32bppRgb);
            using (var g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);   // 가장자리가 어두워지지 않게
                    g.DrawImage(full, new Rectangle(0, 0, sw, sh), 0, 0, full.Width, full.Height, GraphicsUnit.Pixel, ia);
                }
            }
            full.Dispose();
            return small;
        }

        public void Dispose()
        {
            stopping = true;
            signal.Set();
            worker.Join(2000);
            Reset(null);
        }
    }
}
