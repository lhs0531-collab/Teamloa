using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.guildbattle
{
    /// <summary>
    /// 대항전장 안에서 적용되는 공통 규칙. 경기 방식(드래곤 쟁탈, 길드석 공성)이 함께 쓴다.
    /// 길드 색, 대인공격 자동 전환, 같은 길드 보호, 세이프존, 진영 부활, 금지 마법·명령어,
    /// 턴 속성·이웃마을 미적용, 운영자 관전 제한.
    /// 기존 코드에서는 여기의 함수를 한 줄씩 불러 확인한다. 대항전이 없을 때는 모두 바로 통과한다.
    /// </summary>
    public static class GuildBattleRules
    {
        public class Options
        {
            public int Channel;
            public string Map;
            /// <summary>진영 위치. 진영 번호(GuildBattleTeam.Slot) 순서.</summary>
            public Point2D[] Camps;
            /// <summary>세이프존: 진영 중심에서 사방 몇 칸. 5면 11 × 11.</summary>
            public int SafeRadius = 5;
            /// <summary>죽은 뒤 진영에서 움직일 수 없는 시간.</summary>
            public int RespawnDelayMs = 10 * 1000;
            /// <summary>부활 대기가 끝난 뒤 공격할 수도 맞을 수도 없는 시간.</summary>
            public int ProtectMs = 0;
            /// <summary>유저와 싸운 뒤 이 시간 동안은 세이프존에 들어와도 대인공격이 꺼지지 않는다.</summary>
            public int CombatGraceMs = 5 * 1000;
            public HashSet<string> BannedSpells = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        public class Fighter
        {
            public GuildBattleTeam Team;
            public string Name;
            public bool SavedPK;
            public bool SafeShown;
            public long LastCombat;
            public long LockUntil;
            public long ProtectUntil;
            public int LastHitBy;
            public long LastHitAt;
            public long LastLockNotice;
        }

        static volatile bool active;
        static Options opt;
        static GuildBattleMatch match;
        static readonly ConcurrentDictionary<int, Fighter> fighters = new ConcurrentDictionary<int, Fighter>();

        /// <summary>대항전장에서 줍기 키를 눌렀을 때. 경기 방식이 넣는다.</summary>
        public static Action<Player> PickupHandler;
        /// <summary>유저가 유저에게 죽었을 때(죽인 팀, 죽은 팀). 죽인 사람을 알 수 없으면 죽인 팀은 null.</summary>
        public static Action<GuildBattleTeam, GuildBattleTeam> Killed;

        // 대항전장에서 막는 유저 명령어. @이동은 HandleGo에서 따로 막는다.
        static readonly HashSet<string> blockedCommands = new HashSet<string>()
        {
            "@이동", "@출두", "@대인공격", "@교환", "@길드사냥터",
        };

        static long Now { get { return Server.tickcount.ElapsedMilliseconds; } }

        public static bool Active { get { return active; } }

        #region 시작과 끝

        public static void Begin(GuildBattleMatch newMatch, Options options)
        {
            fighters.Clear();
            match = newMatch;
            opt = options;
            active = true;
        }

        /// <summary>참가자를 자기 진영으로 옮기고 대항전장 상태를 입힌다. 개전할 때와 끊겼다가 다시 접속했을 때 쓴다.</summary>
        public static void Enter(Player player, GuildBattleTeam team)
        {
            if (!active || player == null || player.client == null || team == null)
                return;

            var fighter = fighters.GetOrAdd((int)player.m_Serial, key => new Fighter { Team = team, SavedPK = player.PK });
            fighter.Name = player.Name;

            // 은신을 풀고 소환수를 없앤다. (대항전장에서는 둘 다 쓸 수 없다)
            bool hidden = false;
            foreach (var old in player.m_Buffs.Where(xe => xe.Value is script.spells.Transparency).ToList())
            {
                script.spells.Spell removed;
                player.m_Buffs.TryRemove(old.Key, out removed);
                hidden = true;
            }
            if (hidden)
            {
                player.SpellHide = 0;
                player.RefreshTransparency();
            }
            player.ActiveSummon = null;

            MoveToCamp(player, team);

            // 진영(세이프존) 안에서 시작하므로 대인공격은 꺼진 상태다. 밖으로 나가면 Tick이 켠다.
            fighter.SafeShown = true;
            player.PK = false;
            player.Color = ColorOf(team.Slot);

            // 턴 속성·이웃마을이 빠져 최대치가 달라졌다. 새 최대치로 가득 채운다.
            player.HPCur = player.HP;
            player.MPCur = player.MP;
            player.client.SendPacket(new UpdateCharStats(player).Compile());
            if (hidden)
                World.SendToAll(new QueDele(player.m_Channel, player.Map, new SetObjectEffects(player).Compile()));

            GuildBattleManager.Tell(player, string.Format("우리 길드는 {0}입니다. {1} 진영에서 시작합니다.", ColorName(team.Slot), team.Slot + 1));
            GuildBattleManager.Tell(player, "대항전에서는 턴 속성과 이웃마을 능력치 감소가 적용되지 않습니다. 진영 밖에서는 대인공격이 자동으로 켜집니다.");
        }

        static void MoveToCamp(Player player, GuildBattleTeam team)
        {
            Point2D camp = opt.Camps[team.Slot];
            Point2D spot = null;
            for (int tries = 0; tries < 30 && spot == null; tries++)
            {
                spot = model.Map.SpawnPointFixed(opt.Channel, opt.Map, camp.X, camp.Y, 2);
                if (spot != null && !model.Map.SameRegion(opt.Channel, opt.Map, camp, spot))
                    spot = null;
            }
            if (spot == null)
                spot = camp;

            player.m_Loc = new Point2D(spot.X, spot.Y);
            player.Map = opt.Map;
        }

        /// <summary>한 팀을 내보낸다(포기).</summary>
        public static void RemoveTeam(GuildBattleTeam team)
        {
            foreach (var entry in fighters.Where(xe => xe.Value.Team == team).ToList())
            {
                Fighter removed;
                fighters.TryRemove(entry.Key, out removed);
                var player = FindOnline(entry.Key);
                if (player != null)
                    Leave(player, entry.Value);
            }
        }

        /// <summary>경기가 끝났다. 참가자를 마을로 돌려보내고 상태를 되돌린다.</summary>
        public static void End()
        {
            if (!active)
                return;
            var list = fighters.ToList();
            var options = opt;
            active = false;         // 이 뒤로는 능력치 계산이 평소대로 돌아간다
            fighters.Clear();

            foreach (var entry in list)
            {
                var player = FindOnline(entry.Key);
                if (player != null)
                    Leave(player, entry.Value);
            }

            // 관전하던 운영자도 내보낸다.
            foreach (var gm in PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null && xe.m_Channel == options.Channel && xe.Map == options.Map).ToList())
                GuildBattleManager.SendToVillage(gm);

            match = null;
        }

        static void Leave(Player player, Fighter fighter)
        {
            try
            {
                if (opt != null && player.m_Channel == opt.Channel && player.Map == opt.Map)
                    GuildBattleManager.SendToVillage(player);
                player.PK = fighter.SavedPK;
                player.Color = player.PKCount >= Settings.PKRedCount ? Color.Red : Color.None;
                if (player.HPCur > player.HP)
                    player.HPCur = player.HP;
                if (player.MPCur > player.MP)
                    player.MPCur = player.MP;
                player.client.SendPacket(new UpdateCharStats(player).Compile());
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattle Leave({1}) : {2}", DateTime.Now, player.Name, e.Message);
            }
        }

        /// <summary>접속했을 때. 진행 중인 대항전의 참가자면 자기 진영으로 돌려보낸다.</summary>
        public static void OnLogin(Player player)
        {
            if (!active || player == null)
                return;
            Fighter fighter;
            if (fighters.TryGetValue((int)player.m_Serial, out fighter) && match != null && match.Teams.Contains(fighter.Team))
                Enter(player, fighter.Team);
        }

        #endregion

        #region 조회

        static Player FindOnline(int serial)
        {
            return PlayerHandler.getSingleton().Total.Values
                .FirstOrDefault(xe => xe != null && xe.loggedIn && xe.client != null && (int)xe.m_Serial == serial);
        }

        public static bool InBattle(Player player)
        {
            return active && player != null && player.m_Channel == opt.Channel && player.Map == opt.Map;
        }

        static Fighter FighterOf(Player player)
        {
            Fighter fighter;
            return player != null && fighters.TryGetValue((int)player.m_Serial, out fighter) ? fighter : null;
        }

        /// <summary>대항전장 안에 있는 참가자의 팀. 참가자가 아니거나(운영자 등) 대항전장 밖이면 null.</summary>
        public static GuildBattleTeam TeamOf(Player player)
        {
            if (!InBattle(player))
                return null;
            var fighter = FighterOf(player);
            return fighter != null ? fighter.Team : null;
        }

        /// <summary>대항전장 안의 참가자인지. 이동·버리기·명령어 제한 대상.</summary>
        public static bool IsRestricted(Player player)
        {
            return InBattle(player) && FighterOf(player) != null;
        }

        /// <summary>죽어서 부활을 기다리는 중인지.</summary>
        public static bool IsLocked(Player player)
        {
            var fighter = FighterOf(player);
            return fighter != null && Now < fighter.LockUntil;
        }

        static Color ColorOf(int slot)
        {
            switch (slot)
            {
                case 0: return Color.Red;
                case 1: return Color.Blue;
                case 2: return Color.Green;
                default: return Color.None;
            }
        }

        static string ColorName(int slot)
        {
            switch (slot)
            {
                case 0: return "빨강";
                case 1: return "파랑";
                case 2: return "초록";
                default: return "기본색";
            }
        }

        static bool InSquare(Point2D center, int x, int y)
        {
            return Math.Abs(center.X - x) <= opt.SafeRadius && Math.Abs(center.Y - y) <= opt.SafeRadius;
        }

        static bool InOwnSafeZone(Fighter fighter, Point2D loc)
        {
            return loc != null && InSquare(opt.Camps[fighter.Team.Slot], loc.X, loc.Y);
        }

        /// <summary>
        /// 대인공격이 꺼진 상태인지. 자기 진영 세이프존 안에 있고, 유저와 싸운 지 일정 시간이 지났어야 한다.
        /// (한 칸 나와 때리고 바로 들어가 숨는 것을 막는다)
        /// </summary>
        static bool IsSafe(Fighter fighter, Player player)
        {
            return InOwnSafeZone(fighter, player.Loc) && Now - fighter.LastCombat >= opt.CombatGraceMs;
        }

        #endregion

        #region 전투

        /// <summary>
        /// 유저가 유저를 공격할 때 맨 먼저 확인한다. 막아야 하면 true.
        /// 대항전장 밖의 싸움은 건드리지 않는다.
        /// </summary>
        public static bool BlocksPvP(Player attacker, Player victim)
        {
            if (!active)
                return false;
            bool attackerIn = InBattle(attacker), victimIn = InBattle(victim);
            if (!attackerIn && !victimIn)
                return false;
            if (!attackerIn || !victimIn)
                return true;

            var a = FighterOf(attacker);
            var v = FighterOf(victim);
            // 참가자가 아닌 사람(운영자)은 때릴 수도 맞을 수도 없다.
            if (a == null || v == null)
                return true;
            // 같은 길드는 서로 맞지 않는다. 범위 마법도 마찬가지.
            if (a.Team == v.Team)
                return true;

            long now = Now;
            if (now < a.ProtectUntil || now < v.ProtectUntil)
                return true;
            if (IsSafe(a, attacker) || IsSafe(v, victim))
                return true;

            a.LastCombat = now;
            v.LastCombat = now;
            v.LastHitBy = (int)attacker.m_Serial;
            v.LastHitAt = now;
            return false;
        }

        /// <summary>몬스터가 대상으로 잡지 않는 유저인지. 관전 중인 운영자, 세이프존 안의 참가자, 부활 대기 중인 참가자.</summary>
        public static bool IsUntargetable(Player player)
        {
            if (!active || !InBattle(player))
                return false;
            var fighter = FighterOf(player);
            if (fighter == null)
                return true;
            return InOwnSafeZone(fighter, player.Loc) || Now < fighter.ProtectUntil;
        }

        /// <summary>
        /// 체력이 0이 되었을 때. 대항전장의 참가자면 자기 진영에서 부활시키고 true를 돌려준다.
        /// (골드·아이템을 떨구지 않고 휴게실로 가지 않는다)
        /// </summary>
        public static bool HandleDeath(Player player)
        {
            if (!active || !InBattle(player))
                return false;
            var fighter = FighterOf(player);
            if (fighter == null)
                return false;

            long now = Now;
            GuildBattleTeam killerTeam = null;
            Fighter killer;
            if (now - fighter.LastHitAt <= 10 * 1000 && fighters.TryGetValue(fighter.LastHitBy, out killer))
            {
                killerTeam = killer.Team;
                if (killer.Name != null)
                    GuildBattleManager.Tell(player, string.Format("{0}님에게 죽임을 당했습니다.", killer.Name));
            }
            fighter.LastHitAt = 0;
            fighter.LockUntil = now + opt.RespawnDelayMs;
            fighter.ProtectUntil = fighter.LockUntil + opt.ProtectMs;
            fighter.LastCombat = 0;
            fighter.SafeShown = true;

            try
            {
                MoveToCamp(player, fighter.Team);
                player.PK = false;
                player.MPCur = player.MP;
                GuildBattleManager.Tell(player, string.Format("진영에서 부활했습니다. {0}초 뒤에 움직일 수 있습니다.", opt.RespawnDelayMs / 1000));

                var handler = Killed;
                if (handler != null)
                    handler(killerTeam, fighter.Team);
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattle HandleDeath({1}) : {2}", DateTime.Now, player.Name, e);
            }
            return true;
        }

        #endregion

        #region 이동·마법·명령어 제한

        /// <summary>걸어서 (x, y)로 갈 수 있는지. 부활 대기 중에는 움직일 수 없고, 남의 진영 세이프존에는 들어갈 수 없다.</summary>
        public static bool CanWalk(Player player, int x, int y)
        {
            if (!active || !InBattle(player))
                return true;
            var fighter = FighterOf(player);
            if (fighter == null)
                return true;        // 운영자는 어디든 다닌다

            long now = Now;
            if (now < fighter.LockUntil)
            {
                if (now - fighter.LastLockNotice > 2000)
                {
                    fighter.LastLockNotice = now;
                    GuildBattleManager.Tell(player, string.Format("{0}초 뒤에 움직일 수 있습니다.", (fighter.LockUntil - now) / 1000 + 1));
                }
                return false;
            }

            for (int slot = 0; slot < opt.Camps.Length; slot++)
            {
                if (slot == fighter.Team.Slot)
                    continue;
                if (InSquare(opt.Camps[slot], x, y))
                    return false;
            }
            return true;
        }

        public static bool IsSpellBanned(Player player, string spellName)
        {
            if (!active || !InBattle(player))
                return false;
            // 운영자는 대항전장에서 어떤 마법도 쓸 수 없다.
            if (FighterOf(player) == null)
                return true;
            if (IsLocked(player))
                return true;
            return opt.BannedSpells.Contains(spellName);
        }

        public static bool BlocksCommand(Player player, string command)
        {
            if (!IsRestricted(player) || !blockedCommands.Contains(command))
                return false;
            GuildBattleManager.Tell(player, "대항전장에서는 사용할 수 없는 명령어입니다.");
            return true;
        }

        /// <summary>대항전장에서 쓸 수 없는 아이템인지. 마을 티켓처럼 맵을 벗어나는 것.</summary>
        public static bool BlocksItemUse(Player player, script.item.Item item)
        {
            if (!InBattle(player) || item == null)
                return false;
            string type = item.GetType().Name;
            if (type.IndexOf("Ticket", StringComparison.OrdinalIgnoreCase) < 0 && type.IndexOf("티켓", StringComparison.Ordinal) < 0)
                return false;
            GuildBattleManager.Tell(player, "대항전장에서는 사용할 수 없습니다.");
            return true;
        }

        /// <summary>
        /// 대항전장에서 줍기 키를 눌렀을 때. 대항전장 안이면 true(기본 줍기를 하지 않는다).
        /// 울타리 조약돌은 주울 수 없고, 증표는 경기 방식이 처리한다.
        /// </summary>
        public static bool HandlePickup(Player player)
        {
            if (!active || !InBattle(player))
                return false;
            var handler = PickupHandler;
            if (handler != null && FighterOf(player) != null && !IsLocked(player))
                handler(player);
            return true;
        }

        /// <summary>
        /// 운영자 명령어를 막아야 하면 true. 대항전이 진행되는 동안:
        /// 대항전장 안의 운영자는 #대항전 말고는 쓸 수 없고, 밖에서도 참가자를 대상으로 하는 명령어는 쓸 수 없다.
        /// 쓴 명령어는 막힌 것까지 모두 로그에 남긴다.
        /// </summary>
        public static bool BlocksGMCommand(Player gm, string[] args, string raw)
        {
            // '#'으로 시작하는 명령어만 본다. (운영자 채팅은 막지 않는다)
            if (!active || args.Length == 0 || !args[0].StartsWith("#") || args[0] == "#대항전")
                return false;

            bool inside = InBattle(gm);
            bool targetsFighter = args.Skip(1).Any(arg =>
                fighters.Values.Any(xe => xe.Name != null && string.Equals(xe.Name, arg, StringComparison.OrdinalIgnoreCase)));

            GuildBattleManager.Log(string.Format("운영자 명령어 {0}: {1}{2}", gm.Name, raw,
                inside || targetsFighter ? " (막힘)" : ""));

            if (inside)
                GuildBattleManager.Tell(gm, "대항전장에서는 사용할 수 없는 명령어입니다.");
            else if (targetsFighter)
                GuildBattleManager.Tell(gm, "대항전이 진행되는 동안에는 참가자에게 사용할 수 없습니다.");
            return inside || targetsFighter;
        }

        #endregion

        #region 능력치

        /// <summary>턴 속성을 계산에서 빼야 하는지.</summary>
        public static bool IgnoreTurnStat(Player player)
        {
            return active && IsRestricted(player);
        }

        /// <summary>이웃마을 백성의 능력치 감소를 적용하지 않아야 하는지.</summary>
        public static bool FullCondition(Player player)
        {
            return active && IsRestricted(player);
        }

        #endregion

        /// <summary>1초마다. 세이프존 출입에 따라 대인공격을 켜고 끄고, 색과 운영자 은신을 유지한다.</summary>
        public static void Tick()
        {
            if (!active)
                return;

            var inside = PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null && InBattle(xe)).ToList();

            foreach (var player in inside)
            {
                try
                {
                    var fighter = FighterOf(player);
                    if (fighter == null)
                    {
                        if (GuildBattleManager.IsGM(player))
                        {
                            // 운영자는 관전만 한다. 들어오는 순간 은신이 걸리고 안에서는 끌 수 없다.
                            if (!player.GMHidden)
                            {
                                player.GMHidden = true;
                                player.RefreshTransparency();
                                World.SendToAll(new QueDele(player.m_Channel, player.Map, new SetObjectEffects(player).Compile()));
                                player.client.SendPacket(new SetObjectEffects(player, true).Compile());
                                GuildBattleManager.Tell(player, "대항전장에서는 관전만 할 수 있습니다. 은신이 켜졌습니다.");
                            }
                            if (player.PK)
                                player.PK = false;
                        }
                        else
                        {
                            GuildBattleManager.Tell(player, "대항전 참가자가 아닙니다. 마을로 이동합니다.");
                            GuildBattleManager.SendToVillage(player);
                        }
                        continue;
                    }

                    bool safe = IsSafe(fighter, player);
                    if (safe != fighter.SafeShown)
                    {
                        fighter.SafeShown = safe;
                        GuildBattleManager.Tell(player, safe
                            ? "세이프존에 들어왔습니다. 대인공격이 꺼집니다."
                            : "세이프존을 벗어났습니다. 대인공격이 켜집니다.");
                    }
                    if (player.PK == safe)
                        player.PK = !safe;

                    // 피케이 수치에 따른 빨강 표시보다 진영 색이 우선한다.
                    var color = ColorOf(fighter.Team.Slot);
                    if (player.Color != color)
                        player.Color = color;
                }
                catch (Exception e)
                {
                    Console.WriteLine("[{0}] GuildBattle Rules.Tick({1}) : {2}", DateTime.Now, player.Name, e.Message);
                }
            }
        }
    }
}
