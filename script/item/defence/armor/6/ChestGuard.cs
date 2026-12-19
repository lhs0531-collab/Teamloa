using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class ChestGuard : BaseArmor
	{
		public override string Name { get { return "Chest Guard"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 119; } }

		public override int StrReq { get { return 373; } }
		public override int DexReq { get { return 107; } }

		public override int InitMinHits { get { return 770; } }
		public override int InitMaxHits { get { return 770; } }
        public override int SellPrice { get { return 14410; } }   // 제작 재료값 13100 + 10% (원래 45000)

        public override int APStage
        {
            get
            {
                var ret = 0;
                if (Parent != null)
                {
                    if ((Parent.Class & (Class.Swordsman | Class.Knight)) != 0)
                        ret = 2;
                    else if ((Parent.Class & (Class.Shaman | Class.Wizard)) != 0)
                        ret = 1;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public ChestGuard() : base (6)
		{
		}

		public ChestGuard(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
