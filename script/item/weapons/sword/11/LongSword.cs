using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class LongSword : BaseWeapon
	{
		public override string Name { get { return "Long Sword"; } }

		public override int DamBase { get { return 35; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 180; } }
		public override int DexReq { get { return 55; } }

		public override int InitMinHits { get { return 350; } }
		public override int InitMaxHits { get { return 350; } }
		
		public override int SellPrice { get { return 13365; } }   // 제작 재료값 12150 + 10% (원래 1500)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Sword; } }

		public LongSword() : base (11)
		{
		}

		public LongSword(Serial serial) : base (serial)
        {
            m_ItemID = 11;
		}
	}
}
