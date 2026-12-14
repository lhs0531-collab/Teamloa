using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class WarButcher : Monster
    {
        public override int INDEX { get { return 110; } }
        //public override string Name { get { return "War Butcher"; } }
        //public override int HP { get { return 300; } }
        //public override int Dam { get { return 30; } }
        //public override int AC { get { return 12; } }
        //public override int Hit { get { return 35; } }
        //public override int XP { get { return 108; } }//adjusted
        //public override int Color { get { return 0; } }
        public override int SpawnTime { get { return 180000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
                    new LootPackEntry(1.9, LKCamelot.script.Packs.Lv010Park, "10d22+250", 40, 1, 1),
                    new LootPackEntry(1.0, LKCamelot.script.Packs.AccessorySet6, "10d22+250", 40, 1, 1),
                    new LootPackEntry(16.0, typeof(script.item.Gold), "10d10+450", 40, 1, 1),
                });
            }
        }

        //public WarButcher()
        //    : base(12)
        //{
        //}

        //public WarButcher(Serial serial)
        //    : base(serial)
        //{
        //}
        public WarButcher(Serial temps, int Channel, int x, int y, string map)
            : base(temps)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temps;
        }
        public WarButcher(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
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
