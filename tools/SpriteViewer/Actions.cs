// 스프라이트 동작 표 (어느 동작·방향에 어느 프레임을 몇 장, 얼마 동안, 얼마나 옮겨 그리는지)
//
//  1편: 클라이언트 폴더의 0.atd ~ 100.atd. 클라이언트가 시작할 때 모두 읽고, 서버가 몬스터·캐릭터마다 보내는
//       "sprite frame type" 바이트(서버 Packets.cs CreateMonster: 지금은 몬스터 번호 200 이상이면 2, 아니면 1)로 고른다.
//       형식: 255바이트 고정 기록 [길이 1바이트][CSV 한 줄][나머지 0]을 바이트마다 위아래 4비트를 바꿔 저장 (첫 기록은 머리글).
//       클라이언트는 동작을 이름으로 찾는다: MOVE MOVE1 MOVE2 TURN TURN1 TURN2 TURNING HIT MAGIC MOTION, 방향 DR_0~DR_7
//       (1편 Client.exe 0x4764CC: "%d.atd"를 0~100까지 읽음, 0x47660C: 외형 정보의 바이트로 표를 고름)
//  포에버: ClKings.ofs 안의 *.sdb (같은 CSV). AtdTable.sdb가 스프라이트 파일 → 표 파일을 정한다.
//       ClKings.ofs = "OFS0" 0 파일수, 파일마다 [이름 길이 1 + 이름 64][크기 4][블록 수 4] 뒤에
//       16KB 블록마다 [압축 길이 4][LZRW1KH 압축 데이터] (포에버 OzClient.dll 0x40C8A8 저장 함수를 읽어 확인)
//  CSV: 번호,동작,방향,장수,프레임시간,(프레임,dx,dy)×6.  1편 프레임시간 = 포에버 × 10 (1.atd와 1.sdb가 이것만 다르다)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LKSpriteViewer
{
    class ActionRow
    {
        public string Action, Dir;
        public int Time;
        public readonly List<int[]> Steps = new List<int[]>();   // { 프레임, dx, dy }
        public int DirIndex { get { int d; return Dir != null && Dir.StartsWith("DR_") && int.TryParse(Dir.Substring(3), out d) ? d : 0; } }
    }

    class ActionTable
    {
        public const string Header = "Name,Action,Direction,Frame,FrameTime,AF,Apx,Apy,BF,Bpx,Bpy,CF,Cpx,Cpy,DF,Dpx,Dpy,EF,Epx,Epy,FF,Fpx,Fpy,";
        static readonly Encoding Kor = Encoding.GetEncoding(949);

        public string Name;
        public readonly List<ActionRow> Rows = new List<ActionRow>();

        public IEnumerable<string> Actions { get { return Rows.Select(r => r.Action).Distinct(); } }
        public ActionRow Find(string action, int dir) { return Rows.FirstOrDefault(r => r.Action == action && r.DirIndex == dir) ?? Rows.FirstOrDefault(r => r.Action == action); }
        public bool Has(string action) { return Rows.Any(r => r.Action == action); }
        public int MaxFrame { get { return Rows.SelectMany(r => r.Steps).Select(s => s[0]).DefaultIfEmpty(-1).Max(); } }

        public static ActionTable Parse(string name, IEnumerable<string> lines)
        {
            var t = new ActionTable { Name = name };
            foreach (var line in lines)
            {
                var f = line.Split(',');
                int n, time, idx;
                if (f.Length < 5 || !int.TryParse(f[0].Trim(), out idx) || !int.TryParse(f[3], out n)) continue;
                int.TryParse(f[4], out time);
                var r = new ActionRow { Action = f[1].Trim(), Dir = f[2].Trim(), Time = time };
                for (int k = 0; k < n && 7 + k * 3 < f.Length; k++)
                {
                    int fr, dx, dy;
                    if (!int.TryParse(f[5 + k * 3], out fr)) break;
                    int.TryParse(f[6 + k * 3], out dx); int.TryParse(f[7 + k * 3], out dy);
                    r.Steps.Add(new[] { fr, dx, dy });
                }
                t.Rows.Add(r);
            }
            return t;
        }

        public static ActionTable LoadLk1(string path)
        {
            var d = File.ReadAllBytes(path);
            var lines = new List<string>();
            for (int i = 0; i + 255 <= d.Length; i += 255)
            {
                var rec = new byte[255];
                for (int k = 0; k < 255; k++) rec[k] = Swap(d[i + k]);
                lines.Add(Kor.GetString(rec, 1, Math.Min((int)rec[0], 254)));
            }
            return Parse(Path.GetFileName(path), lines);
        }

        // 1편 .atd 바이트
        public byte[] ToLk1()
        {
            var lines = new List<string> { Header };
            int no = 1;
            foreach (var r in Rows)
            {
                var sb = new StringBuilder();
                sb.Append(no++).Append(',').Append(r.Action).Append(',').Append(r.Dir).Append(',').Append(r.Steps.Count).Append(',').Append(r.Time).Append(',');
                for (int k = 0; k < 6; k++)
                {
                    if (k < r.Steps.Count) sb.Append(r.Steps[k][0]).Append(',').Append(r.Steps[k][1]).Append(',').Append(r.Steps[k][2]).Append(',');
                    else sb.Append(",,,");
                }
                lines.Add(sb.ToString());
            }
            var ms = new MemoryStream();
            foreach (var l in lines)
            {
                var b = Kor.GetBytes(l);
                if (b.Length > 254) throw new InvalidDataException("동작 표 한 줄이 너무 깁니다: " + l);
                var rec = new byte[255];
                rec[0] = (byte)b.Length;
                Buffer.BlockCopy(b, 0, rec, 1, b.Length);
                for (int k = 0; k < 255; k++) rec[k] = Swap(rec[k]);
                ms.Write(rec, 0, 255);
            }
            return ms.ToArray();
        }

        static byte Swap(byte b) { return (byte)((b << 4) | (b >> 4)); }

        public string Summary()
        {
            var sb = new StringBuilder();
            foreach (var a in Actions)
            {
                var rows = Rows.Where(r => r.Action == a).ToList();
                var fr = rows.SelectMany(r => r.Steps).Select(s => s[0]).ToList();
                sb.AppendFormat("{0} {1}방향×{2}장 (프레임 {3}~{4})  ", a, rows.Count, rows.Max(r => r.Steps.Count),
                    fr.Count > 0 ? fr.Min() : 0, fr.Count > 0 ? fr.Max() : 0);
            }
            return sb.ToString().TrimEnd();
        }
    }

    // 포에버 ClKings.ofs
    static class Ofs
    {
        public static Dictionary<string, byte[]> Load(string path)
        {
            var d = File.ReadAllBytes(path);
            if (d.Length < 12 || d[0] != 'O' || d[1] != 'F' || d[2] != 'S' || d[3] != '0') throw new InvalidDataException("OFS0 파일이 아닙니다");
            int n = BitConverter.ToInt32(d, 8), p = 12;
            var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < n; i++)
            {
                string name = Encoding.GetEncoding(949).GetString(d, p + 1, Math.Min((int)d[p], 64));
                int size = BitConverter.ToInt32(d, p + 0x41), blocks = BitConverter.ToInt32(d, p + 0x45);
                p += 0x49;
                var data = new MemoryStream();
                for (int b = 0; b < blocks; b++)
                {
                    int len = BitConverter.ToInt32(d, p); p += 4;
                    var blk = Lzrw1kh(d, p, len); p += len;
                    data.Write(blk, 0, blk.Length);
                }
                var all = data.ToArray();
                if (all.Length > size) Array.Resize(ref all, size);
                files[name] = all;
            }
            return files;
        }

        // LZRW1-KH 풀기. 첫 바이트 1 = 압축 안 함. 명령 16비트(big-endian, 위 비트부터) 1 = 복사.
        // 복사: 거리 = b0 << 4 | b1 >> 4, 길이 = (b1 & 15) + 3. 거리 0이면 같은 바이트 반복 ((b1 << 8 | b2) + 16번, 값 b3)
        static byte[] Lzrw1kh(byte[] s, int start, int len)
        {
            int end = start + len;
            if (s[start] == 1) { var c = new byte[len - 1]; Buffer.BlockCopy(s, start + 1, c, 0, len - 1); return c; }
            var o = new List<byte>(len * 4);
            int x = start + 3, bit = 16, cmd = (s[start + 1] << 8) | s[start + 2];
            while (x < end)
            {
                if (bit == 0) { cmd = (s[x] << 8) | s[x + 1]; bit = 16; x += 2; if (x >= end) break; }
                if ((cmd & 0x8000) == 0) o.Add(s[x++]);
                else
                {
                    int pos = (s[x] << 4) | (s[x + 1] >> 4);
                    if (pos == 0)
                    {
                        int size = (s[x + 1] << 8) + s[x + 2] + 16;
                        for (int k = 0; k < size; k++) o.Add(s[x + 3]);
                        x += 4;
                    }
                    else
                    {
                        int size = (s[x + 1] & 15) + 3, from = o.Count - pos;
                        for (int k = 0; k < size; k++) o.Add(o[from + k]);
                        x += 2;
                    }
                }
                cmd = (cmd << 1) & 0xFFFF; bit--;
            }
            return o.ToArray();
        }
    }

    // 폴더의 동작 표 모음: 포에버면 ClKings.ofs, 1편이면 *.atd
    class ActionTables
    {
        public readonly Dictionary<string, ActionTable> Tables = new Dictionary<string, ActionTable>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> spriteToTable = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string Source;   // "포에버 ClKings.ofs" / "1편 *.atd" / null
        public bool Forever;

        // 연 폴더와 그 위 두 단계까지 찾는다 (클라이언트의 sprite 폴더를 열어도 표는 클라이언트 최상위에 있다)
        static IEnumerable<string> UpDirs(string root)
        {
            var d = new DirectoryInfo(root);
            for (int i = 0; i < 3 && d != null; i++, d = d.Parent) yield return d.FullName;
        }

        public static ActionTables Load(string root)
        {
            var t = new ActionTables();
            string ofs = UpDirs(root).Select(x => Path.Combine(x, "ClKings.ofs")).FirstOrDefault(File.Exists);
            string atdDir = UpDirs(root).FirstOrDefault(x => File.Exists(Path.Combine(x, "1.atd")));
            if (ofs != null)
            {
                var files = Ofs.Load(ofs);
                var kor = Encoding.GetEncoding(949);
                foreach (var kv in files)
                {
                    if (!kv.Key.EndsWith(".sdb", StringComparison.OrdinalIgnoreCase)) continue;
                    string text = kor.GetString(kv.Value);
                    if (!text.StartsWith("Name,Action,")) continue;
                    t.Tables[kv.Key] = ActionTable.Parse(kv.Key, text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None));
                }
                byte[] at;
                if (files.TryGetValue("AtdTable.sdb", out at))
                    foreach (var line in kor.GetString(at).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None).Skip(1))
                    {
                        var f = line.Split(',');
                        if (f.Length >= 2 && f[0].Length > 0 && f[1].Length > 0) t.spriteToTable[f[0]] = f[1];
                    }
                t.Source = "포에버 " + ofs; t.Forever = true;
                return t;
            }
            if (atdDir == null) return t;
            foreach (var f in Directory.GetFiles(atdDir, "*.atd"))
            {
                try { t.Tables[Path.GetFileName(f)] = ActionTable.LoadLk1(f); } catch { }
            }
            if (t.Tables.Count > 0) t.Source = "1편 " + Path.Combine(atdDir, "*.atd");
            return t;
        }

        // 스프라이트 파일에 맞는 표. 포에버는 AtdTable, 없으면 같은 이름(끝의 m 뺀 것도).sdb
        public ActionTable For(string spriteFile)
        {
            string name = Path.GetFileName(spriteFile), baseName = Path.GetFileNameWithoutExtension(spriteFile);
            string tn;
            ActionTable tb;
            if (spriteToTable.TryGetValue(name, out tn) && Tables.TryGetValue(tn, out tb)) return tb;
            if (Tables.TryGetValue(baseName + ".sdb", out tb)) return tb;
            if (baseName.EndsWith("m", StringComparison.OrdinalIgnoreCase) && Tables.TryGetValue(baseName.Substring(0, baseName.Length - 1) + ".sdb", out tb)) return tb;
            return null;
        }

        // 1편 클라이언트에 같은 표(0~6.atd)가 있는 것: 프레임 구성이 같아 그대로 쓸 수 있다
        public static bool Lk1Compatible(ActionTable t)
        {
            if (t == null) return false;
            string n = Path.GetFileNameWithoutExtension(t.Name);
            int k;
            return int.TryParse(n, out k) && k >= 0 && k <= 6 && n.Length == 1;
        }
    }
}
