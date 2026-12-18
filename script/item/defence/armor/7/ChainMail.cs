using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class ChainMail : BaseArmor
	{
		public override string Name { get { return "Chain Mail"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 155; } }

		public override int StrReq { get { return 485; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1050; } }
		public override int InitMaxHits { get { return 1050; } }
        public override int SellPrice { get { return 18535; } }   // 제작 재료값 16850 + 10% (원래 72500)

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

		public ChainMail() : base (7)
		{
		}

		public ChainMail(Serial serial) : base (serial)
		{
            m_ItemID = 7;
		}
	}
}
