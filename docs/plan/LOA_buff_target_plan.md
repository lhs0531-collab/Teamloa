# 대상 지정 버프의 대상 찾기 개선 계획 (발밑 시전 불편 · 다른 맵 유저 오지정)

- 대상 프로젝트: `D:\이현상\C#\teamloa\Teamloa` (LKCamelot.csproj, C#)
- 작성 기준: 2026-11-27 시점의 소스(브랜치 `perf/feature-improvement`). 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 수정 지시만 담는다. 클라이언트가 어떤 값을 보내는지는 서버 소스로 확인할 수 없어, 해당 부분은 추정으로 표시했다.
- 변경 코드는 **컴파일·실행해 보지 않았다.**
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 진행 상황 (2026-11-27 갱신)

정책이 정해져 B1·B2를 구현했다. 빌드(Release/Debug)는 통과했고 **서버 실행 테스트는 하지 않았다.** 커밋 전이다.

확정된 정책:
- 아무 곳이나 누르면 **시전자 자신**에게 건다(매직실드 등 자기 버프와 같은 사용감).
- 다른 유저의 **몸통**을 누르면 그 유저에게 건다.

구현이 아래 계획과 달라진 점:
- 대상을 못 찾았을 때 실패 안내를 띄우는 대신 자신에게 건다. 따라서 "대상을 찾을 수 없습니다" 안내는 없다.
- 허용 범위는 대칭 1칸이 아니라 몸통 모양에 맞춘 비대칭이다. 상대의 발밑 칸 기준으로 좌우 1칸, 위 2칸, 아래 1칸(`Settings.BuffTargetRangeX/Up/Down`).
- 이 범위는 "캐릭터 그림이 발밑 칸보다 위로 그려진다"는 가정으로 잡은 값이다. 5.1의 패킷 관찰이나 실제 테스트로 맞는지 확인하고 숫자를 조정한다.
- 시전 거리 제한(결정 3)과 플러스힐(결정 4)은 손대지 않았다.

---

## 0. 요약

| 항목 | 내용 |
|---|---|
| 증상 | 다른 유저에게 버프를 줄 때 상대의 발밑(서 있는 칸)을 정확히 눌러야만 걸린다 |
| 원인 | 대상 찾기 함수가 좌표를 **정확히 같은 칸**으로만 비교한다 |
| 함께 발견된 버그 | 좌표 비교가 맵을 보지 않아, 다른 맵에서 같은 좌표에 서 있는 유저가 대상으로 잡힐 수 있다 |
| 수정 범위 | `script/spells/base/Spell.cs`의 함수 하나 + 버프 마법 3~4개 파일 |
| 시작 전에 정할 것 | 허용 범위(1칸/2칸), 대상이 없을 때 자신에게 걸지 여부, 시전 거리 제한 (4장) |

---

## 1. 코드에서 확인된 사실

### 1.1 마법 패킷 처리 — `io/IOClient.cs:826-833`
```csharp
// 타겟 or 좌표
case 0x18:
case 0x3D:
    castonid = p.ReadInt32();
    castx = p.ReadInt16();
    casty = p.ReadInt16();
    castspell.UseSpell(player, castonid, castx, casty);
    return;
```
- 클라이언트는 대상 시리얼(`castonid`)과 누른 좌표(`castx`, `casty`)를 함께 보낸다.
- 서버는 받은 값을 검증 없이 마법의 `UseSpell`로 넘긴다.
- 마나는 이보다 앞에서 이미 차감된다. 대상을 못 찾아 실패해도 마나는 소모된다.

### 1.2 대상 찾기 함수 — `script/spells/base/Spell.cs:241-249`
```csharp
protected Player SerialPlayerTarget(int Channel, int castonid)
{
    return PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && xe.Value.m_Serial == castonid).FirstOrDefault().Value;
}
protected Player SerialPlayerTarget(int Channel, int castonid, int x, int y)
{
    return PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && 
                                                                (xe.Value.m_Serial == castonid || (xe.Value.Loc.X == x && xe.Value.Loc.Y == y))).FirstOrDefault().Value;
}
```
좌표를 받는 두 번째 함수가 버프에 쓰인다. 대상으로 인정되는 조건은 둘 중 하나다.
- 시리얼이 같다.
- 좌표가 그 유저가 서 있는 칸과 **정확히** 같다.

확인된 문제:
1. **오차 허용이 없다.** 한 칸이라도 어긋나면 대상을 찾지 못한다.
2. **맵을 비교하지 않는다.** 검색 대상이 "같은 채널의 접속자 전체"다. 다른 맵에 있는 유저가 같은 좌표에 서 있으면 조건에 맞는다.
3. **여럿이 맞으면 목록에서 먼저 나온 한 명이 선택된다.** 시리얼이 맞는 유저와 좌표가 맞는 다른 유저가 함께 있을 때 시리얼 쪽이 우선한다는 보장이 없다.
4. **거리 제한이 없다.**

### 1.3 이 함수를 쓰는 마법

| 마법 | 직업 | 파일 | 대상 찾기 |
|---|---|---|---|
| WAKONDA (와콘다) | 샤먼 | `script/spells/shaman/Wakonda.cs:50-62` | 시리얼 또는 좌표 |
| BUTTERFLY (버터플라이) | 위저드 | `script/spells/wizard/Butterfly.cs:50-62` | 시리얼 또는 좌표 |
| SILVER SCREEN (실버스크린) | 위저드 | `script/spells/wizard/SilverScreen.cs:53-65` | 시리얼 또는 좌표 |
| FIREFLY | 위저드 | `script/spells/wizard/--Firefly.cs:49-55` | 시리얼 또는 좌표 (파일명에 `--` 표시, 완성 여부 미확인) |

세 마법의 `UseSpell`은 구조가 같다.
```csharp
public override void UseSpell(model.Player player, int castonid, short castx, short casty)
{
    var Target = SerialPlayerTarget(player.m_Channel, castonid, castx, casty);

    if (Target != null)
    {
        if (!Target.AddBuff(this))
            player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다", this.Name)).Compile());
        else
            Target.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 사용하였습니다.", this.Name)).Compile());
    }
    World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicMotion(player).Compile()));
}
```
- 대상을 못 찾으면(`Target == null`) 아무 안내 없이 시전 동작만 나온다.
- 성공 안내는 **대상에게만** 간다. 시전자는 성공했는지 알 수 없다.
- "대상을 못 찾으면 시전자 자신에게 건다"는 처리는 없다.

### 1.4 같은 계열인데 방식이 다른 마법 (참고)

| 마법 | 파일 | 대상 찾기 |
|---|---|---|
| PLUS HEAL | `script/spells/common/PlusHeal.cs:40-63` | 시리얼만. 시리얼이 0이면 실패 안내 |
| FREEZING | `script/spells/wizard/Freezing.cs` | 시리얼만 (+ 쌍방 대인공격 ON, PK 가능 맵, 같은 맵) |
| STONE CURSE | `script/spells/shaman/StoneCurse.cs` | 시리얼만 (위와 같음) |

자기 자신에게만 거는 버프(매직실드, 멘탈소드, 트위스터 등)는 `MagicType.Casted`라 대상 지정 자체가 없다. 이 문서의 대상이 아니다.

### 1.5 "발밑을 눌러야 한다"와 "나에게는 아무 데나 눌러도 된다"의 해석
- 발밑을 눌러야 걸린다는 것은 1.2의 두 번째 조건(좌표 정확히 일치)으로 걸리고 있다는 뜻이다. 캐릭터 그림은 서 있는 칸보다 위쪽으로 그려지므로, 몸통을 누르면 한두 칸 위의 좌표가 전송되어 어긋난다.
- 자기 자신에게는 아무 곳이나 눌러도 걸린다는 동작은 **서버 코드로 설명되지 않는다.** 빈 땅을 눌렀을 때 클라이언트가 시전자 자신의 시리얼을 실어 보내는 것으로 **추정**된다. 확인하려면 5.1의 패킷 관찰이 필요하다.

---

## 2. 수정

### B1. 버프용 대상 찾기 함수 추가 — `script/spells/base/Spell.cs`

기존 `SerialPlayerTarget` 두 개는 다른 마법이 쓰고 있으므로 그대로 두고, 아래 함수를 `SerialPlayerTarget` 바로 아래에 추가한다. `Spell.cs`에는 `System.Linq`가 이미 있다.

```csharp
/// <summary>
/// 버프 대상 찾기. 시전자와 같은 맵의 접속자만 대상으로 한다.
/// 1) 시리얼이 맞는 유저가 있으면 그 유저.
/// 2) 없으면 누른 좌표에서 tolerance칸 이내에 있는 유저 중 가장 가까운 한 명.
/// 3) 그래도 없으면 null.
/// </summary>
protected Player FindBuffTarget(Player caster, int castonid, int x, int y, int tolerance)
{
    var candidates = PlayerHandler.getSingleton().add[caster.m_Channel].Values
        .Where(xe => xe.loggedIn && xe.Map == caster.Map && xe.Loc != null)
        .ToList();

    if (castonid != 0)
    {
        var bySerial = candidates.FirstOrDefault(xe => xe.m_Serial == castonid);
        if (bySerial != null)
            return bySerial;
    }

    return candidates
        .Where(xe => Math.Abs(xe.Loc.X - x) <= tolerance && Math.Abs(xe.Loc.Y - y) <= tolerance)
        .OrderBy(xe => World.Dist2d(xe.Loc.X, xe.Loc.Y, x, y))
        .FirstOrDefault();
}
```
- `World.Dist2d(int, int, int, int)`는 `model/World/World.cs:691`에 있다.
- 같은 맵 조건이 들어가므로 1.2의 문제 2(다른 맵 유저 오지정)가 함께 해결된다.
- 시리얼을 먼저 보므로 문제 3(우선순위 불확실)이 해결된다.

허용 범위는 상수로 둔다(`Settings.cs`).
```csharp
public static int BuffTargetTolerance = 1;      // 버프 대상 좌표 허용 범위(칸). 0이면 기존처럼 정확히 같은 칸만
```

### B2. 버프 마법 3종의 `UseSpell` 교체 — `Wakonda.cs`, `Butterfly.cs`, `SilverScreen.cs`

세 파일 모두 같은 형태로 바꾼다.

**현재 코드**: 1.3의 블록.

**변경 코드**
```csharp
public override void UseSpell(model.Player player, int castonid, short castx, short casty)
{
    var Target = FindBuffTarget(player, castonid, castx, casty, Settings.BuffTargetTolerance);

    // (선택, 4장 결정 2) 대상이 없으면 시전자 자신에게 건다
    // if (Target == null)
    //     Target = player;

    if (Target == null)
    {
        player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법의 대상을 찾을 수 없습니다.", this.Name)).Compile());
    }
    else if (!Target.AddBuff(this))
    {
        player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다", this.Name)).Compile());
    }
    else
    {
        Target.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 사용하였습니다.", this.Name)).Compile());
        if (Target != player)
            player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0}님에게 {1} 마법을 사용하였습니다.", Target.Name, this.Name)).Compile());
    }
    World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicMotion(player).Compile()));
}
```
- 대상을 못 찾았을 때 시전자에게 안내가 나간다.
- 다른 유저에게 성공했을 때 시전자에게도 안내가 나간다.
- `AddBuff`가 false를 돌려주는 경우는 같은 이름의 버프가 이미 걸려 있을 때다(`model/Objects/BaseObject.cs:58-74`). 기존 동작 그대로다.

### B3. (선택) `--Firefly.cs`
같은 함수를 쓰지만 파일명에 `--` 표시가 있고 완성 여부를 확인하지 않았다. 실제로 쓰이는 마법이면 B2와 같은 방식으로 바꾼다. 쓰이지 않으면 그대로 둔다.

### B4. (선택) 실패 시 마나 환불
대상을 못 찾았을 때 마나를 돌려주려면 `UseSpell`이 성공 여부를 돌려주도록 구조를 바꿔야 한다(`io/IOClient.cs`에서 마나를 먼저 차감하기 때문). 범위가 넓어지므로 이번 계획에서는 다루지 않는다. B1·B2로 실패 자체가 크게 줄어든다.

---

## 3. 작업 순서

1. 4장의 결정 사항을 정한다.
2. (권장) 5.1의 패킷 관찰로 클라이언트가 보내는 값을 확인한다.
3. B1 (`Spell.cs`, `Settings.cs`) → 빌드.
4. B2 (세 마법 파일) → 빌드.
5. 5.2의 검증.

---

## 4. 시작 전에 정할 것

| # | 항목 | 선택지 | 비고 |
|---|---|---|---|
| 1 | 좌표 허용 범위 | 1칸 / 2칸 | 1칸이면 3×3, 2칸이면 5×5 안의 유저가 대상. 넓을수록 편하지만 사람이 몰려 있을 때 옆 사람에게 갈 수 있다. 가장 가까운 한 명을 고르므로 1칸을 권한다 |
| 2 | 대상이 없을 때 | 실패 안내 / 자신에게 건다 | 5.1에서 클라이언트가 빈 땅 클릭 시 자기 시리얼을 보내는 것이 확인되면, 자신에게 거는 처리는 필요 없다 |
| 3 | 시전 거리 제한 | 없음(현재) / 화면 범위 안 | 지금은 같은 맵이면 거리와 무관하게 걸린다. 제한하려면 `FindBuffTarget`의 후보 조건에 시전자와의 거리를 추가한다 |
| 4 | 플러스힐도 맞출지 | 그대로 / 같은 방식 | 플러스힐은 시리얼로만 찾는다. 같은 불편이 있으면 함께 바꾼다 |

---

## 5. 검증

### 5.1 패킷 관찰 (권장, 수정 전)
`io/IOClient.cs:67-68`의 수신 패킷 출력이 주석 처리돼 있다. 테스트 서버에서 잠시 주석을 풀고 아래를 눌러 콘솔의 `RecvData` 줄을 확인한다. 형식은 `3D [슬롯 2바이트] [시리얼 4바이트] [X 2바이트] [Y 2바이트]`.

| 조작 | 확인할 것 |
|---|---|
| 버프를 고르고 빈 땅 클릭 | 시리얼이 0인지, 시전자 자신의 시리얼인지 |
| 버프를 고르고 다른 유저의 몸통 클릭 | 시리얼이 그 유저의 것인지 0인지, 좌표가 그 유저가 선 칸과 몇 칸 차이인지 |
| 버프를 고르고 다른 유저의 발밑 클릭 | 좌표가 그 유저가 선 칸과 같은지 |

이 결과로 허용 범위(결정 1)와 자신에게 걸기(결정 2)를 확정한다. 확인 후 출력은 다시 주석 처리한다(모든 패킷이 찍혀 성능과 보안에 좋지 않다).

### 5.2 수정 후 확인
캐릭터 A(샤먼 또는 위저드), B, C를 사용한다.

| 절차 | 기대 결과 |
|---|---|
| A가 B의 몸통을 눌러 버프 시전 | B에게 걸린다. A에게 "B님에게 … 사용하였습니다" 표시 |
| A가 B의 발밑을 눌러 시전 | B에게 걸린다 |
| A가 B에게서 3칸 이상 떨어진 빈 땅을 눌러 시전 | "대상을 찾을 수 없습니다" 표시 (결정 2에서 자신에게 걸기로 했다면 A에게 걸린다) |
| B와 C가 붙어 서 있을 때 B 쪽을 눌러 시전 | 누른 좌표에 더 가까운 쪽에 걸린다 |
| C를 다른 맵의 같은 좌표에 세워 두고 A가 그 좌표를 눌러 시전 | C에게 걸리지 않는다 |
| 이미 같은 버프가 걸린 B에게 다시 시전 | "마법이 실패하였습니다" 표시 (기존과 동일) |
| A가 자기 자신을 눌러 시전 | A에게 걸린다 |

콘솔 확인: 시전 시 `Unknown process exception`이 없어야 한다.

---

## 6. 범위 외 사항
- 자기 자신에게만 거는 버프(`MagicType.Casted`)는 대상 지정이 없어 해당 없다.
- 공격 마법의 대상 찾기(`SerialTarget`, `DirTarget`, `RangeTarget`)는 다루지 않는다. 다만 단일 대상 마법이 시리얼만으로 다른 맵·오프라인 유저를 타격할 수 있다는 문제는 `LOA_s1_s3_engine_merge_and_bug_audit_plan.md`의 B12에 있다.
- 프리징·스톤커스는 이미 쌍방 대인공격 ON, PK 가능 맵, 같은 맵 조건이 들어가 있다.
- 클라이언트 실행 파일의 동작은 이 저장소에 없어 확인하지 않았다.
