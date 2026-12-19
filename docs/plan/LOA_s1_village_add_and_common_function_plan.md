# LOA_s1 마을 추가 방법과 마을 생성 공용화 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj). s3의 `script/`를 복사해 넣은 뒤의 상태를 기준으로 한다.
- 작성 기준: 2026-11-24 시점의 소스와 `lastking.sql`(s1·s3 동일 파일). 라인 번호는 LOA_s1 기준이며 수정이 진행되면 어긋난다.
- 이 문서의 코드와 SQL은 **컴파일·실행해 보지 않은 초안**이다. 적용 전에 DB를 백업하고 테스트 DB에서 먼저 돌릴 것.
- 파일 인코딩: UTF-8 with BOM 유지. 새 `.cs` 파일은 `LKCamelot.csproj`에 `<Compile Include>`로 등록해야 빌드된다.

---

## 0. 요약

- 마을은 "채널"이다. `Settings.VillageName`의 순서가 채널 번호(0, 1, 2…)이고, 맵·포탈·NPC·몬스터·유저 목록이 전부 이 개수만큼 따로 만들어진다.
- **NPC와 몬스터 코드는 이미 마을 수만큼 자동 반복된다.** 마을을 추가할 때 코드 덩어리를 복사할 필요는 없다.
- 지금 손이 가는 곳은 코드가 아니라 다음 네 가지다.
  1. DB에 마을 전용 행 50개(맵 12 + 포탈 19 + 이동 명령 19)
  2. `Settings.cs`에 이름을 두 번 적기(`VillageName`, `NOPK`)
  3. 마을 티켓 클래스 1개 + csproj 등록
  4. 티켓을 파는 상점 목록(`Boy.cs`)
- 공용화(2부)를 하면 **`Settings.VillageName`에 이름 한 줄**만 넣으면 1·2·4가 자동으로 처리되고, 3은 10줄짜리 클래스 하나로 줄어든다.
- `createVillage("창공의땅")` 같은 호출 형태로는 만들지 않는다. 이유는 2.1에 적었다. 이름 목록의 한 줄이 그 호출과 같은 역할을 한다.
- 마을 수에는 실질 상한이 있다. 몬스터 번호 대역 기준 약 20개이고, 표지판 클릭 문제까지 보면 그보다 훨씬 적게 잡아야 한다(3장).

---

## 1부. 지금 구조에서 마을 추가하는 방법 (수동)

아래는 3번째 마을 "새벽의마을"(채널 2)을 추가하는 경우다. 4번째 이후는 숫자와 이름만 바꾼다.

### 1.1 이름 규칙

- 쉼표(`,`)는 쓸 수 없다. 마을 맵 이름이 `"마을이름,32"` 형식이고 `Split(',')[0]`으로 마을 이름을 잘라 쓴다(`IOClient.cs:1226`, `IOClientChat.cs:1422` 등). 저장 파일도 쉼표 구분이다.
- 공백은 넣지 않는 것을 권장한다. 기존 이름은 전부 공백이 없다(`신비의땅`, `약속의땅`). 공백이 실제로 무엇을 깨뜨리는지는 확인하지 않았다. `"창공의 땅"`보다 `"창공의땅"`이 안전하다.
- 목록 순서가 곧 채널 번호다. **기존 마을 앞이나 중간에 끼워 넣지 말고 맨 뒤에 추가**한다. 중간에 넣으면 DB의 `VilgNum`과 티켓 클래스의 채널 번호가 전부 밀린다.

### 1.2 `Settings.cs`

`Settings.cs:135` `VillageName`과 `Settings.cs:151` `NOPK` 두 곳에서 주석을 푼다.

```csharp
public static HashSet<string> VillageName = new HashSet<string>()
{
    "영혼의마을",
    "정령의마을",
    "새벽의마을",      // 추가
};

public static HashSet<string> NOPK = new HashSet<string>()
{
    "휴게실",
    "영혼의마을",
    "정령의마을",
    "새벽의마을",      // 추가. 빠뜨리면 그 마을에서 PK 방지 판정이 달라진다
    ...
};
```

`NOPK`를 실제로 읽는 곳은 `IOClientChat.cs:1513`과 `CastHandler.cs:102` 두 군데다.

### 1.3 DB

`lastking.sql` 기준 현재 상태다.

| 테이블 | 공용(`VilgNum=-1`) | 마을 0 | 마을 1 | 마을 2 | 마을 3 이후 |
|---|---|---|---|---|---|
| `mapmaster` | 115 | 12 | 12 | **없음** | 없음 |
| `portalmaster` | 181 | 19 | 19 | 19행 있으나 `DC_YN='TRUE'`(비활성) | 없음 |
| `gotocmd` | 34 | 19 | 19 | **없음** | 없음 |
| `vilagemaster` | 0~11번 행이 이미 있음(이름 미리 채워짐) | | | | |

- 마을 0과 마을 1의 행은 마을 이름만 다르고 내용이 같다. 예외는 `gotocmd`의 `alias` 한 줄로, 마을 1만 좌표가 `18,18`이다(마을 0은 `92,154`). 오타로 보이므로 **마을 0을 원본으로 복사**한다.
- 서버는 `DC_YN='FALSE'`인 행만 읽는다(`Map2.cs:89`, `Portal.cs:57`). `'TRUE'`가 "삭제됨"이다.
- `vilagemaster`는 서버 코드가 읽지 않는다. 다만 `gotocmd.VilgNum`이 이 테이블을 외래키로 참조하므로 해당 번호의 행은 있어야 한다. 0~11번은 이미 있다. 새 이름을 쓸 거라면 이름만 맞춰 둔다.
- `gotocmd.Map`은 `mapmaster.MAPNAME`을 외래키로 참조한다. **`mapmaster`를 먼저** 넣어야 한다.
- `mapmaster.IDX`는 자동 증가가 아니다. 현재 최댓값은 142다.

```sql
-- 변수만 바꿔서 재사용
SET @n    := 2;               -- 새 마을의 채널 번호
SET @name := '새벽의마을';     -- 새 마을 이름
SET @src  := '영혼의마을';     -- 원본(마을 0) 이름

-- (0) vilagemaster: 번호가 없으면 넣고, 있으면 이름만 맞춘다
INSERT INTO vilagemaster (IDX, NAME, isOpen) VALUES (@n, @name, 'FALSE')
  ON DUPLICATE KEY UPDATE NAME = @name;

-- (1) 맵 12행
SET @base := (SELECT MAX(IDX) FROM mapmaster);
INSERT INTO mapmaster
  (IDX, VilgNum, MAPNAME, FILENAME, Fog, Sound, LimitLevel, isPK, isOpen, WorldTime, isLegend, DC_YN)
SELECT (@base := @base + 1), @n, REPLACE(MAPNAME, @src, @name),
       FILENAME, Fog, Sound, LimitLevel, isPK, isOpen, WorldTime, isLegend, 'FALSE'
FROM mapmaster WHERE VilgNum = 0 AND DC_YN = 'FALSE' ORDER BY IDX;

-- (2) 포탈 19행
--   마을 2는 행이 이미 있으므로 켜기만 한다
UPDATE portalmaster SET DC_YN = 'FALSE' WHERE VilgNum = 2;
--   마을 3 이후는 복사한다 (마을 2에는 실행하지 말 것. 포탈이 두 벌이 된다)
-- INSERT INTO portalmaster
--   (VilgNum, From_MAP, From_LocX, From_LocY, To_MAP, To_LocX, To_LocY, DC_YN)
-- SELECT @n, REPLACE(From_MAP, @src, @name), From_LocX, From_LocY,
--        REPLACE(To_MAP, @src, @name), To_LocX, To_LocY, 'FALSE'
-- FROM portalmaster WHERE VilgNum = 0 AND DC_YN = 'FALSE';

-- (3) 이동 명령 19행
INSERT INTO gotocmd (VilgNum, GoName, Map, LocX, LocY)
SELECT @n, GoName, REPLACE(Map, @src, @name), LocX, LocY
FROM gotocmd WHERE VilgNum = 0;

-- 확인: 12 / 19 / 19가 나와야 한다
SELECT COUNT(*) FROM mapmaster    WHERE VilgNum = @n AND DC_YN = 'FALSE';
SELECT COUNT(*) FROM portalmaster WHERE VilgNum = @n AND DC_YN = 'FALSE';
SELECT COUNT(*) FROM gotocmd      WHERE VilgNum = @n;
```

주의: DB에 행을 넣고 `Settings.VillageName`에는 이름을 안 넣으면 서버가 기동 중에 죽는다. `FullMaps[vilgNum]`이 배열 범위를 벗어나기 때문이다(`Map2.cs:105`, `Portal.cs:76`, `Portal.cs:565` 부근). **DB와 `Settings.cs`는 반드시 같이 바꾼다.** 2부의 공용화는 이 문제도 같이 막는다.

### 1.4 마을 티켓

마을 이동 티켓은 마을마다 클래스가 따로 있다(`script/item/misc/Village0Ticket.cs`, `Village1Ticket.cs`, `Village2Ticket.cs`). 저장된 아이템은 클래스 이름으로 복원되므로(`BinarySave.cs:361`, `443`) 클래스 하나로 합칠 수 없다.

- 마을 2: `Village2Ticket.cs`가 이미 있고 csproj에도 등록돼 있다. 할 일 없다.
- 마을 3 이후: `Village2Ticket.cs`를 복사해 `Village3Ticket.cs`로 만들고, 클래스 이름과 생성자 이름 2곳, `int Channel = 3;`을 바꾼 뒤 csproj에 등록한다.
- 상점 목록 `script/npc/npcs/Boy.cs:45-47`에 `new script.item.Village3Ticket(1),`을 추가한다.

현재 상태의 문제 하나: 마을이 2개인데 `Boy.cs`는 이미 `Village2Ticket`을 팔고 있다. 이 티켓을 쓰면 `PlayerHandler.add[2]`에 접근하게 되어 범위 초과가 난다. 마을 2를 추가하면 해소되고, 추가하지 않을 거라면 `Boy.cs:47` 줄을 주석 처리해야 한다. (병합 계획서 C2 항목과 같은 내용이다.)

### 1.5 코드에서 손댈 필요가 없는 것

아래는 전부 `Settings.VillageName.Count`만큼 자동으로 돈다.

| 대상 | 위치 | 마을당 양 |
|---|---|---|
| NPC·표지판 | `model/World/Spawner.cs:20-61` `NPCSpawn()` | NPC 17, 표지판 17 |
| 몬스터 | `script/monster/SpawnerMonster.cs:14` `Spawn()` | 약 3,000마리 (s3 기준 `AddMonster` 251줄) |
| 몬스터 AI 스레드 | `Server.cs:158-166` | 스레드 1개 |
| 유저 목록 | `PlayerHandler.cs:14` | 사전 1개 |
| 조약돌 리젠·아론 안내 방송 등 | `Timer/WorldTimer.cs:45`, `124`, `159`, `321`, `365` | |
| 맵 가장자리 자동 이동 | `IOClient.cs:1226-1256` | |

유저의 채널은 저장되지 않고 접속 정보를 읽을 때마다 무작위로 정해진다(`Player.cs:2043`, `2141`). 마을을 추가하면 재시작 후 기존 유저도 새 마을에 배정될 수 있다. 이건 지금도 같은 동작이다.

### 1.6 검증

1. 서버 기동 로그에 예외 없이 `Loaded N Monsters.`가 찍히는지, 숫자가 마을 수에 비례해 늘었는지 확인.
2. 관리 화면의 마을 수 표시(`MainForm.cs:135`)가 맞는지 확인.
3. 새 마을 티켓으로 이동 → 마을 맵이 뜨는지, NPC 17명과 표지판이 보이는지.
4. 새 마을에서 `@이동 마을`, `@이동 아론` 등 이동 명령이 되는지(`gotocmd`).
5. 마을 맵에서 시약상·대장간·휴게실·Biggun1·스켈1·Weakly1·ItemVillage·터 포탈을 왕복(`portalmaster` 19행).
6. 마을 맵 가장자리로 걸어가 옆 맵(21~53)으로 넘어가는지(`mapmaster` 12행).
7. 새 마을 안에서 PK가 막히는지(`NOPK`).

---

## 2부. 공용화: 이름 한 줄로 마을 추가

### 2.1 설계 방향

목표는 "마을 추가 = `Settings.VillageName`에 이름 한 줄"이다.

`Village.Create("창공의땅")`처럼 호출하는 형태를 택하지 않는 이유는 다음과 같다.

- 유저 목록·맵·포탈·NPC·몬스터 배열이 전부 기동 시점에 `VillageName.Count` 크기로 한 번에 잡힌다. `PlayerHandler.add`는 필드 초기화 식에서 바로 크기를 읽는다(`PlayerHandler.cs:14`).
- 호출 형태로 만들면 "이 호출들이 그 배열들보다 반드시 먼저 실행돼야 한다"는 순서 조건이 새로 생긴다. 어기면 배열 범위 초과로 죽는다.
- 이름 목록은 이미 그 조건을 만족하는 유일한 장소다. 여기에 한 줄 넣는 것이 호출 한 줄과 수고가 같고 위험은 없다.

그래서 구조는 이렇게 한다.

- 이름 등록: `Settings.VillageName` 한 줄 (기존 그대로)
- 나머지 전부: 새 파일 `model/World/Village.cs`의 공용 함수가 채널 번호를 받아 처리

| 지금 손으로 하는 일 | 공용화 후 |
|---|---|
| DB 50행 복사 | 로더가 마을 0의 행을 원본으로 삼아 자동 전개. DB 작업 없음 |
| `NOPK`에 이름 추가 | `Village.IsNoPk()`가 마을 이름을 자동 포함 |
| 티켓 클래스 복사(약 50줄) | 공용 부모 클래스 + 마을당 10줄 |
| `Boy.cs` 상점 목록 수정 | 마을 수만큼 자동 구성 |
| NPC·몬스터 | 지금도 자동. `SpawnNpcs(채널)`로 옮겨 정리만 함 |

### 2.2 작업 V1: `VillageName`을 `List<string>`으로

`Settings.cs:135`

```csharp
// 변경 전
public static HashSet<string> VillageName = new HashSet<string>()
// 변경 후
public static List<string> VillageName = new List<string>()
```

- 지금은 `HashSet`에 `ElementAt(i)`로 순번 접근을 한다. 넣은 순서대로 나오긴 하지만 `HashSet`이 보장하는 동작은 아니다. 채널 번호가 순서에 의존하므로 `List`가 맞다.
- 기존 호출(`.Count`, `.Count()`, `.Contains()`, `.ElementAt()`)은 `List`에서도 그대로 컴파일된다. 호출부 수정은 필요 없다.

### 2.3 작업 V2: `model/World/Village.cs` 신규

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace LKCamelot.model
{
    /// <summary>마을(채널) 하나를 만드는 데 필요한 공용 함수 모음.</summary>
    public static class Village
    {
        /// <summary>DB에서 원본으로 쓰는 마을. 이 마을의 행을 다른 마을에 복사해 쓴다.</summary>
        public const int TemplateChannel = 0;

        public static int Count { get { return Settings.VillageName.Count; } }

        public static string NameOf(int channel) { return Settings.VillageName[channel]; }

        /// <summary>"32" → "창공의땅,32"</summary>
        public static string MapOf(int channel, string index) { return NameOf(channel) + "," + index; }

        /// <summary>
        /// 원본 마을의 맵 이름을 해당 채널의 맵 이름으로 바꾼다.
        /// "영혼의마을,32" → "창공의땅,32". 마을 맵이 아니면("대장간" 등) 그대로 돌려준다.
        /// </summary>
        public static string Localize(string map, int channel)
        {
            string src = NameOf(TemplateChannel);
            if (map == src) return NameOf(channel);
            if (map.StartsWith(src + ",")) return NameOf(channel) + map.Substring(src.Length);
            return map;
        }

        /// <summary>PK 금지 맵인지. 마을 이름은 NOPK에 따로 적지 않아도 포함된다.</summary>
        public static bool IsNoPk(string mapPrefix)
        {
            return Settings.NOPK.Contains(mapPrefix) || Settings.VillageName.Contains(mapPrefix);
        }

        /// <summary>마을 하나의 NPC와 표지판을 만든다. (2.6)</summary>
        public static void SpawnNpcs(int channel) { /* 2.6 참고 */ }
    }
}
```

csproj에 등록:

```xml
<Compile Include="model\World\Village.cs" />
```

### 2.4 작업 V3: DB 원본 자동 전개 (핵심)

세 로더를 같은 규칙으로 바꾼다.

- `VilgNum = -1`: 전 마을 공용 (기존과 동일)
- `VilgNum = N`이고 그 마을이 목록에 있음: 그 마을 전용 (기존과 동일)
- `VilgNum = N`인데 목록에 없는 마을: **무시** (지금은 서버가 죽는다)
- 전용 행이 하나도 없는 마을: **마을 0의 행을 이름만 바꿔 복사** (신규)

이렇게 하면 기존 마을 0·1은 지금과 완전히 같게 동작하고, 새 마을만 원본을 따라간다. 특정 마을만 다르게 만들고 싶으면 그 마을 번호로 DB에 행을 넣으면 된다.

#### `Map.FullMapsLoad` (`model/World/Map2.cs:96-106`)

```csharp
// 변경 후
var template = new List<DataRow>();
var hasOwn = new bool[Village.Count];

foreach (DataRow d in MapData.Tables["Map"].Rows)
{
    int vilgNum = Convert.ToInt32(d["VilgNum"]);
    if (vilgNum == -1)
    {
        for (int i = 0; i < Village.Count; i++)
            FullMaps[i].Add(d["MAPNAME"].ToString(), NewAttr(d));
        continue;
    }

    if (vilgNum == Village.TemplateChannel)
        template.Add(d);

    if (vilgNum < 0 || vilgNum >= Village.Count)
        continue;                                   // 목록에 없는 마을의 행은 무시

    FullMaps[vilgNum].Add(d["MAPNAME"].ToString(), NewAttr(d));
    hasOwn[vilgNum] = true;
}

for (int i = 0; i < Village.Count; i++)
{
    if (hasOwn[i]) continue;
    foreach (DataRow d in template)
        FullMaps[i].Add(Village.Localize(d["MAPNAME"].ToString(), i), NewAttr(d));
}
```

```csharp
// 같은 클래스에 추가. 기존에 두 번 반복되던 생성식을 한 곳으로
static MapAttribute NewAttr(DataRow d)
{
    return new MapAttribute(d["FILENAME"], d["Fog"], d["Sound"], d["WorldTime"],
                            d["LimitLevel"], d["isOpen"], d["isPK"], d["isLegend"]);
}
```

#### `Portal.PortalLoad` (`script/map/Portal.cs:64-77`)

같은 구조다. 복사할 때 출발 맵과 도착 맵을 **둘 다** `Localize`한다.

```csharp
for (int i = 0; i < Village.Count; i++)
{
    if (hasOwn[i]) continue;
    foreach (DataRow d in template)
    {
        Point2D from = new Point2D(Convert.ToInt32(d["From_LocX"]), Convert.ToInt32(d["From_LocY"]));
        Point2D to   = new Point2D(Convert.ToInt32(d["To_LocX"]),   Convert.ToInt32(d["To_LocY"]));
        Portals[i].Add(new InnerMap(Village.NameOf(i),
            Village.Localize(d["From_MAP"].ToString(), i),
            Village.Localize(d["To_MAP"].ToString(), i), from, to));
    }
}
```

마을 2의 포탈 19행은 `DC_YN='TRUE'`라서 쿼리에서 걸러진다. 따라서 "전용 행 없음"으로 판정되어 원본이 적용된다. DB를 건드릴 필요가 없다.

#### `GotoCmd.GotoCmdLoad` (`script/map/Portal.cs:551-568`)

```csharp
for (int i = 0; i < Village.Count; i++)
{
    if (hasOwn[i]) continue;
    foreach (DataRow d in template)
        Gotocmd[i].Add(new GotoInfo(i, d["GoName"],
            Village.Localize(d["Map"].ToString(), i), d["LocX"], d["LocY"]));
}
```

참고: `Portal.cs`는 `script/` 아래에 있어서 s3 `script/`를 복사하면 덮어써진다. s1과 s3의 `Portal.cs` 로더 부분은 같으므로 **s3 복사를 먼저 끝낸 뒤** 이 작업을 한다.

GM의 맵 재로드 명령(`IOClientChat.cs:197-198`)은 같은 로더를 다시 부르므로 따로 손댈 것이 없다.

### 2.5 작업 V4: `NOPK` 자동 포함

두 곳의 판정을 공용 함수로 바꾼다.

```csharp
// IOClientChat.cs:1513
// 변경 전
else if (play == null || !Settings.NOPK.Contains(play.Map.Split(',')[0]))
// 변경 후
else if (play == null || !Village.IsNoPk(play.Map.Split(',')[0]))

// CastHandler.cs:102
// 변경 전
if (playcaston.Key != null && !(Settings.NOPK.Contains(player.Map.Split(',')[0])) )
// 변경 후
if (playcaston.Key != null && !Village.IsNoPk(player.Map.Split(',')[0]))
```

그 다음 `Settings.NOPK`에서 마을 이름 줄을 지운다. 남는 것은 `휴게실`, `대장간`, `시약상`, `초보`, `교환`이다. 지우지 않아도 동작은 같다.

### 2.6 작업 V5: NPC 생성을 `Village.SpawnNpcs`로 이동

`Spawner.cs:24-60`의 루프 본문(37줄)을 그대로 `Village.SpawnNpcs(int i)`로 옮긴다. 내용은 바꾸지 않는다.

```csharp
// Spawner.cs NPCSpawn() 변경 후
for (int i = 0; i < Settings.VillageName.Count(); i++)
{
    World.NewNpcs[i] = new System.Collections.Concurrent.ConcurrentDictionary<int, script.npc.BaseNPC>();
    Village.SpawnNpcs(i);
}
```

- `NPCSerial`은 `static int`(비공개)라서 `Village`에서 쓰려면 `public static`으로 바꾼다. `SignSerial`은 이미 공개다.
- **생성 순서를 바꾸지 않는다.** 번호가 순서대로 매겨지므로 줄 순서가 바뀌면 NPC 번호가 달라진다.
- 본문의 `Settings.VillageName.ElementAt(i) + ",32"`는 `Village.MapOf(i, "32")`로 줄일 수 있다. 선택 사항이다.

이 작업은 동작을 바꾸지 않는 정리다. 마을마다 NPC 구성을 다르게 하고 싶어질 때 `SpawnNpcs` 안에서 `if (channel == 2)`처럼 분기할 자리를 만들어 두는 의미가 있다.

**몬스터 쪽(`SpawnerMonster.cs`)은 건드리지 않는 것을 권장한다.** 이미 마을 루프 하나로 되어 있고, `script/` 폴더라 s3에서 통째로 복사해 오는 파일이다. 여기를 고치면 다음에 s3 것을 다시 가져올 때 충돌한다.

### 2.7 작업 V6: 티켓 공용 부모 클래스

새 파일 `script/item/misc/VillageTicketBase.cs` (csproj 등록 필요). `Use` 본문은 기존 `Village2Ticket.Use`를 그대로 옮긴다.

```csharp
namespace LKCamelot.script.item
{
    public abstract class VillageTicketBase : Item
    {
        protected abstract int Channel { get; }

        public override string Name
        {
            get { return Channel < Village.Count ? Village.NameOf(Channel) + " 티켓" : "사용할 수 없는 티켓"; }
        }
        public override ulong BuyPrice { get { return 100; } }

        protected VillageTicketBase() : base(26) { }
        protected VillageTicketBase(Serial serial) : base(serial) { m_ItemID = 26; }

        public override void Use(Player player)
        {
            if (Channel >= Village.Count)      // 없는 마을로는 이동 금지 (지금은 범위 초과로 예외)
                return;

            // 이하 기존 Village2Ticket.Use 본문 그대로
        }
    }
}
```

마을별 클래스는 이렇게 줄어든다. **클래스 이름은 바꾸지 않는다.** 바꾸면 이미 저장된 티켓이 복원되지 않는다.

```csharp
public class Village3Ticket : VillageTicketBase
{
    protected override int Channel { get { return 3; } }
    public Village3Ticket() : base() { }
    public Village3Ticket(Serial serial) : base(serial) { }
}
```

`Boy.cs:45-47`의 상점 목록은 마을 수만큼 자동으로 만든다. 목록의 자료형은 `Boy.cs`를 열어 맞춰야 한다. 아래는 방식만 보인 것이다.

```csharp
for (int i = 0; i < Village.Count; i++)
{
    Type t = Type.GetType("LKCamelot.script.item.Village" + i + "Ticket");
    if (t != null)
        list.Add((script.item.Item)Activator.CreateInstance(t, (model.Serial)1));
}
```

티켓 클래스를 만들지 않은 마을은 상점에 안 나올 뿐 오류는 나지 않는다. 그 마을에는 무작위 이동 티켓(`티켓.cs`)이나 접속 시 무작위 배정으로만 들어갈 수 있다.

### 2.8 공용화 후 마을 추가 절차

1. `Settings.VillageName` 맨 뒤에 이름 한 줄 추가.
2. (그 마을로 가는 전용 티켓을 팔 거라면) `VillageNTicket` 10줄짜리 클래스 추가 + csproj 등록.
3. 빌드 후 1.6의 검증 수행.

DB 작업은 없다.

### 2.9 작업 순서

| 순서 | 작업 | 동작 변화 | 비고 |
|---|---|---|---|
| 0 | s3 `script/` 복사 완료 | | `Portal.cs`, `Boy.cs`, 티켓이 덮어써지므로 먼저 |
| 1 | V1 `List<string>` | 없음 | |
| 2 | V2 `Village.cs` 추가 | 없음 | |
| 3 | V3 로더 3곳 | 마을 0·1은 없음. 목록에 없는 마을의 DB 행으로 죽던 문제 해소 | **여기서 마을 2개인 채로 한 번 기동해 기존과 같은지 확인** |
| 4 | V4 `NOPK` | 없음 | |
| 5 | V5 NPC 이동 | 없음 | |
| 6 | V6 티켓 | 없는 마을 티켓 사용 시 예외 → 무시 | |
| 7 | 마을 이름 한 줄 추가 | 마을 3개 | 1.6 검증 |

3번 뒤의 중간 확인이 중요하다. 마을을 늘리기 전에 "아무것도 달라지지 않았다"를 먼저 확인해야 이후 문제가 생겼을 때 원인을 좁힐 수 있다.

---

## 3. 마을 수의 한도

마을별 한도는 없고, 전 마을이 번호 대역 하나를 나눠 쓴다. 공용화를 해도 이 한도는 그대로다.

| 종류 | 시작 번호 | 마을당 소비 | 걸리는 지점 |
|---|---|---|---|
| NPC | 1 | 17 | |
| 표지판 (+길드 게시판) | 100 | 17 (+길드당 1) | 256번부터는 1바이트를 넘는다 |
| 몬스터 | 300 | 약 3,000 | 65,536에서 캐릭터 번호 대역과 겹친다 |
| 캐릭터·마법 이펙트 | 65,536 | | |

- **몬스터**: 300~65,535를 전 마을이 나눠 쓴다. 약 20개 마을에서 찬다. GM `#몹소환`도 같은 카운터를 쓰고 재시작 전까지 회수되지 않는다.
- **표지판**: NPC 클릭 패킷(0x45)은 대상 번호를 1바이트로 읽는다(`IOClient.cs:858`). 표지판 번호는 `100 + 17 × 채널`부터 시작하므로 **10번째 마을(채널 9)부터 표지판 번호가 255를 넘는다.** 길드 게시판은 마을 표지판 뒤 번호를 이어 받으므로 마을이 늘수록 여유가 17개씩 줄어든다(마을 2개: 134번부터, 5개: 185번부터). 255를 넘은 표지판이 실제로 어떻게 동작하는지는 확인하지 않았다.
- **부하**: 마을 하나당 몬스터 약 3,000마리와 AI 스레드 1개가 늘고, 기동 시간도 그만큼 길어진다.

판단: 번호 체계를 손대지 않는다면 **5~6개 정도까지**를 안전선으로 본다. 그 이상이 필요하면 마을마다 번호 구간을 따로 떼어 주는 작업이 선행돼야 한다. 이 문서의 범위에는 넣지 않았다.

---

## 4. 확인하지 못한 것

- 이 문서의 C# 코드와 SQL은 실행해 보지 않았다.
- 클라이언트가 모르는 마을 이름을 받았을 때의 동작. 마을 이름이 클라이언트 화면에 어떻게 쓰이는지 확인할 클라이언트 소스가 없다. 맵 파일은 기존 마을과 같은 `21.map`~`53.map`을 쓰므로 맵 표시 자체는 같을 것으로 보지만 추정이다.
- 마을 이름에 공백이 들어갔을 때 깨지는 곳이 있는지.
- `Map.ObjInit()`, `Map.MapInit1()`(`Server.cs:101-102`)이 맵 이름에 의존하는지. 파일 이름 기준이라면 영향이 없다. 로더 수정 후 기동 로그의 `MapLoad : N` 값이 수정 전과 같은지 확인할 것.
- 저장된 캐릭터의 맵 이름이 `"영혼의마을,32"`인데 재접속 때 다른 채널에 배정된 경우의 처리. 지금 마을 2개에서도 생기는 상황이라 기존 처리가 있을 것으로 보지만 따라가 보지 않았다.
- 길드 게시판 번호가 255를 넘었을 때의 동작(3장).
