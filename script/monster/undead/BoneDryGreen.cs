using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class BoneDryGreen : Monster
    {
        public override int INDEX { get { return 6; } }
        //public override string Name { get { return "Bone Dry"; } }
        //public override int HP { get { return 120; } }

        //public override int AC { get { return 34; } }
        //public override int Hit { get { return 63; } }
        //public override int Dam { get { return 36; } }

        //public override int XP { get { return 126; } }
        //public override int Color { get { return 2; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Undead; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					new LootPackEntry(1.5, LKCamelot.script.Packs.iSkeletonPark, "10d22+250", 40, 1, 1),
                    new LootPackEntry(15.0, typeof(script.item.Gold), "10d22+250", 40, 1, 1),
                    new LootPackEntry(30.0, typeof(script.item.DogBone), "15d10+225", 1, 1, 1),
                });
            }
        }

        //public BoneDryGreen()
        //    : base(24)
        //{
        //}
        //public BoneDryGreen(Serial serial)
        //    : base(serial)
        //{
        //}
        public BoneDryGreen(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public BoneDryGreen(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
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
