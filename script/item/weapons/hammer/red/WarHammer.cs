using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class WarHammer : BaseWeapon
	{
		public override string Name { get { return "War Hammer"; } }

		public override int DamBase { get { return 103; } }
		public override int ACBase { get { return 0; } }

		public override int StrReq { get { return 525; } }
		public override int DexReq { get { return 150; } }

		public override int InitMinHits { get { return 750; } }
		public override int InitMaxHits { get { return 750; } }
		
		public override int SellPrice { get { return 25520; } }   // 제작 재료값 23200 + 10% (원래 90000)

        public override Class ClassReq { get { return Class.Beginner | Class.Knight | Class.Swordsman; } }
		public override WeaponType WeaponType { get { return WeaponType.Hammer; } }

		public WarHammer() : base (15)
		{
		}

		public WarHammer(Serial serial) : base (serial)
        {
            m_ItemID = 15;
		}
	}
}
