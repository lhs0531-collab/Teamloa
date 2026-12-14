# LOA_s1 다중 클라이언트 허용 및 추가 접속 캐릭터 이웃 처리 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 구현 지시만 담는다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 1. 코드에서 확인된 사실

### 1.1 다중 접속 차단
- 설정: `Settings.OverlapLogin`. DEBUG 빌드 true, Release 빌드 false. `Settings.cs:108-113`
  ```csharp
  #if DEBUG
          public static bool OverlapLogin = true;            // 아이피 중복 접속 여부 ( False : 중복접속 방지, True : 중복접속허용)
  #else
          public static bool OverlapLogin = false;            // 아이피 중복 접속 여부 ( False : 중복접속 방지, True : 중복접속허용)

  #endif
  ```
- 적용 위치: `IOClient.TryLogin`. false이면 같은 IP로 접속 중인 캐릭터가 하나라도 있을 때 "5"를 반환하고, 호출자는 `AlreadyOnline` 패킷을 보낸다. `io/IOClient.cs:1619-1623`, `1313-1315`
  ```csharp
  if (!Settings.OverlapLogin)
  {
      if (PlayerHandler.getSingleton().Total.Where(xe => xe.Value.loggedIn && xe.Value.IP == connection.Socket.RemoteEndPoint.ToString().Split(':')[0]).ToList().Count > 0)
          return "5" + test + "," + test2;
  }
  ```
- 같은 캐릭터의 중복 로그인은 `handler.HasPlayer(test)` 가 별도로 막는다(`IOClient.cs:1612-1613`). `OverlapLogin`과 무관하다.
- `TryPass`(비밀번호 변경, 0x06)에는 IP 검사가 없다.
- `OverlapLogin`을 바꾸는 GM 명령은 없다.

### 1.2 이웃 상태의 효과
- 판정식(네 스탯 모두 동일): `IPNeighbor || BenNeighbor || (Settings.Neighbor && Level >= Settings.NeighborLevel && neighbor)`
- 효과: `GetStat(stat, bas=false)`에서 기본치(본인 스탯 + 턴 보너스 `b_*` + 직업 보너스)를 2로 나눈 뒤 장비 보너스를 더한다. `bas == true`로 호출하면 적용되지 않는다. `model/Objects/Player.cs:582-583, 607-608, 632-633, 651-652`
  ```csharp
  if (bas == false && (this.IPNeighbor || this.BenNeighbor || (Settings.Neighbor && Level >= Settings.NeighborLevel && neighbor == true)))
      temp = (uint)Math.Round((double)(temp / 2));
  ```
- `UpdateCharStats` 패킷은 `GetStat(x, true)` 네 개와 `GetStat(x)` 네 개를 모두 보낸다. `model/Packets.cs:524-531`
- 접속 시 안내: 판정식이 참이면 "이웃 나라 백성으로 접속 되었습니다." `io/IOClient.cs:207-208`

### 1.3 세 가지 플래그
| 플래그 | 위치 | 설정 경로 | 저장 |
|---|---|---|---|
| `Player.neighbor` (기본 true) | `Player.cs:184` | GM `#이웃 [아이디]` 토글 (`IOClientChat.cs:656-669`). 서버 전체 스위치 `Settings.Neighbor`(`#이웃`)와 `Settings.NeighborLevel`(`#이웃레벨`)이 함께 있어야 효과 | `worldsavePl.txt` 8번째 컬럼 |
| `Player.BenNeighbor` (기본 false) | `Player.cs:185` | GM `#이웃벤 [아이디]` 토글 (`IOClientChat.cs:672-683`) | 7번째 컬럼 |
| `Player.IPNeighbor` (기본 false) | `Player.cs:186` | `LoadPlayer`에서만 true로 설정(아래 1.4). false로 되돌리는 코드 없음. `Player.Clear()`도 건드리지 않음 | 저장 안 함 |

### 1.4 현재 IP 이웃 판정 — `io/IOClient.cs:124-146`
```csharp
player.LastAccessTime = DateTime.Now;
player.IP = connection.Socket.RemoteEndPoint.ToString().Split(':')[0];

if (Settings.IPNeighbor)
{
    var PlayerList = PlayerHandler.getSingleton().Total.Where(xe => xe.Key != player.Name && xe.Value.loggedIn && xe.Value.IP == player.IP).OrderByDescending(xe=>xe.Value.Level).ToList();
    if (PlayerList.Count > 1)
    {
        for (int i = 0; i < PlayerList.Count-1; i++)
        {
            PlayerList[i].Value.IPNeighbor = true;
        }
    }
}

// 아이피 중복 이웃
//if (Settings.IPNeighbor)
//{
//    if( PlayerHandler.getSingleton().Total.Where(xe => xe.Key != player.Name && xe.Value.loggedIn && xe.Value.IP == player.IP).Any())
//        player.IPNeighbor = true;
//    else
//        player.IPNeighbor = false;
//}
```
- `Settings.IPNeighbor`의 기본값은 false(`Settings.cs:119`)이고 바꾸는 GM 명령이 없다. 따라서 현재 이 블록은 실행되지 않는다.
- 실행된다고 가정해도, 목록에서 **접속하는 본인을 제외**하고(`xe.Key != player.Name`) 같은 IP 접속자가 **2명 이상**일 때 최저 레벨 1명을 뺀 나머지를 이웃으로 만든다. 접속하는 캐릭터 본인은 어떤 경우에도 표시되지 않는다.
- 주석 처리된 블록이 "같은 IP의 다른 접속자가 있으면 접속하는 본인을 이웃으로" 하는 코드다.
- 이 블록은 `HandleGo("마을")`(191행)보다 먼저 실행된다. `HandleGo` → `Player.Map` setter가 `Attrib`, `UpdateCharStats`, `SetLevelGold`를 보내므로(`Player.cs:1193-1195`) 플래그 변경이 같은 로그인 흐름에서 클라이언트에 반영된다.
- `LoadPlayer(false)`(마을 티켓 이동)도 이 블록을 다시 실행한다. 티켓 이동 시 재판정이 일어난다.

### 1.5 접속 종료 경로
- 로그아웃 0x01: `io/IOClient.cs:1281-1287`. `player.loggedIn = false; player = null;`
- 소켓 종료: `Connection.Disconnect`가 `Client.player.loggedIn = false`(`Connection.cs:210`), 이어서 `Server.OnDisconnecte`(`Server.cs:237-258`).
- 두 경로 모두 같은 IP의 남은 접속자를 다시 판정하지 않는다.

### 1.6 GM 명령 디스패치
- `IOClientChat.cs:120-175`의 `switch (str2[0])`에 `case "#이웃": GMNeighbor(str2); break;` 형태로 등록되어 있다. 새 명령은 같은 switch에 case를 추가한다.
- `#정보 [아이디]`는 `IP:{0}, 이웃:{1}`로 `IP`와 `neighbor`만 출력한다(`IOClientChat.cs:280`). `IPNeighbor`는 출력하지 않는다.

---

## 2. 작업

### N1. 다중 접속 허용 — `Settings.cs:108-113`
```csharp
// 변경: 빌드 구성과 무관하게 허용
public static bool OverlapLogin = true;            // 아이피 중복 접속 여부 ( False : 중복접속 방지, True : 중복접속허용)
```
- 운영 중 전환이 필요하면 N5의 GM 명령을 추가한다. 두 값 모두 static 필드라 서버 재시작 시 `Settings.cs`의 값으로 돌아간다.

### N2. IP 이웃 판정 활성화 — `Settings.cs:119`
```csharp
public static bool IPNeighbor = true;           // 중복 아이피 이웃 설정
```

### N3. 접속하는 캐릭터를 이웃으로 판정 — `io/IOClient.cs:127-146` 전체 교체
```csharp
// 같은 IP로 이미 접속 중인 캐릭터가 있으면 지금 접속하는 캐릭터를 이웃으로 둔다.
if (Settings.IPNeighbor)
{
    player.IPNeighbor = PlayerHandler.getSingleton().Total
        .Any(xe => xe.Key != player.Name && xe.Value.loggedIn && xe.Value.IP == player.IP);
}
else
{
    player.IPNeighbor = false;
}
```
- `player.IP`는 바로 위 125행에서 설정된다. 순서를 바꾸지 않는다.
- 기존 블록(다른 접속자들을 이웃으로 만드는 코드)과 주석 블록은 모두 삭제한다.
- GM 계정을 제외하려면 조건에 `!Settings.GMS.Contains(player.Name) &&`를 앞에 붙인다. 기존 코드에는 GM 예외가 없다. 적용 여부는 운영 결정.

### N4. 먼저 접속한 캐릭터가 나갈 때 남은 캐릭터 재판정 (운영 결정 사항)

N3만 적용하면: A 접속(일반) → B 접속(이웃) → A 종료 시 B는 **재접속 전까지 이웃 유지**, 재접속하면 N3가 다시 판정해 일반이 된다. 종료 즉시 되돌리려면 아래를 추가한다.

**4-1. `World`에 재판정 함수 추가** — `model/World/World.cs` (`RemoveDynamicObj` 근처)
```csharp
/// <summary>같은 IP의 접속자가 한 명만 남으면 그 캐릭터의 IP 이웃을 해제한다. leaving은 나가는 캐릭터(목록에서 제외).</summary>
public static void RefreshIPNeighbor(string ip, Player leaving)
{
    if (!Settings.IPNeighbor || string.IsNullOrEmpty(ip)) return;

    var remain = PlayerHandler.getSingleton().Total.Values
        .Where(xe => xe != leaving && xe.loggedIn && xe.IP == ip)
        .ToList();

    if (remain.Count == 1 && remain[0].IPNeighbor)
    {
        var p = remain[0];
        p.IPNeighbor = false;
        if (p.client != null)
        {
            p.client.SendPacket(new UpdateCharStats(p).Compile());
            p.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "이웃 나라 백성 상태가 해제되었습니다.").Compile());
        }
    }
}
```

**4-2. 호출 추가**
- 로그아웃 0x01 (`IOClient.cs:1281`) 첫 줄:
  ```csharp
  World.RefreshIPNeighbor(player.IP, player);
  ```
- `Server.OnDisconnecte` (`Server.cs:243`)의 `if (e.Connection.Client != null && e.Connection.Client.player != null)` 블록 안 첫 줄:
  ```csharp
  World.RefreshIPNeighbor(e.Connection.Client.player.IP, e.Connection.Client.player);
  ```
- `remain` 계산이 `leaving`을 참조로 제외하므로 `loggedIn`이 이미 false인지 여부와 무관하게 동작한다.

### N5. (선택) 운영 중 전환용 GM 명령 — `io/IOClientChat.cs`
switch(120-175)에 case 두 개 추가:
```csharp
case "#다중접속":
    GMOverlapLogin();       break;
case "#아이피이웃":
    GMIPNeighbor();         break;
```
메서드 추가(`GMNeighbor` 아래):
```csharp
private void GMOverlapLogin()
{
    Settings.OverlapLogin = !Settings.OverlapLogin;
    SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("아이피 중복 접속 허용:{0}", Settings.OverlapLogin)).Compile());
}
private void GMIPNeighbor()
{
    Settings.IPNeighbor = !Settings.IPNeighbor;
    SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("아이피 중복 이웃 설정:{0}", Settings.IPNeighbor)).Compile());
}
```
- `#정보` 출력(`IOClientChat.cs:280`)에 `IPNeighbor`를 추가하면 운영 확인이 쉬워진다:
  ```csharp
  str = string.Format("IP:{0}, 이웃:{1}, IP이웃:{2}, 이웃벤:{3}", User.IP, User.neighbor, User.IPNeighbor, User.BenNeighbor);
  ```

---

## 3. 검증

같은 PC에서 클라이언트 두 개로 서로 다른 캐릭터 A, B를 사용한다.

| 절차 | 기대 결과 |
|---|---|
| Release 빌드로 A 접속 후 B 접속 | B 접속 성공 (`AlreadyOnline` 아님). N1 확인 |
| A 접속 | "이웃 나라 백성" 메시지 없음. 스탯창의 기본치와 적용치가 같음 |
| B 접속 | "이웃 나라 백성으로 접속 되었습니다." 표시. `UpdateCharStats`의 적용치(힘·지력·숙련·체력)가 기본치의 절반 + 장비 보너스 |
| GM `#정보 B` (N5 적용 시) | `IP이웃:True` |
| B가 마을 티켓 사용 | 재판정 후에도 이웃 유지(A가 접속 중이므로) |
| A 로그아웃 (N4 적용 시) | B에게 "해제되었습니다." 메시지, 스탯 복원 |
| A 로그아웃 (N4 미적용 시) | B는 재접속 전까지 이웃 유지. 재접속하면 일반 |
| A 클라이언트 강제 종료 (N4 적용 시) | 로그아웃과 동일하게 B 해제 |
| B가 먼저 종료 후 A가 남음 | A는 원래 일반이므로 변화 없음 |
| 세 번째 캐릭터 C 접속 | C 이웃. A 종료 시 B, C 둘이 남으므로 해제되지 않음(N4의 `remain.Count == 1` 조건) |

콘솔 확인: 접속·종료 시 `Unknown process exception`이 없어야 한다.

---

## 4. 범위 외 사항
- `Settings.Neighbor`/`NeighborLevel`(레벨 기반 서버 전체 이웃)과 `BenNeighbor`(GM 지정)는 수정하지 않는다. 판정식에서 `IPNeighbor`와 OR로 결합되어 있으므로 함께 켜도 충돌하지 않는다.
- IP가 같은 서로 다른 사용자(공유기 등)를 구분하는 기능은 서버에 없다. 이 계획도 IP 기준 그대로 둔다.
