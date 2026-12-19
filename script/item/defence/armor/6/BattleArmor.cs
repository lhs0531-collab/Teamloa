using LKCamelot.library;
using LKCamelot.model;

namespace LKCamelot.script.item
{
	public class BattleArmor : BaseArmor
	{
		public override string Name { get { return "Battle Armor"; } }

		public override int DamBase { get { return 0; } }
		public override int ACBase { get { return 128; } }

		public override int StrReq { get { return 401; } }
		public override int DexReq { get { return 0; } }

		public override int InitMinHits { get { return 880; } }
		public override int InitMaxHits { get { return 880; } }
        public override int SellPrice { get { return 13145; } }   // 제작 재료값 11950 + 10% (원래 50000)

        public override int APStage
        {
            get
            {
                var ret = 0;
                if (Parent != null)
                {
                    if ((Parent.Class & (Class.Swordsman | Class.Knight)) != 0)
                        ret = 2;
                    else if ((Parent.Class & (Class.Shaman | Class.Wizard)) != 0)
                        ret = 1;
                }
                return ret;
            }
        }

		public override Class ClassReq { get { return 0; } }
		public override ArmorType ArmorType { get { return ArmorType.Armor; } }

		public BattleArmor() : base (6)
		{
		}

		public BattleArmor(Serial serial) : base (serial)
		{
            m_ItemID = 6;
		}
	}
}
