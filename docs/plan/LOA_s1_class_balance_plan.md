# LOA_s1 직업 밸런스 조정 계획 (캐스팅 속도 · 기사 상향 · 데몬데스 대비 공격마법 계수)

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 1장은 서버 소스에서 확인한 사실만 담는다. 2~4장의 수치(계수, 배율)는 **권장값**이며 운영 결정으로 바꿀 수 있도록 `Settings` 상수로 뺀다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 0. 범위와 결정 사항

| 구분 | 내용 | 상태 |
|---|---|---|
| A | 검객·기사가 지력을 찍어 캐스팅 속도를 올리는 경로 차단 | 요청됨. A1(삭제) 권장 |
| B | 기사 상향: 근접 피해, 체력, 방어, 명중, 프레임스트라이크, 트위스터 | 요청됨. 항목별 독립 적용 |
| C | 위저드 CurveShock·샤먼 WindySpirit·기사 FrameStrike의 스탯 계수를 데몬데스의 2/3 수준으로 | 앞선 논의에서 방향 합의. 기본값 유지 여부는 운영 결정 |
| D | PvP 마법 피해 음수 보정, 원거리 마법 사거리 강제 | C와 함께 적용 권장. 사거리 강제는 선택 |

데몬데스 자체(현재 HP 50% + 숙련, 쿨타임 없음)는 **수정하지 않는다**. 사냥 효율 저하를 피하기 위한 결정이다.

---

## 1. 코드에서 확인된 사실

### 1.1 캐스팅 속도
`model/Objects/Player.cs:284-302`
```csharp
public int CastSpeed
{
    get
    {
        var temp = m_CastSpeed;
        foreach (var item in Equipped2.Values)
            temp -= item.ReduceCast;

        if (Class == Class.Swordsman || Class == Class.Knight)
            temp -= GetStat("men") / 10;


        if (temp <= 600)
            temp = 600;

        return temp;
    }
    set { m_CastSpeed = value; }
}
```
- `m_CastSpeed` 기본값 1000(`Player.cs:210`). `CreateBeginner`가 1500으로 바꾸지만(`Player.cs:2166`) 저장·로드 대상이 아니어서 서버 재시작 후에는 전원 1000이다.
- 시전 간격 검사는 모든 마법 공통 한 줄이다. `io/IOClient.cs:705`
  ```csharp
  if (LKCamelot.Server.tickcount.ElapsedMilliseconds - player.CastSpeed > LastCast && ...)
  ```
- `Spell.RecastTime`(`Spell.cs:61`, 데몬데스는 5000)을 읽는 곳은 호출되지 않는 `CastHandler.HandleCast`(`CastHandler.cs:124, 185`)뿐이다. 마법별 쿨타임은 작동하지 않는다.
- `IOClient.cs:769-838`에 `castspell.CastTime + castspell.RecastTime - player.CastSpeed`로 쿨타임을 검사하는 V2 블록이 주석 처리되어 있다. `Spell.CastTime` 필드는 존재한다(`Spell.cs:46`).
- 검객·기사의 지력은 캐스팅 속도와 MP(`30 + men×3 + Level×4`) 외에 쓰이지 않는다. 데몬데스 책은 숙련 99 + 6/권만 요구하고(`BaseSpellbook.cs:638-647`), 프레임스트라이크 책은 레벨 135 + 2/권만 요구한다(`487-494`).
- 위저드·샤먼은 지력 감산이 없고 장비 `ReduceCast`로만 줄인다. `ReduceCast` override 25개 중 확인한 값: 위저드 지팡이 `Cain 900, LongStaff 800, Crook 600`(`script/item/weapons/cane/32/`), 유니크 갑옷 `IFAB 200`.
- `Class` enum은 플래그(Knight 1, Swordsman 2, Wizard 4, Shaman 8, Beginner 16, `library/Misc.cs:23-33`). 코드는 `Class == Class.Knight`(CastSpeed)와 `(Class & Class.Knight) != 0`(Appearance) 두 방식을 혼용한다.

### 1.2 전투 공식 (직업 계수 없음)
| 속성 | 위치 | 현재 식 |
|---|---|---|
| HP | `Player.cs:1494-1521` | `30 + vit×3 + Level×4 + Σ장비HPBonus` |
| MP | `Player.cs:1522-1551` | `30 + men×3 + Level×4 + Σ장비MPBonus` |
| AC | `Player.cs:1369-1408` | `0 + Σ장비FullAC + 버프(AC, fAC)`. `int basac = 0;//GetStat("dex") / 10;` (1373) |
| Hit | `Player.cs:1409-1451` | `dex + Level + Σ장비HitBonus + 버프(Hit, fHit)`, 상한 65535 |
| Dam(근접) | `Player.cs:1452-1492` | `str/5 + Σ무기·방어구FullDam + 버프(Dam, fDam)` |
| AttackSpeed | `Player.cs:272-283` | `450 - Σ장비ReduceSwing`. **하한 없음** |

- 명중 판정은 근접·마법 공통: `h = 내Hit / (내Hit + 상대Hit) × 200`, `h >= 100`이면 항상 명중(`Monster.cs:396-398`, `Player.cs:1879-1881`).
- 근접 피해 적용: `Monster.TakeDamage(Player)` (`Monster.cs:400-412`) `take = player.Dam - AC`, 최소 1. 트리플·트위스터 버프가 있으면 `take × (0.40 + 0.05×권)` (`Monster.cs:404-409`). PvP 근접은 `Player.TakeDamage(Player, int)` (`Player.cs:1866-1914`) 같은 배율(`1883-1888`).
- 버프 % 적용식(`Player.cs:1480-1488` Dam 예):
  ```csharp
  basdam += buff.BuffEffect.Dam + (buff.BuffEffect.Dampl * (buff.Level-1));
  var tfloat = buff.BuffEffect.fDam + (buff.BuffEffect.fDampl * (buff.Level-1));
  tfloat = tfloat * basdam;
  basdam += (int)tfloat;
  ```
- 작성자가 설계했던 직업 계수가 주석으로 남아 있다(컴파일 안 됨): HP V2 `Player.cs:1500-1514`(기사 vit×3.06, 검객 ×2.06, 위저드·샤먼 ×1.56), Dam V2 `1458-1466`(기사 str×0.46, 나머지 ×0.40), AC V2 `1376-1382`, Hit V2 `1416-1425`, MP V2 `1528-1543`.

### 1.3 기사 마법 (`script/spells/knight/`)
| 마법 | 종류 | 수치 |
|---|---|---|
| FrameStrike | 단일 공격 | `DamBase 3000, DamPl 300, ManaCost -40(MP 40%), ManaCostPl 3, strCoff 2`, 12권 한도(기본). 시전 시 `MagicEffect`를 대상에 표시 |
| MentalSword | 자기 버프 | `fDam 0.70, fDampl 0.10` → 12권에서 근접 피해 ×2.8. `ManaCost -33` |
| MagicArmor | 자기 버프 | `fAC 0.16, fACpl 0.01` → 12권 +27%. `ManaCost -20` |
| Twister | 자기 버프 | `BuffCase.Twister`, 전방 4칸 타격, 타격당 `×(0.40 + 0.05×권)`, `Limit 10` → 최대 ×0.9. `ManaCost 102 + 6/권` |
- MentalSword·MagicArmor는 `tbuff.Time` 줄이 주석이라 `Buff.Time` 기본값 `Int32.MaxValue`(`Spell.cs:39`)가 적용된다. 접속 종료(`Player.Clear`, `RemoveConnection`)까지 유지된다.
- 검객 Triple은 같은 배율식을 쓰며 `Limit` 기본 12 → 최대 ×1.0.

### 1.4 데몬데스와 세 마법
- DemonDeath (`Monster.cs:496-497`, `Player.cs:1944-1945`): `Convert.ToInt32((m_HPCur + HP×0.30) × 0.5) + GetStat("dex")`. 시전 비용 HP 30%가 먼저 빠지므로 결과는 시전 직전 HP의 50% + 숙련. 인접 1칸 단일 대상(`DemonDeath.cs:39-40`). 체력 1당 1.5, 숙련 1당 1.0.
- CurveShock(`wizard/CurveShock.cs`), WindySpirit(`shaman/WindySpirit.cs`), FrameStrike(`knight/FrameStrike.cs`): 모두 `DamBase 3000, DamPl 300, ManaCost -40, ManaCostPl 3`, 주스탯 계수 2(`menCoff`/`strCoff`). 공통 피해식(`Monster.cs:489-495`, `Player.cs:1937-1943`):
  ```csharp
  int take = spell.DamBase + (spell.DamPl * spell.Level-1);        // DamPl×Level - 1
  if (spell.ManaCostPl != 0)
  {
      take += (player.GetStat("men") / spell.menCoff);
      take += (player.GetStat("str") / spell.strCoff);
      take += (player.GetStat("dex") / spell.dexCoff);
  }
  ```
  주스탯 1당 0.5.
- 세 마법의 대상 조회 `SerialTarget`(`Spell.cs:182-193`)에는 거리·맵 검사가 없다. FrameStrike의 `Range 2`는 읽히지 않는다.
- PvP 마법 피해 적용 `Player.TakeDamage(Player, Spell)` `Player.cs:1947` 과 좌표 변형 `1995`:
  ```csharp
  this.HPCur -= (take - this.AC);
  ```
  0 미만 보정이 없다. `take < AC`이면 상대 HP가 증가한다. 몬스터 대상(`Monster.cs:499-501`)에는 `if (take < 0) take = 0;`이 있다.

---

## 2. 작업 A — 캐스팅 속도의 지력 의존 제거

### A1. (권장) 지력 감산 삭제 — `Player.cs:292-293`
```csharp
// 삭제
if (Class == Class.Swordsman || Class == Class.Knight)
    temp -= GetStat("men") / 10;
```
- 결과: 검객·기사 시전 간격 = `1000 - 장비ReduceCast`, 하한 600. 위저드·샤먼은 변화 없음.
- 두 직업이 지력에 투자할 이유가 MP 외에는 없어진다.

### A2. (대안) 직업별 주스탯으로 치환
A1을 적용하지 않고 "빠른 시전은 남기되 교차 스탯 투자를 막는" 경우:
```csharp
if ((Class & Class.Knight) != 0)         temp -= GetStat("str") / 10;
else if ((Class & Class.Swordsman) != 0) temp -= GetStat("dex") / 10;
else if ((Class & (Class.Wizard | Class.Shaman)) != 0) temp -= GetStat("men") / 10;
```
- 전 직업이 주스탯 4,000에서 600ms 하한에 도달한다. 데몬데스의 지속 시전 상한도 600ms 그대로다.

### A3. (선택) 마법별 쿨타임 — `io/IOClient.cs:705-718`
`RecastTime`을 실제로 적용하려면 기존 `LastCast` 검사 뒤에 추가한다.
```csharp
script.spells.Spell castspell = player.MagicLearned.Where(xe => xe.Slot == spellslot && xe.Level > 0).FirstOrDefault();
if (castspell == null) return;

long now = Server.tickcount.ElapsedMilliseconds;
if (castspell.RecastTime > 0 && now < castspell.CastTime + castspell.RecastTime)
    return;                                  // 마법별 쿨타임
castspell.CastTime = now;
LastCast = now;
```
- `RecastTime` 기본값 300ms(`Spell.cs:61`)는 `CastSpeed` 하한 600보다 짧아 영향이 없다. 데몬데스는 5000으로 선언되어 있으므로 **쿨타임을 두지 않기로 한 결정에 맞춰 `DemonDeath.RecastTime`을 0으로 바꿔야 한다**(`DemonDeath.cs:15`).
- `castspell.CastTime` 대입 위치는 MP/HP 차감 성공 뒤로 둔다(비용 부족으로 `return`될 때 쿨타임이 돌지 않도록).

---

## 3. 작업 B — 기사 상향

### B0. 설정 상수 — `Settings.cs` (이웃 설정 블록 아래)
```csharp
//기사 보정 (1 = 기존과 동일 / 0 = 미적용)
public static int KnightStrDamDiv = 2;        // 근접 피해 str/N. 기존 전 직업 5
public static int KnightVitHpMul = 4;         // HP vit×N. 기존 전 직업 3
public static int KnightAcStrDiv = 10;        // AC += str/N. 0이면 미적용
public static int KnightHitStrDiv = 2;        // Hit += str/N. 0이면 미적용
public static float TwisterBaseMul = 0.60f;   // 트위스터 타격 배율 = Base + 0.05×권. 기존 0.40
```
직업 판정은 다음 헬퍼를 `Player`에 추가해 사용한다.
```csharp
public bool IsKnight { get { return (m_Class & Class.Knight) != 0; } }
```

### B1. 근접 피해 힘 계수 — `Player.cs:1456`
```csharp
// 현재
int basdam = GetStat("str") / 5;

// 변경
int basdam = GetStat("str") / (IsKnight ? Settings.KnightStrDamDiv : 5);
```
- 힘 1당 0.2 → 0.5. 멘탈소드 12권(×2.8)과 합치면 1.4로 데몬데스의 체력 1당 1.5에 근접한다. 검객 근접은 그대로 0.2.

### B2. 체력 계수 — `Player.cs:1498`
```csharp
// 현재
var temp = 30 + (GetStat("vit") * 3) + (Level * 4);

// 변경
var temp = 30 + (GetStat("vit") * (IsKnight ? Settings.KnightVitHpMul : 3)) + (Level * 4);
```
- 검객에게 주면 데몬데스 피해가 같은 비율로 오르므로 기사 한정이어야 한다.
- `HPCur` setter는 `value > HP`를 `HP`로 자르므로(`Player.cs:1572-1573`) 계수 변경 직후 현재 HP가 넘치는 문제는 없다. 적용 후 접속 시 `UpdateCharStats`로 반영된다.

### B3. 스탯 기반 방어 — `Player.cs:1373`
```csharp
// 현재
int basac = 0;//GetStat("dex") / 10;

// 변경
int basac = (IsKnight && Settings.KnightAcStrDiv > 0) ? GetStat("str") / Settings.KnightAcStrDiv : 0;
```
- AC는 `Monster.Attack`(`Dam - AC`), 근접 PvP, 마법 PvP 세 곳에서 모두 빠지므로 이 한 줄로 전부 반영된다. 매직아머의 `fAC` 배율도 이 값을 포함해 계산된다(버프 루프가 `basac` 뒤에 있음).

### B4. 명중 보정 — `Player.cs:1413`
```csharp
// 현재
var temp = GetStat("dex") + Level;

// 변경
var temp = GetStat("dex") + Level + ((IsKnight && Settings.KnightHitStrDiv > 0) ? GetStat("str") / Settings.KnightHitStrDiv : 0);
```

### B5. FrameStrike — `script/spells/knight/FrameStrike.cs:12-14`
```csharp
// 현재
public override int ManaCost { get { return -40; } }
public override int ManaCostPl { get { return 3; } }
public override int strCoff { get { return 2; } }

// 변경
public override int ManaCost { get { return -20; } }
public override int ManaCostPl { get { return 1; } }
public override int strCoff { get { return 1; } }
```
- 기사 전용 마법(`ClassReq Knight`)이므로 다른 직업에 영향이 없다. 12권 MP 소모 73% → 31%. 계수 1은 4장 C1과 동일한 변경이다.

### B6. 트위스터 배율 — `Monster.cs:404-409`, `Player.cs:1883-1888` (두 곳 동일)
```csharp
// 현재
var swingbuff = player.m_Buffs.Where(xe => xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Triple || xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Twister).FirstOrDefault().Value;
if (swingbuff != null)
{
    var ttt = swingbuff.Level * 0.05;
    take = (int)(take * (ttt + 0.40d));
}

// 변경
var swingbuff = player.m_Buffs.Where(xe => xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Triple || xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Twister).FirstOrDefault().Value;
if (swingbuff != null)
{
    double baseMul = (swingbuff.BuffEffect.BuffType == script.spells.BuffCase.Twister) ? Settings.TwisterBaseMul : 0.40d;
    var ttt = swingbuff.Level * 0.05;
    take = (int)(take * (ttt + baseMul));
}
```
- 트위스터 10권: 0.9 → 1.1. 트리플(검객)은 변화 없음.

### B7. 적용 결과 (상한 스탯, 장비 제외, 권장값 기준)
| 항목 | 기사 현재 | 기사 변경 후 | 검객 데몬데스 |
|---|---|---|---|
| 근접 1타 (힘 65,535, 멘탈소드 12권) | 13,107 × 2.8 ≈ 36.7k | 32,767 × 2.8 ≈ 91.7k | — |
| 초당 (공속 450ms) | ≈ 81k | ≈ 204k | 98k / 0.6s ≈ 163k (HP 30%/회 소모) |
| HP (체력 65,535, 레벨 231 = `Settings.MaxLevel`) | 197,559 | 263,094 | 197,559 |
| AC 가산 (힘 65,535) | 0 | +6,553 | 0 |

B1의 `KnightStrDamDiv`를 3으로 두면 1타 ≈ 61k, 초당 ≈ 136k가 된다. 데몬데스가 HP 30%를 소모하고 인접 1칸이라는 점을 고려해 2와 3 사이에서 운영이 정한다.

---

## 4. 작업 C — 데몬데스 대비 세 마법 계수, 작업 D — PvP 보정

### C1. 주스탯 계수 2 → 1
| 파일 | 현재 | 변경 |
|---|---|---|
| `script/spells/wizard/CurveShock.cs:15` | `public override int menCoff { get { return 2; } }` | `return 1;` |
| `script/spells/shaman/WindySpirit.cs:15` | `public override int menCoff { get { return 2; } }` | `return 1;` |
| `script/spells/knight/FrameStrike.cs:14` | `public override int strCoff { get { return 2; } }` | `return 1;` (B5와 동일) |
- 주스탯 1당 0.5 → 1.0. 데몬데스 체력 1당 1.5 대비 2/3.

### C2. 기본값 처리 (운영 결정)
12권 기본값 `3000 + 300×12 - 1 = 6,599`를 유지하면 저스탯 구간에서 세 마법이 데몬데스보다 세고, 상한에서는 72k 대 98k다. 전 구간 "데몬데스 이하"를 원하면 세 파일의 `DamBase`, `DamPl`을 0으로 둔다(상한 65,535 대 98,300).

| 주스탯 | 데몬데스(체력) | 계수 1 + 기본값 유지 | 계수 1 + 기본값 0 |
|---|---|---|---|
| 5,000 | 7,500 | 11,599 | 5,000 |
| 10,000 | 15,000 | 16,599 | 10,000 |
| 30,000 | 45,000 | 36,599 | 30,000 |
| 65,535 | 98,300 | 72,134 | 65,535 |

- 1.0과 1.5 사이 값이 필요하면 계수가 `int`라 표현할 수 없다. 그 경우 `Spell`에 `public virtual float StatMul { get { return 1f; } }`를 추가하고 1.4절 공통 피해식 네 곳(`Monster.cs:491-495, 564-568`, `Player.cs:1938-1943, 1986-1991`)의 스탯 가산 합계에 `StatMul`을 곱한다.

### D1. PvP 마법 피해 음수 보정 — `Player.cs:1947`, `Player.cs:1995`
```csharp
// 현재
this.HPCur -= (take - this.AC);

// 변경
int dmg = take - this.AC;
if (dmg < 0) dmg = 0;
this.HPCur -= dmg;
```
- 몬스터 대상 경로(`Monster.cs:499-501`)와 같은 처리로 맞추는 것이다. 밸런스 조정과 무관하게 필요하다.

### D2. (선택) 원거리 마법 사거리 강제
세 마법의 `UseSpell`에서 대상을 구한 직후 추가한다.
```csharp
if (Target != null && World.Dist2d(player.Loc, (Target as BaseObject).m_Loc) > Range) return;
```
- `Range` 기본값 7(`Spell.cs:60`), FrameStrike 2. 서버가 사거리를 강제하지 않는 현재 상태에서는 "원거리라서 약하게"라는 전제가 코드로 보장되지 않는다. 클라이언트가 허용하는 클릭 거리를 확인한 뒤 `Range` 값을 정한다.

---

## 5. 작업 순서
1. D1 (안전 수정, 다른 작업과 무관)
2. A1 (또는 A2). A3는 선택
3. B0 → B1 → B2 → B3 → B4 (각각 한 줄, 빌드 확인)
4. B5 / C1 (FrameStrike는 한 번에) → C2 결정 반영
5. B6
6. D2 (선택)

---

## 6. 검증

| 절차 | 기대 결과 |
|---|---|
| 검객이 지력 4,000 이상 상태로 데몬데스 연속 시전 | A1 적용 후 시전 간격 1,000ms(장비 없음). 콘솔 `RecvData` 타임스탬프 간격 또는 LastCast 로그로 확인 |
| 위저드 지팡이 착용 후 시전 | 변화 없음(장비 감산 유지) |
| 기사 레벨·스탯 고정 상태에서 `UpdateCharStats`의 HP | `30 + vit×KnightVitHpMul + Level×4 + 장비` |
| 같은 기사의 피격 | 몬스터 `Dam - (장비AC + str/KnightAcStrDiv)` 만큼 감소 |
| 기사 근접 1타 (멘탈소드 없이) | `str/KnightStrDamDiv + 무기FullDam - 몬스터AC` |
| 멘탈소드 12권 후 1타 | 위 값 × 2.8 |
| 트위스터 10권 후 4칸 타격 | 타격당 위 값 × 1.1 |
| 검객·위저드·샤먼 근접/HP/AC | 변화 없음 |
| FrameStrike 12권 시전 | MP 31% 소모, 피해 `6,599 + str` (C2 기본값 유지 시) |
| CurveShock / WindySpirit 12권 | 피해 `6,599 + men` |
| 고AC 플레이어에게 저피해 마법 PvP | HP 변화 없음 (회복되지 않음, D1) |
| 서버 콘솔 | `Unknown process exception`, `spawner fail` 없음 |

---

## 7. 범위 외 사항
- `AttackSpeed`에 하한이 없는 점(1.2절)은 이 문서에서 다루지 않는다. 장비 `ReduceSwing` 합이 450에 가까워지면 별도 하한(예: 300) 추가가 필요하다.
- 멘탈소드·매직아머의 무기한 지속(1.3절)은 수정하지 않는다. 지속시간을 두려면 각 파일의 주석된 `tbuff.Time`, `tbuff.TimePI` 줄을 복원한다.
- 데몬데스 공식, 쿨타임은 수정하지 않는다(0장 결정).
