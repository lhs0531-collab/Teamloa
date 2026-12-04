using System;
using System.IO;

namespace LKCamelot.guildbattle
{
    /// <summary>
    /// 길드 대항전 설정값. 경기 방식(드래곤 쟁탈, 길드석 공성 등)과 무관한 공통 값만 둔다.
    /// </summary>
    public static class GuildBattleConfig
    {
        /// <summary>대항전을 여는 마을 번호(Settings.VillageName 순서). 0 = 영혼의마을.</summary>
        public const int Channel = 0;

        /// <summary>대기실 맵 이름. mapmaster에 큰대전장 맵 파일(ebox4x4.map)을 이 이름으로 등록한다.</summary>
        public const string WaitingMap = "대항전대기실";
        /// <summary>대기실로 들어가는 이동 명령어 이름. gotocmd에 영혼의마을(VilgNum 0)만 등록한다.</summary>
        public const string WaitingGoName = "대항전";
        /// <summary>참가 신청 NPC 위치(대기실 가운데).</summary>
        public const int NpcX = 20, NpcY = 20;

        /// <summary>대항전이 끝났거나 입장하지 못한 사람을 보내는 이동 명령어 이름.</summary>
        public const string ReturnGoName = "마을";

        /// <summary>정기 개최(매달 첫 토요일)를 쓸지.</summary>
        public static bool RegularEnabled = true;
        /// <summary>정기 개최의 개전 시각.</summary>
        public static TimeSpan RegularStartTime = new TimeSpan(19, 0, 0);

        /// <summary>개전 몇 분 전에 신청을 마감하는지.</summary>
        public static int CloseBeforeMinutes = 30;
        /// <summary>제한 시간(분).</summary>
        public static int TimeLimitMinutes = 40;
        /// <summary>종료 후 마을로 돌려보내기까지의 시간(초).</summary>
        public static int ReturnDelaySeconds = 10;

        /// <summary>한 판에 입장하는 길드 수(본선). 그 뒤 순번은 예비.</summary>
        public static int MaxGuilds = 4;
        /// <summary>길드당 입장 인원 상한. 0이면 제한 없음. 수장은 항상 포함한다.</summary>
        public static int MaxPlayersPerGuild = 10;
        /// <summary>신청할 수 있는 길드의 최소 길드원 수. 0이면 제한 없음.</summary>
        public static int MinGuildMembers = 0;

        /// <summary>신청 내역·우승 길드 저장 파일.</summary>
        public static string SaveFile { get { return Settings.rootPath + "worldsaveGuildBattle.txt"; } }

        /// <summary>
        /// 단계를 수동으로 넘기는 운영자 명령어(#대항전 신청시작/마감/개전)를 쓸 수 있는지.
        /// 일정을 건너뛸 수 있어 운영 서버에서는 꺼 둔다. LKDB 폴더에 GuildBattleTest.txt 파일이 있으면 켜진다.
        /// </summary>
        public static bool TestCommands
        {
            get { return File.Exists(Settings.rootPath + "GuildBattleTest.txt"); }
        }
    }
}
