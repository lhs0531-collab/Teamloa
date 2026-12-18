using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class BoneMail : BaseArmor
	{
		public override string Name { get { return "Bone Mail"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 137; } }

		public override int StrReq { get { return 429; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 950; } }
		public override int InitMaxHits { get { return 950; } }
        public override int SellPrice { get { return 13332; } }   // 제작 재료값 12120 + 10% (원래 60000)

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

		public BoneMail() : base (7)
		{
		}

		public BoneMail(Serial serial) : base (serial)
		{
            m_ItemID = 7;
		}
	}
}
