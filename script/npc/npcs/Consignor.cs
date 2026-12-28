using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;

namespace LKCamelot.script.npc
{
    /// <summary>
    /// 위탁판매사. 아이템을 끌어놓고 '@판매 가격'으로 올리고, 클릭하면 내가 올린 물건만 창으로 보여 준다.
    /// 창에서 해제·재등록·대금 수령을 한다. 사는 것은 게시판(N키)에서 한다. 규칙과 거래 처리는 model/Market.cs에 있다.
    /// </summary>
    public class Consignor : BaseNPC
    {
        public override string Name { get { return "위탁판매사"; } }
        public override List<string> ChatString
        {
            get
            {
                return new List<string>()
                {
                    "물건을 저에게 맡기면 대신 팔아 드립니다.",
                    "저를 누르면 내가 맡긴 물건을 볼 수 있습니다.",
                    "맡긴 물건은 게시판(N키)에서 누구나 살 수 있습니다.",
                };
            }
        }

        public override byte Sprite { get { return 2; } }
        public override byte aSpeed { get { return 4; } }
        public override byte aFrames { get { return 4; } }
        public override int EventRange { get { return 6; } }

        // 다른 NPC처럼 주기적으로 사라졌다 다시 나타나지 않는다.
        public override int AliveTime { get { return 0; } }

        // 창에 쓰는 아이콘(클라이언트 item.atz 번호)
        const int IconBlank = 39, IconScroll = 162, IconGold = 41, IconBag = 26, IconQuestion = 0;

        public Consignor(Serial serial, int Channel, string Map, Point2D point)
            : base(serial)
        {
            base.m_Channel = Channel;
            base.m_Map = Map;
            base.m_Loc = new Point2D(point.X, point.Y);
        }

        private bool Near(Player player)
        {
            return player != null && player.loggedIn && player.client != null
                && player.m_Channel == this.m_Channel && player.Map == this.m_Map
                && World.Dist2d(player.Loc, this.m_Loc) <= EventRange;
        }

        #region 등록
        public override void Event_Give(Player player, item.Item giveitem, int amount)
        {
            if (player == null || giveitem == null)
                return;
            if (!Near(player))
            {
                Market.Say(player, "위탁판매사에게 가까이 가세요.");
                return;
            }

            // 여러 명이 동시에 등록해도 섞이지 않게 끌어놓은 아이템은 유저별로 기억한다. 아이템은 아직 인벤토리에 있다.
            player.MarketPending = null;
            string reason = Market.BannedReason(giveitem);
            if (reason != null)
            {
                Market.Say(player, reason);
                return;
            }
            if (amount < giveitem.Quantity)
            {
                Market.Say(player, string.Format("묶음 전체({0}개)만 올릴 수 있습니다.", giveitem.Quantity));
                return;
            }
            player.MarketPending = giveitem;
            Market.Say(player, string.Format("[{0}] 가격을 입력하세요. 예) @판매 500000", Market.ItemName(giveitem)));
            Market.Say(player, string.Format("등록비 {0}%는 돌려받을 수 없습니다.", Settings.MarketRegisterPercent));
        }

        public override void Event_Message(Player player, string[] str2, string str)
        {
            if (!Near(player))
                return;

            string message;
            var words = str2.Where(xe => xe.Length > 0).ToArray();
            string value = words.Length > 1 ? words[1] : "";
            switch (words.Length > 0 ? words[0] : "")
            {
                case "@판매":
                    ulong price;
                    if (words.Length != 2 || !ulong.TryParse(value.Replace(",", ""), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out price))
                    {
                        Market.Say(player, "가격은 숫자로 입력하세요. 예) @판매 500000");
                        return;
                    }
                    if (player.MarketPending == null)
                    {
                        Market.Say(player, "먼저 팔 아이템을 저에게 끌어놓으세요.");
                        return;
                    }
                    if (Market.Register(player, player.MarketPending, price, out message))
                        player.MarketPending = null;
                    Market.Say(player, message);
                    return;

                // 창에서 고르기가 안 될 때 대신 쓰는 명령어. 번호는 '@내물건'에 나오는 순서다.
                case "@내물건":
                    ShowText(player);
                    return;
                case "@해제":
                    var release = Pick(player, value);
                    if (release == null)
                        return;
                    Market.Release(player, release.Number, out message);
                    Market.Say(player, message);
                    return;
                case "@재등록":
                    if (value == "전체")
                        Market.Relist(player, Market.Mine(player).Select(xe => xe.Number).ToList(), out message);
                    else
                    {
                        var relist = Pick(player, value);
                        if (relist == null)
                            return;
                        Market.Relist(player, new[] { relist.Number }, out message);
                    }
                    Market.Say(player, message);
                    return;
                case "@수령":
                    Market.Claim(player, out message);
                    Market.Say(player, message);
                    return;
            }
        }

        private static MarketListing Pick(Player player, string value)
        {
            int index;
            var mine = Market.Mine(player);
            if (int.TryParse(value, out index) && index >= 1 && index <= mine.Count)
                return mine[index - 1];
            Market.Say(player, "번호를 확인하세요. '@내물건'으로 볼 수 있습니다.");
            return null;
        }

        private static void ShowText(Player player)
        {
            var mine = Market.Mine(player);
            Market.Say(player, string.Format("내 물건 {0}/{1}, 받을 대금 {2:N0}원", mine.Count, Settings.MarketMaxPerPlayer, Market.ProceedsOf(player)));
            for (int i = 0; i < mine.Count; i++)
                Market.Say(player, string.Format("{0}. {1} {2:N0}원 {3}", i + 1, Market.ItemName(mine[i].Item), mine[i].Price, State(mine[i])));
        }

        private static string State(MarketListing listing)
        {
            return listing.Expired ? "만료" : "판매중";
        }

        private static void ShowHelp(Player player)
        {
            Market.Say(player, "팔 아이템을 저에게 끌어놓고 '@판매 가격'을 입력하세요.");
            Market.Say(player, string.Format("등록비 {0}%, 판매 수수료 {1}%, 기간 {2}일, 최대 {3}개. 환불은 없습니다.",
                Settings.MarketRegisterPercent, Settings.MarketFeePercent, Settings.MarketDays, Settings.MarketMaxPerPlayer));
            Market.Say(player, "명령어: @내물건, @해제 번호, @재등록 번호(또는 전체), @수령");
        }
        #endregion

        #region 창
        public override bool Event_Click(Player player)
        {
            if (Near(player))
                ShowMain(player);
            else
                Market.Say(player, "위탁판매사에게 가까이 가세요.");
            return true;
        }

        /// <summary>
        /// 창에서 고른 칸을 처리한다. 창을 띄운 뒤에 물건이 팔려 순서가 바뀔 수 있으므로,
        /// 지금 목록이 아니라 창을 띄울 때 유저별로 적어 둔 칸(player.MarketMenu)을 본다.
        /// </summary>
        public override void Buy(Player player, int buyslot)
        {
            if (!Near(player))
                return;
            var menu = player.MarketMenu;
            if (menu == null || buyslot < 0 || buyslot >= menu.Count || menu[buyslot].Action == null)
                return;
            menu[buyslot].Action();
        }

        private void ShowMain(Player player)
        {
            var mine = Market.Mine(player);
            var cells = new List<MenuCell>();
            foreach (var x in mine)
            {
                int number = x.Number;
                cells.Add(new MenuCell(x.Item.m_ItemID, Market.ItemName(x.Item), Won(x.Price) + " " + State(x), () => ShowOne(player, number)));
            }
            while (cells.Count < 8)
                cells.Add(new MenuCell(IconBlank, "", "", null));

            // 셋째 줄: 메뉴
            var expired = mine.Where(xe => xe.Expired).ToList();
            ulong fee = 0;
            foreach (var x in expired)
                fee += Market.RegisterFee(x.Price);
            cells.Add(new MenuCell(IconScroll, "전체 재등록", expired.Count == 0 ? "만료된 물건 없음" : string.Format("{0}개 등록비 {1}", expired.Count, Won(fee)),
                () => Do(player, Relist(player, expired.Select(xe => xe.Number).ToList()))));
            cells.Add(new MenuCell(IconGold, "대금 수령", Won(Market.ProceedsOf(player)), () =>
            {
                string message;
                Market.Claim(player, out message);
                Do(player, message);
            }));
            cells.Add(new MenuCell(IconQuestion, "등록 방법", "더블클릭하세요", () => ShowHelp(player)));

            Show(player, string.Format("위탁판매 {0}/{1}", mine.Count, Settings.MarketMaxPerPlayer), cells);
        }

        private void ShowOne(Player player, int number)
        {
            var x = Market.Mine(player).FirstOrDefault(xe => xe.Number == number);
            if (x == null)
            {
                Do(player, "이미 팔렸거나 내린 물건입니다.");
                return;
            }

            var cells = new List<MenuCell>();
            if (x.Expired)
                cells.Add(new MenuCell(IconScroll, "재등록", "등록비 " + Won(Market.RegisterFee(x.Price)), () => Do(player, Relist(player, new List<int> { number }))));
            cells.Add(new MenuCell(IconBag, "해제", "인벤토리로 받기", () =>
            {
                string message;
                Market.Release(player, number, out message);
                Do(player, message);
            }));
            cells.Add(new MenuCell(IconQuestion, "뒤로", "", () => ShowMain(player)));
            Show(player, Market.ItemName(x.Item), cells);
        }

        private static string Relist(Player player, List<int> numbers)
        {
            string message;
            Market.Relist(player, numbers, out message);
            return message;
        }

        /// <summary>결과를 알리고 첫 화면을 다시 그린다.</summary>
        private void Do(Player player, string message)
        {
            Market.Say(player, message);
            ShowMain(player);
        }

        private void Show(Player player, string title, List<MenuCell> cells)
        {
            player.MarketMenu = cells;
            player.client.SendPacket(new MenuWindow(this.m_Serial, title, cells).Compile());
        }

        /// <summary>이 창은 쉼표를 글자로 쓸 수 없어 "50만원", "1억2000만원"처럼 표시한다.</summary>
        public static string Won(ulong amount)
        {
            if (amount == 0)
                return "0원";
            var sb = new StringBuilder();
            if (amount >= 100000000)
                sb.Append(amount / 100000000).Append("억");
            if (amount / 10000 % 10000 > 0)
                sb.Append(amount / 10000 % 10000).Append("만");
            if (amount % 10000 > 0)
                sb.Append(amount % 10000);
            return sb.Append("원").ToString();
        }
        #endregion
    }
}
