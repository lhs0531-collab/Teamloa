using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
    public class Tomahawk : BaseWeapon
    {
        public override string Name { get { return "Tomahawk"; } }

        public override int DamBase { get { return 240; } }
        public override int ACBase { get { return 0; } }

        public override int StrReq { get { return 2515; } }
        public override int DexReq { get { return 1706; } }

        public override int InitMinHits { get { return 700; } }
        public override int InitMaxHits { get { return 700; } }
        
        public override int SellPrice { get { return 59080; } }   // 제작 재료값 42200 + 40% (대장장이 Lv90, 원래 200000)

        public override Class ClassReq { get { return Class.Knight; } }// Only for Knights
        public override WeaponType WeaponType { get { return WeaponType.TwoAxe; } }

        public Tomahawk()
            : base(16)
        {
        }

        public Tomahawk(Serial serial)
            : base(serial)
        {
            m_ItemID = 16;
        }
    }
}
