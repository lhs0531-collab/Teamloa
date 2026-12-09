// 2편·포에버 타일셋을 쓰는 맵을 "타일셋 + 맵" 한 세트로 1편 형식(ATZTIL1·ATZOBJ1·ATZMAP1)으로 내보낸다.
// 1편에 같은 그림이 없는 타일셋(포에버 m3burningplate 등)을 1편 클라이언트에서 쓰기 위한 것이다.
//
// 한 세트 = 타일셋 하나 + 같은 폴더에서 그 타일셋을 쓰는 모든 맵 (m3burningplate1~4는 타일 파일을 함께 쓴다).
// 실제로 쓰인 그룹·오브젝트만 넣는다.
//
//  타일 그룹 키 (1편 셀 [0..2]): [0] 새 그룹 번호 하위 8비트, [1] 벽 표시 (0 통과 / 1 막힘), [2] 새 그룹 번호 상위 8비트
//    2편은 칸마다 통행 속성이 있는데 1편 맵에는 담을 곳이 없다. 그래서 막힌 칸에 쓰인 그룹은 "벽 버전"(키[1] = 1, 플래그 모두 1)을
//    하나 더 만든다. 클라이언트는 타일 플래그로, 서버는 "셀 바이트[1] == 1이면 벽" 규칙으로 2편과 똑같이 막힌다.
//    (원래 1편 그룹은 키[1]이 항상 0이다.) 2편 빈 칸(그룹 0)은 검은 타일 그룹 0으로 둔다.
//  그룹 안 이미지: 1편 클라이언트는 그룹당 25장(원래 1편 최대 5×5)까지만 제대로 그린다 (2026-12-10 실제 클라이언트로 확인:
//    번호 25 이상인 칸이 엉뚱한 그림으로 나왔다). 그래서 2편 그룹 하나를 25장씩 잘라 여러 1편 그룹으로 만들고,
//    그룹 번호는 1부터 새로 매긴다. 각 그룹은 5열 × 최대 5행이다. 쓰인 조각만 넣는다.
//  덧그림: 2편·포에버 칸에는 바닥 위에 겹치는 두 번째 타일(용암 가장자리 등)이 있는데 1편에는 그런 층이 없다.
//    그래서 (바닥, 덧그림) 조합마다 둘을 합친 그림을 만들어 별도 그룹(역시 25장씩)에 넣는다.
//  오브젝트 그림자: 2편·포에버 0x001F → 1편 0x0421. 원래 0x0421인 픽셀은 그림자가 되지 않게 0x0420으로 바꾼다.
//  오브젝트 이름: "o번호", 지붕은 "r번호_칸수". 통행불가 플래그는 모두 0 (벽은 타일에 들어 있다). 애니메이션은 첫 프레임만.
//  지붕: 1편은 모든 오브젝트를 (y, x) 순서로 그려 지붕이 집 벽에 가려진다. 그래서 기준 칸을 겹치는 오브젝트보다 아래로 옮기고
//        그만큼 offY를 올린 변형을 만든다 (그림 자리는 같음).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKMapViewer
{
    class ExportResult
    {
        public string Folder, TilFile, ObjFile, TypeName;
        public readonly List<string> Maps = new List<string>();
        public int Groups, WallGroups, Images, Objects, Roofs, MissingTiles, MissingObjs, WallMismatch;
        public long TilBytes, ObjBytes;
        public int Composites;   // 바닥 + 덧그림을 합친 그림 수
        public Func<int, int, int, int> KeyOf;   // (2편 그룹, 벽, 이미지 번호) → 1편 새 그룹 번호
        public readonly List<string> Warnings = new List<string>();

        public string Report()
        {
            var sb = new StringBuilder();
            sb.AppendFormat("내보낸 곳: {0}\n\n", Folder);
            sb.AppendFormat("타일 파일 {0} ({1:N0}KB): 그룹 {2} (벽 버전 {3}), 이미지 {4:N0}장\n", TilFile, TilBytes / 1024, Groups, WallGroups, Images);
            if (Composites > 0) sb.AppendFormat("  바닥+덧그림을 합친 그림 {0:N0}장 포함\n", Composites);
            sb.AppendFormat("오브젝트 파일 {0} ({1:N0}KB): 오브젝트 {2}, 지붕 {3}\n", ObjFile, ObjBytes / 1024, Objects, Roofs);
            sb.AppendFormat("맵 {0}개: {1}\n\n", Maps.Count, string.Join(", ", Maps));
            sb.AppendFormat("다시 읽어 확인: 없는 타일 {0} · 없는 오브젝트 {1} · 2편과 통행불가가 다른 칸 {2}\n", MissingTiles, MissingObjs, WallMismatch);
            foreach (var w in Warnings) sb.Append("\n⚠ ").Append(w);
            sb.Append("\n\n서버에 붙이는 방법은 폴더 안의 '적용방법.txt'를 보세요.");
            return sb.ToString();
        }
    }

    static class SetExporter
    {
        const int TW = TileSet.TW, TH = TileSet.TH;
        const int ChunkSize = 25;   // 1편 클라이언트가 그룹당 다루는 이미지 수

        // 칸 하나가 1편에서 쓸 그림. 없는 타일은 빈 칸(0)으로, 없는 덧그림은 없는 것으로
        struct CellPic
        {
            public int Key, Idx, OKey, OIdx;
            public long Id { get { return ((long)Key << 40) | ((long)Idx << 32) | ((long)OKey << 8) | (uint)OIdx; } }
        }

        static CellPic Pic(MapFile m, Theme theme, int i)
        {
            var p = new CellPic();
            TileGroup g;
            m.TileRef(i, out p.Key, out p.Idx);
            if (m.IsEmpty(p.Key) || theme.Til.Find(p.Key, p.Idx, out g) == null) { p.Key = 0; p.Idx = 0; }
            if (!m.Overlay(i, out p.OKey, out p.OIdx) || theme.Til.Find(p.OKey, p.OIdx, out g) == null) { p.OKey = 0; p.OIdx = 0; }
            return p;
        }

        static ushort[] Composite(Theme theme, CellPic p)
        {
            TileGroup g;
            var px = new ushort[TW * TH];
            if (p.Key != 0) Array.Copy(theme.Til.Find(p.Key, p.Idx, out g), px, px.Length);
            ushort[] o = theme.Til.Find(p.OKey, p.OIdx, out g);
            for (int k = 0; k < px.Length; k++) if (o[k] != 0) px[k] = o[k];
            return px;
        }

        // 2편·포에버 그림자(0x001F) → 1편 그림자(0x0421). 원래 0x0421은 거의 같은 0x0420으로 피한다
        static ushort[] ToV1Shadow(ObjDef o)
        {
            var px = (ushort[])o.Px.Clone();
            for (int k = 0; k < px.Length; k++)
            {
                if (px[k] == 0x0421) px[k] = 0x0420;
                else if (o.Shadow && px[k] == o.ShadowKey) px[k] = 0x0421;
            }
            return px;
        }

        // (2편 그룹, 벽 여부, 조각) 묶음 키: 그룹 << 16 | 벽 << 8 | 조각
        static long ChunkKey(int gid, int wall, int chunk) { return ((long)gid << 16) | ((long)wall << 8) | (uint)chunk; }

        // 같은 폴더에서 이 타일셋을 쓰는 2편 맵 목록 (Detect 결과가 같은 것)
        public static List<string> MapsOf(Client c, Theme theme, Func<bool> cancel)
        {
            var list = new List<string>();
            foreach (var f in c.MapFiles())
            {
                if (cancel != null && cancel()) throw new OperationCanceledException();
                int v;
                if (!c.MapVersions.TryGetValue(f, out v) || v != theme.Version) continue;
                MapFile m;
                try { m = MapFile.Load(Path.Combine(c.MapDir, f)); }
                catch (Exception) { continue; }
                string how;
                if (c.Detect(m, out how) == theme) list.Add(f);
            }
            return list;
        }

        public static ExportResult Run(Client c, Theme theme, List<string> mapNames, string outRoot, Func<bool> cancel)
        {
            Action check = () => { if (cancel != null && cancel()) throw new OperationCanceledException(); };
            if (theme.Version != 2) throw new InvalidOperationException("2편·포에버 타일셋만 내보낼 수 있습니다");

            string tilName = Path.GetFileNameWithoutExtension(theme.TilFile) + ".til";
            string objName = Path.GetFileNameWithoutExtension(theme.ObjFile) + ".obj";
            var r = new ExportResult { TilFile = tilName, ObjFile = objName, TypeName = TypeName(theme.Id) };
            r.Folder = Path.Combine(outRoot, theme.Id + "_1편");

            // ── 1. 맵을 읽고 쓰인 그룹·이미지·오브젝트를 모은다 ──
            var maps = new List<MapFile>();
            // 쓰인 (2편 그룹, 벽 여부, 25장 조각) → 그 조각 안에서 쓰인 가장 큰 이미지 번호
            var chunkMax = new Dictionary<long, int>();
            var compSeq = new Dictionary<long, int>();   // (바닥, 덧그림) 조합 → 합친 그림 순번
            var compList = new List<CellPic>();
            var compWall = new SortedSet<int>();          // (합친 그림 그룹 순번 << 1) | 벽 여부
            var objIds = new SortedSet<int>();
            var roofIds = new SortedSet<int>();
            var roofVariants = new SortedSet<long>();   // (지붕 번호 << 16) | 아래로 옮긴 칸 수
            var roofShift = new Dictionary<MapObj, int>();
            foreach (var name in mapNames)
            {
                check();
                var m = MapFile.Load(Path.Combine(c.MapDir, name));
                if (m.Version != 2) continue;
                maps.Add(m);
                for (int i = 0; i < m.Cells.Length; i++)
                {
                    var pic = Pic(m, theme, i);
                    int key = pic.Key, idx = pic.Idx, wall0 = m.Attr(i) != 0 ? 1 : 0;
                    if (pic.OKey != 0)
                    {
                        long pk = pic.Id;
                        int seq;
                        if (!compSeq.TryGetValue(pk, out seq)) { seq = compList.Count; compSeq[pk] = seq; compList.Add(pic); }
                        compWall.Add(((seq / ChunkSize) << 1) | wall0);
                        continue;
                    }
                    long ck = ChunkKey(key, wall0, idx / ChunkSize);
                    int cur;
                    if (!chunkMax.TryGetValue(ck, out cur) || idx % ChunkSize > cur) chunkMax[ck] = idx % ChunkSize;
                }
                foreach (var o in m.Objs)
                {
                    var set = o.Roof ? theme.Roof : theme.Obj;
                    if (set == null || set.ById(o.Id) == null) continue;
                    if (!o.Roof) objIds.Add(o.Id); else roofIds.Add(o.Id);
                }
                foreach (var kv in RoofShifts(m, theme))
                {
                    roofShift[kv.Key] = kv.Value;
                    roofVariants.Add(((long)kv.Key.Id << 16) | (uint)kv.Value);
                }
            }
            if (maps.Count == 0) throw new InvalidOperationException("내보낼 맵이 없습니다");

            // ── 2. 타일 파일 ──
            var tms = new MemoryStream();
            var tw = new BinaryWriter(tms);
            tw.Write(Fixed("ATZTIL1", 8));
            // 새 그룹 번호: 빈 칸은 0, 나머지는 (2편 그룹, 조각) 순서로 1부터. 같은 조각의 통과·벽 버전은 같은 번호(키[1]만 다름)
            var newKey = new Dictionary<long, int>();   // (2편 그룹, 0, 조각) → 새 번호
            int next = 1;
            foreach (long ck in chunkMax.Keys.OrderBy(k => k))
            {
                long baseKey = ck & ~(1L << 8);   // 벽 비트를 뺀 것
                if (newKey.ContainsKey(baseKey)) continue;
                newKey[baseKey] = (ck >> 16) == 0 ? 0 : next++;
            }
            int compBase = next;
            next += (compList.Count + ChunkSize - 1) / ChunkSize;
            if (next > 0xFFFF) throw new InvalidOperationException("그룹이 너무 많습니다: " + next);
            r.KeyOf = (gid, wall, idx) => newKey[ChunkKey(gid, 0, idx / ChunkSize)];

            tw.Write(chunkMax.Count + compWall.Count);
            var black = new ushort[TW * TH];
            foreach (var kv in chunkMax.OrderBy(k => newKey[k.Key & ~(1L << 8)]).ThenBy(k => (k.Key >> 8) & 1))
            {
                check();
                int gid = (int)(kv.Key >> 16), wall = (int)((kv.Key >> 8) & 1), chunk = (int)(kv.Key & 0xFF);
                int key = newKey[kv.Key & ~(1L << 8)];
                TileGroup g = null;
                if (gid != 0) theme.Til.Groups.TryGetValue(gid, out g);
                int n = gid == 0 ? 1 : Math.Min(kv.Value + 1, g.Tiles.Length - chunk * ChunkSize);
                int cols = Math.Min(5, n), rows = (n + cols - 1) / cols, slots = cols * rows;
                tw.Write((byte)(key & 0xFF)); tw.Write((byte)wall); tw.Write((byte)((key >> 8) & 0xFF)); tw.Write((byte)0);
                tw.Write(g == null ? 0 : g.Kind);
                tw.Write(cols); tw.Write(rows); tw.Write(TW); tw.Write(TH);
                for (int t = 0; t < slots; t++) WritePx(tw, g == null || t >= n ? black : g.Tiles[chunk * ChunkSize + t]);
                for (int t = 0; t < slots; t++) tw.Write((byte)wall);
                r.Groups++; if (wall == 1) r.WallGroups++;
                r.Images += slots;
            }
            // 바닥 + 덧그림을 합친 그림 그룹
            foreach (int cw in compWall)
            {
                check();
                int gi = cw >> 1, wall = cw & 1, key = compBase + gi;
                int n = Math.Min(ChunkSize, compList.Count - gi * ChunkSize);
                int cols = Math.Min(5, n), rows = (n + cols - 1) / cols, slots = cols * rows;
                tw.Write((byte)(key & 0xFF)); tw.Write((byte)wall); tw.Write((byte)((key >> 8) & 0xFF)); tw.Write((byte)0);
                tw.Write(0);
                tw.Write(cols); tw.Write(rows); tw.Write(TW); tw.Write(TH);
                for (int t = 0; t < slots; t++) WritePx(tw, t >= n ? black : Composite(theme, compList[gi * ChunkSize + t]));
                for (int t = 0; t < slots; t++) tw.Write((byte)wall);
                r.Groups++; if (wall == 1) r.WallGroups++;
                r.Images += slots;
            }
            r.Composites = compList.Count;
            tw.Flush();
            byte[] tilData = tms.ToArray();

            // ── 3. 오브젝트 파일 (지붕도 같은 파일에, 이름 r번호) ──
            var oms = new MemoryStream();
            var ow = new BinaryWriter(oms);
            ow.Write(Fixed("ATZOBJ1", 8));
            ow.Write(objIds.Count + roofVariants.Count);
            var defs = objIds.Select(id => new { Name = "o" + id, Def = theme.Obj.ById(id), Shift = 0 })
                .Concat(roofVariants.Select(v => new { Name = RoofName((int)(v >> 16), (int)(v & 0xFFFF)), Def = theme.Roof.ById((int)(v >> 16)), Shift = (int)(v & 0xFFFF) }));
            foreach (var pair in defs)
            {
                check();
                ObjDef o = pair.Def;
                ow.Write(Fixed(pair.Name, 16));
                // 지붕: 기준 칸을 Shift칸 아래로 옮긴 만큼 그리는 위치를 위로 올린다 (그림 자리는 같고, (y, x) 순서상 집 벽보다 나중에 그려진다)
                ow.Write(o.TW); ow.Write(o.TH); ow.Write(o.W); ow.Write(o.H); ow.Write(o.OX); ow.Write(o.OY - pair.Shift * TH);
                WritePx(ow, ToV1Shadow(o));
                ow.Write(new byte[o.TW * o.TH]);   // 통행불가는 타일에 들어 있다
            }
            r.Objects = objIds.Count; r.Roofs = roofVariants.Count;
            ow.Flush();
            byte[] objData = oms.ToArray();

            // ── 4. 맵 ──
            var mapData = new List<KeyValuePair<string, byte[]>>();
            foreach (var m in maps)
            {
                check();
                var ms = new MemoryStream();
                var w = new BinaryWriter(ms);
                var recs = m.Objs.Where(o => (o.Roof ? roofIds : objIds).Contains(o.Id))
                                 .Select(o => new { O = o, Shift = o.Roof ? roofShift[o] : 0 })
                                 .OrderBy(x => x.O.Y + x.Shift).ThenBy(x => x.O.X).ToList();
                w.Write(Fixed("ATZMAP1", 16)); w.Write(Fixed("MAP", 16));
                w.Write(m.W); w.Write(m.H);
                w.Write(Fixed("HpTile.Til", 16)); w.Write(Fixed("HpObject.Obj", 16));   // 원래 1편 맵과 같게 (클라이언트는 서버가 보낸 이름으로 읽는다)
                w.Write(recs.Count);
                for (int i = 0; i < m.Cells.Length; i++)
                {
                    var pic = Pic(m, theme, i);
                    int idx = pic.Idx;
                    int wall = m.Attr(i) != 0 ? 1 : 0;
                    int nk;
                    if (pic.OKey != 0) { int seq = compSeq[pic.Id]; nk = compBase + seq / ChunkSize; idx = seq; }
                    else nk = r.KeyOf(pic.Key, wall, idx);
                    w.Write((byte)(nk & 0xFF)); w.Write((byte)wall); w.Write((byte)((nk >> 8) & 0xFF)); w.Write((byte)(idx % ChunkSize));
                }
                foreach (var x in recs)
                {
                    w.Write(x.O.X); w.Write(x.O.Y + x.Shift); w.Write(new byte[8]);
                    w.Write(Fixed(x.O.Roof ? RoofName(x.O.Id, x.Shift) : "o" + x.O.Id, 16));
                }
                w.Flush();
                mapData.Add(new KeyValuePair<string, byte[]>(m.FileName, ms.ToArray()));
                r.Maps.Add(m.FileName);
                if (m.W > 200 || m.H > 200) r.Warnings.Add(string.Format("{0}은(는) {1}×{2}로, 지금까지 본 1편 맵(최대 200×200)보다 큽니다. 1편 클라이언트에서 되는지 먼저 확인하세요.", m.FileName, m.W, m.H));
            }

            // ── 5. 다시 읽어 확인 (뷰어의 1편 읽기로) ──
            var check1 = new Theme(theme.Id, theme.Id, tilName, objName, null);
            check1.Til = TileSet.Load(tilData, tilName);
            check1.Obj = ObjSet.Load(objData, objName);
            check1.Version = 1;
            foreach (var kv in mapData)
            {
                check();
                var v1 = MapFile.FromBytes(kv.Value, kv.Key);
                var src = maps.First(x => x.FileName == kv.Key);
                var view = new MapView(v1, check1, true, true);
                r.MissingTiles += view.MissingTiles;
                r.MissingObjs += view.MissingObjs;
                for (int i = 0; i < v1.Cells.Length; i++)
                    if ((view.WallKind[i] != 0) != (src.Attr(i) != 0)) r.WallMismatch++;
            }
            r.TilBytes = tilData.Length; r.ObjBytes = objData.Length;

            // ── 6. 폴더에 쓴다 ──
            string client = Path.Combine(r.Folder, "클라이언트"), server = Path.Combine(r.Folder, "서버 LKDB");
            Directory.CreateDirectory(Path.Combine(client, "map"));
            Directory.CreateDirectory(Path.Combine(server, "map"));
            File.WriteAllBytes(Path.Combine(client, tilName), tilData);
            File.WriteAllBytes(Path.Combine(client, objName), objData);
            foreach (var kv in mapData)
            {
                File.WriteAllBytes(Path.Combine(client, "map", kv.Key), kv.Value);
                File.WriteAllBytes(Path.Combine(server, "map", kv.Key), kv.Value);
            }
            File.WriteAllText(Path.Combine(r.Folder, "적용방법.txt"), Guide(r, maps), new UTF8Encoding(true));
            return r;
        }

        // 지붕마다 아래로 옮길 칸 수: 지붕 그림과 겹치는 일반 오브젝트 중 가장 아래 기준 칸보다 한 칸 더 아래 (맵 아래 끝을 넘지 않게).
        // 1편은 (y, x) 순서로 그리므로 이렇게 하면 겹치는 벽·기둥보다 지붕이 나중에 그려진다.
        static Dictionary<MapObj, int> RoofShifts(MapFile m, Theme theme)
        {
            var result = new Dictionary<MapObj, int>();
            if (theme.Roof == null) return result;
            const int B = 8;   // 겹침 찾기용 격자 (칸 단위)
            var grid = new Dictionary<long, List<KeyValuePair<System.Drawing.Rectangle, int>>>();
            foreach (var o in m.Objs)
            {
                if (o.Roof) continue;
                var d = theme.Obj.ById(o.Id);
                if (d == null) continue;
                var rc = new System.Drawing.Rectangle(o.X * TW + d.OX, o.Y * TH + d.OY, d.W, d.H);
                for (int gy = Floor(rc.Top, TH * B); gy <= Floor(rc.Bottom - 1, TH * B); gy++)
                    for (int gx = Floor(rc.Left, TW * B); gx <= Floor(rc.Right - 1, TW * B); gx++)
                    {
                        long k = ((long)gy << 32) | (uint)gx;
                        List<KeyValuePair<System.Drawing.Rectangle, int>> l;
                        if (!grid.TryGetValue(k, out l)) grid[k] = l = new List<KeyValuePair<System.Drawing.Rectangle, int>>();
                        l.Add(new KeyValuePair<System.Drawing.Rectangle, int>(rc, o.Y));
                    }
            }
            foreach (var o in m.Objs)
            {
                if (!o.Roof) continue;
                var d = theme.Roof.ById(o.Id);
                if (d == null) continue;
                var rc = new System.Drawing.Rectangle(o.X * TW + d.OX, o.Y * TH + d.OY, d.W, d.H);
                int maxY = -1;
                for (int gy = Floor(rc.Top, TH * B); gy <= Floor(rc.Bottom - 1, TH * B); gy++)
                    for (int gx = Floor(rc.Left, TW * B); gx <= Floor(rc.Right - 1, TW * B); gx++)
                    {
                        List<KeyValuePair<System.Drawing.Rectangle, int>> l;
                        if (!grid.TryGetValue(((long)gy << 32) | (uint)gx, out l)) continue;
                        foreach (var kv in l) if (kv.Value > maxY && kv.Key.IntersectsWith(rc)) maxY = kv.Value;
                    }
                int shift = maxY >= o.Y ? maxY - o.Y + 1 : 0;
                result[o] = Math.Max(0, Math.Min(shift, m.H - 1 - o.Y));
            }
            return result;
        }

        static int Floor(int a, int b) { return a >= 0 ? a / b : -((-a + b - 1) / b); }

        static string RoofName(int id, int shift) { return "r" + id + "_" + shift; }

        // 서버 MapType에 쓸 이름 (영문·숫자만, 첫 글자 대문자)
        static string TypeName(string id)
        {
            var s = new string(id.Where(ch => (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')).ToArray());
            if (s.Length == 0 || char.IsDigit(s[0])) s = "T" + s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        static string Guide(ExportResult r, List<MapFile> maps)
        {
            var sb = new StringBuilder();
            sb.AppendLine("이 폴더는 마지막왕국 맵 뷰어가 만든 1편 형식 맵 세트입니다.");
            sb.AppendLine("타일셋: " + r.TilFile + " / " + r.ObjFile + ",  맵 " + r.Maps.Count + "개");
            sb.AppendLine();
            sb.AppendLine("■ 1. 클라이언트");
            sb.AppendLine("  '클라이언트' 폴더 안의 내용을 1편 클라이언트 폴더에 그대로 복사합니다.");
            sb.AppendLine("    " + r.TilFile + ", " + r.ObjFile + "  → 클라이언트 최상위 폴더 (LkTil.Til이 있는 곳)");
            sb.AppendLine("    map\\*.map              → 클라이언트 map 폴더");
            sb.AppendLine("  ※ 기존 파일과 이름이 겹치지 않는지 먼저 확인하세요.");
            sb.AppendLine();
            sb.AppendLine("■ 2. 서버 파일");
            sb.AppendLine("  '서버 LKDB\\map' 안의 맵을 서버 PC의 바탕화면\\LKDB\\map 에 복사합니다. (타일·오브젝트 파일은 서버에 필요 없습니다)");
            sb.AppendLine();
            sb.AppendLine("■ 3. 서버 코드 (model/World/Map2.cs, model/Packets.cs)");
            sb.AppendLine("  (1) Map2.cs  enum MapType 에 추가:");
            sb.AppendLine("        public enum MapType { LK, VV, PS, Weak, Bone, " + r.TypeName + " };");
            sb.AppendLine("  (2) Packets.cs  LoadTile 생성자에 추가 (클라이언트가 이 이름의 파일을 읽는다):");
            sb.AppendLine("        else if (Type == Map.MapType." + r.TypeName + ")");
            sb.AppendLine("            str = \"" + r.TilFile + "," + r.ObjFile + "\";");
            sb.AppendLine("  (3) Map2.cs  Mapsizes1 에 추가:");
            foreach (var m in maps) sb.AppendLine("        {\"" + m.FileName + "\", MapType." + r.TypeName + " },");
            sb.AppendLine("  (4) Map2.cs  MapInit1 의 벽 판정 if 사슬에 추가 (셀 바이트[1]이 1이면 벽):");
            sb.AppendLine("        else if (Mapsizes1[mapn] == MapType." + r.TypeName + ")");
            sb.AppendLine("        {");
            sb.AppendLine("            if (byteTile[1] == 1)");
            sb.AppendLine("                tempp.IsWall = true;");
            sb.AppendLine("        }");
            sb.AppendLine("      오브젝트로 막히는 칸은 없습니다 (2편 칸별 통행 속성을 모두 타일에 담았습니다).");
            sb.AppendLine();
            sb.AppendLine("■ 4. DB mapmaster (IDX·맵 이름·Fog·Sound·LimitLevel·isPK 등은 운영에 맞게 바꾸세요)");
            sb.AppendLine("  컬럼 순서: IDX, VilgNum, MAPNAME, FILENAME, Fog, Sound, LimitLevel, isPK, isOpen, WorldTime, isLegend, DC_YN");
            foreach (var m in maps)
                sb.AppendLine("  INSERT INTO `mapmaster` VALUES ('새IDX', '-1', '" + Path.GetFileNameWithoutExtension(m.FileName) + "', '" + m.FileName + "', '0', '1001', '0', '0', 'TRUE', 'TRUE', 'FALSE', 'FALSE');");
            sb.AppendLine();
            sb.AppendLine("■ 1편 클라이언트로 확인된 것 (2026-12-10, 불타는 대지)");
            sb.AppendLine("  · 서버가 보낸 새 타일셋 파일 이름을 받아 읽는다");
            sb.AppendLine("  · 타일 그룹은 25장(5×5)까지만 제대로 그린다 → 그룹을 25장 단위로 나눠 내보낸다");
            sb.AppendLine();
            sb.AppendLine("■ 아직 확인되지 않은 것");
            sb.AppendLine("  · 그룹 키의 두 번째 바이트(벽 표시)를 1편 클라이언트가 문제없이 다루는지 (원래 1편 맵은 항상 0)");
            sb.AppendLine("  · 200×200보다 큰 맵, 그룹·오브젝트 수가 많은 타일셋을 감당하는지");
            sb.AppendLine("  · 애니메이션 오브젝트는 첫 프레임만 들어갔습니다");
            sb.AppendLine("  · 지붕은 일반 오브젝트로 들어갔고, 집 벽보다 나중에 그려지도록 기준 칸을 아래로 옮겼습니다 (1편이 (y, x) 순서로 그린다는 가정)");
            foreach (var w in r.Warnings) sb.AppendLine("  · " + w);
            return sb.ToString();
        }

        static void WritePx(BinaryWriter w, ushort[] px)
        {
            var b = new byte[px.Length * 2];
            Buffer.BlockCopy(px, 0, b, 0, b.Length);
            w.Write(b);
        }

        static byte[] Fixed(string s, int len)
        {
            var b = new byte[len];
            var e = Bin.Kor.GetBytes(s);
            Buffer.BlockCopy(e, 0, b, 0, Math.Min(len, e.Length));
            return b;
        }
    }
}
