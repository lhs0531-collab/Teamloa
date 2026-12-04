using System;
using System.Collections.Generic;
using System.Linq;

using LKCamelot.model;

namespace LKCamelot.guildbattle
{
    /// <summary>한 판에 입장한 길드 하나.</summary>
    public class GuildBattleTeam
    {
        /// <summary>진영 번호(0부터). 개전할 때 무작위로 배정한다.</summary>
        public int Slot;
        public BaseGuild Guild;
        /// <summary>수장의 시리얼. 이 컨텐츠에서 권한이 있는 사람은 수장 한 명뿐이다.</summary>
        public Serial Leader;
        /// <summary>개전 때 입장한 캐릭터.</summary>
        public HashSet<Serial> Members = new HashSet<Serial>();
        /// <summary>
        /// 개전 시점의 길드원 전체(입장하지 않은 사람 포함). 우승 혜택은 이 사람들에게만 준다.
        /// 대항전 이후에 가입한 사람은 해당하지 않는다.
        /// </summary>
        public HashSet<int> GuildMembersAtStart = new HashSet<int>();

        public string Name { get { return Guild.Name; } }
    }

    /// <summary>진행 중인 대항전 한 판.</summary>
    public class GuildBattleMatch
    {
        public DateTime StartedAt;
        public List<GuildBattleTeam> Teams = new List<GuildBattleTeam>();

        public GuildBattleTeam TeamOf(Player player)
        {
            if (player == null)
                return null;
            return Teams.FirstOrDefault(xe => xe.Members.Contains(player.m_Serial));
        }

        public GuildBattleTeam TeamOf(BaseGuild guild)
        {
            return Teams.FirstOrDefault(xe => xe.Guild == guild);
        }

        public bool IsParticipant(Player player)
        {
            return TeamOf(player) != null;
        }

        /// <summary>접속해 있는 그 팀의 참가자.</summary>
        public List<Player> OnlineMembers(GuildBattleTeam team)
        {
            return PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null && team.Members.Contains(xe.m_Serial))
                .ToList();
        }

        /// <summary>접속해 있는 모든 참가자.</summary>
        public List<Player> OnlineParticipants()
        {
            return PlayerHandler.getSingleton().Total.Values
                .Where(xe => xe != null && xe.loggedIn && xe.client != null && IsParticipant(xe))
                .ToList();
        }
    }

    /// <summary>
    /// 경기 방식. 신청·집결·입장 확정·우승 처리는 GuildBattleManager가 하고,
    /// 대항전장 안에서 벌어지는 일(맵 이동, 승리 조건)만 방식마다 구현한다.
    /// </summary>
    public interface IGuildBattleMode
    {
        /// <summary>공지에 쓰는 이름. 예: "드래곤 쟁탈"</summary>
        string Name { get; }

        /// <summary>이 방식이 쓰는 대항전장 맵인지. IP 중복 확인과 맵 규칙 적용에 쓴다.</summary>
        bool IsBattleMap(string map);

        /// <summary>개전. 참가자를 대항전장으로 옮기고 경기를 시작한다.</summary>
        void Start(GuildBattleMatch match);

        /// <summary>1초마다 불린다. 승자가 정해지면 GuildBattleManager.Finish를 부른다.</summary>
        void Tick(GuildBattleMatch match, DateTime now);

        /// <summary>제한 시간이 끝났다. 판정해서 우승 길드를 돌려준다. 승자가 없으면 null.</summary>
        BaseGuild TimeUp(GuildBattleMatch match);

        /// <summary>경기가 끝났다. 몬스터·바닥 아이템을 치우고 참가자를 마을로 돌려보내며 상태를 되돌린다.</summary>
        void Cleanup(GuildBattleMatch match);

        /// <summary>운영자가 대항전장에 들어간다(관전·점검).</summary>
        void GMEnter(Player gm);
    }
}
