using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class ShortSword : BaseWeapon
	{
		public override string Name { get { return "Short Sword"; } }

		public override int DamBase { get { return 11; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 0; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 120; } }
		public override int InitMaxHits { get { return 120; } }
    		public override ulong BuyPrice { get { return 1000; } }
    		public override int SellPrice { get { return 1000; } }   // 상점 구매가(1000)와 같게: 아놀드에서 사서 되팔아 이익이 나지 않게 (재료값 1900, 원래 500)
	
		public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Sword; } }

		public ShortSword() : base (10)
		{
		}

		public ShortSword(Serial serial) : base (serial)
		{
            m_ItemID = 10;
		}
	}
}
