using System;
using System.Collections.Generic;
using System.Linq;

using LKCamelot.model;
using LKCamelot.guildbattle;

namespace LKCamelot.guildbattle
{
    /// <summary>
    /// 경기 방식: 드래곤 쟁탈.
    /// 네 귀퉁이 진영에서 출발해 가운데의 파이어드래곤을 잡고, 드래곤이 떨군 증표를 수장이 가장 먼저 줍는 길드가 우승한다.
    /// 대항전장은 아이템마을 맵 파일을 다른 이름으로 한 번 더 등록한 별도 맵이다.
    /// </summary>
    public class DragonMode : IGuildBattleMode
    {
        /// <summary>대항전장 맵 이름. mapmaster에 ivillage.map을 이 이름으로 등록한다(guild_battle_setup.sql).</summary>
        public const string MapName = "대항전장";

        /// <summary>드래곤 위치. 아이템마을의 자동이동 표지판이 둥글게 서 있는 자리의 한가운데.</summary>
        public static Point2D Center = new Point2D(93, 110);

        /// <summary>
        /// 진영 위치(북서, 북동, 남동, 남서). 아이템마을의 던전 입구 표지판이 데려다 주는 자리라 서 있을 수 있는 칸이다.
        /// 가운데까지의 걸음 수가 비슷한지는 게임에서 걸어 보고 조정한다.
        /// </summary>
        public static Point2D[] Camps = new Point2D[]
        {
            new Point2D(13, 45),        // 북서 (하드보일드 입구 자리)
            new Point2D(193, 30),       // 북동 (부처 입구 자리)
            new Point2D(193, 187),      // 남동 (머미 입구 자리)
            new Point2D(7, 179),        // 남서 (골렘 입구 자리)
        };

        /// <summary>세이프존: 로엔에서 사방 몇 칸. 5면 11 × 11.</summary>
        public static int SafeRadius = 5;
        /// <summary>죽은 뒤 진영에서 움직일 수 없는 시간(초).</summary>
        public static int RespawnSeconds = 10;

        /// <summary>드래곤 체력 = 입장 인원 × 이 값. 개전 후 10~15분쯤에 잡히도록 시험하면서 맞춘다.</summary>
        public static int DragonHPPerPlayer = 37500;
        public static int DragonHPMin = 150000;
        /// <summary>드래곤이 가운데에서 이만큼(칸) 넘게 끌려가면 제자리로 되돌린다. 0이면 되돌리지 않는다.</summary>
        public static int DragonLeashRange = 40;

        // 스톤커즈·프리징·리콜(운영자 지정), 컴백·트레이스(저장 위치로 순간이동), 은신, 소환 마법 4종, 텔레포트
        public static HashSet<string> BannedSpells = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "STONE CURSE", "FREEZING", "RECALL", "COME BACK", "TRACE", "TRANSPARENCY",
            "TWIN COBRA", "MEDUSA", "WILD MONK", "DEADLY MESSENGER", "TELEPORT",
        };

        readonly object sync = new object();
        GuildBattleMatch match;
        script.monster.GuildBattleDragon dragon;
        script.item.GuildBattleTrophy trophy;
        bool trophyDropped;
        readonly List<script.item.Item> fences = new List<script.item.Item>();

        public string Name { get { return "드래곤 쟁탈"; } }

        public bool IsBattleMap(string map)
        {
            return map == MapName;
        }

        static bool MapReady()
        {
            return model.Map.FullMaps != null && GuildBattleConfig.Channel < model.Map.FullMaps.Length
                && model.Map.FullMaps[GuildBattleConfig.Channel].ContainsKey(MapName);
        }

        public void Start(GuildBattleMatch newMatch)
        {
            if (!MapReady())
            {
                GuildBattleManager.Broadcast("대항전장 맵이 준비되지 않아 길드 대항전을 진행할 수 없습니다.");
                GuildBattleManager.Log("진행 불가: '" + MapName + "' 맵이 등록되어 있지 않음");
                GuildBattleManager.Finish(null);
                return;
            }

            lock (sync)
            {
                match = newMatch;
                trophy = null;
                trophyDropped = false;
            }

            var options = new GuildBattleRules.Options();
            options.Channel = GuildBattleConfig.Channel;
            options.Map = MapName;
            options.Camps = Camps;
            options.SafeRadius = SafeRadius;
            options.RespawnDelayMs = RespawnSeconds * 1000;
            options.BannedSpells = BannedSpells;
            GuildBattleRules.PickupHandler = OnPickup;
            GuildBattleRules.Killed = null;
            GuildBattleRules.Begin(newMatch, options);

            PlaceFences(newMatch);

            int entrants = 0;
            foreach (var team in newMatch.Teams)
            {
                foreach (var player in newMatch.OnlineMembers(team))
                {
                    GuildBattleRules.Enter(player, team);
                    entrants++;
                }
            }

            SpawnDragon(entrants);
        }

        /// <summary>세이프존 테두리에 줍지 못하는 조약돌을 깔아 경계를 표시한다. 입장한 길드의 진영에만 깐다.</summary>
        void PlaceFences(GuildBattleMatch newMatch)
        {
            model.Map.TiledMap tiles = null;
            var attr = model.Map.FullMaps[GuildBattleConfig.Channel][MapName];
            model.Map.loadedmaps.TryGetValue(attr.Filename, out tiles);

            foreach (var team in newMatch.Teams)
            {
                Point2D camp = Camps[team.Slot];
                for (int dx = -SafeRadius; dx <= SafeRadius; dx++)
                {
                    for (int dy = -SafeRadius; dy <= SafeRadius; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != SafeRadius)
                            continue;
                        int x = camp.X + dx, y = camp.Y + dy;
                        if (tiles != null)
                        {
                            if (x < 0 || y < 0 || x >= tiles.sizeX || y >= tiles.sizeY || tiles.tiles[x, y] == null || tiles.tiles[x, y].IsWall)
                                continue;
                        }

                        var fence = new script.item.GuildBattleFence();
                        fence.m_Channel = GuildBattleConfig.Channel;
                        fence.m_Map = MapName;
                        fence.Loc = new Point2D(x, y);
                        fence.Quantity = 1;
                        fence.Drop();
                        World.NewItems.TryAdd(fence.m_Serial, fence);
                        fences.Add(fence);
                    }
                }
            }
        }

        void SpawnDragon(int entrants)
        {
            var mob = new script.monster.GuildBattleDragon((model.Serial)model.Spawnere.temps++, GuildBattleConfig.Channel, Center.X, Center.Y, MapName);
            mob.RandomSpawn = false;
            mob.MobType |= script.monster.MobType.Event;        // 죽으면 다시 나오지 않고 목록에서 빠진다
            mob.EventHP = Math.Max(DragonHPMin, DragonHPPerPlayer * Math.Max(1, entrants));
            model.Spawnere.AddMonster(mob);
            mob.Alive = true;
            mob.HPCur = mob.HP;

            lock (sync)
                dragon = mob;
            GuildBattleManager.Log(string.Format("드래곤 등장. 입장 {0}명, 체력 {1}", entrants, mob.EventHP));
        }

        public void Tick(GuildBattleMatch current, DateTime now)
        {
            GuildBattleRules.Tick();

            LeashDragon();

            script.monster.GuildBattleDragon dead = null;
            lock (sync)
            {
                if (dragon != null && !dragon.Alive && !trophyDropped)
                {
                    trophyDropped = true;
                    dead = dragon;
                }
            }
            if (dead == null)
                return;

            var item = new script.item.GuildBattleTrophy();
            item.m_Channel = GuildBattleConfig.Channel;
            item.m_Map = MapName;
            item.Loc = new Point2D(dead.m_Loc.X, dead.m_Loc.Y);
            item.Quantity = 1;
            item.Drop();
            World.NewItems.TryAdd(item.m_Serial, item);
            World.SendToAll(new QueDele(item.m_Channel, item.m_Map, new CreateItemGround2(item, item.m_Serial).Compile()));
            lock (sync)
                trophy = item;

            GuildBattleManager.Broadcast("파이어드래곤이 쓰러졌습니다. 증표가 떨어졌습니다. 수장이 먼저 줍는 길드가 우승합니다.");
            GuildBattleManager.Log(string.Format("드래곤 사망. 증표 {0},{1}", item.Loc.X, item.Loc.Y));
        }

        /// <summary>
        /// 드래곤을 진영 쪽으로 끌고 가는 것을 막는다. 가운데에서 일정 범위를 벗어나면 제자리로 되돌리고 쫓던 대상을 잊게 한다.
        /// 체력은 그대로 둔다.
        /// </summary>
        void LeashDragon()
        {
            script.monster.GuildBattleDragon mob;
            lock (sync)
                mob = dragon;
            if (mob == null || !mob.Alive || DragonLeashRange <= 0 || mob.m_Loc == null)
                return;
            if (Math.Max(Math.Abs(mob.m_Loc.X - Center.X), Math.Abs(mob.m_Loc.Y - Center.Y)) <= DragonLeashRange)
                return;

            mob.m_Loc = new Point2D(Center.X, Center.Y);
            mob.Target = 0;
            mob.TargetP = null;
            mob.TargetS = null;
            World.SendToAll(new QueDele(mob.m_Channel, mob.m_Map,
                new MoveSpriteTele(mob.m_Serial, mob.Face, (short)Center.X, (short)Center.Y).Compile()));
            GuildBattleManager.Log("드래곤 위치 초기화");
        }

        /// <summary>줍기 키. 증표 바로 위나 옆 칸에 있는 수장만 주울 수 있다.</summary>
        void OnPickup(Player player)
        {
            GuildBattleTeam team = GuildBattleRules.TeamOf(player);
            if (team == null)
                return;

            bool won = false;
            lock (sync)
            {
                if (trophy == null || match == null)
                    return;
                if (Math.Abs(trophy.Loc.X - player.Loc.X) > 1 || Math.Abs(trophy.Loc.Y - player.Loc.Y) > 1)
                    return;
                if (player.m_Serial != team.Leader)
                {
                    GuildBattleManager.Tell(player, "수장만 주울 수 있습니다.");
                    return;
                }
                // 증표는 소지품에 들어가지 않고 그 자리에서 사라진다.
                trophy.DeleteGround();
                trophy = null;
                won = true;
            }

            if (won)
            {
                GuildBattleManager.Log(string.Format("증표 획득: {0} ({1})", player.Name, team.Name));
                GuildBattleManager.Finish(team.Guild);
            }
        }

        /// <summary>제한 시간이 끝났을 때의 판정. 단독 도전이면 승자 없음.</summary>
        public BaseGuild TimeUp(GuildBattleMatch current)
        {
            if (current.Teams.Count <= 1)
                return null;

            lock (sync)
            {
                if (trophy != null)
                {
                    // 증표가 떨어져 있으면 증표에 가장 가까운 수장의 길드. (접속 중이고 부활 대기 중이 아닌 수장)
                    GuildBattleTeam best = null;
                    int bestDist = int.MaxValue;
                    foreach (var team in current.Teams)
                    {
                        var leader = current.OnlineMembers(team).FirstOrDefault(xe => xe.m_Serial == team.Leader);
                        if (leader == null || GuildBattleRules.TeamOf(leader) == null || GuildBattleRules.IsLocked(leader))
                            continue;
                        int dist = Math.Max(Math.Abs(leader.Loc.X - trophy.Loc.X), Math.Abs(leader.Loc.Y - trophy.Loc.Y));
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            best = team;
                        }
                    }
                    GuildBattleManager.Log("제한 시간 판정: 증표에 가장 가까운 수장 → " + (best != null ? best.Name : "없음"));
                    return best != null ? best.Guild : null;
                }

                if (dragon != null)
                {
                    // 드래곤이 살아 있으면 드래곤에게 준 피해량이 가장 많은 길드.
                    var top = current.Teams
                        .Select(xe => new { Team = xe, Damage = dragon.DamageOf(xe) })
                        .OrderByDescending(xe => xe.Damage).First();
                    GuildBattleManager.Log(string.Format("제한 시간 판정: 피해량 {0}",
                        string.Join(", ", current.Teams.Select(xe => xe.Name + "=" + dragon.DamageOf(xe)).ToArray())));
                    return top.Damage > 0 ? top.Team.Guild : null;
                }
            }
            return null;
        }

        public void Cleanup(GuildBattleMatch current)
        {
            GuildBattleRules.PickupHandler = null;
            GuildBattleRules.End();

            lock (sync)
            {
                if (dragon != null && dragon.Alive)
                    dragon.Alive = false;
                dragon = null;

                if (trophy != null)
                    trophy.DeleteGround();
                trophy = null;

                foreach (var fence in fences)
                {
                    if (World.NewItems.ContainsKey(fence.m_Serial))
                        fence.DeleteGround();
                }
                fences.Clear();
                match = null;
            }
        }

        /// <summary>운영자 입장. 관전과 사전 점검용이다.</summary>
        public void GMEnter(Player gm)
        {
            if (!MapReady())
            {
                GuildBattleManager.Tell(gm, "대항전장 맵이 등록되어 있지 않습니다.");
                return;
            }
            if (gm.m_Channel != GuildBattleConfig.Channel)
            {
                GuildBattleManager.Tell(gm, string.Format("{0}에서만 들어갈 수 있습니다.", Settings.VillageName.ElementAt(GuildBattleConfig.Channel)));
                return;
            }
            gm.m_Loc = new Point2D(Center.X, Center.Y + 6);
            gm.Map = MapName;
        }
    }
}

namespace LKCamelot.script.monster
{
    /// <summary>
    /// 대항전 전용 파이어드래곤. 일반 전리품을 떨구지 않고, 체력을 입장 인원에 맞춰 정하며, 다시 나오지 않는다.
    /// 참가자가 아닌 사람(운영자)의 공격은 받지 않는다. 길드별로 준 피해량을 기록한다(제한 시간 판정용).
    /// </summary>
    public class GuildBattleDragon : FireDragon
    {
        public int EventHP = 1500000;
        readonly Dictionary<GuildBattleTeam, long> damage = new Dictionary<GuildBattleTeam, long>();

        public override int HP { get { return EventHP; } }
        public override LootPack Loot { get { return null; } }

        public GuildBattleDragon(Serial temp, int Channel, int x, int y, string map)
            : base(temp, Channel, x, y, map)
        {
        }

        public long DamageOf(GuildBattleTeam team)
        {
            lock (damage)
            {
                long value;
                return damage.TryGetValue(team, out value) ? value : 0;
            }
        }

        void Record(Player player, Action hit)
        {
            var team = GuildBattleRules.TeamOf(player);
            if (team == null)
                return;

            // 경험치는 주지 않는다. (피해량 기록을 비워 두면 마지막 한 대 몫만 남는다)
            Exp.Clear();
            int before = HPCur;
            try
            {
                hit();
            }
            catch (Exception e)
            {
                Console.WriteLine("[{0}] GuildBattleDragon.TakeDamage : {1}", DateTime.Now, e.Message);
            }
            int dealt = before - HPCur;
            if (dealt <= 0)
                return;
            lock (damage)
            {
                long value;
                damage.TryGetValue(team, out value);
                damage[team] = value + dealt;
            }
        }

        public override void TakeDamage(Player player)
        {
            Record(player, () => base.TakeDamage(player));
        }

        public override void TakeDamage(Player player, script.spells.Spell spell)
        {
            Record(player, () => base.TakeDamage(player, spell));
        }

        public override void TakeDamage(Player player, script.spells.Spell spell, short castx, short casty)
        {
            Record(player, () => base.TakeDamage(player, spell, castx, casty));
        }

        // 대항전장에서는 소환 마법을 쓸 수 없다. 남아 있던 소환수의 공격은 받지 않는다.
        public override void TakeDamage(Player owner, Summon summon)
        {
        }
    }
}

namespace LKCamelot.script.item
{
    /// <summary>세이프존 경계를 표시하는 조약돌. 줍지 못하고, 시간이 지나도 사라지지 않는다. 대항전이 끝나면 서버가 치운다.</summary>
    public class GuildBattleFence : Item
    {
        public override string Name { get { return "조약돌"; } }
        public override float ValidTime { get { return float.MaxValue; } }

        public GuildBattleFence()
            : base(128)
        {
        }

        public GuildBattleFence(Serial serial)
            : base(serial)
        {
            m_ItemID = 128;
        }

        public override void PickUp(Player player)
        {
        }
    }

    /// <summary>드래곤이 떨구는 증표. 수장이 줍는 순간 그 길드가 우승하고 증표는 사라진다(DragonMode가 처리).</summary>
    public class GuildBattleTrophy : Item
    {
        public override string Name { get { return "용의 심장"; } }
        public override float ValidTime { get { return float.MaxValue; } }

        public GuildBattleTrophy()
            : base(3)
        {
        }

        public GuildBattleTrophy(Serial serial)
            : base(serial)
        {
            m_ItemID = 3;
        }

        public override void PickUp(Player player)
        {
        }
    }
}

namespace LKCamelot.script.npc
{
    /// <summary>대항전장 각 진영에 서 있는 로엔. 물약만 판다(전직책과 스탯 물약은 팔지 않는다).</summary>
    public class GuildBattleLoen : Loen
    {
        protected override bool PotionsOnly { get { return true; } }
        public override int AliveTime { get { return 0; } }
        public override List<string> ChatString
        {
            get { return new List<string>() { "물약이 필요하면 말씀하세요." }; }
        }

        public GuildBattleLoen(Serial serial, int Channel, string Map, Point2D Loc)
            : base(serial, Channel, Map, Loc)
        {
        }
    }
}
