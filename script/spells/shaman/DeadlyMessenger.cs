namespace LKCamelot.script.spells
{
    /// <summary>샤먼 소환 마법: 데들리메신저(근접 전용)</summary>
    public class DeadlyMessenger : Spell
    {
        public override string Name { get { return "DEADLY MESSENGER"; } }
        public override int SpellLearnedIcon { get { return 45; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        // 소환수의 공격력 = DamBase + DamPl * (마법 레벨 - 1)
        public override int DamBase { get { return 310; } }
        public override int DamPl { get { return 10; } }
        // 마나 소모: 최대 MP의 66%에서 권당 4%씩 줄어 12권에 22%
        public override int ManaCost { get { return -66; } }
        public override int ManaCostPl { get { return 4; } }
        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,  //oncast
                    0,  //moving
                    0,  //impact
                    0,  //thickness
                    0,  //type
                    0,  //speed
                    0  //streak
                    );
            }
        }

        public DeadlyMessenger()
            : base(new script.item.DeadlyMessengerBook(1))
        {
        }

        // 클라이언트가 어떤 시전 방식으로 보내든 소환한다.
        public override void UseSpell(model.Player player)
        {
            script.monster.SummonManager.Cast(player, this, () => new script.monster.SummonDeadlyMessenger(player, this));
        }
        public override void UseSpell(model.Player player, short X, short Y)
        {
            UseSpell(player);
        }
        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            UseSpell(player);
        }
    }
}
