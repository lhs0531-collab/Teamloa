using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
    public class RocketMaul : BaseWeapon
    {
        public override string Name { get { return "Rocket Maul"; } }

        public override int DamBase { get { return 215; } }
        public override int ACBase { get { return 0; } }

        public override int StrReq { get { return 1502; } }
        public override int DexReq { get { return 400; } }

        public override int InitMinHits { get { return 1000; } }
        public override int InitMaxHits { get { return 1000; } }
        
        public override int SellPrice { get { return 59940; } }   // 제작 재료값 49950 + 20% (대장장이 Lv70, 원래 150000)

        public override Class ClassReq { get { return Class.Knight; } }
        public override WeaponType WeaponType { get { return WeaponType.TwoHammer; } }

        public RocketMaul()
            : base(16)
        {
        }

        public RocketMaul(Serial serial)
            : base(serial)
        {
            m_ItemID = 16;
        }
    }
}
