using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

using LKCamelot.model;

namespace LKCamelot.guildbattle
{
    public enum GuildBattlePhase
    {
        /// <summary>대항전 없음. 대기실 닫힘.</summary>
        Idle,
        /// <summary>참가 신청을 받는 중. 대기실 열림.</summary>
        Registering,
        /// <summary>신청 마감. 개전까지 대기실에 모이는 시간.</summary>
        Gathering,
        /// <summary>대항전 진행 중. 대기실 닫힘.</summary>
        Running,
        /// <summary>승패가 정해졌고 곧 마을로 돌려보낸다.</summary>
        Ending,
    }

    /// <summary>
    /// 길드 대항전의 공통 진행: 일정, 참가 신청(본선·예비), 대기실 출입, IP 중복 차단, 개전 시 입장 확정, 우승 길드 기록.
    /// 대항전장 안의 규칙과 승리 조건은 Mode(IGuildBattleMode)가 맡는다.
    /// 운영자는 승자를 정할 수 없다. 여는 것과 세우는 것만 한다.
    /// </summary>
    public static class GuildBattleManager
    {
        static readonly object sync = new object();
        static readonly Random random = new Random();
        const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        /// <summary>경기 방식. 비어 있으면 개전해도 진행하지 못한다.</summary>
        public static IGuildBattleMode Mode = new DragonMode();

        static bool loaded;
        static long tickCount;

        static GuildBattlePhase phase = GuildBattlePhase.Idle;
        static DateTime eventStart;                 // 이번 대항전의 개전 시각
        static DateTime lastEventStart;             // 이미 처리한 개전 시각. 같은 일정을 두 번 열지 않는다
        static DateTime? manualStart;               // 운영자가 예약한 수동 개최의 개전 시각
        static bool manualControl;                  // 시험용 명령어로 단계를 넘기는 중이면 시각에 따른 자동 진행을 멈춘다
        static readonly HashSet<int> announced = new HashSet<int>();

        // 신청 순서. 앞에서 MaxGuilds개가 본선, 나머지가 예비.
        static readonly List<string> registered = new List<string>();
        // 신청 마감 시점의 길드원. 마감 뒤에 가입한 사람은 입장하지 못한다(용병 방지).
        static readonly Dictionary<string, HashSet<int>> roster = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        // 대기실에 들어온 순서. 인원 상한과 IP 중복을 "먼저 들어온 캐릭터" 기준으로 끊는다.
        static readonly Dictionary<int, long> waitingEnter = new Dictionary<int, long>();

        static GuildBattleMatch match;
        static DateTime returnAt;

        // 우승 길드. 다음 대항전이 개전할 때까지 유지한다.
        static string winnerGuild;
        static DateTime winnerSince;
        static readonly HashSet<int> winnerMembers = new HashSet<int>();

        public static GuildBattlePhase Phase { get { return phase; } }
        public static GuildBattleMatch Match { get { return match; } }

        #region 조회

        public static bool IsWaitingMap(string map)
        {
            return map == GuildBattleConfig.WaitingMap;
        }

        /// <summary>대항전장(경기 방식이 쓰는 맵)인지.</summary>
        public static bool IsBattleMap(string map)
        {
            var mode = Mode;
            return mode != null && map != null && mode.IsBattleMap(map);
        }

        /// <summary>대기실 또는 대항전장인지.</summary>
        public static bool IsEventMap(string map)
        {
            return IsWaitingMap(map) || IsBattleMap(map);
        }

        public static bool IsGM(Player player)
        {
            return player != null && Settings.GMS.Contains(player.Name);
        }

        /// <summary>길드의 수장인지. 이 컨텐츠에서는 수장만 신청·취소를 할 수 있다.</summary>
        public static bool IsLeader(Player player)
        {
            int position;
            return player != null && player.Guild != null
                && player.Guild.Member.TryGetValue(player.m_Serial, out position) && position == 0;
        }

        static BaseGuild FindGuild(string name)
        {
            return World.NewGuilds.Values.FirstOrDefault(xe => xe != null && string.Equals(xe.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        static int IndexOfRegistered(string guildName)
        {
            return registered.FindIndex(xe => string.Equals(xe, guildName, StringComparison.OrdinalIgnoreCase));
        }

        static string OrderText(int index)
        {
            return index < GuildBattleConfig.MaxGuilds
                ? string.Format("본선 {0}번", index + 1)
                : string.Format("예비 {0}번", index - GuildBattleConfig.MaxGuilds + 1);
        }

        /// <summary>
        /// 신청한 뒤부터 대항전이 끝날 때까지는 수장을 바꿀 수 없다.
        /// (막지 않으면 승리 조건 근처에 있는 길드원에게 수장을 넘길 수 있다)
        /// </summary>
        public static bool IsGuildLocked(BaseGuild guild)
        {
            if (guild == null)
                return false;
            lock (sync)
            {
                if (phase == GuildBattlePhase.Idle)
                    return false;
                if (match != null && match.TeamOf(guild) != null)
                    return true;
                return (phase == GuildBattlePhase.Registering || phase == GuildBattlePhase.Gathering)
                    && IndexOfRegistered(guild.Name) >= 0;
            }
        }

        /// <summary>우승 혜택 대상인지. 우승 길드에 지금도 속해 있고, 대항전 당시에도 길드원이었던 사람만 해당한다.</summary>
        public static bool IsPrizeMember(Player player)
        {
            if (player == null || player.Guild == null)
                return false;
            lock (sync)
            {
                return winnerGuild != null
                    && string.Equals(player.Guild.Name, winnerGuild, StringComparison.OrdinalIgnoreCase)
                    && winnerMembers.Contains((int)player.m_Serial);
            }
        }

        public static string WinnerGuild { get { lock (sync) return winnerGuild; } }

        /// <summary>일정과 신청 현황. NPC의 "현황"과 @대항전이 함께 쓴다.</summary>
        public static List<string> StatusLines()
        {
            var lines = new List<string>();
            lock (sync)
            {
                switch (phase)
                {
                    case GuildBattlePhase.Idle:
                        DateTime next;
                        if (NextStart(DateTime.Now, out next))
                            lines.Add(string.Format("다음 길드 대항전: {0} (신청은 당일 00:00부터)", next.ToString("M월 d일 HH:mm")));
                        else
                            lines.Add("예정된 길드 대항전이 없습니다.");
                        break;
                    case GuildBattlePhase.Registering:
                        lines.Add(string.Format("길드 대항전 신청 중. 마감 {0}, 개전 {1}",
                            eventStart.AddMinutes(-GuildBattleConfig.CloseBeforeMinutes).ToString("HH:mm"), eventStart.ToString("HH:mm")));
                        break;
                    case GuildBattlePhase.Gathering:
                        lines.Add(string.Format("길드 대항전 신청 마감. {0} 개전. 수장이 대기실에 없는 길드는 입장할 수 없습니다.", eventStart.ToString("HH:mm")));
                        break;
                    case GuildBattlePhase.Running:
                    case GuildBattlePhase.Ending:
                        lines.Add("길드 대항전이 진행 중입니다.");
                        if (match != null)
                            lines.Add("참가 길드: " + string.Join(", ", match.Teams.Select(xe => xe.Name).ToArray()));
                        break;
                }

                if (phase == GuildBattlePhase.Registering || phase == GuildBattlePhase.Gathering)
                {
                    if (registered.Count == 0)
                        lines.Add("신청한 길드가 없습니다.");
                    for (int i = 0; i < registered.Count; i++)
                        lines.Add(string.Format("{0}: {1}", OrderText(i), registered[i]));
                }

                if (winnerGuild != null)
                    lines.Add(string.Format("지난 우승 길드: {0}", winnerGuild));
            }
            return lines;
        }

        public static void SendStatus(Player player)
        {
            foreach (var line in StatusLines())
                Tell(player, line);
        }

        #endregion

        #region 참가 신청

        /// <summary>참가 신청. 결과 안내문을 돌려준다.</summary>
        public static string Register(Player player)
        {
            lock (sync)
            {
                if (phase != GuildBattlePhase.Registering)
                    return phase == GuildBattlePhase.Gathering
                        ? "신청이 마감되었습니다."
                        : "신청 기간이 아닙니다. 대항전 당일 00:00부터 받습니다.";
                if (player.Guild == null)
                    return "가입된 길드가 없습니다.";
                if (!IsLeader(player))
                    return "수장만 할 수 있습니다.";
                if (IsGM(player))
                    return "운영자 캐릭터가 수장인 길드는 신청할 수 없습니다.";
                if (GuildBattleConfig.MinGuildMembers > 0 && player.Guild.Member.Count < GuildBattleConfig.MinGuildMembers)
                    return string.Format("길드원이 {0}명 이상인 길드만 신청할 수 있습니다.", GuildBattleConfig.MinGuildMembers);

                int index = IndexOfRegistered(player.Guild.Name);
                if (index >= 0)
                    return string.Format("이미 신청했습니다. ({0})", OrderText(index));

                registered.Add(player.Guild.Name);
                Save();
                Log(string.Format("신청 {0} (수장 {1}, {2})", player.Guild.Name, player.Name, OrderText(registered.Count - 1)));
                return string.Format("{0}으로 신청되었습니다. 개전({1}) 때 수장이 대기실에 있어야 입장할 수 있습니다.",
                    OrderText(registered.Count - 1), eventStart.ToString("HH:mm"));
            }
        }

        /// <summary>신청 취소. 마감 전까지만 된다. 뒤 순번이 한 칸씩 당겨진다.</summary>
        public static string Cancel(Player player)
        {
            lock (sync)
            {
                if (player.Guild == null)
                    return "가입된 길드가 없습니다.";
                if (!IsLeader(player))
                    return "수장만 할 수 있습니다.";

                int index = IndexOfRegistered(player.Guild.Name);
                if (index < 0)
                    return "신청한 내역이 없습니다.";
                if (phase != GuildBattlePhase.Registering)
                    return "마감 뒤에는 취소할 수 없습니다.";

                registered.RemoveAt(index);
                Save();
                Log(string.Format("취소 {0} (수장 {1})", player.Guild.Name, player.Name));
                return "신청을 취소했습니다.";
            }
        }

        #endregion

        #region 대기실 출입

        /// <summary>
        /// @이동으로 맵을 옮기기 직전에 부른다. 대기실이 아니면 그대로 통과시킨다.
        /// 막을 때는 사유를 본인에게 알리고 false를 돌려준다.
        /// </summary>
        public static bool CheckGoto(Player player, string mapName)
        {
            if (!IsWaitingMap(mapName))
                return true;

            lock (sync)
            {
                if (IsGM(player))
                    return true;

                if (player.m_Channel != GuildBattleConfig.Channel)
                {
                    Tell(player, string.Format("길드 대항전은 {0}에서만 열립니다.", Settings.VillageName.ElementAt(GuildBattleConfig.Channel)));
                    return false;
                }
                if (phase != GuildBattlePhase.Registering && phase != GuildBattlePhase.Gathering)
                {
                    Tell(player, "지금은 대항전 대기실이 열려 있지 않습니다.");
                    return false;
                }
                if (FindSameIP(player) != null)
                {
                    Tell(player, "같은 IP의 캐릭터가 이미 참가 중입니다.");
                    return false;
                }

                waitingEnter[(int)player.m_Serial] = Server.tickcount.ElapsedMilliseconds;
                return true;
            }
        }

        /// <summary>같은 IP로 대기실이나 대항전장에 이미 들어가 있는 다른 캐릭터. 운영자는 대상이 아니다.</summary>
        static Player FindSameIP(Player player)
        {
            if (string.IsNullOrEmpty(player.IP))
                return null;
            return PlayerHandler.getSingleton().Total.Values.FirstOrDefault(xe =>
                xe != null && xe != player && xe.loggedIn && xe.IP == player.IP && !IsGM(xe)
                && xe.m_Channel == GuildBattleConfig.Channel && IsEventMap(xe.Map));
        }

        static List<Player> PlayersInWaitingRoom()
        {
            return PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null
                    && xe.m_Channel == GuildBattleConfig.Channel && IsWaitingMap(xe.Map))
                .ToList();
        }

        static long EnterTime(Player player)
        {
            long time;
            return waitingEnter.TryGetValue((int)player.m_Serial, out time) ? time : long.MaxValue;
        }

        /// <summary>
        /// 대기실이 닫혀 있을 때 안에 남은 사람을 마을로 내보낸다. (닫힌 뒤에 대기실에서 접속한 경우 등)
        /// 열려 있을 때는 들어온 순서 기록이 없는 사람(대기실에서 접속한 경우)을 지금 들어온 것으로 적는다.
        /// </summary>
        static void SweepWaitingRoom()
        {
            bool open = phase == GuildBattlePhase.Registering || phase == GuildBattlePhase.Gathering;
            foreach (var player in PlayersInWaitingRoom())
            {
                if (IsGM(player))
                    continue;
                if (!open)
                {
                    Tell(player, "대항전 대기실이 닫혔습니다. 마을로 이동합니다.");
                    SendToVillage(player);
                }
                else if (!waitingEnter.ContainsKey((int)player.m_Serial))
                    waitingEnter[(int)player.m_Serial] = Server.tickcount.ElapsedMilliseconds;
            }
            if (!open)
                waitingEnter.Clear();
        }

        public static void SendToVillage(Player player)
        {
            try
            {
                if (player != null && player.client != null)
                    player.client.HandleGo(GuildBattleConfig.ReturnGoName, true);
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattle SendToVillage({1}) : {2}", DateTime.Now, player.Name, e.Message);
            }
        }

        #endregion

        #region 일정

        static DateTime RegularStartOf(DateTime day)
        {
            return day.Date + GuildBattleConfig.RegularStartTime;
        }

        static bool IsRegularDay(DateTime day)
        {
            return GuildBattleConfig.RegularEnabled && day.DayOfWeek == DayOfWeek.Saturday && day.Day <= 7;
        }

        /// <summary>오늘 열어야 하는 대항전의 개전 시각. 이미 처리한 일정과 지나간 일정은 제외한다.</summary>
        static bool FindStartFor(DateTime now, out DateTime start)
        {
            var candidates = new List<DateTime>();
            if (manualStart.HasValue && manualStart.Value.Date == now.Date)
                candidates.Add(manualStart.Value);
            if (IsRegularDay(now))
                candidates.Add(RegularStartOf(now));

            foreach (var candidate in candidates.OrderBy(xe => xe))
            {
                if (candidate > now && candidate != lastEventStart)
                {
                    start = candidate;
                    return true;
                }
            }
            start = DateTime.MinValue;
            return false;
        }

        /// <summary>앞으로 열릴 가장 가까운 대항전의 개전 시각(안내용).</summary>
        static bool NextStart(DateTime now, out DateTime start)
        {
            var candidates = new List<DateTime>();
            if (manualStart.HasValue && manualStart.Value > now)
                candidates.Add(manualStart.Value);
            if (GuildBattleConfig.RegularEnabled)
            {
                for (int i = 0; i < 40; i++)
                {
                    DateTime day = now.Date.AddDays(i);
                    if (IsRegularDay(day) && RegularStartOf(day) > now && RegularStartOf(day) != lastEventStart)
                    {
                        candidates.Add(RegularStartOf(day));
                        break;
                    }
                }
            }
            if (candidates.Count == 0)
            {
                start = DateTime.MinValue;
                return false;
            }
            start = candidates.Min();
            return true;
        }

        /// <summary>서버 타이머가 1초마다 부른다.</summary>
        public static void Tick()
        {
            lock (sync)
            {
                EnsureLoaded();
                DateTime now = DateTime.Now;
                tickCount++;

                if (manualStart.HasValue && manualStart.Value <= now && phase == GuildBattlePhase.Idle)
                {
                    // 예약한 시각이 서버가 꺼져 있는 동안 지나갔다.
                    manualStart = null;
                    Save();
                }

                switch (phase)
                {
                    case GuildBattlePhase.Idle:
                        DateTime start;
                        if (FindStartFor(now, out start))
                            OpenRegistration(start, false);
                        break;

                    case GuildBattlePhase.Registering:
                        if (tickCount % 10 == 0)
                            PurgeMissingGuilds();
                        if (!manualControl)
                        {
                            AnnounceBefore(now, 60, string.Format("1시간 뒤 길드 대항전이 열립니다. {0} 대기실로 집결하세요. (@이동 {1})",
                                Settings.VillageName.ElementAt(GuildBattleConfig.Channel), GuildBattleConfig.WaitingGoName));
                            if (now >= eventStart.AddMinutes(-GuildBattleConfig.CloseBeforeMinutes))
                                CloseRegistration();
                        }
                        break;

                    case GuildBattlePhase.Gathering:
                        if (tickCount % 10 == 0)
                            PurgeMissingGuilds();
                        if (!manualControl)
                        {
                            AnnounceBefore(now, 10, "10분 뒤 길드 대항전이 개전합니다. 수장이 대기실에 없는 길드는 입장할 수 없습니다.");
                            if (now >= eventStart)
                                Begin();
                        }
                        break;

                    case GuildBattlePhase.Running:
                        if (Mode != null && match != null)
                            Mode.Tick(match, now);
                        if (phase == GuildBattlePhase.Running && match != null
                            && now >= match.StartedAt.AddMinutes(GuildBattleConfig.TimeLimitMinutes))
                        {
                            Broadcast("길드 대항전의 제한 시간이 끝났습니다.");
                            Finish(Mode != null ? Mode.TimeUp(match) : null);
                        }
                        break;

                    case GuildBattlePhase.Ending:
                        if (now >= returnAt)
                            Complete();
                        break;
                }

                if (tickCount % 5 == 0)
                {
                    SweepWaitingRoom();
                    GuildHuntingGround.Sweep();
                }

                // 우승 길드가 해체되면 혜택도 사라진다. (같은 이름으로 다시 만들어도 돌아오지 않는다)
                if (tickCount % 10 == 0 && winnerGuild != null)
                {
                    var guild = FindGuild(winnerGuild);
                    if (guild == null)
                    {
                        Log("우승 길드 해체로 혜택 소멸: " + winnerGuild);
                        winnerGuild = null;
                        winnerMembers.Clear();
                        Save();
                    }
                    else
                        PurgeLeftWinnerMembers(guild);
                }
            }
        }

        static void AnnounceBefore(DateTime now, int minutes, string message)
        {
            DateTime mark = eventStart.AddMinutes(-minutes);
            if (announced.Contains(minutes) || now < mark)
                return;
            announced.Add(minutes);
            // 서버를 늦게 켠 경우 한참 지난 안내는 내보내지 않는다.
            if (now < mark.AddMinutes(1))
                Broadcast(message);
        }

        static void OpenRegistration(DateTime start, bool manual)
        {
            phase = GuildBattlePhase.Registering;
            eventStart = start;
            manualControl = manual;
            registered.Clear();
            roster.Clear();
            announced.Clear();
            waitingEnter.Clear();
            match = null;
            Save();

            Broadcast(string.Format("길드 대항전 참가 신청을 시작합니다. 개전 {0}. {1} 대기실의 관리인에게 수장이 신청하세요. (@이동 {2})",
                start.ToString("M월 d일 HH:mm"), Settings.VillageName.ElementAt(GuildBattleConfig.Channel), GuildBattleConfig.WaitingGoName));
            Log("신청 시작. 개전 " + start.ToString(TimeFormat));
        }

        static void CloseRegistration()
        {
            if (phase != GuildBattlePhase.Registering)
                return;
            PurgeMissingGuilds();
            phase = GuildBattlePhase.Gathering;
            SnapshotRoster();
            Save();

            if (registered.Count == 0)
                Broadcast("길드 대항전 신청이 마감되었습니다. 신청한 길드가 없습니다.");
            else
            {
                Broadcast("길드 대항전 신청이 마감되었습니다. 본선: "
                    + string.Join(", ", registered.Take(GuildBattleConfig.MaxGuilds).ToArray()));
                if (registered.Count > GuildBattleConfig.MaxGuilds)
                    Broadcast("예비: " + string.Join(", ", registered.Skip(GuildBattleConfig.MaxGuilds).ToArray()));
            }
            Log("신청 마감. " + string.Join(", ", registered.ToArray()));
        }

        /// <summary>마감 시점의 길드원을 기록한다. 그 뒤에 가입한 사람은 입장 대상이 아니다.</summary>
        static void SnapshotRoster()
        {
            roster.Clear();
            foreach (var name in registered)
            {
                var guild = FindGuild(name);
                if (guild != null)
                    roster[name] = new HashSet<int>(guild.Member.Keys.Select(xe => (int)xe));
            }
        }

        /// <summary>
        /// 우승 길드를 탈퇴하거나 추방된 사람을 혜택 명단에서 지운다.
        /// 한 번 빠지면 다시 가입해도 돌아오지 않는다.
        /// </summary>
        static void PurgeLeftWinnerMembers(BaseGuild guild)
        {
            HashSet<int> current;
            try
            {
                current = new HashSet<int>(guild.Member.Keys.Select(xe => (int)xe));
            }
            catch (InvalidOperationException)
            {
                return;     // 길드원 목록이 바뀌는 중이었다. 다음 검사 때 다시 본다.
            }

            var left = winnerMembers.Where(xe => !current.Contains(xe)).ToList();
            if (left.Count == 0)
                return;
            foreach (var serial in left)
                winnerMembers.Remove(serial);
            Log(string.Format("우승 혜택 명단에서 제외(탈퇴·추방): {0}", string.Join(",", left.Select(xe => xe.ToString()).ToArray())));
            Save();
        }

        /// <summary>해체된 길드를 신청 목록에서 지운다.</summary>
        static void PurgeMissingGuilds()
        {
            int removed = registered.RemoveAll(xe => FindGuild(xe) == null);
            if (removed > 0)
                Save();
        }

        #endregion

        #region 개전과 종료

        /// <summary>개전. 입장 길드를 확정하고 경기 방식에 넘긴다.</summary>
        static void Begin()
        {
            if (phase != GuildBattlePhase.Registering && phase != GuildBattlePhase.Gathering)
                return;
            if (phase == GuildBattlePhase.Registering)
                CloseRegistration();        // 시험용 명령어로 마감 없이 바로 개전한 경우

            // 지난 우승 길드의 혜택은 다음 대항전이 개전할 때 끝난다.
            if (winnerGuild != null)
            {
                Log("우승 혜택 만료: " + winnerGuild);
                winnerGuild = null;
                winnerMembers.Clear();
            }
            lastEventStart = eventStart;
            if (manualStart.HasValue && manualStart.Value == eventStart)
                manualStart = null;

            var inRoom = PlayersInWaitingRoom().Where(xe => !IsGM(xe)).OrderBy(xe => EnterTime(xe)).ToList();
            var reasons = new Dictionary<int, string>();
            var newMatch = new GuildBattleMatch();
            newMatch.StartedAt = DateTime.Now;

            for (int i = 0; i < registered.Count && newMatch.Teams.Count < GuildBattleConfig.MaxGuilds; i++)
            {
                string name = registered[i];
                var guild = FindGuild(name);
                if (guild == null)
                    continue;

                var leader = inRoom.FirstOrDefault(xe => xe.Guild == guild && IsLeader(xe));
                if (leader == null)
                {
                    // 수장이 대기실에 없는 길드는 입장할 수 없다. 길드원이 와 있어도 마찬가지.
                    if (i < GuildBattleConfig.MaxGuilds)
                        Broadcast(string.Format("{0} 길드가 수장 부재로 제외되었습니다.", name));
                    foreach (var member in inRoom.Where(xe => xe.Guild == guild))
                        reasons[(int)member.m_Serial] = "수장이 대기실에 없어 길드가 입장하지 못했습니다.";
                    Log("수장 부재로 제외: " + name);
                    continue;
                }

                if (i >= GuildBattleConfig.MaxGuilds)
                    Broadcast(string.Format("예비 {0}번 {1} 길드가 참가합니다.", i - GuildBattleConfig.MaxGuilds + 1, name));

                var team = new GuildBattleTeam();
                team.Guild = guild;
                team.Leader = leader.m_Serial;
                team.Members.Add(leader.m_Serial);
                foreach (var serial in guild.Member.Keys)
                    team.GuildMembersAtStart.Add((int)serial);

                HashSet<int> snapshot;
                roster.TryGetValue(name, out snapshot);
                var ips = new HashSet<string>();
                if (!string.IsNullOrEmpty(leader.IP))
                    ips.Add(leader.IP);

                foreach (var member in inRoom.Where(xe => xe.Guild == guild && xe != leader))
                {
                    if (snapshot != null && !snapshot.Contains((int)member.m_Serial))
                        reasons[(int)member.m_Serial] = "신청 마감 뒤에 가입한 길드원은 입장할 수 없습니다.";
                    else if (!string.IsNullOrEmpty(member.IP) && ips.Contains(member.IP))
                        reasons[(int)member.m_Serial] = "같은 IP의 캐릭터가 이미 참가 중입니다.";
                    else if (GuildBattleConfig.MaxPlayersPerGuild > 0 && team.Members.Count >= GuildBattleConfig.MaxPlayersPerGuild)
                        reasons[(int)member.m_Serial] = string.Format("길드당 {0}명까지 입장할 수 있습니다. (대기실에 먼저 들어온 순서)", GuildBattleConfig.MaxPlayersPerGuild);
                    else
                    {
                        team.Members.Add(member.m_Serial);
                        if (!string.IsNullOrEmpty(member.IP))
                            ips.Add(member.IP);
                    }
                }
                newMatch.Teams.Add(team);
            }

            // 다른 길드 사이에서도 같은 IP는 한 캐릭터만 남긴다. (대기실에 먼저 들어온 캐릭터 우선)
            var usedIps = new HashSet<string>();
            foreach (var player in inRoom)
            {
                var team = newMatch.TeamOf(player);
                if (team == null || string.IsNullOrEmpty(player.IP))
                    continue;
                if (usedIps.Add(player.IP))
                    continue;
                if (player.m_Serial == team.Leader)
                    continue;       // 수장이 빠지면 길드 전체가 무효가 되므로 수장은 남긴다
                team.Members.Remove(player.m_Serial);
                reasons[(int)player.m_Serial] = "같은 IP의 캐릭터가 이미 참가 중입니다.";
            }

            // 진영은 무작위로 배정한다.
            var slots = Enumerable.Range(0, newMatch.Teams.Count).OrderBy(xe => random.Next()).ToList();
            for (int i = 0; i < newMatch.Teams.Count; i++)
                newMatch.Teams[i].Slot = slots[i];

            // 입장하지 못한 사람은 사유를 듣고 마을로 나간다.
            foreach (var player in inRoom.Where(xe => !newMatch.IsParticipant(xe)))
            {
                string reason;
                if (!reasons.TryGetValue((int)player.m_Serial, out reason))
                    reason = "이번 대항전의 입장 길드가 아닙니다.";
                Tell(player, reason + " 마을로 이동합니다.");
                SendToVillage(player);
            }

            if (newMatch.Teams.Count == 0)
            {
                Broadcast("입장한 길드가 없어 이번 길드 대항전은 무산되었습니다.");
                Log("무산: 입장 길드 없음");
                ResetToIdle();
                return;
            }
            if (Mode == null)
            {
                Broadcast("길드 대항전의 경기 방식이 준비되지 않아 진행할 수 없습니다.");
                Log("진행 불가: 경기 방식 없음");
                foreach (var player in newMatch.OnlineParticipants())
                    SendToVillage(player);
                ResetToIdle();
                return;
            }

            match = newMatch;
            phase = GuildBattlePhase.Running;
            Save();

            if (match.Teams.Count == 1)
                Broadcast(string.Format("이번 길드 대항전은 {0} 길드의 단독 도전으로 진행됩니다.", match.Teams[0].Name));
            else
                Broadcast("길드 대항전이 개전했습니다. 참가 길드: " + string.Join(", ", match.Teams.Select(xe => xe.Name).ToArray()));
            Log(string.Format("개전({0}). {1}", Mode.Name,
                string.Join(" / ", match.Teams.Select(xe => string.Format("{0}:{1}명", xe.Name, xe.Members.Count)).ToArray())));

            Mode.Start(match);
        }

        /// <summary>
        /// 경기를 끝낸다. 경기 방식이 승자를 정했을 때 부른다. winner가 null이면 승자 없음.
        /// 운영자 명령어에서는 승자를 넘기지 않는다.
        /// </summary>
        public static void Finish(BaseGuild winner)
        {
            lock (sync)
            {
                if (phase != GuildBattlePhase.Running || match == null)
                    return;

                if (winner != null && match.TeamOf(winner) != null)
                {
                    var team = match.TeamOf(winner);
                    var leader = PlayerHandler.getSingleton().Total.Values.FirstOrDefault(xe => xe != null && xe.m_Serial == team.Leader);
                    winnerGuild = winner.Name;
                    winnerSince = DateTime.Now;
                    winnerMembers.Clear();
                    // 혜택은 대항전 당시(개전 시점)의 길드원에게만 준다. 그 뒤에 가입한 사람은 해당하지 않는다.
                    foreach (var serial in team.GuildMembersAtStart)
                        winnerMembers.Add(serial);

                    Broadcast(string.Format("{0} 길드가 길드 대항전에서 우승했습니다. 수장: {1}", winner.Name, leader != null ? leader.Name : "-"));
                    Log("우승: " + winner.Name);
                }
                else
                {
                    Broadcast("이번 길드 대항전은 승자 없이 끝났습니다.");
                    Log("승자 없음");
                }

                phase = GuildBattlePhase.Ending;
                returnAt = DateTime.Now.AddSeconds(GuildBattleConfig.ReturnDelaySeconds);
                Save();
            }
        }

        /// <summary>
        /// @대항전포기. 수장만 할 수 있다. 그 길드는 탈락하고 길드원은 마을로 돌아간다.
        /// 남은 길드가 없으면 승자 없이 끝난다. 한 길드만 남아도 승리 조건은 채워야 한다.
        /// </summary>
        public static void Forfeit(Player player)
        {
            lock (sync)
            {
                if (phase != GuildBattlePhase.Running || match == null)
                {
                    Tell(player, "진행 중인 대항전이 없습니다.");
                    return;
                }
                var team = match.TeamOf(player);
                if (team == null)
                    return;
                if (player.m_Serial != team.Leader)
                {
                    Tell(player, "수장만 할 수 있습니다.");
                    return;
                }

                match.Teams.Remove(team);
                GuildBattleRules.RemoveTeam(team);
                Broadcast(string.Format("{0} 길드가 길드 대항전을 포기했습니다.", team.Name));
                Log("포기: " + team.Name);
                if (match.Teams.Count == 0)
                    Finish(null);
            }
        }

        /// <summary>운영자 전용 @이동 대항전장. 운영자가 아니면 false(일반 이동 명령어로 넘어간다).</summary>
        public static bool GMEnter(Player player)
        {
            if (!IsGM(player))
                return false;
            if (Mode == null)
                Tell(player, "경기 방식이 없습니다.");
            else
                Mode.GMEnter(player);
            return true;
        }

        /// <summary>대항전장을 정리하고 참가자를 마을로 돌려보낸다.</summary>
        static void Complete()
        {
            var finished = match;
            var mode = Mode;
            if (finished != null && mode != null)
            {
                try { mode.Cleanup(finished); }
                catch (Exception e) { Console.WriteLine("[{0}] GuildBattle Cleanup : {1}", DateTime.Now, e); }

                foreach (var player in finished.OnlineParticipants().Where(xe => mode.IsBattleMap(xe.Map)))
                    SendToVillage(player);
            }
            ResetToIdle();
        }

        static void ResetToIdle()
        {
            phase = GuildBattlePhase.Idle;
            manualControl = false;
            match = null;
            registered.Clear();
            roster.Clear();
            announced.Clear();
            Save();
            SweepWaitingRoom();
        }

        #endregion

        #region 운영자 명령어

        /// <summary>
        /// #대항전 [상태|개최 월-일 시:분|개최취소|중지]. 시험 서버에서는 [신청시작|마감|개전]도 된다.
        /// 승자를 지정하는 명령어는 없다. 진행 명령어는 모두 전체 공지와 로그가 남는다.
        /// </summary>
        public static void HandleGMCommand(Player gm, string[] args)
        {
            string sub = args.Length > 1 ? args[1] : "상태";
            lock (sync)
            {
                EnsureLoaded();
                switch (sub)
                {
                    case "상태":
                        foreach (var line in StatusLines())
                            Tell(gm, line);
                        Tell(gm, string.Format("단계 {0}, 대기실 {1}명, 경기 방식 {2}{3}", phase,
                            PlayersInWaitingRoom().Count, Mode != null ? Mode.Name : "없음",
                            manualStart.HasValue ? ", 수동 개최 예약 " + manualStart.Value.ToString("M월 d일 HH:mm") : ""));
                        if (match != null)
                            foreach (var team in match.Teams)
                                Tell(gm, string.Format("{0}: 입장 {1}명, 접속 {2}명", team.Name, team.Members.Count, match.OnlineMembers(team).Count));
                        break;

                    case "개최":
                        GMSchedule(gm, args);
                        break;

                    case "개최취소":
                        if (!manualStart.HasValue)
                            Tell(gm, "예약된 수동 개최가 없습니다.");
                        else if (phase != GuildBattlePhase.Idle && eventStart == manualStart.Value)
                            Tell(gm, "이미 신청을 받고 있습니다. #대항전 중지 로 세우세요.");
                        else
                        {
                            Log(string.Format("운영자 {0}: 수동 개최 취소 ({1})", gm.Name, manualStart.Value.ToString(TimeFormat)));
                            Broadcast(string.Format("{0}로 예정되었던 길드 대항전이 취소되었습니다.", manualStart.Value.ToString("M월 d일 HH:mm")));
                            manualStart = null;
                            Save();
                        }
                        break;

                    case "중지":
                        if (phase == GuildBattlePhase.Idle)
                            Tell(gm, "진행 중인 대항전이 없습니다.");
                        else
                        {
                            Log(string.Format("운영자 {0}: 중지 (단계 {1})", gm.Name, phase));
                            Broadcast("운영자가 길드 대항전을 중지했습니다.");
                            Abort();
                        }
                        break;

                    case "신청시작":
                    case "마감":
                    case "개전":
                        if (!GuildBattleConfig.TestCommands)
                        {
                            Tell(gm, "시험 서버에서만 쓸 수 있는 명령어입니다.");
                            break;
                        }
                        Log(string.Format("운영자 {0}: 시험 명령어 {1}", gm.Name, sub));
                        if (sub == "신청시작")
                        {
                            if (phase != GuildBattlePhase.Idle)
                                Tell(gm, "이미 진행 중입니다.");
                            else
                                OpenRegistration(DateTime.Now.AddHours(1), true);
                        }
                        else if (sub == "마감")
                        {
                            if (phase != GuildBattlePhase.Registering)
                                Tell(gm, "신청을 받는 중이 아닙니다.");
                            else
                            {
                                manualControl = true;
                                CloseRegistration();
                            }
                        }
                        else
                        {
                            if (phase != GuildBattlePhase.Registering && phase != GuildBattlePhase.Gathering)
                                Tell(gm, "신청을 받거나 집결 중일 때만 개전할 수 있습니다.");
                            else
                                Begin();
                        }
                        break;

                    default:
                        Tell(gm, "#대항전 [상태 | 개최 월-일 시:분 | 개최취소 | 중지]");
                        break;
                }
            }
        }

        static void GMSchedule(Player gm, string[] args)
        {
            DateTime day, time;
            if (args.Length != 4
                || !DateTime.TryParseExact(args[2], new[] { "M-d", "MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out day)
                || !DateTime.TryParseExact(args[3], new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
            {
                Tell(gm, "#대항전 개최 [월-일] [시:분]   예) #대항전 개최 12-13 19:00");
                return;
            }

            DateTime now = DateTime.Now;
            DateTime start = new DateTime(now.Year, day.Month, day.Day, time.Hour, time.Minute, 0);
            if (start <= now)
                start = start.AddYears(1);

            if (phase != GuildBattlePhase.Idle)
                Tell(gm, "진행 중인 대항전이 끝난 뒤에 예약하세요.");
            else if (start < now.AddMinutes(GuildBattleConfig.CloseBeforeMinutes + 5))
                Tell(gm, string.Format("개전 시각은 지금부터 {0}분 뒤 이후여야 합니다.", GuildBattleConfig.CloseBeforeMinutes + 5));
            else
            {
                manualStart = start;
                Save();
                Log(string.Format("운영자 {0}: 수동 개최 예약 {1}", gm.Name, start.ToString(TimeFormat)));
                Broadcast(string.Format("{0}에 길드 대항전이 열립니다. 신청은 당일 00:00부터 받습니다.", start.ToString("M월 d일 HH:mm")));
            }
        }

        /// <summary>진행 중인 대항전을 세운다. 승자 없음.</summary>
        static void Abort()
        {
            if (phase == GuildBattlePhase.Running)
            {
                Finish(null);
                Complete();
            }
            else if (phase == GuildBattlePhase.Ending)
                Complete();
            else
            {
                lastEventStart = eventStart;
                if (manualStart.HasValue && manualStart.Value == eventStart)
                    manualStart = null;
                ResetToIdle();
            }
        }

        #endregion

        #region 안내와 로그

        public static void Tell(Player player, string message)
        {
            if (player != null && player.client != null)
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, message).Compile());
        }

        /// <summary>전체 공지.</summary>
        public static void Broadcast(string message)
        {
            World.SendToAll(new QueDele("all", new UpdateChatBox(0x80, 0x03, 384, "[대항전] " + message).Compile()));
        }

        static readonly object logLock = new object();
        public static void Log(string line)
        {
            try
            {
                lock (logLock)
                {
                    string path = Settings.LogPath + DateTime.Now.ToString("yyyyMMdd") + "\\";
                    if (!Directory.Exists(path))
                        Directory.CreateDirectory(path);
                    using (var sw = new StreamWriter(path + DateTime.Now.ToString("yyyyMMdd") + "_Log_GuildBattle.txt", true))
                        sw.WriteLine(DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss] ") + line);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattle Log Err : {1}", DateTime.Now, e.Message);
            }
        }

        #endregion

        #region 저장

        // 신청 내역은 바뀔 때마다 바로 쓴다. 대항전 당일에 서버를 재시작해도 신청이 유지된다.
        // 진행 중(Running/Ending)인 판은 저장하지 않는다. 도중에 서버가 꺼지면 그 판은 승자 없음이다.
        static void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("last," + lastEventStart.ToString(TimeFormat));
                if (manualStart.HasValue)
                    sb.AppendLine("manual," + manualStart.Value.ToString(TimeFormat));
                if ((phase == GuildBattlePhase.Registering || phase == GuildBattlePhase.Gathering) && !manualControl)
                {
                    sb.AppendLine(string.Format("event,{0},{1}", phase, eventStart.ToString(TimeFormat)));
                    foreach (var name in registered)
                        sb.AppendLine("reg," + name);
                    foreach (var entry in roster)
                        sb.AppendLine("roster," + entry.Key + "," + string.Join(",", entry.Value.Select(xe => xe.ToString()).ToArray()));
                }
                if (winnerGuild != null)
                {
                    sb.AppendLine(string.Format("winner,{0},{1}", winnerGuild, winnerSince.ToString(TimeFormat)));
                    sb.AppendLine("winnermember," + string.Join(",", winnerMembers.Select(xe => xe.ToString()).ToArray()));
                }
                File.WriteAllText(GuildBattleConfig.SaveFile, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattle Save Err : {1}", DateTime.Now, e.Message);
            }
        }

        static DateTime ParseTime(string text)
        {
            return DateTime.ParseExact(text, TimeFormat, CultureInfo.InvariantCulture);
        }

        static void EnsureLoaded()
        {
            if (loaded)
                return;
            loaded = true;

            if (!File.Exists(GuildBattleConfig.SaveFile))
                return;

            int lineNo = 0;
            foreach (string raw in File.ReadAllLines(GuildBattleConfig.SaveFile, Encoding.UTF8))
            {
                lineNo++;
                try
                {
                    string[] line = raw.Split(',');
                    switch (line[0])
                    {
                        case "last":
                            lastEventStart = ParseTime(line[1]);
                            break;
                        case "manual":
                            manualStart = ParseTime(line[1]);
                            break;
                        case "event":
                            phase = (GuildBattlePhase)Enum.Parse(typeof(GuildBattlePhase), line[1]);
                            eventStart = ParseTime(line[2]);
                            break;
                        case "reg":
                            registered.Add(line[1]);
                            break;
                        case "roster":
                            roster[line[1]] = new HashSet<int>(line.Skip(2).Where(xe => xe.Length > 0).Select(xe => Convert.ToInt32(xe)));
                            break;
                        case "winner":
                            winnerGuild = line[1];
                            winnerSince = ParseTime(line[2]);
                            break;
                        case "winnermember":
                            foreach (var serial in line.Skip(1).Where(xe => xe.Length > 0))
                                winnerMembers.Add(Convert.ToInt32(serial));
                            break;
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("[{0}] GuildBattle Load Err line {1} ({2}) : {3}", DateTime.Now, lineNo, raw, e.Message);
                }
            }

            // 서버가 꺼져 있는 동안 개전 시각이 지나갔으면 그 대항전은 무산이다.
            if (phase != GuildBattlePhase.Idle && eventStart <= DateTime.Now)
            {
                Log("무산: 개전 시각에 서버가 꺼져 있었음 (" + eventStart.ToString(TimeFormat) + ")");
                lastEventStart = eventStart;
                if (manualStart.HasValue && manualStart.Value == eventStart)
                    manualStart = null;
                phase = GuildBattlePhase.Idle;
                registered.Clear();
                roster.Clear();
                Save();
            }
            // 우승 길드가 그 사이에 해체되었으면 혜택도 사라진다.
            if (winnerGuild != null && FindGuild(winnerGuild) == null)
            {
                winnerGuild = null;
                winnerMembers.Clear();
                Save();
            }
        }

        #endregion
    }
}
