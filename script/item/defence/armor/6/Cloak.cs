using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Cloak : BaseArmor
	{
		public override string Name { get { return "Cloak"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 48; } }

		public override int StrReq { get { return 143; } }
		public override int DexReq { get { return 42; } }

		public override int InitMinHits { get { return 360; } }
		public override int InitMaxHits { get { return 360; } }
        public override int SellPrice { get { return 2805; } }   // 제작 재료값 2550 + 10% (원래 15000)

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
                        ret = 1;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public Cloak() : base (6)
		{
		}

		public Cloak(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
