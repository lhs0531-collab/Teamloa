// 2편 맵(ATZMAP2)을 1편 형식(ATZMAP1)으로 바꾼다. 타일·오브젝트 그림은 새로 만들지 않고 1편 타일셋에서 같은 그림을 찾아 가리킨다.
// 그래서 1편과 2편에 함께 있는 타일셋(VV, PS, Weak, Bone)을 쓰는 맵만 제대로 바뀐다.
//
//  타일: 2편 (그룹, 이미지)의 픽셀과 똑같은 1편 (키, 번호)를 찾는다. 같은 그림이 여러 개면 통행불가 플래그가 2편 칸 속성과 맞는 것.
//        똑같은 것이 없으면 가장 비슷한 그림을 쓴다 (보고서의 "비슷한 타일").
//  오브젝트: 2편 번호 → 픽셀이 똑같은 1편 오브젝트 이름. 없으면 기준 칸에 맞춰 겹쳤을 때 가장 비슷한 것 (그림자 0x001F는 투명으로 봄).
//        맵 레코드에는 이름을 16바이트로 온전히 쓴다 (서버 Map2.cs는 앞 8바이트만 읽는다 → 보고서에 참고로 센다).
//  2편의 칸별 통행 속성은 1편 형식에 담을 곳이 없다. 1편은 타일·오브젝트 플래그(클라이언트)와 Map2.cs 규칙(서버)으로 벽을 정한다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKMapViewer
{
    class ConvertResult
    {
        public byte[] Data;
        public Theme Target;
        public int Cells, TilesExact, TilesNear, EmptyCells;
        public int Objects, ObjectsExact, ObjectsNear, ObjectsDropped, RoofsDropped, ServerAmbiguous, OffsetShifted, PiecesSkipped;
        public int WallBoth, WallOnlyV2, WallOnlyV1;     // 2편 속성 vs 1편 클라이언트 벽
        public readonly List<string> Notes = new List<string>();

        public string Report()
        {
            var sb = new StringBuilder();
            sb.AppendFormat("1편 타일셋: {0}\n\n", Target.Id);
            sb.AppendFormat("바닥 칸 {0:N0}개\n", Cells);
            sb.AppendFormat("  · 같은 그림으로 바꿈 {0:N0}\n", TilesExact);
            if (EmptyCells > 0) sb.AppendFormat("  · 빈 칸(2편 그룹 0) → 1편 검은 타일 {0:N0}\n", EmptyCells);
            if (TilesNear > 0) sb.AppendFormat("  · ⚠ 같은 그림이 없어 비슷한 그림으로 {0:N0}\n", TilesNear);
            sb.AppendFormat("\n오브젝트 {0:N0}개\n", Objects);
            sb.AppendFormat("  · 같은 그림으로 바꿈 {0:N0}\n", ObjectsExact);
            if (ObjectsNear > 0) sb.AppendFormat("  · ⚠ 그림자만 다른 그림 또는 1편 오브젝트 조합으로 {0:N0}\n", ObjectsNear);
            if (ObjectsDropped > 0) sb.AppendFormat("  · ⚠ 맞는 그림이 없어 뺌 {0:N0}\n", ObjectsDropped);
            if (RoofsDropped > 0) sb.AppendFormat("  · ⚠ 지붕 레이어는 1편에 없어 뺌 {0:N0}\n", RoofsDropped);
            if (PiecesSkipped > 0) sb.AppendFormat("  · 조합 조각 중 아래 바닥과 같은 그림이라 놓지 않은 것 {0:N0} (검은 공간 위의 천정 등)\n", PiecesSkipped);
            if (OffsetShifted > 0) sb.AppendFormat("  · ⚠ 그리는 위치(offX/offY)가 2편과 다른 오브젝트 {0:N0}\n", OffsetShifted);
            if (ServerAmbiguous > 0) sb.AppendFormat("  · 참고: 서버는 이름을 앞 8바이트만 읽어 다른 오브젝트로 볼 수 있음 {0:N0} (원래 1편 맵과 같은 한계)\n", ServerAmbiguous);
            sb.AppendFormat("\n통행불가 (2편 칸 속성 ↔ 1편 클라이언트 플래그)\n");
            sb.AppendFormat("  · 둘 다 막힘 {0:N0}\n", WallBoth);
            sb.AppendFormat("  · 2편만 막힘 (1편에서 지나갈 수 있게 됨) {0:N0}\n", WallOnlyV2);
            sb.AppendFormat("  · 1편만 막힘 {0:N0}\n", WallOnlyV1);
            sb.Append("  ※ 서버는 위 플래그가 아니라 Map2.cs 규칙으로 벽을 정한다.\n");
            foreach (var n in Notes.Take(20)) sb.Append("\n").Append(n);
            if (Notes.Count > 20) sb.AppendFormat("\n… 외 {0}건", Notes.Count - 20);
            return sb.ToString();
        }
    }

    static class V1Converter
    {
        class Placed { public int X, Y; public ObjDef Obj; }

        // 조각의 보이는 픽셀이 그 자리 1편 바닥 타일과 색이 거의 같으면 true
        static bool SameAsFloor(Placed pl, uint[] cells, int W, int H, Theme dst)
        {
            ObjDef o = pl.Obj;
            int ox = pl.X * TileSet.TW + o.OX, oy = pl.Y * TileSet.TH + o.OY;
            long n = 0, sum = 0, big = 0;
            TileGroup g;
            for (int y = 0; y < o.H; y++)
            {
                int py = oy + y;
                if (py < 0 || py >= H * TileSet.TH) continue;
                for (int x = 0; x < o.W; x++)
                {
                    ushort v = o.Px[y * o.W + x];
                    if (v == 0) continue;
                    int px = ox + x;
                    if (px < 0 || px >= W * TileSet.TW) continue;
                    uint c = cells[(py / TileSet.TH) * W + px / TileSet.TW];
                    ushort[] t = dst.Til.Find((int)(c & 0xFFFFFF), (int)(c >> 24), out g);
                    if (t == null) return false;
                    int d = ObjMatcher.ColorDiff(v, t[(py % TileSet.TH) * TileSet.TW + px % TileSet.TW]);
                    n++; sum += d;
                    if (d > 6) big++;
                }
            }
            return n > 0 && big <= n * 0.02 && sum <= n;
        }

        struct TileId { public int Key, Idx; public bool Wall; }

        static ulong Hash(ushort[] px)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < px.Length; i++) { h ^= px[i]; h *= 1099511628211UL; }
            return h;
        }

        static bool Same(ushort[] a, ushort[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static long Diff(ushort[] a, ushort[] b)
        {
            long d = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int x = a[i], y = b[i];
                d += Math.Abs(((x >> 10) & 31) - ((y >> 10) & 31)) + Math.Abs(((x >> 5) & 31) - ((y >> 5) & 31)) + Math.Abs((x & 31) - (y & 31));
            }
            return d;
        }

        // 변환을 시작해도 되는 최소 비율: 맵이 쓰는 타일 그림 중 1편 타일셋에서 똑같은 그림을 찾은 비율.
        // 이보다 낮으면 1편에 없는 타일셋(포에버 m3soul 등)이라 결과가 쓸모없고, 비슷한 그림 찾기에 아주 오래 걸린다.
        public const double MinTileCoverage = 0.90;

        // 1편 타일셋 후보 중 이 맵의 타일 그림을 가장 많이 가진 것 (같은 Id가 있으면 그것을 먼저 본다)
        public static Theme PickTarget(MapFile m, Theme src, IEnumerable<Theme> v1Themes)
        {
            double coverage;
            return PickTarget(m, src, v1Themes, out coverage);
        }

        public static Theme PickTarget(MapFile m, Theme src, IEnumerable<Theme> v1Themes, out double coverage)
        {
            var list = v1Themes.Where(t => t.Ok && t.Version == 1).ToList();
            Theme best = null; double bestScore = -1;
            coverage = 0;
            var used = UsedImages(m, src);
            foreach (var t in list)
            {
                var hashes = new HashSet<ulong>(t.Til.Groups.Values.SelectMany(g => g.Tiles).Select(Hash));
                double s = used.Count == 0 ? 0 : used.Count(px => hashes.Contains(Hash(px))) / (double)used.Count;
                double score = s + (t.Id == src.Id ? 0.001 : 0);   // 같으면 이름이 같은 쪽
                if (score > bestScore) { bestScore = score; best = t; coverage = s; }
            }
            if (best == null) coverage = 0;
            return best;
        }

        // 변환할 수 없는 이유 (없으면 null)
        public static string WhyNot(MapFile m, Theme src, Theme dst, double coverage)
        {
            if (m.Version != 2) return "2편 형식 맵만 바꿀 수 있습니다.";
            if (dst == null) return "1편 타일셋을 찾지 못했습니다.";
            if (coverage < MinTileCoverage)
                return string.Format("이 맵은 '{0}' 타일셋을 쓰는데, 1편 타일셋에서 같은 그림을 찾은 비율이 {1:0}%뿐입니다 (가장 가까운 1편 타일셋: {2}).\n" +
                    "1편에 없는 그림이라 이 기능으로는 바꿀 수 없습니다. 대신 '타일셋 포함 내보내기'로 타일셋과 맵을 한 세트로 내보내 클라이언트에 배포하세요.",
                    src.Id, coverage * 100, dst.Id);
            return null;
        }

        static List<ushort[]> UsedImages(MapFile m, Theme src)
        {
            var seen = new HashSet<long>();
            var list = new List<ushort[]>();
            TileGroup g;
            for (int i = 0; i < m.Cells.Length; i++)
            {
                int key, idx;
                m.TileRef(i, out key, out idx);
                if (m.IsEmpty(key) || !seen.Add(((long)key << 16) | (uint)idx)) continue;
                var px = src.Til.Find(key, idx, out g);
                if (px != null) list.Add(px);
            }
            return list;
        }

        public static ConvertResult Convert(MapFile m, Theme src, Theme dst)
        {
            return Convert(m, src, dst, null);
        }

        // cancel이 true를 돌려주면 OperationCanceledException으로 멈춘다 (화면의 취소 버튼)
        public static ConvertResult Convert(MapFile m, Theme src, Theme dst, Func<bool> cancel)
        {
            Action check = () => { if (cancel != null && cancel()) throw new OperationCanceledException(); };
            if (m.Version != 2) throw new InvalidOperationException("2편 형식 맵만 바꿀 수 있습니다");
            if (dst == null || dst.Version != 1) throw new InvalidOperationException("1편 타일셋이 필요합니다");

            var r = new ConvertResult { Target = dst, Cells = m.W * m.H };

            // ── 1편 타일 그림 색인 ──
            var byHash = new Dictionary<ulong, List<TileId>>();
            var all = new List<KeyValuePair<TileId, ushort[]>>();
            foreach (var g in dst.Til.Groups.Values)
                for (int t = 0; t < g.Tiles.Length && t < 256; t++)
                {
                    var id = new TileId { Key = g.Key, Idx = t, Wall = g.Attrs[t] != 0 };
                    ulong h = Hash(g.Tiles[t]);
                    List<TileId> l;
                    if (!byHash.TryGetValue(h, out l)) byHash[h] = l = new List<TileId>();
                    l.Add(id);
                    all.Add(new KeyValuePair<TileId, ushort[]>(id, g.Tiles[t]));
                }
            Func<TileId, ushort[]> pixels = id => dst.Til.Groups[id.Key].Tiles[id.Idx];

            // 빈 칸에 쓸 1편 타일: 완전히 검은 그림 (벽 플래그가 있는 것 먼저), 없으면 가장 어두운 것
            var black = new ushort[TileSet.TW * TileSet.TH];
            TileId emptyTile = all.Where(kv => Same(kv.Value, black)).Select(kv => kv.Key).OrderBy(id => id.Wall ? 0 : 1).DefaultIfEmpty(
                               all.OrderBy(kv => Diff(kv.Value, black)).First().Key).First();

            // ── 바닥 타일 ──
            var cells = new uint[m.W * m.H];
            var cache = new Dictionary<long, List<TileId>>();     // 2편 (그룹, 이미지) → 같은 그림 후보들
            var nearCache = new Dictionary<long, TileId>();
            TileGroup sg;
            for (int i = 0; i < cells.Length; i++)
            {
                if ((i & 1023) == 0) check();
                int key, idx;
                m.TileRef(i, out key, out idx);
                bool wantWall = m.Attr(i) != 0;
                TileId pick;
                if (m.IsEmpty(key)) { pick = emptyTile; r.EmptyCells++; }
                else
                {
                    long k2 = ((long)key << 16) | (uint)idx;
                    List<TileId> cand;
                    if (!cache.TryGetValue(k2, out cand))
                    {
                        var px = src.Til.Find(key, idx, out sg);
                        cand = new List<TileId>();
                        List<TileId> l;
                        if (px != null && byHash.TryGetValue(Hash(px), out l)) cand.AddRange(l.Where(id => Same(pixels(id), px)));
                        cache[k2] = cand;
                        if (cand.Count == 0)
                        {
                            nearCache[k2] = px != null ? all.OrderBy(kv => Diff(kv.Value, px)).First().Key : emptyTile;
                            r.Notes.Add(string.Format("비슷한 타일: 2편 {0}:{1} → 1편 {2:X6}:{3}", key, idx, nearCache[k2].Key, nearCache[k2].Idx));
                        }
                    }
                    if (cand.Count > 0)
                    {
                        // 같은 그림이 여러 개면 통행불가 플래그가 2편 칸 속성과 맞는 것, 없으면 첫 번째
                        pick = cand[0];
                        foreach (var id in cand) if (id.Wall == wantWall) { pick = id; break; }
                        r.TilesExact++;
                    }
                    else { pick = nearCache[k2]; r.TilesNear++; }
                }
                cells[i] = (uint)pick.Key | ((uint)pick.Idx << 24);
            }

            // ── 오브젝트 ──
            var matcher = new ObjMatcher(dst.Obj) { Cancel = check };
            var plans = new Dictionary<int, ObjMatcher.Plan>();
            var placed = new List<Placed>();

            foreach (var o in m.Objs)
            {
                if (o.Roof) { r.RoofsDropped++; continue; }
                r.Objects++;
                ObjMatcher.Plan plan;
                if (!plans.TryGetValue(o.Id, out plan))
                {
                    ObjDef s = src.Obj.ById(o.Id);
                    plan = s != null ? matcher.Match(s) : new ObjMatcher.Plan { Kind = ObjMatcher.None, Note = "2편 오브젝트 파일에도 없음" };
                    plans[o.Id] = plan;
                    if (plan.Kind != ObjMatcher.Exact) r.Notes.Add(string.Format("2편 #{0}: {1}", o.Id, plan.Note));
                }
                switch (plan.Kind)
                {
                    case ObjMatcher.Exact: r.ObjectsExact++; break;
                    case ObjMatcher.None: r.ObjectsDropped++; continue;
                    default: r.ObjectsNear++; break;
                }
                if (plan.Shifted) r.OffsetShifted++;

                foreach (var piece in plan.Pieces)
                {
                    var pl = new Placed { X = o.X + piece.CX, Y = o.Y + piece.CY, Obj = piece.Obj };
                    // 조합 조각이 아래 바닥 타일과 같은 그림이면 놓지 않는다 (원래 1편 맵도 검은 공간 위에는 천정을 놓지 않았다.
                    // 놓으면 그리는 순서 때문에 아래 칸의 기둥 등을 가린다)
                    if (plan.Kind == ObjMatcher.Combined && plan.Pieces.Count > 1 && SameAsFloor(pl, cells, m.W, m.H, dst)) { r.PiecesSkipped++; continue; }
                    placed.Add(pl);
                }
            }

            // 원래 1편 맵처럼 (y, x) 순서로 쓴다 (1편은 이 순서로 그린다)
            var records = new List<byte[]>();
            var nameCache = new Dictionary<ObjDef, byte[]>();
            foreach (var pl in placed.OrderBy(x => x.Y).ThenBy(x => x.X))
            {
                byte[] name;
                if (!nameCache.TryGetValue(pl.Obj, out name)) nameCache[pl.Obj] = name = Name16(pl.Obj.Name);
                if (!ServerFinds(pl.Obj, dst.Obj, name)) r.ServerAmbiguous++;
                var rec = new byte[32];
                BitConverter.GetBytes(pl.X).CopyTo(rec, 0);
                BitConverter.GetBytes(pl.Y).CopyTo(rec, 4);
                Buffer.BlockCopy(name, 0, rec, 16, 16);
                records.Add(rec);
            }

            // ── 파일 ──
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(Fixed("ATZMAP1", 16)); w.Write(Fixed("MAP", 16));
            w.Write(m.W); w.Write(m.H);
            w.Write(Fixed("HpTile.Til", 16)); w.Write(Fixed("HpObject.Obj", 16));
            w.Write(records.Count);
            foreach (uint c in cells) w.Write(c);
            foreach (var rec in records) w.Write(rec);
            w.Flush();
            r.Data = ms.ToArray();

            // ── 통행불가 비교: 저장할 파일을 다시 읽어 1편 방식으로 계산 ──
            var v1 = MapFile.FromBytes(r.Data, m.FileName);
            var view = new MapView(v1, dst, false, false);
            for (int i = 0; i < cells.Length; i++)
            {
                bool a = m.Attr(i) != 0, b = view.WallKind[i] != 0;
                if (a && b) r.WallBoth++; else if (a) r.WallOnlyV2++; else if (b) r.WallOnlyV1++;
            }
            if (view.MissingTiles > 0 || view.MissingObjs > 0)
                r.Notes.Insert(0, string.Format("⚠ 다시 읽어 보니 없는 타일 {0} · 없는 오브젝트 {1}", view.MissingTiles, view.MissingObjs));
            return r;
        }

        // 1편 맵 레코드의 이름 16바이트 (널 종료, 2바이트 글자 중간에서 자르지 않음)
        static byte[] Name16(string name)
        {
            byte[] full = Bin.Kor.GetBytes(name);
            int n = 0;
            while (n < full.Length)
            {
                int step = full[n] >= 0x81 ? 2 : 1;
                if (n + step > 15) break;
                n += step;
            }
            var b = new byte[16];
            Buffer.BlockCopy(full, 0, b, 0, n);
            return b;
        }

        // 서버 Map2.cs 방식(앞 8바이트를 디코딩 → 정확히 같은 이름, 없으면 이름을 포함하는 첫 번째)으로 찾으면 원래 오브젝트가 나오는지
        static bool ServerFinds(ObjDef o, ObjSet set, byte[] name16)
        {
            string s = Bin.Kor.GetString(name16, 0, 8).Split('\0')[0];
            var exact = set.List.FirstOrDefault(x => x.Name == s);
            var found = exact ?? set.List.FirstOrDefault(x => x.Name.Contains(s));
            return found == o;
        }

        static byte[] Fixed(string s, int len)
        {
            var b = new byte[len];
            var e = Encoding.ASCII.GetBytes(s);
            Buffer.BlockCopy(e, 0, b, 0, Math.Min(len, e.Length));
            return b;
        }

    }

    // 2편 오브젝트 하나를 1편 오브젝트(들)로 나타내는 방법을 찾는다.
    //  1) 픽셀이 완전히 같은 것
    //  2) 크기가 같고 2편 그림자(0x001F) 자리만 다른 것 (1편은 그 자리에 그림자를 구워 넣었다)
    //  3) 1편 오브젝트 여러 개를 칸 단위로 맞춰 놓은 조합 (2편은 "벽위오른 + 천정 + 천정"처럼 합쳐 놓은 그림이 있다)
    //     천정의 검은 잡음 무늬는 2편과 배치가 달라 색이 거의 같으면(평균 1단계 이하) 같은 것으로 본다
    class ObjMatcher
    {
        public const int Exact = 0, SameImage = 1, Combined = 2, None = 3;

        public class Piece { public ObjDef Obj; public int CX, CY; }
        public class Plan
        {
            public int Kind;
            public bool Shifted;           // 그림이 칸 단위로 안 맞아 몇 픽셀 어긋나게 그려짐
            public string Note;
            public readonly List<Piece> Pieces = new List<Piece>();
        }

        const double SameTolerance = 0.02;    // 같은 크기 비교: 보이는 픽셀의 2%까지
        const double PieceTolerance = 0.02;   // 조합 조각: 2편 그림 안에서 다른 픽셀이 조각 픽셀의 2%까지
        const double OutsideTolerance = 0.10; // 조합 조각: 2편 그림 밖으로 삐져나오는 픽셀이 10%까지 (아래가 잘린 천정 등)
        const int BigColorDiff = 6;           // 조합 조각: RGB555 채널 차이 합이 이보다 크면 "다른 픽셀"
        const double MeanColorDiff = 1.0;     // 조합 조각: 평균 채널 차이 합 (천정처럼 같은 색 잡음 무늬는 배치가 달라도 통과)
        const double Coverage = 0.97;         // 조합이 2편 그림을 덮어야 하는 비율
        const int MaxPieces = 16, MinPiecePixels = 64;

        readonly ObjSet set;
        double lastCoverage;
        public Action Cancel;   // 조합 찾기는 오래 걸릴 수 있어 중간중간 취소를 확인한다
        readonly Dictionary<ulong, List<ObjDef>> byHash = new Dictionary<ulong, List<ObjDef>>();
        readonly Dictionary<ObjDef, int[]> opaque = new Dictionary<ObjDef, int[]>();

        public ObjMatcher(ObjSet v1)
        {
            set = v1;
            foreach (var o in v1.List)
            {
                List<ObjDef> l;
                ulong h = Key(o);
                if (!byHash.TryGetValue(h, out l)) byHash[h] = l = new List<ObjDef>();
                l.Add(o);
                var idx = new List<int>();
                for (int i = 0; i < o.Px.Length; i++) if (o.Px[i] != 0) idx.Add(i);
                opaque[o] = idx.ToArray();
            }
        }

        static ulong Key(ObjDef o)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < o.Px.Length; i++) { h ^= o.Px[i]; h *= 1099511628211UL; }
            return h ^ ((ulong)o.W << 40) ^ ((ulong)o.H << 20);
        }

        static bool SamePx(ObjDef a, ObjDef b)
        {
            if (a.W != b.W || a.H != b.H) return false;
            for (int i = 0; i < a.Px.Length; i++) if (a.Px[i] != b.Px[i]) return false;
            return true;
        }

        static bool IsShadow(ObjDef s, ushort v) { return s.Shadow && v == 0x001F; }

        public Plan Match(ObjDef s)
        {
            List<ObjDef> l;
            if (byHash.TryGetValue(Key(s), out l))
            {
                var t = l.FirstOrDefault(x => SamePx(x, s) && x.OX == s.OX && x.OY == s.OY) ?? l.FirstOrDefault(x => SamePx(x, s));
                if (t != null) return Single(t, s, Exact, "");
            }

            ObjDef best = null; double bestD = double.MaxValue;
            foreach (var t in set.List)
            {
                if (t.W != s.W || t.H != s.H) continue;
                double d = SameSizeDiff(s, t);
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best != null && bestD <= SameTolerance)
                return Single(best, s, SameImage, string.Format("1편 '{0}'와 그림자 자리만 다름 (그 밖 {1:0.#}% 다름)", best.Name, bestD * 100));

            lastCoverage = 0;
            var plan = Combine(s);
            if (plan != null) return plan;
            return new Plan { Kind = None, Note = "1편에 맞는 그림이 없어 뺌" +
                (best != null ? string.Format(" (크기가 같은 '{0}'도 {1:0}% 다름)", best.Name, bestD * 100) : "") +
                (lastCoverage > 0 ? string.Format(" (1편 조각 조합으로 {0:0}%까지만 덮임)", lastCoverage * 100) : "") };
        }

        // 그림이 같은 자리에 오도록 기준 칸을 옮긴다: 2편 그림 왼쪽 위 = X*32 + s.OX, 1편 = (X+cx)*32 + t.OX
        static Plan Single(ObjDef t, ObjDef s, int kind, string note)
        {
            int cx = (int)Math.Round((s.OX - t.OX) / 32.0), cy = (int)Math.Round((s.OY - t.OY) / 24.0);
            var p = new Plan { Kind = kind, Note = note };
            p.Pieces.Add(new Piece { Obj = t, CX = cx, CY = cy });
            int rx = s.OX - t.OX - cx * 32, ry = s.OY - t.OY - cy * 24;
            p.Shifted = rx != 0 || ry != 0;
            if (p.Shifted && kind != Exact) p.Note += string.Format(", {0},{1}픽셀 어긋남", rx, ry);
            return p;
        }

        static double SameSizeDiff(ObjDef s, ObjDef t)
        {
            long seen = 0, diff = 0;
            for (int i = 0; i < s.Px.Length; i++)
            {
                ushort a = s.Px[i], b = t.Px[i];
                if (IsShadow(s, a)) continue;
                if (a == 0 && b == 0) continue;
                seen++;
                if (a != b) diff++;
            }
            return seen == 0 ? double.MaxValue : diff / (double)seen;
        }

        static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

        public static int ColorDiff(ushort a, ushort b)
        {
            return Math.Abs(((a >> 10) & 31) - ((b >> 10) & 31)) + Math.Abs(((a >> 5) & 31) - ((b >> 5) & 31)) + Math.Abs((a & 31) - (b & 31));
        }

        // 2편 그림의 기준점이 1편 칸 격자와 1~2픽셀 어긋난 경우가 있어 (offY -191 등), 조합 전체를 조금씩 옮겨 가며 가장 잘 덮는 것을 고른다
        Plan Combine(ObjDef s)
        {
            Plan best = null; double bestCov = 0;
            foreach (int ry in new[] { 0, -1, 1, -2, 2 })
                foreach (int rx in new[] { 0, -1, 1, -2, 2 })
                {
                    double cov;
                    var p = Combine(s, rx, ry, out cov);
                    if (cov > bestCov) { bestCov = cov; best = p; }
                    if (best != null && rx == 0 && ry == 0) return best;
                }
            lastCoverage = bestCov;
            return best;
        }

        Plan Combine(ObjDef s, int rx, int ry, out double cov)
        {
            int W = s.W, H = s.H;
            var need = new bool[W * H];
            int total = 0;
            for (int i = 0; i < need.Length; i++)
                if (s.Px[i] != 0 && !IsShadow(s, s.Px[i])) { need[i] = true; total++; }
            cov = 0;
            if (total == 0) return null;

            var covered = new bool[W * H];
            int coveredN = 0;
            var plan = new Plan { Kind = Combined };
            for (int round = 0; round < MaxPieces && coveredN < total * Coverage; round++)
            {
                if (Cancel != null) Cancel();
                ObjDef bt = null; int bdx = 0, bdy = 0, bgain = 0;
                foreach (var t in set.List)
                {
                    int[] op = opaque[t];
                    if (op.Length < MinPiecePixels) continue;
                    int limit = (int)(op.Length * PieceTolerance), outLimit = (int)(op.Length * OutsideTolerance);
                    // 조각의 기준점이 칸에 맞는 위치만: (s.OX + dx - t.OX) % 32 == 0, (s.OY + dy - t.OY) % 24 == 0
                    int dx0 = -(t.W - 1), dy0 = -(t.H - 1);
                    dx0 += Mod(t.OX + rx - s.OX - dx0, 32);
                    dy0 += Mod(t.OY + ry - s.OY - dy0, 24);
                    for (int dy = dy0; dy < H; dy += 24)
                        for (int dx = dx0; dx < W; dx += 32)
                        {
                            int bad = 0, outside = 0, gain = 0, inside = 0;
                            long sum = 0;
                            foreach (int idx in op)
                            {
                                int sx = dx + idx % t.W, sy = dy + idx / t.W;
                                if (sx < 0 || sy < 0 || sx >= W || sy >= H) { if (++outside > outLimit) break; continue; }
                                int si = sy * W + sx;
                                ushort sv = s.Px[si];
                                if (IsShadow(s, sv)) continue;
                                int cd = ColorDiff(sv, t.Px[idx]);
                                if (sv == 0 || cd > BigColorDiff) { if (++bad > limit) break; continue; }
                                inside++;
                                sum += cd;
                                if (need[si] && !covered[si]) gain++;
                            }
                            if (bad <= limit && outside <= outLimit && sum <= MeanColorDiff * inside && gain > bgain) { bt = t; bdx = dx; bdy = dy; bgain = gain; }
                        }
                }
                if (bt == null || bgain < MinPiecePixels / 2) break;

                foreach (int idx in opaque[bt])
                {
                    int sx = bdx + idx % bt.W, sy = bdy + idx / bt.W;
                    if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
                    int si = sy * W + sx;
                    if (need[si] && !covered[si]) { covered[si] = true; coveredN++; }
                }
                plan.Pieces.Add(new Piece { Obj = bt, CX = (s.OX + bdx - bt.OX - rx) / 32, CY = (s.OY + bdy - bt.OY - ry) / 24 });
            }
            cov = coveredN / (double)total;
            if (cov < Coverage) return null;
            plan.Shifted = rx != 0 || ry != 0;
            plan.Note = string.Format("1편 오브젝트 {0}개 조합 ({1}), 덮은 비율 {2:0.#}%{3}", plan.Pieces.Count,
                string.Join(" + ", plan.Pieces.GroupBy(x => x.Obj.Name).Select(g => g.Count() > 1 ? g.Key + "×" + g.Count() : g.Key)), cov * 100,
                plan.Shifted ? string.Format(", {0},{1}픽셀 어긋남", -rx, -ry) : "");
            return plan;
        }
    }
}
