using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class ScaleMail : BaseArmor
	{
		public override string Name { get { return "Scale Mail"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 165; } }

		public override int StrReq { get { return 513; } }
		public override int DexReq { get { return 146; } }

		public override int InitMinHits { get { return 1100; } }
		public override int InitMaxHits { get { return 1100; } }
        public override int SellPrice { get { return 21890; } }   // 제작 재료값 19900 + 10% (원래 80000)

        public override int APStage
        {
            get
            {
                var ret = 0;
                if (Parent != null)
                {
                    if ((Parent.Class & (Class.Swordsman | Class.Knight)) != 0)
                        ret = 3;
                    else if ((Parent.Class & (Class.Shaman | Class.Wizard)) != 0)
                        ret = 2;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public ScaleMail() : base (7)
		{
		}

		public ScaleMail(Serial serial) : base (serial)
		{
            m_ItemID = 7;
		}
	}
}
