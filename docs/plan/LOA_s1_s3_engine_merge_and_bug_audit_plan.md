# LOA_s1 베이스에 LOA_s3 패치 적용 계획 (엔진 쪽) + s1·s3 공통 버그 점검

- 대상: `D:\이현상\C#\teamloa\LOA_s1` (베이스), `D:\이현상\C#\teamloa\LOA_s3` (패치 출처)
- 작성 기준: 2026-11-23 시점의 소스. 라인 번호는 별도 표기가 없으면 LOA_s1 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 전제: `script\` 폴더는 s3 것을 통째로 복사한다. 이 문서는 그 복사와 **함께 맞춰야 하는 엔진(script 밖) 변경**과, 복사만으로는 깨지는 지점을 다룬다.
- 파일 인코딩: UTF-8 with BOM 유지.
- 확인 방법: 두 폴더의 모든 `.cs`/프로젝트 파일을 해시로 비교한 뒤 차이를 줄 단위로 읽었다. 6장의 버그는 코드를 읽어 확인한 것이며 **실행·재현은 하지 않았다.** 확인하지 못한 부분은 각 항목과 8장에 적었다.

---

## 0. 요약

1. s1과 s3의 엔진 차이는 매우 작다. 실제 코드 변경은 `io/IOClient.cs`(3곳), `Settings.cs`, `BinarySave.cs`(숫자 2개), `LKCamelot.csproj`·`app.config`뿐이다. `model/` 4개 파일은 줄바꿈만 다르고, `MainForm`은 빈 핸들러와 빈 텍스트박스만 추가됐다.
2. `script\`만 복사하면 안 되는 지점이 4곳 있다.
   - 물약 겹침 한도 48 ↔ `IOClient.cs`의 창고 출납 코드(24 고정)
   - `Village2Ticket`(새벽의마을 티켓) ↔ `Settings.VillageName`의 3번째 마을 + **DB 행**
   - `script\monster\Event.cs` ↔ csproj 등록
   - 이벤트 몬스터 INDEX 176~178 ↔ DB `monstermaster` 행
3. s3의 `Settings.cs`를 통째로 덮어쓰면 안 된다. 특히 **GM 이름 목록**은 그대로 가져오면 누구나 GM 캐릭터를 만들 수 있는 구멍이 된다(6장 B3).
4. 3번째 마을은 코드만으로 켤 수 없다. 저장소의 `lastking.sql`에는 새벽의마을용 `mapmaster`·`gotocmd` 행이 없다. s3 운영 DB에서 해당 행을 받아와야 한다(4장 M7).
5. 버그 점검에서 치명 6건, 높음 11건, 중간 다수를 확인했다. 가장 급한 것은 **"로드 중 예외 → 빈 플레이어 저장 파일로 덮어쓰기"(B1)** 와 이를 일반 유저가 채팅 한 줄로 유발할 수 있는 **길드 직책명 쉼표(B2)** 다.

---

## 1. s1 ↔ s3 엔진 차이 전수

`bin`, `obj`, `packages`, `.vs`, `script`를 제외한 전 파일 비교 결과다. 한쪽에만 있는 소스 파일은 없다(`LOA_s3\LKCamelot.v11.suo`는 IDE 캐시).

| 파일 | 차이 | 성격 | 적용 |
|---|---|---|---|
| `io/IOClient.cs` | ① 수신 패킷 콘솔 덤프(`RecvData`) 주석 처리 ② 접속 알림에 아발론 배율 추가 ③ 창고 출납 물약 한도 24→48 | 편의·성능 / 편의 / script 연동 | **적용** (M2, M3, M4) |
| `Settings.cs` | DB 비밀번호, 버전 문자열, Debug 포트, 공지 문구, `OverlapLogin`, GM 목록, 3번째 마을, 텔레포트 금지 맵, 대장장이 보석표 주석 | 운영 설정 | **항목별 선택** (M5) |
| `BinarySave.cs` | 자동 삭제 기준 승급 150→100일, 미승급 60→50일 | 운영 정책 | **선택** (M6) |
| `LKCamelot.csproj` | `ToolsVersion` 4.0→12.0, .NET 4.5→4.8, `script\monster\Event.cs` 등록 1줄 | 빌드 | **적용** (M1) |
| `app.config` | `supportedRuntime` sku 4.5→4.8 | 빌드 | **적용** (M1) |
| `MainForm.cs`, `MainForm.Designer.cs` | 빈 이벤트 핸들러 3개, Chat 탭에 빈 `textBox1` 한 줄 추가, 그에 따른 크기 1px 조정 | 디자이너 잔여물(기능 없음) | 가져오지 않음 |
| `model/CastHandler.cs`, `model/PlayerHandler.cs`, `model/Serial.cs`, `model/Objects/BaseObject.cs` | 줄바꿈(LF 혼재 → CRLF)만 다름. 코드 동일 | 없음 | 가져오지 않음 |
| `LKCamelot.csproj.user` | `ShowAllFiles` | IDE 개인 설정 | 가져오지 않음 |

나머지 엔진 파일(`Server.cs`, `Connection.cs`, `net/*`, `model/World/*`, `model/Objects/Player.cs`, `io/IOClientChat.cs`, `Timer/WorldTimer.cs`, `lastking.sql` 등)은 바이트 단위로 동일하다. 따라서 **6장의 버그는 별도 표기가 없으면 s1·s3 양쪽에 똑같이 있다.**

---

## 2. s3 `script\` 패치의 성격 (참고)

복사 대상이지만 엔진 연동을 판단하려면 무엇이 바뀌는지 알아야 하므로 요약한다. 변경 파일 55개, 신규 2개(`monster/Event.cs`, `monster/demon/iMummy.cs`). s1에만 있는 클래스는 없다(클래스 이름 집합 비교). 즉 **기존 저장 파일의 아이템이 클래스 누락으로 사라질 일은 없다.**

| 구분 | 내용 | 엔진 연동 |
|---|---|---|
| 편의 | 물약 겹침 한도 24→48 (`item/potions/BasePotion.cs`) | **있음 → M4** |
| 편의 | 강화 메시지 한글화 (`item/Item.cs`: "Refining failed." → "강화 실패!") | 없음 |
| 버그픽스 | `H-AMULET OF EXORCIST`: `StrBonus 140`이던 것을 `LevelReq 140`, `StrBonus 0`으로 (`Accessory/Amulet/MenAmulet.cs`) — 요구 레벨을 힘 보너스 자리에 잘못 넣은 것을 고친 것으로 보임 | 없음 |
| 밸런스 | 상위 링·어뮬렛에 `LevelReq` 추가(140~190대), `U-RING/U-AMULET OF GLORY` 요구 레벨 30→220, `BSRing`/`BSAmulet` 수치 상향 및 직업·레벨 제한, 일부 방어구 1줄 수치 변경(`CrocodileArmor`에 `HitBonus 30` 등), `Wand`의 `WeaponType` Cane→Cane2 | 없음 (enum은 엔진에 이미 있음) |
| 콘텐츠 | 드랍 테이블 대폭 조정(확률 상향, 아이템몹 드랍을 묶음 Pack으로 교체), `LootPackage.cs`에 `AccessorySet51~71`·`StatPotions` 묶음 추가 | 없음 |
| 콘텐츠 | 스폰 수 조정(지구라트 1~5, Golem12), `Leo`를 고정 좌표 스폰으로 (`SpawnerMonster.cs`) | 없음 (`AddMonster` 오버로드는 s1 엔진에 있음) |
| 콘텐츠 | 이벤트 몬스터 3종 `AccEvent`/`SevenEvent`/`HiddenEvent` (`monster/Event.cs`) | **있음 → M1, C4** |
| 기능 | 새벽의마을 티켓 사용 활성화 (`item/misc/Village2Ticket.cs`의 `Use` 주석 해제, 이름을 `Settings.VillageName.ElementAt(2)`로) | **있음 → M7, C2** |
| 기능 | 자동상점 구매 활성화 (`npc/npcs/AutoShopNPC.cs`의 `Buy` 주석 해제) | 없음. 단 미완성 기능 → 6장 B31 |
| 기능 제거 | 모루의 보석 강화(방어구·무기) 블록 주석 처리 (`npc/etc/Anvil.cs`) | `Settings.BS*` 표가 불필요해짐 → M5 |

`diff`에는 잡히지만 줄바꿈만 다른 파일: `npc/BaseNPC.cs`, `monster/Loot.cs`, `item/potions/FullLifeDrug.cs`, `FullMagicDrug.cs`, `item/misc/Village1Ticket.cs`, `item/defence/armor/5/BlackSmithSuit.cs`.

---

## 3. `script\` 복사 시 주의할 연동 지점

### C1. s3의 zip 4개는 복사하지 않는다
`LOA_s3\script\` 바로 아래 `item.zip`, `monster.zip`, `script.zip`, `아이템&몬스터.zip`은 과거 백업본이다. 빌드에 영향은 없지만 가져올 이유가 없다.

### C2. `Village2Ticket`은 3번째 마을이 켜져 있어야만 안전하다
s3 코드:
```csharp
int Channel = 2;
public override string Name { get { return Settings.VillageName.ElementAt(Channel) + " 티켓"; } }
```
- s1의 `Settings.VillageName`은 2개다. 이 상태에서 `Name`을 읽으면 `ElementAt(2)`가 `ArgumentOutOfRangeException`을 낸다.
- `Name`은 상점 목록 구성(`npc/npcs/Boy.cs:39`), 저장(`BinarySave.SaveItems`의 `OrderBy(xe => xe.Name)`), 인벤토리 패킷에서 읽힌다. **저장 중 정렬에서 예외가 나면 아이템 저장 전체가 실패한다**(`Items Save Err`만 찍히고 파일은 비워진 채 남음).
- `Use`는 `PlayerHandler.add[2]`에 접근하므로 역시 범위 초과다.

따라서 둘 중 하나를 택한다.
- (권장, 3번째 마을을 당장 열지 않을 때) `script\item\misc\Village2Ticket.cs`만 s1 것을 유지한다.
- (3번째 마을을 열 때) M7을 끝낸 뒤 s3 것을 쓴다.

### C3. `monster/demon/iMummy.cs`는 csproj에 넣지 않는다
s3에는 `script\monster\demon\iMummy.cs`와 `script\monster\undead\iMummy.cs`가 둘 다 있고 클래스 이름이 같다(`iMummy`). s3 csproj에는 `undead` 쪽만 등록돼 있어 빌드가 된다. `demon` 쪽을 csproj에 추가하면 CS0101(중복 정의)로 빌드가 깨진다. 복사는 해도 되지만 등록하지 말 것. 혼동을 없애려면 복사에서 제외한다.

### C4. 이벤트 몬스터는 DB 행이 있어야 생성된다
`Event.cs`의 세 클래스는 `INDEX` 176, 177, 178을 쓴다. 몬스터 스탯은 `GameData.GetMob(INDEX)`로 MySQL `monstermaster`에서 읽는다(`script/monster/Monster.cs:39`). 저장소의 `lastking.sql`은 175까지만 있다.
- 현재 이 세 클래스를 스폰하는 코드는 없다(`SpawnerMonster.cs`에 없음). 컴파일만 되고 등장하지 않는다.
- GM 명령으로 소환하면 DB 행이 없어 생성자에서 NullReference가 난다.
- 쓰려면 s3 운영 DB에서 `monstermaster`의 176~178 행을 받아 넣는다.

### C5. 기존 계획서의 라인 번호
`docs/plan`의 기존 문서는 s1 `script\` 기준 라인 번호를 쓴다. s3 스크립트로 바꾸면 `LootPackage.cs`, 몬스터 파일들, `Anvil.cs`에서 번호가 어긋난다. 7장 참고.

---

## 4. 엔진 적용 작업

### M1. 프로젝트 파일 — `LKCamelot.csproj`, `app.config`

**필수:** `Event.cs` 등록. 구형 csproj라 명시하지 않으면 컴파일되지 않는다.
```xml
    <Compile Include="script\item\misc\Village2Ticket.cs" />
    <Compile Include="script\monster\Event.cs" />      <!-- 추가 -->
    <Compile Include="script\monster\SpawnerMonster.cs" />
```
이 한 줄 외에 s3 csproj에서 가져올 `Compile` 항목은 없다(양쪽 csproj의 `Compile Include`와 디스크의 `.cs`를 대조해 확인. s1은 548개 전부 일치, s3는 위 `demon\iMummy.cs`만 미등록).

**권장:** .NET Framework 4.8로 올린다. 4.5는 지원이 끝났고 최신 Visual Studio에서 4.5 타게팅 팩을 설치할 수 없다.
- csproj: `<TargetFrameworkVersion>v4.5</TargetFrameworkVersion>` → `v4.8`, `ToolsVersion="4.0"` → `"12.0"`
- app.config: `sku=".NETFramework,Version=v4.5"` → `v4.8`
- 운영 PC에 4.8 런타임이 있어야 한다(Windows 10 1903 이상은 기본 포함).

csproj를 s3 것으로 통째로 덮어써도 결과는 같다(차이가 위 3줄뿐).

### M2. 수신 패킷 콘솔 덤프 제거 — `io/IOClient.cs:67-68`

현재 코드(s1):
```csharp
Console.WriteLine(string.Format("RecvData : {0} - {1}",
    packet.Length, packet.ToFormatedHexString()));
```
변경: 두 줄을 주석 처리한다(s3와 동일).

이유:
- 모든 접속자의 모든 패킷을 콘솔에 동기 출력한다. 콘솔 출력은 전역 락이라 접속자가 늘수록 소켓 스레드가 여기서 줄을 선다.
- 로그인(0x03)·비밀번호 변경(0x06) 패킷도 찍히므로 **평문 비밀번호가 콘솔에 남는다.**
- 패킷 관찰이 필요할 때는 이미 있는 `@tap`(`model/Modules/NSA.cs`)을 쓴다. 교환창 계획서 3장의 관찰 절차가 이 출력을 전제로 한다면, `#if DEBUG`로 감싸는 방식으로 남겨도 된다.

### M3. 접속 알림에 아발론 배율 표시 — `io/IOClient.cs:195-196`

현재 코드(s1):
```csharp
if (Settings.GOLDRate[0] != 1.0 || Settings.XPrate[0] != 1.0 )
    SendPacket(new UpdateChatBox(0xf0, 0x7b, 27296, string.Format("골드배율:x{0:f}, 경험치배율:x{1:f}가 적용중입니다.",Settings.GOLDRate[0], Settings.XPrate[0])).Compile());
```
변경(s3):
```csharp
if (Settings.GOLDRate[0] != 1.0 || Settings.XPrate[0] != 1.0 || Settings.ABALRate[0] != 1.0)
    SendPacket(new UpdateChatBox(0xf0, 0x7b, 27296, string.Format("골드배율:x{0:f}, 경험치배율:x{1:f},아발론배율:x{2:f}가 적용중입니다.", Settings.GOLDRate[0], Settings.XPrate[0], Settings.ABALRate[0])).Compile());
```
`Settings.ABALRate`는 s1에 이미 있다(`Settings.cs:101`). 단 아발론 배율 자체에 결함이 있으므로 6장 B26을 함께 볼 것.

### M4. 창고 출납 물약 한도를 스크립트 값에 맞춘다 — `io/IOClient.cs:627-629`

**script 복사와 반드시 같이 해야 하는 유일한 엔진 변경이다.** s3 스크립트는 `BasePotion.Limit`이 48인데 s1 엔진은 창고에서 꺼낼 때 24로 자른다. 맞추지 않으면 인벤토리에 25개 이상 든 물약 위로 창고 물약을 꺼낼 때 `Remainder`가 음수가 되어 인벤토리 수량이 줄고 창고 수량이 늘어난다.

현재 코드(s1):
```csharp
if ((potions.Quantity + itemtofind.Quantity) > 24)            // 바닥 갯수와 인벤 갯수가 24개가 넘어
{
    Remainder = (24 - potions.Quantity);           // 소유 가능한 갯수를 구함
```
s3는 24를 48로 바꿨다. 같은 실수가 반복되지 않도록 리터럴 대신 아이템의 한도를 읽는다.

변경(권장):
```csharp
int limit = itemtofind.Limit;
if ((potions.Quantity + itemtofind.Quantity) > limit)
{
    Remainder = (limit - potions.Quantity);
```
- 이 블록은 `LOA_s1_item_bug_fix_plan.md`의 T9가 다시 쓰는 곳이다. T9를 적용할 때도 24가 아니라 `Limit`을 쓰도록 맞춘다.
- 엔진의 다른 `24`는 전부 인벤토리 칸 수(0~23)라 건드리지 않는다(`io/`, `model/`, `Timer/` 전체 검색으로 확인).
- **되돌림 주의:** 저장·로드는 `Quantity > Limit`이면 수량을 1로 만든다(`BinarySave.cs:320`, `379`). 한 번 48로 운영한 뒤 스크립트를 24로 되돌리면 25개 이상 묶음이 전부 1개가 된다.

### M5. `Settings.cs` — 통째로 덮어쓰지 말고 항목별로

| 항목 (s1 → s3) | 판단 | 비고 |
|---|---|---|
| `DB_Password` `"!fhdkxlaqb1"` → `"owner"` | **가져오지 않음** | 실행 환경의 MySQL 계정에 맞춘다. 평문 비밀번호가 소스에 있다는 점은 가이드 07장 17절 참고 |
| `Version` `"v2015-10-11-0001"` → `"v2023.04."` | 자체 값으로 | 접속 시 채팅창에 표시되는 문자열 |
| Debug `ServerPort` 43333 → 41380 | **가져오지 않음** | s1처럼 Debug 포트를 분리해 두는 편이 운영 포트와 충돌하지 않는다 |
| `WelComeNotice`, `BegginerNotice` 문구 | 운영 판단 | `"접속일이 N일 경과하면 자동삭제"` 문구는 M6에서 정한 일수와 맞춘다 |
| Release `OverlapLogin` false → true | 운영 판단 | 같은 IP 다중 접속 허용. `LOA_s1_multi_client_neighbor_plan.md`와 같은 주제이므로 그 문서의 결정에 따른다 |
| `GMS` 5명(전부 "GM" 접두) → `"서버관리자"`, `"박물관"` | **그대로 가져오지 않음** | 6장 B3. "GM"이 들어가지 않는 이름을 GM으로 쓰려면 B3 수정이 선행돼야 한다 |
| `VillageName`·`NOPK`의 `"새벽의마을"` 주석 해제 | M7과 함께만 | DB 작업 없이 켜면 접속자 1/3이 맵 없는 채널에 배정된다 |
| `NoSpell["TELEPORT"]`에서 `"초보광산"`, `"광산0"~"광산3"` 제거 | 편의 패치, 가져와도 됨 | 광산에서 텔레포트 허용 |
| `BSArmor`, `BSWeapons`, `BSUpgradeLevelTable` 주석 처리 | s1 것 유지 | s3 `Anvil.cs`는 이 표를 쓰는 블록이 주석이라 참조하지 않는다. 남겨 둬도 무해하고, 보석 강화를 되살릴 때 필요하다 |

s3에서 새로 생긴 `Settings` 멤버는 없다. 따라서 **s3 스크립트는 s1 `Settings.cs`를 그대로 둔 채로 컴파일된다**(C2의 `Village2Ticket`은 컴파일은 되고 실행 시에 문제가 난다).

### M6. 자동 삭제 기준 — `BinarySave.cs:113-114`

현재 코드(s1):
```csharp
if ((!Settings.GMS.Contains(play.Name) && play.Promo > 0 && DateTime.Compare(play.LastAccessTime.AddDays(150), DateTime.Now) < 0) ||
    (!Settings.GMS.Contains(play.Name) && play.Promo < 1 && DateTime.Compare(play.LastAccessTime.AddDays(60), DateTime.Now) < 0) )
```
s3는 150→100, 60→50이다. **버그 수정이 아니라 삭제를 더 빠르게 하는 정책 변경이다.** 기계적으로 가져오지 말고 다음을 먼저 정한다.

- 오래된 저장 파일을 복원해 여는 "보존 서버"라면, 첫 저장(기동 후 30분)에서 `LastAccessTime`이 기준일을 넘긴 모든 캐릭터가 저장 파일에서 빠지고 그 아이템도 함께 빠진다. 삭제된 캐릭터는 메모리에는 남아 있어 그 구동 중 접속하면 살아나지만, 재시작하면 사라진다.
- 권장: 일수를 `Settings`의 상수 두 개로 빼고(0이면 삭제 안 함), 공지 문구(`BegginerNotice`)를 같은 상수로 만든다. 현재는 안내 문구와 코드가 서로 다르다(가이드 07장 14절).

```csharp
// Settings.cs
public static int AutoDeleteDaysPromo = 150;   // 0 = 삭제 안 함
public static int AutoDeleteDaysNormal = 60;
```
```csharp
// BinarySave.cs
int days = play.Promo > 0 ? Settings.AutoDeleteDaysPromo : Settings.AutoDeleteDaysNormal;
if (days > 0 && !Settings.GMS.Contains(play.Name) && play.LastAccessTime.AddDays(days) < DateTime.Now)
```

### M7. 3번째 마을(새벽의마을) — 코드 + DB

s3는 `Settings.VillageName`에 `"새벽의마을"`을 켜서 채널이 3개다. 채널 수는 엔진 전체가 `Settings.VillageName.Count`로 계산하므로(`PlayerHandler.add[]`, `World.NewMonsters[]`, `World.NewNpcs[]`, `Map.FullMaps[]`, `Portal.Portals[]`, `GotoCmd.Gotocmd[]`, 채널별 AI 스레드) **코드는 Settings 두 곳만 바꾸면 된다.** 문제는 데이터다.

저장소의 `lastking.sql`(s1·s3 동일 파일)에서 확인한 상태:

| 테이블 | VilgNum = -1 (공통) | 0 | 1 | 2 (새벽의마을) |
|---|---|---|---|---|
| `mapmaster` | 115 | 12 | 12 | **0** |
| `gotocmd` | 34 | 19 | 19 | **0** |
| `portalmaster` | 181 | 19 | 19 | 19행 있으나 전부 `DC_YN='TRUE'`(비활성) |
| `vilagemaster` | | | | `('2', '새벽의마을', 'FALSE')` 있음 |

즉 이 덤프 그대로는 3번째 마을이 동작하지 않는다. s3가 실제로 3마을로 운영됐다면 운영 DB가 덤프와 다르다는 뜻이다. **s3 운영 DB의 내용은 이 저장소에서 확인할 수 없다.**

DB 행 없이 `VillageName`만 3개로 하면:
- 캐릭터의 채널은 저장되지 않고 로드할 때마다 `Util.Random(Settings.VillageName.Count)`로 정해진다(`Player.cs:2043`). 접속자의 약 1/3이 채널 2에 배정된다.
- 채널 2에는 `"새벽의마을,32"` 맵이 없어 `HandleGo("마을")`이 아무것도 하지 않고, 플레이어는 맵 없이 접속된 상태가 된다.
- `SpawnerMonster.cs`가 `"새벽의마을,23"`에 `Leo`를 스폰하려다 `Map.SpawnPoint*`에서 NullReference가 나 기동이 실패한다(6장 B28과 같은 경로). 조약돌 스폰(`WorldTimer.cs:45-61`, `",42"`)은 타이머 스레드에서 나므로 B4 경로로 프로세스가 종료된다.

작업 순서:
1. s3 운영 DB에서 `mapmaster`, `gotocmd`, `portalmaster`를 `VilgNum = 2` 조건으로 내보낸다. 받을 수 없으면 `VilgNum = 1` 행을 복제해 맵 이름의 `정령의마을`을 `새벽의마을`로, `VilgNum`을 2로 바꿔 만든다(`mapmaster` 12행, `gotocmd` 19행).
2. `portalmaster`의 새벽의마을 19행(IDX 397~415)을 `DC_YN='FALSE'`로 바꾼다.
3. 마을 맵 파일(`21.map` 등)은 파일명 기준으로 공유되므로 추가 파일은 필요 없다(`Map.loadedmaps`가 파일명 키). 단 `mapmaster`의 `FILENAME`이 기존 마을과 같은지 확인한다.
4. `Settings.VillageName`, `Settings.NOPK`에서 `"새벽의마을"` 주석을 푼다.
5. `script\item\misc\Village2Ticket.cs`를 s3 것으로 바꾼다(C2).
6. 기동 로그에서 `Loaded N Monsters`가 이전의 약 1.5배인지, 채널 2로 접속한 캐릭터가 마을에 서는지 확인한다.

반대 방향 주의: `mapmaster`/`gotocmd`/`portalmaster`에 `VilgNum = 2`인 활성 행이 있는 DB에 2마을 코드를 붙이면 `FullMaps[vilgNum].Add(...)`(`Map2.cs:105`)에서 IndexOutOfRange로 기동이 실패한다.

### 가져오지 않는 것
- `MainForm.cs`, `MainForm.Designer.cs`: 빈 핸들러 3개와 아무 데도 연결되지 않은 `textBox1`. 기능 없음.
- `model/` 4개 파일의 줄바꿈 정규화: 코드 변화 없음. 원한다면 별도 커밋으로.
- `LKCamelot.csproj.user`, `LKCamelot.v11.suo`, `.vs\`.

---

## 5. 적용 순서와 검증

### 5.1 순서
1. **백업.** `LOA_s1` 폴더 전체와 저장 데이터 폴더(`Settings.rootPath` = 실행 계정 바탕화면의 `LKDB\`)를 통째로 복사해 둔다. MySQL `lastking` DB도 덤프한다.
2. `LOA_s1\script\`를 지우고 `LOA_s3\script\`를 복사한다. zip 4개와 `monster\demon\iMummy.cs`는 제외(C1, C3).
3. 3번째 마을을 지금 열지 않는다면 `script\item\misc\Village2Ticket.cs`를 백업해 둔 s1 것으로 되돌린다(C2).
4. M1(csproj에 `Event.cs`, 필요 시 4.8).
5. M4(물약 한도). **2번과 같은 빌드에 반드시 포함.**
6. M2, M3.
7. M5를 표대로 항목별 반영. GM 목록을 바꾸려면 B3를 먼저.
8. M6은 정책을 정한 뒤.
9. 빌드 → 5.2 검증.
10. 3번째 마을은 M7을 별도 단계로.
11. 6장의 버그 수정은 그 다음. 우선순위는 6.5절.

### 5.2 검증
- **빌드:** Debug와 Release 둘 다. `#if DEBUG`로 포트와 `OverlapLogin`이 갈린다.
- **기동:** 콘솔의 `Loaded N Items / Guilds / Players / Monsters`가 이전과 같은 규모인지. 콘솔에 `클래스명 - ParSer:번호`가 찍히면 그 아이템 클래스가 로드되지 않은 것이다(가이드 07장 5절).
- **물약:** 물약 30개 묶음을 가진 상태에서 창고에 같은 물약 30개를 넣었다 꺼낸다. 인벤토리 48, 창고 12가 되어야 한다. 줍기·건네기로도 48에서 멈추는지 확인.
- **접속 알림:** GM으로 `#아발론배율 2 01:00` 후 재접속해 세 배율이 표시되는지.
- **마을 티켓:** s1 것을 유지했다면 새벽의마을 티켓이 사용해도 아무 일 없는지, 켰다면 채널 2 마을로 이동하는지.
- **저장:** `#저장` 후 `worldsavePl.txt`, `worldsaveIt.txt`의 줄 수가 이전과 같은 규모인지. `Items Save Err`, `Player Save Err`가 콘솔에 없는지.
- **콘솔:** `RecvData` 줄이 더 이상 나오지 않는지.

---

## 6. s1·s3 공통 버그 점검

별도 표기가 없으면 두 사본에 동일하게 있다. 기존 계획서(`item_bug_fix`, `sound_toggle`, `loot_chance_precision`, `class_balance`, `exchange`, 가이드 08장 3절)에 이미 있는 항목은 제외했다.

확인 수준 표기:
- **[확인]** 해당 코드와 호출 경로를 읽어 확인.
- **[경합]** 코드상 가능하지만 타이밍에 의존. 빈도는 알 수 없음.
- **[조건부]** DB 내용·맵 크기 등 저장소 밖의 상태에 달려 있음.

### 6.1 치명

#### B1. 로드 중 예외가 나면 빈 플레이어 저장 파일로 덮어쓴다 [확인]
- 위치: `Server.cs:63-65`(`App_ThreadException`), `58-61`(`domain_ProcessExit`), `126-133`(로드), `BinarySave.cs`의 `LoadGuilds`/`LoadPlayers`/`LoadItems`/`LoadAuctions`
```csharp
public static void App_ThreadException(object sender, UnhandledExceptionEventArgs e)
{
    World.SaveAll();
```
- 로드 순서는 아이템 → 경매 → 길드 → 플레이어다. 로드 함수들은 줄 단위 try/catch가 없다(아이템의 클래스 생성 부분만 있음). 로드 중 예외는 미처리 예외가 되고, 핸들러가 `SaveAll()`을 부른다. 이 시점에 플레이어는 아직 0명이므로 **`worldsavePl.txt`가 빈 파일이 된다.** 길드도 0개로 저장된다.
- 유발 조건:
  - 길드 저장 줄의 컬럼이 어긋난 경우(B2: 일반 유저가 만들 수 있음).
  - 저장 도중 프로세스가 죽어 마지막 줄이 잘린 경우(B7).
  - `worldsaveAi.txt`가 없는 경우. `LoadAuctions`만 `File.Exists` 검사가 없다(`BinarySave.cs:434`). 데이터 폴더를 옮기면서 이 파일을 빠뜨리면 발생한다.
  - 플레이어 파일의 숫자 컬럼이 깨진 줄 하나.
- `SaveAll` 끝의 `BackUpData()`는 **덮어쓴 뒤의** 파일을 복사한다. 직전 30분 주기 백업(`LKDB\backup\yyyyMMdd\`)이 남아 있으면 수동 복구는 가능하다.
- 수정:
  1. `Server`에 `public static volatile bool WorldLoaded`를 두고 `InitRoutine`의 로드 블록이 끝난 뒤 true로. `App_ThreadException`, `domain_ProcessExit`, `World.SaveAll` 첫머리에서 false면 저장하지 않는다.
  2. 네 로드 함수의 `while` 본문을 줄 단위 try/catch로 감싸 깨진 줄은 줄 번호와 함께 로그만 남기고 넘어간다.
  3. `LoadAuctions`에 `File.Exists` 검사 추가.
  4. `BackUpData()`를 저장 **전에** 호출하도록 옮긴다.

#### B2. `@길드직책명`에 쉼표를 넣으면 길드 저장 줄이 깨진다 → B1 유발 [확인]
- 위치: `io/IOClientChat.cs:1643-1651`, `BinarySave.cs:64-67`, `model/Objects/BaseObject.cs:114-123`
```csharp
if (Encoding.Default.GetByteCount(str2[2]) > 10) ...
else if (player.Guild.Member.Where(xe => xe.Value == 0 && xe.Key == player.m_Serial).Any())
{
    if (player.Guild.FindPosition(str2[2]) == -1)
        player.Guild.PostionName[player.Guild.FindPosition(str2[1])] = str2[2];
```
- 직책명은 바이트 길이만 검사한다. 길드 수장이 `@길드직책명 수장 a,b`를 입력하면 저장 줄의 컬럼이 하나 늘고, 다음 기동 때 `BaseGuild(string[] line)`의 `Convert.ToInt32(temp[0])`에서 예외가 난다 → B1.
- 같은 계열: `@길드맵설정` 메시지(`IOClientChat.cs:1432`)는 쉼표만 막고 개행은 막지 않는다. 정상 클라이언트로 개행 입력이 되는지는 확인하지 못했다.
- 수정: 직책명을 `^[a-zA-Z0-9가-힣]+$`로, 길드 메시지는 쉼표·개행·제어문자를 거부. B1의 줄 단위 try/catch가 2차 방어선이 된다.

#### B3. GM 이름에 "GM"이 없으면 누구나 그 이름으로 캐릭터를 만들어 GM이 된다 [확인] — **s3 `Settings.cs`를 가져올 때 발생**
- 위치: `io/IOClient.cs:1316-1322`(신규 생성), `Settings.GMS`
```csharp
case '6':
    string PName = result.Remove(0, 1);
    if (PName.Split(',')[0].Contains("GM"))
    {
        SendPacket(new WrongID().Compile());
        return;
    }
    player = new Player(this, PName);
```
- 이 서버는 없는 ID로 로그인하면 그 자리에서 캐릭터를 만든다. GM 권한은 `Settings.GMS.Contains(player.Name)`으로만 판정한다. GM 이름 선점을 막는 장치는 "이름에 GM이 들어가면 생성 거부" 하나다.
- s1의 GM 목록은 전부 "GM" 접두라 이 장치로 막힌다. **s3의 `"서버관리자"`, `"박물관"`은 막히지 않는다.** 저장 파일에 그 캐릭터가 아직 없으면, 먼저 그 이름으로 접속한 사람이 GM이다. 두 이름 모두 이름 규칙(한글, 10바이트 이내)을 통과한다.
- 수정(현재 코드 바로 위에 추가):
```csharp
string newName = PName.Split(',')[0];
if (newName.Contains("GM") || Settings.GMS.Contains(newName))
```
- 운영 측면: GM 캐릭터는 저장 파일에 미리 존재하도록 만들어 두고, 서버를 열기 전에 GM 이름 전부로 로그인이 되는지(비밀번호가 설정돼 있는지) 확인한다.

#### B4. 1초 타이머 콜백에 try/catch가 없어 예외 한 건이 서버를 종료시킨다 [확인]
- 위치: `Timer/WorldTimer.cs:29-39`
```csharp
private void run(object state)
{
    Tick++;
    PebbleSpwn(); TimeAlarm(); ToNotice(); Del_GroundItem(); PlayerTick(); Messages(); Quest();
}
```
- `System.Threading.Timer` 콜백은 스레드풀에서 돈다. 여기서 빠져나간 예외는 미처리 예외로 프로세스를 끝낸다(`legacyUnhandledExceptionPolicy` 설정 없음). 종료 직전 `SaveAll`은 돌지만 전원이 끊긴다.
- 타이머 스레드에서 예외가 날 수 있는 지점:
  - 자동 줍기 `WorldTimer.cs:299-303`의 `xe.Value.Loc.X`. 소켓 스레드의 `Item.PickUp`이 `Loc = null`을 먼저 넣고 `m_Map`을 나중에 바꾸므로 그 사이에 걸리면 NullReference [경합].
  - 파이어월 지속 피해 `WorldTimer.cs:210` → `Monster.TakeDamage(Player, Spell)`의 `checked { p.Key.XP += ... }`에 catch가 없음(B30).
  - `World.SendToAll`의 null 역참조(B10).
- 부가: 콜백이 1초를 넘기면(30분마다의 `SaveAll`) 다음 틱이 다른 스레드에서 겹쳐 실행된다.
- 수정: `run` 전체와 7개 호출 각각을 try/catch로 감싸 로그만 남긴다. `Monitor.TryEnter`로 재진입을 막는다. 자동 줍기 조건에 `xe.Value.Loc != null` 추가.

#### B5. 몬스터 AI 루프의 catch 블록이 다시 예외를 내면 그 채널의 몬스터가 영구 정지한다 [확인]
- 위치: `model/World/World.cs:356-362`
```csharp
catch (Exception e)
{
    Console.WriteLine(string.Format("spawner fail :{0} {1}/{2}:{3}\n{4}", mob.Value.Name, mob.Value.m_Map, mob.Value.m_Loc.X, mob.Value.m_Loc.Y, e.ToString()));
    mob.Value.Target = 0;
    mob.Value.TargetP = null;
    mob.Value.Alive = false;
}
```
- `mob.Value.Name`은 DB 행(`MonsterData["ENG_NAME"]`)에서 읽는다. GM `#몹디비갱신`은 `MobData.Clear()` 후 다시 채우는데(`GameData.cs:35-36`), 그 사이에는 모든 몬스터의 DB 행이 없다. try 안에서 난 예외를 잡은 catch가 `Name`에서 다시 예외를 내고, 예외가 `while(true)` 밖으로 나가 Task가 끝난다. 로그도 재시작도 없다.
- 결과: 그 채널의 이동·공격·리젠·버프 만료가 재시작까지 멈춘다.
- 이 catch는 어떤 일시적 예외든 그 몬스터를 `Alive = false`로 만든다. 보스가 보상 없이 사라졌다가 리젠 시간 뒤 다시 나온다.
- `World.cs:197-198`의 `if (NewMonsters == null) continue;`는 Sleep 없는 스핀이다.
- 수정: catch 내부를 try/catch로 한 번 더 감싸고 로그에는 `mob.Key`만 쓴다. while 본문 전체를 바깥 try/catch로 보호한다. `GameData.ResetMonster`는 새 `DataSet`을 다 채운 뒤 참조를 교체한다.

#### B6. `Player.Map` setter의 무한 재귀 → StackOverflow로 저장 없이 즉시 종료 [확인, 발생은 조건부]
- 위치: `model/Objects/Player.cs:1052-1061`, `model/World/Map2.cs:79-94`
```csharp
var oldMap = m_Map;
m_Map = value;
var filename = model.Map.FullMaps[this.m_Channel].Where(xe => xe.Key == value).FirstOrDefault().Value;
if (filename == null)
{
    Map = oldMap;
    return;
}
```
- 새 맵과 이전 맵이 둘 다 `FullMaps`에 없으면 `Map = oldMap`이 끝없이 자신을 부른다. StackOverflow는 잡을 수 없고 종료 핸들러도 돌지 않으므로 마지막 자동 저장 이후 최대 30분이 사라진다.
- 발생 경로:
  - GM `#맵디비갱신`. `FullMapsLoad`는 DB 조회 **전에** static 배열을 빈 사전으로 바꾼다. 조회가 끝날 때까지 모든 맵 조회가 null이고, 그 사이 누가 포탈을 밟거나 죽으면 재귀한다.
  - `gotocmd`에는 있고 `mapmaster`에는 없는 목적지. M7의 DB 작업을 반만 했을 때 생기기 쉽다.
- 수정: setter는 `m_Map = oldMap; return;`으로 필드에 직접 되돌린다. `FullMapsLoad`는 지역 변수에 새 배열을 다 채운 뒤 마지막에 `FullMaps = 새배열`로 교체한다.

### 6.2 높음

#### B7. 저장이 원자적이지 않다 [확인]
- 위치: `BinarySave.cs:105-132`(`SavePlayers`), `302-328`(`SaveItems`), `World.cs:1016-1037`
- `new StreamWriter(경로)`는 여는 순간 파일을 비운다. 쓰는 도중 프로세스가 죽으면 잘린 파일이 남고, 다음 기동에서 B1로 이어진다.
- `SavePlayers`의 루프에는 플레이어별 try/catch가 없다(길드 저장에는 있음). 한 명에서 예외가 나면(`play.Map.Split` 등) 바깥 catch가 `Player Save Err`만 찍고, **그 뒤 순서의 플레이어 전원이 파일에서 빠진다.** `Map`이 null인 플레이어가 실제로 생기는지는 확인하지 못했다(B6의 예외 경로에서 `m_Map`만 바뀐 채 남는 경우가 후보).
- `SaveItems`는 락이 없다. 타이머의 자동 저장, GM `#저장`, 관리 창 버튼이 겹치면 한쪽이 IOException으로 실패한다.
- 백업은 30분마다 시각 이름으로 쌓이기만 하고 지우는 코드가 없다. 디스크가 차면 저장 자체가 실패한다.
- 수정: `파일.tmp`에 다 쓴 뒤 `File.Replace`(또는 `Delete`+`Move`)로 교체. 플레이어별 try/catch. `SaveAll` 전체를 하나의 lock으로. 백업 보관 일수 정리.

#### B8. 죽은 몬스터에 대한 타격이 전리품을 다시 굴린다 — 드랍 복제 [경합]
- 위치: `script/monster/Monster.cs:387-475`, `477-549`, `550-621` (세 `TakeDamage`)
```csharp
if (HPCur - take <= 0) take = HPCur;
...
HPCur -= take;
...
if (HPCur <= 0) { foreach (var p in Exp) {...}  Exp.Clear();  DropLoot(player); }
```
- 세 함수 모두 진입 시 `Alive` 검사와 락이 없다. 대상 수집 때 `Alive`를 한 번 보고, `TakeDamage`까지는 패킷 전송 등으로 시간이 걸린다. A의 막타 직후 B의 타격이 들어오면 `take = 0`으로 다시 `HPCur <= 0`이 되어 `DropLoot`가 한 번 더 돈다.
- 여러 명이 치는 보스, `@자동` 사용자, 파이어월 지속 피해가 겹칠수록 잘 걸린다.
- 수정: 각 `TakeDamage` 첫 줄에 `if (!Alive) return;`, 피해 적용부터 사망 처리까지 `lock (this)`, 락 안에서 `if (m_HPCur <= 0) return;` 재확인.

#### B9. `Util.m_Random` 하나를 락 없이 모든 스레드가 공유한다 [확인, 발생은 경합]
- 위치: `model/Util.cs:11` — `private static Random m_Random = new Random();`
- `System.Random`은 스레드 안전하지 않다. 동시 호출로 내부 상태가 깨지면 그 뒤로 계속 0을 돌려주며(.NET Framework의 알려진 동작) 재시작 전까지 복구되지 않는다. 예외도 로그도 없다.
- 그 상태가 되면:
  - 드랍 판정 `Util.Random(1,10000)`이 항상 1 → 모든 몬스터가 드랍 테이블 첫 항목을 100% 드랍.
  - `Item.TryUpgrade`: 1단계 이상 강화가 전부 실패하고 아이템 삭제.
  - 리젠 좌표가 한 점으로 몰림.
- 수정: `Util`의 모든 `m_Random.Next*` 호출을 `lock (m_Random)`으로 감싼다.

#### B10. `SendToAll`/`SendToChatAll`이 `conn.Client`의 null을 검사하지 않는다 [확인]
- 위치: `model/World/World.cs:752`, `784` — `var player = conn.Client.player;`
- `Server.cs:386`에서 `Connections.Add(connection)`이 먼저고 `Client` 대입은 그 뒤 `OnConnecte`(`Server.cs:230`)에서 한다. 누가 접속하는 순간 다른 스레드가 `SendToAll`을 돌면 NullReference다. `Tick`과 `SendToRange`에는 null 검사가 있는데 이 둘만 빠져 있다.
- 결과는 호출 스레드에 따라 다르다: AI 스레드면 몬스터 소멸(B5), 타이머면 프로세스 종료(B4), 소켓 스레드면 그 패킷 처리 중단.
- 수정: `var client = conn.Client; if (client == null) continue;`. 근본적으로는 `Client`를 대입한 뒤 `Connections.Add`.

#### B11. 동기 블로킹 송신을 락 안에서 모든 루프가 직접 호출한다 [확인, 재현 안 함]
- 위치: `io/IOClient.cs:88-89`, `Server.cs:439-485`, `Connection.cs:35`. `SendTimeout` 설정 없음.
- 클라이언트가 멈추거나 회선이 끊겨 ACK가 오지 않으면 `Socket.Send`가 무기한 멈춘다. 그 플레이어에게 브로드캐스트하던 AI 스레드, 타이머, IOThread, 같은 맵 유저의 소켓 스레드가 전부 그 연결의 `_bufferLock`에서 멈춘다. 15초 keepalive 강제 종료는 IOThread가 하는데 IOThread도 같은 락에 걸릴 수 있다.
- 증상: 한 명의 회선 문제로 서버 전체가 얼어붙는다.
- 수정(최소): `Server.acceptCallback`에서 accept 직후 `socket.SendTimeout = 3000;`. 권장: 연결별 송신 큐.

#### B12. 단일 대상 마법이 오프라인·다른 맵 플레이어를 시리얼만으로 타격한다 [확인]
- 위치: `script/spells/base/Spell.cs:187-188`, `io/IOClient.cs:757-762`
```csharp
if (PK == true && target == null)
    target = PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.m_Serial == Serial).FirstOrDefault().Value;
```
- 0x18/0x3D 패킷의 대상 시리얼(`castonid`)이 검증 없이 넘어온다. `add[]`는 로그아웃한 플레이어도 유지한다. `loggedIn`, 맵, 거리 조건이 없다. 받는 쪽 `Player.TakeDamage(Player, Spell)`은 PK 가능 여부를 **공격자의** 맵으로만 판정한다.
- 시나리오: PK 가능 맵에서 조작 패킷으로 마을에 있는 플레이어나 로그아웃한 플레이어를 죽인다. 사망 처리(아이템 드랍, 이동)가 실행된다.
- 수정: 대상 조회에 `xe.Value.loggedIn && xe.Value.Map == 시전자.Map` 추가. `Player.TakeDamage` 첫 줄에 `if (!loggedIn || Map != player.Map) return;`.

#### B13. 걷기 패킷의 좌표를 서버가 검증하지 않는다 [확인]
- 위치: `io/IOClient.cs:1210-1222`
```csharp
short xx = p.ReadInt16();
short yy = p.ReadInt16();
...
parseFace(xx, yy, player.Face);     // player.Loc = (xx, yy) 에서 한 칸
```
- 클라이언트가 보낸 좌표를 현재 위치와 비교하지 않고, 벽·맵 범위도 검사하지 않는다. 조작 패킷으로 순간이동·벽 통과가 된다.
- 맵 범위 밖 좌표가 들어오면 B27(임시 벽)의 IndexOutOfRange 경로가 열린다.
- 수정: `(xx, yy)`가 `player.Loc`과 같지 않으면 `MoveSpriteTele`로 되돌리고 무시. 이동 후 좌표가 맵 범위 안이고 벽이 아닌지 검사.

#### B14. 길드명 중복 검사의 대소문자 불일치 → 남의 길드를 통째로 삭제 [확인]
- 위치: `io/IOClientChat.cs:1375`, `1387-1392`, `1713-1731`
```csharp
else if (World.NewGuilds.Where(xe => xe.Key == str2[1].ToUpper()).Any())   // 검사는 대문자
...
guild.Name = str2[1];                         // 저장은 입력 그대로
World.NewGuilds.TryAdd(guild.Name, guild);    // 반환값 무시
```
- 이번 구동 중에 만든 `Abc` 길드가 있을 때 공격자가 `@길드생성 Abc` → 검사 통과, `TryAdd` 실패는 무시되고 공격자는 같은 이름의 유령 길드 수장이 된다. 이어서 `@길드삭제`를 하면 이름이 같은 진짜 길드의 길드원 전원이 탈퇴 처리되고 길드가 제거된다.
- 조건: 소문자가 섞인 영문 길드명이고 마지막 재시작 이후에 만든 길드. 한글 길드명은 영향 없다.
- 수정: 생성 시 `guild.Name = str2[1].ToUpper()`로 통일하고, `TryAdd`가 false면 골드 차감 전에 중단.

#### B15. `@길드가입`에서 직책 0(수장)을 지정할 수 있다 [확인]
- 위치: `io/IOClientChat.cs:1456`, `1478`, `1490`
```csharp
else if (position < 0 || position >= 6)   // 0 허용
```
- 부수장(직책 1)도 가입 권한이 있다. 부수장이 부캐를 수장 직책으로 가입시키면 그 부캐로 길드 삭제·직책명 변경(B2)·부수장 강퇴가 가능하다. `@길드직책변경`은 0을 막고 있으므로 누락으로 보인다.
- 수정: `position <= 0`이면 거부, 초대자보다 높거나 같은 직책도 거부.

#### B16. 골드 증감이 원자적이지 않다 [경합]
- 위치: `io/IOClientChat.cs:1131-1135`(`@송금`), `model/Objects/Player.cs:757-766`
- `whisp.Gold += x`는 송금자 스레드에서 읽기→더하기→쓰기로 실행된다. 같은 순간 수신자 본인 스레드의 구매·수리·입금이나 몬스터 스레드의 줍기가 겹치면 한쪽 갱신이 사라진다. 차감이 사라지면 공짜 구매다. 채팅 명령에 속도 제한이 없어 반복 시도가 가능하다.
- 수정: `Player`에 락을 둔 `AddGold(long delta)` 하나로 모든 증감을 모은다. 송금은 시리얼 순서로 두 락을 잡는다.

#### B17. 포트 9000 "글로벌 채팅 서버"가 외부에 열려 있다 [확인]
- 위치: `BroadcastServer.cs` 전체, `Server.cs:113`
- `IPAddress.Any`로 바인드한다. 비밀번호가 소스에 평문으로 있다. 인증 플래그 `ISGM`이 **static**이라 한 접속이 인증하면 모든 접속이 인증된 것으로 취급된다.
- 접속할 때마다 "N 번째 유저가 - IP 에서 접속 함."을 **연결된 모든 소켓에** 보낸다. 인증 전이라도 접속해 있으면 이후 접속자의 IP를 받는다.
- 연결마다 스레드를 하나 만들고 상한이 없다. `socketList`는 락 없는 `ArrayList`다.
- 게임 로직과는 연결되지 않는다(관리 창 로그에만 쌓임). 쓰지 않는다면 끄는 것이 맞다.
- 수정: `Settings`에 사용 여부 플래그를 두고 기본 꺼짐. 쓸 경우 `IPAddress.Loopback`으로 바인드하고 `ISGM`을 인스턴스 필드로.

### 6.3 중간

| ID | 위치 | 문제 | 수정 |
|---|---|---|---|
| B18 | `net/Stream.cs:36-62` | TCP 재조립이 없다. `Parse`가 매 수신마다 버퍼를 비우므로 두 세그먼트에 걸친 패킷은 버려진다. 한 세그먼트에 패킷이 둘 이상 붙어 오면 `Data.Skip(skip).Take(Position + 1)`이 뒤 패킷 바이트까지 포함해, 두 번째 패킷부터 꼬리에 쓰레기가 붙는다(채팅이면 문자열 뒤에 붙음) [확인] | 미완성 꼬리를 다음 수신으로 넘기고, `Take(Position + 1 - skip)`로 |
| B19 | `io/IOClient.cs:1009-1057`(0x24) | 비겹침 아이템 건네기에 거리·접속 여부 검사가 없다. 0x4E 경로에는 있다. 같은 채널의 오프라인·원거리 플레이어 인벤토리에 아이템을 밀어 넣을 수 있고, NPC에게도 거리 무관하게 건넬 수 있다(원격 창고 보관 등). 복제는 아님 [확인] | 0x4E와 같은 `loggedIn`·`Dist2d <= 12`·같은 맵 검사 |
| B20 | `Player.cs:1585-1671`, `IOClient.cs:217-218` | 사망 처리의 `HandleGo("휴게실")`은 PK 수치가 `PrisonCount` 이상이거나 Freezing 상태면 조용히 return한다. 플레이어는 HP 1로 제자리에 남고, 다음 타격마다 사망 처리(레드 드랍 판정)가 반복된다. 해당 상태의 플레이어가 피해 가능한 맵에 있을 수 있는지는 확인하지 못함 [조건부] | 사망 시에는 검사를 우회하는 전용 이동 사용 |
| B21 | `Player.cs:1641-1642` | 사망 시 골드 10% 드랍이 실행되지 않는다. `if (dropgold >= Gold && dropgold != 0)` — 10%가 전체 이상일 수 없다. 가이드 03장의 설명과 실제가 다르다 [확인] | `dropgold <= Gold`. 고칠 때 `(int)dropgold`의 `checked` 오버플로(약 214억 이상)와 `Drop` 뒤 `TryAdd` 순서도 함께 |
| B22 | `BaseObject.cs:90, 141-153`, `BinarySave.cs:49-72` | 길드 `Member`가 일반 `Dictionary`다. 저장 중 가입·탈퇴가 겹치면 그 길드만 `Guild Save Err`로 저장에서 빠진다. 유효 멤버가 0명이면 `result.Remove(0, 1)`이 빈 문자열에서 예외를 내 같은 결과 [경합/확인] | `ConcurrentDictionary` 또는 스냅샷 후 저장, 빈 문자열 가드 |
| B23 | `IOClientChat.cs:1595-1623` | `@길드직책변경`으로 수장이 자신을 강등할 수 있다. 수장 없는 길드가 되어 삭제·직책명 변경을 아무도 못 하고 `@길드정보`가 예외 [확인] | 본인 대상 거부 |
| B24 | `Player.cs:1701-1760`, `library/Misc.cs:802-813` | 레벨 221~231의 요구 경험치가 전부 0이고 레벨업 때 XP를 초기화하지 않는다. 7승 이후 처치 한 번마다 1레벨씩 오른다. 의도인지는 판단할 수 없음 [확인] | 표에 실제 값을 넣거나 `XPNext == 0`이면 레벨업 금지 |
| B25 | `Timer/WorldTimer.cs:177` | 60초마다 도는 겹침 처리가 맵을 비교하지 않는다. 같은 채널이면 **다른 맵이어도** 좌표만 같으면 상대를 마을로 보낸다. 감옥은 전원을 같은 좌표에 넣으므로 수감자가 2명이면 한 명이 60초마다 풀려났다 다시 갇힌다 [확인] | 조건에 `xe.Map == playe.Map` |
| B26 | `script/monster/nodes/*AbalStone.cs:27`, `IOClientChat.cs:517-518` | `Hits % (50 / Settings.ABALRate[0]) == 0`이 float 나머지 연산이라 50/배율이 정수일 때만 맞다. 배율 1.5, 3, 6, 7, 9는 **한 번도 발동하지 않고**, 4와 8은 2와 같다. 또 만료 시각 `ABALRate[1]`을 읽는 코드가 없어 한 번 설정하면 재시작까지 유지된다(XP·골드·드랍 배율은 `WorldTimer.cs:135-152`에서 복구됨) [확인] | `int need = Math.Max(1, (int)Math.Round(50 / rate))`, `ToNotice`에 만료 블록 추가. **M3와 함께 고칠 것** |
| B27 | `script/monster/Monster.cs:194-221` | 길찾기 전에 공유 타일에 임시 벽을 찍고 try/finally 없이 되돌린다. 타일은 파일명 기준으로 전 채널이 공유한다. 찍는 도중 예외(범위 밖 좌표, B13)가 나면 찍힌 타일이 재시작까지 벽으로 남는다. 원래 벽이던 타일은 벽이 지워진다 [확인, 발생은 조건부] | 원래 값 저장 후 `finally`에서 복원, 인덱스 범위 검사 |
| B28 | `model/World/Spawner.cs:135, 154, 175`, `WorldTimer.cs:61`, `IOClientChat.cs:730` | `while ((tempmob = Map.SpawnPoint(...)) == null) ;` — 맵 파일이 로드되지 않았거나 지정 범위가 전부 벽이면 끝나지 않는다. 기동 중이면 부팅이 멈추고, 조약돌 스폰이면 타이머 스레드가 매분 하나씩 묶인다. 맵 이름이 `FullMaps`에 없으면 NullReference(M7의 실패 경로) [조건부] | 시도 횟수 상한과 실패 로그, `nmap == null` 검사 |
| B29 | `model/World/World.cs:133-156` | `TickQue`가 락 없는 `List<QueDele>`인데 소켓 스레드가 Add, IOThread가 Remove한다. null을 만나면 그 null이 아니라 0번 원소를 지운다. 버려진 예약은 삭제 패킷이 가지 않아 마법 이펙트가 화면에 남고 시리얼이 누수된다 [확인] | `ConcurrentQueue` 또는 전용 lock |
| B30 | `script/monster/Monster.cs:533-545, 605-617` | 마법 버전 `TakeDamage`의 `checked { p.Key.XP += ... }`에 catch가 없다(근접 버전에는 있음). XP가 int 상한 근처면 OverflowException으로 `Exp.Clear()`와 `DropLoot`가 건너뛰어진다. 타이머 경로면 B4. 로그아웃한 플레이어에게도 경험치를 주려 한다 [확인] | 근접 버전과 같은 try/catch, `loggedIn`·채널 검사 |
| B31 | `script/npc/npcs/AutoShopNPC.cs:44-66`, `IOClient.cs:894-896` | 자동상점은 미완성이다. 등록하면 원본이 삭제되고 복제본은 저장되지 않으며 회수 코드가 없다. s3에서 주석이 풀린 `Buy`는 `Activator.CreateInstance`로 **새 아이템을 무한 생성**하고 판매자에게 골드가 가지 않는다. 다만 구매 패킷 0x2B가 `NewNpcs`에서만 찾아 현재는 `Buy`에 도달하지 못하고, `ShopTicket`도 상점에서 주석이라 GM만 만들 수 있다 [확인] | 기능을 완성하기 전에는 `ShopTicket.Use`를 막고 상점 판매를 켜지 말 것 |
| B32 | `Player.cs:2143-2144`, `IOClient.cs:1317-1327` | 로그인 결과가 `"6이름,비번"` 문자열이라 비밀번호에 쉼표가 있으면 생성 시 잘려 저장된다. 이후 본인이 입력한 비밀번호로 접속할 수 없다. 쉼표로 시작하면 빈 비밀번호가 된다 [확인] | 비밀번호를 `^[0-9a-zA-Z]+$`로 검증하거나 `Split(new[]{','}, 2)` |
| B33 | `Server.cs:313-402` | 접속을 받을 때마다 MySQL `badip` 전체를 조회한다. DB가 내려가면 아무도 접속할 수 없고, 접속 시도가 곧 DB 부하다. `badip` 행 하나가 `a.b.c.d` 형식이 아니면 `CheckBedIP`가 IndexOutOfRange를 내 **전원 접속 불가**가 된다. 예외 시 `EndAccept`를 부르지 않아 소켓이 샌다 [확인] | 목록을 기동 시와 `#벤아이피` 때만 읽어 캐시, 행 단위 try/catch, `EndAccept`를 먼저 |
| B34 | `IOClient.cs:1289-1343` | 한 연결에서 로그아웃 없이 로그인 패킷을 다시 보내면 이전 캐릭터의 `loggedIn`이 true로 남아 재시작까지 "이미 접속 중"이 된다. 두 연결이 같은 계정에 동시에 로그인하면 `HasPlayer` 검사와 `loggedIn = true` 사이가 비어 둘 다 통과한다. 신규 생성도 같은 이름 동시 생성 시 두 번째 `TryAdd` 실패가 무시된다 [확인/경합] | 0x03 처리 전에 `player != null`이면 거부, 로그인 구간을 lock |
| B35 | `IOClientChat.cs` GM 명령들 | GM 권한이 있어야 하지만 서버를 망가뜨릴 수 있다: `#시리얼변경`(322-348)은 시리얼만 바꾸고 아이템 `ParSer`·길드를 갱신하지 않아 그 캐릭터의 아이템과 길드가 끊긴다. `#벤아이피`(231)는 SQL을 문자열 연결로 만든다. `#이웃레벨`(686)은 `&&`가 `||`여야 한다. `#출두`·`#강퇴`·`#이웃`은 대상이 없으면 NullReference(소켓 catch에서 잡힘) [확인] | 각각 가드 추가, `#시리얼변경`은 사용 금지 또는 연관 데이터 갱신 |

### 6.4 낮음 (예외가 나지만 소켓 스레드의 catch에서 잡혀 그 패킷만 무시됨)
- `IOClient.cs:75`: `Parse`의 catch가 `player.Name`을 읽는다. 로그인 전이면 여기서 다시 NullReference가 나 연결이 끊긴다. `player != null ? player.Name : "(미로그인)"`으로.
- `IOClient.cs:895`: `npcitself.Value.m_Map`을 null 검사보다 먼저 읽는다. `949`: 없는 슬롯을 버리면 `item.Value.m_Serial`. `1125`: `invItem` null 검사보다 먼저 `invItem.Quantity`.
- `IOClientChat.cs`: `@송금 이름`(인자 개수 검사 불일치), `@교환`(인자 무검사), `@길드직책명`(없는 직책이면 인덱스 -1), `@입금`/`@출금`(19자리 이상 숫자).
- `CombatHandler2.cs:30, 48-51`: 다중 대상 근접 공격에서 `take`가 루프 밖 변수라 앞 대상의 AC가 뒤 대상 피해에서 누적 차감된다(플레이어 대상만 해당).
- `Item.cs:568`: 수리비 계산이 정수 나눗셈이라 `BuyPrice < InitMaxHits`면 0원이고 `InitMaxHits == 0`이면 DivideByZero.
- `Settings.VillageName`이 `HashSet<string>`인데 `ElementAt(채널)`로 순서에 의존한다. 삭제 없이 추가만 하면 삽입 순서가 유지되지만 보장된 동작은 아니다. `List<string>`으로 바꾸는 것이 안전하다.
- `BinarySave.cs`의 `UpdatePlayer`(구분자가 `$`), `LoadName`(null 리스트에 Add), `SaveGuildMap`(자리표시자 8개에 인자 6개)는 호출처가 없다. 살려 쓰지 말 것.

### 6.5 수정 우선순위 제안
1. **B1 → B2 → B3.** 데이터 전체 유실과 권한 탈취. 수정 범위가 작다(플래그 하나, 정규식 두 개, 조건 하나).
2. **B4, B5, B10.** try/catch와 null 검사 몇 줄로 "서버가 통째로 죽는" 경로 대부분이 닫힌다.
3. **B6, B7, B9.** 각각 몇 줄. B9는 `lock` 추가뿐이다.
4. **B8, B12, B13, B14, B15.** 유저가 악용할 수 있는 것들.
5. **B11, B16, B17**과 6.3절. B26은 M3를 적용할 때 같이.

1~3번은 기존 아이템 계획서의 T1·T2(시리얼 락, 등록 실패 감지)와 성격이 같으므로 한 묶음으로 먼저 처리하는 것을 권한다.

---

## 7. 기존 계획서와의 관계

s3 스크립트로 바꾼 뒤 기존 `docs/plan` 문서를 적용할 때 달라지는 점이다.

| 문서 | 영향 |
|---|---|
| `LOA_s1_item_bug_fix_plan.md` | T9(창고 출납 물약 분기)는 M4와 같은 블록이다. 24 대신 `Limit`을 쓴다. T4(모루 유령 아이템)는 s3 `Anvil.cs`에서 보석 강화 블록이 주석 처리돼 해당 `Clone()` 경로 일부가 없어졌다. 남은 제작 경로만 대상이 된다. `Item.cs`는 문자열 2줄만 달라 T3·T7·T11은 그대로 적용된다 |
| `LOA_s1_loot_chance_precision_plan.md` | 드랍 테이블이 대폭 바뀌어 "0%인 항목", "내림되는 항목"의 목록과 개수가 다르다(가이드 08장: s3는 0% 2건, 내림 7건). 엔진 쪽 수정(`Loot.cs`의 판정식)은 동일하게 적용된다 |
| `LOA_s1_multi_client_neighbor_plan.md` | s3는 Release에서도 `OverlapLogin = true`다. M5의 결정과 이 문서의 결정을 하나로 맞춘다 |
| `LOA_s1_exchange_implementation_plan.md` | 3장의 패킷 관찰 절차가 콘솔 `RecvData`를 쓴다. M2로 끄면 `@tap`을 쓰거나 `#if DEBUG`로 남긴다 |
| `LOA_s1_sound_toggle_bug_fix_plan.md` | `Village2Ticket.Use`가 켜지면 `LoadPlayer(false)`를 부르는 티켓이 하나 더 생긴다. 같은 증상이 새벽의마을 티켓에서도 난다. 수정 방법은 동일 |
| `LOA_s1_class_balance_plan.md`, `monster_ranged_spell`, `neighbor_exemption_item`, `summon_system` | 대상 파일(`Spell.cs`, `Monster.cs`, `Player.cs`)이 s1·s3 동일하다. 영향 없음 |

가이드 08장 색인에는 이 문서를 아직 추가하지 않았다.

---

## 8. 확인하지 못한 것

- **s3 운영 DB.** 저장소의 `lastking.sql`은 두 폴더가 같은 파일이고 3번째 마을 행과 이벤트 몬스터 행이 없다. s3가 실제로 어떤 DB로 돌았는지는 알 수 없다(M7, C4).
- **s3 저장 데이터.** `LKDB\` 폴더는 저장소에 없다. 저장 포맷(컬럼 수)은 `BinarySave.cs`가 같으므로 호환되지만 실제 파일로 확인하지는 않았다.
- **클라이언트 동작.** 채팅에 개행을 넣을 수 있는지(B2), 조작 패킷 없이 B12·B13·B19가 가능한지는 클라이언트 소스가 없어 알 수 없다.
- **경합 항목의 실제 빈도.** [경합]으로 표시한 것은 코드상 가능하다는 뜻이다. 접속자 수가 적으면 드물다.
- **빌드.** 이 문서의 변경 코드는 컴파일해 보지 않았다.
- **점검 범위.** 직접 읽은 파일: `Server.cs`, `Connection.cs`, `BinarySave.cs`, `BroadcastServer.cs`, `net/Stream.cs`, `io/IOClient.cs`, `io/IOThread.cs`, `model/PlayerHandler.cs`와 `World.cs`·`Player.cs`·`Map2.cs`·`Portal.cs`·`GameData.cs`의 관련 부분. `IOClientChat.cs`, `Player.cs`, `World.cs`, `WorldTimer.cs`, `Spawner.cs`, `CombatHandler2.cs`, `Monster.cs`, `Item.cs`, `Spell.cs`, NPC 스크립트 일부는 보조 점검으로 전부 읽게 한 뒤, 6.1·6.2절에 올린 항목의 코드를 다시 대조했다. `Packets.cs`, `PacketReader/Writer.cs`, `Map2.cs` 전체, `web/`, 개별 마법·아이템·몬스터 스크립트 대부분은 점검하지 않았다.
