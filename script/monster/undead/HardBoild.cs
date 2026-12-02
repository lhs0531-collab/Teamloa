using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class HardBoild060 : Monster
    {
        public override int INDEX { get { return 37; } }
        //public override string Name { get { return "HARD BOILD"; } }
        //public override int HP { get { return 3500; } }
        //public override int Dam { get { return 373; } }
        //public override int AC { get { return 225; } }
        //public override int Hit { get { return 323; } }
        //public override int XP { get { return 77179; } }
        //public override int Color { get { return 0; } }
        //public override int WalkSpeed { get { return 1200; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
                    new LootPackEntry(0.27, LKCamelot.script.Packs.Lv060Park, "10d22+250", 40, 1, 1),
					new LootPackEntry(0.2, LKCamelot.script.Packs.ArmorPack110, "10d22+250", 40, 1, 1),
					new LootPackEntry(0.2, LKCamelot.script.Packs.WeaponPack110, "10d22+250", 40, 1, 1),
                    new LootPackEntry(15.0, typeof(script.item.Gold), "10d30+5550", 40, 1, 1),
                });
            }
        }

        //public HardBoild060()
        //    : base(28)
        //{
        //}
        //public HardBoild060(Serial serial)
        //    : base(serial)
        //{
        //}
        public HardBoild060(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public HardBoild060(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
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
