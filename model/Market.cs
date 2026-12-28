using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.model
{
    /// <summary>위탁판매에 올라간 물건 하나. 아이템은 World.NewItems에서 빠져 여기에만 있다.</summary>
    public class MarketListing
    {
        public script.item.Item Item;
        public ulong Price;
        public int SellerSerial;
        public string SellerName;
        public int Number;              // 게시판 글 번호(1~65535). 재등록하면 새 번호를 받는다.
        public DateTime Expires;

        public bool Expired { get { return DateTime.Now >= Expires; } }

        public bool OwnedBy(Player player)
        {
            return player != null && (int)player.m_Serial == SellerSerial && player.Name == SellerName;
        }
    }

    /// <summary>판매자가 아직 받지 않은 판매 대금(수수료를 뺀 금액).</summary>
    public class MarketProceeds
    {
        public int SellerSerial;
        public string SellerName;
        public ulong Amount;
    }

    /// <summary>
    /// 위탁판매(거래소). 위탁판매사(Consignor)에서 등록·해제·재등록·수령을 하고 게시판(N키, IOClientMarket)에서 산다.
    ///
    /// 아이템 복사 방지 원칙: 아이템은 항상 한 곳에만 있다(World.NewItems 또는 Listings).
    /// 옮길 때는 새로 만들거나 Clone()하지 않고 같은 객체를 옮기며, 먼저 뺀 다음에 넣는다.
    /// 등록·구매·해제·재등록·수령과 1:1 거래(@교환, 중매사), 월드 저장은 모두 Sync를 잡고 한다.
    /// </summary>
    public static class Market
    {
        public static readonly object Sync = new object();

        private static readonly Dictionary<int, MarketListing> Listings = new Dictionary<int, MarketListing>();     // 글 번호 → 물건
        private static readonly Dictionary<int, MarketProceeds> Proceeds = new Dictionary<int, MarketProceeds>();   // 판매자 시리얼 → 대금
        private static int lastNumber = 1;      // 1번 글이 마지막 줄이면 클라이언트가 [다음읽기]를 보내지 않으므로 2번부터 쓴다

        /// <summary>읽지 못한 저장 줄. 버리지 않고 다음 저장 때 그대로 다시 쓴다.</summary>
        private static readonly List<string> UnreadLines = new List<string>();

        /// <summary>null이면 정상. 글자가 있으면 거래소를 닫아 둔 이유다(저장 파일 유실). 닫혀 있는 동안에는 거래소 파일도 쓰지 않는다.</summary>
        public static string ClosedReason;

        const string ClosedMessage = "위탁판매를 잠시 이용할 수 없습니다. 운영자에게 문의하세요.";

        #region 거래할 수 있는 아이템
        // 허용 목록에 있는 종류만 받는다. 새로 만든 아이템이 실수로 거래되는 것을 막기 위해서다.
        // 무기·방어구·장신구·광석·마법책은 종류 전체를 허용하고, 그 밖의 재료는 여기에 적는다.
        private static readonly HashSet<Type> AllowedItems = new HashSet<Type>()
        {
            typeof(script.item.Dai), typeof(script.item.Zel),
            typeof(script.item.Bone), typeof(script.item.통뼈), typeof(script.item.DogBone), typeof(script.item.LargeBone),
            typeof(script.item.가죽), typeof(script.item.각목), typeof(script.item.고무), typeof(script.item.나무쪼가리),
            typeof(script.item.자갈), typeof(script.item.조가비), typeof(script.item.조약돌), typeof(script.item.종이),
            typeof(script.item.톱밥), typeof(script.item.화강석), typeof(script.item.대리석),
        };

        private static HashSet<Type> shopItems;

        /// <summary>로엔과 소년이 파는 물품. 오늘 진열되지 않은 것까지 두 NPC의 목록에서 읽는다.</summary>
        private static HashSet<Type> ShopItems
        {
            get
            {
                if (shopItems == null)
                {
                    var npcs = World.NewNpcs.SelectMany(xe => xe.Values).ToList();
                    shopItems = new HashSet<Type>(
                        npcs.OfType<script.npc.Loen>().SelectMany(xe => xe.AllSaleItems)
                        .Concat(npcs.OfType<script.npc.Boy>().SelectMany(xe => xe.AllSaleItems))
                        .Select(xe => xe.GetType()));
                }
                return shopItems;
            }
        }

        /// <summary>위탁할 수 없는 아이템이면 이유, 할 수 있으면 null.</summary>
        public static string BannedReason(script.item.Item item)
        {
            if (ShopItems.Contains(item.GetType()))
                return "로엔과 소년이 파는 물품은 위탁할 수 없습니다.";
            if (item is script.item.BaseWeapon || item is script.item.BaseArmor || item is script.item.BaseAccessory
                || item is script.item.BaseOre || item is script.item.BaseSpellbook || AllowedItems.Contains(item.GetType()))
                return null;
            return "위탁할 수 없는 아이템입니다.";
        }
        #endregion

        #region 조회
        /// <summary>내가 올린 물건(판매중, 만료). 먼저 올린 것부터.</summary>
        public static List<MarketListing> Mine(Player player)
        {
            lock (Sync)
                return Listings.Values.Where(xe => xe.OwnedBy(player)).OrderBy(xe => xe.Number).ToList();
        }

        /// <summary>판매중인 물건을 새 글부터 count개. below가 0이 아니면 그 번호보다 작은 글만.</summary>
        public static List<MarketListing> OnSale(int below, int count)
        {
            lock (Sync)
                return Listings.Values.Where(xe => !xe.Expired && (below == 0 || xe.Number < below))
                    .OrderByDescending(xe => xe.Number).Take(count).ToList();
        }

        /// <summary>판매중인 물건. 팔렸거나 내려갔거나 만료됐으면 null.</summary>
        public static MarketListing Find(int number)
        {
            lock (Sync)
            {
                MarketListing listing;
                return Listings.TryGetValue(number, out listing) && !listing.Expired ? listing : null;
            }
        }

        public static ulong ProceedsOf(Player player)
        {
            lock (Sync)
            {
                MarketProceeds due;
                return Proceeds.TryGetValue(player.m_Serial, out due) && due.SellerName == player.Name ? due.Amount : 0;
            }
        }

        /// <summary>화면에 보이는 이름. 강화한 장비는 "+3 GoldPlate", 겹치는 아이템은 "루비 20개".</summary>
        public static string ItemName(script.item.Item item)
        {
            string name = item.Name;
            if (item.Stage > 0 && (item is script.item.BaseArmor || item is script.item.BaseWeapon))
                name = "+" + item.Stage + " " + name;
            else if (item.Stage > 0 && item is script.item.BaseOre)
                name += "(" + item.Stage + "등급)";
            if (item.Stackable)
                name += " " + item.Quantity + "개";
            return name;
        }

        /// <summary>금액의 percent%. 원 단위 아래는 버린다. (큰 금액에서 넘치지 않게 나눠 계산한다)</summary>
        public static ulong Percent(ulong price, uint percent)
        {
            return price / 100 * percent + price % 100 * percent / 100;
        }

        public static ulong RegisterFee(ulong price)
        {
            return Percent(price, Settings.MarketRegisterPercent);
        }
        #endregion

        #region 거래
        // 거래 함수는 성공하면 true를 돌려주고, message에 유저에게 보여 줄 말을 담는다.

        public static bool Register(Player player, script.item.Item item, ulong price, out string message)
        {
            lock (Sync)
            {
                if (!CanTrade(player, out message))
                    return false;
                if (price == 0)
                {
                    message = "가격은 1원 이상으로 입력하세요.";
                    return false;
                }
                if (Mine(player).Count >= Settings.MarketMaxPerPlayer)
                {
                    message = string.Format("최대 {0}개까지 올릴 수 있습니다. (만료된 물건 포함)", Settings.MarketMaxPerPlayer);
                    return false;
                }
                if (!InInventory(player, item))
                {
                    message = "아이템이 인벤토리에 없습니다. 다시 끌어놓으세요.";
                    return false;
                }
                message = BannedReason(item);
                if (message != null)
                    return false;

                ulong fee = RegisterFee(price);
                if (player.Gold < fee)
                {
                    message = string.Format("등록비 {0:N0}원이 부족합니다.", fee);
                    return false;
                }
                int number = NextNumber();
                if (number == 0)
                {
                    message = "올라온 물건이 너무 많아 등록할 수 없습니다.";
                    return false;
                }

                if (!TakeFromInventory(player, item))
                {
                    message = "아이템이 인벤토리에 없습니다. 다시 끌어놓으세요.";
                    return false;
                }
                SetGold(player, player.Gold - fee);
                var listing = new MarketListing
                {
                    Item = item, Price = price, Number = number,
                    SellerSerial = player.m_Serial, SellerName = player.Name,
                    Expires = DateTime.Now.AddDays(Settings.MarketDays),
                };
                Listings.Add(number, listing);

                WriteLog("등록", player, listing, "등록비=" + fee);
                message = string.Format("{0} {1:N0}원에 등록했습니다. (등록비 {2:N0}원)", ItemName(item), price, fee);
                return true;
            }
        }

        public static bool Release(Player player, int number, out string message)
        {
            lock (Sync)
            {
                if (!CanTrade(player, out message))
                    return false;
                MarketListing listing;
                if (!Listings.TryGetValue(number, out listing) || !listing.OwnedBy(player))
                {
                    message = "이미 팔렸거나 내린 물건입니다.";
                    return false;
                }
                if (!CanReceive(player, listing.Item, out message))
                    return false;

                Listings.Remove(number);
                GiveToInventory(player, listing.Item);

                WriteLog("해제", player, listing, "");
                message = string.Format("{0} 돌려받았습니다. (등록비 환불 없음)", ItemName(listing.Item));
                return true;
            }
        }

        /// <summary>만료된 물건을 같은 가격으로 다시 올린다. 등록비 합계보다 골드가 적으면 하나도 올리지 않는다.</summary>
        public static bool Relist(Player player, IEnumerable<int> numbers, out string message)
        {
            lock (Sync)
            {
                if (!CanTrade(player, out message))
                    return false;
                var targets = Mine(player).Where(xe => xe.Expired && numbers.Contains(xe.Number)).ToList();
                if (targets.Count == 0)
                {
                    message = "만료된 물건이 없습니다.";
                    return false;
                }

                ulong fee = 0;
                try
                {
                    foreach (var listing in targets)
                        fee = checked(fee + RegisterFee(listing.Price));
                }
                catch (OverflowException) { fee = ulong.MaxValue; }
                if (player.Gold < fee)
                {
                    message = string.Format("등록비 {0:N0}원이 부족합니다.", fee);
                    return false;
                }

                SetGold(player, player.Gold - fee);
                foreach (var listing in targets)
                {
                    int number = NextNumber();
                    if (number != 0)
                    {
                        Listings.Remove(listing.Number);
                        listing.Number = number;
                        Listings.Add(number, listing);
                    }
                    listing.Expires = DateTime.Now.AddDays(Settings.MarketDays);
                    WriteLog("재등록", player, listing, "등록비=" + RegisterFee(listing.Price));
                }
                message = string.Format("{0}개를 다시 올렸습니다. (등록비 {1:N0}원)", targets.Count, fee);
                return true;
            }
        }

        public static bool Claim(Player player, out string message)
        {
            lock (Sync)
            {
                if (!CanTrade(player, out message))
                    return false;
                ulong amount = ProceedsOf(player);
                if (amount == 0)
                {
                    message = "받을 판매 대금이 없습니다.";
                    return false;
                }
                if (ulong.MaxValue - player.Gold < amount)
                {
                    message = "골드가 너무 많아 받을 수 없습니다.";
                    return false;
                }

                Proceeds.Remove(player.m_Serial);
                SetGold(player, player.Gold + amount);

                WriteLog("수령", player, null, "금액=" + amount);
                message = string.Format("판매 대금 {0:N0}원을 받았습니다.", amount);
                return true;
            }
        }

        public static bool Buy(Player player, int number, out string message)
        {
            Player seller = null;
            string notice = null;
            lock (Sync)
            {
                if (!CanTrade(player, out message))
                    return false;
                var listing = Find(number);
                if (listing == null)
                {
                    message = "이미 팔렸거나 내려간 물건입니다.";
                    return false;
                }
                if (listing.SellerSerial == player.m_Serial)
                {
                    message = "내가 올린 물건입니다.";
                    return false;
                }
                if (player.Gold < listing.Price)
                {
                    message = "골드가 부족합니다.";
                    return false;
                }
                if (!CanReceive(player, listing.Item, out message))
                    return false;

                // 판매자의 대금을 먼저 계산한다. 넘치면 아무것도 바꾸지 않는다.
                ulong fee = Percent(listing.Price, Settings.MarketFeePercent);
                ulong income = listing.Price - fee;
                MarketProceeds due;
                if (!Proceeds.TryGetValue(listing.SellerSerial, out due))
                    due = new MarketProceeds { SellerSerial = listing.SellerSerial, SellerName = listing.SellerName };
                if (due.SellerName != listing.SellerName || ulong.MaxValue - due.Amount < income)
                {
                    message = "지금은 살 수 없는 물건입니다.";
                    return false;
                }

                Listings.Remove(number);
                SetGold(player, player.Gold - listing.Price);
                due.Amount += income;
                Proceeds[listing.SellerSerial] = due;
                GiveToInventory(player, listing.Item);

                WriteLog("구매", player, listing, string.Format("판매자={0}({1}) 수수료={2} 대금={3}", listing.SellerName, listing.SellerSerial, fee, income));
                message = string.Format("{0} {1:N0}원에 샀습니다.", ItemName(listing.Item), listing.Price);

                seller = PlayerHandler.getSingleton().Total.Values.FirstOrDefault(xe => xe != null && xe.loggedIn && listing.OwnedBy(xe));
                notice = string.Format("[위탁판매] {0} 팔렸습니다. 위탁판매사에게서 {1:N0}원을 받으세요.", ItemName(listing.Item), income);
            }
            Say(seller, notice);        // 판매자의 연결이 느려도 다른 거래가 기다리지 않게 잠금 밖에서 보낸다
            return true;
        }

        public static void Say(Player player, string message)
        {
            if (player != null && player.loggedIn && message != null)
                Send(player, new UpdateChatBox(0x00, 0xff, 1, message));
        }

        /// <summary>보내기에 실패해도(접속이 끊기는 중 등) 이미 옮긴 아이템과 골드에 영향을 주지 않는다.</summary>
        private static void Send(Player player, Packet packet)
        {
            try { player.client.SendPacket(packet.Compile()); }
            catch (Exception e) { Console.WriteLine("Market send failed: " + e.Message); }
        }

        private static void SetGold(Player player, ulong gold)
        {
            try { player.Gold = gold; }         // 값을 먼저 바꾸고 화면을 갱신한다
            catch (Exception e) { Console.WriteLine("Market send failed: " + e.Message); }
        }

        private static bool CanTrade(Player player, out string message)
        {
            message = ClosedReason != null ? ClosedMessage : null;
            return message == null && player != null && player.loggedIn && player.client != null;
        }

        private static bool InInventory(Player player, script.item.Item item)
        {
            script.item.Item current;
            return item != null
                && World.NewItems.TryGetValue(item.m_Serial, out current) && ReferenceEquals(current, item)
                && item.Quantity > 0 && (item.m_Parent == null || item.m_Parent == player) && item.ParSer == player.m_Serial
                && item.m_InvSlot >= 0 && item.m_InvSlot < 24
                && !(player.Exchange != null && player.Exchange.Contains(item));
        }

        /// <summary>인벤토리에서 뺀다. 빼는 데 성공한 쪽만 아이템을 가진다.</summary>
        private static bool TakeFromInventory(Player player, script.item.Item item)
        {
            int slot = item.m_InvSlot;
            script.item.Item removed;
            if (!World.NewItems.TryRemove(item.m_Serial, out removed))
                return false;
            item.m_InvSlot = -1;
            item.m_Parent = null;
            item.ParSer = 0;
            Send(player, new DeleteItemSlot((byte)slot));
            return true;
        }

        private static bool CanReceive(Player player, script.item.Item item, out string message)
        {
            message = null;
            if (player.GetFreeSlot() == -1)
                message = "인벤토리에 빈 칸이 없습니다.";
            else if (World.NewItems.ContainsKey(item.m_Serial))
            {
                // 같은 시리얼이 이미 있으면 복사된 것이므로 내주지 않는다. (켤 때 검사하므로 정상이라면 생기지 않는다)
                message = "확인이 필요한 물건입니다. 운영자에게 문의하세요.";
                WriteLog("중복차단", player, null, "시리얼=" + (int)item.m_Serial);
            }
            return message == null;
        }

        /// <summary>
        /// 빈 칸에 넣는다. CanReceive를 먼저 확인하고 부른다.
        /// 기존 묶음에 합치지 않는다. (Item.Inventory()는 일부만 합쳐지면 지급하고도 null을 돌려줘 두 번 지급될 수 있다)
        /// </summary>
        private static void GiveToInventory(Player player, script.item.Item item)
        {
            item.DropTime = 0;
            item.m_Loc = null;
            item.m_Map = "inventory";
            item.m_Parent = player;
            item.ParSer = player.m_Serial;
            item.m_InvSlot = player.GetFreeSlot();
            World.NewItems[item.m_Serial] = item;
            Send(player, new AddItemToInventory2(item));
        }

        /// <summary>쓰지 않는 다음 글 번호. 65535 다음은 2로 돌아간다. 빈 번호가 없으면 0.</summary>
        private static int NextNumber()
        {
            for (int i = 0; i < ushort.MaxValue; i++)
            {
                lastNumber = lastNumber >= ushort.MaxValue ? 2 : lastNumber + 1;
                if (!Listings.ContainsKey(lastNumber))
                    return lastNumber;
            }
            return 0;
        }

        private static void WriteLog(string action, Player player, MarketListing listing, string extra)
        {
            WriteLog(action, string.Format("{0}({1}) 골드={2}", player.Name, (int)player.m_Serial, player.Gold), listing, extra);
        }

        private static void WriteLog(string action, string who, MarketListing listing, string extra)
        {
            try
            {
                string item = listing == null ? "" : string.Format(" 번호={0} 아이템={1}:{2}:{3}:{4} 가격={5}",
                    listing.Number, (int)listing.Item.m_Serial, listing.Item.Name, listing.Item.Stage, listing.Item.Quantity, listing.Price);
                io.IOClient.WriteMarketLog(string.Format("{0} [{1}] {2}{3} {4}", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), action, who, item, extra));
            }
            catch (Exception e)
            {
                Console.WriteLine("Market log failed: " + e.Message);     // 로그 실패가 거래를 되돌리면 안 된다.
            }
        }
        #endregion

        #region 저장과 불러오기
        // worldsaveAi.txt 한 줄씩:
        //   N,마지막 글 번호
        //   L,시리얼,종류,내구도,단수,수량,가격,판매자 시리얼,판매자 이름,글 번호,만료 시각
        //   P,판매자 시리얼,판매자 이름,금액
        const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        private static readonly HashSet<int> LoggedDeleted = new HashSet<int>();

        /// <summary>저장할 줄. 이번 저장에서 자동삭제된 캐릭터(deleted)의 물건과 대금은 뺀다. Sync를 잡고 부른다.</summary>
        public static List<string> ToLines(ICollection<Serial> deleted)
        {
            var lines = new List<string> { "N," + lastNumber };
            foreach (var x in Listings.Values.OrderBy(xe => xe.Number))
            {
                if (deleted.Contains(x.SellerSerial))
                {
                    if (LoggedDeleted.Add(x.Item.m_Serial))
                        WriteLog("판매자삭제", x.SellerName + "(" + x.SellerSerial + ")", x, "");
                    continue;
                }
                lines.Add(string.Join(",", "L", (int)x.Item.m_Serial, x.Item.GetType().Name, x.Item.Durability, x.Item.Stage, x.Item.Quantity,
                    x.Price, x.SellerSerial, x.SellerName, x.Number, x.Expires.ToString(TimeFormat)));
            }
            foreach (var x in Proceeds.Values)
            {
                if (deleted.Contains(x.SellerSerial))
                {
                    if (LoggedDeleted.Add(-x.SellerSerial))
                        WriteLog("판매자삭제", x.SellerName + "(" + x.SellerSerial + ")", null, "대금=" + x.Amount);
                    continue;
                }
                lines.Add(string.Join(",", "P", x.SellerSerial, x.SellerName, x.Amount));
            }
            lines.AddRange(UnreadLines);
            return lines;
        }

        /// <summary>저장 파일을 읽는다. 읽지 못한 줄은 onError로 알리고 보관해 두었다가 다시 저장한다.</summary>
        public static void Load(IList<string> lines, Action<int, string, Exception> onError)
        {
            lock (Sync)
            {
                Listings.Clear();
                Proceeds.Clear();
                UnreadLines.Clear();
                LoggedDeleted.Clear();
                ClosedReason = null;
                lastNumber = 1;

                var serials = new HashSet<int>();
                for (int i = 0; i < lines.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]))
                        continue;
                    try
                    {
                        string[] c = lines[i].Split(',');
                        if (c[0] == "N")
                            lastNumber = Math.Max(1, int.Parse(c[1]));
                        else if (c[0] == "P")
                            Proceeds.Add(int.Parse(c[1]), new MarketProceeds { SellerSerial = int.Parse(c[1]), SellerName = c[2], Amount = ulong.Parse(c[3]) });
                        else if (c[0] == "L")
                        {
                            var listing = ReadListing(c);
                            if (!serials.Add(listing.Item.m_Serial))
                            {
                                // 복사된 줄이므로 보관하지 않고 버린다. (남겨 두면 앞의 것이 팔린 뒤 되살아난다)
                                WriteLog("중복정리", listing.SellerName + "(" + listing.SellerSerial + ")", listing, "거래소 파일에 두 번 있음");
                                continue;
                            }
                            Listings.Add(listing.Number, listing);
                        }
                        else
                            throw new FormatException("알 수 없는 줄입니다.");
                    }
                    catch (Exception e)
                    {
                        UnreadLines.Add(lines[i]);
                        onError(i + 1, lines[i], e);
                    }
                }
            }
        }

        private static MarketListing ReadListing(string[] c)
        {
            var type = Type.GetType("LKCamelot.script.item." + c[2], true);
            var item = (script.item.Item)Activator.CreateInstance(type, (Serial)int.Parse(c[1]));
            item.Durability = Math.Min(int.Parse(c[3]), item.InitMaxHits);
            item.Stage = int.Parse(c[4]);
            item.Quantity = item.Stackable ? int.Parse(c[5]) : 1;
            item.ParSer = 0;
            return new MarketListing
            {
                Item = item, Price = ulong.Parse(c[6]), SellerSerial = int.Parse(c[7]), SellerName = c[8],
                Number = int.Parse(c[9]),
                Expires = DateTime.ParseExact(c[10], TimeFormat, System.Globalization.CultureInfo.InvariantCulture),
            };
        }

        /// <summary>
        /// 서버를 켤 때 한 번: 인벤토리와 겹치는 물건, 캐릭터 파일에 없는 판매자의 물건과 대금을 지운다.
        /// players가 null이면(캐릭터 파일을 읽다가 오류가 났으면) 판매자 정리는 건너뛴다.
        /// </summary>
        public static void CleanUpOnStart(IDictionary<int, string> players)
        {
            lock (Sync)
            {
                foreach (var x in Listings.Values.Where(xe => World.NewItems.ContainsKey(xe.Item.m_Serial)).ToList())
                {
                    // 어느 쪽이 맞는지 알 수 없으므로 지금 주인이 있는 인벤토리 쪽을 남긴다.
                    Listings.Remove(x.Number);
                    WriteLog("중복정리", x.SellerName + "(" + x.SellerSerial + ")", x, "아이템 파일에도 있어 거래소에서 삭제");
                    Console.WriteLine("Market duplicate item removed: " + (int)x.Item.m_Serial);
                }

                if (players == null)
                {
                    Console.WriteLine("Market Cleanup skipped: player file has errors or is empty.");
                    return;
                }
                foreach (var x in Listings.Values.Where(xe => !players.ContainsKey(xe.SellerSerial)).ToList())
                {
                    Listings.Remove(x.Number);
                    WriteLog("판매자삭제", x.SellerName + "(" + x.SellerSerial + ")", x, "");
                }
                foreach (var x in Proceeds.Values.Where(xe => !players.ContainsKey(xe.SellerSerial)).ToList())
                {
                    Proceeds.Remove(x.SellerSerial);
                    WriteLog("판매자삭제", x.SellerName + "(" + x.SellerSerial + ")", null, "대금=" + x.Amount);
                }

                // 번호는 같은데 이름이 다르면 다른 사람에게 줄 수 있으므로 자동으로 넘기지 않고 알리기만 한다.
                foreach (var name in Listings.Values.Select(xe => new { xe.SellerSerial, xe.SellerName })
                    .Concat(Proceeds.Values.Select(xe => new { xe.SellerSerial, xe.SellerName })).Distinct()
                    .Where(xe => players[xe.SellerSerial] != xe.SellerName))
                    Console.WriteLine("Market seller name mismatch: serial={0} market={1} player={2}", name.SellerSerial, name.SellerName, players[name.SellerSerial]);
            }
        }

        public static int Count { get { lock (Sync) return Listings.Count; } }

        /// <summary>콘솔 표시용 "판매중 / 전체(만료 포함)". 저장이나 거래로 잠겨 있으면 콘솔이 멈추지 않게 기다리지 않고 null.</summary>
        public static string CountText()
        {
            if (!System.Threading.Monitor.TryEnter(Sync))
                return null;
            try
            {
                return ClosedReason != null ? "닫힘"
                    : Listings.Values.Count(xe => !xe.Expired) + " / " + Listings.Count;
            }
            finally { System.Threading.Monitor.Exit(Sync); }
        }
        #endregion
    }
}
