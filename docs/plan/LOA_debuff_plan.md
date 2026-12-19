# 디버프 구현 계획 (수치 감소 · 침묵 · 속도 감소 · 지속 피해 · 몬스터 약화)

- 대상 프로젝트: `D:\이현상\C#\teamloa\Teamloa` (LKCamelot.csproj, C#)
- 작성 기준: 2026-11-27 시점의 소스(브랜치 `perf/feature-improvement`). 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 구현 지시를 담는다. 클라이언트 실행 파일의 동작은 확인 대상이 아니다.
- 변경 코드는 **컴파일·실행해 보지 않았다.** 어떤 디버프를 만들지는 아직 정해지지 않았으므로, 종류별로 필요한 작업을 정리한 문서다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 0. 요약

디버프는 만들 수 있다. 버프 시스템이 그대로 디버프에도 쓰이는 구조이고, 이미 몇 개가 들어 있다.

| 종류 | 엔진 수정 | 작업량 |
|---|---|---|
| 공격력·방어력·명중 감소 | 하한 보정만 추가 | 작음 |
| 침묵(마법 불가) | 조건 한 줄 | 작음 |
| 공격 속도·시전 속도 감소 | 속도 계산에 버프 반영 | 작음~중간 |
| 지속 피해(독) | 타이머에 주기 피해 추가 | 중간 |
| 스탯(힘·지력 등) 감소 | 스탯 계산에 버프 반영 | 중간 |
| 몬스터 약화 | 몬스터 전투 계산이 버프를 읽도록 수정 | 중간 |
| 이동 속도 감소 | 걷기 속도 검증 신설 | 큼 |

시작 전에 정할 것은 4장에 있다. 특히 **유저 간 디버프의 허용 조건**과 **해제 수단**이 먼저 정해져야 한다.

---

## 1. 코드에서 확인된 사실

### 1.1 버프의 구조 — `script/spells/base/Spell.cs`
- 버프는 별도 객체가 아니라 **마법(`Spell`) 자체**다. 마법이 `BuffEffect` 속성으로 효과 값을 돌려준다.
- `Buff` 클래스의 값:
  - 고정 수치: `AC`, `Dam`, `Hit` (int)와 레벨당 증가분 `ACpl`, `Dampl`, `Hitpl`
  - 비율: `fAC`, `fDam`, `fHit` (float)와 레벨당 증가분 `fACpl`, `fDampl`, `fHitpl`
  - 지속시간: `Time`(ms), 레벨당 증가분 `TimePI`
  - 종류 표시: `BuffType` (`BuffCase` 플래그)
- `BuffCase`: `ManaAsHP`, `ReflectDamage`, `Triple`, `Twister`, `Freezing`, `Wall`, `Slow`

### 1.2 버프 걸기 — `model/Objects/BaseObject.cs:58-74`
```csharp
public bool AddBuff(script.spells.Spell buff)
{
    lock (m_Buffs)
    {
        if (!m_Buffs.Values.Where(xe => xe.Name == buff.Name).Any())
        {
            m_Buffs.TryAdd(Server.tickcount.ElapsedMilliseconds + (buff.BuffEffect.Time + ((buff.Level - 1) * buff.BuffEffect.TimePI)), buff);
            ...
            return true;
        }
        else
            return false;
    }
}
```
- 유저와 몬스터가 같은 함수를 쓴다(둘 다 `BaseObject`).
- **같은 이름의 버프가 이미 있으면 걸리지 않는다.** 갱신(시간 연장)은 없다.
- 보관 키가 "만료 시각(ms)"이다. 서로 다른 버프의 만료 시각이 같은 밀리초로 겹치면 뒤의 것은 등록되지 않는데도 true를 돌려준다. 드문 경우다.

### 1.3 수치 반영 — `model/Objects/Player.cs`
방어력(`AC`, 1405-1414행), 명중(`Hit`, 1443-1453행), 공격력(`Dam`, 1489-1498행)이 같은 방식이다.
```csharp
foreach (var buff in m_Buffs.Values)
{
    if (buff.BuffEffect != null)
    {
        basdam += buff.BuffEffect.Dam + (buff.BuffEffect.Dampl * (buff.Level-1));
        var tfloat = buff.BuffEffect.fDam + (buff.BuffEffect.fDampl * (buff.Level-1));
        tfloat = tfloat * basdam;
        basdam += (int)tfloat;
    }
}
return basdam;
```
- 값을 **더하기만** 하므로, 음수를 주면 그대로 감소 효과가 된다.
- **하한이 없다.** 방어력·공격력이 0 아래로 내려갈 수 있다. 명중은 상한(65535)만 있다.
- 명중 판정식은 `Hit / (Hit + 상대 Hit) * 200` 형태다(`Player.cs:1921`). 명중이 0 이하가 되면 식이 깨진다.
- 유저 간 마법 피해는 `HPCur -= (take - AC)`에 0 미만 보정이 없다(`LOA_s1_class_balance_plan.md` D1). 수치가 음수가 되면 피해가 회복으로 뒤집힐 수 있다.

### 1.4 속도 — `model/Objects/Player.cs:272-300`
- `AttackSpeed = 기본값 − 장비 ReduceSwing 합`. 버프를 읽지 않는다. 하한 없음.
- `CastSpeed = 기본값 − 장비 ReduceCast 합 (− 검객·기사는 지력/10)`. 버프를 읽지 않는다. 하한 600.
- 걷기 속도는 서버가 검증하지 않는다(`LOA_s1_s3_engine_merge_and_bug_audit_plan.md` B13).

### 1.5 만료와 해제
- 유저: 1초 타이머가 만료된 버프를 지우고 "OO 마법이 종료 됐습니다"를 보낸다. 10초 남았을 때 한 번 알린다(`Timer/WorldTimer.cs:245-262`).
- 몬스터: AI 루프가 만료된 버프를 지운다(`model/World/World.cs:207-219`). 리젠 때 전부 지운다.
- 유저의 버프가 **한꺼번에 지워지는 경우**:
  - 로그인, 마을 티켓 이동 (`Player.Clear()`)
  - 접속 종료 (`Server.cs`의 Disconnect)
- 버프를 골라서 푸는 마법이나 아이템은 없다.

### 1.6 화면 표시 — `model/Objects/BaseObject.cs:31-56`
- 걸려 있는 버프 중 `Seq.OnCastSprite`가 0이 아닌 것을 최대 4개까지 캐릭터 위 효과로 보낸다(`SetObjectEffects`).
- 즉 디버프에 시전 스프라이트 번호를 주면 걸린 대상에게 효과가 표시된다. 번호는 클라이언트에 이미 있는 것 중에서 골라야 한다. 새 그림은 추가할 수 없다.

### 1.7 이미 있는 디버프
| 마법 | 대상 | 효과 | 상태 |
|---|---|---|---|
| FREEZING, STONE CURSE | 유저 | 이동·시전·이동 명령 불가 | 동작. 쌍방 대인공격 ON, PK 가능 맵, 같은 맵 조건 적용됨 |
| OBLIVION | 몬스터 | 몬스터가 행동을 멈춤. 50% 확률 | 동작 (`script/spells/common/Oblivion.cs`, AI의 확인은 `World.cs:267`) |
| HAIL STORM | 몬스터 | `Slow` 표시와 명중 +20을 몬스터에게 검 | 미완성. `Slow`를 처리하는 코드가 없고, 몬스터는 버프 수치를 읽지 않는다 (`script/spells/wizard/-HailStorm.cs`) |

### 1.8 몬스터와 버프
- 몬스터의 방어·공격·명중은 DB(`monstermaster`)에서 바로 읽는다(`script/monster/Monster.cs:76-79`). 버프를 반영하지 않는다.
- AI가 확인하는 버프는 오블리비언 하나뿐이다.

---

## 2. 종류별 구현

### D0. (공통, 먼저) 유저 대상 디버프의 허용 조건을 한 곳으로
프리징과 스톤커스에 같은 조건 코드가 복사돼 있다. 디버프가 늘어나기 전에 `Spell.cs`의 함수 하나로 모은다.

```csharp
/// <summary>
/// 유저에게 디버프를 걸 수 있는지 확인한다. 걸 수 없으면 시전자에게 사유를 알리고 false.
/// 조건: 쌍방 @대인공격 ON, 시전자의 맵이 PK 가능, 대상이 같은 맵.
/// </summary>
protected bool CanDebuffPlayer(Player caster, Player target)
{
    if (!caster.PK || !target.PK)
    {
        caster.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "서로 대인공격이 ON인 상태에서만 사용할 수 있습니다.").Compile());
        return false;
    }

    model.Map.MapAttribute currMap = null;
    if (caster.Map != null)
        model.Map.FullMaps[caster.m_Channel].TryGetValue(caster.Map, out currMap);
    if (currMap == null || currMap.PKable == model.Map.PKType.ImpossiblePK || target.Map != caster.Map)
    {
        caster.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "이곳에서는 사용할 수 없습니다.").Compile());
        return false;
    }
    return true;
}
```
`Freezing.cs`, `StoneCurse.cs`의 해당 블록을 `if (!CanDebuffPlayer(player, Target)) return;` 한 줄로 바꾼다.

### D1. 공격력·방어력·명중 감소 (작음)

**1-1. 하한 보정** — `model/Objects/Player.cs`
세 속성의 `return` 직전에 하한을 둔다. 디버프를 만들지 않더라도 넣어 두는 것이 안전하다.
```csharp
// AC
if (basac < 0) basac = 0;
return basac;

// Hit — 0이 되면 명중 판정식의 분모가 깨지므로 최소 1
if (temp < 1) temp = 1;

// Dam
if (basdam < 0) basdam = 0;
return basdam;
```

**1-2. 디버프 마법 클래스** — 신규 파일. 와콘다(`script/spells/shaman/Wakonda.cs`)를 틀로 쓴다. 예: 공격력 감소.
```csharp
using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public class Weaken : Spell
    {
        public override string Name { get { return "WEAKEN"; } }
        public override int SpellLearnedIcon { get { return 71; } }       // 클라이언트에 있는 아이콘 번호 중에서 고른다
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Target2; } }

        public override int ManaCost { get { return 30; } }
        public override int ManaCostPl { get { return 4; } }

        public override Buff BuffEffect
        {
            get
            {
                var tbuff = new Buff();
                tbuff.Time = 30 * Settings.Second;
                tbuff.TimePI = 2 * Settings.Second;
                tbuff.Dam = -20;        // 음수 = 감소
                tbuff.Dampl = -2;
                // 비율로 줄이려면: tbuff.fDam = -0.10f;  (10% 감소)
                return tbuff;
            }
        }

        public override SpellSequence Seq
        {
            get { return new SpellSequence(34, 0, 0, 0, 0, 0, 0); }     // 첫 값이 캐릭터 위에 표시되는 효과 번호
        }

        public Weaken() : base(new script.item.WeakenBook(1)) { }

        public override void UseSpell(model.Player player, int castonid, short castx, short casty)
        {
            var Target = SerialPlayerTarget(player.m_Channel, castonid);
            if (Target != null && Target != player && CanDebuffPlayer(player, Target))
            {
                if (!Target.AddBuff(this))
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다", this.Name)).Compile());
                else
                {
                    Target.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0}님이 {1} 마법을 걸었습니다.", player.Name, this.Name)).Compile());
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0}님에게 {1} 마법을 사용하였습니다.", Target.Name, this.Name)).Compile());
                }
            }
            World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicMotion(player).Compile()));
        }
    }
}
```

**1-3. 함께 필요한 것**
- 마법서 클래스: `script/item/spellbook/BaseSpellbook.cs`에 기존 마법서(예: `WakondaBook`)를 복사해 직업·요구 스탯·가르치는 마법을 바꾼다.
- `LKCamelot.csproj`에 새 파일 등록(구형 csproj라 직접 추가해야 컴파일된다).
- 획득 경로: 몬스터 드랍 표 또는 상점.

### D2. 침묵 — 마법 시전 불가 (작음)
`BuffCase`에 값을 하나 추가하고, 시전 처리의 조건에 넣는다.
```csharp
// Spell.cs
Slow = 64,
Silence = 128,
```
`io/IOClient.cs`의 시전 조건(프리징 검사가 있는 줄, 775행 부근)에 같은 형태로 추가한다.
```csharp
&& !player.m_Buffs.Where(xe => xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Freezing
                            || xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Silence).Any()
```
주의: 기존 코드는 `BuffType`을 `==`로 비교한다. 태극실드처럼 플래그를 둘 이상 가진 버프와는 맞지 않는 비교 방식이므로, 새 디버프는 플래그를 **하나만** 쓴다.

### D3. 공격 속도·시전 속도 감소 (작음~중간)
`Buff`에 속도 값을 추가하고 두 속성이 읽도록 한다.
```csharp
// Buff 클래스
public int SwingDelay = 0;      // 공격 간격 증가(ms). 양수 = 느려짐
public int CastDelay = 0;       // 시전 간격 증가(ms)
```
```csharp
// Player.AttackSpeed의 return 직전
foreach (var buff in m_Buffs.Values)
    if (buff.BuffEffect != null)
        temp += buff.BuffEffect.SwingDelay;

// Player.CastSpeed의 하한 검사 직전
foreach (var buff in m_Buffs.Values)
    if (buff.BuffEffect != null)
        temp += buff.BuffEffect.CastDelay;
```
- 두 속성은 공격·시전 때마다 호출되므로 버프 수가 많으면 계산이 잦아진다. 걸리는 버프가 몇 개 수준이면 문제없다.

### D4. 지속 피해 — 독 (중간)
`Buff`에 주기 피해 값을 추가하고, 1초 타이머의 버프 처리 구간(`Timer/WorldTimer.cs`, 만료 검사 옆)에서 깎는다.
```csharp
// Buff 클래스
public int TickDamage = 0;          // 주기당 피해
public int TickInterval = 3;        // 주기(초)
```
```csharp
// WorldTimer.PlayerTick의 버프 루프 안, 만료가 아닐 때
if (buff.Value.BuffEffect.TickDamage > 0 && (Tick % (ulong)buff.Value.BuffEffect.TickInterval) == 0)
    playe.HPCur -= buff.Value.BuffEffect.TickDamage;
```
정해야 할 것:
- 독으로 죽을 수 있는가. `HPCur`가 0 이하가 되면 사망 처리(골드 10% 드랍, 휴게실 이동)가 그대로 실행된다. 죽지 않게 하려면 `HPCur`가 1 아래로 내려가지 않게 막는다.
- 독으로 죽었을 때 건 사람의 PK 수치를 올릴 것인가. 지금 구조에서는 타이머가 피해를 주므로 "누가 죽였는지"가 전달되지 않는다. 올리려면 버프에 시전자를 기록해야 한다.

### D5. 스탯 감소 — 힘·지력·숙련·체력 (중간)
`Player.GetStat`(`Player.cs:575-660` 부근)이 버프를 읽도록 한다. 이웃 판정과 같은 위치에서 계산하므로, 이웃 정책 작업과 겹친다. 이웃 정책이 정해진 뒤에 진행하는 것을 권한다.

### D6. 몬스터 약화 (중간)
몬스터의 방어·공격·명중이 버프를 읽지 않는다(1.8). 두 가지 방법이 있다.
- 몬스터에도 유저와 같은 방식의 계산 속성을 만든다(`EffectiveAC` 등). 전투 계산식이 이 속성을 쓰도록 바꾼다. 전투 코드를 여러 곳 고쳐야 한다.
- 헤일스톰처럼 "감속"만 필요하면, AI 루프의 이동·공격 주기 계산에서 `Slow` 버프가 있을 때 간격을 늘린다(`World.cs`의 `spawnrun3`). 범위가 작다.

### D7. 이동 속도 감소 (큼)
서버가 걷기 속도를 검증하지 않아(1.4), 서버에서 "느리게"를 강제할 수단이 없다. 걷기 패킷 처리에 "마지막 이동 이후 최소 간격" 검사를 새로 넣어야 한다. 엔진 계획서 B13(좌표 검증)과 같은 자리이므로 함께 다루는 것이 맞다.

### D8. 해제 수단 (선택)
- 해제 마법: 대상의 `m_Buffs`에서 디버프만 골라 지운다. 디버프인지 구분하려면 `Buff`에 `public bool IsDebuff`를 두고 디버프 마법이 true로 설정한다.
- 해제 아이템: 같은 처리를 소모 아이템의 `Use`에 넣는다.
- 지운 뒤에는 `UpdateCharStats`와 `SetObjectEffects`를 보내 화면을 갱신한다(`AddBuff`가 보내는 것과 같다).

---

## 3. 작업 순서

1. 4장의 결정 사항을 정한다.
2. D0 (허용 조건 공통 함수) — 프리징·스톤커스도 이 함수로 바꾼다.
3. D1-1 (하한 보정) — 디버프와 무관하게 먼저 넣어도 된다.
4. 만들 디버프를 골라 D1~D7 중 해당 항목.
5. 마법서, csproj 등록, 획득 경로.
6. 5장의 검증.

---

## 4. 시작 전에 정할 것

| # | 항목 | 내용 |
|---|---|---|
| 1 | 어떤 디버프를 만들 것인가 | 종류에 따라 작업량이 크게 다르다(0장 표) |
| 2 | 유저 간 허용 조건 | 프리징과 같은 조건(쌍방 대인공격 ON, PK 가능 맵, 같은 맵)을 모든 디버프에 적용할지. 이 문서는 적용하는 것을 전제로 썼다 |
| 3 | 해제 수단 | 없이 시간 만료만 둘지, 해제 마법·아이템을 둘지 |
| 4 | 회피 수단 처리 | 지금은 접속을 끊거나 마을 티켓을 쓰면 버프가 전부 사라진다. 디버프 회피에 쓰일 수 있다. 디버프만 유지하려면 `Player.Clear()`와 접속 종료 처리에서 디버프를 남겨야 하고, 재접속 후에도 유지하려면 저장까지 필요하다 |
| 5 | 중복 규칙 | 같은 이름은 지금도 중복되지 않는다. 종류가 다른 디버프는 함께 걸린다. 한 사람에게 걸 수 있는 디버프 수를 제한할지 |
| 6 | 저항 | 무조건 걸리게 할지, 확률(오블리비언은 50%)이나 스탯 비교로 실패할 수 있게 할지 |
| 7 | 지속시간과 수치 | 밸런스 결정. 프리징은 10초 + 레벨당 2초 |
| 8 | 독으로 사망 | D4 참고 |

---

## 5. 검증

캐릭터 A(시전자), B(대상)를 사용한다.

| 절차 | 기대 결과 |
|---|---|
| 대인공격을 한쪽만 켜고 A가 B에게 디버프 시전 | 걸리지 않음. "서로 대인공격이 ON…" 표시 |
| 둘 다 켜고 마을에서 시전 | 걸리지 않음. "이곳에서는 사용할 수 없습니다" 표시 |
| 둘 다 켜고 PK 가능 맵에서 시전 | 걸림. B의 스탯창 수치가 줄어듦. 양쪽에 안내 표시 |
| 같은 디버프를 다시 시전 | "마법이 실패하였습니다" (이미 걸려 있음) |
| 지속시간 경과 | B에게 "OO 마법이 종료 됐습니다" 표시, 수치 복원 |
| 방어력이 낮은 캐릭터에게 방어력 감소를 여러 종류 중첩 | 방어력이 0 아래로 내려가지 않음 (D1-1) |
| 디버프가 걸린 채 마을 티켓 사용 | 결정 4에 따른 결과 |
| (침묵) 걸린 상태에서 마법 시전 | 시전되지 않음 |
| (독) 걸린 상태에서 대기 | 주기마다 HP 감소. 결정 8에 따른 사망 처리 |

콘솔 확인: 시전·만료 시 `Unknown process exception`, `WorldTimer.PlayerTick exception`이 없어야 한다.

---

## 6. 범위 외 사항
- 클라이언트에 새 아이콘이나 효과 그림을 추가하는 것은 서버 작업 범위가 아니다. 기존 번호를 재사용한다.
- 미완성 표시(`-`)가 붙은 마법 파일 16개의 개별 점검은 이 문서에서 하지 않았다. 헤일스톰만 디버프와 관련돼 확인했다.
- 은신·샤프아이는 효과가 구현돼 있지 않다. 별도 작업이다.
- 유저 간 마법 피해가 음수로 뒤집히는 문제는 `LOA_s1_class_balance_plan.md` D1에 있다. 디버프로 수치가 낮아지면 이 문제가 더 잘 드러나므로 함께 적용하는 것을 권한다.
