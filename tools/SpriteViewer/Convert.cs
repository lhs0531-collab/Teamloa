// 포에버(·2편) 스프라이트를 1편 클라이언트용으로 바꾼다.
//
//  그림(프레임)은 그대로 두고, 동작 표를 1편이 아는 동작 이름으로 다시 만들어 새 번호의 .atd로 낸다.
//  1편 클라이언트는 표를 서버가 보내는 번호로 고르므로, 서버가 그 몬스터에 새 번호를 보내면 된다.
//
//  1편 동작 ← 포에버 동작
//    MOVE   ← MOVE (없으면 RUN)
//    TURN   ← TURN (없으면 MOVE의 첫 장)
//    HIT    ← HIT (없으면 HIT1·HIT2·Bow·MAGIC)          공격
//    MAGIC  ← MAGIC·Magic1·MAGIC2 (없으면 STRUCTED, 그것도 없으면 HIT)   1편 64프레임 몬스터는 방향마다 1장
//    MOTION ← TURN DR_0의 첫 장 (1편 1.atd와 같은 꼴)
//    TURNING ← TURNNING (1편 5.atd에 있는 이름)
//    포에버의 RUN·STRUCTED·DIE·STATE 등은 1편이 모르는 이름이라 넣지 않는다.
//  프레임 시간: × 10 (1편 1.atd 100 = 포에버 1.sdb 10)
//  죽음: 1편은 죽으면 바로 사라진다 (시체 없음). 그래서 포에버 DIE는 버린다.
//  그림: 프레임은 그대로 두고 그림자 색만 1편 방식으로 바꾼다 (SpriteBytes).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKSpriteViewer
{
    class ConvertResult
    {
        public string Sprite, SourceTable, AtdFile, Mapping;
        public int AtdNo, Frames;
    }

    static class Lk1Converter
    {
        // 결과 폴더: 실행 파일 폴더\out\yyyy-MM-dd
        public static string OutDir
        {
            get { return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "out"), DateTime.Now.ToString("yyyy-MM-dd")); }
        }

        public static ActionTable MakeTable(ActionTable src, int atdNo, out string mapping)
        {
            var t = new ActionTable { Name = atdNo + ".atd" };
            var map = new List<string>();
            Func<string[], string> pick = names => names.FirstOrDefault(src.Has);

            string move = pick(new[] { "MOVE", "RUN" });
            string turn = pick(new[] { "TURN" });
            string hit = pick(new[] { "HIT", "HIT1", "HIT2", "Bow", "MAGIC", "Magic1" });
            string magic = pick(new[] { "MAGIC", "Magic1", "MAGIC2", "STRUCTED", "HIT", "HIT1" });
            string turning = pick(new[] { "TURNNING", "TURNING" });
            if (move == null) throw new InvalidDataException(src.Name + ": 걷기(MOVE·RUN) 동작이 없습니다");

            Copy(src, t, move, "MOVE", false); map.Add("MOVE←" + move);
            if (turn != null) { Copy(src, t, turn, "TURN", false); map.Add("TURN←" + turn); }
            else { Copy(src, t, move, "TURN", true); map.Add("TURN←" + move + " 첫 장"); }
            if (hit != null) { Copy(src, t, hit, "HIT", false); map.Add("HIT←" + hit); }
            if (magic != null) { Copy(src, t, magic, "MAGIC", false); map.Add("MAGIC←" + magic); }
            var first = t.Rows.First(r => r.Action == "TURN");
            var motion = new ActionRow { Action = "MOTION", Dir = "DR_0", Time = 500 };
            motion.Steps.Add(new[] { first.Steps[0][0], 0, 0 });
            t.Rows.Add(motion);
            if (turning != null) { Copy(src, t, turning, "TURNING", false); map.Add("TURNING←" + turning); }
            mapping = string.Join(", ", map);
            return t;
        }

        static void Copy(ActionTable src, ActionTable dst, string from, string to, bool firstOnly)
        {
            for (int d = 0; d < 8; d++)
            {
                var r = src.Find(from, d);
                if (r == null || r.Steps.Count == 0) continue;
                var n = new ActionRow { Action = to, Dir = "DR_" + d, Time = r.Time * 10 };
                if (firstOnly) n.Steps.Add(new[] { r.Steps[0][0], 0, 0 });
                else foreach (var s in r.Steps.Take(6)) n.Steps.Add((int[])s.Clone());
                dst.Rows.Add(n);
            }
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

        // 여러 개를 한 번에: 만들어질 1편 표의 내용이 같으면 atd 번호 하나를 같이 쓴다 (클라이언트는 100번까지만 읽음).
        // 포에버 표 이름이 달라도 내용이 같을 수 있다 (예: m162·m163)
        public static List<ConvertResult> RunMany(IEnumerable<string> files, ActionTables tables, int startNo, List<string> errors)
        {
            var results = new List<ConvertResult>();
            var byContent = new Dictionary<string, int>();
            int next = startNo;
            foreach (var f in files)
            {
                try
                {
                    var t = tables.For(f);
                    if (t == null) throw new InvalidDataException(tables.Forever ? "포에버 ClKings.ofs에 이 스프라이트의 동작 표가 없습니다" : "포에버 동작 표(ClKings.ofs)를 찾지 못했습니다. 포에버 클라이언트 폴더를 여세요");
                    int no;
                    string ignore, key = Convert.ToBase64String(MakeTable(t, 0, out ignore).ToLk1());
                    bool fresh = !byContent.TryGetValue(key, out no);
                    if (fresh) no = next;
                    results.Add(Run(AtzFile.Load(f), t, no));
                    if (fresh) { byContent[key] = no; next++; }
                }
                catch (Exception e) { errors.Add(Path.GetFileName(f) + ": " + e.Message); }
            }
            if (results.Count > 0) AppendGuide(results);
            return results;
        }

        public static ConvertResult Run(AtzFile a, ActionTable src, int atdNo)
        {
            if (atdNo < 7 || atdNo > 100) throw new ArgumentException("atd 번호는 7~100이어야 합니다 (0~6은 1편 기본 표, 클라이언트는 100번까지 읽음)");
            if (src.MaxFrame >= a.Frames.Count) throw new InvalidDataException(string.Format("{0}: 동작 표가 프레임 {1}번을 쓰는데 그림은 {2}장뿐입니다", Path.GetFileName(a.Path), src.MaxFrame, a.Frames.Count));
            var sprite = SpriteBytes(a);
            string mapping;
            var table = MakeTable(src, atdNo, out mapping);
            if (Shadows > 0) mapping += ", 그림자 파랑→1편 색 " + Shadows + (a.Wide ? "픽셀" : "칸");

            string client = Path.Combine(OutDir, "클라이언트"), spriteDir = Path.Combine(client, "sprite");
            Directory.CreateDirectory(spriteDir);
            string spriteName = Path.GetFileName(a.Path);
            File.WriteAllBytes(Path.Combine(spriteDir, spriteName), sprite);
            File.WriteAllBytes(Path.Combine(client, atdNo + ".atd"), table.ToLk1());

            // 다시 읽어 확인
            var back = ActionTable.LoadLk1(Path.Combine(client, atdNo + ".atd"));
            if (back.Rows.Count != table.Rows.Count) throw new InvalidDataException("만든 atd를 다시 읽었더니 줄 수가 다릅니다");
            var check = AtzFile.Load(Path.Combine(spriteDir, spriteName));
            if (back.MaxFrame >= check.Frames.Count) throw new InvalidDataException("만든 atd가 없는 프레임을 가리킵니다");

            return new ConvertResult { Sprite = spriteName, SourceTable = src.Name, AtdNo = atdNo, AtdFile = atdNo + ".atd", Frames = check.Frames.Count, Mapping = mapping };
        }

        // 적용방법.txt에 이번 결과를 덧붙인다
        public static void AppendGuide(List<ConvertResult> results)
        {
            string path = Path.Combine(OutDir, "적용방법.txt");
            var sb = new StringBuilder();
            if (!File.Exists(path))
            {
                sb.AppendLine("마지막왕국 스프라이트 뷰어가 만든 1편용 스프라이트입니다.");
                sb.AppendLine();
                sb.AppendLine("■ 클라이언트: '클라이언트' 폴더 안의 내용을 1편 클라이언트 폴더에 그대로 복사합니다.");
                sb.AppendLine("    N.atd          → 클라이언트 최상위 폴더 (0.atd가 있는 곳)");
                sb.AppendLine("    sprite\\*.atz   → 클라이언트 sprite 폴더 (같은 이름이 있으면 먼저 확인하세요)");
                sb.AppendLine();
                sb.AppendLine("■ 서버: 몬스터를 보낼 때 'sprite frame type' 바이트에 atd 번호를 보내야 합니다.");
                sb.AppendLine("    model/Packets.cs 의 CreateMonster와 두 번째 몬스터 생성 코드(지금: 번호 200 이상이면 2, 아니면 1)에서");
                sb.AppendLine("    아래 목록의 몬스터 번호는 목록의 atd 번호를 보내도록 바꿉니다. 예:");
                sb.AppendLine("        static readonly Dictionary<int, byte> AtdOverride = new Dictionary<int, byte> { { 133, 10 }, ... };");
                sb.AppendLine("        byte frameType; if (!AtdOverride.TryGetValue(item.m_MonsterID, out frameType)) frameType = (byte)(item.m_MonsterID >= 200 ? 2 : 1);");
                sb.AppendLine("    몬스터 번호는 스프라이트 파일 이름의 숫자입니다 (m133.atz → 133). 1편에는 M100~M199가 비어 있습니다.");
                sb.AppendLine();
                sb.AppendLine("■ 확인되지 않은 것");
                sb.AppendLine("  · 포에버 걷기는 6장, 1편은 4장. 표가 장수를 정하므로 되리라 보지만 실제로 확인이 필요합니다");
                sb.AppendLine("  · 죽는 동작(DIE)은 넣지 않았습니다 (1편은 죽으면 바로 사라짐)");
                sb.AppendLine();
                sb.AppendLine("■ 변환 목록 (스프라이트 / 원래 표 / 1편 atd / 프레임 수 / 동작 대응)");
            }
            sb.AppendLine(DateTime.Now.ToString("HH:mm"));
            foreach (var r in results)
                sb.AppendLine(string.Format("  {0}  {1}  → {2}  프레임 {3}  {4}", r.Sprite, r.SourceTable, r.AtdFile, r.Frames, r.Mapping));
            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
