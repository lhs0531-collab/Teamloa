// CharEditor와 LKRestore가 함께 쓰는 저장 묶음 처리. 형식과 순서는 서버 BinarySave.cs의 "한 묶음 저장"과 같아야 한다.
//
// 캐릭터·아이템·거래소·길드 파일은 항상 같은 시점이어야 한다. 하나만 바뀌면 아이템이 복사되거나 골드가 되돌아간다.
//  1) 바꿀 파일을 모두 "이름.saving"에 쓴다.
//  2) worldsaveSet.txt.saving을 끝줄 "end"까지 쓴다. 이때부터 저장이 확정된 것이다.
//  3) 실제 파일을 교체한다. 도중에 꺼지면 서버를 켤 때(또는 Finish) 마저 교체한다.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace LKTools
{
    static class SaveSet
    {
        public const string PlayerFile = "worldsavePl.txt";
        public const string ItemFile = "worldsaveIt.txt";
        public const string MarketFile = "worldsaveAi.txt";
        public const string GuildFile = "worldsaveGuild.txt";
        public const string HostileFile = "worldsaveGuildHostile.txt";
        public const string SetFile = "worldsaveSet.txt";
        const string Temp = ".saving";

        /// <summary>저장 파일 → 백업 폴더 이름(backup\날짜\폴더)</summary>
        public static readonly KeyValuePair<string, string>[] Files =
        {
            new KeyValuePair<string, string>(PlayerFile, "Player"),
            new KeyValuePair<string, string>(ItemFile, "Items"),
            new KeyValuePair<string, string>(MarketFile, "Ai"),
            new KeyValuePair<string, string>(GuildFile, "Guild"),
            new KeyValuePair<string, string>(HostileFile, "Guild"),
        };

        public static byte[] ToBytes(IEnumerable<string> lines)
        {
            return new UTF8Encoding(false).GetBytes(string.Concat(lines.Select(x => x + "\r\n")));
        }

        public static string Hash(byte[] data)
        {
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
        }

        /// <summary>묶음 정보 파일에서 "이름=값" 줄의 값. 없으면 null.</summary>
        public static string Get(string[] lines, string name)
        {
            string line = lines.FirstOrDefault(x => x.StartsWith(name + "="));
            return line == null ? null : line.Substring(name.Length + 1);
        }

        public static string[] ReadSet(string folder)
        {
            string path = Path.Combine(folder, SetFile);
            return File.Exists(path) ? File.ReadAllLines(path) : new string[0];
        }

        public static int LastChar(string[] set)
        {
            int serial;
            return int.TryParse(Get(set, "lastChar"), out serial) ? serial : 0;
        }

        /// <summary>확정됐지만 교체가 끝나지 않은 저장이 있는가. 이 상태에서 파일을 고치면 서버를 켤 때 덮어써진다.</summary>
        public static bool Unfinished(string folder)
        {
            string path = Path.Combine(folder, SetFile + Temp);
            return File.Exists(path) && File.ReadAllLines(path).LastOrDefault() == "end";
        }

        /// <summary>확정된 저장이면 교체를 마저 하고, 쓰다 만 것이면 지운다.</summary>
        public static void Finish(string folder)
        {
            string set = Path.Combine(folder, SetFile);
            if (Unfinished(folder))
                foreach (string name in Files.Select(x => x.Key).Concat(new[] { SetFile }))
                    if (File.Exists(Path.Combine(folder, name + Temp)))
                        Replace(Path.Combine(folder, name + Temp), Path.Combine(folder, name));
            DeleteTemps(folder);
        }

        static void DeleteTemps(string folder)
        {
            // 묶음 정보를 먼저 지워야, 나머지를 지우다 꺼져도 다시 교체하지 않는다.
            foreach (string name in new[] { SetFile }.Concat(Files.Select(x => x.Key)))
                if (File.Exists(Path.Combine(folder, name + Temp)))
                    File.Delete(Path.Combine(folder, name + Temp));
        }

        static void Replace(string from, string to)
        {
            for (int retry = 0; ; retry++)
            {
                try { File.Copy(from, to, true); break; }
                catch (IOException) { if (retry >= 5) throw; }
                Thread.Sleep(200);
            }
            using (var fs = new FileStream(to, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                fs.Flush(true);
        }

        static void Write(string path, byte[] data)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(data, 0, data.Length);
                fs.Flush(true);
            }
        }

        static byte[] SetInfo(long save, DateTime time, int lastChar, bool market, string kind, IEnumerable<KeyValuePair<string, byte[]>> files)
        {
            var lines = new List<string>
            {
                "save=" + save,
                "time=" + time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                "lastChar=" + lastChar,
            };
            if (market) lines.Add("market=1");
            if (kind != null) lines.Add("kind=" + kind);
            lines.AddRange(files.Select(x => string.Format("file={0},{1},{2}", x.Key, x.Value.Length, Hash(x.Value))));
            lines.Add("end");
            return ToBytes(lines);
        }

        static long SaveNo(string[] set)
        {
            long no;
            return long.TryParse(Get(set, "save"), out no) ? no : 0;
        }

        /// <summary>지금 파일 전체를 한 묶음으로 백업하고, (저장 파일 이름 → 백업 경로)를 돌려준다.</summary>
        public static Dictionary<string, string> Backup(string folder, string kind)
        {
            string day, stamp;
            DateTime now = DateTime.Now;
            do
            {
                day = Path.Combine(folder, "backup", now.ToString("yyyyMMdd"));
                stamp = "-" + now.ToString("HHmmss") + ".txt";
                now = now.AddSeconds(1);
            } while (File.Exists(BackupPath(day, "Set", SetFile, stamp)) || File.Exists(BackupPath(day, "Player", PlayerFile, stamp)));

            var set = ReadSet(folder);
            var paths = new Dictionary<string, string>();
            var data = new List<KeyValuePair<string, byte[]>>();
            foreach (var file in Files)
            {
                string source = Path.Combine(folder, file.Key);
                if (!File.Exists(source)) continue;
                string target = BackupPath(day, file.Value, file.Key, stamp);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(source, target);
                paths[file.Key] = target;
                data.Add(new KeyValuePair<string, byte[]>(file.Key, File.ReadAllBytes(target)));
            }
            string player = Path.Combine(folder, PlayerFile);
            Directory.CreateDirectory(Path.Combine(day, "Set"));
            Write(BackupPath(day, "Set", SetFile, stamp), SetInfo(SaveNo(set),
                File.Exists(player) ? File.GetLastWriteTime(player) : DateTime.Now, LastChar(set),
                paths.ContainsKey(MarketFile) || Get(set, "market") == "1", kind, data));
            return paths;
        }

        static string BackupPath(string day, string dir, string file, string stamp)
        {
            return Path.Combine(day, dir, Path.GetFileNameWithoutExtension(file) + stamp);
        }

        /// <summary>
        /// 여러 파일을 한 묶음으로 바꾼다. 실패하면 originals(Backup이 돌려준 백업)로 모두 되돌리고 예외를 던진다.
        /// lastChar는 지금까지 쓴 캐릭터 번호 중 가장 큰 것. 저장된 값보다 작아도 줄이지 않는다.
        /// </summary>
        public static void Commit(string folder, IDictionary<string, byte[]> files, int lastChar, IDictionary<string, string> originals)
        {
            if (Unfinished(folder))
                throw new InvalidOperationException("서버 저장이 중간에 끊긴 상태입니다. 먼저 마무리해야 합니다.");
            DeleteTemps(folder);

            var old = ReadSet(folder);
            try
            {
                foreach (var file in files)
                    Write(Path.Combine(folder, file.Key + Temp), file.Value);

                // 바꾸지 않는 파일은 지금 내용으로 기록한다.
                var all = Files.Select(x => x.Key).Where(x => files.ContainsKey(x) || File.Exists(Path.Combine(folder, x)))
                    .Select(x => new KeyValuePair<string, byte[]>(x, files.ContainsKey(x) ? files[x] : File.ReadAllBytes(Path.Combine(folder, x)))).ToList();
                Write(Path.Combine(folder, SetFile + Temp), SetInfo(SaveNo(old) + 1, DateTime.Now, Math.Max(lastChar, LastChar(old)),
                    all.Any(x => x.Key == MarketFile) || Get(old, "market") == "1", null, all));
            }
            catch
            {
                DeleteTemps(folder);
                throw;
            }

            try { Finish(folder); }
            catch
            {
                // 확정을 먼저 취소한 뒤 되돌린다. 순서가 바뀌면 서버를 켤 때 다시 교체된다.
                DeleteTemps(folder);
                foreach (string name in files.Keys)
                {
                    string path = Path.Combine(folder, name);
                    if (originals.ContainsKey(name)) Replace(originals[name], path);
                    else if (File.Exists(path)) File.Delete(path);
                }
                if (old.Length > 0) Write(Path.Combine(folder, SetFile), ToBytes(old));
                else if (File.Exists(Path.Combine(folder, SetFile))) File.Delete(Path.Combine(folder, SetFile));
                throw;
            }
        }
    }
}
