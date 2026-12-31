using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class WoodenSword : BaseWeapon
	{
		public override string Name { get { return "Wooden Sword"; } }

		public override int DamBase { get { return 5; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 0; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 80; } }
		public override int InitMaxHits { get { return 80; } }
	        public override ulong BuyPrice { get { return 1000; } }
	        public override int SellPrice { get { return 250; } }   // 재료(각목·나무쪼가리)를 모두 상점에서 개당 500에 살 수 있어 재료값(2500)보다 싸게 둔다. 재료값+10%면 사서 만들어 팔기로 골드가 무한히 생긴다

		public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Sword; } }

		public WoodenSword() : base (10)
		{
		}

		public WoodenSword(Serial serial) : base (serial)
		{
            m_ItemID = 10;
		}
	}
}
