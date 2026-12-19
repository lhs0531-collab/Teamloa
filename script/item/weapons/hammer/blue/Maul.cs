using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class Maul : BaseWeapon
	{
		public override string Name { get { return "Maul"; } }

		public override int DamBase { get { return 92; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 475; } }
		public override int DexReq { get { return 100; } }

		public override int InitMinHits { get { return 900; } }
		public override int InitMaxHits { get { return 900; } }
		
		public override int SellPrice { get { return 22880; } }   // 제작 재료값 20800 + 10% (원래 110000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
        public override WeaponType WeaponType { get { return WeaponType.TwoHammer; } }

		public Maul() : base (16)
		{
		}

		public Maul(Serial serial) : base (serial)
        {
            m_ItemID = 16;
		}
	}
}
