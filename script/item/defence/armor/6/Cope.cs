using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Cope : BaseArmor
	{
		public override string Name { get { return "Cope"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 57; } }

		public override int StrReq { get { return 169; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 400; } }
		public override int InitMaxHits { get { return 400; } }
        public override int SellPrice { get { return 2145; } }   // 제작 재료값 1950 + 10% (원래 37500)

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

		public Cope() : base (6)
		{
		}

		public Cope(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
