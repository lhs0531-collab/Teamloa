using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class PigmyElec : Monster
    {
        public override int INDEX { get { return 78; } }
        //public override string Name { get { return "Pigmy Blue"; } }
        //public override int HP { get { return 40; } }
        //public override int Dam { get { return 6; } }
        //public override int AC { get { return 6; } }
        //public override int Hit { get { return 41; } }
        //public override int XP { get { return 28; } }
        //public override int Color { get { return 3; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Demon; } }

        // 거리 2~5에서 일렉트릭볼을 쏜다. 능력치는 INDEX가 같은 PigmyRed와 공유한다.
        public override script.spells.SpellSequence RangedSeq { get { return MonsterSpellSeq.ElectronicBall; } }
        public override short RangedSound { get { return LKCamelot.library.EffectSound.ElectronicBall; } }
        public override int RangedRange { get { return 5; } }
        public override int RangedDam { get { return 15; } }
        // 겉모습은 기본 피그미 색. (DB의 COLOR는 PigmyRed용 빨강이라 여기서 덮어쓴다)
        public override LKCamelot.library.Color Color { get { return (LKCamelot.library.Color)0; } }
        // PigmyRed보다 느리다: 걷기 간격은 DB 값의 2배, 마법 발사 간격은 1.5배로 한다. (근접 공격 간격은 그대로)
        public override int WalkSpeed { get { return base.WalkSpeed * 2; } }
        public override int RangedAttackSpeed { get { return AttackSpeed * 3 / 2; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					new LootPackEntry(0.5, LKCamelot.script.Packs.iPigmyPark, "10d22+250", 40, 1, 1),	
                    new LootPackEntry(15.0, typeof(script.item.Gold), "5d10+80", 40, 1, 1),
                });
            }
        }

        //public PigmyElec()
        //    : base(15)
        //{
        //}
        //public PigmyElec(Serial serial)
        //    : base(serial)
        //{
        //}
        public PigmyElec(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public PigmyElec(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : base(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }

    }
}
