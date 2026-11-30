using LKCamelot.model;
namespace LKCamelot.script.monster
{
    // 겉모습은 INDEX가 같은 동굴 몬스터(Donggul_*)의 monstermaster 행을 쓴다. HP·방어·명중은 Summon의 수치를 쓴다.

    /// <summary>기사·위저드 소환수. 파이어볼 원거리 전용. monstermaster 105 TWIN COBRA</summary>
    public class SummonTwinCobra : Summon
    {
        public override int INDEX { get { return 105; } }
        public override Race Race { get { return Race.Animal; } }
        public override bool IsRanged { get { return true; } }
        public override script.spells.SpellSequence RangedSeq { get { return MonsterSpellSeq.FireBall; } }
        public override short RangedSound { get { return LKCamelot.library.EffectSound.FireBall; } }

        public override int SummonHP { get { return 300; } }
        public override int SummonAC { get { return 50; } }
        public override int SummonACPl { get { return 1; } }
        public override int SummonHit { get { return 45; } }
        public override int SummonHitPl { get { return 1; } }

        public SummonTwinCobra(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>위저드 소환수. 파이어샷 원거리 전용. monstermaster 60 MEDUSA</summary>
    public class SummonMedusa : Summon
    {
        public override int INDEX { get { return 60; } }
        public override Race Race { get { return Race.Demon; } }
        public override bool IsRanged { get { return true; } }
        public override script.spells.SpellSequence RangedSeq { get { return MonsterSpellSeq.FireShot; } }
        public override short RangedSound { get { return LKCamelot.library.EffectSound.FireShot; } }

        public SummonMedusa(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>위저드 소환수. 근접 전용. monstermaster 117 WILD MONK</summary>
    public class SummonWildMonk : Summon
    {
        public override int INDEX { get { return 117; } }
        public override Race Race { get { return Race.Human; } }

        public SummonWildMonk(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>샤먼 소환수. 근접 전용. monstermaster 20 DEADLY MESSENGER</summary>
    public class SummonDeadlyMessenger : Summon
    {
        public override int INDEX { get { return 20; } }
        public override Race Race { get { return Race.Demon; } }

        public SummonDeadlyMessenger(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }
}
