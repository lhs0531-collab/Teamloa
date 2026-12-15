using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.spells
{
    public class Triple : Spell
    {
        public override string Name { get { return "TRIPLE"; } }
        public override int SpellLearnedIcon { get { return 74; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return -50; } }
        public override int ManaCostPl { get { return 0; } }

        public override Buff BuffEffect
        {
            get
            {
                var tbuff = new Buff();
                tbuff.BuffType = BuffCase.Triple;
                return tbuff;
            }
        }

        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,   //oncast
                    0,  //moving
                    0,   //impact
                    0,   //thickness
                    3,   //type
                    3,   //speed
                    0    //streak
                    );
            }
        }

        public Triple()
            : base(new script.item.TripleBook(1))
        {
        }
        public override void UseSpell(model.Player player)
        {
            // 추가 방향 칼질은 본인 화면에 보이지 않으므로(S3 방식) 걸렸는지 채팅으로 알려 준다. (와콘다 등 다른 버프와 같은 문구)
            if (player.AddBuff(this))
                player.client.SendPacket(new model.UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법을 사용하였습니다.", this.Name)).Compile());
            else     // 같은 버프가 이미 걸려 있을 때만 여기로 온다
                player.client.SendPacket(new model.UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법을 이미 사용중입니다.", this.Name)).Compile());
        }
    }
}
