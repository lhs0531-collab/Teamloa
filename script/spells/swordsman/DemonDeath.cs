using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public class DemonDeath : Spell
    {
        public override string Name { get { return "DEMON DEATH"; } }
        public override int SpellLearnedIcon { get { return 68; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int DamBase { get { return 0; } }
        public override int DamPl { get { return 0; } }
        public override int ManaCost { get { return -30; } }
        public override int ManaCostPl { get { return 0; } }
        public override int Range { get { return 2; } }
        // 3초 안에는 다시 쓸 수 없고, 쓰고 나면 3초간 프리징에 걸린 것처럼 이동할 수 없다. (IOClient 시전 처리)
        // 원작은 이동 불가 8초였으나 재사용 대기와 같은 3초로 줄였다. (Settings.DemonDeathCastDelay / DemonDeathFreezeTime)
        public override int RecastTime { get { return Settings.DemonDeathCastDelay; } }
        public override int Limit { get { return 5; } }
        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    0,  //oncast
                    0,  //moving
                    4,  //impact
                    0,  //thickness
                    0,  //type
                    0,  //speed
                    0  //streak
                    );
            }
        }

        public DemonDeath()
            : base(new script.item.DemonDeathBook(1))
        {
        }
        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            // 찍은 대상이 Range(2칸) 안에 있으면 그 대상을 맞힌다.
            Point2D Loc = null;
            object Target = null;
            if (castonid != 0)
            {
                var clicked = SerialTarget(player.m_Channel, castonid, player.PK);
                if (clicked != null && clicked != player && clicked.m_Loc != null && clicked.m_Map == player.Map
                    && !(clicked is Player && !(clicked as Player).loggedIn)
                    && System.Math.Abs(clicked.m_Loc.X - player.Loc.X) <= Range
                    && System.Math.Abs(clicked.m_Loc.Y - player.Loc.Y) <= Range)
                {
                    Target = clicked;
                    Loc = new Point2D(clicked.m_Loc.X, clicked.m_Loc.Y);
                }
            }
            else
            {
                // 대상을 찍지 않고 쓴 경우에는 전처럼 바라보는 바로 앞 칸을 친다.
                Loc = CombatHandler2.AdjecentTile(player, player.Face);
                Target = DirTarget(player.m_Channel, Loc, player.Map, 1, player.PK);
            }

            if (Target == null)     return;

            if (Target is script.monster.Monster)
                (Target as script.monster.Monster).TakeDamage(player, this);
            else if (Target is Player)
                (Target as Player).TakeDamage(player, this);
            player.client.castHandler.CreateMagicEffect(Loc, player.m_Channel, player.Map, player.Face, 4, 2000);
        }
    }
}