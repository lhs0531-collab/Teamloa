using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class HardLeather : BaseArmor
	{
		public override string Name { get { return "Hard Leather"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 92; } }

		public override int StrReq { get { return 282; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 660; } }
		public override int InitMaxHits { get { return 660; } }
        public override int SellPrice { get { return 4730; } }   // 제작 재료값 4300 + 10% (원래 30000)

        public override int APStage
        {
            get
            {
                var ret = 0;
                if (Parent != null)
                {
                    if ((Parent.Class & (Class.Swordsman | Class.Knight)) != 0)
                        ret = 1;
                    else if ((Parent.Class & (Class.Shaman | Class.Wizard)) != 0)
                        ret = 2;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public HardLeather() : base (6)
		{
		}

		public HardLeather(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
