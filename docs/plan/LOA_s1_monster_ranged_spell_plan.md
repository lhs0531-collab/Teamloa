# LOA_s1 몬스터 원거리 마법 공격(파이어볼·일렉트릭볼) 구현 계획

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C#)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 이 문서는 서버 소스에서 확인한 사실과 그에 대한 구현 지시만 담는다. 클라이언트 실행 파일의 내부 동작은 확인 대상이 아니다.
- 파일 인코딩: UTF-8 with BOM 유지.

---

## 1. 코드에서 확인된 사실

### 1.1 몬스터 공격
- 몬스터 공격 메서드는 `Monster.Attack(Player player)` 하나다. 근접 공격이며 거리 검사가 없다. `script/monster/Monster.cs:374-385`
  ```csharp
  public virtual void Attack(Player player)
  {
      float h = ((float)Hit / ((float)player.Hit + (float)Hit)) * 200;

      if (h >= 100 || new Random().Next(0, 100) < (int)h)
      {
          var take = Dam - player.AC;
          if (take <= 0)
              take = 1;
          player.HPCur -= take;
      }
  }
  ```
- `Player.HPCur` setter가 HP 감소 시 `HitAnimation`을 브로드캐스트하고 `SetHP`를 본인에게 보낸다. `model/Objects/Player.cs:1673-1697`
- `Attack`을 override한 몬스터는 없다(grep 결과). `TakeDamage` override만 `Ball.cs`, `BaseNode.cs`, `*AbalStone.cs`에 있다.

### 1.2 몬스터 AI
- 실제로 기동되는 AI 루프는 `World.spawnrun3(int i)`다(`Server.cs:162-165`에서 채널별 Task로 시작). `World.spawnrun4`는 호출되지 않는다.
- `spawnrun3`의 타겟 처리 부분. `model/World/World.cs:309-352`
  ```csharp
  var mobdist = World.Dist2d(mob.Value.m_Loc.X, mob.Value.m_Loc.Y, mob.Value.TargetP.Loc.X, mob.Value.TargetP.Loc.Y);

  if (mobdist >= 2 && mobdist < mob.Value.MaxAggro && Server.tickcount.ElapsedMilliseconds - mob.Value.WalkSpeed > mob.Value.LastAction)
  {
      //이동
      mob.Value.LastAction = LKCamelot.Server.tickcount.ElapsedMilliseconds;
      var newp = mob.Value.AIStep(Map.loadedmaps[mob.Value.LoadMap], mob.Value.TargetP);
      ...
      mob.Value.Face = World.GetAngle((short)newp.X, (short)newp.Y, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y);
      World.SendToAll(new QueDele(mob.Value.m_Channel, mob.Value.m_Map, new MoveSpriteWalk(...).Compile()));
      ...
  }
  else if (mobdist <= 1 && Server.tickcount.ElapsedMilliseconds - mob.Value.AttackSpeed > mob.Value.LastAction)
  {
      mob.Value.LastAction = LKCamelot.Server.tickcount.ElapsedMilliseconds;
      mob.Value.Attack(mob.Value.TargetP);

      World.SendToAll(new QueDele(mob.Value.m_Channel, mob.Value.m_Map, new SwingAnimation(mob.Value.m_Serial, World.AttackRange(...)).Compile()));
  }
  else if (mobdist > mob.Value.MaxAggro)
  {
      mob.Value.Target = 0;
      mob.Value.TargetP = null;
  }
  ```
- 거리 2 이상이면 이동, 1 이하일 때만 공격한다. 이동과 공격의 시간 간격은 `LastAction` 하나를 공유하며 각각 `WalkSpeed`, `AttackSpeed`(ms)로 판정한다.
- 루프는 `foreach`이고 각 몬스터 처리가 `try/catch`로 감싸져 있다. 예외 시 콘솔에 `spawner fail :이름 맵/x:y` 와 스택을 출력하고 그 몬스터를 `Alive = false`로 만든다. `World.cs:356-362`
- `MaxAggro`를 벗어나면 타겟을 해제한다. 따라서 원거리 사거리는 `MaxAggro` 이하여야 한다.

### 1.3 몬스터 데이터 출처
- `Name, Level, HP, Dam, AC, Hit, XP, Color, MinAggro, MaxAggro, WalkSpeed, AttackSpeed`는 MySQL `monstermaster` 테이블의 행(`MonsterData`)에서 읽는다. `Monster.cs:74-85`, `GameData.cs:27-38`
- 스크립트 클래스는 `INDEX`, `SpawnTime`, `Race`, `Loot`만 정의한다. 피그미: `script/monster/demon/Pigmy.cs`, `INDEX = 77`. 변종 `PigmyRed/Blue/Green/King`, `ItemPigmy`가 같은 폴더에 있다.
- 스폰 예: `model.Spawnere.AddMonster("Pigmy", i, "초보", new Point2D(9, 25), 1, 1, true);` `script/monster/SpawnerMonster.cs:41`

### 1.4 플레이어 마법 구조 (몬스터가 그대로 쓸 수 없는 이유)
- `Spell.Caster`는 `Player` 타입이다. `script/spells/base/Spell.cs:49`
- `Spell.Level` getter는 `Caster.Name`, `Caster.GetStat(...)`, `Caster.Level`을 읽는다. `Caster`가 null이면 NullReferenceException. `Spell.cs:93-118`
- `Spell` 생성자는 `BaseSpellbook` 아이템을 받는다(`Spell.cs:80-92`). `FireBall()` 생성자는 `new script.item.FireBallBook(1)`을 만들며(`FireBall.cs:36-39`), `Item(int)` 생성자는 `Serial.NewItem`으로 시리얼을 발급한다(`Item.cs:76-86`). 즉 `new FireBall()`을 호출하면 매번 아이템 시리얼이 소모된다.
- 피해 계산 `Player.TakeDamage(Player player, Spell spell)`은 시전자 `player.Hit`, `player.GetStat("men"/"str"/"dex")`를 사용한다. `Player.cs:1921-1968`
- 따라서 몬스터 마법은 `Spell` 객체를 재사용하지 않고 연출 데이터(시퀀스·효과음)만 가져와 몬스터 쪽에 별도 공격 메서드를 만든다.

### 1.5 연출 패킷 (시리얼만 받는다)
| 패킷 | 시그니처 | 위치 |
|---|---|---|
| 발사체 | `CurveMagic(int objectID, short X, short Y, SpellSequence spellani)` | `model/Packets.cs:757-777` |
| 효과음 | `EffectSound(short index)` | `Packets.cs:264-275` |
| 방향 전환 | `ChangeFace(Serial ser, short face)` | `Packets.cs:254-262` |
| 피격 | `HitAnimation(Serial, byte)` — `Player.HPCur` setter가 보냄 | `Packets.cs:244-252` |

- 플레이어 파이어볼 시전 코드는 `CurveMagic(player.m_Serial, castx, casty, Seq)`를 맵 전체에 보낸다. `script/spells/common/FireBall.cs:52-53`
- 서버는 이미 몬스터 시리얼로 `SwingAnimation`, `MoveSpriteWalk`, `HitAnimation`을 보내고 있다(1.2절).
- `World.SendToSoundRange(QueDele p, Player playee, int range = 10)`: `playee` 주변 `range` 이내, 같은 맵, `SoundFlag == true`인 플레이어에게 전송. `World.cs:813-835`

### 1.6 시퀀스·효과음 값
| 마법 | `SpellSequence(castsprite, movingsprite, impactsprite, Thickness, Type, Speed, Streak)` | 효과음 상수 |
|---|---|---|
| FIRE BALL | `(40, 23, 15, 0, 0, 16, 0)` — `FireBall.cs:24-32` | `library.EffectSound.FireBall = 1100` — `library/Misc.cs:99` |
| ELECTRONIC BALL | `(45, 32, 18, 0, 0, 16, 0)` — `ElectronicBall.cs:24-32` | `library.EffectSound.ElectronicBall = 1200` — `Misc.cs:105` |

`SpellSequence` 클래스: `script/spells/base/SpellSequence.cs` (필드 7개, 생성자 1개).

---

## 2. 작업

### M1. 시퀀스 상수 정의 — `script/monster/Monster.cs` (namespace 안, `Monster` 클래스 밖)
```csharp
/// <summary>몬스터 원거리 공격 연출. 플레이어 마법 클래스의 Seq 값을 복사한 것이다(1.6절). Spell 객체를 만들면 아이템 시리얼이 소모되므로 생성하지 않는다.</summary>
public static class MonsterSpellSeq
{
    public static readonly script.spells.SpellSequence FireBall       = new script.spells.SpellSequence(40, 23, 15, 0, 0, 16, 0);
    public static readonly script.spells.SpellSequence ElectronicBall = new script.spells.SpellSequence(45, 32, 18, 0, 0, 16, 0);
}
```

### M2. `Monster`에 원거리 공격 속성과 메서드 추가 — `script/monster/Monster.cs` (`public virtual LootPack Loot` 아래)
```csharp
// ---- 원거리(마법) 공격. RangedSeq가 null이면 기존 근접 전용 동작 ----
public virtual script.spells.SpellSequence RangedSeq { get { return null; } }
public virtual short RangedSound { get { return 0; } }            // library.EffectSound 상수. 0이면 소리 없음
public virtual int RangedRange { get { return 0; } }              // 타일 거리. MaxAggro 이하로 둘 것
public virtual int RangedAttackSpeed { get { return AttackSpeed; } }   // ms. 기본은 DB의 ATTACKSPEED
public virtual int RangedDam { get { return Dam; } }              // 기본은 DB의 DAM

public bool CanRanged { get { return RangedSeq != null && RangedRange >= 2; } }

public virtual void RangedAttack(Player target)
{
    if (target == null || target.Loc == null) return;

    // 방향: 이동 코드와 같은 인자 순서(World.cs:320)
    Face = World.GetAngle((short)target.Loc.X, (short)target.Loc.Y, (short)m_Loc.X, (short)m_Loc.Y);
    World.SendToAll(new QueDele(m_Channel, m_Map, new ChangeFace(m_Serial, Face).Compile()));

    // 발사체와 효과음
    World.SendToAll(new QueDele(m_Channel, m_Map, new CurveMagic(m_Serial, (short)target.Loc.X, (short)target.Loc.Y, RangedSeq).Compile()));
    if (RangedSound != 0)
        World.SendToSoundRange(new QueDele(m_Channel, m_Map, new EffectSound(RangedSound).Compile()), target);

    // 피해: Attack()과 같은 공식, Dam 대신 RangedDam
    float h = ((float)Hit / ((float)target.Hit + (float)Hit)) * 200;
    if (h >= 100 || new Random().Next(0, 100) < (int)h)
    {
        var take = RangedDam - target.AC;
        if (take <= 0)
            take = 1;
        target.HPCur -= take;
    }
}
```
- `Face`는 `BaseObject.Face`(short). `ChangeFace`는 `(Serial, short)`를 받는다.

### M3. AI 분기 추가 — `model/World/World.cs:311` (`spawnrun3`, `var mobdist = ...` 바로 아래)
기존 이동 분기 `if (mobdist >= 2 && mobdist < mob.Value.MaxAggro && ...)` **앞**에 삽입한다.
```csharp
// 원거리 몬스터: 사거리 안이면 이동하지 않고 재사용 시간마다 발사
if (mob.Value.CanRanged && mobdist >= 2 && mobdist <= mob.Value.RangedRange)
{
    if (Server.tickcount.ElapsedMilliseconds - mob.Value.RangedAttackSpeed > mob.Value.LastAction)
    {
        mob.Value.LastAction = LKCamelot.Server.tickcount.ElapsedMilliseconds;
        mob.Value.RangedAttack(mob.Value.TargetP);
    }
    continue;
}
```
- `spawnrun3`는 `foreach`이므로 `continue`가 유효하다(같은 루프 안에서 이미 사용 중).
- 거리 1 이하이면 기존 근접 분기가 그대로 동작한다(근접도 가능한 몬스터).
- 사거리 밖(`RangedRange < mobdist < MaxAggro`)이면 기존 이동 분기로 접근한다.
- `spawnrun4`는 기동되지 않으므로 수정하지 않는다. 기동 루프를 바꾸는 경우에만 같은 분기를 추가한다.

### M4. 피그미에 적용 — `script/monster/demon/Pigmy.cs` (`Race` 아래)
```csharp
public override script.spells.SpellSequence RangedSeq { get { return MonsterSpellSeq.FireBall; } }
public override short RangedSound { get { return library.EffectSound.FireBall; } }
public override int RangedRange { get { return 4; } }
```
- 일렉트릭볼을 쓰는 몬스터는 `MonsterSpellSeq.ElectronicBall`, `library.EffectSound.ElectronicBall`로 바꾼다.
- `RangedRange`는 해당 몬스터의 DB `MAX_AGGRO`보다 작거나 같아야 한다(1.2절). 적용 전에 확인한다.
  ```sql
  SELECT M_INDEX, ENG_NAME, MIN_AGGRO, MAX_AGGRO, ATTACKSPEED, WALKSPEED, DAM FROM monstermaster WHERE M_INDEX = 77;
  ```
- 변종(`PigmyRed/Blue/Green/King`)에도 적용할지는 각 파일에 같은 override를 추가하는 것으로 결정한다.

### M5. (선택) 피해량을 마법 수치로 두고 싶을 때
- `RangedDam`을 override한다. 예: `public override int RangedDam { get { return 33; } }` (플레이어 FIRE BALL의 `DamBase`가 33, `FireBall.cs:15`). 플레이어 마법의 레벨·지력 보정은 적용되지 않는다(시전자가 몬스터이므로 해당 수치가 없다).

---

## 3. 검증

| 절차 | 기대 결과 |
|---|---|
| 서버 기동 후 `초보` 맵 (9,25) 근처 피그미에 거리 3~4로 접근 | 콘솔에 `spawner fail` 없음. 피그미가 다가오지 않고 멈춤 |
| 같은 위치에서 대기 | `RangedAttackSpeed`(DB ATTACKSPEED ms) 간격으로 HP 감소, `HitAnimation` 표시, 사운드 ON이면 파이어볼 효과음 |
| 클라이언트 화면 | 피그미에서 플레이어 위치로 발사체가 그려지는지 확인. 이 항목은 서버 코드로 보증되지 않으며 이 절차로만 확인된다. 그려지지 않으면 M2의 `CurveMagic` 호출을 `CreateMagicEffect`(착탄 이펙트만) 로 바꾸는 것이 대안이다 |
| 거리 1로 붙기 | 기존 근접 공격(`SwingAnimation`)으로 전환 |
| `RangedRange`보다 멀고 `MaxAggro`보다 가까운 거리 | 피그미가 접근함 |
| `MaxAggro` 밖 | 타겟 해제(기존 동작) |
| 원거리 속성을 override하지 않은 다른 몬스터 | 동작 변화 없음(`CanRanged == false`) |

콘솔에서 확인할 것: `spawner fail` 로그가 없어야 한다. 있으면 스택의 메서드명으로 M2/M3 중 어디인지 확인한다.

---

## 4. 범위 외 사항
- 몬스터 스탯 테이블(`monstermaster`)에 원거리 관련 컬럼을 추가하는 방식은 채택하지 않았다. 스크립트 override만으로 구현한다.
- 플레이어 마법 클래스(`FireBall`, `ElectronicBall`)는 수정하지 않는다.
