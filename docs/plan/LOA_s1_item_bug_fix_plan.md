# LOA_s1 아이템 시스템 버그 수정 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 아래 라인 번호는 이 시점 기준이며, 수정이 진행되면 어긋난다. **반드시 라인 번호가 아니라 "현재 코드" 블록의 문자열로 위치를 찾을 것.**
- 이 문서는 소스 코드에서 직접 확인한 사실과 그에 대한 수정 지시만 담는다. 클라이언트(게임 실행 파일) 내부 동작은 서버 소스로 확인할 수 없으므로 기재하지 않는다.
- 파일 인코딩: 기존 소스는 UTF-8 with BOM. 수정 시 인코딩을 유지한다.

---

## 0. 보고된 버그와 코드 원인 대응표

| 보고 증상 | 코드에서 확인된 원인 | 작업 |
|---|---|---|
| 1. 대장장이 강화 후 재접속 시 아이템 유지 | `Item.Clone()`이 Parent를 복사한 유령 아이템을 만들고, `Anvil`이 4단 이상 실패 시 그 아이템을 삭제하지 않으며, `LoadPlayer`가 슬롯 없는 소유 아이템에 빈 슬롯을 다시 배정 | T3, T4, T6 |
| 2. 창고 물약을 못 꺼냄 | 출납 핸들러(0x3A)가 인벤토리 물약이 24개일 때 `Remainder = 0`으로 아무 처리 없이 종료 | T9 |
| 3. 인벤토리를 채우면 아이템 겹침 | `GetFreeSlot`이 InvSlot = -1 아이템을 개수에 포함, 타이머 스레드와 소켓 스레드가 락 없이 동시에 슬롯 배정, `Event_Give`가 클론 생성 후 `GetFreeSlot`을 다시 호출 | T5, T14 |
| 4. 중복 착용으로 데미지 증가 | 데미지 계산은 `Equipped2` 캐시, 장착 가능 검사는 `NewItems` 슬롯 점유를 사용. `Item.Delete`, `InvSlot` setter, `SwapItems`는 캐시를 갱신하지 않음. 패킷 핸들러가 슬롯 범위를 검증하지 않음. 재접속 시 캐시를 비우지 않음 | T7, T8, T6 |
| 5. A의 아이템이 B에게 / 아이템 유실 | `Serial.NewItem`/`NewMobile`이 락 없이 static을 증가시키고 반환 시 다시 읽음(중복 시리얼). `NewItems.TryAdd` 실패를 확인하지 않고, `Inventory()`는 `AddOrUpdate`로 기존 아이템을 덮어씀. `Del_GroundItem`이 인벤토리 안의 클론을 삭제 | T1, T2, T10, T14 |
| 확인요청 1. 드랍 아이템 미회수 시 맵 이상 | `Item.Drop(Monster, Player)`가 몬스터 좌표와 **플레이어의 맵**으로 아이템을 생성. 불벽/전기벽 피해는 타이머에서 플레이어 위치와 무관하게 처리되어, 플레이어가 다른 맵에 있어도 그 맵에 몬스터 좌표로 아이템이 생성됨 | T11 |
| 확인요청 2. 드랍 아이템 미회수 시 아이템이 안 나옴 | 시리얼 충돌 시 `TryAdd` 실패로 바닥에 보이지만 `NewItems`에 없는 아이템 발생(줍기/만료 불가). 자동 줍기 + 인벤 가득 시 `Drop(play, 0)`에서 NullReferenceException으로 아이템 미등록 | T1, T2, T11 |
| 추가 발견 | `Packet.Encrypt`가 1024바이트 고정 버퍼를 사용. 원문 766바이트 초과 시 IndexOutOfRangeException | T12 |

---

## 1. 코드에서 확인된 사실 (수정 전 반드시 읽을 것)

### 1.1 아이템 소유/위치 모델
- 모든 아이템은 `World.NewItems : ConcurrentDictionary<Serial, Item>` 하나에 들어 있다. (`model/World/World.cs:118`)
- 소유자는 `Item.m_Parent`(객체 참조)와 `Item.ParSer`(소유자 시리얼) 두 필드로 표현된다. `Parent` setter가 둘을 동기화한다. (`script/item/Item.cs:357-380`)
- 위치는 `InvSlot`으로 표현된다. 0~23 인벤토리, 25~30 장착, 40~51 창고, -1 없음. (`script/item/Item.cs:18-22` 주석, `317-341` setter)
- 바닥 아이템은 `m_Parent == null`, `m_Loc != null`, `m_Map`에 맵 이름, `DropTime != 0`. (`Item.Drop(int, Point2D, string)`, `Item.cs:500-525`)
- 인벤토리 아이템은 `m_Map == "inventory"`, `DropTime == 0`. (`Item.PickUp`, `Item.Inventory`, `Item.cs:620-624`, `710-714`)
- 플레이어 객체는 로그아웃 후에도 `PlayerHandler.add[]`에 남아 재로그인 시 같은 객체를 재사용한다. (`io/IOClient.cs:1298-1301`)
- 저장은 `InvSlot >= 0`인 아이템만 한다. (`BinarySave.cs:308`)

### 1.2 유령 아이템
- `Item.Clone()` (`script/item/Item.cs:814-826`)은 새 아이템에 `Parent = this.Parent`, `m_InvSlot = -1`, `DropTime = 현재시각`을 넣고 `NewItems`에 등록한다. 결과물은 "소유자는 있는데 슬롯은 없는" 아이템이다.
- `Player.Inventory` (`model/Objects/Player.cs:308`)의 조건식은 `Parent == this || ParSer == serial && InvSlot >= 0 && InvSlot < 24`이다. C# 우선순위상 `&&`가 먼저 묶이므로 `Parent == this`인 아이템은 슬롯과 무관하게 모두 반환된다(장착, 창고, -1 포함).
- `Player.GetFreeSlot` (`Player.cs:1776-1803`)은 `InvSlot < 24`만 조건으로 걸어 -1 아이템을 개수에 포함한다. 개수가 24 이상이면 -1을 반환한다.
- `IOClient.LoadPlayer` (`io/IOClient.cs:157-182`)는 소유자가 일치하는 아이템 중 슬롯이 0~23, 25~30, 40~51 어디에도 없는 것을 `temp`에 모아 `GetFreeSlot()`으로 슬롯을 배정한다.

### 1.3 Anvil(모루) 흐름 (`script/npc/etc/Anvil.cs`)
- 장비를 넣으면 `Upgrade = giveitem.Clone(); giveitem.Delete(player);` (66-67). `Upgrade`는 1.2의 유령 아이템이다.
- 두드려 `Process`가 실행되면 `Result = Upgrade.Clone();` (235, 266). 역시 유령이다.
- 30회 두드린 뒤 성공이면 `Upgrade.Delete(player); Result.Drop(player);` (173-177).
- 실패이면 `Upgrade.Stage <= 3`일 때만 `Upgrade.Drop(player)`, 그 외에는 아무 처리 없이 `Upgrade = Result = null;` (185-195). 4단 이상 실패 시 `Upgrade`는 `NewItems`에 남는다.
- 제작(V1) 경로는 `Result.Parent = player;` 후 `NewItems.TryAdd` (345-347). 완료 전까지 유령이다.

### 1.4 시리얼 발급 (`model/Serial.cs:22-41`)
```csharp
public static Serial NewItem
{
    get
    {
        while (World.FindMobile(++m_LastItem) == -1) ;
        World.m_MObjects.TryAdd(m_LastItem, m_LastItem);
        return m_LastItem;
    }
}
```
- `m_LastItem`은 static이고 락이 없다. `++`와 `return m_LastItem`이 분리되어 있어, 두 스레드가 동시에 호출하면 같은 값을 반환한다.
- 아이템을 만드는 스레드: 각 클라이언트 소켓 콜백 스레드(패킷 처리, 몬스터 처치), `WorldTimer` 스레드(조약돌 생성, 불벽 피해로 몬스터 처치), 스포너 스레드(`spawnrun3`).
- `World.m_MObjects`는 기동 시 플레이어/아이템/경매 시리얼으로 채워진다. (`Server.cs:141-151`) 그 이전에 `Serial.New*`를 호출하는 코드는 없다(확인 완료).

### 1.5 `NewItems` 등록
- `World.NewItems.TryAdd`의 반환값을 확인하는 곳이 없다. (전체 grep 결과 21곳)
- `Item.Inventory()` (`Item.cs:689, 716`), `BasePotion.Inventory()` (`BasePotion.cs:162`), `Item.PickUp()` (`Item.cs:628`)은 `AddOrUpdate`를 사용한다. 같은 시리얼의 아이템이 있으면 교체된다.

### 1.6 장착 캐시 (`Player.Equipped2`)
- `Equipped2`에 추가/제거하는 코드: `Item.Equip` (`Item.cs:450`), `Item.Unequip` (`Item.cs:476`), `LoadPlayer` (`IOClient.cs:167`), 사망 드랍 (`Player.cs:1623`), `BlackSmithSuit.Equip` (`script/item/defence/armor/5/BlackSmithSuit.cs:32`), `MinerSuit.Equip` (`MinerSuit.cs:32`).
- `Equipped2`를 읽는 코드: `Player.AttackSpeed/CastSpeed/GetStat/AC/Hit/Dam/HP/MP` (`Player.cs:277, 289, 587, 612, 637, 656, 821, 824, 1385, 1431, 1469, 1516, 1546`), `BaseObject.BuffArray` (`BaseObject.cs:47`), `Packets.cs:732, 803`, `WorldTimer.cs:283`, `Anvil.cs:139`, `Brazier.cs:115`, `BaseNode.cs:21`, `Aron.cs:75-77`, `IOClientChat.cs:1272-1274`.
- `Item.Delete` (`Item.cs:746-765`), `Item.InvSlot` setter (`Item.cs:317-341`), `Player.SwapItems` (`Player.cs:891-924`, `m_InvSlot` 직접 대입)는 `Equipped2`를 갱신하지 않는다.
- `Item.Equip`의 중복 장착 검사는 `World.NewItems.Where(m_Parent == player && InvSlot == eslot)` 이다. (`Item.cs:444`)
- `Player.Clear()` (`Player.cs:2337-2350`)는 `Equipped2`를 비우지 않는다. `LoadPlayer`는 `TryAdd`만 한다.

### 1.7 패킷 핸들러 슬롯 범위 (`io/IOClient.cs HandleIncoming`)
아래 핸들러는 `data[1]`(또는 `data[3]`, `invslot`)의 범위를 검증하지 않는다.

| opcode | 라인 | 용도 | 아이템 조회 조건 |
|---|---|---|---|
| 0x00 | 930 | 사용 | `m_Parent == player && InvSlot == data[1]` |
| 0x20 | 943 | 버리기 | `m_Parent == player && InvSlot == data[1]` (`item.Value == null`이면 949에서 NullReferenceException) |
| 0x1E | 969 | 장착 | `m_Parent == player && InvSlot == data[1]` |
| 0x23 | 985 | 해제 | `m_Parent == player && InvSlot == data[1] + 25` |
| 0x25 | 995 | 교체 | `ParSer == serial && InvSlot == data[1]`, 대상 `data[3]` (없으면 0) |
| 0x24 | 1009 | 건네기 | `Inventory.Where(ParSer == serial && InvSlot == data[1])` |
| 0x35 | 675 | 판매 | `ParSer == serial && InvSlot == data[1]` |
| 0x36 | 659 | 보관 | `ParSer == serial && InvSlot == data[1]` |
| 0x38 | 1067 | 수리 | `Inventory.Where(ParSer == serial && InvSlot == data[1])` |
| 0x3A | 610 | 출납 | `ParSer == serial && InvSlot == data[1] + 40` |
| 0x4E | 1112 | 수량 지정 | `Inventory.Where(InvSlot == invslot)` (`invItem == null` 검사가 `invItem.Quantity` 참조 **뒤**에 있음, 1125) |

### 1.8 바닥 아이템 만료 (`Timer/WorldTimer.cs:82-116`)
- 조건: `DropTime != 0 && m_Map != "inventory"`. 10초마다 실행, `ValidTime`(기본 10분, 물약 1분) 경과 시 `DeleteGround()`.
- `Clone()`으로 생성되어 인벤토리에 들어간 아이템은 `DropTime != 0`, `m_Map == null`이므로 이 조건에 걸린다. 로그 출력 시 `Loc.X` 참조로 예외가 나며 `DeleteGroundItem Err`가 콘솔에 찍힌 뒤 `DeleteGround()`가 실행되어 `NewItems`에서 제거된다.

### 1.9 몬스터 드랍 (`script/monster/Monster.cs:237-282`, `script/item/Item.cs:539-542`)
- `Item.Drop(Monster mob, Player player)` 는 `Drop(mob.m_Channel, mob.m_Loc, player.Map)` 이다. 맵만 플레이어 것을 쓴다.
- `WorldTimer.PlayerTick` (`WorldTimer.cs:194-211`)은 `BuffCase.Wall` 버프를 가진 플레이어에 대해 `buff.BuffEffect.Map`의 몬스터에 `TakeDamage(playe, buff)`를 호출한다. 플레이어의 현재 맵은 검사하지 않는다. 버프는 맵 이동 시 제거되지 않는다(`Player.Map` setter는 `m_Buffs`를 건드리지 않음).
- `DropLoot`의 자동 줍기 분기에서 인벤토리가 가득하면 `(inst as Item).Drop(play, 0)` (266). `Drop(Player, int j)` (`Item.cs:543-558`)는 `Quantity <= 0`이 아니면 `m_Parent.client.SendPacket`을 호출하는데, 새로 생성된 아이템의 `m_Parent`는 null이다.
- `DropLoot`의 자동 줍기 분기는 `inst = Inventory(play)` 결과가 null일 수 있는데(겹침 병합 시 null 반환, `Item.cs:694`) 바로 `.Name`을 참조한다 (259-260).

### 1.10 패킷 인코딩 (`model/Packets.cs:876-919`)
- `Byte[] ret = new Byte[1024];` 고정. 원문 3바이트가 4바이트로 늘어나므로 원문 766바이트를 넘으면 `ret[x * 4]`에서 IndexOutOfRangeException. 예외는 `Compile()` 호출자로 전파되어 해당 패킷은 전송되지 않고 호출자 로직이 중단된다.

---

## 2. 작업 목록

작업 순서는 3장을 따른다. 각 작업은 독립적으로 빌드 가능해야 한다.

### T1. 시리얼 발급을 락으로 보호 — `model/Serial.cs`

**현재 코드 (13-41)**
```csharp
private static Serial m_LastMobile = 0x10000;
private static Serial m_LastItem = 0x40000000;

public static Serial LastMobile { get { return m_LastMobile; } }
public static Serial LastItem { get { return m_LastItem; } }
...
public static Serial NewMobile
{
    get
    {
        while (World.FindMobile(++m_LastMobile) == -1);

        World.m_MObjects.TryAdd(m_LastMobile, m_LastMobile);
        return m_LastMobile;
    }
}
public static Serial NewItem
{
    get
    {
        while (World.FindMobile(++m_LastItem) == -1) ;

        World.m_MObjects.TryAdd(m_LastItem, m_LastItem);
        return m_LastItem;
    }            
}
```

**변경 코드**
```csharp
private static readonly object m_AllocLock = new object();
private static int m_LastMobile = 0x10000;
private static int m_LastItem = 0x40000000;

public static Serial LastMobile { get { return m_LastMobile; } }
public static Serial LastItem { get { return m_LastItem; } }

public static Serial NewMobile
{
    get
    {
        lock (m_AllocLock)
        {
            int candidate;
            do { candidate = ++m_LastMobile; }
            while (World.FindMobile(candidate) == Serial.MinusOne);

            World.m_MObjects.TryAdd(candidate, candidate);
            return candidate;
        }
    }
}
public static Serial NewItem
{
    get
    {
        lock (m_AllocLock)
        {
            int candidate;
            do { candidate = ++m_LastItem; }
            while (World.FindMobile(candidate) == Serial.MinusOne);

            World.m_MObjects.TryAdd(candidate, candidate);
            return candidate;
        }
    }
}
```
- `Serial`에는 `int`와의 암시적 변환 연산자가 양방향으로 있으므로(`Serial.cs:146-154`) 나머지 호출처는 수정 불필요.
- `World.FindMobile`은 `m_MObjects`가 null이면 생성한다(`World.cs:714-728`). 변경 없음.

### T2. `NewItems` 등록 실패를 감지하고 `AddOrUpdate`를 제거 — `model/World/World.cs`, `script/item/Item.cs`, `script/item/potions/BasePotion.cs` 등

**2-1. `World`에 등록 헬퍼 추가** (`World.cs`의 `SaveAll` 앞 아무 곳)
```csharp
/// <summary>
/// NewItems에 아이템을 등록한다. 같은 시리얼의 다른 객체가 이미 있으면 등록하지 않고 로그를 남긴다.
/// </summary>
public static bool RegisterItem(LKCamelot.script.item.Item item, string from)
{
    if (item == null) return false;
    if (NewItems.TryAdd(item.m_Serial, item)) return true;

    LKCamelot.script.item.Item exist;
    NewItems.TryGetValue(item.m_Serial, out exist);
    if (object.ReferenceEquals(exist, item)) return true;   // 이미 등록된 동일 객체

    string msg = string.Format("{0} [ItemSerialConflict] from={1} serial={2} new={3}(qty {4}) exist={5}(ParSer {6}, slot {7}, map {8})",
        DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), from, (int)item.m_Serial, item.Name, item.Quantity,
        exist == null ? "null" : exist.Name,
        exist == null ? 0 : exist.ParSer,
        exist == null ? -2 : exist.InvSlot,
        exist == null ? "" : exist.m_Map);
    Console.WriteLine(msg);
    io.IOClient.WriteBug(msg);
    return false;
}
```

**2-2. `AddOrUpdate` 4곳을 `RegisterItem`으로 교체**

| 파일:라인 | 현재 | 변경 |
|---|---|---|
| `script/item/Item.cs:628` | `World.NewItems.AddOrUpdate(this.m_Serial, this, (key, value) => value = this);` | `World.RegisterItem(this, "Item.PickUp");` |
| `script/item/Item.cs:689` | 동일 | `World.RegisterItem(this, "Item.Inventory.partial");` |
| `script/item/Item.cs:716` | 동일 | `World.RegisterItem(this, "Item.Inventory");` |
| `script/item/potions/BasePotion.cs:162` | 동일 | `World.RegisterItem(this, "BasePotion.Inventory");` |

**2-3. `TryAdd` 호출을 `RegisterItem`으로 교체** (반환값 무시 가능, 로그 목적)

`script/item/Item.cs:824`(Clone, T3에서 함께 수정), `script/monster/Monster.cs:268, 275`(T11에서 함께 수정), `script/monster/nodes/BaseNode.cs:92, 109`, `script/npc/etc/Anvil.cs:42, 347`, `script/npc/etc/Brazier.cs:37, 133`, `script/npc/npcs/Aron.cs:166`, `Timer/WorldTimer.cs:66`, `io/IOClientChat.cs:384, 396`, `model/Objects/Player.cs:1652`.
`Server.cs:127`(파일 로드)은 그대로 둔다.

### T3. `Item.Clone()`이 소유자와 DropTime을 복사하지 않도록 변경 — `script/item/Item.cs:814-826`

**현재 코드**
```csharp
public Item Clone()
{
    script.item.Item item = (script.item.Item)Activator.CreateInstance(Type.GetType(this.GetType().ToString()));

    item.Stage = this.Stage;
    item.Quantity = this.Quantity;
    item.Parent = this.Parent;
    item.m_InvSlot = -1;
    item.DropTime = LKCamelot.Server.tickcount.ElapsedMilliseconds;

    World.NewItems.TryAdd(item.m_Serial, item);
    return item;
}
```

**변경 코드**
```csharp
public Item Clone()
{
    script.item.Item item = (script.item.Item)Activator.CreateInstance(Type.GetType(this.GetType().ToString()));

    item.Stage = this.Stage;
    item.Quantity = this.Quantity;
    item.m_Parent = null;       // 소유자는 호출자가 명시적으로 지정한다
    item.ParSer = 0;
    item.m_InvSlot = -1;
    item.m_Map = null;
    item.m_Loc = null;
    item.DropTime = 0;          // 바닥에 떨굴 때 Drop()이 설정한다

    World.RegisterItem(item, "Item.Clone");
    return item;
}
```
- `Durability`는 기존에도 복사하지 않았다(생성자에서 `InitMaxHits`). 기존 동작 유지.
- 호출처 영향 확인 결과(grep 전수):
  - `Player.Event_Give` (`Player.cs:2308`): 직후 `Cloneitem.Parent = this` 지정. T14에서 수정.
  - `Item.Drop(Player, int)` (`Item.cs:553`): 직후 `clone.Drop(...)`. Parent 불필요.
  - `Anvil.Event_Give` (`Anvil.cs:66, 98, 116`), `Anvil.Process` (`235, 266`): Parent에 의존하는 코드 없음(`Delete(player)`, `Drop(player)`, `Stage`, `Name`, `TryUpgrade()`만 사용).
  - `Brazier.cs:75`, `AutoShopNPC.cs:44`: 직후 `Parent = null; ParSer = 0;` 이미 수행.

### T4. Anvil 유령 아이템 정리 — `script/npc/etc/Anvil.cs`

**4-1. Event_Give (62-68)**
```csharp
// 현재
if (Upgrade != null)
    return;
Upgrade = giveitem.Clone();
giveitem.Delete(player);

// 변경 (T3가 적용되어도 명시적으로 유지)
if (Upgrade != null)
    return;
Upgrade = giveitem.Clone();
Upgrade.Parent = null;
Upgrade.ParSer = 0;
giveitem.Delete(player);
```

**4-2. Process 방어구/무기 분기 (235-240, 266-271)** 두 곳 동일
```csharp
// 현재
Result = Upgrade.Clone();
if (!Result.TryUpgrade())
{
    Result.Delete(player);
    Result = null;
}

// 변경
Result = Upgrade.Clone();
Result.Parent = null;
Result.ParSer = 0;
if (!Result.TryUpgrade())
{
    Result.Delete(player);
    Result = null;
}
```

**4-3. Process 제작 분기 (344-348)**
```csharp
// 현재
GiveXP = Convert.ToInt32(key[1]);
Result.Parent = player;

World.NewItems.TryAdd(Result.m_Serial, Result);
return Result.NPrefix() + " " + Result.Name;

// 변경 — Result.Parent = player 삭제. 완료 시 Result.Drop(player)가 소유자를 null로 만들며, 그 사이 Parent를 읽는 코드가 없다.
GiveXP = Convert.ToInt32(key[1]);

World.RegisterItem(Result, "Anvil.Craft");
return Result.NPrefix() + " " + Result.Name;
```

**4-4. TakeDamage 실패 분기 (185-194)**
```csharp
// 현재
else
{
    if (Upgrade != null && Upgrade.Stage <= 3)
    {
        Upgrade.Stage = 0;
        Upgrade.Drop(player);

    }
    Event_Chat("아이템 제작에 실패하였습니다.", true);
}

// 변경
else
{
    if (Upgrade != null)
    {
        if (Upgrade.Stage <= 3)
        {
            Upgrade.Stage = 0;
            Upgrade.Drop(player);
        }
        else
        {
            Upgrade.Delete(player);     // NewItems에서 제거. 기존에는 참조만 끊어 아이템이 남았다.
        }
    }
    Event_Chat("아이템 제작에 실패하였습니다.", true);
}
```

**4-5. `World.NewItems.TryAdd(item.m_Serial, item);` (42)** → `World.RegisterItem(item, "Anvil.Alive=false");`

### T5. 인벤토리 조회/슬롯 배정 수정 — `model/Objects/Player.cs`

**5-1. 락 객체 추가** (`Player` 필드 영역, 222행 `Equipped2` 선언 근처)
```csharp
/// <summary>인벤토리 슬롯 배정(GetFreeSlot 호출과 InvSlot 대입)을 감싸는 락. 플레이어당 하나.</summary>
public readonly object SlotLock = new object();
```

**5-2. `Inventory` 속성 (304-310)**
```csharp
// 현재
return World.NewItems.Where(xe => xe.Value.Parent == this || xe.Value.ParSer == this.m_Serial && xe.Value.InvSlot >= 0 && xe.Value.InvSlot < 24).Select(xe => xe.Value).ToList();

// 변경
return World.NewItems.Values
    .Where(xe => (xe.m_Parent == this || xe.ParSer == this.m_Serial) && xe.InvSlot >= 0 && xe.InvSlot < 24)
    .ToList();
```
변경 후 동작이 달라지는 호출처(사실):
- `IOClientChat.GMReset` (`IOClientChat.cs:596-602`): 기존에는 `Parent == this`인 장착/창고 아이템도 삭제했다. 변경 후 인벤토리(0~23)만 삭제한다.
- `Player.HPCur` 사망 처리의 `Settings.DieDropItem` 분기 (`Player.cs:1660`): 기존에는 장착/창고 아이템도 떨궜다. 변경 후 인벤토리만. 현재 `Settings.DieDropItem = false` (`Settings.cs:96`).
- 그 외 호출처(1.2절 grep 목록: `Alias`, `Arnold`, `Boy`, `Loen`, `RestEmployee`, `ExchangeBox`, `IOClient 0x3A/0x24/0x38/0x4E`, `Item.PickUp/Inventory`, `BasePotion`, `Player.Event_Give`)는 모두 인벤토리(0~23)만을 의도한 코드이며, 대부분 `InvSlot < 24`를 추가로 걸고 있다.

**5-3. `GetFreeSlots`, `GetFreeSlot` (1767-1803)**
```csharp
// 변경 (두 메서드 전체 교체)
private List<script.item.Item> OccupiedInventorySlots()
{
    return World.NewItems.Values
        .Where(xe => xe.m_Parent != null
                  && (xe.m_Parent == this || xe.ParSer == this.m_Serial)
                  && xe.InvSlot >= 0 && xe.InvSlot < 24)
        .OrderBy(xe => xe.InvSlot)
        .ToList();
}

public int GetFreeSlots()
{
    return 24 - OccupiedInventorySlots().Count;
}

public int GetFreeSlot()
{
    var inventory = OccupiedInventorySlots();
    if (inventory.Count >= 24)
        return -1;

    int itr = 0;
    foreach (var item in inventory)
    {
        if (item.InvSlot > itr)
            return itr;             // 빈 칸 발견
        if (item.InvSlot == itr)
            itr++;                  // 같은 번호가 둘 이상이면 두 번째 이후는 건너뜀
    }
    return itr < 24 ? itr : -1;
}
```

**5-4. `GetFreeSlot()` 호출과 `InvSlot` 대입을 `lock (대상플레이어.SlotLock)`으로 감싼다.** 대상 코드 블록:

| 파일 | 메서드 | 감쌀 범위 | 락 대상 |
|---|---|---|---|
| `script/item/Item.cs:588-657` | `PickUp` | `var slot = player.GetFreeSlot();`부터 메서드 끝까지 | `player.SlotLock` |
| `script/item/Item.cs:665-720` | `Inventory(Player play)` | 메서드 본문 전체 | `play.SlotLock` |
| `script/item/potions/BasePotion.cs:68-114` | `PickUp` | 본문 전체 | `player.SlotLock` |
| `script/item/potions/BasePotion.cs:122-166` | `Inventory` | 본문 전체 | `play.SlotLock` |
| `script/item/Item.cs:472-477` | `Unequip` | `var freeslot = Parent.GetFreeSlot();` ~ `InvSlot = freeslot;` | `Parent.SlotLock` |
| `model/Objects/Player.cs:2252-2317` | `Event_Give` | 본문 전체 | `this.SlotLock` (받는 쪽) |
| `io/IOClient.cs:617-652` | 0x3A 출납 | `if (player.GetFreeSlot() == -1) return;`부터 분기 끝까지 | `player.SlotLock` |
| `io/IOClient.cs:177-182` | `LoadPlayer` 재배치 루프 | 루프 전체 (T6에서 교체되는 코드) | `player.SlotLock` |

- C#의 `lock`은 재진입 가능하므로 `Event_Give` 안에서 `Inventory()`를 호출해도 교착되지 않는다.
- 한 연산에서 두 플레이어의 락을 동시에 잡는 코드는 만들지 않는다(현재 `Event_Give`는 받는 쪽만 잠근다).

**5-5. `Player.Event_DragDrop` (2318-2328)** 은 호출처가 없다(grep 결과 정의만 존재). `GetFreeSlot()`이 -1을 반환해도 그대로 `InvSlot`에 대입한다. 삭제한다.

### T6. 로그인 시 아이템 복원 수정 — `io/IOClient.cs:155-183`

**현재 코드**
```csharp
//아이템 셋팅
List<script.item.Item> temp = new List<script.item.Item>();
foreach (var item in World.NewItems.Where(xe => (xe.Value.m_Parent == player || xe.Value.ParSer == player.m_Serial) && !Settings.NoSaveItem.Contains(xe.Value.GetType()) ).ToList())
{
    item.Value.Parent = player;

    if (item.Value.InvSlot >= 0 && item.Value.InvSlot < 24)
    {
        SendPacket(new AddItemToInventory2(item.Value).Compile());
    }
    else if (item.Value.InvSlot >= 25 && item.Value.InvSlot <= 30)
    {
            player.Equipped2.TryAdd(item.Value.m_Serial, item.Value);
            SendPacket(new EquipItem2(item.Value).Compile());
    }
    else if (item.Value.InvSlot >= 40 && item.Value.InvSlot <= 51)
    {
        SendPacket(new AddItemToEntrust(item.Value).Compile());
    }
    else
        temp.Add(item.Value);
}
foreach (var it in temp)
{
    int slot = player.GetFreeSlot();
    if (slot != -1)
        it.InvSlot = slot;
}
temp.Clear();
```

**변경 코드**
```csharp
//아이템 셋팅
player.Equipped2.Clear();                                   // 재접속마다 장착 캐시를 실제 슬롯 상태로 재구성
List<script.item.Item> unknownSlot = new List<script.item.Item>();   // 24, 31~39, 52 이상
List<script.item.Item> orphan = new List<script.item.Item>();        // InvSlot < 0
foreach (var item in World.NewItems.Where(xe => (xe.Value.m_Parent == player || xe.Value.ParSer == player.m_Serial) && !Settings.NoSaveItem.Contains(xe.Value.GetType())).ToList())
{
    item.Value.Parent = player;
    int slot = item.Value.InvSlot;

    if (slot >= 0 && slot < 24)
        SendPacket(new AddItemToInventory2(item.Value).Compile());
    else if (slot >= 25 && slot <= 30)
    {
        player.Equipped2.TryAdd(item.Value.m_Serial, item.Value);
        SendPacket(new EquipItem2(item.Value).Compile());
    }
    else if (slot >= 40 && slot <= 51)
        SendPacket(new AddItemToEntrust(item.Value).Compile());
    else if (slot < 0)
        orphan.Add(item.Value);
    else
        unknownSlot.Add(item.Value);
}

// 슬롯이 없는 소유 아이템: 정상 흐름에서는 생기지 않는다(Drop은 Parent를 null로, Delete는 NewItems에서 제거).
// Clone 잔재이므로 기록 후 제거한다. 저장 대상(InvSlot >= 0)이 아니므로 파일에는 원래 남지 않는 아이템이다.
foreach (var it in orphan)
{
    io.IOClient.WriteBug(string.Format("{0} [LoadPlayer] orphan removed: player={1} serial={2} name={3} stage={4} qty={5}",
        DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), player.Name, (int)it.m_Serial, it.Name, it.Stage, it.Quantity));
    script.item.Item removed;
    World.NewItems.TryRemove(it.m_Serial, out removed);
}

lock (player.SlotLock)
{
    foreach (var it in unknownSlot)
    {
        int slot = player.GetFreeSlot();
        if (slot != -1)
            it.InvSlot = slot;
        else
            io.IOClient.WriteBug(string.Format("{0} [LoadPlayer] unknown slot item not placed: player={1} serial={2} name={3} slot={4}",
                DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), player.Name, (int)it.m_Serial, it.Name, it.InvSlot));
    }
}
```
- 보고된 버그 1은 `orphan` 분기의 아이템이 기존 코드에서 `temp`로 들어가 재배치된 결과다. 이 변경으로 재배치가 사라진다.

### T7. 장착 캐시를 `InvSlot` setter에서 단일 관리 — `script/item/Item.cs:317-341`, `model/Objects/Player.cs:891-924` 외

**7-1. `Item.InvSlot` setter 교체**
```csharp
public int InvSlot
{
    get { return m_InvSlot; }
    set
    {
        if (m_InvSlot == value) return;

        var Old_InvSlot = m_InvSlot;
        var parent = m_Parent;
        var client = (parent != null) ? parent.client : null;

        // 장착 슬롯에서 벗어나면 캐시에서 제거
        if (Old_InvSlot >= 25 && Old_InvSlot <= 30 && parent != null)
        {
            script.item.Item removed;
            parent.Equipped2.TryRemove(m_Serial, out removed);
        }

        if (client != null)
        {
            if (Old_InvSlot >= 0 && Old_InvSlot < 24)
                client.SendPacket(new DeleteItemSlot((byte)Old_InvSlot).Compile());
            else if (Old_InvSlot >= 25 && Old_InvSlot <= 30)
                client.SendPacket(new DeleteEquipItem2(this).Compile());
            else if (Old_InvSlot >= 40)
                client.SendPacket(new DeleteEntrustSlot((byte)(Old_InvSlot - 40)).Compile());
        }

        m_InvSlot = value;

        // 장착 슬롯에 들어가면 캐시에 추가
        if (m_InvSlot >= 25 && m_InvSlot <= 30 && parent != null)
            parent.Equipped2.TryAdd(m_Serial, this);

        if (client != null)
        {
            if (m_InvSlot >= 0 && m_InvSlot < 24)
                client.SendPacket(new AddItemToInventory2(this).Compile());
            else if (m_InvSlot >= 25 && m_InvSlot <= 30)
                client.SendPacket(new EquipItem2(this).Compile());
            else if (m_InvSlot >= 40)
                client.SendPacket(new AddItemToEntrust(this).Compile());
        }
    }
}
```
- 기존 코드는 `m_Parent`/`client`가 null이면 NullReferenceException이 났다. null 검사가 추가된다.
- `Item.Delete` (`Item.cs:746-765`)는 `this.InvSlot = -1;`을 `this.Parent = null;`보다 먼저 호출하므로, 이 setter만으로 삭제 시 캐시 제거가 이루어진다. `Delete`는 수정하지 않는다.
- `Item.Parent` setter (`Item.cs:363-379`)가 소유자 변경 시 `InvSlot = -1`을 호출할 때 `m_Parent`는 아직 이전 소유자이므로, 이전 소유자의 캐시에서 제거된다.

**7-2. 중복 캐시 조작 제거**
- `script/item/Item.cs:450` `Parent.Equipped2.TryAdd(m_Serial, this);` → 삭제 (직전 `InvSlot = eslot;`이 처리)
- `script/item/Item.cs:476` `Parent.Equipped2.TryRemove(m_Serial, out outt);` → 삭제 (직후 `InvSlot = freeslot;`이 처리). `script.item.Item outt;` 선언도 삭제.
- `script/item/defence/armor/5/BlackSmithSuit.cs:32`, `MinerSuit.cs:32` `Parent.Equipped2.TryAdd(this.m_Serial, this);` → 삭제
- `io/IOClient.cs:167` (LoadPlayer) 와 `model/Objects/Player.cs:1623` (사망 드랍) 의 `TryAdd`/`TryRemove`는 유지한다. LoadPlayer는 InvSlot을 바꾸지 않으므로 필요하고, 사망 드랍은 `Drop` → `InvSlot = -1`로 중복 제거되지만 무해하다.

**7-3. `Player.SwapItems` (891-924) 범위 검증**
```csharp
public virtual void SwapItems(LKCamelot.script.item.Item initem, LKCamelot.script.item.Item outitem, int outslot)
{
    if (initem == null) return;
    if (outslot < 0 || outslot >= 24) return;                     // 인벤토리 범위만 허용
    if (initem.InvSlot < 0 || initem.InvSlot >= 24) return;
    if (outitem != null && (outitem.InvSlot < 0 || outitem.InvSlot >= 24)) return;

    if (outitem == null)
    {
        initem.InvSlot = outslot;
    }
    else
    {
        int inslot = initem.InvSlot;
        client.SendPacket(new DeleteItemSlot((byte)inslot).Compile());
        client.SendPacket(new DeleteItemSlot((byte)outslot).Compile());
        outitem.m_InvSlot = inslot;      // 0~23 범위가 보장되므로 캐시 영향 없음
        initem.m_InvSlot = outslot;
        client.SendPacket(new AddItemToInventory2(initem).Compile());
        client.SendPacket(new AddItemToInventory2(outitem).Compile());
    }
}
```
(기존의 빈 `try { } catch { Console.WriteLine(...) }` 블록은 제거)

### T8. 패킷 핸들러 슬롯 범위 검증 — `io/IOClient.cs HandleIncoming`

각 `case` 진입 직후에 아래 검사를 추가한다. `return`은 기존 핸들러들과 동일하게 `switch`를 빠져나오는 용도로 사용한다(기존 코드도 `return` 사용).

| opcode | 추가할 검사 | 추가로 바꿀 것 |
|---|---|---|
| 0x00 (930) | `if (data.Length < 2 \|\| data[1] >= 24) return;` (기존 `if (data[1] == 0) return;`은 유지) | |
| 0x20 (943) | `if (data.Length < 2 \|\| data[1] >= 24) return;` | `if (item.Value != null && !item.Value.Stackable) ... else ...` 를 `if (item.Value == null) return;` 선행 후 분기 |
| 0x1E (969) | `if (data.Length < 2 \|\| data[1] >= 24) return;` | |
| 0x23 (985) | `if (data.Length < 2 \|\| data[1] > 5) return;` | |
| 0x25 (995) | `if (data.Length < 2 \|\| data[1] >= 24) return;` 그리고 `sss` 계산 뒤 `if (sss >= 24) return;` | 조회 조건 `ParSer == player.m_Serial` → `m_Parent == player` |
| 0x24 (1009) | `if (data.Length < 6 \|\| data[1] >= 24) return;` (`p.ReadInt32()`가 4바이트를 읽음) | |
| 0x35 (675) | `if (data.Length < 2 \|\| data[1] >= 24) return;` | 조회 조건 `ParSer == player.m_Serial` → `m_Parent == player` |
| 0x36 (659) | `if (data.Length < 2 \|\| data[1] >= 24) return;` | 조회 조건 `ParSer == player.m_Serial` → `m_Parent == player` |
| 0x38 (1067) | `if (data.Length < 2 \|\| data[1] >= 24) return;` | |
| 0x3A (610) | `if (data.Length < 2 \|\| data[1] >= 12) return;` | 조회 조건 `ParSer == player.m_Serial` → `m_Parent == player` |
| 0x4E (1112) | `invslot` 읽은 뒤 `if (invslot < 0 \|\| invslot >= 24) return;` | `var invItem = ...; if (invItem == null) return;` 를 `if (amount > invItem.Quantity)` **앞**으로 이동 (현재 1124-1128 순서가 반대) |

`m_Parent == player`로 바꾸는 이유(사실): 해당 핸들러는 접속 중인 플레이어의 패킷만 처리하며, `LoadPlayer`가 접속 시 모든 소유 아이템의 `Parent`를 설정한다. `ParSer` 비교는 시리얼이 같은 다른 플레이어의 아이템까지 조회한다.

### T9. 창고 출납(0x3A) 물약 분기 수정 — `io/IOClient.cs:620-648`

**현재 코드**
```csharp
if (itemtofind is script.item.BasePotion)
{
    var potions = player.Inventory.Where(xe => xe.Name == itemtofind.Name && xe.InvSlot < 24).FirstOrDefault();

    if (potions != null)
    {
        int Remainder;
        if ((potions.Quantity + itemtofind.Quantity) > 24)            // 바닥 갯수와 인벤 갯수가 24개가 넘어
        {
            Remainder = (24 - potions.Quantity);           // 소유 가능한 갯수를 구함              
            itemtofind.Quantity -= Remainder;                          // 바닥에 떨어진 아이템 갯수를  삭제
            potions.Quantity += Remainder;                  // 줍는다.
            SendPacket(new LKCamelot.model.AddItemToEntrust(itemtofind).Compile());       //보관함에 뿌린다.
            SendPacket(new LKCamelot.model.AddItemToInventory2(potions).Compile());       //인벤토리에 뿌린다.
        }
        else
        {
            potions.Quantity += itemtofind.Quantity;                   // 아이템을 주워 넣는다.
            SendPacket(new LKCamelot.model.AddItemToInventory2(potions).Compile());       //인벤토리에 뿌린다.

            // 인벤토리 아이템 삭제
            itemtofind.Delete(player);
        }
    }
    else
    {
        itemtofind.InvSlot = player.GetFreeSlot();
    }
}
```

**변경 코드**
```csharp
if (itemtofind is script.item.BasePotion)
{
    // 아직 여유가 있는 같은 종류의 인벤토리 스택만 병합 대상으로 삼는다.
    var potions = player.Inventory
        .Where(xe => xe.Name == itemtofind.Name && xe.Stage == itemtofind.Stage && xe.Quantity < xe.Limit)
        .FirstOrDefault();

    if (potions != null)
    {
        int room = potions.Limit - potions.Quantity;        // 하드코딩 24 대신 Limit(BasePotion = 24)
        if (itemtofind.Quantity > room)
        {
            itemtofind.Quantity -= room;
            potions.Quantity += room;
            SendPacket(new LKCamelot.model.AddItemToEntrust(itemtofind).Compile());
            SendPacket(new LKCamelot.model.AddItemToInventory2(potions).Compile());
        }
        else
        {
            potions.Quantity += itemtofind.Quantity;
            SendPacket(new LKCamelot.model.AddItemToInventory2(potions).Compile());
            itemtofind.Delete(player);
        }
    }
    else
    {
        // 같은 물약이 없거나 모두 가득 찬 경우: 새 칸으로 이동. 빈 칸 존재는 위의 GetFreeSlot() != -1 검사로 보장됨
        itemtofind.InvSlot = player.GetFreeSlot();
    }
}
```
- T5-4에 따라 이 블록 전체(`if (player.GetFreeSlot() == -1) return;` 포함)를 `lock (player.SlotLock)`으로 감싼다.

### T10. 바닥 아이템 만료 조건 수정 — `Timer/WorldTimer.cs:87`

```csharp
// 현재
var ItemList = World.NewItems.Where(xe => xe.Value.DropTime != 0 && xe.Value.m_Map != "inventory").OrderByDescending(xe => xe.Value.DropTime).ToList();

// 변경 — 바닥 아이템의 정의(1.1절)대로 소유자가 없고 좌표가 있는 아이템만 대상
var ItemList = World.NewItems.Where(xe => xe.Value.DropTime != 0
                                       && xe.Value.m_Parent == null
                                       && xe.Value.m_Loc != null
                                       && xe.Value.m_Map != null
                                       && xe.Value.m_Map != "inventory").ToList();
```
- `OrderByDescending`은 결과에 영향이 없으므로 제거해도 된다.
- 변경 후 로그 출력부의 `item.Value.Loc.X`는 null이 아님이 보장된다.

### T11. 몬스터 드랍 맵/자동 줍기 수정 — `script/item/Item.cs`, `script/monster/Monster.cs`

**11-1. `Item.Drop(Monster, Player)` (`Item.cs:539-542`)**
```csharp
// 현재
public void Drop(script.monster.Monster mob, Player player)
{
    Drop(mob.m_Channel, mob.m_Loc, player.Map);
}

// 변경 — 몬스터가 죽은 맵에 생성
public void Drop(script.monster.Monster mob, Player player)
{
    Drop(mob.m_Channel, mob.m_Loc, mob.m_Map);
}
```

**11-2. `Item.Drop(Player, int)` (`Item.cs:543-558`)** null 검사 추가
```csharp
public void Drop(Player player, int j)
{
    if (this.Quantity <= j)
        Drop(player.m_Channel, player.Loc, player.Map);
    else
    {
        this.Quantity -= j;
        if (m_Parent != null && m_Parent.client != null)
            m_Parent.client.SendPacket(new AddItemToInventory2(this).Compile());

        script.item.Item clone = this.Clone();
        clone.Quantity = j;
        clone.Drop(player.m_Channel, player.Loc, player.Map);
    }
}
```

**11-3. `Monster.DropLoot` (`Monster.cs:237-282`)** 아이템 분기 교체
```csharp
public virtual void DropLoot(Player play)
{
    if (Loot == null) return;

    foreach (var loot in Loot.m_Entries)
    {
        if (!loot.TryDrop()) continue;

        var inst = Activator.CreateInstance(Type.GetType(loot.t_item.ToString())) as script.item.Item;
        if (inst == null) return;

        if (inst is script.item.Gold)
        {
            var amount = (int)(loot.m_Quantity.Roll() * Settings.GOLDRate[0]);
            inst.Quantity = amount;
        }

        if (play.AutoLoot)
        {
            if (inst is script.item.Gold)
            {
                play.Gold += (uint)inst.Quantity;
            }
            else if (play.GetFreeSlots() > 0)
            {
                string itemName = inst.Name;                 // Inventory()가 병합 시 null을 반환하므로 호출 전에 이름을 확보
                inst.Inventory(play);                        // 등록(RegisterItem)과 AddItemToInventory2 전송을 내부에서 수행
                play.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, this.Name + " gave you " + itemName + ".").Compile());
            }
            else
            {
                // 기존: inst.Drop(play, 0) → m_Parent가 null인 상태에서 m_Parent.client 참조로 예외
                World.RegisterItem(inst, "Monster.DropLoot.AutoLootFull");
                inst.Drop(this, play);
                inst.DropTime = Server.tickcount.ElapsedMilliseconds;
            }
        }
        else
        {
            World.RegisterItem(inst, "Monster.DropLoot");
            inst.Drop(this, play);                           // Loc setter가 몬스터 맵/채널로 CreateItemGround2를 브로드캐스트
            inst.DropTime = Server.tickcount.ElapsedMilliseconds;
            // 기존 World.SendToAll(new QueDele(play.m_Channel, play.Map, new CreateItemGround2(...)))는
            // 플레이어 맵으로 한 번 더 보내는 중복 전송이므로 삭제
        }
        return;
    }
}
```
- `Item.Drop(int, Point2D, string)`은 `Loc` setter에서 `World.SendToAll(QueDele(m_Channel, m_Map, CreateItemGround2))`를 호출한다(`Item.cs:343-356`). 따라서 별도 브로드캐스트는 필요 없다.
- `BaseNode.cs:108-110`도 같은 패턴(`Drop(play)` 후 중복 `SendToAll`)이나 플레이어 위치에 떨구는 것이 의도이므로 변경하지 않는다.

### T12. 패킷 인코딩 버퍼 크기 — `model/Packets.cs:876-919`

출력 바이트를 바꾸지 않고 버퍼 크기만 수정한다(기존 `var_c`/`var_b` 유지 동작 그대로).
```csharp
public Byte[] Encrypt(Byte[] data)
{
    int mLoopItr = data.Count() / 3;
    if (data.Count() % 3 != 0)
        mLoopItr++;

    Byte[] ret = new Byte[mLoopItr * 4 + 2];      // 기존: new Byte[1024] 고정
    int loop3 = 0;
    byte var_f, var_e, var_d, var_c = 0, var_b = 0;

    for (int x = 0; x < mLoopItr; x++)
    {
        // ... 기존 루프 본문 그대로 ...
    }

    int size = mLoopItr * 4;                      // 기존: Array.IndexOf<Byte>(ret, 0)
    ret[size] = 0x2E;
    ret[size + 1] = 0x0A;
    return ret;                                   // 기존 Array.Resize 제거
}
```
- 인코딩된 바이트는 모두 `0x3B` 이상이므로 기존 `IndexOf(ret, 0)`는 항상 `mLoopItr * 4`를 반환했다. 출력은 동일하다.

### T14. `Player.Event_Give` 부분 수량 경로 수정 — `model/Objects/Player.cs:2303-2315`

```csharp
// 현재
else
{
    giveItem.Quantity -= amount;
    giveItem.m_Parent.client.SendPacket(new AddItemToInventory2(giveItem).Compile());

    script.item.Item Cloneitem = (script.item.Item)giveItem.Clone();
    Cloneitem.Quantity = amount;
    Cloneitem.Parent = this;
    Cloneitem.InvSlot = this.GetFreeSlot();
    Cloneitem.m_Parent.client.SendPacket(new AddItemToInventory2(Cloneitem).Compile());

    return true;
}

// 변경 — 메서드 첫 줄에서 구한 slot을 재사용. GetFreeSlot 재호출 제거.
else
{
    giveItem.Quantity -= amount;
    if (giveItem.m_Parent != null && giveItem.m_Parent.client != null)
        giveItem.m_Parent.client.SendPacket(new AddItemToInventory2(giveItem).Compile());

    script.item.Item Cloneitem = giveItem.Clone();
    Cloneitem.Quantity = amount;
    Cloneitem.Parent = this;
    Cloneitem.m_Map = "inventory";
    Cloneitem.DropTime = 0;
    Cloneitem.InvSlot = slot;        // setter가 AddItemToInventory2를 전송하므로 아래 중복 전송은 삭제

    return true;
}
```
- 메서드 전체를 `lock (this.SlotLock)`으로 감싼다(T5-4).
- 2298행 `giveItem.m_InvSlot = slot;` 직접 대입은 그대로 두어도 된다(0~23 범위, 직후 명시적 전송 존재).

---

## 3. 작업 순서

1. **T1** (시리얼 락) — 다른 작업과 독립. 가장 먼저.
2. **T2** (RegisterItem, AddOrUpdate 제거) — T3, T4, T11이 이 헬퍼를 사용.
3. **T3** (Clone) → **T4** (Anvil) → **T14** (Event_Give) — Clone 의미 변경과 그 호출처.
4. **T5** (Inventory/GetFreeSlot/락) → **T6** (LoadPlayer) — T6이 `SlotLock`을 사용.
5. **T7** (InvSlot setter/캐시) → **T8** (핸들러 범위 검증) → **T9** (출납).
6. **T10** (만료 조건), **T11** (드랍 맵), **T12** (인코딩 버퍼) — 각각 독립.

각 단계 후 빌드하여 컴파일 오류가 없는지 확인한다.

---

## 4. 검증

### 4.1 빌드
- `LKCamelot.sln`을 Visual Studio(.NET Framework 4.5 타게팅 가능 버전)로 빌드. 참조 어셈블리(`MySql.Data` 등)는 `Libs/`, `packages/` 에 있다.
- 경고가 아닌 오류가 0건이어야 한다.

### 4.2 저장 파일 무결성 점검 (서버 기동 전/후 비교)
`worldsaveIt.txt` 형식: `시리얼,타입,내구도,ParSer,InvSlot,Stage,수량`

PowerShell:
```powershell
# 시리얼 중복
Import-Csv .\worldsaveIt.txt -Header s,t,d,p,slot,st,q | Group-Object s | Where-Object Count -gt 1 | Select-Object Name,Count
# 같은 소유자의 같은 슬롯 중복 (인벤토리/장착/창고 겹침)
Import-Csv .\worldsaveIt.txt -Header s,t,d,p,slot,st,q | Group-Object p,slot | Where-Object Count -gt 1 | Select-Object Name,Count
```
수정 후 운영에서 두 결과가 모두 0건이어야 한다. 수정 전 데이터에 이미 중복이 있으면 그 행은 수동 정리 대상이다.

### 4.3 시나리오별 확인 절차

| 버그 | 절차 | 기대 결과 |
|---|---|---|
| 1 | (a) 4단 이상 장비를 모루에 넣고 두드려 실패시킨 뒤 재접속 (b) 장비를 모루에 넣은 채 재접속 후 두드려 완료 | (a) 인벤토리에 해당 장비 없음 (b) 재접속 직후 인벤토리에 장비가 나타나지 않고, 완료 시 결과물 1개만 바닥에 생성 |
| 2 | 인벤토리에 같은 물약 24개 보유 상태로 창고의 물약 꺼내기. 10개 보유 상태로 반복 | 24개일 때 새 칸으로 전체 이동. 10개일 때 14개 병합되고 나머지는 창고에 남음 |
| 3 | `@자동`을 켠 상태로 바닥 아이템 위에서 수동 줍기 키를 반복. 23칸 보유 상태에서 다른 플레이어로부터 겹침 아이템 일부 수량 받기 | `bugs.txt`에 `[ItemSerialConflict]` 없음. 4.2의 소유자+슬롯 중복 0건. 받은 아이템이 24번째 칸에 표시되고 10분(물약 1분) 뒤에도 남아 있음. 콘솔에 `DeleteGroundItem Err` 없음 |
| 4 | 무기 장착 후 교체(0x25)·판매(0x35)·보관(0x36)·건네기(0x24) 패킷에 장착 슬롯 번호(25~30)를 넣어 전송. 재접속 | 모두 무시됨. `UpdateCharStats`의 공격력이 장착 슬롯의 무기 1개 기준과 일치. 재접속 후 `Equipped2.Count` == 슬롯 25~30 아이템 수 |
| 5 | 클라이언트 2개 이상으로 서로 다른 맵에서 동시에 몬스터를 처치하며 10분 이상 반복. 상점 구매 병행 | `bugs.txt`에 `[ItemSerialConflict]` 0건. 4.2의 시리얼 중복 0건. 각 플레이어 인벤토리에 상대 아이템이 보이지 않음 |
| 확인요청 1 | 불벽을 깐 뒤 포탈로 다른 맵 이동. 벽에서 몬스터가 죽을 때까지 대기. GM 명령 `#맵정보 [몬스터맵]`, `#맵정보 [현재맵]` | 아이템 개수가 몬스터 맵에서만 증가 |
| 확인요청 2 | `@자동` + 인벤토리 24칸 가득 상태로 몬스터 처치 | 아이템이 몬스터 위치 바닥에 생성되고 주울 수 있음. 콘솔에 `Unknown process exception` 없음 |
| 추가 | `UpdateChatBox`로 800바이트 이상 문자열 전송(GM 공지 등) | 서버 예외 없이 전송 |

### 4.4 로그 위치
- `bugs.txt` (실행 폴더): `IOClient.WriteBug` 출력. T2, T6에서 추가한 로그가 기록된다.
- `Settings.LogPath\yyyyMMdd\yyyyMMdd_Log_DeleteGroundItem.txt`: 바닥 아이템 만료 기록.
- 콘솔: `[ItemSerialConflict]`, `DeleteGroundItem Err`, `Unknown process exception`.

---

## 5. 범위 외 사항

- 클라이언트 실행 파일의 패킷 처리 방식은 이 저장소에 없어 확인하지 않았다. 이 문서의 모든 수정은 서버 소스에서 확인된 동작에만 근거한다.
- `web/WebClient.cs`의 주석 처리된 아이템 코드, `model/Objects/Player.cs`의 주석 처리된 `Clone()`은 컴파일 대상이 아니므로 다루지 않는다.
