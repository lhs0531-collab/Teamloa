namespace LKCamelot.script.spells
{
    /// <summary>기사·위저드 소환 마법: 트윈코브라(파이어볼 원거리 전용)</summary>
    public class TwinCobra : Spell
    {
        public override string Name { get { return "TWIN COBRA"; } }
        public override int SpellLearnedIcon { get { return 39; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        // 소환수의 공격력 = DamBase + DamPl * (마법 레벨 - 1)
        public override int DamBase { get { return 182; } }
        public override int DamPl { get { return 8; } }
        // 마나 소모: 최대 MP의 55%에서 권당 3%씩 줄어 12권에 22%
        public override int ManaCost { get { return -55; } }
        public override int ManaCostPl { get { return 3; } }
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

        public TwinCobra()
            : base(new script.item.TwinCobraBook(1))
        {
        }

        // 클라이언트가 어떤 시전 방식으로 보내든 소환한다.
        public override void UseSpell(model.Player player)
        {
            script.monster.SummonManager.Cast(player, this, () => new script.monster.SummonTwinCobra(player, this));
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
