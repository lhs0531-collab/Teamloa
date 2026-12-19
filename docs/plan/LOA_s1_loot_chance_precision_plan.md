# LOA_s1 전리품 확률 표기 정밀도 수정 계획 (0.01% 미만 값이 0%가 되는 문제)

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 수정 지시만 담는다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 1. 코드에서 확인된 사실

### 1.1 확률 저장과 판정 — `script/monster/Loot.cs`
생성자 두 개가 같은 식으로 확률을 저장한다.
```csharp
// Type[] 버전 (53-61)
public LootPackEntry(double chance, Type[] item, string quantity, int maxProps, int minIntensity, int maxIntensity)
{
    m_Chance = (int)(100 * chance);     // 소수점 2자리이므로 *100
    ...
}
// Type 버전 (68-76)
public LootPackEntry(double chance, Type item, LootPackDice quantity, int maxProps, int minIntensity, int maxIntensity)
{
    m_Chance = (int)(100 * chance);     // 소수점 2자리이므로 *100
    ...
}
```
판정 (78-84)
```csharp
public bool TryDrop()
{
    var roll = Util.Random(1, 10000); // 100.00
    if (roll <= (int)(Settings.DropRate[0] * m_Chance))
        return true;
    return false;
}
```
- `Util.Random(from, count)`는 `from + Next(count)`이므로(`model/Util.cs:55-63`) `roll`은 1~10000.
- 따라서 소스에 적는 첫 인자는 **퍼센트 값**이고, 실제 확률은 `m_Chance / 10000`이다. 0.02 → 0.02%, 1.0 → 1%, 100.0 → 100%.
- `(int)` 캐스트는 소수부를 버린다(내림). 유효 범위는 **0.01 ~ 100.0**, 소수점 둘째 자리까지다.
  - 0.01 미만 → `m_Chance = 0` → 어떤 배율에서도 0%.
  - 셋째 자리 이하가 있는 값 → 둘째 자리로 내림(0.019 → 0.01%, 0.025 → 0.02%).
  - 100 초과 → 10000 초과 → 100%와 동일.
- `Settings.DropRate[0]`은 드랍 배율 이벤트 값(기본 1.0). GM `#드랍배율 [배율] [시간]`으로 바꾸고(`IOClientChat.cs:133-134`), 만료 시 `WorldTimer`가 1.0으로 되돌린다(`WorldTimer.cs:147-152`). 배율은 `m_Chance`에 곱하므로 `m_Chance = 0`인 항목은 배율과 무관하게 0이다.

### 1.2 나머지 인자
`LootPackEntry(확률, 아이템타입 또는 타입배열, 수량주사위, maxProps, minIntensity, maxIntensity)`
- 수량 주사위(`"10d22+250"` = 250 + 1~22 주사위 10회)는 `Monster.DropLoot`에서 **골드일 때만** 사용한다(`Monster.cs:246-250`). 다른 아이템은 수량 1.
- `m_MaxProps`, `m_MinIntensity`, `m_MaxIntensity`는 저장만 되고 읽는 코드가 없다(전체 grep).
- 타입 배열(`Packs.AccessorySet26` 등)을 넘기면 `t_item`이 그중 하나를 무작위로 고른다(`Loot.cs:24-35`).

### 1.3 드랍 순서
`Monster.DropLoot` (`Monster.cs:237-282`)은 목록을 위에서부터 독립 판정하고 **첫 성공에서 `return`** 한다. 한 번 처치에 아이템 하나만 떨어지며, n번째 항목의 실제 확률은 `자기 확률 × Π(앞 항목 실패 확률)`이다. 드랍 배율 이벤트로 앞 항목이 100%에 닿으면 뒤 항목은 판정을 받지 못한다.

### 1.4 스캔 결과 (2026-10-22, `script/monster` 전체 .cs)
- `LootPackEntry` 총 1,626개. 활성 1,235개, 주석 처리 391개.
- 100 초과 값: 없음.

**[A] 활성 항목 중 실제 0% — 4개**

| 위치 | 적은 값 | 아이템 |
|---|---|---|
| `script/monster/demon/Venture.cs:919` | 0.0075 | Cadeceus |
| `script/monster/demon/Venture.cs:920` | 0.0075 | ForkedSpear |
| `script/monster/demon/Venture.cs:921` | 0.009 | GrandStaff |
| `script/monster/demon/Venture.cs:922` | 0.009 | GreatLance |

**[B] 활성 항목 중 내림 적용 — 29개**

| 위치 | 적은 값 → 적용 | 아이템 |
|---|---|---|
| `demon/iHardBoil.cs` 28, 91, 155, 218 | 0.019 → 0.01% | UltraBigBangBook |
| `demon/iHardBoil.cs` 29~33, 92~96, 156~160, 219~223 | 0.025 → 0.02% | RecallBook, MagmaHandBook, ThunderStormBook, RevelationBook, BigBangBook |
| `demon/Venture.cs:648` | 0.075 → 0.07% | FlameWaveBook |
| `demon/Venture.cs:924~926` | 0.015 → 0.01% | FamilyShield, RocketMaul, WarriorAngel |
| `demon/WarDummy.cs:28` | 0.075 → 0.07% | ThunderStormBook |

**[D] 주석 처리된 항목 중 0.01 미만 — 30개 (참고, 수정 대상 아님)**
`Biggun.cs`(0.009 BraveRing ×2), `Miro.cs`(0.0001 Calypso·WarriorAngel·DiamondStick ×2세트), `Venture.cs`(0.005·0.008 DiamondArmor·GoliathPlate ×3세트, 0.009 GoldVest ×2), `vv.cs`(0.0025 SRing·SAmulet ×7세트). 1.5절 수정 후에는 이 값들도 적힌 대로 작동하므로 주석을 풀 때 참고한다.

### 1.5 `.1`, `.5` 표기
앞 0을 생략한 표기 62개(`.1` ×20, `.5` ×42)는 C# double 리터럴로 정상 파싱된다. 수정 대상이 아니다.

---

## 2. 수정

### 2-1. (권장) 정밀도를 0.001%로 올림 — `script/monster/Loot.cs` 3줄

기존에 적힌 모든 값의 실제 확률이 그대로 유지되면서, 셋째 자리까지 적힌 대로 적용된다. [A]의 네 항목도 살아난다. 단 0.0075는 넷째 자리라 0.008%로 반올림된다(`Math.Round(7.5)`는 .NET 기본 짝수 반올림으로 8). 적힌 값대로 두고 싶지 않으면 `Venture.cs:919-920`을 0.008 또는 0.007로 바꾼다.

| 라인 | 현재 | 변경 |
|---|---|---|
| 55 | `m_Chance = (int)(100 * chance);     // 소수점 2자리이므로 *100` | `m_Chance = (int)Math.Round(1000 * chance);   // 소수점 3자리. 1 = 0.001%` |
| 70 | 동일 | 동일 |
| 80 | `var roll = Util.Random(1, 10000); // 100.00` | `var roll = Util.Random(1, 100000); // 100.000` |

- `Math.Round`를 쓰는 이유: `(int)(1000 * 0.019)` 같은 식은 double 오차로 `18.999…`가 될 수 있다. 반올림하면 적힌 값 그대로 정수가 된다. `System` using은 파일에 이미 있다.
- 판정식 `roll <= (int)(Settings.DropRate[0] * m_Chance)`은 그대로 둔다. 100% = 100000이고 `int` 범위 안이다.
- 상한은 여전히 100.0이다. 그 이상은 100%와 같다.
- `Loot.cs`의 주석 `// 소수점 2자리이므로 *100`을 수정 내용에 맞게 바꾼다.

### 2-2. (대안) 값만 수정 — 33줄
`Loot.cs`를 건드리지 않고 [A] 4줄을 0.01 이상으로, [B] 29줄을 둘째 자리 값으로 바꾼다. 어떤 값으로 올릴지는 운영 결정이며, 이 안에서는 0.01% 미만을 쓸 수 없다.

### 2-3. 두 안 모두에 적용: 주석 문구
`Loot.cs:55, 70`의 주석과 `Loot.cs:80`의 `// 100.00` 주석을 실제 단위로 맞춘다. 다른 사람이 같은 함정에 빠지는 것을 막는 목적이다.

---

## 3. 검증

### 3-1. 스캔 스크립트
아래 스크립트를 `LOA_s1` 폴더에서 실행한다. `-Scale 100`은 현재 코드 기준, 수정 후에는 `-Scale 1000`으로 실행해 [A]·[B]가 `none`인지 확인한다. 파일은 **UTF-8 with BOM**으로 저장해야 한다(PowerShell 5.1이 BOM 없는 UTF-8을 ANSI로 읽음).

```powershell
param([int]$Scale = 100)
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$root = Join-Path (Get-Location).Path "script\monster"
$files = Get-ChildItem -LiteralPath $root -Recurse -Filter *.cs
$rows = @()
foreach ($f in $files) {
    $lines = Get-Content -LiteralPath $f.FullName -Encoding UTF8
    $inBlock = $false
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        $commented = $false
        if ($inBlock) { $commented = $true }
        if ($line -match '/\*') { $inBlock = $true; $commented = $true }
        if ($line -match '\*/') { $inBlock = $false }
        $m = [regex]::Match($line, 'new\s+LootPackEntry\(\s*([0-9]*\.?[0-9]+)\s*,\s*(typeof\(([^)]+)\)|[A-Za-z_.]+)')
        if (-not $m.Success) { continue }
        $idx = $line.IndexOf('new LootPackEntry')
        $slash = $line.IndexOf('//')
        if ($slash -ge 0 -and $slash -lt $idx) { $commented = $true }
        $val = [double]::Parse($m.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture)
        # 현재 코드: 내림. 수정 후(2-1): 반올림. Scale 1000이면 Round로 계산한다.
        $mChance = if ($Scale -eq 100) { [int][math]::Truncate($Scale * $val) } else { [int][math]::Round($Scale * $val) }
        $item = if ($m.Groups[3].Success) { $m.Groups[3].Value -replace '^script\.item\.','' } else { $m.Groups[2].Value -replace '^LKCamelot\.script\.','' }
        $rows += [pscustomobject]@{
            File = $f.FullName.Substring($root.Length + 1); Line = $i + 1
            Written = $m.Groups[1].Value; Value = $val; MChance = $mChance
            Effective = $mChance * 100.0 / ($Scale * 100); Item = $item; Commented = $commented
        }
    }
}
$live = $rows | Where-Object { -not $_.Commented }
"TOTAL LootPackEntry: $($rows.Count) (live $($live.Count), commented $(($rows.Count - $live.Count)))  Scale=$Scale"
""
"=== [A] LIVE entries with effective 0% ==="
$zero = $live | Where-Object { $_.MChance -eq 0 }
if ($zero) { $zero | ForEach-Object { "{0}:{1}  {2}  {3}" -f $_.File, $_.Line, $_.Written, $_.Item } } else { "none" }
""
"=== [B] LIVE entries where written != applied ==="
$trunc = $live | Where-Object { $_.MChance -ne 0 -and [math]::Abs($Scale * $_.Value - $_.MChance) -gt 1e-6 }
if ($trunc) { $trunc | ForEach-Object { "{0}:{1}  written {2} -> applied {3}%  {4}" -f $_.File, $_.Line, $_.Written, $_.Effective, $_.Item } } else { "none" }
""
"=== [C] LIVE entries > 100 ==="
$over = $live | Where-Object { $_.Value -gt 100 }
if ($over) { $over | ForEach-Object { "{0}:{1}  {2}  {3}" -f $_.File, $_.Line, $_.Written, $_.Item } } else { "none" }
```

### 3-2. 기대 결과
| 단계 | 명령 | 기대 |
|---|---|---|
| 수정 전 | `-Scale 100` | [A] 4건, [B] 29건 (1.4절과 동일) |
| 2-1 적용 후 | `-Scale 1000` | [A] none, [B] 2건 (`Venture.cs:919-920` 0.0075 → 0.008%). 두 줄을 0.008로 바꾸면 none |
| 2-2 적용 후 | `-Scale 100` | [A] none, [B] none |

위 기대값은 2026-10-22에 실제로 스크립트를 두 Scale로 실행해 확인한 결과다.

### 3-3. 런타임 확인
- 서버 기동 후 `Venture`(이 몬스터의 스크립트에 [A] 항목이 있음)를 반복 처치하면서 `Cadeceus`, `ForkedSpear`, `GrandStaff`, `GreatLance` 드랍이 발생하는지 확인한다. 적힌 확률이 0.0075%(평균 13,333마리)와 0.009%이므로 운영 중 장기 관찰 항목이다. 빠른 확인은 GM `#드랍배율 100 10`을 걸어 0.75%·0.9%로 올린 상태에서 한다.
- 2-1 적용 후 다른 몬스터의 드랍 빈도가 체감상 변하지 않아야 한다. 기존 값은 `1000 × 값`도 정수이므로 수학적으로 동일하다.

---

## 4. 범위 외 사항
- 각 항목의 확률 값 자체(0.02 등)의 적정성은 다루지 않는다.
- 1.3절의 순서 효과(앞 항목이 뒤 항목을 가림)는 구조적 특성이며 이 문서에서 바꾸지 않는다. 순서를 바꾸는 것은 각 몬스터 파일의 항목 재배열로 가능하다.
- `m_MaxProps`, `m_MinIntensity`, `m_MaxIntensity`, 비골드 항목의 수량 주사위는 효과가 없으므로 값을 바꿀 필요가 없다.
