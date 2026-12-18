using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class ToughLeather : BaseArmor
	{
		public override string Name { get { return "Tough Leather"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 110; } }

		public override int StrReq { get { return 345; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 750; } }
		public override int InitMaxHits { get { return 750; } }
        public override int SellPrice { get { return 5665; } }   // 제작 재료값 5150 + 10% (원래 40000)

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
                        ret = 2;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public ToughLeather() : base (6)
		{
		}

		public ToughLeather(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
