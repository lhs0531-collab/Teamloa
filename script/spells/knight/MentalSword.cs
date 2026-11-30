namespace LKCamelot.script.spells
{
    public class MentalSword : Spell
    {
        public override string Name { get { return "MENTAL SWORD"; } }
        public override int SpellLearnedIcon { get { return 50; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return -33; } }
        public override int ManaCostPl { get { return 0; } }
        public override Buff BuffEffect
        {
            get
            {
                var tbuff = new Buff();
                //tbuff.Time = 20 * Settings.Second;
                //tbuff.TimePI = 3 * Settings.Second;

                tbuff.fDam = 0.70f;
                tbuff.fDampl = 0.10f;
                // 방어력은 매직아머와 같은 수치: 16%에서 권당 1%씩 (1권 16%, 5권 20%, 9권 24%)
                tbuff.fAC = 0.16f;
                tbuff.fACpl = 0.01f;
                return tbuff;
            }
        }
        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    63,  //oncast
                    0,  //moving
                    0,  //impact
                    0,  //thickness
                    0,  //type
                    0,  //speed
                    0  //streak
                    );
            }
        }

        public MentalSword()
            : base(new script.item.MentalSwordBook(1))
        {
        }
        public override void UseSpell(model.Player player)
        {
            player.AddBuff(this);
        }
    }
}