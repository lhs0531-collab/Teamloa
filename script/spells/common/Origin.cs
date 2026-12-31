using LKCamelot.model;
using System.Linq;
namespace LKCamelot.script.spells
{
    /// <summary>원점. 지금 있는 맵의 입구로 돌아간다. 다른 맵으로는 나가지 않는다. (Portal.Entrance 참고)
    /// 퀘스트 던전에서는 쓸 수 없다. (Settings.NoSpell)</summary>
    public class Origin : Spell
    {
        public override string Name { get { return "STARTING POINT"; } }
        public override int SpellLearnedIcon { get { return 9; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return 70; } }
        public override int ManaCostPl { get { return 0; } }
        public override int Limit { get { return 1; } }

        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,  //oncast
                    0,  //moving
                    0,  //impact
                    0,  //thickness
                    3,  //type
                    0,  //speed
                    0  //streak
                    );
            }
        }

        public Origin()
            : base(new script.item.OriginBook(1))
        {
        }

        public override void UseSpell(model.Player player)
        {
            player.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, string.Format("{0} 마법을 사용했습니다.", Name)).Compile());

            string map = player.Map;
            var entrance = Settings.VillageName.Contains(map.Split(',')[0]) ? null : script.map.Portal.Entrance(player.m_Channel, map);

            // 마을 안이거나 입구가 없는 맵(운영자 소환 등)이면 마을 시작 지점으로 간다.
            if (entrance == null)
            {
                player.client.HandleGo("마을");
                return;
            }

            player.m_Loc = new Point2D(entrance.X, entrance.Y);
            player.Map = map;
        }
    }
}
