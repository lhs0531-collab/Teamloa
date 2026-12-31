using System.Collections.Generic;

namespace LKCamelot.script.spells
{
    /// <summary>
    /// 마법창에 보이는 한글 이름. 원작처럼 마법책은 영어 이름 그대로 두고 마법창에서만 한글로 보인다.
    /// 영어 이름(Spell.Name)은 판정(데몬데스, Settings.NoSpell 등)에 쓰이므로 바꾸지 않는다.
    /// 목록: docs/plan/LOA_spell_korean_names.md. 이름에 쉼표(,)를 넣으면 클라이언트가 쉼표 앞까지만 보여 준다.
    /// </summary>
    public static class SpellKoreanNames
    {
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>()
        {
            { "COME BACK", "복귀" },
            { "ELECTRONIC BALL", "전기장" },
            { "FIRE BALL", "화염장" },
            { "FIRE SHOT", "화염산탄" },
            { "FIRE WALL", "불벽" },
            { "FLAME ROUND", "원형불파도" },
            { "FLAME WAVE", "불파도" },
            { "HEAL", "회복" },
            { "ICE BAG", "얼음봉다리" },
            { "ICE WALL", "얼음벽" },
            { "LIGHTNING", "줄전기" },
            { "LIGHTNING WALL", "전기벽" },
            { "OBLIVION", "망각" },
            { "PICK UP", "줍기" },
            { "PLUS HEAL", "공력주입" },
            { "STARTING POINT", "원점" },
            { "TELEPORT", "공간이동" },
            { "THUNDER CROSS", "십자형전기" },
            { "THUNDER STROKE", "벼락충격파" },
            { "TRACE", "흔적" },
            { "VIEW", "탐지" },
            { "ZIG ZAG", "지그재그" },
            { "MAGIC SHIELD", "마법방패" },
            { "SHARP EYE", "탐색" },
            { "SIDEWINDER", "독사출격" },
            { "TEAGUE SHIELD", "태극방패" },
            { "TRANSPARENCY", "은신" },
            { "FRAME STRIKE", "화염락뢰" },
            { "MAGIC ARMOR", "마법갑옷" },
            { "MENTAL SWORD", "광선검" },
            { "TWISTER", "회전풍" },
            { "DEMON DEATH", "복마검법" },
            { "EXECUTION", "사형집행" },
            { "FLYING SWORD", "비검술" },
            { "GUARDIAN SWORD", "호신검" },
            { "TRIPLE", "삼중타" },
            { "ASSASSIN", "뇌전살수" },
            { "ASSASSIN SPECIAL", "벼락진노" },
            { "BLACK HAND", "흑사장" },
            { "DEADLY MESSENGER", "저승사자" },
            { "FIRE PROTECTOR", "불꽃갑옷" },
            { "MAGMA HAND", "열사장" },
            { "NOSEBLEED", "코피" },
            { "RADIATION", "방사능" },
            { "REVELATION", "계시" },
            { "STONE CURSE", "돌의저주" },
            { "WAKONDA", "천상의숨결" },
            { "WINDY SPIRIT", "바람의정령" },
            { "BIG BANG", "빅뱅" },
            { "BUTTERFLY", "나비" },
            { "CURVE SHOCK", "커브쇼크" },
            { "DEADLY BOOM", "죽음의폭탄" },
            { "DRAGON OF FIRE", "화룡" },
            { "FIRE HAWK", "불새" },
            { "FIREFLY", "불나방" },
            { "FREEZING", "냉동" },
            { "GRAND BIG BANG", "그랜드빅뱅" },
            { "HAIL STORM", "우박" },
            { "MEDUSA", "메두사" },
            { "RAINBOW ARMOR", "무지개갑옷" },
            { "RECALL", "소환" },
            { "SHOKE", "감전" },
            { "SILVER SCREEN", "은막성신" },
            { "THUNDER STORM", "뇌전" },
            { "TWIN COBRA", "코브라" },
            { "ULTRA BIG BANG", "울트라빅뱅" },
            { "WILD MONK", "파계승" },
        };

        /// <summary>영어 이름에 맞는 한글 이름. 목록에 없으면 영어 이름을 그대로 돌려준다.</summary>
        public static string Get(string name)
        {
            string kor;
            if (name != null && Names.TryGetValue(name, out kor))
                return kor;
            return name;
        }
    }
}
