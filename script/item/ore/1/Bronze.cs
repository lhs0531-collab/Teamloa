using LKCamelot.model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.item
{
    public class Bronze : BaseOre
    {
        public override string Name { get { return "청동"; } }
        public override bool IsJewelry { get { return true; } }
        // 화덕 합금 제련(구리 + 철) 경험치: 청동 광맥(monstermaster 156)의 XP를 그대로 쓴다
        public const int NodeIndex = 156;
        public override int XP
        {
            get
            {
                var row = GameData.getInstance().GetMob(NodeIndex);
                return row == null ? 0 : Convert.ToInt32(row["XP"]);
            }
        }
        public override int SellPrice { get { return 600; } }

        public Bronze()
            : base(79)
        {
        }

        public Bronze(Serial serial)
            : base(serial)
        {
            m_ItemID = 79;
        }
    }

}
