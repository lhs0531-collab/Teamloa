using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class PigmyBlue : Monster
    {
        public override int INDEX { get { return 80; } }
        //public override string Name { get { return "Pigmy Blue"; } }
        //public override int HP { get { return 40; } }
        //public override int Dam { get { return 6; } }
        //public override int AC { get { return 6; } }
        //public override int Hit { get { return 41; } }
        //public override int XP { get { return 28; } }
        //public override int Color { get { return 3; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					new LootPackEntry(2.5, LKCamelot.script.Packs.iPigmyPark, "10d22+250", 40, 1, 1),	
                    new LootPackEntry(15.0, typeof(script.item.Gold), "5d10+80", 40, 1, 1),
                });
            }
        }

        //public PigmyBlue()
        //    : base(15)
        //{
        //}
        //public PigmyBlue(Serial serial)
        //    : base(serial)
        //{
        //}
        public PigmyBlue(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public PigmyBlue(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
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
