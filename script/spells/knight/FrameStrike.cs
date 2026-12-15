using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public class FrameStrike : Spell, ISingle
    {
        public override string Name { get { return "FRAME STRIKE"; } }
        public override int SpellLearnedIcon { get { return 67; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int DamBase { get { return 3000; } }
        public override int DamPl { get { return 300; } }
        public override int ManaCost { get { return -40; } }
        public override int ManaCostPl { get { return 3; } }
        public override int strCoff { get { return 2; } }
        public override int RecastTime { get { return 5000; } }
        public override int Range { get { return 2; } }
        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,  //oncast
                    0,  //moving
                    110,  //impact
                    0,  //thickness
                    3,  //type
                    0,  //speed
                    0  //streak
                    );
            }
        }

        public FrameStrike()
            : base(new script.item.FrameStrikeBook(1))
        {
        }

        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            if (castonid != 0)
            {
                var Target = SerialTarget(player.m_Channel, castonid, player.PK);

                if (Target is script.monster.Monster)
                {
                    (Target as script.monster.Monster).TakeDamage(player, this);

                    World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicEffect((Target as script.monster.Monster).m_Serial, Seq.OnImpactSprite).Compile()));
                }
                else if (Target is Player)
                {
                    (Target as Player).TakeDamage(player, this);
                    World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicEffect((Target as Player).m_Serial, Seq.OnImpactSprite).Compile()));
                }
            }
            // 타격 중(자동공격 중이거나 방금 평타를 쳤을 때)에는 시전 모션을 아무에게도 보내지 않는다.
            // 본인 화면에 모션이 나오면 클라이언트가 그동안 평타를 멈춰 딜이 빠지고,
            // 다른 사람 화면에서도 평타 모션이 시전 모션으로 끊겨 보이기 때문이다.
            // 대상 위 타격 이펙트는 위의 MagicEffect로 모두에게 보인다.
            if (!IsMeleeing(player))
                World.SendToAll(new QueDele(player.m_Channel, player.Map, new CurveMagic(player.m_Serial, castx, casty, Seq).Compile()));
            else
            {
                // 트위스터·트리플 중이면 마법 키를 누를 때 클라이언트가 추가 방향 평타 모션을 끊어 버려
                // 모션이 처음부터 다시 시작되는 것처럼 보인다. 추가 방향 모션을 바로 다시 보내 이어지게 한다.
                CombatHandler2.SendBuffExtraSwings(player);
            }
        }

        private static bool IsMeleeing(model.Player player)
        {
            if (player.AutoHit)
                return true;
            return player.client != null
                && LKCamelot.Server.tickcount.ElapsedMilliseconds - player.client.LastAttack <= Settings.FrameStrikeNoMotionWindow;
        }
    }
}