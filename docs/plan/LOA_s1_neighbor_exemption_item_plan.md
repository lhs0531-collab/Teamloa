# LOA_s1 레벨 30 이웃마을 전환 + 이웃 면제 아이템(30일) 구현 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 구현 지시만 담는다.
- 파일 인코딩: UTF-8 with BOM 유지.
- 관련 문서: `LOA_s1_multi_client_neighbor_plan.md` (IP 이웃). 이 문서의 X2에서 판정식을 한 곳으로 모으므로, 두 문서를 함께 적용할 때는 X2를 먼저 적용하고 IP 이웃 문서의 판정식 참조를 `IsNeighbor`로 맞춘다.

---

## 0. 확정된 요구사항

| 항목 | 결정 |
|---|---|
| 전환 시점 | 레벨 30 도달 **즉시**. 재접속을 기다리지 않는다 |
| 면제 수단 | NPC에서 구매하는 소모 아이템. 사용 시 30일간 이웃 판정에서 제외 |
| 재사용 | 만료 1시간 전부터 가능. 그 이전에는 사용 거부(아이템 소모 없음). 재사용 시 기존 만료 시각에 30일을 더한다 |
| 알림 | 만료 1시간 전부터 5분마다 "아이템을 사용하세요" 메시지. 만료 순간과 레벨 30 전환 순간에 "이웃 나라 백성으로 전환" 메시지 |
| 저장 | 만료 시각은 서버 재시작 후에도 유지 (플레이어 저장 파일에 컬럼 추가) |

---

## 1. 코드에서 확인된 사실

### 1.1 이웃 판정과 효과
- 판정식: `IPNeighbor || BenNeighbor || (Settings.Neighbor && Level >= Settings.NeighborLevel && neighbor)`
- 같은 식이 다섯 곳에 복사되어 있다.
  - `GetStat` 힘/지력/숙련/체력: `model/Objects/Player.cs:582, 607, 632, 651`
  - 접속 메시지: `io/IOClient.cs:207`
- 효과: `GetStat(stat, bas=false)`에서 기본치(본인 스탯 + 턴 보너스 + 직업 보너스)를 2로 나눈 뒤 장비 보너스를 더한다. `bas == true`면 적용하지 않는다. `Player.cs:582-589`
- `GetStat`은 호출 시점마다 계산한다. 레벨이 30이 되면 다음 호출부터 바로 절반이다. 별도 플래그가 없다.
- 레벨업은 `Player.XP` setter에서 일어나며 직후 `SetLevelGold`와 `UpdateCharStats`를 보낸다(`Player.cs:1720-1763`). 따라서 레벨 30 도달 시 클라이언트 스탯창도 같은 흐름에서 절반으로 갱신된다.
- `UpdateCharStats`는 `GetStat(x, true)`(기본치) 4개와 `GetStat(x)`(적용치) 4개를 함께 보낸다. `model/Packets.cs:524-531`

### 1.2 설정과 GM 명령
| 항목 | 값/위치 |
|---|---|
| `Settings.Neighbor` | 기본 **false**. `Settings.cs:118`. GM `#이웃`(인자 없음)으로 토글, 켤 때 전체 공지(`IOClientChat.cs:647-655`) |
| `Settings.NeighborLevel` | 기본 30. `Settings.cs:117`. GM `#이웃레벨 [레벨]`(`IOClientChat.cs:684-696`) |
| `Player.neighbor` | 기본 true. `Player.cs:184`. GM `#이웃 [아이디]`로 토글(`IOClientChat.cs:656-669`). 저장 컬럼 8번째 |
| `Player.BenNeighbor` | GM `#이웃벤 [아이디]`. 저장 컬럼 7번째 |
| `Player.IPNeighbor` | 저장 안 함 (별도 문서) |
- `Settings.*`는 static 필드이며 재시작 시 소스의 기본값으로 돌아간다.

### 1.3 플레이어 저장/로드 포맷
- 저장: `BinaryIO.SavePlayers` (`BinarySave.cs:120-127`). `string.Format("{0},...,{38}", ...)` 39개 컬럼. 마지막 컬럼 `play.Ben`.
- 같은 포맷 문자열이 `SavePlayer`(156-172), `UpdatePlayer`(174-200)에도 있다. 두 메서드의 호출처는 없다(grep: `IOClient.cs:1334`의 주석만).
- 로드: `Player.Load(string[] line)` (`Player.cs:2041-2137`). `line.Count() == 38`이면 구 포맷 분기, 아니면 신 포맷 분기(39컬럼, `line[38] = Ben`).
- 날짜 컬럼 `CreateTime`, `LastAccessTime`은 `DateTime`의 기본 `ToString()`으로 저장되고 `DateTime.TryParse`로 읽는다(`Player.cs:2132-2133`). 구분자는 쉼표이며 날짜 문자열에 쉼표가 없는 문화권 설정에 의존한다.
- 저장 주기: `Settings.SaveTime = 30분` 마다 `World.SaveAll()` (`WorldTimer.cs:128-133`), GM `#저장`, 서버 종료 시.

### 1.4 소모 아이템 패턴
- `StrStatPotion.Use(Player)`: `Delete(player)` → 효과 → `UpdateCharStats` 전송. `script/item/potions/StatPotion.cs:26-34`
- `Item.Use`는 두 핸들러에서 호출된다. 0x00(사용, `IOClient.cs:930-939`)과 0x1E(장착 시도 시 장비가 아니면 `Use`, `IOClient.cs:969-981`).
- 티켓류 아이템은 스프라이트 ID 26을 쓴다(`티켓.cs:15`, `Village0Ticket.cs:16`).
- `Settings.NoSaveItem`(`Settings.cs:209-215`)에 들어간 타입은 저장되지 않는다. 현재 속성 포션 4종만 들어 있다.

### 1.5 NPC 판매
- `Loen`(시약상, 맵 `시약상`)의 `RefreshItem`은 `TotalList` **전체**를 항상 판매 목록에 넣고, `ItemList1`에서 1개, `ItemList2`에서 2개를 무작위로 추가한다(`Loen.cs:50-56`). `TotalList`에 넣으면 항상 판매된다.
- `Boy`(소년)의 `RefreshItem`은 `TotalList`에서 13개, 티켓 목록에서 2개를 **무작위**로 뽑는다(`Boy.cs:35-40`). 여기 넣으면 때에 따라 안 보인다.
- `Loen.Buy(player, buyslot)` (`Loen.cs:241-253`): `GetFreeSlot() != -1 && Gold >= BuyPrice`이면 `Activator.CreateInstance(type).Inventory(player)` 후 `Gold -= BuyPrice`.
- 상점 패킷 `GUMP.ItemIDArray`는 `byte[32]`(아이템 ID 2바이트씩)이므로 목록 최대 16개(`BaseNPC.cs:381-396`). Loen의 현재 목록은 4 + 1 + 2 = 7개.

### 1.6 주기 처리
- `WorldTimer.run`은 1초마다 실행되고 `Tick`(ulong, 초)을 증가시킨다(`WorldTimer.cs:26-39`).
- `PlayerTick`은 채널별 접속 중 플레이어를 순회하며 `Tick % N`으로 주기를 정한다. 평민 전직 안내가 `(Tick % 2400) == 0`으로 들어 있다(`WorldTimer.cs:159-171`). 알림 색상은 `UpdateChatBox(0x21, 0x67, 1, 문자열)`.
- `Server.tickcount`는 기동 후 경과 `Stopwatch`이다. 30일 만료에는 쓸 수 없고 `DateTime`을 저장해야 한다.

### 1.7 접속 시 메시지
- `LoadPlayer` (`IOClient.cs:207-208`):
  ```csharp
  if ( player.IPNeighbor || player.BenNeighbor || (Settings.Neighbor && player.Level >= Settings.NeighborLevel && player.neighbor) )
      SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("이웃 나라 백성으로 접속 되었습니다.")).Compile());
  ```

---

## 2. 작업

### X1. 설정 — `Settings.cs`
`Settings.cs:116-119` 이웃 설정 블록을 아래로 교체한다.
```csharp
//이웃관련 설정
public static int NeighborLevel = 30;                        // 이웃마을 레벨 설정
public static bool Neighbor = true;                          // 이웃마을 설정 (기존 false)
public static bool IPNeighbor = false;                       // 중복 아이피 이웃 설정 (별도 계획서)

public static int NeighborExemptDays = 30;                   // 면제 아이템 1회 사용 시 연장 일수
public static long NeighborExemptReuseWindow = 1 * Hour;     // 만료 전 재사용 허용 구간 (ms)
public static int NeighborExemptNoticeInterval = 5 * Minute / Second;   // 만료 임박 알림 주기 (초, Tick 단위)
```

### X2. 판정식 통합 — `model/Objects/Player.cs`

**2-1. 필드와 속성 추가** (`public bool BenNeighbor = false;` 아래, 185행 부근)
```csharp
/// <summary>이웃 면제 만료 시각. MinValue면 면제 없음. 저장 컬럼 40번째(Ticks).</summary>
public DateTime NeighborExemptUntil = DateTime.MinValue;

/// <summary>PlayerTick이 전환 순간을 감지하기 위한 직전 상태. null이면 미초기화.</summary>
public bool? NeighborStateCache = null;

public bool IsNeighborExempt
{
    get { return NeighborExemptUntil > DateTime.Now; }
}

/// <summary>면제 남은 시간. 면제가 아니면 TimeSpan.Zero.</summary>
public TimeSpan NeighborExemptRemain
{
    get
    {
        var r = NeighborExemptUntil - DateTime.Now;
        return r > TimeSpan.Zero ? r : TimeSpan.Zero;
    }
}

/// <summary>
/// 이웃 판정. 기존 다섯 곳에 복사되어 있던 식을 한 곳으로 모은 것.
/// IP 이웃·GM 벤은 면제 아이템과 무관하게 적용된다.
/// </summary>
public bool IsNeighbor
{
    get
    {
        if (IPNeighbor || BenNeighbor)
            return true;
        if (!Settings.Neighbor || !neighbor)
            return false;
        if (Level < Settings.NeighborLevel)
            return false;
        return !IsNeighborExempt;
    }
}
```

**2-2. `GetStat` 네 곳 교체** (`Player.cs:582, 607, 632, 651`)
```csharp
// 현재 (네 곳 동일)
if (bas == false && (this.IPNeighbor || this.BenNeighbor || (Settings.Neighbor && Level >= Settings.NeighborLevel && neighbor == true)))
    temp = (uint)Math.Round((double)(temp / 2));

// 변경
if (bas == false && IsNeighbor)
    temp = (uint)Math.Round((double)(temp / 2));
```

### X3. 저장/로드 컬럼 추가

**3-1. `BinarySave.cs` 세 메서드의 포맷 문자열** (`SavePlayers` 121-126, `SavePlayer` 163-168, `UpdatePlayer` 189-194)
- 포맷 문자열 끝 `{38}` 뒤에 `,{39}` 를 추가한다.
- 인자 목록 끝 `play.Ben` 뒤에 `, play.NeighborExemptUntil.Ticks` 를 추가한다.
- 날짜가 아니라 `Ticks`(long)로 저장하는 이유: 기존 날짜 컬럼처럼 문화권 `ToString()`에 의존하지 않기 위함(1.3절).

**3-2. `Player.Load` 신 포맷 분기 끝** (`Player.cs:2135` `Ben = Convert.ToBoolean(line[38]);` 아래)
```csharp
if (line.Length >= 40)
{
    long ticks;
    if (long.TryParse(line[39], out ticks) && ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks)
        NeighborExemptUntil = new DateTime(ticks);
}
```
- 39컬럼 파일(기존 저장본)은 그대로 로드되고 `NeighborExemptUntil`은 `MinValue`(면제 없음)가 된다.
- 구 포맷 분기(38컬럼)는 수정하지 않는다.

### X4. 면제 아이템 클래스 — 신규 파일 `script/item/misc/NeighborExemptTicket.cs`
```csharp
using LKCamelot.model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.item
{
    public class NeighborExemptTicket : Item
    {
        public override string Name { get { return "백성 증서"; } }          // 이름은 운영 결정. 상점 목록·툴팁에 그대로 표시됨
        public override ulong BuyPrice { get { return 100000; } }            // 가격은 운영 결정
        public override string DescText { get { return string.Format("사용 시 {0}일간 이웃 나라 백성 적용을 면제합니다. 만료 1시간 전부터 재사용할 수 있습니다.", Settings.NeighborExemptDays); } }

        public NeighborExemptTicket() : base(26)        // 티켓류와 같은 스프라이트
        {
        }

        public NeighborExemptTicket(Serial serial)
            : base(serial)
        {
            m_ItemID = 26;
        }

        public override void Use(Player player)
        {
            var remain = player.NeighborExemptRemain;

            // 만료 1시간 전까지는 사용 불가. 아이템은 소모하지 않는다.
            if (remain.TotalMilliseconds > Settings.NeighborExemptReuseWindow)
            {
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1,
                    string.Format("아직 사용할 수 없습니다. 남은 기간 {0}일 {1}시간 {2}분. 만료 1시간 전부터 사용할 수 있습니다.",
                        (int)remain.TotalDays, remain.Hours, remain.Minutes)).Compile());
                return;
            }

            // 기존 만료 시각이 남아 있으면 거기에 더한다(남은 시간 손실 없음). 만료됐으면 지금부터.
            DateTime baseTime = player.NeighborExemptUntil > DateTime.Now ? player.NeighborExemptUntil : DateTime.Now;
            player.NeighborExemptUntil = baseTime.AddDays(Settings.NeighborExemptDays);

            this.Delete(player);

            player.client.SendPacket(new UpdateCharStats(player).Compile());
            player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1,
                string.Format("이웃 나라 백성 적용이 {0}까지 면제됩니다.", player.NeighborExemptUntil.ToString("yyyy-MM-dd HH:mm"))).Compile());

            io.IOClient.WriteBug(string.Format("{0} [NeighborExempt] {1} until={2}",
                DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]"), player.Name, player.NeighborExemptUntil.ToString("yyyy-MM-dd HH:mm:ss")));
        }
    }
}
```
- `LKCamelot.csproj`에 `<Compile Include="script\item\misc\NeighborExemptTicket.cs" />` 를 추가한다(프로젝트가 구형 csproj라 파일을 명시해야 한다. 같은 폴더의 `티켓.cs` 항목 옆에 둔다).
- `Settings.NoSaveItem`에 넣지 않는다(미사용 아이템이 저장되어야 함).
- `Item.Use`는 레벨 30 미만 플레이어도 호출할 수 있다. 미리 사용해 두는 것을 막을 이유가 없으므로 레벨 검사는 하지 않는다. 막으려면 `Use` 첫 줄에 `if (player.Level < Settings.NeighborLevel) { 메시지; return; }` 를 추가한다(운영 결정).

### X5. 판매 등록 — `script/npc/npcs/Loen.cs:60-69`
```csharp
List<script.item.Item> TotalList = new List<script.item.Item>()
    {
        new script.item.LifeDrug(1),
        new script.item.MagicDrug(1),
        new script.item.FullLifeDrug(1),
        new script.item.FullMagicDrug(1),
        new script.item.NeighborExemptTicket(1),     // 추가
    };
```
- Loen은 `TotalList` 전체를 항상 판다(1.5절). 목록은 8개가 되어 16개 상한 안이다.
- `Loen.Buy`가 그대로 처리한다. 수정 없음.

### X6. 전환 감지와 임박 알림 — `Timer/WorldTimer.cs PlayerTick`
`#region 평민알림` 바로 위(`foreach (var playe in loginplayer)` 안 첫 부분)에 추가한다.
```csharp
#region 이웃 전환/면제 알림
// (1) 이웃 상태가 바뀐 순간: 레벨 30 도달, 면제 만료, 면제 아이템 사용, GM 토글 모두 여기서 감지된다.
bool nowNeighbor = playe.IsNeighbor;
if (playe.NeighborStateCache.HasValue && playe.NeighborStateCache.Value != nowNeighbor)
{
    playe.client.SendPacket(new UpdateCharStats(playe).Compile());
    if (nowNeighbor)
    {
        playe.client.SendPacket(new UpdateChatBox(0x21, 0x67, 1, "이웃 나라 백성으로 전환되었습니다. 능력치가 절반으로 적용됩니다.").Compile());
        if (playe.Level >= Settings.NeighborLevel && !playe.IPNeighbor && !playe.BenNeighbor)
            playe.client.SendPacket(new UpdateChatBox(0x21, 0x67, 1, "시약상(로엔)에서 증서를 구매해 사용하면 면제됩니다.").Compile());
    }
    else
        playe.client.SendPacket(new UpdateChatBox(0x21, 0x67, 1, "이웃 나라 백성 적용이 해제되었습니다.").Compile());
}
playe.NeighborStateCache = nowNeighbor;

// (2) 면제 만료 임박: 1시간 이내면 주기적으로 안내
if (playe.IsNeighborExempt
    && (Tick % (ulong)Settings.NeighborExemptNoticeInterval) == 0
    && playe.Level >= Settings.NeighborLevel)
{
    var remain = playe.NeighborExemptRemain;
    if (remain.TotalMilliseconds <= Settings.NeighborExemptReuseWindow)
    {
        playe.client.SendPacket(new UpdateChatBox(0x21, 0x67, 1,
            string.Format("이웃 면제가 {0}분 후 만료됩니다. 증서를 사용해 연장하세요.", (int)Math.Ceiling(remain.TotalMinutes))).Compile());
    }
}
#endregion
```
- 레벨 30 도달은 `XP` setter가 `UpdateCharStats`를 이미 보내므로(1.1절) 스탯은 즉시 반영되고, 메시지는 다음 틱(1초 이내)에 (1)에서 나간다.
- `NeighborStateCache`는 X7에서 접속 시 초기화한다. 초기화 전(null)에는 메시지를 보내지 않으므로 접속 메시지와 중복되지 않는다.

### X7. 접속 메시지 — `io/IOClient.cs:207-208` 교체
```csharp
player.NeighborStateCache = player.IsNeighbor;
if (player.IsNeighbor)
    SendPacket(new UpdateChatBox(0x00, 0xff, 1, "이웃 나라 백성으로 접속 되었습니다.").Compile());
else if (player.IsNeighborExempt && player.Level >= Settings.NeighborLevel)
    SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("이웃 면제 적용 중입니다. 만료: {0}", player.NeighborExemptUntil.ToString("yyyy-MM-dd HH:mm"))).Compile());
```
- `LoadPlayer(false)`(마을 티켓 이동)에서도 실행된다. 캐시만 다시 맞추고 메시지가 한 번 더 나가는 것은 기존 동작과 같다.

### X8. (선택) GM 명령 — `io/IOClientChat.cs`
switch(120-175)에 추가:
```csharp
case "#이웃면제":
    GMNeighborExempt(str2);  break;
```
메서드(`GMNeighborLevel` 아래):
```csharp
// #이웃면제 [아이디] [일수]   일수 0이면 면제 해제
private void GMNeighborExempt(string[] str2)
{
    if (str2.Count() != 3 || !System.Text.RegularExpressions.Regex.IsMatch(str2[2], @"^[0-9]+$"))
    {
        SendPacket(new UpdateChatBox(0x00, 0xff, 1, "#이웃면제 [아이디] [일수]").Compile());
        return;
    }
    var play = Server.playerHandler.GetPlayer(str2[1]);
    if (play == null) return;

    int days = Convert.ToInt32(str2[2]);
    play.NeighborExemptUntil = days == 0 ? DateTime.MinValue : DateTime.Now.AddDays(days);
    if (play.loggedIn && play.client != null)
        play.client.SendPacket(new UpdateCharStats(play).Compile());
    SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 이웃면제 만료: {1}", play.Name,
        days == 0 ? "없음" : play.NeighborExemptUntil.ToString("yyyy-MM-dd HH:mm"))).Compile());
}
```
`#정보` 출력(`IOClientChat.cs:280`)에 남은 기간 추가:
```csharp
str = string.Format("IP:{0}, 이웃:{1}, 이웃판정:{2}, 면제만료:{3}", User.IP, User.neighbor, User.IsNeighbor,
    User.IsNeighborExempt ? User.NeighborExemptUntil.ToString("yyyy-MM-dd HH:mm") : "없음");
```

---

## 3. 작업 순서
1. X1 → X2 → X3 (빌드 확인. 이 시점에 레벨 30 즉시 전환이 켜진다)
2. X4 → X5 (빌드 확인. 아이템 구매·사용 가능)
3. X6 → X7 (알림)
4. X8 (선택)

---

## 4. 검증

테스트용으로 `Settings.NeighborExemptDays`를 작게(예: 0일 + `NeighborExemptReuseWindow`를 3분) 바꾸어 검증한 뒤 운영값으로 되돌린다. 또는 X8의 `#이웃면제`로 만료 시각을 직접 조정한다.

| 절차 | 기대 결과 |
|---|---|
| 레벨 29 캐릭터로 접속 | 접속 메시지 없음. 스탯창 기본치 == 적용치 - 장비 |
| 레벨 30 달성 (`#경험치배율` 또는 사냥) | 레벨업 직후 스탯 절반. 1초 이내 "이웃 나라 백성으로 전환되었습니다." + 구매 안내 |
| 로엔 상점 열기 | 목록에 증서 표시, 구매 시 골드 차감 |
| 증서 사용 (면제 없음 상태) | 아이템 삭제, 스탯 복원, "면제됩니다" 메시지, `bugs.txt`에 `[NeighborExempt]` 1줄 |
| 면제 중(남은 시간 > 1시간) 증서 재사용 | "아직 사용할 수 없습니다" 메시지, 아이템 유지, 만료 시각 변화 없음 |
| 남은 시간 ≤ 1시간에 재사용 | 아이템 삭제, 만료 시각 = 기존 만료 + 30일 |
| 남은 시간 ≤ 1시간 대기 | 5분마다 "N분 후 만료" 메시지 |
| 만료 통과 | "전환되었습니다" 메시지 + 스탯 절반 (1초 이내) |
| 면제 중 로그아웃 → 서버 `#저장` → 재시작 → 접속 | "이웃 면제 적용 중입니다. 만료: …" 메시지, 면제 유지. `worldsavePl.txt` 해당 행이 40컬럼 |
| 기존 39컬럼 저장 파일로 기동 | 전원 면제 없음으로 로드, 오류 없음 |
| GM `#이웃` 로 서버 설정 OFF | 1초 이내 전원 "해제되었습니다" 메시지 (X6 (1)) |
| `#이웃벤 [아이디]` 적용된 캐릭터가 증서 사용 | 면제 시각은 갱신되지만 `IsNeighbor`는 true 유지 (벤 우선). 메시지는 "면제됩니다"가 나가므로 벤 상태 안내가 필요하면 `Use`에 `if (player.BenNeighbor) 메시지` 추가 |

---

## 5. 범위 외 사항
- `Player.neighbor`(GM 개별 토글), `BenNeighbor`, `IPNeighbor`의 동작은 바꾸지 않는다. 면제 아이템은 **레벨 조건으로 생기는 이웃**만 해제한다.
- 아이템 이름과 가격은 자리값이다. 운영에서 정한다.
- 저장 컬럼 추가로 `worldsavePl.txt` 포맷이 40컬럼이 된다. 외부 도구가 이 파일을 읽는다면 함께 수정해야 한다(저장소 내 `web/WebClient.cs`는 전부 주석 처리되어 영향 없음).
