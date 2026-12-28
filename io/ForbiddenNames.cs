using System;
using System.Collections.Generic;
using System.Linq;

namespace LKCamelot.io
{
    /// <summary>
    /// 캐릭터 생성 금지어. 여기 목록에 추가하고 빌드하면 된다.
    /// 영문은 대소문자를 가리지 않는다. (캐릭터 이름은 대문자로 저장된다) 이미 만들어진 캐릭터에는 적용되지 않는다.
    /// </summary>
    public static class ForbiddenNames
    {
        /// <summary>이 말이 들어가기만 해도 막는다. (예: GM → GM1, XGMX)</summary>
        public static readonly List<string> Contains = new List<string>()
        {
            "GM",
            "도우미",
        };

        /// <summary>정확히 이 이름만 막는다. (예: "운영"을 넣으면 운영만 막고 운영왕은 허용)</summary>
        public static readonly List<string> Exact = new List<string>()
        {
            "뻐꾸기",       // 정각 알림 "[뻐꾸기] : N시!!!"를 흉내 낼 수 있다

            // NPC 이름 (script/npc/npcs). NPC를 그대로 흉내 내는 이름만 막고, 미소년·요리달인 같은 이름은 허용한다.
            "알리아스",
            "아놀드",
            "아론",
            "로엔",
            "소년",
            "노점상",
            "점원",
            "중매사",
            "위탁판매사",
            "대전장",
            "QUESTER",
            "초성퀴즈",
            "달인",
            "평민",
            "기사",
            "검객",
            "샤먼",
            "위저드",
        };

        /// <summary>이 이름으로 캐릭터를 만들 수 없으면 true</summary>
        public static bool IsForbidden(string name)
        {
            if (string.IsNullOrEmpty(name))
                return true;
            string upper = name.ToUpper();
            return Exact.Any(w => upper == w.ToUpper())
                || Contains.Any(w => upper.Contains(w.ToUpper()));
        }
    }
}
