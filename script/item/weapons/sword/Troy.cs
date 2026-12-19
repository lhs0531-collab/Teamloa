using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Troy : BaseWeapon
	{
		public override string Name { get { return "Troy"; } }
		public override int SellPrice { get { return 30000; } }   // 판매가 3만 (원래 70000: 구매가 × 70%)

		public override int DamBase { get { return 157; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 620; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1200; } }
		public override int InitMaxHits { get { return 1200; } }

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Sword; } }

		public Troy() : base (13)
		{
		}

		public Troy(Serial serial) : base (serial)
        {
            m_ItemID = 13;
		}
	}
}
