using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public class Pickup : Spell
    {
        public override string Name { get { return "PICK UP"; } } 
        public override int SpellLearnedIcon { get { return 52; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return 116; } }
        public override int ManaCostPl { get { return 6; } }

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

        public Pickup()
            : base(new script.item.PickUpBook(1))
        {
        }
        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            if (castonid != 0)
            {
                var Target = SerialItem(castonid);
                if (Target == null)
                {
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다.", this.Name)).Compile());
                    return;
                }

                var dist = ((this.Level / 2) * 2);
                if (dist <= 3) dist = 4;
                if (dist > 12) dist = 12;

                // 대상은 같은 맵의 바닥 아이템이어야 한다.
                // (시리얼만 맞으면 남의 인벤·장착·보관함·모루 안의 아이템도 집어 올 수 있던 문제)
                if (Target.Parent != null || Target.InvSlot >= 0
                    || Target.Loc == null || Target.m_Map == null
                    || Target.m_Channel != player.m_Channel || Target.m_Map != player.Map)
                    return;

                // 거리는 클라이언트가 보낸 좌표가 아니라 아이템의 실제 위치로 잰다.
                if (model.World.Dist2d(castx, casty, (short)player.Loc.X, (short)player.Loc.Y) > dist
                    || model.World.Dist2d(Target.Loc, player.Loc) > dist)
                    return;
                Target.PickUp(player);
                player.Event_Chat("PICK UP!!!");
            }
            else
            {
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다.", this.Name)).Compile());
            }
            World.SendToSoundRange(new QueDele(player.m_Channel, player.Map, new EffectSound(library.EffectSound.Pickup).Compile()), player);
            World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicMotion(player).Compile()));        
        }
    }
}