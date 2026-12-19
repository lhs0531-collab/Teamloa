using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
    public class LaurelCrown : BaseArmor
    {
        public override string Name { get { return "LaurelCrown"; } }

        public override int DamBase { get { return 0; } }
        public override int LevelReq { get { return 100; } }
        public override int ACBase { get { return 90; } }

        public override int StrReq { get { return 325; } }
        public override int DexReq { get { return 725; } }
        public override int MenReq { get { return 1025; } }

        public override int InitMinHits { get { return 310; } }
        public override int InitMaxHits { get { return 310; } }
        public override int SellPrice { get { return 64650; } }   // 제작 재료값 43100 + 50% (대장장이 Lv94, 원래 175000)

        public override Class ClassReq { get { return Class.Wizard; } }
        public override ArmorType ArmorType { get { return ArmorType.Helmet; } }

        public LaurelCrown()
            : base(4)
        {
        }

        public LaurelCrown(Serial serial)
            : base(serial)
        {
            m_ItemID = 4;
        }
    }
}
