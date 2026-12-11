// 포에버(·2편) 몬스터 스프라이트를 1편 클라이언트용으로 바꾼다.
//
//  새 동작 표(.atd)를 만들지 않는다. 1편 기본 표 1.atd·2.atd가 기대하는 순서대로 atz 안의 프레임을 다시 늘어놓는다.
//  서버는 지금 몬스터 번호 200 미만이면 1, 200 이상이면 2를 보내므로 (model/Packets.cs CreateMonster)
//  배치에 맞는 번호에 두기만 하면 서버·클라이언트 표를 고칠 필요가 없다. 1편은 M100~M199가 비어 있다.
//
//  1.atd 배치 (56장, 방향 d = 0~7)                     2.atd 배치 (80장)
//    3d      서 있기 (TURN·MOTION)                       10d       서 있기 (TURN)
//    3d+1·+2 걷기 두 장 (MOVE: +1, 0, +2, 0 순서로 재생)   10d+1~+4  걷기 네 장 (MOVE: +1~+4, 0)
//    24+3d~  공격 세 장 (HIT)                              10d+5~+9  공격 다섯 장 (HIT, MAGIC도 같은 그림)
//    48+d    마법 한 장 (MAGIC)
//
//  포에버 동작 → 1편 동작
//    서 있기 ← TURN 첫 장 (없으면 MOVE 첫 장)
//    걷기    ← MOVE (없으면 RUN). 포에버 걷기 6장에서 고르게 골라낸다 (1.atd: 반 바퀴 떨어진 두 장)
//    공격    ← HIT (없으면 HIT1·HIT2·Bow·MAGIC). 처음·끝을 포함해 고르게
//    마법    ← MAGIC·Magic1·MAGIC2 (없으면 STRUCTED, 그것도 없으면 공격). 가운데 한 장
//    DIE·RUN·STATE·TURNING 등은 1편 기본 표에 자리가 없어 버린다 (1편은 죽으면 바로 사라짐).
//  프레임 시간·이동 거리는 1편 표의 것을 쓴다 (몬스터마다 달랐던 빠르기는 사라진다).
//  그림: 프레임 자체(크기·기준점·픽셀)는 그대로, 그림자 색만 1편 방식으로 바꾼다 (SpriteBytes).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKSpriteViewer
{
    class ConvertResult
    {
        public string Sprite, SourceTable, Layout, Mapping;
        public int Frames, SourceFrames;
    }

    static class Lk1Converter
    {
        // 결과 폴더: 실행 파일 폴더\out\yyyy-MM-dd
        public static string OutDir
        {
            get { return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "out"), DateTime.Now.ToString("yyyy-MM-dd")); }
        }

        // 공격 동작에서 쓸 구간 (포에버 표 이름 → 몇 번째 장부터 몇 번째 장까지, 0부터). 없으면 전체.
        //   m139: HIT 7장 = 준비, 들어올림 2, 내려침 2, 원위치 2 → 들어올림~내려침만 (DR_3 기준 86~89)
        //   m140: HIT 9장 = 준비 2, 불 붙여 들어올림 3, 불 휘두름 2, 불 꺼진 원위치 2 → 불 붙은 구간만 (DR_1 기준 307~311)
        static readonly Dictionary<string, int[]> HitRange = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "m139.sdb", new[] { 1, 4 } },
            { "m140.sdb", new[] { 2, 6 } },
        };

        // 서 있기 그림을 TURN 대신 걷기 첫 장으로 쓸 표.
        //   m140: 포에버 TURN이 걷기와 방향이 한 칸 어긋나 있다 (TURN DR_0 = 걷기 DR_1 쪽). 1편은 걸음 사이에 서 있기를 끼우므로 뒤뚱거린다
        static readonly HashSet<string> StandFromMove = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "m140.sdb" };

        // 1 = 1.atd 배치 (몬스터 번호 200 미만), 2 = 2.atd 배치 (200 이상)
        public static int FrameCount(int layout) { return layout == 2 ? 80 : 56; }

        // 새 atz의 프레임 i에 들어갈 원본 프레임 번호
        public static int[] MakeOrder(ActionTable src, int layout, out string mapping)
        {
            if (layout != 1 && layout != 2) throw new ArgumentException("배치는 1(1.atd) 또는 2(2.atd)입니다");
            Func<string[], string> pick = names => names.FirstOrDefault(src.Has);
            string move = pick(new[] { "MOVE", "RUN" });
            string turn = StandFromMove.Contains(src.Name) ? null : pick(new[] { "TURN" });
            string hit = pick(new[] { "HIT", "HIT1", "HIT2", "Bow", "MAGIC", "Magic1" });
            string magic = pick(new[] { "MAGIC", "Magic1", "MAGIC2", "STRUCTED", "HIT", "HIT1" });
            if (move == null) throw new InvalidDataException(src.Name + ": 걷기(MOVE·RUN) 동작이 없습니다");

            var map = new List<string> { "서 있기←" + (turn ?? move + " 첫 장"), "걷기←" + move };
            int[] range;
            if (hit == null || !HitRange.TryGetValue(src.Name, out range)) range = null;
            map.Add("공격←" + (hit ?? "서 있기") + (range != null ? " " + (range[0] + 1) + "~" + (range[1] + 1) + "번째 장" : ""));
            if (layout == 1) map.Add("마법←" + (magic ?? "서 있기"));

            var order = new int[FrameCount(layout)];
            for (int d = 0; d < 8; d++)
            {
                var mv = Steps(src, move, d);
                var tn = turn != null ? Steps(src, turn, d) : null;
                int stand = tn != null && tn.Count > 0 ? tn[0] : mv[0];
                var ht = hit != null ? Steps(src, hit, d) : null;
                if (ht != null && range != null) ht = ht.Skip(range[0]).Take(range[1] - range[0] + 1).ToList();
                if (ht == null || ht.Count == 0) ht = new List<int> { stand };

                if (layout == 1)
                {
                    var mg = magic != null ? Steps(src, magic, d) : null;
                    if (mg == null || mg.Count == 0) mg = new List<int> { stand };
                    order[3 * d] = stand;
                    order[3 * d + 1] = mv[mv.Count / 4];          // 6장이면 1번, 4번 (반 바퀴 차이)
                    order[3 * d + 2] = mv[mv.Count * 3 / 4];
                    for (int k = 0; k < 3; k++) order[24 + 3 * d + k] = Spread(ht, k, 3);
                    order[48 + d] = mg[mg.Count / 2];
                }
                else
                {
                    order[10 * d] = stand;
                    for (int k = 0; k < 4; k++) order[10 * d + 1 + k] = mv[mv.Count * k / 4];   // 6장이면 0, 1, 3, 4
                    for (int k = 0; k < 5; k++) order[10 * d + 5 + k] = Spread(ht, k, 5);
                }
            }
            mapping = string.Join(", ", map);
            return order;
        }

        // 그 동작·방향의 프레임 번호들 (방향이 없으면 Find가 다른 방향을 준다)
        static List<int> Steps(ActionTable t, string action, int dir)
        {
            var r = t.Find(action, dir);
            return r == null ? new List<int>() : r.Steps.Select(s => s[0]).ToList();
        }

        // n장 중 처음과 끝을 포함해 고르게 count장을 고를 때 k번째
        static int Spread(List<int> s, int k, int count)
        {
            if (s.Count == 1) return s[0];
            return s[(int)Math.Round(k * (s.Count - 1) / (double)(count - 1))];
        }

        // 원본 그대로. 같은 내용이 두 번 들어 있는 파일은 앞 절반만
        //  그림자 색만 1편 방식으로 바꾼다: 포에버는 파랑 (0,0,255) / 16비트 0x001F, 1편은 (8,8,8) / 0x0421
        //  (같은 몬스터 m009를 1편·포에버에서 비교하면 그림자가 모두 팔레트 1번 (8,8,8). 1편 클라이언트는 파랑을 그대로 그린다)
        public static int Shadows;   // 마지막 변환에서 바꾼 그림자 색 수 (팔레트 칸 또는 16비트 픽셀)
        static byte[] SpriteBytes(AtzFile a)
        {
            var raw = File.ReadAllBytes(a.Path);
            if (a.Doubled) Array.Resize(ref raw, a.Length);
            Shadows = 0;
            if (!a.Wide)
            {
                for (int i = 0; i < 256; i++)
                {
                    int p = 12 + i * 4;
                    if (raw[p] == 0 && raw[p + 1] == 0 && raw[p + 2] == 255) { raw[p] = raw[p + 1] = raw[p + 2] = 8; Shadows++; }
                }
            }
            else
            {
                foreach (var f in a.Frames)
                    for (int k = 0; k < f.W * f.H; k++)
                    {
                        int o = f.Offset + k * 2, v = raw[o] | (raw[o + 1] << 8);
                        if (v == 0x0421) { raw[o] = 0x20; }                                // 원래 0x0421은 그림자가 되지 않게 0x0420
                        else if (v == 0x001F) { raw[o] = 0x21; raw[o + 1] = 0x04; Shadows++; }
                    }
            }
            return raw;
        }

        // 머리글(0x40C바이트, 프레임 수만 바꿈) 뒤에 order 순서대로 프레임 기록(20바이트 머리 + 픽셀)을 붙인다
        static byte[] Repack(AtzFile a, byte[] raw, int[] order)
        {
            int bpp = a.Wide ? 2 : 1;
            var ms = new MemoryStream();
            var head = new byte[0x40C];
            Buffer.BlockCopy(raw, 0, head, 0, 0x40C);
            Buffer.BlockCopy(BitConverter.GetBytes(order.Length), 0, head, 4, 4);
            ms.Write(head, 0, head.Length);
            foreach (int i in order)
            {
                var f = a.Frames[i];
                ms.Write(raw, f.Offset - 20, 20 + f.W * f.H * bpp);
            }
            return ms.ToArray();
        }

        public static List<ConvertResult> RunMany(IEnumerable<string> files, ActionTables tables, int layout, List<string> errors)
        {
            var results = new List<ConvertResult>();
            foreach (var f in files)
            {
                try
                {
                    var t = tables.For(f);
                    if (t == null) throw new InvalidDataException(tables.Forever ? "포에버 ClKings.ofs에 이 스프라이트의 동작 표가 없습니다" : "포에버 동작 표(ClKings.ofs)를 찾지 못했습니다. 포에버 클라이언트 폴더를 여세요");
                    results.Add(Run(AtzFile.Load(f), t, layout));
                }
                catch (Exception e) { errors.Add(Path.GetFileName(f) + ": " + e.Message); }
            }
            if (results.Count > 0) AppendGuide(results);
            return results;
        }

        public static ConvertResult Run(AtzFile a, ActionTable src, int layout)
        {
            if (src.MaxFrame >= a.Frames.Count) throw new InvalidDataException(string.Format("{0}: 동작 표가 프레임 {1}번을 쓰는데 그림은 {2}장뿐입니다", Path.GetFileName(a.Path), src.MaxFrame, a.Frames.Count));
            string mapping;
            var order = MakeOrder(src, layout, out mapping);
            var sprite = Repack(a, SpriteBytes(a), order);
            if (Shadows > 0) mapping += ", 그림자 파랑→1편 색 " + Shadows + (a.Wide ? "픽셀" : "칸");

            string spriteDir = Path.Combine(Path.Combine(OutDir, "클라이언트"), "sprite");
            Directory.CreateDirectory(spriteDir);
            string spriteName = Path.GetFileName(a.Path), outPath = Path.Combine(spriteDir, spriteName);
            File.WriteAllBytes(outPath, sprite);

            // 다시 읽어 확인
            var check = AtzFile.Load(outPath);
            if (check.Frames.Count != order.Length) throw new InvalidDataException("만든 atz를 다시 읽었더니 프레임 수가 다릅니다");
            for (int i = 0; i < order.Length; i++)
            {
                var x = check.Frames[i]; var y = a.Frames[order[i]];
                if (x.W != y.W || x.H != y.H || x.OX != y.OX || x.OY != y.OY) throw new InvalidDataException("만든 atz의 프레임 " + i + "이 원본과 다릅니다");
            }

            return new ConvertResult { Sprite = spriteName, SourceTable = src.Name, Layout = layout + ".atd", Frames = check.Frames.Count, SourceFrames = a.Frames.Count, Mapping = mapping };
        }

        // 적용방법.txt에 이번 결과를 덧붙인다
        public static void AppendGuide(List<ConvertResult> results)
        {
            string path = Path.Combine(OutDir, "적용방법.txt");
            var sb = new StringBuilder();
            if (!File.Exists(path))
            {
                sb.AppendLine("마지막왕국 스프라이트 뷰어가 만든 1편용 몬스터 스프라이트입니다.");
                sb.AppendLine("프레임을 1편 기본 동작 표(1.atd·2.atd) 순서로 다시 늘어놓았으므로 새 .atd 파일도, 서버 수정도 필요 없습니다.");
                sb.AppendLine();
                sb.AppendLine("■ 클라이언트: '클라이언트\\sprite' 안의 .atz를 1편 클라이언트 sprite 폴더에 복사합니다 (같은 이름이 있으면 먼저 확인하세요).");
                sb.AppendLine();
                sb.AppendLine("■ 몬스터 번호: 서버는 번호 200 미만이면 1.atd, 200 이상이면 2.atd를 쓰게 합니다.");
                sb.AppendLine("    1.atd 배치로 만든 것 → 번호 200 미만 (1편은 M100~M199가 비어 있음)");
                sb.AppendLine("    2.atd 배치로 만든 것 → 번호 200 이상");
                sb.AppendLine("    파일 이름의 숫자가 몬스터 번호입니다 (m133.atz → 133). 번호를 바꾸려면 파일 이름도 같이 바꿉니다.");
                sb.AppendLine();
                sb.AppendLine("■ 1편 표에 맞추느라 달라진 것");
                sb.AppendLine("  · 1.atd: 걷기 2장(+서 있기), 공격 3장, 마법 1장 / 2.atd: 걷기 4장(+서 있기), 공격 5장, 마법은 공격과 같은 그림");
                sb.AppendLine("  · 프레임 시간은 1편 표의 것 (몬스터마다 달랐던 빠르기는 사라짐)");
                sb.AppendLine("  · 죽는 동작(DIE) 등 1편 표에 없는 동작은 빠짐 (1편은 죽으면 바로 사라짐)");
                sb.AppendLine();
                sb.AppendLine("■ 변환 목록 (스프라이트 / 원래 표 / 배치 / 프레임 수 원본→새 / 동작 대응)");
            }
            sb.AppendLine(DateTime.Now.ToString("HH:mm"));
            foreach (var r in results)
                sb.AppendLine(string.Format("  {0}  {1}  → {2}  프레임 {3}→{4}  {5}", r.Sprite, r.SourceTable, r.Layout, r.SourceFrames, r.Frames, r.Mapping));
            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
