using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class SamuraiPlate : BaseArmor
	{
		public override string Name { get { return "Samurai Plate"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 202; } }

		public override int StrReq { get { return 633; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 1350; } }
		public override int InitMaxHits { get { return 1350; } }
        public override int SellPrice { get { return 26767; } }   // 제작 재료값 21900 × 1.1 ÷ 성공률 90% (원래 95000)

        public override int APStage
        {
            get
            {
                var ret = 0;
                if (Parent != null)
                {
                    if ((Parent.Class & (Class.Swordsman | Class.Knight)) != 0)
                        ret = 3;
                    else if ((Parent.Class & (Class.Shaman | Class.Wizard)) != 0)
                        ret = 2;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public SamuraiPlate() : base (7)
		{
		}

		public SamuraiPlate(Serial serial) : base (serial)
		{
            m_ItemID = 7;
		}
	}
}
