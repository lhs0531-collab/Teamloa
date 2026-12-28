using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace LKCamelot.model
{
    /// <summary>유저별 보안확인(캡챠) 상태. 접속을 끊어도 서버가 켜져 있는 동안 유지해, 재접속으로 피하지 못하게 한다.</summary>
    public sealed class CaptchaState
    {
        public string Answer;           // 답을 기다리는 문제의 정답. 없으면 null
        public string Question;         // 유저에게 보여 주는 문제
        public long NextAt;             // 다음 문제를 보낼 시각. 0이면 아직 정하지 않음
        public long Deadline;           // 이때까지 답하지 않으면 접속을 끊는다
        public long NextNoticeAt;       // 문제를 다시 알릴 시각
        public int WrongCount;
        public bool Failed;             // 답하지 못해 접속이 끊긴 유저. 맞힐 때까지 접속할 때마다 바로 묻는다

        public void Reset()
        {
            Answer = null;
            Question = null;
            NextAt = 0;
            Deadline = 0;
            NextNoticeAt = 0;
            WrongCount = 0;
            Failed = false;
        }
    }

    /// <summary>
    /// 이웃해제 이벤트. 진행 중에는 레벨로 걸린 이웃이 모두 풀린다. #이웃벤·중복 아이피는 풀리지 않는다(Player.IsNeighbor).
    /// 골드로 받은 해제(CitizenPass)는 시작할 때 무효가 되고, 끝나면 모두 원래 이웃 상태로 돌아간다. 비용은 돌려주지 않는다.
    /// 진행 중에는 운영자를 뺀 모든 접속자에게 무작위 시각에 문제(숫자 따라 쓰기, +, -, * 계산)를 보내고, 제한 시간 안에 @제출로 답하지 않으면 접속을 끊는다.
    /// GM 명령어(#이웃해제)와 서버 창(배율 탭)이 같이 쓴다. 배율 이벤트처럼 서버를 다시 켜면 끝난다.
    /// </summary>
    public static class NeighborEvent
    {
        private const int CodeLength = 4;
        private const int LoginDelay = 10 * Settings.Second;    // 재접속 직후 다시 묻기까지의 시간

        private static readonly object Sync = new object();
        private static volatile bool running;
        private static long endAt;      // Sync 안에서만 읽고 쓴다

        /// <summary>서버 창 배율 탭에 남길 기록. 다른 스레드에서 쌓고 화면 타이머가 꺼내 간다.</summary>
        public static readonly ConcurrentQueue<string> Log = new ConcurrentQueue<string>();

        public static bool Running { get { return running; } }

        /// <summary>남은 시간(분, 올림). 진행 중이 아니면 0.</summary>
        public static long RemainingMinutes
        {
            get
            {
                lock (Sync)
                {
                    long left = endAt - Server.tickcount.ElapsedMilliseconds;
                    if (!running || left <= 0)
                        return 0;
                    return (left + Settings.Minute - 1) / Settings.Minute;
                }
            }
        }

        /// <summary>이벤트를 시작한다. 이미 진행 중이면 남은 시간만 새로 맞춘다.</summary>
        public static void Start(long duration)
        {
            lock (Sync)
            {
                bool fresh = !running;
                endAt = Server.tickcount.ElapsedMilliseconds + duration;
                if (fresh)
                {
                    ResetPlayers();
                    running = true;
                }

                long minutes = duration / Settings.Minute;
                Announce(string.Format("이웃해제 이벤트가 {0}분 적용되었습니다.", minutes));
                Announce("골드로 받은 해제는 무효이며, 끝나면 모두 원래대로 돌아갑니다.");
                Announce("이벤트 중 보안확인 문제에 답하지 않으면 접속이 종료됩니다.");

                if (fresh)
                {
                    foreach (var player in OnlinePlayers())
                        player.RefreshNeighborStats();
                }
            }
        }

        /// <summary>이벤트를 끝내고 모두 원래 이웃 상태로 되돌린다. 진행 중이 아니면 false.</summary>
        public static bool Stop()
        {
            lock (Sync)
            {
                if (!running)
                    return false;

                ResetPlayers();
                running = false;
                endAt = 0;
                Announce("이웃해제 이벤트가 종료되었습니다.");

                foreach (var player in OnlinePlayers())
                {
                    player.RefreshNeighborStats();
                    if (player.IsNeighbor && !player.BenNeighbor && !player.IPNeighbor)     // 벤·중복 아이피는 이벤트 중에도 이웃이었다
                        Say(player, "이웃 나라 백성이 되었습니다.");
                }
                return true;
            }
        }

        /// <summary>1초마다 부른다(WorldTimer). 시간이 다 됐으면 끝내고, 아니면 접속자마다 보안확인을 처리한다.</summary>
        public static void Tick()
        {
            if (!running)
                return;

            long now = Server.tickcount.ElapsedMilliseconds;
            lock (Sync)
            {
                if (running && now >= endAt)
                {
                    Stop();
                    Log.Enqueue("이웃해제 이벤트 시간 종료");
                    return;
                }
            }

            foreach (var player in OnlinePlayers())
            {
                // 한 명에서 난 예외가 나머지 접속자의 처리를 막지 않게 한다.
                try
                {
                    if (!Settings.GMS.Contains(player.Name))
                        TickCaptcha(player, now);
                }
                catch (Exception e)
                {
                    Console.WriteLine("[{0}] NeighborEvent.Tick exception ({1}): {2}", DateTime.Now, player.Name, e);
                }
            }
        }

        /// <summary>접속할 때 부른다. 답하지 않고 나갔거나 답하지 못해 끊긴 유저에게는 곧바로 새 문제를 낸다.</summary>
        public static void OnLogin(Player player)
        {
            if (!running)
                return;

            var state = player.Captcha;
            lock (state)
            {
                if (state.Answer == null && !state.Failed)
                    return;
                state.Answer = null;
                state.NextAt = Server.tickcount.ElapsedMilliseconds + LoginDelay;
            }
        }

        /// <summary>유저 명령어 @제출 [답]. 띄어 쓴 답도 붙여서 비교한다.</summary>
        public static void Submit(Player player, string[] args)
        {
            string answer = string.Concat(args.Skip(1)).Trim('\0');

            bool kick = false;
            var state = player.Captcha;
            lock (state)
            {
                if (!running || state.Answer == null)
                {
                    Say(player, "지금은 제출할 보안확인 문제가 없습니다.");
                    return;
                }

                if (answer.Length == 0)
                {
                    Say(player, "@제출 [답]");
                    return;
                }

                if (answer == state.Answer)
                {
                    state.Answer = null;
                    state.Failed = false;
                    state.NextAt = NextTime(Server.tickcount.ElapsedMilliseconds);
                    Say(player, "[보안확인] 확인되었습니다.");
                    return;
                }

                state.WrongCount++;
                kick = state.WrongCount >= Settings.CaptchaMaxWrong;
                if (kick)
                    Fail(state);
                else
                    Say(player, string.Format("[보안확인] 틀렸습니다. 남은 기회 {0}번", Settings.CaptchaMaxWrong - state.WrongCount));
            }

            if (kick)
                Kick(player, "보안확인 " + Settings.CaptchaMaxWrong + "번 틀림");
        }

        private static void TickCaptcha(Player player, long now)
        {
            var state = player.Captcha;
            lock (state)
            {
                if (state.NextAt == 0)
                    state.NextAt = NextTime(now);

                if (state.Answer == null)
                {
                    if (now < state.NextAt)
                        return;

                    MakeQuestion(state);
                    state.WrongCount = 0;
                    state.Deadline = now + Settings.CaptchaTimeLimit;
                    state.NextNoticeAt = now;
                }

                if (now < state.Deadline)
                {
                    if (now >= state.NextNoticeAt)
                    {
                        state.NextNoticeAt = now + Settings.CaptchaNoticeInterval;
                        long seconds = (state.Deadline - now + Settings.Second - 1) / Settings.Second;
                        // 본인에게만 보이는 말풍선(3초). 클라이언트가 말풍선 글을 채팅창에도 한 줄 쓰므로 문제만 짧게 넣는다.
                        player.client.SendPacket(new UpdateCharChatBox(player.m_Serial, "보안확인: " + state.Question).Compile());
                        Notice(player, string.Format("[보안확인] {0}   @제출 [답] 입력 (남은 {1}초)", state.Question, seconds));
                    }
                    return;
                }

                Fail(state);
            }
            Kick(player, "보안확인 미입력");
        }

        /// <summary>숫자 따라 쓰기와 +, -, * 빈칸 채우기를 반반 섞어 낸다. 답은 항상 0 이상의 정수다.</summary>
        private static void MakeQuestion(CaptchaState state)
        {
            if (Util.RandomMinMax(0, 1) == 0)
            {
                string code = string.Empty;
                for (int i = 0; i < CodeLength; i++)
                    code += Util.RandomMinMax(0, 9);
                state.Answer = code;
                state.Question = string.Join(" ", code.ToCharArray()) + " 붙여 쓰기";
                return;
            }

            // 뺄셈은 덧셈을 뒤집어 만들어 음수가 나오지 않게 한다.
            // 0은 뺄셈의 결과로만 나온다(9 - 9 = 0). 덧셈·곱셈에는 쓰지 않는다.
            int kind = Util.RandomMinMax(0, 2);
            int x = Util.RandomMinMax(kind == 1 ? 0 : 1, 9);
            int y = Util.RandomMinMax(1, 9);
            int[] parts;
            string sign;
            switch (kind)
            {
                case 0: sign = "+"; parts = new[] { x, y, x + y }; break;
                case 1: sign = "-"; parts = new[] { x + y, y, x }; break;
                default: sign = "*"; parts = new[] { x, y, x * y }; break;
            }

            int blank = Util.RandomMinMax(0, 2);
            var shown = parts.Select((n, i) => i == blank ? "?" : n.ToString()).ToArray();
            state.Answer = parts[blank].ToString();
            state.Question = string.Format("{0} {1} {2} = {3}", shown[0], sign, shown[1], shown[2]);
        }

        private static void Fail(CaptchaState state)
        {
            state.Answer = null;
            state.Failed = true;
        }

        private static void Kick(Player player, string reason)
        {
            // 처리하는 사이에 이벤트가 끝났으면 끊지 않는다.
            if (!running || !player.loggedIn || player.client == null)
                return;

            Log.Enqueue(string.Format("{0} 접속 종료 ({1}, {2})", player.Name, reason, player.Map));
            player.loggedIn = false;
            World.w_server.Disconnect(player.client.connection);
        }

        private static long NextTime(long now)
        {
            return now + Util.RandomMinMax(Settings.CaptchaIntervalMin / Settings.Second, Settings.CaptchaIntervalMax / Settings.Second) * (long)Settings.Second;
        }

        private static void ResetPlayers()
        {
            foreach (var player in PlayerHandler.getSingleton().Total.Values.Where(xe => xe != null))
            {
                player.CitizenPass = false;
                lock (player.Captcha)
                    player.Captcha.Reset();
            }
        }

        private static List<Player> OnlinePlayers()
        {
            return PlayerHandler.getSingleton().Total.Values.Where(xe => xe != null && xe.loggedIn && xe.client != null).ToList();
        }

        private static void Announce(string text)
        {
            World.SendToAll(new QueDele("all", new UpdateChatBox(0xff, 0x7e, 15461, text).Compile()));
        }

        private static void Notice(Player player, string text)
        {
            player.client.SendPacket(new UpdateChatBox(0xff, 0x7e, 15461, text).Compile());
        }

        private static void Say(Player player, string text)
        {
            player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, text).Compile());
        }
    }
}
