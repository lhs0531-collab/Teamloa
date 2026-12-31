using LKCamelot.model;
using System;
using System.Linq;
namespace LKCamelot.script.spells
{
    /// <summary>원점. 지금 있는 사냥터에 처음 들어온 자리로 돌아간다. (Player.MarkOrigin 참고)</summary>
    public class Origin : Spell
    {
        public override string Name { get { return "ORIGIN"; } }
        public override int SpellLearnedIcon { get { return 9; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return 70; } }
        public override int ManaCostPl { get { return 0; } }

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

            // 마을 안이거나 들어온 기록이 없으면(운영자 소환 등) 마을 시작 지점으로 간다.
            Tuple<string, Point2D> origin;
            if (Settings.VillageName.Contains(player.Map.Split(',')[0]) || !player.Origins.TryGetValue(player.Map, out origin))
            {
                player.client.HandleGo("마을");
                return;
            }

            player.m_Loc = new Point2D(origin.Item2.X, origin.Item2.Y);
            player.Map = origin.Item1;
        }
    }
}
