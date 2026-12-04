using System;
using System.Collections.Generic;
using System.Linq;

using LKCamelot.model;

namespace LKCamelot.guildbattle
{
    /// <summary>
    /// 길드 대항전 우승 상품: 길드 전용 사냥터.
    /// 지구라트 4층 맵 파일을 다른 이름으로 한 번 더 등록한 별도 맵이고, 7승 사냥터(가디언)의 몬스터가 나온다.
    /// 대항전을 여는 마을 한 곳에만 있고, 어느 마을에서든 @길드사냥터로 들어온다.
    /// </summary>
    public static class GuildHuntingGround
    {
        /// <summary>맵 이름. mapmaster에 vv4.map을 이 이름으로 등록한다(guild_battle_setup.sql).</summary>
        public const string MapName = "길드사냥터";

        /// <summary>입장 지점. 지구라트 3층에서 4층으로 넘어올 때 도착하는 자리라 서 있을 수 있는 칸이다.</summary>
        public const int EntryX = 171, EntryY = 32;

        // 가디언(100 × 100)에 일반 몬스터가 약 40마리다. 넓이가 4배이므로 같은 밀도로 약 160마리.
        public static uint SaxonCount = 70;
        public static uint MercenaryCount = 40;
        public static uint MinotaurCount = 25;
        public static uint BoneTrioCount = 25;
        public static uint SmokeGiantCount = 4;         // 가디언 데빌은 넣지 않는다

        /// <summary>
        /// 길드사냥터의 사냥 경험치 배율. 서버 경험치 배율에 곱한다. 광부·대장장이 경험치에는 적용하지 않는다.
        /// </summary>
        public static float XPRate = 1.2f;

        public static bool IsInside(Player player)
        {
            return player != null && player.m_Channel == GuildBattleConfig.Channel && player.Map == MapName;
        }

        /// <summary>그 플레이어가 지금 받는 사냥터 경험치 배율. 사냥터 밖이면 1.</summary>
        public static float XPRateFor(Player player)
        {
            return IsInside(player) ? XPRate : 1.0f;
        }

        static bool MapReady(int channel)
        {
            return model.Map.FullMaps != null && channel < model.Map.FullMaps.Length
                && model.Map.FullMaps[channel].ContainsKey(MapName);
        }

        /// <summary>몬스터 배치. 서버가 몬스터를 깔 때 마을마다 불린다.</summary>
        public static void Spawn(int channel)
        {
            if (channel != GuildBattleConfig.Channel)
                return;
            // 맵이 DB에 등록되어 있지 않으면 배치할 자리를 찾지 못한다. SQL을 적용하기 전에도 서버는 떠야 한다.
            if (!MapReady(channel))
            {
                Console.WriteLine("[GuildBattle] '{0}' 맵이 등록되어 있지 않아 몬스터를 배치하지 않습니다.", MapName);
                return;
            }

            model.Spawnere.AddMonster("Saxon", channel, MapName, SaxonCount, true);
            model.Spawnere.AddMonster("Mercenary", channel, MapName, MercenaryCount, true);
            model.Spawnere.AddMonster("Minotaur", channel, MapName, MinotaurCount, true);
            model.Spawnere.AddMonster("BoneTrio2", channel, MapName, BoneTrioCount, true);
            model.Spawnere.AddMonster("Guardian_SmokeGiant", channel, MapName, SmokeGiantCount, true);
        }

        /// <summary>@길드사냥터</summary>
        public static void Enter(Player player)
        {
            if (player == null || player.client == null)
                return;

            // @이동과 같은 조건: 감옥 수치, 얼음, 이동 패널티 중에는 움직일 수 없다.
            if (player.PKCount >= Settings.PrisonCount
                || player.m_Buffs.Where(xe => xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Freezing).Any())
                return;
            if (player.CheckMoveLock())
                return;

            bool gm = GuildBattleManager.IsGM(player);
            if (!gm && !GuildBattleManager.IsPrizeMember(player))
            {
                GuildBattleManager.Tell(player, "길드 대항전 우승 길드 전용 사냥터입니다. (대항전 당시의 길드원만 입장할 수 있습니다)");
                return;
            }
            if (GuildBattleManager.IsEventMap(player.Map) && !gm)
            {
                GuildBattleManager.Tell(player, "대항전 중에는 이동할 수 없습니다.");
                return;
            }
            if (!MapReady(GuildBattleConfig.Channel))
            {
                GuildBattleManager.Tell(player, "길드사냥터가 아직 준비되지 않았습니다.");
                return;
            }

            if (player.m_Channel != GuildBattleConfig.Channel)
            {
                GuildBattleManager.Tell(player, string.Format("{0}의 길드사냥터로 이동합니다. 나올 때도 {0}로 나옵니다.",
                    Settings.VillageName.ElementAt(GuildBattleConfig.Channel)));
                ChangeVillage(player, GuildBattleConfig.Channel);
            }

            player.m_Loc = new Point2D(EntryX, EntryY);
            player.Map = MapName;
            if (XPRate != 1.0f)
                GuildBattleManager.Tell(player, string.Format("길드사냥터에서는 사냥 경험치가 {0:0.##}배입니다. (현재 x{1:0.##})", XPRate, Settings.XPrate[0] * XPRate));
        }

        /// <summary>마을을 옮긴다. 마을 티켓(Village0Ticket)과 같은 처리다.</summary>
        static void ChangeVillage(Player player, int channel)
        {
            var handler = PlayerHandler.getSingleton();
            int oldChannel = player.m_Channel;

            // 이전 마을의 같은 맵에 있던 사람들 화면에서 지운다.
            var oldPlayers = handler.add[oldChannel]
                .Where(xe => xe.Value != null && xe.Value != player && xe.Value.loggedIn && xe.Value.Map == player.Map)
                .Select(xe => xe.Value).ToList();

            Player removed;
            handler.add[oldChannel].TryRemove(player.Name, out removed);
            handler.add[channel].TryAdd(player.Name, player);

            BaseObject o;
            foreach (var other in oldPlayers)
            {
                if (other.InstancedObjects.ContainsKey(player.m_Serial))
                {
                    other.InstancedObjects.TryRemove(player.m_Serial, out o);
                    other.InstancedRangeObjects.TryRemove(player.m_Serial, out o);
                    if (other.client != null)
                        other.client.SendPacket(new DeleteObject(player.m_Serial).Compile());
                }
            }

            player.m_Channel = channel;
            player.client.LoadPlayer(false);
        }

        /// <summary>
        /// 혜택 대상이 아닌 사람이 안에 있으면 마을로 내보낸다.
        /// (안에 있는 동안 탈퇴·추방된 경우, 다음 대항전이 개전해 권한이 끝난 경우, 다른 길로 들어온 경우)
        /// </summary>
        public static void Sweep()
        {
            var inside = PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null
                    && xe.m_Channel == GuildBattleConfig.Channel && xe.Map == MapName)
                .ToList();

            foreach (var player in inside)
            {
                if (GuildBattleManager.IsGM(player) || GuildBattleManager.IsPrizeMember(player))
                    continue;
                GuildBattleManager.Tell(player, "길드사냥터를 이용할 수 없습니다. 마을로 이동합니다.");
                GuildBattleManager.SendToVillage(player);
            }
        }
    }
}
