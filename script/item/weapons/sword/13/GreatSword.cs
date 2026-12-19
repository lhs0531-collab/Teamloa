using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class GreatSword : BaseWeapon
	{
		public override string Name { get { return "Great Sword"; } }

		public override int DamBase { get { return 157; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 620; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1200; } }
		public override int InitMaxHits { get { return 1200; } }
		
		public override int SellPrice { get { return 32267; } }   // 제작 재료값 26400 × 1.1 ÷ 성공률 90% (원래 60000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
        public override WeaponType WeaponType { get { return WeaponType.TwoSword; } }

		public GreatSword() : base (13)
		{
		}

		public GreatSword(Serial serial) : base (serial)
        {
            m_ItemID = 13;
		}
	}
}
