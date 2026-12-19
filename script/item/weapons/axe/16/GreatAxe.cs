using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class GreatAxe : BaseWeapon
	{
		public override string Name { get { return "Great Axe"; } }

		public override int DamBase { get { return 168; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 660; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1100; } }
		public override int InitMaxHits { get { return 1100; } }

		public override int SellPrice { get { return 35811; } }   // 제작 재료값 29300 × 1.1 ÷ 성공률 90% (원래 75000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
        public override WeaponType WeaponType { get { return WeaponType.TwoAxe; } }

		public GreatAxe() : base (16)
		{
		}

		public GreatAxe(Serial serial) : base (serial)
		{
            m_ItemID = 16;
		}
	}
}
