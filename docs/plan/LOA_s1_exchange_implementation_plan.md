# LOA_s1 `@교환` 기능 구현 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 구현 지시만 담는다. 클라이언트 실행 파일의 내부 동작은 확인 대상이 아니며, 클라이언트가 보내는 패킷은 3장의 절차로 **관찰한 결과만** 사용한다.
- 선행 조건: `LOA_s1_item_bug_fix_plan.md`의 **T3(Clone), T5(Inventory/GetFreeSlot/SlotLock), T7(InvSlot setter)** 이 먼저 적용되어 있어야 한다. 이 문서의 코드는 `Player.SlotLock`과 0~23 범위만 돌려주는 `Player.Inventory`를 전제로 한다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 0. 진행 방식

| 단계 | 내용 | 필요한 입력 |
|---|---|---|
| 1단계 | 교환 상태 모델, 확정 시 실제 아이템·골드 이동, 교환 중 아이템 잠금, 접속 종료·맵 이동 시 정리, 핸들러 방어 코드 | 없음. 서버 소스만으로 구현 |
| 2단계 | 골드 입력 패킷 처리, 교환창에서 아이템 내리기 처리, 수량 지정(있을 경우) | 사용자가 클라이언트를 조작해 서버 콘솔에서 복사한 `RecvData` 줄 (3장 양식) |

1단계만 적용해도 "아이템만, 전량, 내리기는 취소 후 재시작" 방식으로 교환이 동작한다. 2단계는 1단계 위에 핸들러를 추가하는 작업이다.

아이템·골드를 실제로 이동시키는 코드는 새로 설계하지 않는다. `@이동 교환` 맵의 중매사 NPC(`script/npc/npcs/Exchange.cs`)에 이미 동작하는 1:1 거래 구현이 있으며(1.8절), 교환창의 `Confirm()`은 그 검사 조건과 이동 코드를 여러 아이템·양방향으로 확장한 것이다.

---

## 1. 현재 코드에서 확인된 사실

### 1.1 명령과 흐름
- `@교환 [아이디]` (`io/IOClientChat.cs:1779-1798`): 같은 채널·같은 맵·거리 5 이내·접속 중인 상대를 찾아 `new ExchangeBox(player, target)` 를 생성한다. 자기 자신은 제외한다. 이미 교환 중이면 "교환중입니다." / "상대방이 교환중입니다." 를 보낸다.
- `ExchangeBox` 생성자 (`model/Objects/Player.cs:22-33`): `Owner.Exchange = this`, 상대의 `Exchange`가 없으면 반대 방향 `ExchangeBox`를 만든다. `ShowExchangeBox` 패킷과 함께 **"서비스 준비 중입니다."** 메시지를 보낸다.

### 1.2 `ExchangeBox` 클래스 (`Player.cs:13-151`)
| 멤버 | 현재 동작 |
|---|---|
| `CellItem : List<Item>` | 올린 아이템 참조 목록. 수량 정보 없음 |
| `Gold : int` (private) | 항상 0. `AddGold()`(35-45)는 체크 상태 검사 후 아무 것도 하지 않음. `Price` setter(73-79) 비어 있음 |
| `AddItem(slot, amount)` (46-60) | `Owner.Inventory.Where(InvSlot == slot)` 결과를 `CellItem`에 추가. `amount` 무시. 중복 추가·개수 상한·잠금 없음 |
| `GetFreeSlot()` (62-65) | `4 - CellItem.Count` 반환 |
| `isCheck` setter (81-109) | 양쪽 모두 체크되면 채널·맵·접속·거리(<10) 검사 후 `Confirm()`, 실패 시 `Cancle()` |
| `ItemCheck()` (110-118) | `CellItem`의 각 아이템이 `Owner.Inventory`에 슬롯 24 미만으로 존재하는지만 확인 |
| `Confirm()` (126-137) | 양쪽 `ItemCheck()` 통과 시 "교환 성공하였습니다." 전송 후 `Close()`. **아이템·골드 이동 코드 없음** |
| `Cancle()` / `Close()` (119-145) | 양쪽에 `CanselExchangeBox` 전송, 양쪽 `Exchange = null` |

### 1.3 패킷 핸들러 (`io/IOClient.cs:1081-1109`)
```csharp
case 0x4A:
    if (data[1] == 0x07)
    {
        //GOLD
        //player.client.SendPacket(new AmountBox(, itemdragdrop).Compile());
    }
    else if (data[1] == 0x02)
    {
        //data[7] : Item slot
        var freeslot = player.Exchange.GetFreeSlot();
        if (freeslot >= 0)
        {
            int Slot = 0;
            if (((data.Length != 4) && (data.Length != 6)))
                Slot = data[7];
            player.Exchange.AddItem(Slot, 1);
        }
    }
    break;
case 0x4C:
    player.Exchange.isCheck = !player.Exchange.isCheck;
    break;
case 0x4F:
    player.Exchange.Cancle();
    break;
```
- 0x4A의 골드 분기(`data[1] == 0x07`)는 비어 있다. 금액이 어느 바이트에 있는지 서버에 기록이 없다.
- 0x4A의 아이템 분기는 `data[7]`을 슬롯으로 쓰고, 길이 4와 6인 패킷을 예외 처리한다. 원작자가 패킷을 관찰한 흔적이다.
- `freeslot >= 0` 조건이라 `CellItem`이 4개여도 5번째가 들어간다.
- 세 핸들러 모두 `player.Exchange`가 null인 경우를 검사하지 않는다.
- 교환창에서 아이템을 내리는 핸들러는 없다.

### 1.4 서버가 보내는 패킷
- `ShowExchangeBox` 0x47 (`model/Packets.cs:10-42`): 내 아이템 ID 4바이트(각 `(byte)m_ItemID`), 상대 아이템 ID 4바이트, 2바이트 공백, 내 골드 `uint`, 상대 골드 `uint`, 내 체크 1바이트, 상대 체크 1바이트, `"내이름,상대이름"` 문자열. 이 패킷으로 교환창이 실제로 표시된다(사용자 보고).
- `CanselExchangeBox` 0x48 (`Packets.cs:44-51`): 1바이트.
- 아이템 ID는 `(byte)`로 보낸다. 현재 `script/item` 아래 모든 아이템의 ID 최대값은 181이다(전수 grep). 현재 아이템 범위에서는 잘림이 발생하지 않는다.

### 1.5 정리 경로 부재
- 로그아웃 핸들러 0x01 (`IOClient.cs:1281-1287`), 접속 종료 `Server.OnDisconnecte` (`Server.cs:237-258`), `Player.Clear()` (`Player.cs:2337-2350`), `Player.Map` setter (`Player.cs:1045`) 어디에도 `Exchange`를 정리하는 코드가 없다(grep 결과 `Exchange` 참조는 `Player.cs`의 `ExchangeBox`, `IOClient.cs:1092-1107`, `IOClientChat.cs:1788-1796` 만 존재).

### 1.6 재사용할 기존 코드
- `Player.Event_Give(Player giver, Item giveItem, int amount) : bool` (`Player.cs:2252-2317`): 받는 쪽 빈 슬롯 확인, 겹침 아이템 병합, 부분 수량 분할(Clone), 소유자 변경, 양쪽 클라이언트 패킷 전송을 수행한다. 빈 슬롯이 없으면 false.
- `Player.Gold` setter (`Player.cs:757-766`): 대입 시 `GoldChange` 패킷 전송. 타입 `ulong`.
- `Player.GetFreeSlots()` : 빈 인벤토리 칸 수.
- `World.Dist2d(Point2D, Point2D)`.
- `io.IOClient.WriteBug(string)` (`IOClient.cs:1399`) 및 `Settings.LogPath` 아래 날짜별 로그 작성 패턴 (`IOClient.cs:1410-1493`).

### 1.7 수신 패킷 로그
- `IOClient.Parse` (`io/IOClient.cs:55-79`)는 패킷을 복호화한 뒤 아래 형식으로 콘솔에 출력한다.
  ```
  RecvData : {바이트수} -  4A 02 00 ...
  ```
  (`ArrayExtensions.ToFormatedHexString`: 각 바이트 앞에 공백 하나, 대문자 16진수. `ArrayExtensions.cs:55-58`)
- 출력되는 바이트는 복호화된 본문이다. 첫 바이트가 opcode(`data[0]`)이며 핸들러의 `data[n]`과 같은 인덱스다.
- `PacketReader(data, size, fixedSize: true)`는 인덱스 1부터 읽고, `ReadInt16`/`ReadInt32`는 리틀엔디안이다. (`net/PacketReader.cs:13-65`)
- `NSA` 모듈(`model/Modules/NSA.cs`, 실행 폴더 `taplist.txt`에 적힌 아이디를 기동 시 감청)은 `PacketOP.PacketOPCodesIn` 표에 있는 opcode만 파일에 기록한다. 0x4A, 0x4C, 0x4F는 표에 없다(`model/PacketOP.cs:47-78`). 채팅 명령 `@tap`은 `HandleGMChat`으로 분기만 되고 처리 케이스가 없어 동작하지 않는다. 콘솔 출력을 사용한다.

### 1.8 이미 동작하는 교환 구현: 중매사 NPC (`script/npc/npcs/Exchange.cs`)
`@이동 교환` 맵에 중매사 NPC 4개가 있다(`model/World/Spawner.cs:37-40`). 아이템 1개 ↔ 골드를 플레이어 간에 이동시키는 기능이 **실제로 동작하는 코드**로 들어 있다. 교환창 구현의 참조 구현이다.

| 단계 | 코드 | 동작 |
|---|---|---|
| 판매자가 아이템을 NPC에 드래그 | `Event_Give` (49-59) | `it = giveitem`, `Sellplayer = player` 참조만 보관. 아이템은 판매자 인벤토리에 그대로 있음 |
| `@가격 [금액] [아이디]` | `Event_Message` (77-91) | `Price`, `BuyPlayer` 저장 |
| 구매자가 `@산다 [금액]` | `Event_Message` (93-129) | 아래 검사 통과 시 `it.Inventory(player)`로 아이템 이동, `checked` 블록에서 골드 이동 |

`@산다`의 검사 조건 (104-107):
```csharp
World.Dist2d(this.m_Loc.X, this.m_Loc.Y, player.Loc.X, player.Loc.Y) <= EventRange &&
World.Dist2d(this.m_Loc.X, this.m_Loc.Y, Sellplayer.Loc.X, Sellplayer.Loc.Y) <= EventRange &&
this.m_Map == player.Map && this.m_Map == Sellplayer.Map && player.loggedIn && Sellplayer.loggedIn &&
it.ParSer == Sellplayer.m_Serial && it.InvSlot >= 0 && it.InvSlot < 24 && player.GetFreeSlot() != -1
```
이동 코드 (110-115):
```csharp
it.Inventory(player);
checked
{
    Sellplayer.Gold += Price;
    player.Gold -= Price;
}
```
- `Item.Inventory(Player)` (`script/item/Item.cs:665-720`)는 받는 쪽 겹침 병합, 새 슬롯 배정, `Parent` 변경을 수행한다. `Parent` setter가 이전 소유자에게 `DeleteItemSlot`을 보내므로 판매자 화면에서도 아이템이 사라진다.
- 교환창 `Confirm()`(E1)은 이 두 블록을 그대로 일반화한 것이다. 검사 조건 → `Preconditions()`, `it.Inventory(player)` → 아이템별 `Event_Give(giver, item, amount)`, `checked` 골드 블록 → 결과값 선계산 후 대입. `Event_Give`를 쓰는 이유는 수량 지정(2단계 E10)을 지원하기 때문이며, 1단계(전량)에서는 `Inventory(player)`와 결과가 같다.
- 중매사는 거래 대기 중인 아이템을 잠그지 않고 `@산다` 시점에 `ParSer`와 슬롯만 다시 확인한다. 교환창은 양쪽이 여러 아이템을 올리므로 E3의 잠금을 추가한다.
- 중매사 코드에서 함께 확인된 사실(이 문서의 수정 범위 밖, 기록만): `BuyPlayer = str2[2]` 는 대문자 변환을 하지 않는데 `player.Name`은 로그인 시 대문자로 저장된다(`IOClient.cs:1602`). 따라서 `@가격`에 아이디를 소문자로 입력하면 `@산다`의 `BuyPlayer != player.Name` 검사에서 항상 거부된다. 또 금액 검사 정규식 `[0-9]`는 숫자가 하나라도 포함되면 통과하므로 `12a` 같은 입력이 `Convert.ToUInt64`에서 예외를 낸다(`Parse`의 catch에서 흡수).

---

## 2. 1단계 작업 (서버 소스만으로 구현)

### E1. `ExchangeBox` 재작성 — `model/Objects/Player.cs:13-151` 전체 교체

```csharp
public class ExchangeEntry
{
    public script.item.Item Item;
    public int Amount;
}

public class ExchangeBox
{
    public readonly Player Owner;
    public readonly Player Target;
    public List<ExchangeEntry> CellItem = new List<ExchangeEntry>();
    private ulong m_Gold = 0;
    private bool Check = false;

    public const int MaxCell = 4;

    public ExchangeBox(Player player, Player target)
    {
        Owner = player;
        Owner.Exchange = this;

        Target = target;
        if (Target.Exchange == null)
            Target.Exchange = new ExchangeBox(target, player);

        player.client.SendPacket(new ShowExchangeBox(player, target).Compile());
        // 기존 "서비스 준비 중입니다." 안내문 제거
    }

    private ExchangeBox Other { get { return Target.Exchange; } }

    public bool Contains(script.item.Item item)
    {
        return item != null && CellItem.Any(xe => xe.Item.m_Serial == item.m_Serial);
    }

    public ulong Price
    {
        get { return m_Gold; }
    }

    /// <summary>골드 제시. 2단계(E8)에서 패킷 핸들러가 호출한다.</summary>
    public bool SetGold(ulong gold)
    {
        if (Check || Other == null || Other.Check)
        {
            Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "체크 상태입니다.").Compile());
            return false;
        }
        if (gold > Owner.Gold)
        {
            Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "골드가 부족합니다.").Compile());
            return false;
        }
        if (gold > uint.MaxValue)               // ShowExchangeBox가 uint로 전송
            return false;

        m_Gold = gold;
        ResetChecks();
        Refresh();
        return true;
    }

    public bool AddItem(int slot, int amount)
    {
        if (Check || Other == null || Other.Check)
        {
            Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "체크 상태입니다.").Compile());
            return false;
        }
        if (slot < 0 || slot >= 24) return false;
        if (CellItem.Count >= MaxCell)
        {
            Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "더 이상 올릴 수 없습니다.").Compile());
            return false;
        }

        var item = Owner.Inventory.Where(xe => xe.InvSlot == slot).FirstOrDefault();
        if (item == null) return false;
        if (Contains(item)) return false;

        if (!item.Stackable) amount = 1;
        else if (amount <= 0 || amount > item.Quantity) amount = item.Quantity;   // 1단계: 수량 패킷 미확정 → 전량

        CellItem.Add(new ExchangeEntry { Item = item, Amount = amount });
        ResetChecks();
        Refresh();
        return true;
    }

    /// <summary>교환창에서 아이템 내리기. 2단계(E9)에서 패킷 핸들러가 호출한다.</summary>
    public bool RemoveItem(int cellIndex)
    {
        if (Check || Other == null || Other.Check) return false;
        if (cellIndex < 0 || cellIndex >= CellItem.Count) return false;
        CellItem.RemoveAt(cellIndex);
        ResetChecks();
        Refresh();
        return true;
    }

    public bool isCheck
    {
        get { return Check; }
        set
        {
            if (Check == value) return;
            if (Other == null) { Cancle(); return; }

            Check = value;
            Refresh();

            if (Check && Other.Check)
                Confirm();
        }
    }

    private void ResetChecks()
    {
        Check = false;
        if (Other != null) Other.Check = false;
    }

    /// <summary>올린 아이템이 아직 내 인벤토리(0~23)에 있고 수량이 충분한지</summary>
    public bool ItemCheck()
    {
        var inv = Owner.Inventory;
        foreach (var e in CellItem)
        {
            var cur = inv.Where(xe => xe.m_Serial == e.Item.m_Serial).FirstOrDefault();
            if (cur == null) return false;
            if (cur.Quantity < e.Amount) return false;
        }
        return true;
    }

    private bool Preconditions(out string reason)
    {
        reason = null;
        var theirs = Other;
        if (theirs == null) { reason = "상대방이 없습니다."; return false; }
        if (!Owner.loggedIn || !Target.loggedIn) { reason = "상대방이 접속 중이 아닙니다."; return false; }
        if (Owner.m_Channel != Target.m_Channel || Owner.Map != Target.Map || World.Dist2d(Owner.Loc, Target.Loc) >= 10)
        { reason = "거리가 너무 멉니다."; return false; }
        if (!ItemCheck() || !theirs.ItemCheck()) { reason = "아이템이 변경되었습니다."; return false; }
        if (Owner.Gold < m_Gold || Target.Gold < theirs.m_Gold) { reason = "골드가 부족합니다."; return false; }
        // 보수적 검사: 상대가 내주는 칸은 계산하지 않는다. 이 조건이면 이동 중 실패가 없어 롤백이 필요 없다.
        if (Target.GetFreeSlots() < CellItem.Count) { reason = Target.Name + "의 빈 칸이 부족합니다."; return false; }
        if (Owner.GetFreeSlots() < theirs.CellItem.Count) { reason = Owner.Name + "의 빈 칸이 부족합니다."; return false; }
        return true;
    }

    private void Confirm()
    {
        var theirs = Other;
        string reason;

        object first = Owner.m_Serial < Target.m_Serial ? Owner.SlotLock : Target.SlotLock;
        object second = Owner.m_Serial < Target.m_Serial ? Target.SlotLock : Owner.SlotLock;

        lock (first)
        lock (second)
        {
            if (!Preconditions(out reason))
            {
                Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, reason).Compile());
                Target.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, reason).Compile());
                Cancle();
                return;
            }

            // 골드: 대입 전에 결과값을 모두 계산 (checked). 실패 시 아무 것도 바뀌지 않는다.
            ulong ownerGold, targetGold;
            try
            {
                checked
                {
                    ownerGold = Owner.Gold - m_Gold + theirs.m_Gold;
                    targetGold = Target.Gold - theirs.m_Gold + m_Gold;
                }
            }
            catch (OverflowException)
            {
                Cancle();
                return;
            }

            var mineSnapshot = CellItem.ToList();
            var theirsSnapshot = theirs.CellItem.ToList();

            // 아이템: Event_Give가 병합/분할/슬롯배정/패킷전송을 수행. Preconditions가 빈 칸을 보장하므로 false가 나오지 않는다.
            foreach (var e in mineSnapshot)
                Target.Event_Give(Owner, e.Item, e.Amount);
            foreach (var e in theirsSnapshot)
                Owner.Event_Give(Target, e.Item, e.Amount);

            Owner.Gold = ownerGold;
            Target.Gold = targetGold;

            WriteLog(mineSnapshot, theirsSnapshot, m_Gold, theirs.m_Gold);
        }

        Owner.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "교환 성공하였습니다.").Compile());
        Target.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "교환 성공하였습니다.").Compile());
        Close();
    }

    private void WriteLog(List<ExchangeEntry> mine, List<ExchangeEntry> theirs, ulong myGold, ulong theirGold)
    {
        var sb = new StringBuilder();
        sb.AppendFormat("{0} {1}->{2} gold={3} items=", DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), Owner.Name, Target.Name, myGold);
        foreach (var e in mine) sb.AppendFormat("[{0}:{1}:{2}:{3}]", (int)e.Item.m_Serial, e.Item.Name, e.Item.Stage, e.Amount);
        sb.AppendFormat(" | {0}->{1} gold={2} items=", Target.Name, Owner.Name, theirGold);
        foreach (var e in theirs) sb.AppendFormat("[{0}:{1}:{2}:{3}]", (int)e.Item.m_Serial, e.Item.Name, e.Item.Stage, e.Amount);
        io.IOClient.WriteExchangeLog(sb.ToString());
    }

    public void Cancle()
    {
        SendIfOnline(Owner, new UpdateChatBox(0x00, 0xff, 1, "취소되었습니다.").Compile());
        SendIfOnline(Target, new UpdateChatBox(0x00, 0xff, 1, "취소되었습니다.").Compile());
        Close();
    }

    private void Close()
    {
        SendIfOnline(Owner, new CanselExchangeBox().Compile());
        SendIfOnline(Target, new CanselExchangeBox().Compile());

        if (Owner.Exchange == this) Owner.Exchange = null;
        if (Target.Exchange != null && Target.Exchange.Target == Owner) Target.Exchange = null;
    }

    private void Refresh()
    {
        if (Other == null) return;
        SendIfOnline(Owner, new ShowExchangeBox(Owner, Target).Compile());
        SendIfOnline(Target, new ShowExchangeBox(Target, Owner).Compile());
    }

    private static void SendIfOnline(Player p, byte[] packet)
    {
        if (p != null && p.loggedIn && p.client != null)
            p.client.SendPacket(packet);
    }
}
```
- `Confirm()`의 이동 부분은 1.8절 중매사 NPC의 `@산다` 처리(`Exchange.cs:104-115`)를 N개 아이템·양방향으로 일반화한 것이다. 검사 조건과 골드 `checked` 블록의 출처가 그 코드다.
- `ShowExchangeBox` (`model/Packets.cs:18, 26`)의 `owner.Exchange.CellItem[i].m_ItemID` 를 `owner.Exchange.CellItem[i].Item.m_ItemID` 로 바꾼다. `Price`는 `ulong`이 되므로 `(uint)owner.Exchange.Price` 캐스트는 그대로 둔다.
- `ExchangeBox.GetFreeSlot()`은 삭제한다. 호출처(`IOClient.cs:1092`)는 E5에서 함께 바뀐다.

### E2. 교환 로그 함수 추가 — `io/IOClient.cs` Log region (1409-1494)
기존 `WriteUpgradeItem` 패턴을 복사한다.
```csharp
static object WriteExchangeLock = new object();
public static void WriteExchangeLog(string line)
{
    lock (WriteExchangeLock)
    {
        string path = Settings.LogPath + DateTime.Now.ToString("yyyyMMdd") + "\\";
        if (!System.IO.Directory.Exists(path))
            System.IO.Directory.CreateDirectory(path);

        using (System.IO.StreamWriter sr = new System.IO.StreamWriter(path + DateTime.Now.ToString("yyyyMMdd") + "_Log_Exchange.txt", true))
        {
            sr.WriteLine(line);
        }
    }
}
```

### E3. 교환창에 올린 아이템 잠금 — `io/IOClient.cs HandleIncoming`
아래 핸들러에서 아이템을 찾은 직후, 처리 전에 추가한다.
```csharp
if (player.Exchange != null && player.Exchange.Contains(아이템변수)) return;
```
| opcode | 아이템 변수 (현재 코드) |
|---|---|
| 0x00 사용 (930) | `itemu.Value` |
| 0x20 버리기 (943) | `item.Value` |
| 0x1E 장착 (969) | `eitem.Value` |
| 0x25 교체 (995) | `item11` 과 `target1` 둘 다 |
| 0x24 건네기 (1009) | `itemdragdrop` |
| 0x35 판매 (675) | `itemtosell.Value` |
| 0x36 보관 (659) | `itemtoentrust.Value` |
| 0x38 수리 (1067) | `items` |
| 0x4E 수량 지정 (1112) | `invItem` |

### E4. 정리 경로 추가
- `io/IOClient.cs:1281` 로그아웃 핸들러 0x01, 첫 줄:
  ```csharp
  if (player.Exchange != null) player.Exchange.Cancle();
  ```
- `Server.cs:243` `OnDisconnecte` 의 `if (e.Connection.Client != null && e.Connection.Client.player != null)` 블록 첫 줄:
  ```csharp
  if (e.Connection.Client.player.Exchange != null) e.Connection.Client.player.Exchange.Cancle();
  ```
- `model/Objects/Player.cs:1048` `Map` setter 첫 줄 (`var oldMap = m_Map;` 앞):
  ```csharp
  if (Exchange != null) Exchange.Cancle();
  ```
  주의: `Cancle()`은 양쪽 `Exchange`를 null로 만들므로 상대의 `Map` setter에서 다시 호출되지 않는다.

### E5. 핸들러 방어 코드 — `io/IOClient.cs:1081-1109`
```csharp
#region 교환
case 0x4A:
    if (player.Exchange == null) return;
    if (data[1] == 0x07)
    {
        // 골드: 2단계 E8에서 구현. 패킷 형식 확정 전까지 무시
    }
    else if (data[1] == 0x02)
    {
        int Slot = 0;
        if (data.Length != 4 && data.Length != 6 && data.Length > 7)
            Slot = data[7];
        player.Exchange.AddItem(Slot, 0);        // amount 0 → 전량 (E1 AddItem 참조)
    }
    break;
case 0x4C:
    if (player.Exchange == null) return;
    player.Exchange.isCheck = !player.Exchange.isCheck;
    break;
case 0x4F:
    if (player.Exchange == null) return;
    player.Exchange.Cancle();
    break;
#endregion
```

### E6. `@교환` 명령 보강 — `io/IOClientChat.cs:1779-1798`
- `str2.Length < 2` 이면 사용법 메시지 후 return (현재 `str2[1]` 직접 참조).
- 나머지 조건은 그대로 둔다.

---

## 3. 2단계 입력: 패킷 캡처 절차와 제공 양식

### 3.1 사용자가 할 일
1. 서버를 콘솔이 보이는 상태로 실행한다. (`Parse`가 모든 수신 패킷을 `RecvData : …` 로 출력한다. 1.7절)
2. 클라이언트 두 개로 접속해 `@교환 상대아이디` 로 교환창을 띄운다.
3. 아래 표의 조작을 **한 번에 하나씩** 하고, 그 직후 콘솔에 새로 찍힌 `RecvData` 줄을 그대로 복사한다. 걷기(0x15)·킵얼라이브(0x34) 줄이 섞이면 함께 두어도 되지만, 어느 줄이 어느 조작 직후인지 표시한다.

| 번호 | 조작 | 목적 |
|---|---|---|
| G1 | 골드 입력란에 `1` 입력 후 확정 | 금액 바이트 위치 |
| G2 | 골드 `256` 입력 | 2번째 바이트 확인 (리틀엔디안이면 `00 01`) |
| G3 | 골드 `65536` 입력 | 3번째 바이트 |
| G4 | 골드 `16777216` 입력 | 4번째 바이트 (4바이트 폭 확인) |
| G5 | 골드 `0` 입력 또는 지우기 | 해제 패킷 여부 |
| R1 | 올린 아이템 1번 칸을 내리기 | 내리기 패킷 opcode와 칸 번호 위치 |
| R2 | 올린 아이템 2번 칸을 내리기 | 칸 번호 바이트 확정 |
| R3 | 상대 쪽 아이템을 내리려고 시도 | 패킷이 가는지 여부 |
| Q1 | 겹치는 아이템(물약 등)을 교환창에 올리기 | 수량 입력 UI가 뜨는지, 어떤 패킷이 오는지 (`AmountBox` 0x46 응답 흐름인지 확인) |
| Q2 | Q1에서 수량 `3` 입력 | 수량 바이트 위치 |
| C1 | 체크 켬 / 끔 | 0x4C 확인용 (이미 구현됨) |
| X1 | 취소 | 0x4F 확인용 (이미 구현됨) |

### 3.2 제공 양식 (이 양식으로 에이전트에게 전달)
```
[G1] 골드 1 입력
RecvData : 12 -  4A 07 00 00 00 00 00 01 00 00 00 00
[G2] 골드 256 입력
RecvData : 12 -  4A 07 00 00 00 00 00 00 01 00 00 00
[R1] 1번 칸 내리기
RecvData : 4 -  4B 00 00 00
(위 값은 양식 예시이며 실제 값이 아니다)
```
- 조작 후 `RecvData` 줄이 **찍히지 않으면** "없음"이라고 적는다. 그 조작은 클라이언트가 서버에 알리지 않는 것이므로 서버에서 처리할 수 없고, 기능 범위에서 제외한다.

### 3.3 에이전트가 해석하는 방법
- 첫 바이트가 opcode. `HandleIncoming`의 `switch (data[0])`에 case가 없으면 새로 추가한다.
- G1~G4에서 값이 바뀌는 바이트의 위치와 순서로 금액 필드의 오프셋과 폭을 정한다. 리틀엔디안이면 `new PacketReader(data, data.Length, true)` 후 `Seek(오프셋, SeekOrigin.Begin)` 다음 `ReadInt32()`로 읽는다.
- R1/R2에서 바뀌는 바이트가 칸 번호다. 0부터인지 1부터인지 두 값으로 확정한다.
- 같은 opcode(0x4A)에 `data[1]`로 하위 종류가 갈리는 패턴이 이미 있으므로(0x02 아이템, 0x07 골드), 내리기도 0x4A의 다른 `data[1]`일 수 있다. 캡처 결과를 그대로 따른다.

---

## 4. 2단계 작업 (캡처 결과 수신 후)

### E8. 골드 입력 처리
- 캡처로 확정한 오프셋/폭으로 금액을 읽어 `player.Exchange.SetGold(amount)` 호출.
- 금액 폭이 4바이트면 `uint`로 읽는다. `SetGold`가 보유 골드 초과를 거부한다.
- G5(0 입력)가 별도 패킷이면 `SetGold(0)` 으로 연결한다.

### E9. 아이템 내리기 처리
- 캡처로 확정한 opcode/`data[1]`과 칸 번호로 `player.Exchange.RemoveItem(cellIndex)` 호출. 1부터 시작하면 1을 뺀다.
- R3에서 패킷이 오면 `cellIndex`가 상대 칸(4~7 등)으로 올 수 있다. 상대 칸은 무시한다(`RemoveItem`이 범위 검사로 거부).

### E10. 수량 지정 (Q1/Q2에서 패킷이 확인된 경우에만)
- 기존 `AmountBox` 0x46 → 0x4E 흐름(`IOClient.cs:1112-1158`)과 같은 구조면, 0x4E 핸들러의 `Target`이 교환 대상 식별값일 때 `player.Exchange.AddItem(invslot, amount)`를 호출하는 분기를 추가한다.
- 패킷이 없으면 전량 교환으로 확정하고 E1의 `AddItem`에서 `amount` 매개변수를 제거해도 된다.

---

## 5. 검증

### 5.1 1단계
| 절차 | 기대 결과 |
|---|---|
| A, B가 각각 비겹침 아이템 1개 올리고 양쪽 체크 | 아이템이 서로 바뀌고 양쪽 인벤토리 패킷 갱신. `yyyyMMdd_Log_Exchange.txt`에 1줄 기록 |
| A가 아이템을 올린 뒤 그 아이템을 사용/버리기/판매/장착/건네기 시도 | 모두 무시됨 |
| A가 아이템 올린 후 B가 체크 → A가 다른 아이템 추가 | A·B 체크 모두 해제됨(`ShowExchangeBox`로 표시 갱신) |
| B의 인벤토리를 23칸 채우고 A가 2개 올린 뒤 양쪽 체크 | "B의 빈 칸이 부족합니다." 후 취소. 아무 아이템도 이동하지 않음 |
| 체크 직전 A가 올린 아이템을 다른 경로로 없앨 수 없으므로, 대신 A가 5개째 올리기 시도 | "더 이상 올릴 수 없습니다." |
| 교환창 열린 상태로 A 로그아웃 / 접속 종료 / 포탈 이동 | B에게 `CanselExchangeBox`와 "취소되었습니다." 전송, B의 `Exchange == null` |
| 교환 중이 아닌 클라이언트가 0x4A/0x4C/0x4F 전송 | 서버 예외 없음 (`Unknown process exception` 없음) |
| 겹치는 아이템(물약 10개)을 올리고 교환 | 받는 쪽에 10개 전량 이동. 받는 쪽에 같은 물약이 있으면 병합(`Event_Give` 동작) |

### 5.2 2단계
| 절차 | 기대 결과 |
|---|---|
| A가 골드 1000 제시, B가 아이템 1개 올리고 양쪽 체크 | A 골드 -1000, B 골드 +1000, 아이템 이동. 로그 1줄 |
| 보유 골드보다 큰 금액 입력 | "골드가 부족합니다." 제시값 변경 없음 |
| 아이템 내리기 후 체크 | 내린 아이템은 이동하지 않음 |

### 5.3 저장 파일 점검
교환 반복 후 `worldsaveIt.txt`에서 같은 소유자의 같은 슬롯 중복이 0건인지 확인한다(아이템 계획서 4.2절의 PowerShell 명령).

---

## 6. 범위 외 사항
- 클라이언트가 패킷을 보내지 않는 조작(3.2절에서 "없음"으로 기록된 항목)은 서버에서 구현할 수 없다.
- 서버가 보내는 0x47 패킷의 필드 의미는 1.4절의 서버 코드 기준이다. 골드·체크 표시가 클라이언트 화면에 맞게 나오는지는 5.1절 검증에서 확인한다.
