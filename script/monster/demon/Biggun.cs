using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class Rowedy : Monster
    {
        public override int INDEX { get { return 84; } }
        //public override string Name { get { return "Rowedy"; } }
        //public override int HP { get { return 3000; } }
        //public override int Dam { get { return 350; } }
        //public override int AC { get { return 195; } }
        //public override int Hit { get { return 270; } }
        //public override int XP { get { return 65000; } }
        //public override int Color { get { return 0; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
                    new LootPackEntry(0.06, LKCamelot.script.Packs.AccessorySet21, "10d22+250", 40, 1, 1),					
					new LootPackEntry(0.1, LKCamelot.script.Packs.BiggunPark, "15d10+225", 40, 1, 1),
					new LootPackEntry(0.2, LKCamelot.script.Packs.BiggunBookPark, "15d10+225", 40, 1, 1),					
                    new LootPackEntry(20.0, typeof(script.item.Gold), "10d20+3000", 40, 1, 1),
                });
            }
        }

        //public Rowedy()
        //    : base(35)
        //{
        //}
        //public Rowedy(Serial serial)
        //    : base(serial)
        //{
        //}

        public Rowedy(Serial temp, int Channel, int x, int y, string map)
            : base(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public Rowedy(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : base(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }

    }

    public class Biggun : Monster
    {
        public override int INDEX { get { return 1; } }
        //public override string Name { get { return "Biggun"; } }
        //public override int HP { get { return 5000; } }
        //public override int Dam { get { return 300; } }
        //public override int AC { get { return 235; } }
        //public override int Hit { get { return 550; } }
        //public override int XP { get { return 75000; } }
        //public override int Color { get { return 0; } }
        public override int SpawnTime { get { return 30000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
                    new LootPackEntry(0.06, LKCamelot.script.Packs.AccessorySet21, "10d22+250", 40, 1, 1),					
					new LootPackEntry(0.1, LKCamelot.script.Packs.BiggunPark, "15d10+225", 40, 1, 1),
					new LootPackEntry(0.2, LKCamelot.script.Packs.BiggunBookPark, "15d10+225", 40, 1, 1),
					new LootPackEntry(20.0, typeof(script.item.Gold), "10d20+3500", 40, 1, 1),
                });
            }
        }

        public Biggun()
            : base(36)
        {
        }
        public Biggun(Serial serial)
            : base(serial)
        {
        }
        public Biggun(Serial temp, int Channel, int x, int y, string map)
            : this(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public Biggun(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : this(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }

    }
}
