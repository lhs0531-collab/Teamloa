using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class ItemWarDummy : Monster
    {
        public override int INDEX { get { return 53; } }
        //public override string Name { get { return "Item War Dummy"; } }
        //public override int HP { get { return 8500; } }
        //public override int Dam { get { return 590; } }
        //public override int AC { get { return 310; } }
        //public override int Hit { get { return 567; } }
        //public override int XP { get { return 1; } }
        //public override int Color { get { return 0; } }
        //public override int WalkSpeed { get { return 600; } }
        public override int SpawnTime { get { return 1200000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					new LootPackEntry(100, LKCamelot.script.Packs.ItemWarDummyPark, "10d22+250", 40, 1, 1),
                });
            }
        }

        //public ItemWarDummy()
        //    : base(13)
        //{
        //}
        //public ItemWarDummy(Serial serial)
        //    : base(serial)
        //{
        //}
        public ItemWarDummy(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public ItemWarDummy(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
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
