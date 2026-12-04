using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
using LKCamelot.guildbattle;

namespace LKCamelot.script.npc
{
    /// <summary>
    /// 대항전 대기실 가운데에 서 있는 참가 신청 NPC.
    /// 근처에서 "신청", "취소", "현황", "규칙"이라고 말하면 답한다. 신청과 취소는 수장만 할 수 있다.
    /// </summary>
    public class GuildBattleKeeper : BaseNPC
    {
        public override string Name { get { return "대항전관리인"; } }
        public override List<string> ChatString
        {
            get
            {
                return new List<string>()
                {
                    "길드 대항전 관리인입니다.",
                    "수장이 \'신청\'이라고 말하면 참가 신청이 됩니다.",
                    "\'현황\'이라고 말하면 신청한 길드를 알려 드립니다.",
                    "\'규칙\'이라고 말하면 대항전 규칙을 알려 드립니다.",
                };
            }
        }
        public override byte Sprite { get { return (int)5; } }
        public override byte aSpeed { get { return 4; } }
        public override byte aFrames { get { return 7; } }
        // 사라졌다가 다시 나오지 않는다.
        public override int AliveTime { get { return 0; } }
        public override int EventRange { get { return 6; } }

        public GuildBattleKeeper(Serial serial, int Channel, string Map, Point2D Loc)
            : base(serial)
        {
            base.m_Channel = Channel;
            base.m_Map = Map;
            base.m_Loc = new Point2D(Loc.X, Loc.Y);
        }

        public override bool Event_Click(Player player)
        {
            GuildBattleManager.SendStatus(player);
            GuildBattleManager.Tell(player, "관리인 근처에서 말하세요: 신청, 취소, 현황, 규칙 (신청·취소는 수장만)");
            return true;
        }

        public override void TakeDamage(Player player)
        {
        }

        public override void Event_Message(Player player, string[] str2, string str)
        {
            switch (str.Trim())
            {
                case "신청":
                    GuildBattleManager.Tell(player, GuildBattleManager.Register(player));
                    break;
                case "취소":
                    GuildBattleManager.Tell(player, GuildBattleManager.Cancel(player));
                    break;
                case "현황":
                    GuildBattleManager.SendStatus(player);
                    break;
                case "규칙":
                    foreach (var line in Rules())
                        GuildBattleManager.Tell(player, line);
                    break;
            }
        }

        static List<string> Rules()
        {
            var lines = new List<string>()
            {
                string.Format("신청과 취소는 수장만 합니다. 앞에서 {0}길드가 본선, 그 뒤는 예비입니다.", GuildBattleConfig.MaxGuilds),
                "개전 때 수장이 대기실에 없는 길드는 입장할 수 없고, 예비 길드가 순서대로 대신 들어갑니다.",
                "신청 마감 뒤에 가입한 길드원은 입장할 수 없습니다.",
                "같은 IP에서는 캐릭터 1개만 참가할 수 있습니다.",
            };
            if (GuildBattleConfig.MaxPlayersPerGuild > 0)
                lines.Add(string.Format("길드당 {0}명까지 입장합니다. 대기실에 먼저 들어온 순서이고 수장은 항상 포함됩니다.", GuildBattleConfig.MaxPlayersPerGuild));
            lines.Add("신청한 뒤부터 대항전이 끝날 때까지는 길드를 양도할 수 없습니다.");
            if (GuildBattleManager.Mode != null)
                lines.Add("경기 방식: " + GuildBattleManager.Mode.Name);
            return lines;
        }
    }
}
