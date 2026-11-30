using LKCamelot.model;
namespace LKCamelot.script.spells
{
    /// <summary>
    /// 버터플라이의 반대 마법. 대상(몬스터·유저)의 적중을 버터플라이가 올려 주는 만큼 깎는다.
    /// </summary>
    public class Firefly : Spell
    {
        public override string Name { get { return "FIREFLY"; } }
        public override int SpellLearnedIcon { get { return 71; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        // 마나 소모: 권수와 관계없이 66 고정
        public override int ManaCost { get { return 66; } }
        public override int ManaCostPl { get { return 0; } }
        public override int menCoff { get { return 10; } }

        public override Buff BuffEffect
        {
            get
            {
                // 수치와 지속시간은 버터플라이와 같고 부호만 반대다.
                var tbuff = new Buff();
                tbuff.Time = 180 * Settings.Second;
                tbuff.TimePI = 10;
                tbuff.Hit = -20;
                tbuff.Hitpl = -2;
                return tbuff;
            }
        }

        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,  //oncast
                    0,  //moving
                    8,  //impact
                    0,  //thickness
                    3,  //type
                    30,  //speed
                    0  //streak
                    );
            }
        }

        public Firefly() : base(new script.item.FireflyBook(1))
        {
        }
        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            CastDebuff(player, castonid);
        }
    }
}
