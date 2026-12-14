# LOA_s1 사운드 ON 후 마을 변경 시 사운드 상태가 어긋나는 버그 수정 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 수정 지시만 담는다. 클라이언트 실행 파일의 동작은 확인 대상이 아니다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 1. 증상

사운드를 ON으로 켠 상태에서 마을 티켓으로 마을을 바꾸면 효과음이 나지 않고, 이후 ON/OFF 버튼의 표시와 실제 동작이 반대로 고정된다.

## 2. 코드에서 확인된 사실

### 2.1 서버가 보관하는 사운드 상태
- `Player.SoundFlag` (bool, 기본값 false). `model/Objects/Player.cs:160`
- 효과음 패킷은 `World.SendToSoundRange`가 보내며, 수신자 조건에 `player.SoundFlag`가 포함된다. `model/World/World.cs:813-835`
  ```csharp
  if (p.Map != null && p.Map == player.Map && player.SoundFlag)
  ```
- 배경음악 패킷 `PlayMusic`은 `Player.Map` setter에서 `SoundFlag`와 무관하게 전송된다. `Player.cs:1063`

### 2.2 ON/OFF 패킷 처리
`io/IOClient.cs:901-908`
```csharp
#region 사운드ON OFF
case 0x44:
    player.SoundFlag = !player.SoundFlag;
    break;
case 0x43:
    player.SoundFlag = !player.SoundFlag;
    break;
#endregion
```
- 0x43과 0x44 모두 토글이다. 서버는 어느 쪽이 ON인지 구분하지 않는다. 클라이언트와 서버의 상태가 한 번 어긋나면 이후 모든 조작이 반대로 동작한다.

### 2.3 상태를 초기화하는 코드
- `Player.Clear()` 가 `SoundFlag = false`로 만든다. `Player.cs:2337-2350`
  ```csharp
  public void Clear()
  {
      Move.Clear();
      InstancedObjects.Clear();
      InstancedRangeObjects.Clear();
      m_Buffs.Clear();
      CombackLoc = null;
      CombackMap = string.Empty;
      GuildJoinFlag = false;
      WhispBlock = false;
      SoundFlag = false;
      PK = false;
      ChatBlack = false;
  }
  ```
- `IOClient.LoadPlayer(bool first = true)`가 `player.Clear()`를 호출한다. `io/IOClient.cs:119-149`
  ```csharp
  public void LoadPlayer(bool first = true)
  {
      if (player == null || (first && Loaded) )
          return;
      Loaded = true;
      ...
      //초기화
      player.Clear();
  ```
- 로그아웃 핸들러(0x01)도 `player.SoundFlag = false`로 만든다. `IOClient.cs:1284`

### 2.4 마을 변경 경로
- 마을 티켓 세 종류의 `Use()`가 채널을 바꾼 뒤 `player.client.LoadPlayer(false)`를 호출한다.
  - `script/item/misc/Village0Ticket.cs:26-51`
  - `script/item/misc/Village1Ticket.cs` (동일 구조)
  - `script/item/misc/티켓.cs:25-51` (랜덤 마을)
  ```csharp
  player.m_Channel = Channel;
  player.client.LoadPlayer(false);
  ```
- `LoadPlayer(false)`는 `first == false`이므로 `Loaded` 검사를 통과해 `Clear()`까지 실행된다.
- GM 명령 `#출두`/`#소환` (`io/IOClientChat.cs:524-569`)은 채널과 맵만 바꾸고 `LoadPlayer`를 호출하지 않는다. 이 경로에서는 증상이 나지 않는다.

### 2.5 증상 발생 순서
1. 플레이어가 ON을 누름. 0x43 또는 0x44 수신. `SoundFlag = true`.
2. 마을 티켓 사용. `LoadPlayer(false)` → `Clear()` → `SoundFlag = false`. 클라이언트에는 아무 패킷도 가지 않으므로 클라이언트 버튼은 ON 표시 유지.
3. `SendToSoundRange`가 이 플레이어를 건너뛰어 효과음이 나지 않음.
4. 플레이어가 OFF를 누름. 토글되어 `SoundFlag = true`. 클라이언트는 OFF 표시, 서버는 ON. 이후 계속 반대.

---

## 3. 수정

### T1. 마을 이동 시 사운드 상태 보존 — `io/IOClient.cs:148-149`

**현재 코드**
```csharp
//초기화
player.Clear();
```

**변경 코드**
```csharp
//초기화
bool soundFlag = player.SoundFlag;
player.Clear();
if (!first)
    player.SoundFlag = soundFlag;     // 마을 티켓 이동(LoadPlayer(false))은 재접속이 아니므로 클라이언트 토글 상태를 유지한다
```
- `first == true`(로그인)일 때는 기존과 같이 false로 시작한다. 로그아웃 핸들러가 false로 만드는 것과 일치한다.

### T2. ON/OFF를 토글이 아니라 고정 대입으로 변경 — `io/IOClient.cs:901-908`

전제: 0x43과 0x44 중 어느 쪽이 ON인지 서버 소스로는 알 수 없다. 아래 2-1 절차로 확정한 뒤 적용한다.

**2-1. 확정 절차**
- `IOClient.Parse` (`io/IOClient.cs:67-68`)는 수신한 모든 패킷을 콘솔에 출력한다.
  ```csharp
  Console.WriteLine(string.Format("RecvData : {0} - {1}", packet.Length, packet.ToFormatedHexString()));
  ```
- 서버를 콘솔이 보이는 상태로 실행하고, 클라이언트에서 사운드 버튼을 OFF→ON, ON→OFF 순으로 누른다. 콘솔에 `RecvData : 2 - 43-...` 또는 `44-...`가 각 조작마다 한 줄씩 찍힌다. 첫 조작(ON)에 찍힌 opcode가 ON이다.
- 참고: `NSA` 모듈(`model/Modules/NSA.cs`, 실행 폴더 `taplist.txt`로 기동 시 감청 대상 지정)은 `PacketOP.PacketOPCodesIn` 표에 있는 opcode만 기록한다(`NSA.cs:57`). 0x43, 0x44는 표에 없으므로(`model/PacketOP.cs:47-78`) 이 모듈로는 기록되지 않는다. 채팅 명령 `@tap`은 처리 케이스가 없어 동작하지 않는다. 콘솔 출력을 사용한다.

**2-2. 변경 코드** (0x43이 ON으로 확정된 경우. 반대로 확정되면 true/false를 바꾼다)
```csharp
#region 사운드ON OFF
case 0x43:
    player.SoundFlag = true;
    break;
case 0x44:
    player.SoundFlag = false;
    break;
#endregion
```
- 고정 대입으로 바꾸면 서버 쪽에서 어떤 초기화가 일어나도 다음 버튼 조작에서 상태가 맞춰진다. T1과 함께 적용한다.

### T3. (선택) `Player.Clear()`에서 `SoundFlag = false` 제거

- T1을 적용하면 필요 없다. 제거할 경우 로그인 시 상태는 로그아웃 핸들러(`IOClient.cs:1284`)와 접속 종료 경로에 의존하게 되는데, 접속 종료 경로(`Server.OnDisconnecte`, `Server.cs:237-258`)는 `SoundFlag`를 건드리지 않는다. 따라서 T3를 적용하면 비정상 종료 후 재접속 시 이전 세션의 값이 남는다. **T1만 적용하고 T3는 적용하지 않는 것을 기본으로 한다.**

---

## 4. 검증

| 절차 | 기대 결과 |
|---|---|
| 사운드 ON → 공격 → 마을 티켓 사용 → 공격 | 마을 변경 전후 모두 효과음 재생 |
| 위 상태에서 OFF → 공격 | 효과음 없음 |
| 다시 ON → 공격 | 효과음 재생 |
| 사운드 ON → 로그아웃 → 로그인 | 기존과 동일하게 서버 상태 false로 시작 (변경 없음) |
| T2 적용 후: ON 버튼을 연속 두 번 누른 뒤 공격 | 효과음 재생 (토글이었다면 꺼졌을 상황) |

콘솔에서 확인: 각 버튼 조작마다 `RecvData : 2 - 43-…` 또는 `44-…` 한 줄이 찍히는지, 티켓 사용 시 `RecvData`에 사운드 opcode가 찍히지 않는지(클라이언트가 상태를 다시 보내지 않음을 확인).

---

## 5. 관련 사실 (수정 범위 밖)

- `LoadPlayer(false)`는 `Clear()` 외에도 버프(`m_Buffs`) 전부 제거, 마법 슬롯 재전송, 아이템 전부 재전송, `HandleGo("마을")`을 수행한다. 마을 티켓 사용 시 버프가 사라지는 것은 이 코드에 의한 동작이다. 본 계획의 수정 대상은 아니다.
