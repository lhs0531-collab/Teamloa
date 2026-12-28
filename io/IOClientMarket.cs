using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;

namespace LKCamelot.io
{
    /// <summary>
    /// 게시판(N키). 위탁판매에 올라온 물건을 보고 산다. 거래 처리는 model/Market.cs에 있다.
    ///
    /// 클라이언트가 보내는 것(번호는 2바이트, 끝의 0은 복호화에서 잘려 짧게 온다)
    ///   0x30 게시판 목록 / 0x3E 공지사항 목록 : 번호 0은 처음부터, 그 밖에는 화면 마지막 줄의 번호([다음읽기])
    ///   0x31 / 0x3F 글 읽기(더블클릭), 0x32 / 0x40 글쓰기
    /// 공지사항을 보다가 창을 닫고 N키로 다시 열면 게시판에서도 0x3E·0x3F를 보내므로, 마지막에 보낸 목록(boardNotice)으로 구분한다.
    /// </summary>
    public partial class IOClient
    {
        const int BoardPage = 20;                       // 한 번에 보내는 줄 수
        const int BoardListGap = 300;                   // 목록 요청 최소 간격(ms)
        const int BuyConfirmMin = 1 * Settings.Second;  // 같은 물건을 이 시간 뒤부터
        const int BuyConfirmMax = 15 * Settings.Second; // 이 시간 안에 다시 더블클릭하면 산다

        private bool boardNotice;
        private long boardListAt = -BoardListGap;
        private int buyNumber;                          // 상세를 보여 준 물건 번호(0이면 없음)
        private long buyShownAt;

        private void HandleBoard(byte[] data)
        {
            if (player == null || !player.loggedIn)
                return;

            int number = (data.Length > 1 ? data[1] : 0) | (data.Length > 2 ? data[2] << 8 : 0);
            switch (data[0])
            {
                case 0x30:
                case 0x3E:
                    if (Server.tickcount.ElapsedMilliseconds - boardListAt < BoardListGap)
                        return;
                    boardListAt = Server.tickcount.ElapsedMilliseconds;
                    if (number == 0)
                        boardNotice = data[0] == 0x3E;
                    buyNumber = 0;
                    if (boardNotice)
                        SendBoardNotice(number);
                    else
                        SendBoardList(number);
                    // 클라이언트는 창을 닫을 때 목록만 지우고 본문은 남겨 둔다. 처음부터 열 때 이전 본문("샀습니다" 등)을 덮어쓴다.
                    if (number == 0)
                        SendPacket(new BoardText(boardNotice ? "제목을 더블클릭하면 내용이 나옵니다."
                            : "물건을 더블클릭하면 설명이 나옵니다.").Compile());
                    break;

                case 0x31:
                case 0x3F:
                    if (boardNotice)
                        SendPacket(new BoardText(NoticeText()).Compile());
                    else
                        ReadBoard(number);
                    break;

                case 0x32:
                case 0x40:
                    Market.Say(player, "글쓰기는 사용하지 않습니다. 물건은 위탁판매사에게 맡기세요. (@이동 교환)");
                    break;
            }
        }

        private void SendBoardList(int below)
        {
            var list = Market.OnSale(below, BoardPage);
            if (list.Count == 0)
            {
                // 줄을 하나도 보내지 않으면 창이 열리지 않는다.
                if (below == 0)
                    SendPacket(new BoardLine(0, "올라온 물건이 없습니다.").Compile());
                else
                    Market.Say(player, "마지막 목록입니다.");
                return;
            }
            foreach (var x in list)
                SendPacket(new BoardLine(x.Number, string.Format("{0} {1}  {2:N0}원",
                    x.OwnedBy(player) ? "[내 물건]" : "[판매]", Market.ItemName(x.Item), x.Price)).Compile());
        }

        private void ReadBoard(int number)
        {
            if (number == 0)
                return;

            long now = Server.tickcount.ElapsedMilliseconds;
            long passed = now - buyShownAt;
            if (number == buyNumber && passed < BuyConfirmMin)
                return;                                 // 더블클릭이 겹쳐 들어온 것
            bool confirmed = number == buyNumber && passed <= BuyConfirmMax;
            buyNumber = 0;

            string message;
            if (confirmed)
            {
                Market.Buy(player, number, out message);
                Market.Say(player, message);
                SendPacket(new BoardText(message).Compile());
                return;
            }

            var x = Market.Find(number);
            if (x == null)
                message = "이미 팔렸거나 내려간 물건입니다.";
            else if (x.OwnedBy(player))
                message = "내가 올린 물건입니다.";
            else
            {
                buyNumber = number;
                buyShownAt = now;
                message = ItemText(x);
            }
            SendPacket(new BoardText(message).Compile());
        }

        /// <summary>물건 상세. 판매자는 표시하지 않는다.</summary>
        private string ItemText(MarketListing x)
        {
            var lines = new List<string>
            {
                Market.ItemName(x.Item),
                string.Format("가격: {0:N0}원", x.Price),
                "사려면 1초 뒤 다시 더블클릭 (15초 안)",
                "",
            };
            // 인벤토리 설명에서 첫 줄(이름)과 상점 매매가격을 뺀 나머지: 직업, 레벨, 필요 능력치, 성능, 내구도
            lines.AddRange(x.Item.ParsedStats.Split('\n').Skip(1).Select(xe => xe.Trim())
                .Where(xe => xe.Length > 0 && !xe.StartsWith("매매가격") && !xe.StartsWith("판매가격")));
            return string.Join("\r\n", lines);
        }

        private void SendBoardNotice(int below)
        {
            if (below == 0)
                SendPacket(new BoardLine(1, "[안내] 위탁판매 이용 방법").Compile());
        }

        private static string NoticeText()
        {
            return string.Join("\r\n",
                "위탁판매 이용 방법",
                "",
                "[팔기] @이동 교환 → 12시, 6시의 위탁판매사에게",
                "아이템을 끌어놓고 '@판매 가격'을 입력합니다.",
                "[사기] 게시판에서 물건을 더블클릭하고,",
                "1초 뒤 같은 물건을 다시 더블클릭합니다.",
                "",
                string.Format("등록비 {0}% (환불 없음)", Settings.MarketRegisterPercent),
                string.Format("판매 수수료 {0}%", Settings.MarketFeePercent),
                string.Format("기간 {0}일, 한 사람 {1}개까지", Settings.MarketDays, Settings.MarketMaxPerPlayer),
                "판매 대금은 위탁판매사에게서 받습니다.");
        }

        static readonly object WriteMarketLock = new object();
        public static void WriteMarketLog(string line)
        {
            lock (WriteMarketLock)
            {
                string path = Settings.LogPath + DateTime.Now.ToString("yyyyMMdd") + "\\";
                if (!System.IO.Directory.Exists(path))
                    System.IO.Directory.CreateDirectory(path);
                System.IO.File.AppendAllText(path + DateTime.Now.ToString("yyyyMMdd") + "_Log_Market.txt", line + Environment.NewLine);
            }
        }
    }
}
