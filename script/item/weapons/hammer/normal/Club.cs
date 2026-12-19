using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Club : BaseWeapon
	{
		public override string Name { get { return "Club"; } }

		public override int DamBase { get { return 7; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 18; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 80; } }
		public override int InitMaxHits { get { return 80; } }
        	public override int SellPrice { get { return 440; } }   // 제작 재료값 400 + 10% (원래 250)

		public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Hammer; } }

		public Club() : base (14)
		{
		}

		public Club(Serial serial) : base (serial)
        {
            m_ItemID = 14;
		}
	}
}
