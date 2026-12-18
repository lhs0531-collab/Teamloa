using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Hanger : BaseWeapon
	{
		public override string Name { get { return "Hanger"; } }

		public override int DamBase { get { return 28; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 141; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 400; } }
		public override int InitMaxHits { get { return 400; } }
		
		public override int SellPrice { get { return 9020; } }   // 제작 재료값 8200 + 10% (원래 2000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Sword; } }

		public Hanger() : base (11)
		{
		}

		public Hanger(Serial serial) : base (serial)
        {
            m_ItemID = 11;
		}
	}
}
