using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class GrandShield : BaseArmor
	{
		public override string Name { get { return "Grand Shield"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 95; } }

		public override int StrReq { get { return 560; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1000; } }
		public override int InitMaxHits { get { return 1000; } }
        public override int SellPrice { get { return 39783; } }   // 제작 재료값 32550 × 1.1 ÷ 성공률 90% (원래 40000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override ArmorType ArmorType { get { return ArmorType.Shield; } }

		public GrandShield() : base (19)
		{
		}

		public GrandShield(Serial serial) : base (serial)
        {
            m_ItemID = 19;
		}
	}
}
