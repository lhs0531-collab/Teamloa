    using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using System.IO;
using LKCamelot.model;

namespace LKCamelot
{
    public static class BinaryIO
    {
        public static void GetMobDBFile()
        {
            var list = World.NewMonsters[0].Values.ToList();

            using (StreamWriter sw = new StreamWriter(Settings.rootPath + "MobDB.txt"))
            {
                int i = 1;
                foreach (script.monster.Monster m in list)
                {
                    sw.WriteLine( string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}",
                        i++,
                        m.Name,
                        m.m_MonsterID,
                        m.Color,
                        ((script.monster.MobType)m.MobType).ToString(),
                        m.SpawnTime,
                        m.WalkSpeed,
                        m.AttackSpeed,
                        m.XP,
                        m.AC,
                        m.Hit,
                        m.Dam,
                        m.HP
                        ));
                }
            }
        }

        public static void SaveGuild(List<LKCamelot.model.BaseGuild> Guilds)
        {
            lock (readPlayerlock)
            {
                using (StreamWriter sw = OpenTemp(GuildFile))
                {
                    foreach (var guild in Guilds)
                    {
                        try
                        {
                            //if ( World.DeletePlayer.Contains(guild.Member.Where(xe=>xe.Value == 0).FirstOrDefault().Key) )
                            int channel = 0;
                            string map = string.Empty;
                            string message = string.Empty;
                            Point2D loc = new Point2D(0, 0);
                            if (!guild.GuildMapEnabled)
                            {
                                channel = guild.Board.m_Channel;
                                map = guild.Board.m_Map.Split(',')[1];
                                message = guild.Board.Message[0];
                                loc = guild.Board.m_Loc;
                            }

                            string members = guild.ToStringNember(World.DeletePlayer);
                            if (members.Length == 0)
                            {
                                // 남은 길드원이 없는 길드는 저장하지 않는다. (빈 칸으로 쓰면 다음 기동 때 읽기 오류)
                                Console.WriteLine("Guild Save Skip (no members) : " + guild.Name);
                                continue;
                            }

                            sw.WriteLine(
                                string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8}",
                                guild.Name, guild.GuildMapEnabled, channel, map, loc.X, loc.Y, message, guild.ToStringPostionName(), members
                                ));
                        }
                        catch
                        {
                            Console.WriteLine("Guild Save Err : " + guild.Name);                        
                        }
                    }
                }
            }
            SaveGuildHostile(Guilds);
            Console.WriteLine("Guild Save Complete");
        }

        // 길드 적대 목록. 길드 파일 형식을 건드리지 않도록 별도 파일에 둔다.
        // 한 줄에 "길드명,상대길드,적대여부(1/0),등록 시각".
        const string GuildHostileFile = "worldsaveGuildHostile.txt";
        const string GuildHostileTimeFormat = "yyyy-MM-dd HH:mm:ss";

        static void SaveGuildHostile(List<LKCamelot.model.BaseGuild> Guilds)
        {
            try
            {
                lock (readPlayerlock)
                {
                    using (StreamWriter sw = OpenTemp(GuildHostileFile))
                    {
                        foreach (var guild in Guilds)
                        {
                            lock (guild.Hostile)
                            {
                                foreach (string target in guild.Hostile.Union(guild.HostileChanged.Keys, StringComparer.OrdinalIgnoreCase).ToList())
                                {
                                    bool hostile = guild.Hostile.Contains(target);
                                    DateTime changed;
                                    if (!guild.HostileChanged.TryGetValue(target, out changed))
                                        changed = DateTime.MinValue;
                                    if (!hostile && changed.AddMilliseconds(Settings.GuildHostileDelay) <= DateTime.Now)
                                        continue;
                                    sw.WriteLine(string.Format("{0},{1},{2},{3}", guild.Name, target, hostile ? 1 : 0, changed.ToString(GuildHostileTimeFormat)));
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("Guild Hostile Save Err : " + e.Message);
                DeleteTemp(GuildHostileFile);       // 쓰다 만 파일로 교체하지 않는다
            }
        }

        static void LoadGuildHostile(List<LKCamelot.model.BaseGuild> Guilds)
        {
            if (!File.Exists(Settings.rootPath + GuildHostileFile))
                return;

            int lineNo = 0;
            foreach (string raw in File.ReadAllLines(Settings.rootPath + GuildHostileFile))
            {
                lineNo++;
                if (string.IsNullOrWhiteSpace(raw))
                    continue;
                try
                {
                    string[] line = raw.Split(',');
                    var guild = Guilds.FirstOrDefault(xe => string.Equals(xe.Name, line[0], StringComparison.OrdinalIgnoreCase));
                    string target = line[1].ToUpper();
                    // 없어진 길드는 버린다.
                    if (guild == null || !Guilds.Any(xe => xe != guild && string.Equals(xe.Name, target, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    if (line[2] == "1")
                        guild.Hostile.Add(target);
                    DateTime changed = DateTime.ParseExact(line[3], GuildHostileTimeFormat, System.Globalization.CultureInfo.InvariantCulture);
                    if (changed != DateTime.MinValue)
                        guild.HostileChanged[target] = changed;
                }
                catch (Exception e) { LogLoadError(GuildHostileFile, lineNo, raw, e); }
            }
        }

        public static List<LKCamelot.model.BaseGuild> LoadGuilds()
        {
            lock (readPlayerlock)
            {
                List<LKCamelot.model.BaseGuild> temp = new List<LKCamelot.model.BaseGuild>();
                if (File.Exists(Settings.rootPath + "worldsaveGuild.txt"))
                {
                    using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsaveGuild.txt"))
                    {
                        int lineNo = 0;
                        while (!sr.EndOfStream)
                        {
                            string raw = sr.ReadLine();
                            lineNo++;
                            if (string.IsNullOrWhiteSpace(raw))
                                continue;

                            // 깨진 줄 하나 때문에 기동 전체가 실패하지 않도록 줄 단위로 보호한다.
                            try
                            {
                                var ret = new LKCamelot.model.BaseGuild(raw.Split(','));
                                temp.Add(ret);
                            }
                            catch (Exception e) { LogLoadError("worldsaveGuild.txt", lineNo, raw, e); }
                        }
                    }
                }
                LoadGuildHostile(temp);
                return temp;
            }
        }





        public static void SavePlayers(List<LKCamelot.model.Player> players)
        {
            var autoDeleted = new List<Serial>();
            lock (readPlayerlock)
            {
                using (StreamWriter sw = OpenTemp(PlayerFile))
                {
                    foreach (var play in players)
                    {
                        int autoDeleteDays = play.Promo > 0
                            ? Settings.AutoDeleteDaysPromo
                            : Settings.AutoDeleteDaysNormal;
                        if (!Settings.GMS.Contains(play.Name)
                            && autoDeleteDays > 0
                            && play.LastAccessTime.AddDays(autoDeleteDays) < DateTime.Now)
                        {
                            World.DeletePlayer.Add(play.m_Serial);
                            autoDeleted.Add(play.m_Serial);
                            continue;
                        }

                        sw.WriteLine(
                            string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},{20},{21},{22},{23},{24},{25},{26},{27},{28},{29},{30},{31},{32},{33},{34},{35},{36},{37},{38},{39}",
                            Convert.ToInt32(play.m_Serial), play.Name, play.Pass, (int)play.Class, play.Stage, play.pkhistoryTime, play.BenNeighbor, play.neighbor, play.Map.Split(',')[0], play.Loc.X, play.Loc.Y,
                            play.Face, play.m_Str, play.m_Men, play.m_Dex, play.m_Vit, play.Extra, play.b_Str, play.b_Men, play.b_Dex, play.b_Vit, play.HP, play.HPCur, play.MP, play.MPCur, 
                            play.Level, play.XP, play.MinerLevel, play.MinerXP, play.BSLevel, play.BSXP, play.HelperLevel, play.Gold, play.BankGold, play.MagicLearnedString(),
                            play.CreateTime, play.LastAccessTime, play.IP, play.Ben, play.b_Extra
                            
                            ));
                    }
                }
            }
            Console.WriteLine("Player Save Complete");

            // 자동삭제된 캐릭터를 길드에서 뺀다. 수장이면 부수장에게 넘기고, 부수장이 없으면 길드를 해산한다.
            // 월드 저장은 SavePlayers 다음에 SaveGuild를 부르므로 같은 저장에서 길드 파일에도 반영된다.
            try { LKCamelot.model.BaseGuild.RemoveDeletedMembers(autoDeleted, "자동삭제", true); }
            catch (Exception e) { Console.WriteLine("Guild Cleanup Err : " + e.Message); }
        }

        /// <summary>마지막 LoadPlayers에서 읽지 못한 줄 수. 0이 아니면 기동 시 길드 정리를 건너뛴다.</summary>
        public static int PlayerLoadErrors = 0;

        public static List<LKCamelot.model.Player> LoadPlayers()
        {
            lock (readPlayerlock)
            {
                List<LKCamelot.model.Player> temp = new List<LKCamelot.model.Player>();
                PlayerLoadErrors = 0;
                if (File.Exists(Settings.rootPath + "worldsavePl.txt"))
                {
                    using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsavePl.txt"))
                    {
                        int lineNo = 0;
                        while (!sr.EndOfStream)
                        {
                            string raw = sr.ReadLine();
                            lineNo++;
                            if (string.IsNullOrWhiteSpace(raw))
                                continue;

                            try
                            {
                                string[] line = raw.Split(',');
                                var ret = new LKCamelot.model.Player(Convert.ToInt32(line[0]), line);
                                temp.Add(ret);
                            }
                            catch (Exception e) { PlayerLoadErrors++; LogLoadError("worldsavePl.txt", lineNo, raw, e); }
                        }
                    }
                }
                return temp;
            }
        }

        /// <summary>
        /// 저장 파일에서 읽지 못한 줄을 콘솔과 loaderrors.txt(실행 폴더)에 남긴다.
        /// 건너뛴 줄의 데이터는 메모리에 올라오지 않으므로 다음 저장 때 파일에서 빠진다.
        /// 원본은 저장 직전 백업(LKDB\backup)에 남아 있으니 로그의 줄 내용을 보고 복구한다.
        /// </summary>
        private static void LogLoadError(string file, int lineNo, string raw, Exception e)
        {
            string msg = string.Format("{0} [LoadError] {1} line {2}: {3} | {4}",
                DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), file, lineNo, e.Message, raw);
            Console.WriteLine(msg);
            try
            {
                using (StreamWriter sw = new StreamWriter("loaderrors.txt", true))
                    sw.WriteLine(msg);
            }
            catch { }
        }

        public static void SavePlayer(LKCamelot.model.Player play)
        {
            lock (readPlayerlock)
            {
                using (StreamWriter sw = new StreamWriter(Settings.rootPath + "worldsavePl.txt", true))
                {
                    sw.WriteLine(
                        string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},{20},{21},{22},{23},{24},{25},{26},{27},{28},{29},{30},{31},{32},{33},{34},{35},{36},{37},{38},{39}",
                        Convert.ToInt32(play.m_Serial), play.Name, play.Pass, (int)play.Class, play.Stage, play.pkhistoryTime, play.BenNeighbor, play.neighbor, play.Map.Split(',')[0], play.Loc.X, play.Loc.Y,
                        play.Face, play.m_Str, play.m_Men, play.m_Dex, play.m_Vit, play.Extra, play.b_Str, play.b_Men, play.b_Dex, play.b_Vit, play.HP, play.HPCur, play.MP, play.MPCur,
                        play.Level, play.XP, play.MinerLevel, play.MinerXP, play.BSLevel, play.BSXP, play.HelperLevel, play.Gold, play.BankGold, play.MagicLearnedString(),
                        play.CreateTime, play.LastAccessTime, play.IP, play.Ben, play.b_Extra
                        ));
                }
            }
            Console.WriteLine("Player Save Complete");
        }

        public static void UpdatePlayer(LKCamelot.model.Player play)
        {
            lock (readPlayerlock)
            {
                using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsavePl.txt"))
                {
                    while (!sr.EndOfStream)
                    {
                        string[] line = sr.ReadLine().Split('$');
                        if (line[1] != play.Name)
                            continue;

                        using (StreamWriter sw = new StreamWriter(Settings.rootPath + "worldsavePl.txt", true))
                        {
                            sw.WriteLine(
                                string.Format("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17},{18},{19},{20},{21},{22},{23},{24},{25},{26},{27},{28},{29},{30},{31},{32},{33},{34},{35},{36},{37},{38},{39}",
                                Convert.ToInt32(play.m_Serial), play.Name, play.Pass, (int)play.Class, play.Stage, play.pkhistoryTime, play.BenNeighbor, play.neighbor, play.Map.Split(',')[0], play.Loc.X, play.Loc.Y,
                                play.Face, play.m_Str, play.m_Men, play.m_Dex, play.m_Vit, play.Extra, play.b_Str, play.b_Men, play.b_Dex, play.b_Vit, play.HP, play.HPCur, play.MP, play.MPCur,
                                play.Level, play.XP, play.MinerLevel, play.MinerXP, play.BSLevel, play.BSXP, play.HelperLevel, play.Gold, play.BankGold, play.MagicLearnedString(),
                                play.CreateTime, play.LastAccessTime, play.IP, play.Ben, play.b_Extra

                                ));
                        }
                    }
                }
            }
        }

        public static List<string> LoadName(string name)
        {
            List<string> ret = null;
            lock (readPlayerlock)
            {
                if (File.Exists(Settings.rootPath + "worldsavePl.txt"))
                {
                    using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsavePl.txt"))
                    {
                        while (!sr.EndOfStream)
                        {
                            string[] line = sr.ReadLine().Split(',');
                            if (line[1] != name)
                                continue;

                            ret.Add(line[1]);
                            ret.Add(line[2]);
                        }
                    }
                }
            }
            return ret;
        }

        public static object readPlayerlock = new object();
        public static LKCamelot.model.Player LoadPlayer(io.IOClient client, string name)
        {
            lock (readPlayerlock)
            {
                LKCamelot.model.Player ret = null;
                if (File.Exists(Settings.rootPath + "worldsavePl.txt"))
                {
                    using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsavePl.txt"))
                    {
                        while (!sr.EndOfStream)
                        {
                            string[] line = sr.ReadLine().Split(',');
                            if (line[1] != name)
                                continue;

                            ret = new model.Player(client, Convert.ToInt32(line[0]), line);

                        }
                    }
                }
                return ret;
            }
        }


        public static object readGuildMaplock = new object();
        public static List<LKCamelot.script.npc.BoardSign> LoadGuildMap()
        {
            lock (readGuildMaplock)
            {
                List<LKCamelot.script.npc.BoardSign> temp = new List<LKCamelot.script.npc.BoardSign>();
                if (File.Exists(Settings.rootPath + "worldgildMap.txt"))
                {
                    using (StreamReader sr = new StreamReader(Settings.rootPath + "worldgildMap.txt"))
                    {
                        while (!sr.EndOfStream)
                        {
                            string[] line = sr.ReadLine().Split('_');

                            var ret = new LKCamelot.script.npc.BoardSign(Convert.ToInt32(line[0]), Convert.ToInt32(line[1]), line[2], new Point2D(Convert.ToInt32(line[3]), Convert.ToInt32(line[4])), 2, line[5]);
                            temp.Add(ret);
                        }
                    }
                }
                return temp;
            }
        }

        public static void SaveGuildMap(List<script.npc.BoardSign> Sings)
        {
            lock (readPlayerlock)
            {
                using (StreamWriter sw = new StreamWriter(Settings.rootPath + "worldgildMap.txt", true))
                {
                    foreach (var sing in Sings)
                    {
                        sw.WriteLine(
                            string.Format("{0}_{1}_{2}_{3}_{4}_{5}_{6}_{7}", Convert.ToInt32(sing.m_Serial), sing.m_Channel, sing.m_Map, sing.m_Loc.X, sing.m_Loc.Y, sing.Message
                            ));
                    }
                }
            }
            Console.WriteLine("Player Save Complete");
        }











        public static void SaveItems(List<script.item.Item> items)
        {
            using (StreamWriter sw = OpenTemp(ItemFile))
            {
                foreach (var item in items.OrderBy(xe => xe.Name))
                {
                    if (item.InvSlot >= 0)
                    {
                        if (!World.DeletePlayer.Contains(item.ParSer) && !Settings.NoSaveItem.Contains(item.GetType()) )
                        {
                            string parsedType = item.GetType().Name.ToString();
                            sw.WriteLine(string.Format("{0},{1},{2},{3},{4},{5},{6}",
                                Convert.ToInt32(item.m_Serial), 
                                parsedType, 
                                item.Durability, 
                                item.ParSer, 
                                item.InvSlot, 
                                item.Stage, 
                                (item.Quantity > item.Limit? 1: item.Quantity))
                                );
                        }
                    }
                }
            }

            Console.WriteLine("Items Save Complete");
        }
        public static List<script.item.Item> LoadItems()
        {
            var ret = new List<script.item.Item>();
            if (File.Exists(Settings.rootPath + "worldsaveIt.txt"))
            {
                using (StreamReader sr = new StreamReader(Settings.rootPath + "worldsaveIt.txt"))
                {
                    int lineNo = 0;
                    while (!sr.EndOfStream)
                    {
                        string raw = sr.ReadLine();
                        lineNo++;
                        if (string.IsNullOrWhiteSpace(raw))
                            continue;

                        try
                        {
                            string[] line = raw.Split(',');

                            script.item.Item temp = null;
                            try
                            {
                                temp = (script.item.Item)Activator.CreateInstance(Type.GetType("LKCamelot.script.item." + line[1]), (LKCamelot.model.Serial)Convert.ToInt32(line[0]));
                            }
                            catch { Console.WriteLine(line[1] + " - ParSer:" + line[3]); continue; }

                            //내구도
                            if ((temp.Durability = Convert.ToInt32(line[2])) > temp.InitMaxHits)
                                temp.Durability = temp.InitMaxHits;
                            temp.ParSer = Convert.ToInt32(line[3]);         //소유주
                            try
                            {
                                temp.m_InvSlot = Convert.ToInt32(line[4]);      //슬롯번호
                            }
                            catch
                            {
                                temp.m_InvSlot = 0;
                            }
                            temp.Stage = Convert.ToInt32(line[5]);              //단수
                            if (temp.Stackable)
                                temp.Quantity = Convert.ToInt32(line[6]) > temp.Limit ? 1 : Convert.ToInt32(line[6]);           //갯수
                            else
                                temp.Quantity = 1;
                            ret.Add(temp);
                        }
                        catch (Exception e) { LogLoadError("worldsaveIt.txt", lineNo, raw, e); }
                    }
                }
            }
            return ret;
        }

        #region 한 묶음 저장
        // 캐릭터·아이템·거래소·길드 파일은 항상 같은 시점으로 저장한다. 시점이 다르면 아이템이 복사되거나 골드가 되돌아간다.
        //  1) 모든 파일을 "이름.saving"에 쓴다.
        //  2) 마지막으로 worldsaveSet.txt.saving을 쓴다. 이 파일이 끝까지 써져 있으면 1)이 모두 끝난 것이다.
        //  3) 실제 파일을 하나씩 교체하고 임시 파일을 지운다.
        // 2) 전에 꺼지면 이전 저장이 그대로 남고, 3) 도중에 꺼지면 다음에 켤 때(FinishSave) 교체를 마저 끝낸다.
        public const string PlayerFile = "worldsavePl.txt";
        public const string ItemFile = "worldsaveIt.txt";
        public const string MarketFile = "worldsaveAi.txt";
        public const string GuildFile = "worldsaveGuild.txt";
        const string SetFile = "worldsaveSet.txt";
        const string SaveTemp = ".saving";

        // 파일 → 백업 폴더(backup\날짜\폴더)
        static readonly KeyValuePair<string, string>[] SetFiles =
        {
            new KeyValuePair<string, string>(PlayerFile, "Player"),
            new KeyValuePair<string, string>(ItemFile, "Items"),
            new KeyValuePair<string, string>(MarketFile, "Ai"),
            new KeyValuePair<string, string>(GuildFile, "Guild"),
            new KeyValuePair<string, string>(GuildHostileFile, "Guild"),
        };

        static long saveNo;             // 저장 번호. 저장할 때마다 1씩 늘어난다
        static int lastCharSerial;      // 지금까지 만든 캐릭터 번호 중 가장 큰 것. 캐릭터가 삭제돼도 다시 쓰지 않게 저장해 둔다

        static StreamWriter OpenTemp(string name)
        {
            return new StreamWriter(Settings.rootPath + name + SaveTemp);
        }

        static void DeleteTemp(string name)
        {
            try { File.Delete(Settings.rootPath + name + SaveTemp); }
            catch (Exception e) { Console.WriteLine(e.Message); }
        }

        /// <summary>모든 파일을 한 묶음으로 저장한다. 실패하면 이전 저장이 그대로 남고 false. (Market.Sync를 잡고 부른다)</summary>
        public static bool SaveWorld(List<LKCamelot.model.Player> players, List<LKCamelot.model.BaseGuild> guilds, List<script.item.Item> items)
        {
            string step = "준비";
            try
            {
                FinishSave();

                step = PlayerFile;
                SavePlayers(players);

                // 길드 파일은 아이템 복사와 관계없으므로, 저장에 실패해도 이전 파일을 두고 나머지를 저장한다.
                try { SaveGuild(guilds); }
                catch (Exception e)
                {
                    Console.WriteLine("Guild Save Err : " + e.Message);
                    DeleteTemp(GuildFile);
                }

                step = ItemFile;
                SaveItems(items);

                step = MarketFile;
                if (Market.ClosedReason == null)
                    File.WriteAllLines(Settings.rootPath + MarketFile + SaveTemp, Market.ToLines(World.DeletePlayer));

                step = SetFile;
                foreach (var play in players)
                    lastCharSerial = Math.Max(lastCharSerial, play.m_Serial);
                WriteSet(Settings.rootPath + SetFile + SaveTemp, saveNo + 1, null, true, DateTime.Now,
                    SetFiles.Select(xe => new KeyValuePair<string, string>(xe.Key,
                        Settings.rootPath + xe.Key + (File.Exists(Settings.rootPath + xe.Key + SaveTemp) ? SaveTemp : ""))));
                saveNo++;

                step = "파일 교체";
                FinishSave();
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("World Save Err ({0}) : {1}", step, e);
                return false;
            }
        }

        /// <summary>묶음 정보 파일을 쓴다. files는 (저장 파일 이름, 실제로 읽을 경로).</summary>
        static void WriteSet(string path, long number, string kind, bool market, DateTime time, IEnumerable<KeyValuePair<string, string>> files)
        {
            var lines = new List<string>
            {
                "save=" + number,
                "time=" + time.ToString("yyyy-MM-dd HH:mm:ss"),
                "lastChar=" + lastCharSerial,
            };
            if (market)
                lines.Add("market=1");      // 거래소 파일이 있어야 하는 묶음. 표시가 있는데 파일이 없으면 유실이다
            if (kind != null)
                lines.Add("kind=" + kind);
            foreach (var file in files.Where(xe => File.Exists(xe.Value)))
            {
                using (var fs = new FileStream(file.Value, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                using (var sha = System.Security.Cryptography.SHA1.Create())
                {
                    lines.Add(string.Format("file={0},{1},{2}", file.Key, fs.Length, BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "")));
                    fs.Flush(true);         // 갑자기 꺼져도 남도록 디스크까지 쓴다
                }
            }
            lines.Add("end");
            File.WriteAllLines(path, lines);
            FlushFile(path);
        }

        static void FlushFile(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                fs.Flush(true);
        }

        /// <summary>끝까지 준비된 저장이 있으면 실제 파일로 교체하고, 준비하다 만 것이면 지운다.</summary>
        static void FinishSave()
        {
            string set = Settings.rootPath + SetFile;
            if (File.Exists(set + SaveTemp) && File.ReadAllLines(set + SaveTemp).LastOrDefault() == "end")
            {
                lock (readPlayerlock)
                {
                    foreach (var file in SetFiles.Select(xe => xe.Key).Concat(new[] { SetFile }))
                    {
                        string path = Settings.rootPath + file;
                        if (!File.Exists(path + SaveTemp))
                            continue;
                        for (int retry = 0; ; retry++)
                        {
                            try { File.Copy(path + SaveTemp, path, true); break; }
                            catch (IOException) { if (retry >= 5) throw; }      // 백신·메모장 등이 잠깐 잡고 있는 경우
                            System.Threading.Thread.Sleep(200);
                        }
                        FlushFile(path);
                    }
                }
            }
            // 교체가 끝났으므로 묶음 정보를 먼저 지운다. (나머지를 지우다 꺼져도 다시 교체하지 않는다)
            foreach (var file in new[] { SetFile }.Concat(SetFiles.Select(xe => xe.Key)))
                if (File.Exists(Settings.rootPath + file + SaveTemp))
                    File.Delete(Settings.rootPath + file + SaveTemp);
        }

        /// <summary>서버를 켤 때 파일을 읽기 전에 부른다. 중간에 끊긴 저장을 마무리하고 저장 번호와 마지막 캐릭터 번호를 읽는다.</summary>
        public static void PrepareLoad()
        {
            FinishSave();
            foreach (string line in ReadSet())
            {
                if (line.StartsWith("save="))
                    long.TryParse(line.Substring(5), out saveNo);
                else if (line.StartsWith("lastChar="))
                    int.TryParse(line.Substring(9), out lastCharSerial);
            }
            if (lastCharSerial > 0)
                Serial.Reserve(lastCharSerial);
        }

        static string[] ReadSet()
        {
            return File.Exists(Settings.rootPath + SetFile) ? File.ReadAllLines(Settings.rootPath + SetFile) : new string[0];
        }

        /// <summary>지금 파일들을 한 묶음으로 백업한다. 다섯 파일과 묶음 정보(Set 폴더)의 시각을 같게 쓴다.</summary>
        public static void BackUpData()
        {
            FinishSave();
            if (!File.Exists(Settings.rootPath + PlayerFile) && !File.Exists(Settings.rootPath + ItemFile))
                return;     // 새 서버의 첫 저장. 백업할 것이 없다

            DateTime now = DateTime.Now;
            string path, stamp;
            do
            {
                path = Settings.rootPath + "backup" + Path.DirectorySeparatorChar + now.ToString("yyyyMMdd") + Path.DirectorySeparatorChar;
                stamp = "-" + now.ToString("HHmmss") + ".txt";
                now = now.AddSeconds(1);
            } while (File.Exists(path + "Set\\" + Path.GetFileNameWithoutExtension(SetFile) + stamp)
                || File.Exists(path + "Player\\" + Path.GetFileNameWithoutExtension(PlayerFile) + stamp));

            Directory.CreateDirectory(path + "Set");
            var copied = new List<KeyValuePair<string, string>>();
            foreach (var file in SetFiles)
            {
                if (!File.Exists(Settings.rootPath + file.Key))
                    continue;
                string target = path + file.Value + Path.DirectorySeparatorChar + Path.GetFileNameWithoutExtension(file.Key) + stamp;
                Directory.CreateDirectory(path + file.Value);
                File.Copy(Settings.rootPath + file.Key, target);
                copied.Add(new KeyValuePair<string, string>(file.Key, target));
            }
            // 묶음 정보는 모두 복사한 뒤에 쓴다. 이 파일이 없는 백업은 복구 툴이 "확인 필요"로 표시한다.
            WriteSet(path + "Set\\" + Path.GetFileNameWithoutExtension(SetFile) + stamp, saveNo, "자동",
                File.Exists(Settings.rootPath + MarketFile) || ReadSet().Contains("market=1"),
                File.Exists(Settings.rootPath + PlayerFile) ? File.GetLastWriteTime(Settings.rootPath + PlayerFile) : DateTime.Now, copied);     // 백업 시각이 아니라 내용이 저장된 시각
        }
        #endregion

        #region 거래소
        /// <summary>
        /// 거래소 파일을 읽는다. 처음 적용한 서버면 파일이 없는 것이 정상이고,
        /// 이미 쓰던 서버에서 파일만 사라졌으면 물건을 잃은 것이므로 거래소를 닫아 둔다.
        /// </summary>
        public static void LoadMarket()
        {
            string path = Settings.rootPath + MarketFile;
            if (File.Exists(path))
            {
                Market.Load(File.ReadAllLines(path), (lineNo, raw, e) => LogLoadError(MarketFile, lineNo, raw, e));
                return;
            }

            Market.Load(new string[0], null);
            if (ReadSet().Contains("market=1"))
            {
                Market.ClosedReason = MarketFile + " 파일이 없습니다.";
                Console.WriteLine("Market CLOSED: {0} is missing. Restore a full backup set, or create an empty file to start over, then restart.", MarketFile);
            }
        }
        #endregion
    }
}
