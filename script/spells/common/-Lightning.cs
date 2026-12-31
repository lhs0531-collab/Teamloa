using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public class Lightning : Spell
    {
        public override string Name { get { return "LIGHTNING"; } } 
        public override int SpellLearnedIcon { get { return 72; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int DamBase { get { return 66; } }
        public override int DamPl { get { return 6; } }
        public override int ManaCost { get { return 40; } }
        public override int ManaCostPl { get { return 6; } }

        public override SpellSequence Seq
        {
            get
            {
                return new SpellSequence(
                    44,  //oncast
                    18,  //moving (쇼크의 53과 같은 전기지만 위치가 흔들리지 않아 줄이 곧다)
                    0,  //impact
                    0,  //thickness
                    0,  //type
                    23,  //speed (24부터는 바로 옆 대상을 지나쳐 주위를 맴돈다)
                    20  //streak (지나간 자리에 남는 그림 수. 클라이언트 최대값)
                    );
            }
        }

        public Lightning()
            : base(new script.item.LightningBook(1))
        {
        }

        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            if (castonid != 0)
            {
                var Target = SerialTarget(player.m_Channel, castonid, player.PK);
                if (Target == null) return;

                // 전기는 누른 좌표가 아니라 대상이 서 있는 자리에서 끝난다.
                var end = Target.m_Loc;
                castx = (short)end.X;
                casty = (short)end.Y;

                if (Target is script.monster.Monster)
                    (Target as script.monster.Monster).TakeDamage(player, this);
                else if (Target is Player)
                    (Target as Player).TakeDamage(player, this);
            }

            var from = player.Loc;
            int dx = castx - from.X, dy = casty - from.Y;
            int longest = Math.Max(Math.Abs(dx), Math.Abs(dy));

            // 시전자에게는 시전 효과만 보인다. 전기는 Shoot에서 따로 쏜다.
            string map = player.Map;
            World.SendToAll(new QueDele(player.m_Channel, map, new CurveMagic(player.m_Serial, castx, casty,
                new SpellSequence(Seq.OnCastSprite, 0, 0, 0, 0, Seq.Speed, 0)).Compile()));
            if (longest == 0)
                return;

            // 시전자 한 칸 앞에서 나간다. 바로 옆이면 한 칸 앞이 곧 대상 자리라 시전자 칸에서 나간다.
            var start = longest == 1 ? from
                : new Point2D(from.X + (int)Math.Round((double)dx / longest), from.Y + (int)Math.Round((double)dy / longest));
            Shoot(player, map, start, castx, casty, Seq.Streak);

            // 닿은 뒤 꼬리부터 짧아지게 한다. 클라이언트는 전기가 닿는 순간 줄을 통째로 지우므로, 꼬리가 더 짧은 똑같은 전기를 1틱씩 늦게 쏜다.
            // 나가는 동안은 앞 전기와 같은 자리에 겹쳐 한 줄로 보이고, 앞 전기가 사라질 때마다 더 짧은 줄이 남는다.
            const int Tick = 50;                                    // 클라이언트가 전기를 움직이는 간격(ms)
            double length = Math.Sqrt(Math.Pow((castx - start.X) * 32, 2) + Math.Pow((casty - start.Y) * 24, 2));    // 한 칸 = 32x24픽셀
            int arrive = (int)Math.Ceiling(length / Seq.Speed);     // 닿을 때까지 걸리는 틱
            if (arrive >= 30)                                       // 클라이언트는 30틱이면 전기를 지운다
                return;
            int shrink = Math.Max(2, arrive * 2 / 3);               // 닿은 뒤 다 짧아질 때까지 걸리는 틱

            var clock = Stopwatch.StartNew();
            Task.Run(async () =>
            {
                for (int late = 1; late <= shrink; late++)
                {
                    int wait = late * Tick - (int)clock.ElapsedMilliseconds;
                    if (wait > 0)
                        await Task.Delay(wait);
                    Shoot(player, map, start, castx, casty, Math.Min(Seq.Streak, arrive - 1 - (int)Math.Round((double)arrive * (late - 1) / shrink)));
                }
            });
        }

        /// <summary>
        /// start 칸에서 (x, y)로 전기를 쏜다. 클라이언트는 전기를 쏜 캐릭터의 칸에서 출발시키므로, 그 칸에 보이지 않는 캐릭터를 만들어 쏘고 바로 지운다.
        /// 화면에 그려지기 전에 끝나도록 세 패킷을 한 번에 보낸다.
        /// </summary>
        private void Shoot(Player player, string map, Point2D start, short x, short y, int streak)
        {
            Serial shooter = Serial.NewMobile, removed;
            World.SendToRange(new QueDele(player.m_Channel, map,
                new CreateChar(player, shooter, start, 100).Compile()
                .Concat(new CurveMagic(shooter, x, y, new SpellSequence(0, Seq.MovingSprite, 0, 0, 0, Seq.Speed, streak)).Compile())
                .Concat(new DeleteObject(shooter).Compile()).ToArray()), player, Settings.ShowRange);
            World.m_MObjects.TryRemove(shooter, out removed);
        }
    }
}