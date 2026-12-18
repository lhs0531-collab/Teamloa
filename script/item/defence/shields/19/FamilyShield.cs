using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class FamilyShield : BaseArmor
	{
		public override string Name { get { return "FAMILY MARK SHIELD"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 86; } }

		public override int StrReq { get { return 501; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 880; } }
		public override int InitMaxHits { get { return 880; } }
        public override int SellPrice { get { return 31460; } }   // 제작 재료값 28600 + 10% (원래 35000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override ArmorType ArmorType { get { return ArmorType.Shield; } }

		public FamilyShield() : base (19)
		{
		}

		public FamilyShield(Serial serial) : base (serial)
        {
            m_ItemID = 19;
		}
	}
}
