# LOA_s1 소환수 시스템 구현 계획 (트윈코브라 · 메듀사 · 와일드몽크 · 데들리메신저)

- 대상 프로젝트: `D:\이현상\C#\teamloa\LOA_s1` (LKCamelot.csproj, .NET Framework 4.5, C# 5 문법만 사용. 문자열 보간 `$""`, `nameof`, `?.` 사용 금지)
- 작성 기준: 2026-10-22 시점의 소스. 라인 번호는 이 시점 기준이며 수정이 진행되면 어긋난다. 위치는 "현재 코드" 블록의 문자열로 찾을 것.
- 1장은 서버 소스에서 확인한 사실만 담는다. 2~3장의 수치(지속시간, 사거리, 피해, 마나)는 **권장값**이며 운영 결정으로 바꿀 수 있도록 `Settings` 상수로 뺀다.
- 클라이언트 실행 파일의 내부 동작(어느 마법이 어떤 시전 패킷을 보내는지, 몬스터 시리얼로 보낸 발사체가 그려지는지)은 서버 소스로 확인할 수 없다. 해당 항목은 4장 검증으로만 확인된다.
- 파일 인코딩: UTF-8 with BOM 유지.
- 관련 문서: `LOA_s1_monster_ranged_spell_plan.md` (몬스터 원거리 마법). 그 문서의 M1(`MonsterSpellSeq`)이 먼저 구현되어 있으면 이 문서의 S4에서 정의하는 `SummonSeq` 대신 그것을 재사용한다. 두 문서가 `World.spawnrun3`에 분기를 추가하지만 삽입 위치가 다르므로 충돌하지 않는다(S6 참고).
- LOA_s3 이식: 6장 참고. 이 문서가 수정하는 엔진 파일은 두 프로젝트에서 동일하다.

---

## 0. 요구사항과 결정 사항

| 구분 | 내용 | 상태 |
|---|---|---|
| R1 | 소환수는 시전자를 따라다닌다 | 요청됨 |
| R2 | 소환수는 몬스터를 공격한다. 경험치(와 전리품)는 시전자가 받는다 | 요청됨 |
| R3 | 트윈코브라: 파이어볼 연출의 원거리 공격만. 근접 없음 | 요청됨 |
| R4 | 메듀사: 파이어샷 연출의 원거리 공격만. 근접 없음 | 요청됨 |
| R5 | 와일드몽크, 데들리메신저: 근접 공격 전용 | 요청됨 |
| R6 | 소환수는 아이템을 먹지 않는다. 소환수가 처치한 몬스터의 전리품은 시전자의 자동줍기(`AutoLoot`) 설정과 무관하게 **몬스터 자리 바닥에 떨어진다** | 요청됨("소환수가 아이템을 먹지 않고"). 해석은 1.5절 |
| R7 | 소환수 체력은 유한하다. 몬스터가 소환수를 공격해 HP가 0이 되면 소멸한다 | 요청됨("체력도 유한임") |
| D1 | 직업: 트윈코브라·와일드몽크 = 위저드, 데들리메신저 = 샤먼(요청에 명시). **메듀사 = 샤먼으로 가정** | 가정. 틀리면 S8의 `ClassReq` 한 줄만 바꾼다 |
| D2 | 플레이어 1명당 소환수 1마리. 재시전하면 기존 소환수를 해제하고 새로 소환 | 결정 |
| D3 | 소환수는 **몬스터의 공격은 받고**(R7), **플레이어·다른 소환수의 공격은 받지 않는다**. 소환수를 죽여도 경험치·전리품은 없다 | 결정. 플레이어 공격 차단 이유는 1.5절. PvP 적용은 후속(5장) |
| D4 | 지속시간이 끝나거나, 시전자가 로그아웃하면 사라진다. 시전자가 맵을 바꾸면 따라간다 | 결정 |
| D5 | 외형·HP·AC·명중은 `monstermaster` 기존 행(INDEX 105/60/117/20)을 그대로 쓴다. **공격력은 소환 마법의 `DamBase + DamPl*(레벨-1)`** | 결정. DB 스키마 변경 없음. 소환수 HP는 그 행의 HP(3800/4500) |
| D6 | 소환수 자체는 전리품을 떨어뜨리지 않고 경험치도 주지 않는다 | 결정 |
| D7 | 소환수가 때린 몬스터는 소환수를 우선 공격한다(탱킹). 타겟이 없으면 즉시, 플레이어를 때리고 있었으면 소환수 누적 피해가 HP/5를 넘을 때 소환수로 바꾼다. 소환수가 죽거나 `MaxAggro` 밖으로 나가면 기존 플레이어 타겟 규칙으로 돌아간다 | 결정. HP/5 기준은 기존 플레이어 어그로 전환 규칙과 같다(1.5절) |
| D8 | 소환수 HP는 회복되지 않고, 사망한 소환수는 재생성되지 않는다 | 결정 |

---

## 1. 코드에서 확인된 사실

### 1.1 소환 마법의 현재 상태 (LOA_s1 = LOA_s3 동일)
| 마법 | 파일 | 상태 |
|---|---|---|
| 트윈코브라 | `script/spells/-TwinCobra.cs` | `class TwinCobra { }` 빈 클래스. `Spell` 미상속. 스펠북 아이템(`TwinCobraBook`) 없음 |
| 와일드몽크 | `script/spells/wizard/-WildMonk.cs` | `Spell` 상속. `Name="WILD MONK"`, `SpellLearnedIcon=43`, `mType=Target2`, `DamBase=320`, `DamPl=10`, `ManaCost=-70`, `ManaCostPl=4`, `Seq` 전부 0. `UseSpell` 오버라이드 없음 |
| 데들리메신저 | `script/spells/shaman/-DeadlyMessenger.cs` | `Name="DEADLY MESSENGER"`, `SpellLearnedIcon=45`, `mType=Target2`, `DamBase=310`, `DamPl=10`, `ManaCost=-66`, `ManaCostPl=4`, `Seq=(0,0,75,0,0,0,0)`. `UseSpell` 오버라이드 없음 |
| 메듀사 | 없음 | 스펠·스펠북 모두 없음. 몬스터 `Donggul_Medusa`(INDEX 60)만 있음 |

- 파일명 접두 규칙: `-`는 미구현 스텁, `+`는 부분 구현, 접두 없음은 완전 구현. 구현 후에는 `-`를 떼고 csproj의 `Compile Include` 경로를 함께 바꿔야 한다.
  - csproj 현재 항목: `LKCamelot.csproj:579` `script\spells\shaman\-DeadlyMessenger.cs`, `:601` `script\spells\-TwinCobra.cs`, `:621` `script\spells\wizard\-WildMonk.cs`
- 스펠북: `script/item/spellbook/BaseSpellbook.cs:1056` `WildMonkBook`(`ClassReq=Class.Wizard`, `MenReq=518`, `MenReqPl=12`), `:1580` `DeadlyMessengerBook`(`ClassReq=Class.Shaman`, `MenReq=336`, `MenReqPl=9`). 둘 다 `SpellTaught`가 위 스텁 클래스를 `new` 한다.
- 스펠북 획득: `script/monster/demon/Venture.cs:268` `Donggul_Wildmonk`가 `WildMonkBook`, `:336` `Donggul_Deadlymessenger`가 `DeadlyMessengerBook`을 각 0.05로 드랍. 상점 판매 없음.
- `Spell.UseSpell` 3종의 기본 구현은 비어 있다. `script/spells/base/Spell.cs:259-268`. 즉 현재 와일드몽크·데들리메신저는 배울 수 있고 시전하면 **MP만 소모되고 아무 일도 없다**.
- 사용 중인 `SpellLearnedIcon` 값: 0 1 2 6 7 12 13 14 15 16 17 18 21 22 23 24 25 27 28 29 30 31 32 34 35 38 40 41 42 43 45 49 50 51 52 53 54 57 58 60 63 64 65 67 68 69 70 71 72 74 75. **44, 46, 47, 48이 비어 있다.** 아이콘 번호는 클라이언트의 마법 목록 인덱스이므로 트윈코브라·메듀사의 번호는 검증(4장)으로 확정한다.

### 1.2 마법 시전 경로
`io/IOClient.cs:697-767`
```csharp
case 0x1B:
case 0x3D:
case 0x19:          // 픽업
case 0x18:
    if (LKCamelot.Server.tickcount.ElapsedMilliseconds - player.CastSpeed > LastCast && ...)
    {
        ...
        int spellslot = p.ReadInt16();
        script.spells.Spell castspell = player.MagicLearned.Where(xe => xe.Slot == spellslot && xe.Level > 0).FirstOrDefault();
        ...
        if (!(castspell is script.spells.DemonDeath) && player.MPCur >= castspell.RealManaCost(player))
            player.MPCur -= castspell.RealManaCost(player);          // ← UseSpell 호출 전에 MP를 뺀다
        ...
        switch (data[0])
        {
            case 0x19: castspell.UseSpell(player); return;                              // Casted
            case 0x1B: ... castspell.UseSpell(player, castx, casty); return;             // Coord
            case 0x18:
            case 0x3D: ... castspell.UseSpell(player, castonid, castx, casty); return;   // Target
        }
    }
```
- 어느 오버로드가 불리는지는 **클라이언트가 보내는 opcode**가 결정한다. 서버의 `Spell.mType`은 `CastHandler.HandleCast`에서만 쓰이고, `CastHandler`는 `IOClient`에서 호출되지 않는다(grep 결과 `UseSpell` 호출은 `IOClient.cs:744,753,762` 세 곳뿐). 따라서 소환 마법은 **세 오버로드를 모두 구현**해 opcode와 무관하게 동작하게 한다.
- MP는 `UseSpell` 전에 차감된다. `RealManaCost`는 `ManaCost < 0`이면 `|ManaCost|%`를 MP 비율로 쓴다. `Spell.cs:119-138`. 와일드몽크의 `-70, +4/레벨`은 레벨 8에서 98%, 레벨 9부터 100%를 넘어 **영원히 시전 불가**가 된다. S7에서 바로잡는다.
- 마법 습득: `Player.LearnSpell(BaseSpellbook)` `model/Objects/Player.cs:964-1002`. 클래스·스탯 조건만 보고 `spellb.SpellTaught`를 `m_MagicLearned`에 넣는다. 저장은 타입명 문자열(`MagicLearnedString`, `Player.cs:700`), 복원은 `Type.GetType("LKCamelot.script.spells." + 타입명)`(`LoadMagic`, `Player.cs:714-748`). 클래스명을 바꾸지 않으면 기존 저장 데이터와 호환된다.
- `Spell.Level`(`Spell.cs:93-118`)은 `Caster`의 스탯으로 실제 적용 레벨을 계산한다. `Caster`는 `LearnSpell`/`LoadMagic`에서 넣어 준다.

### 1.3 몬스터 클래스와 데이터
- `script/monster/Monster.cs:33` `public class Monster : BaseObject`. `BaseObject`(`model/Objects/BaseObject.cs`) 필드: `m_Channel, m_Serial, m_Map, m_Loc, Face(short), m_Buffs`.
- 스탯은 전부 MySQL `monstermaster` 행에서 읽는다. `Monster.cs:74-85`, `GameData.cs:44-58`(`GetMob(int index)`는 `M_INDEX`로 `DataTable.Select`). `Name, Level, HP, Dam, AC, Hit, XP, Color, MinAggro, MaxAggro, WalkSpeed, AttackSpeed`는 **non-virtual**이라 override할 수 없다.
- 스크립트가 정의하는 것: `INDEX`(virtual, `:61`), `SpawnTime`(`:87`), `AliveTime`(`:88`), `Race`(`:89`), `Loot`(`:93`).
- 생성자 `Monster(Serial serial) : base(serial) { HPCur = HP; }` `:102-106`. `HP`가 `MonsterData`를 읽으므로 **해당 INDEX 행이 DB에 없으면 생성자에서 NullReferenceException**.
- `MobType` 필드(`:42`)와 enum(`:24-31`: `ShortDistMob=1, LongDistMob=2, ShortDistSummonmob=4, LongDistSummonmob=8, Event=16`). `Summonmob` 값은 어디서도 쓰이지 않는다. `Event`만 쓰인다(아래).
- `Alive` setter `:284-346`:
  - `false`: `LastSpawn` 갱신, `DeleteObject` 브로드캐스트, **`MobType`에 `Event`가 있으면 `World.NewMonsters[ch]`에서 즉시 제거**.
  - `true`(죽어 있다가): `HPCur = HP`, `Target = 0`, `SpawnLoc_List`에서 위치 선택(`RandomSpawn == false`면 그 좌표 그대로), `CreateMonster` 브로드캐스트.
- `HPCur` setter `:348-371`: 0 이하가 되면 `Alive = false`.
- 런타임 몬스터 생성 예(GM `#몹소환`): `io/IOClientChat.cs:719-739`. `Activator`로 만든 뒤 `mob.m_Loc = ...; mob.MobType |= MobType.Event; mob.Alive = true; World.NewMonsters[ch].TryAdd(Spawnere.temps++, mob);`
- `Spawnere.AddMonster(Monster mob)` `model/World/Spawner.cs:87-93`: `World.NewMonsters[mob.m_Channel].TryAdd(mob.m_Serial, mob)`.
- 소환수로 쓸 4종의 DB 행 (`lastking.sql`; 실제 운영 DB도 같은지 4장에서 확인):

| M_INDEX | ENG_NAME | SPRITE_ID | HP | AC | HIT | DAM | XP | WALK/ATK(ms) | 기존 스크립트 |
|---|---|---|---|---|---|---|---|---|---|
| 105 | TWIN COBRA | 201 | 3800 | 250 | 450 | 350 | 80000 | 1000/1000 | `Venture.cs:174` `Donggul_TwinCobra`, `Race.Animal` |
| 60 | MEDUSA | 200 | 3800 | 250 | 450 | 350 | 80000 | 1000/1000 | `Venture.cs:106` `Donggul_Medusa` |
| 117 | WILD MONK | 202 | 4500 | 275 | 550 | 500 | 90000 | 1000/1000 | `Venture.cs:243` `Donggul_Wildmonk` |
| 20 | DEADLY MESSENGER | 203 | 4500 | 275 | 550 | 500 | 90000 | 1000/1000 | `Venture.cs:309` `Donggul_Deadlymessenger` |

- `CreateMonster` 패킷(`model/Packets.cs:417-457`)은 `m_MonsterID >= 200`이면 frame type 2를 쓴다. 위 4종은 모두 200 이상이며 동굴 몬스터로 이미 정상 표시되고 있다.

### 1.4 몬스터 AI 루프
- 기동되는 루프는 `World.spawnrun3(int channel)` `model/World/World.cs:193-366`. `Server.cs:156-165`에서 채널(마을)별 `Task`로 시작. `spawnrun4`는 호출되지 않는다.
- 한 바퀴마다 `Thread.Sleep(100)`(`:364`). 몬스터별 처리 순서:
  1. `MonsterData == null`이면 skip (`:204`)
  2. 버프 만료 처리 (`:207-219`)
  3. `Alive == false`면 `SpawnTime` 경과 시 재생성, 아니면 skip (`:221-233`)
  4. `Ball`(축구공) 전용 이동 (`:236-261`)
  5. 맵에 플레이어가 없으면 skip (`:263-265`)
  6. `Oblivion` 버프면 skip, `BaseNode`(아발론 돌) 처리 (`:267-280`)
  7. 타겟(플레이어) 획득/검증 (`:282-307`)
  8. 거리 2 이상이면 `AIStep`으로 한 칸 이동 + `MoveSpriteWalk`, 1 이하면 `Attack` + `SwingAnimation`, `MaxAggro` 밖이면 타겟 해제 (`:309-353`)
- 전체가 `try/catch`. 예외 시 `spawner fail :이름 맵/x:y`와 스택을 콘솔에 찍고 그 몬스터를 `Alive = false`로 만든다(`:356-362`).
- 몬스터의 타겟 필드는 `Serial Target; Player TargetP;`(`Monster.cs:55-56`)로 **플레이어 전용**이다. 몬스터가 몬스터(소환수)를 공격하는 경로는 없다. 공격 메서드도 `Attack(Player)`(`:374-385`) 하나다.
- 타겟 획득(`World.cs:282-296`): `Target == 0`이면 같은 맵 플레이어 중 거리 ≤ `MinAggro`인 플레이어를 레벨 오름차순으로 하나 고른다. 타겟 유지 검증(`:297-306`): 로그아웃·맵 이동·채널 불일치면 해제. 재생성 시 `Alive` setter가 `Target = 0`(`Monster.cs:303`)으로 초기화한다.
- `MoveSpriteWalk`는 **이동 전 좌표**와 `Face`를 보내고 그 다음에 `m_Loc`을 갱신한다(`World.cs:320-327`). 클라이언트가 `Face` 방향으로 한 칸 전진시키는 방식이므로 소환수 이동도 같은 순서를 지킨다.
  ```csharp
  mob.Value.Face = World.GetAngle((short)newp.X, (short)newp.Y, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y);
  World.SendToAll(new QueDele(mob.Value.m_Channel, mob.Value.m_Map, new MoveSpriteWalk(mob.Value.m_Serial, (short)mob.Value.Face, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y).Compile()));
  mob.Value.m_Loc.X = newp.X;
  mob.Value.m_Loc.Y = newp.Y;
  ```

### 1.5 피해·경험치 처리와 소환수 무적의 이유
- `Monster.TakeDamage(Player)` `:387-475`, `TakeDamage(Player, Spell)` `:477-548`, `TakeDamage(Player, Spell, short, short)` `:550-622`. 세 메서드의 뒷부분은 같은 패턴이다:
  ```csharp
  Exp.AddOrUpdate(player, take, (key, oldValue) => oldValue + take);     // 플레이어별 누적 피해
  ... if (total > (HP / 5) && Target != player.m_Serial) { Target = player.m_Serial; TargetP = player; }   // 어그로 전환
  HPCur -= take;
  World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new HitAnimation(m_Serial, ...).Compile()));
  if (HPCur <= 0)
  {
      foreach (var p in Exp)       // 피해 비율만큼 XP 분배. 같은 맵, 거리 12 이내인 플레이어만
      { ... p.Key.XP += (int)(temp * Settings.XPrate[0]); }
      Exp.Clear();
      DropLoot(player);
  }
  ```
- 따라서 **소환수가 준 피해를 `Exp`에 시전자 이름으로 누적하면 경험치는 자동으로 시전자에게 간다**(R2). 시전자는 죽는 몬스터에서 12타일 이내, 같은 맵이어야 한다.
- 전리품 `Monster.DropLoot(Player play)` `:237-282`: `play.AutoLoot`이면 아이템을 **플레이어 인벤토리로 직접** 넣고(골드는 바로 합산, 빈 칸이 없으면 플레이어 발밑), 아니면 `item.Drop(this, play)`로 **몬스터 자리 바닥**에 떨어뜨리고 `DropTime` 기록, `World.NewItems` 등록, `CreateItemGround2` 브로드캐스트. `Item.Drop(Monster mob, Player player)`(`script/item/Item.cs:539-542`)는 `Drop(mob.m_Channel, mob.m_Loc, player.Map)`. `DropLoot`를 override한 몬스터는 없다(grep).
  - 즉 `AutoLoot`가 켜진 시전자가 소환수로 처치하면 전리품이 **인벤토리로 바로 들어가 소환수가 아이템을 먹어다 주는 것처럼 보인다**. R6은 이것을 금지한 것으로 해석하여, 소환수 처치는 `AutoLoot`와 무관하게 바닥 드랍으로 강제한다(S3-c, S3-d). 소환수가 바닥 아이템을 집는 코드 경로는 원래 없다(`Item.PickUp`은 플레이어만 호출).
- 소환수 체력(R7)을 깎는 유일한 경로는 새로 만드는 `Monster.Attack(Summon)`이다(S3-e). 몬스터 AI는 `TargetP`(플레이어)만 알므로, 소환수를 타겟으로 삼는 분기를 `spawnrun3`에 추가해야 한다(S6-b).
- 플레이어 근접 공격은 `World.GetTileTarget`(`World.cs:886`)이 `NewMonsters`에서 해당 타일의 몬스터를 모두 고르고, 마법은 `Spell.SerialTarget`(`Spell.cs:174-184`)이 `NewMonsters`에서 시리얼로 고른다. 소환수도 `NewMonsters`에 들어가므로 **플레이어가 소환수를 때릴 수 있고, 기본 `TakeDamage`가 그대로 돌면 소환수를 죽여 `monstermaster.XP`(80000~90000)를 얻는 악용**이 가능하다. 소환수는 `TakeDamage` 3종을 모두 override해 무시한다(D3).
- `Player.XP` setter(`Player.cs:1709`)가 레벨업을 처리한다. `p.Key.XP += ...`만 하면 된다.

### 1.6 객체 표시 패킷과 인스턴싱
| 패킷 (`model/Packets.cs`) | 시그니처 | 용도 |
|---|---|---|
| `CreateMonster` `:417` | `(Monster item, Serial key)` | 생성. `Alive=true` setter가 맵 전체에 보냄 |
| `DeleteObject` `:177` | `(Serial obj)` | 제거 |
| `MoveSpriteWalk` `:298` | `(Serial ser, short face, short x, short y)` | 한 칸 이동(AI가 사용) |
| `MoveSpriteTele` `:310` | `(Serial ser, short face, short x, short y)` | 순간이동 |
| `SwingAnimation` `:276` | `(Serial ser, short face)` | 근접 공격 모션 |
| `ChangeFace` `:254` | `(Serial ser, short face)` | 방향 전환 |
| `CurveMagic` `:757` | `(int objectID, short X, short Y, SpellSequence)` | 발사체. 플레이어 파이어볼이 `CurveMagic(player.m_Serial, castx, casty, Seq)`로 보냄 (`FireBall.cs:53`) |
| `CreateMagicEffect` `:631` | `(int objectid, short facedir, short x, short y, byte[] sprite, byte width)` | 착탄 이펙트(별도 시리얼 필요, `World.TickQue`로 지연 삭제) |
| `HitAnimation` `:244` | `(Serial, byte)` | 피격 |
| `EffectSound` `:264` | `(short index)` | 효과음. `library.EffectSound.FireBall=1100`, `FireShot=1101`, `Attack=1406` (`library/Misc.cs:97-117`) |

- `World.SendToAll(QueDele)` `World.cs:747-777`: `QueDele(int Channel, string map, byte[])`이면 같은 채널·같은 맵의 로그인 플레이어 전원에게 보낸다. `World.SendToSoundRange(QueDele, Player playee, int range = 10)` `:813`: `playee` 주변 `range` 이내이고 `SoundFlag == true`인 플레이어에게 보낸다.
- 인스턴싱: 플레이어의 `InstancedObjects`(알고 있는 객체)와 `InstancedRangeObjects`(화면에 그려진 객체). `Player.Map` setter(`Player.cs:1045-1140`)가 맵 진입 시 `LocalMonsters`(= 그 시점 `NewMonsters` 중 같은 맵)로 `InstancedObjects`를 채우고, 이동 시 `Player.LoadInstance()`(`:1243`)가 `InstancedObjects`만 돌며 `ShowRange`(18) 진입 시 `CreateMonster`, 죽은 몬스터는 `DeleteObject`를 보낸다.
- **런타임에 추가된 몬스터는 플레이어의 `InstancedObjects`에 자동으로 들어가지 않는다.** 바닥 아이템은 생성 시 같은 맵 플레이어 전원의 `InstancedObjects`에 직접 넣어 이 문제를 피한다. `script/item/Item.cs:509-514`
  ```csharp
  var player = PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && xe.Value.m_Channel == Channel && xe.Value.Map == map).ToList();
  foreach (var p in player)
      p.Value.InstancedObjects.TryAdd(this.m_Serial, this);
  ```
  소환수도 같은 방식으로 등록한다(S4 `RegisterToPlayers`).

### 1.7 경로 탐색
- `Monster.AIStep(Map.TiledMap map, Player target)` `Monster.cs:192-235`: 플레이어와 다른 몬스터가 서 있는 타일을 임시로 벽으로 놓고 `MySolver.SearchOnce(현재, 목표)`를 한 번 호출해 **다음 한 칸**을 돌려준다.
- `Monster.AIStep(int Channel, Map.TiledMap map, Point2D Loc, string Map)` `:143-190`: 목표가 좌표인 버전(축구공이 사용). **전달한 `Point2D`를 범위 보정으로 수정하므로 복사본을 넘길 것.**
- `SpatialAStar.SearchOnce` `model/AStar/SpatialAStar.cs:158`: 시작 노드의 8방 이웃 중 걷기 가능(`IsWall == false`)한 노드만 보고 F값이 가장 좋은 한 칸을 고른다(탐욕적 한 걸음). 목표 타일이 벽이어도 그쪽으로 접근한다.
- `Map.loadedmaps[Monster.LoadMap]`으로 `TiledMap`을 얻는다(`World.cs:315`). `LoadMap`은 `Map.FullMaps[ch][m_Map].Filename`.
- 좌표 선택: `Map.SpawnPointFixed(int Channel, string map, int x, int y, int Range)` `model/World/Map2.cs:598-626`. 범위 안에서 **무작위 타일 하나**를 뽑아 벽이 아니면 돌려주고 벽이면 `null`. 호출측이 반복해야 한다(기존 코드는 `while (... == null);` 무한 루프. 소환수는 횟수 제한을 둔다).

### 1.8 시리얼
- `Serial.NewMobile`(`model/Serial.cs:19-27`): `0x10000`부터 증가, `World.m_MObjects`에 등록. `Monster()` 기본 생성자와 마법 이펙트가 사용.
- `Spawnere.temps`(`Spawner.cs:72`, 300부터): 정적 스폰과 GM 몹소환이 사용.
- 소환수는 `Serial.NewMobile`을 쓰고, 해제 시 `World.m_MObjects.TryRemove`로 정리한다(`World.Tick`이 이펙트 시리얼을 정리하는 방식과 같다. `World.cs:157-158`).

### 1.9 재사용할 플레이어 마법 수치
| 마법 | `SpellSequence(cast, moving, impact, thickness, type, speed, streak)` | 효과음 | 피해 |
|---|---|---|---|
| FIRE BALL (`common/FireBall.cs`) | `(40, 23, 15, 0, 0, 16, 0)` | `EffectSound.FireBall` | `DamBase 33, DamPl 8` |
| FIRE SHOT (`common/FireShot.cs`) | `(41, 26, 16, 0, 0, 18, 0)` | `EffectSound.FireShot` | `DamBase 165, DamPl 11` |

- `new FireBall()`을 호출하면 `FireBallBook(1)` 아이템이 생성되어 아이템 시리얼이 소모된다(`Spell` 생성자 구조). 소환수는 `Spell` 객체를 만들지 않고 **시퀀스 값만 복사**한다.
- 플레이어 피해 공식(`Monster.TakeDamage(Player, Spell)`)은 시전자의 Hit·지력을 쓴다. 소환수 피해는 별도 메서드로 계산한다(S3).

### 1.10 플레이어 상태
- 로그아웃: `Server.OnDisconnecte`(`Server.cs:237-257`)가 `player.loggedIn = false`로 만들고 `DeleteObject`를 보낸다. `IOClient.cs:1283`도 `loggedIn = false`. 별도 훅을 달지 않고 소환수 틱에서 `Owner.loggedIn`을 매번 검사하면 100ms 이내에 정리된다.
- `Player.Clear()`(`Player.cs:2337-2350`)는 로그인 로드 시 호출되어 `m_Buffs`, `InstancedObjects` 등을 비운다.
- `Player.Map` setter는 이전 맵 플레이어에게 `DeleteObject`, 새 맵 플레이어에게 `CreateChar`를 보내고 `InstancedObjects`를 갱신한다(`Player.cs:1110-1140`). 소환수가 맵을 따라갈 때 같은 순서를 따른다(S4 `FollowToMap`).
- `Player.Loc`(`:1199`)은 `Point2D`, `Player.Face`는 `BaseObject.Face`(short). `PlayerHandler.getSingleton().add[ch]`는 `Dictionary<string, Player>`이며 `.Values`로 순회한다(`Timer/WorldTimer.cs:157`).

---

## 2. 설계

### 2.1 구성 요소
| 구성 | 위치 | 역할 |
|---|---|---|
| `Settings` 소환수 상수 | `Settings.cs` | 지속시간, 이동/공격 간격, 사거리, 탐색/교전 반경, 마나 비율 |
| `Player.ActiveSummon` | `model/Objects/Player.cs` | 현재 소환수 1마리 참조. 저장하지 않음 |
| `Monster.TargetS`, `Monster.SummonAggro` | `script/monster/Monster.cs` | 몬스터의 소환수 타겟과 소환수 누적 피해(D7) |
| `Monster.TakeDamage(Player owner, Summon summon)` | `script/monster/Monster.cs` | 소환수의 공격을 받는 쪽. 명중은 소환수 Hit, 피해는 `summon.AttackDam`, 경험치는 `owner`, 어그로는 소환수, 전리품은 바닥(R6) |
| `Monster.DropLoot(Player, bool forceGround)` | `script/monster/Monster.cs` | 기존 `DropLoot` 본문을 옮긴 오버로드. `forceGround`면 `AutoLoot` 무시 |
| `Monster.Attack(Summon)` | `script/monster/Monster.cs` | 몬스터가 소환수를 때린다(R7). `Attack(Player)`와 같은 공식 |
| `Summon` (abstract) | `script/monster/summon/Summon.cs` (신규) | 소환수 공통: 소유자, 지속시간, 따라가기, 대상 탐색, 근접/원거리 공격, 맵 따라가기, 해제, 몬스터 피해 수신·사망, 플레이어 공격 무시 |
| `SummonManager` | 같은 파일 | 시전 공통 처리(기존 소환수 해제 → 생성 → 스폰 → 안내) |
| `SummonSeq` | 같은 파일 | 파이어볼·파이어샷 시퀀스 상수 (`MonsterSpellSeq`가 있으면 그것으로 대체) |
| `SummonTwinCobra`, `SummonMedusa`, `SummonWildMonk`, `SummonDeadlyMessenger` | `script/monster/summon/Summons.cs` (신규) | INDEX·종류별 설정만 가진 구체 클래스 |
| `World.spawnrun3` 분기 2개 | `model/World/World.cs` | (a) `mob is Summon`이면 `SummonTick()` 호출 후 `continue`. (b) `mob.TargetS`가 유효하면 소환수에게 이동·공격 후 `continue` |
| 스펠 4종 | `script/spells/wizard/TwinCobra.cs`, `wizard/WildMonk.cs`, `shaman/Medusa.cs`, `shaman/DeadlyMessenger.cs` | `UseSpell` 3종 모두 `SummonManager.Cast` 호출 |
| 스펠북 2종 | `script/item/spellbook/BaseSpellbook.cs` | `TwinCobraBook`, `MedusaBook` 추가 |
| csproj | `LKCamelot.csproj` | 파일 이름 변경 3건, 신규 3건 |

### 2.2 소환수 동작 규칙 (`SummonTick`, 100ms마다)
1. 소유자가 없거나 로그아웃했거나 채널이 다르거나 `Owner.ActiveSummon != this`(교체됨) → 조용히 해제.
2. 소환 후 `SummonDuration` 경과 → 해제 + 소유자에게 "소환이 해제되었습니다".
3. 소유자 맵 ≠ 내 맵 → 이전 맵에 `DeleteObject`, 새 맵의 소유자 옆으로 좌표 이동, `CreateMonster`, 새 맵 플레이어의 `InstancedObjects`에 등록. 대상 초기화.
4. 소유자와 거리 > `SummonLeashRange * 2` (맵 안 텔레포트 등) → 소유자 옆으로 순간이동(`MoveSpriteTele`).
5. 대상 검증: 대상이 죽었거나, 맵이 다르거나, 소유자로부터 `SummonLeashRange` 밖이면 버림. 대상이 없으면 소유자 기준 `SummonSearchRange` 안에서 가장 가까운 몬스터를 고름. 제외: 다른 `Summon`, `BaseNode`(아발론 돌·광석), `Ball`.
6. 대상이 있으면:
   - 원거리형(R3·R4): 거리 ≤ `RangedRange`면 `SummonRangedAttackSpeed` 간격으로 `RangedAttack` (`ChangeFace` → `CurveMagic` → 효과음 → 피해). 사거리 밖이면 접근. **근접 분기 없음.**
   - 근접형(R5): 거리 ≤ 1이면 `SummonMeleeAttackSpeed` 간격으로 `MeleeAttack` (`SwingAnimation` → 효과음 → 피해). 아니면 접근.
7. 대상이 없으면: 소유자와 거리 > `SummonFollowDist`일 때 `SummonWalkSpeed` 간격으로 소유자 쪽으로 한 칸(R1).
- 피해는 모두 `target.TakeDamage(Owner, this)`로 들어가므로 경험치는 `Owner`에게 누적된다(R2). 처치 시 전리품은 `DropLoot(Owner, true)`로 **몬스터 자리 바닥**에 떨어진다(R6). 소유자가 직접 집어야 한다.
- 몬스터 쪽 어그로(D7): `TakeDamage(Owner, Summon)`에서 몬스터의 `SummonAggro`를 누적하고, `TargetS == null && Target == 0`이면 즉시, 아니면 `SummonAggro > HP/5`가 되는 순간 `TargetS = 소환수`로 둔다. `spawnrun3`의 S6-b 분기가 `TargetS`가 살아 있고 `MaxAggro` 안이면 플레이어 타겟보다 먼저 처리한다. 소환수가 죽거나 멀어지면 `TargetS = null`이 되어 기존 플레이어 규칙으로 돌아간다. 몬스터가 소환수와 교전 중일 때 플레이어가 더 많이 때려도 소환수가 살아 있는 동안은 소환수를 공격한다(단순화. 바꾸려면 S6-b에서 `Exp` 합과 `SummonAggro`를 비교해 해제).
- 소환수 체력(R7, D8): `monstermaster.HP`. 몬스터의 `Attack(Summon)`이 `Summon.TakeDamageFromMonster`를 불러 `HPCur`를 깎고 `HitAnimation`으로 HP 바를 갱신한다. 0이 되면 `HPCur` setter가 `Alive = false`(→ `DeleteObject`, `NewMonsters` 제거)로 만들고 소환수가 `Despawn`으로 정리·안내한다. 회복·재생성 없음. 플레이어·다른 소환수의 공격은 무시(D3).
- 소환수의 대상 선택: 자기를 공격 중인 몬스터(`TargetS == this`)를 가장 먼저, 그 다음 가까운 순.

### 2.3 수치 (권장값. 전부 `Settings` 상수)
| 상수 | 권장값 | 근거 |
|---|---|---|
| `SummonDuration` | `3 * Minute` | 운영 결정 |
| `SummonWalkSpeed` | 450 ms | `Player.m_MoveSpeed = 450`(`Player.cs:211`). DB의 1000ms로는 플레이어를 못 따라간다 |
| `SummonMeleeAttackSpeed` | 1000 ms | DB `ATTACKSPEED`와 같음 |
| `SummonRangedAttackSpeed` | 1500 ms | 운영 결정 |
| `SummonRangedRange` | 5 타일 | `ShowRange`(18)와 `SummonLeashRange` 안 |
| `SummonFollowDist` | 2 타일 | 바로 옆에 붙지 않게 |
| `SummonSearchRange` | 7 타일 | 소유자 기준 |
| `SummonLeashRange` | 8 타일 | 경험치 분배 조건(죽는 몬스터에서 12타일 이내) 안에 들어야 한다. 2배(16) ≤ `ShowRange` |
| `SummonManaCost` | -40 (MP 40%) | 기존 -70/+4는 레벨 9부터 시전 불가(1.2절). `ManaCostPl`은 0 |
| 소환수 HP / AC / Hit | DB 행 값(1.3절 표). 상수 아님 | `Monster.HP` 등은 non-virtual이라 코드에서 바꿀 수 없다. 동굴 몬스터와 행을 공유하므로 독립 조정이 필요하면 5장 |
| 어그로 전환 기준 | 몬스터 HP의 1/5 | 기존 플레이어 규칙(`Monster.cs:446-451`)과 동일. 상수화하지 않음 |
| 공격력 `DamBase/DamPl` | 와일드몽크 320/10, 데들리메신저 310/10 (기존 스텁 유지), 트윈코브라 200/8, 메듀사 300/10 | 트윈코브라·메듀사는 운영 결정 |

---

## 3. 작업

### S1. `Settings` 상수 — `Settings.cs` (`public static short MaxLevel` `:93` 근처, 다른 `#region` 사이)
```csharp
#region 소환수
public static int SummonDuration = 3 * Minute;        // 소환 지속시간(ms)
public static int SummonWalkSpeed = 450;              // 이동 간격(ms). Player.m_MoveSpeed와 같게
public static int SummonMeleeAttackSpeed = 1000;      // 근접 공격 간격(ms)
public static int SummonRangedAttackSpeed = 1500;     // 원거리 공격 간격(ms)
public static int SummonRangedRange = 5;              // 원거리 사거리(타일)
public static int SummonFollowDist = 2;               // 소유자와 이 거리 이하면 따라가지 않음
public static int SummonSearchRange = 7;              // 소유자 기준 대상 탐색 반경(타일)
public static int SummonLeashRange = 8;               // 소유자 기준 교전 허용 반경(타일). 밖의 대상은 버림
public static int SummonManaCost = -40;               // 음수 = MP 비율(%). Spell.RealManaCost 규칙
#endregion
```

### S2. `Player.ActiveSummon` — `model/Objects/Player.cs`
`:221` `public ConcurrentDictionary<Serial, BaseObject> InstancedRangeObjects = ...;` 아래에 추가:
```csharp
public script.monster.Summon ActiveSummon;      // 현재 소환수(1마리). 저장하지 않는다
```
`Clear()`(`:2337`) 본문 끝에 추가:
```csharp
ActiveSummon = null;
```
- `BinarySave`는 필드를 명시적으로 나열해 SQL을 만들므로 필드 추가가 저장에 영향을 주지 않는다.

### S3. `Monster` 수정 — `script/monster/Monster.cs`

**S3-a. 필드 추가** — `public Player TargetP;`(`:56`) 아래
```csharp
public Summon TargetS;          // 소환수 타겟. 살아 있고 MaxAggro 안이면 플레이어 타겟보다 우선(D7). spawnrun3 S6-b가 사용
public int SummonAggro;         // 소환수가 누적한 피해. HP/5를 넘으면 타겟을 소환수로 바꾼다
```

**S3-b. 재생성 시 초기화** — `Alive` setter 안의 `Target = 0;`(`:303`) 바로 아래
```csharp
TargetS = null;
SummonAggro = 0;
```

**S3-c. 전리품 바닥 강제 오버로드(R6)** — `public virtual void DropLoot(Player play)`(`:237-282`)
기존 메서드는 본문을 비우고 새 오버로드에 위임한다. 본문은 그대로 옮기되 조건 한 곳만 바뀐다.
```csharp
public virtual void DropLoot(Player play)
{
    DropLoot(play, false);
}

/// <summary>forceGround면 play.AutoLoot을 무시하고 몬스터 자리 바닥에 떨어뜨린다(소환수 처치, R6).</summary>
public virtual void DropLoot(Player play, bool forceGround)
{
    if (Loot != null)
    {
        foreach (var loot in Loot.m_Entries)
        {
            if (loot.TryDrop())
            {
                var inst = Activator.CreateInstance(Type.GetType(loot.t_item.ToString()));
                if (inst is script.item.Gold)
                {
                    var amount = (int)(loot.m_Quantity.Roll() * Settings.GOLDRate[0]);
                    (inst as script.item.Gold).Quantity = amount;
                }
                if (play.AutoLoot && !forceGround)              // ← 유일한 변경점. 나머지 두 분기는 기존 코드 그대로
                {
                    /* 기존 AutoLoot 분기(인벤토리 지급) 그대로 */
                }
                else
                {
                    /* 기존 바닥 드랍 분기: Drop(this, play) → DropTime → NewItems.TryAdd → CreateItemGround2 브로드캐스트. 그대로 */
                }
                return;
            }
        }
    }
}
```
- `DropLoot`를 override한 하위 클래스는 없다(grep `override void DropLoot`). 기존 호출처 `:471, :545, :617`은 `DropLoot(player)` 그대로 두면 동작이 변하지 않는다.

**S3-d. 소환수 공격 수신 + 공통 꼬리** — `TakeDamage(Player, Spell, short, short)`(`:550-622`) **뒤**, 클래스 닫는 중괄호 앞에 추가. 기존 세 `TakeDamage`는 수정하지 않는다.
```csharp
/// <summary>
/// 소환수의 공격. 명중은 소환수 Hit, 피해는 소환수 AttackDam(소환 마법 수치).
/// 경험치는 Exp에 누적된 소유자(owner)에게, 어그로는 소환수에게(D7), 전리품은 바닥에(R6).
/// </summary>
public virtual void TakeDamage(Player owner, Summon summon)
{
    if (owner == null || summon == null || !Alive)
        return;

    float h = ((float)summon.Hit / ((float)summon.Hit + (float)Hit)) * 200;
    if (h >= 100 || new Random().Next(0, 100) < (int)h)
    {
        int take = summon.AttackDam - AC;
        if (take < 1)
            take = 1;
        if (HPCur - take <= 0)
            take = HPCur;

        // 어그로: 소유자가 아니라 소환수가 받는다
        SummonAggro += take;
        if (TargetS == null && Target == 0)
            TargetS = summon;
        else if (TargetS != summon && SummonAggro > (HP / 5))
            TargetS = summon;

        ApplyDamageFrom(owner, take, true);
    }
}

/// <summary>
/// TakeDamage 3종의 공통 꼬리(경험치 지분 누적·HP·피격 연출·사망 시 XP 분배·전리품)를 옮긴 것. 어그로 전환은 호출측이 한다.
/// groundLoot면 전리품을 AutoLoot 무시하고 바닥에 떨어뜨린다. 신규 경로(소환수)만 사용한다.
/// </summary>
protected void ApplyDamageFrom(Player player, int take, bool groundLoot)
{
    Exp.AddOrUpdate(player, take, (key, oldValue) => oldValue + take);

    HPCur -= take;
    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new HitAnimation(m_Serial,
        Convert.ToByte(((((float)m_HPCur / (float)HP) * 100) * 1))).Compile()));

    if (HPCur <= 0)
    {
        foreach (var p in Exp)
        {
            if (this.m_Channel != p.Key.m_Channel)
                continue;
            if (this.m_Map != p.Key.Map)
                continue;
            if (World.Dist2d(this.m_Loc.X, this.m_Loc.Y, p.Key.Loc.X, p.Key.Loc.Y) > 12)
                continue;

            float temp = (float)p.Value / this.HP;      // 피해입힌 체력 / 총 체력
            temp = XP * temp;                           // 총경험치를 나눔

            var currMap = model.Map.FullMaps[this.m_Channel].Where(Xe => Xe.Key == this.m_Map).FirstOrDefault().Value;
            if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                temp = 0;

            try
            {
                checked
                {
                    if (p.Key.Promo > 0)
                    {
                        temp = (int)(temp * 0.01);
                        p.Key.XP += (int)(temp * Settings.XPrate[0]);
                    }
                    else
                        p.Key.XP += (int)(temp * Settings.XPrate[0]);
                }
            }
            catch (OverflowException)
            {
                p.Key.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "더 이상 경험치를 누적할 수 없습니다.").Compile());
            }
        }
        Exp.Clear();
        SummonAggro = 0;
        TargetS = null;
        DropLoot(player, groundLoot);          // 소환수 처치 → 바닥(R6). 소유자가 직접 집는다
    }
}
```
- `m_HPCur`는 `Monster`의 private 필드이므로 같은 클래스 안에서 접근 가능.
- `Summon` 타입은 S4에서 같은 namespace(`LKCamelot.script.monster`)에 만든다.
- (선택, 별도 커밋) 기존 세 `TakeDamage`의 꼬리를 `ApplyDamageFrom(player, take, false)` 호출로 바꿔 중복을 없앨 수 있다. 바꾸는 경우 어그로 전환 블록은 호출측에 남겨야 하고, `TakeDamage(Player, Spell)` 두 버전에는 채널 검사와 `OverflowException` 처리가 없었다는 차이가 있으니 동작 변화를 인지하고 할 것.

**S3-e. 몬스터가 소환수를 공격(R7)** — `Attack(Player player)`(`:374-385`) 바로 아래
```csharp
/// <summary>소환수 공격. Attack(Player)와 같은 공식(명중: Hit 비율, 피해: Dam - AC, 최소 1). spawnrun3 S6-b가 호출한다.</summary>
public virtual void Attack(Summon target)
{
    if (target == null || !target.Alive)
        return;

    float h = ((float)Hit / ((float)target.Hit + (float)Hit)) * 200;
    if (h >= 100 || new Random().Next(0, 100) < (int)h)
    {
        var take = Dam - target.AC;
        if (take <= 0)
            take = 1;
        target.TakeDamageFromMonster(this, take);
    }
}
```
- `Attack(mob.Value.TargetP)` 기존 호출은 인자가 `Player`라 그대로 `Attack(Player)`로 묶인다. `Summon`은 `Player`가 아니므로 오버로드 충돌이 없다.

### S4. `Summon` 기반 클래스 — `script/monster/summon/Summon.cs` (신규, UTF-8 with BOM)
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using LKCamelot.model;

namespace LKCamelot.script.monster
{
    /// <summary>소환수 원거리 공격 연출. 플레이어 마법 클래스의 Seq 값 복사(1.9절). Spell 객체를 만들면 아이템 시리얼이 소모되므로 만들지 않는다.
    /// LOA_s1_monster_ranged_spell_plan.md의 MonsterSpellSeq가 이미 있으면 이 클래스를 지우고 그것을 쓴다.</summary>
    public static class SummonSeq
    {
        public static readonly script.spells.SpellSequence FireBall = new script.spells.SpellSequence(40, 23, 15, 0, 0, 16, 0);
        public static readonly script.spells.SpellSequence FireShot = new script.spells.SpellSequence(41, 26, 16, 0, 0, 18, 0);
    }

    /// <summary>
    /// 플레이어 소환수. 외형·HP·AC·Hit는 monstermaster 행(INDEX)에서, 공격력은 소환 마법에서 받는다.
    /// World.spawnrun3가 100ms마다 SummonTick()을 호출한다.
    /// 몬스터의 공격(Monster.Attack(Summon))은 받아 HP가 0이면 소멸한다. 플레이어·다른 소환수의 공격은 무시하고, 전리품·경험치를 주지 않는다.
    /// </summary>
    public abstract class Summon : Monster
    {
        public Player Owner;
        public script.spells.Spell SourceSpell;
        public long SummonedAt;                 // Server.tickcount 기준(ms)
        public int AttackDam;                   // 소환 시점에 계산: DamBase + DamPl * (Level - 1)
        public Monster TargetM;                 // 공격 대상 몬스터. Monster.Target/TargetP는 Player 전용이라 별도 필드
        long LastMove, LastAttack;

        // ---- 종류별 설정(구체 클래스가 override) ----
        public virtual bool IsRanged { get { return false; } }
        public virtual script.spells.SpellSequence RangedSeq { get { return null; } }
        public virtual short RangedSound { get { return 0; } }
        public virtual int RangedRange { get { return Settings.SummonRangedRange; } }

        public override int SpawnTime { get { return int.MaxValue; } }     // 재생성 금지(안전장치). 실제 제거는 MobType.Event로 즉시 된다
        public override LootPack Loot { get { return null; } }

        protected Summon(Player owner, script.spells.Spell spell)
            : base(Serial.NewMobile)            // Monster(Serial) 생성자가 HPCur = HP 를 수행. INDEX 행이 DB에 없으면 여기서 예외
        {
            Owner = owner;
            SourceSpell = spell;
            m_Channel = owner.m_Channel;
            m_Map = owner.Map;
            MobType |= script.monster.MobType.Event;   // Alive=false 시 World.NewMonsters에서 즉시 제거(Monster.Alive setter)
            RandomSpawn = false;                        // SpawnLoc_List[0] 좌표를 그대로 사용
            SummonedAt = Server.tickcount.ElapsedMilliseconds;
            AttackDam = spell.DamBase + spell.DamPl * (spell.Level - 1);
        }

        #region 생성 / 해제
        /// <summary>소유자 옆 빈 타일에 생성하고 맵 전체에 표시한다.</summary>
        public void Spawn()
        {
            Point2D loc = FindTileBeside(Owner.Loc);
            SpawnLoc_List.Clear();
            SpawnLoc_List.Add(loc);
            Face = Owner.Face;

            Spawnere.AddMonster(this);          // World.NewMonsters[m_Channel].TryAdd(m_Serial, this)
            Alive = true;                       // m_Loc = loc, CreateMonster 브로드캐스트
            RegisterToPlayers();
        }

        /// <summary>제거. reason이 null이면 소유자에게 메시지를 보내지 않는다.</summary>
        public void Despawn(string reason)
        {
            if (Alive)
                Alive = false;                  // DeleteObject 브로드캐스트 + NewMonsters에서 제거(Event)
            UnregisterFromPlayers();

            Serial tmp;
            World.m_MObjects.TryRemove(m_Serial, out tmp);

            if (Owner != null)
            {
                if (Owner.ActiveSummon == this)
                    Owner.ActiveSummon = null;
                if (reason != null && Owner.loggedIn && Owner.client != null)
                    Owner.client.SendPacket(new UpdateChatBox(0x21, 0x67, 1, reason).Compile());
            }
        }

        /// <summary>소유자 기준 ±1 범위에서 소유자 타일이 아닌 빈 타일. 20회 실패하면 소유자 타일.</summary>
        Point2D FindTileBeside(Point2D center)
        {
            for (int i = 0; i < 20; i++)
            {
                var p = Map.SpawnPointFixed(m_Channel, m_Map, center.X, center.Y, 1);
                if (p != null && !(p.X == center.X && p.Y == center.Y))
                    return p;
            }
            return new Point2D(center.X, center.Y);
        }

        /// <summary>같은 맵 플레이어의 InstancedObjects에 등록(1.6절. 바닥 아이템과 같은 방식). LoadInstance가 범위 진입/사망 처리를 하게 된다.</summary>
        void RegisterToPlayers()
        {
            var players = PlayerHandler.getSingleton().add[m_Channel].Values
                .Where(xe => xe.loggedIn && xe.Map == m_Map).ToList();
            foreach (var p in players)
                p.InstancedObjects.TryAdd(m_Serial, this);
        }

        void UnregisterFromPlayers()
        {
            BaseObject tmp;
            var players = PlayerHandler.getSingleton().add[m_Channel].Values
                .Where(xe => xe.InstancedObjects.ContainsKey(m_Serial)).ToList();
            foreach (var p in players)
            {
                p.InstancedObjects.TryRemove(m_Serial, out tmp);
                p.InstancedRangeObjects.TryRemove(m_Serial, out tmp);
            }
        }
        #endregion

        #region AI (World.spawnrun3에서 호출)
        /// <summary>100ms마다 호출. 예외는 spawnrun3의 try/catch가 받아 Alive=false로 만든다(그 경우 Owner.ActiveSummon은 SummonManager.Cast가 정리).</summary>
        public void SummonTick()
        {
            long now = Server.tickcount.ElapsedMilliseconds;

            // 1. 소유자 검사
            if (Owner == null || !Owner.loggedIn || Owner.m_Channel != m_Channel || Owner.ActiveSummon != this)
            {
                Despawn(null);
                return;
            }

            // 2. 지속시간
            if (now - SummonedAt > Settings.SummonDuration)
            {
                Despawn(string.Format("{0} 소환이 해제되었습니다.", Name));
                return;
            }

            // 3. 소유자가 맵을 바꿈
            if (Owner.Map != m_Map)
            {
                FollowToMap();
                return;
            }

            // 4. 소유자와 너무 멀어짐(맵 안 텔레포트 등)
            int dOwner = World.Dist2d(m_Loc, Owner.Loc);
            if (dOwner > Settings.SummonLeashRange * 2)
            {
                TeleportBesideOwner();
                return;
            }

            // 5. 대상 확보
            if (!ValidTarget())
                TargetM = FindTarget();

            if (TargetM != null)
            {
                int dTarget = World.Dist2d(m_Loc, TargetM.m_Loc);
                if (IsRanged)
                {
                    if (dTarget <= RangedRange)
                    {
                        if (now - LastAttack >= Settings.SummonRangedAttackSpeed)
                        {
                            LastAttack = now;
                            RangedAttack();
                        }
                        return;                 // 사거리 안이면 움직이지 않는다. 근접 분기 없음(R3·R4)
                    }
                }
                else if (dTarget <= 1)
                {
                    if (now - LastAttack >= Settings.SummonMeleeAttackSpeed)
                    {
                        LastAttack = now;
                        MeleeAttack();
                    }
                    return;
                }

                StepToward(TargetM.m_Loc, now);  // 사거리 밖: 접근
                return;
            }

            // 6. 대상 없음: 소유자 따라가기(R1)
            if (dOwner > Settings.SummonFollowDist)
                StepToward(Owner.Loc, now);
        }

        bool ValidTarget()
        {
            if (TargetM == null)
                return false;
            if (!TargetM.Alive || TargetM.m_Map != m_Map || TargetM.m_Channel != m_Channel || TargetM.m_Loc == null)
                return false;
            if (World.Dist2d(TargetM.m_Loc, Owner.Loc) > Settings.SummonLeashRange)
                return false;                   // 소유자에서 너무 멀어진 대상은 버린다
            return true;
        }

        Monster FindTarget()
        {
            return World.NewMonsters[m_Channel].Values
                .Where(xe => xe.Alive && xe.m_Map == m_Map && xe.m_Loc != null
                    && !(xe is Summon) && !(xe is BaseNode) && !(xe is Ball)
                    && xe.MonsterData != null
                    && World.Dist2d(xe.m_Loc, Owner.Loc) <= Settings.SummonSearchRange)
                .OrderBy(xe => xe.TargetS == this ? 0 : 1)          // 나를 공격 중인 몬스터 우선(D7)
                .ThenBy(xe => World.Dist2d(xe.m_Loc, m_Loc))
                .FirstOrDefault();
        }

        void StepToward(Point2D goal, long now)
        {
            if (now - LastMove < Settings.SummonWalkSpeed)
                return;
            LastMove = now;

            Map.TiledMap map;
            if (!Map.loadedmaps.TryGetValue(LoadMap, out map))
                return;

            // AIStep(Point2D)는 인자를 수정하므로 복사본을 넘긴다(1.7절)
            var next = AIStep(m_Channel, map, new Point2D(goal.X, goal.Y), m_Map);
            if (next.X == m_Loc.X && next.Y == m_Loc.Y)
                return;

            // 기존 AI와 같은 순서: Face 계산 → 이동 전 좌표로 MoveSpriteWalk → m_Loc 갱신 (1.4절)
            Face = World.GetAngle((short)next.X, (short)next.Y, (short)m_Loc.X, (short)m_Loc.Y);
            World.SendToAll(new QueDele(m_Channel, m_Map, new MoveSpriteWalk(m_Serial, Face, (short)m_Loc.X, (short)m_Loc.Y).Compile()));
            m_Loc.X = next.X;
            m_Loc.Y = next.Y;
            next.Dispose();
        }

        void MeleeAttack()
        {
            Face = World.AttackRange((short)TargetM.m_Loc.X, (short)TargetM.m_Loc.Y, (short)m_Loc.X, (short)m_Loc.Y);   // spawnrun3의 근접 공격과 같은 인자 순서
            World.SendToAll(new QueDele(m_Channel, m_Map, new SwingAnimation(m_Serial, Face).Compile()));
            World.SendToSoundRange(new QueDele(m_Channel, m_Map, new EffectSound(library.EffectSound.Attack).Compile()), Owner);
            TargetM.TakeDamage(Owner, this);
        }

        void RangedAttack()
        {
            Face = World.GetAngle((short)TargetM.m_Loc.X, (short)TargetM.m_Loc.Y, (short)m_Loc.X, (short)m_Loc.Y);
            World.SendToAll(new QueDele(m_Channel, m_Map, new ChangeFace(m_Serial, Face).Compile()));
            World.SendToAll(new QueDele(m_Channel, m_Map, new CurveMagic(m_Serial, (short)TargetM.m_Loc.X, (short)TargetM.m_Loc.Y, RangedSeq).Compile()));
            if (RangedSound != 0)
                World.SendToSoundRange(new QueDele(m_Channel, m_Map, new EffectSound(RangedSound).Compile()), Owner);
            TargetM.TakeDamage(Owner, this);
        }

        void FollowToMap()
        {
            string oldMap = m_Map;
            World.SendToAll(new QueDele(m_Channel, oldMap, new DeleteObject(m_Serial).Compile()));
            UnregisterFromPlayers();

            m_Map = Owner.Map;
            TargetM = null;
            m_Loc = FindTileBeside(Owner.Loc);

            World.SendToAll(new QueDele(m_Channel, m_Map, new CreateMonster(this, m_Serial).Compile()));
            RegisterToPlayers();
        }

        void TeleportBesideOwner()
        {
            TargetM = null;
            m_Loc = FindTileBeside(Owner.Loc);
            World.SendToAll(new QueDele(m_Channel, m_Map, new MoveSpriteTele(m_Serial, Face, (short)m_Loc.X, (short)m_Loc.Y).Compile()));
        }
        #endregion

        #region 피해 수신 (R7) · 플레이어 공격 무시 (D3) · 보상 없음 (D6)
        /// <summary>몬스터의 공격(Monster.Attack(Summon)). HP 바를 갱신하고 0이면 소멸. 경험치·전리품 없음. 회복·재생성 없음(D8).</summary>
        public void TakeDamageFromMonster(Monster attacker, int take)
        {
            if (!Alive || take <= 0)
                return;
            if (HPCur - take < 0)
                take = HPCur;

            HPCur -= take;                              // 0이면 HPCur setter가 Alive=false → DeleteObject 브로드캐스트 + NewMonsters 제거(Event)

            if (HPCur > 0)
                World.SendToAll(new QueDele(m_Channel, m_Map, new HitAnimation(m_Serial, Convert.ToByte(((float)HPCur / (float)HP) * 100)).Compile()));
            else
                Despawn(string.Format("{0}이(가) 쓰러져 소환이 해제되었습니다.", Name));
        }

        // 플레이어·다른 소환수의 공격은 무시한다(1.5절 악용 차단). 소환수를 죽여 XP·전리품을 얻는 경로를 막는다.
        public override void TakeDamage(Player player) { }
        public override void TakeDamage(Player player, script.spells.Spell spell) { }
        public override void TakeDamage(Player player, script.spells.Spell spell, short castx, short casty) { }
        public override void TakeDamage(Player owner, Summon summon) { }
        public override void DropLoot(Player play) { }
        public override void DropLoot(Player play, bool forceGround) { }
        public override void Attack(Player player) { }      // 소환수는 플레이어를 공격하지 않는다(spawnrun3 분기에서 호출되지도 않음)
        public override void Attack(Summon target) { }      // 소환수끼리는 공격하지 않는다
        #endregion
    }

    /// <summary>소환 마법 공통 처리. IOClient가 MP를 이미 차감한 뒤 UseSpell → 여기로 들어온다.</summary>
    public static class SummonManager
    {
        public static void Cast(Player player, script.spells.Spell spell, Func<Summon> create)
        {
            if (player == null || player.client == null)
                return;

            // D2: 기존 소환수는 해제하고 교체
            if (player.ActiveSummon != null)
            {
                if (player.ActiveSummon.Alive)
                    player.ActiveSummon.Despawn(null);
                player.ActiveSummon = null;
            }

            Summon s;
            try
            {
                s = create();                   // monstermaster에 INDEX 행이 없으면 여기서 예외(1.3절)
            }
            catch (Exception e)
            {
                Console.WriteLine(string.Format("Summon create fail: {0} {1}", spell.Name, e.Message));
                player.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, string.Format("{0} 소환에 실패했습니다.", spell.Name)).Compile());
                return;
            }

            player.ActiveSummon = s;
            s.Spawn();
            player.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, string.Format("{0} 마법을 사용했습니다.", spell.Name)).Compile());
        }
    }
}
```
- `Map`, `Spawnere`, `PlayerHandler`, `World`, `QueDele`, 패킷 클래스는 모두 `LKCamelot.model` namespace. `Monster.cs`가 같은 using으로 쓰고 있다.
- `BaseNode`, `Ball`은 `LKCamelot.script.monster`에 있다(`World.cs:238, 271`에서 참조).
- `World.TickQue`(지연 삭제 큐)는 `List<QueDele>`이며 스레드 보호가 없으므로 소환수 코드에서는 쓰지 않았다. 착탄 이펙트는 `CurveMagic`의 impact 스프라이트에 맡긴다. 4장에서 발사체가 그려지지 않으면 `CastHandler.CreateMagicEffect`(`model/CastHandler.cs:20-29`)와 같은 방식의 `CreateMagicEffect` + `TickQue` 삭제로 바꾸되, 그때는 `lock (World.TickQue)`를 추가할 것.
- `MoveSpriteTele`가 몬스터 시리얼에서 동작하지 않으면(4장) `TeleportBesideOwner`를 `DeleteObject` → 좌표 변경 → `CreateMonster` 순서로 바꾼다.

### S5. 구체 소환수 4종 — `script/monster/summon/Summons.cs` (신규, UTF-8 with BOM)
```csharp
using LKCamelot.model;

namespace LKCamelot.script.monster
{
    /// <summary>위저드. 파이어볼 원거리 전용(R3). monstermaster 105 'TWIN COBRA', SPRITE_ID 201</summary>
    public class SummonTwinCobra : Summon
    {
        public override int INDEX { get { return 105; } }
        public override Race Race { get { return Race.Animal; } }
        public override bool IsRanged { get { return true; } }
        public override script.spells.SpellSequence RangedSeq { get { return SummonSeq.FireBall; } }
        public override short RangedSound { get { return library.EffectSound.FireBall; } }
        public SummonTwinCobra(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>샤먼(D1 가정). 파이어샷 원거리 전용(R4). monstermaster 60 'MEDUSA', SPRITE_ID 200</summary>
    public class SummonMedusa : Summon
    {
        public override int INDEX { get { return 60; } }
        public override Race Race { get { return Race.Demon; } }
        public override bool IsRanged { get { return true; } }
        public override script.spells.SpellSequence RangedSeq { get { return SummonSeq.FireShot; } }
        public override short RangedSound { get { return library.EffectSound.FireShot; } }
        public SummonMedusa(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>위저드. 근접 전용(R5). monstermaster 117 'WILD MONK', SPRITE_ID 202</summary>
    public class SummonWildMonk : Summon
    {
        public override int INDEX { get { return 117; } }
        public override Race Race { get { return Race.Human; } }
        public SummonWildMonk(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }

    /// <summary>샤먼. 근접 전용(R5). monstermaster 20 'DEADLY MESSENGER', SPRITE_ID 203</summary>
    public class SummonDeadlyMessenger : Summon
    {
        public override int INDEX { get { return 20; } }
        public override Race Race { get { return Race.Demon; } }
        public SummonDeadlyMessenger(Player owner, script.spells.Spell spell) : base(owner, spell) { }
    }
}
```
- `Race`는 현재 어디서도 판정에 쓰이지 않으므로 값은 임의다. 기존 `Donggul_*` 클래스 값을 따랐다.
- `#몹소환 SummonWildMonk ...`(GM 명령)은 생성자 시그니처가 달라 동작하지 않는다. 의도된 동작이다.

### S6. AI 루프 분기 2개 — `model/World/World.cs` `spawnrun3`

**S6-a. 소환수 자체 AI** — `#region 축구공 ... #endregion`(`:236-261`) **바로 아래**, 다음 "현재 코드" 앞에 삽입한다.
```csharp
// 현재 코드 (:263)
var PlayerList = PlayerHandler.getSingleton().add[i].Where(xe => xe.Value.loggedIn && xe.Value.Map == mob.Value.m_Map);
```
삽입:
```csharp
// 소환수: 자체 AI. 아래의 플레이어 타겟 AI는 건너뛴다.
if (mob.Value is script.monster.Summon)
{
    (mob.Value as script.monster.Summon).SummonTick();
    continue;
}
```
- `spawnrun3`는 `foreach`라 `continue`가 유효하다(같은 루프에서 이미 사용 중).
- 소환수는 `Alive == false`가 되는 순간 `NewMonsters`에서 빠지므로(Event) 재생성 분기(`:221-233`)를 타지 않는다. 혹시 남아도 `SpawnTime = int.MaxValue`라 재생성되지 않는다.

**S6-b. 몬스터의 소환수 타겟 처리(R7, D7)** — `BaseNode` 처리 블록(`:271-280`) **바로 아래**, 다음 "현재 코드" 앞에 삽입한다.
```csharp
// 현재 코드 (:282)
if (mob.Value.Target == 0)
```
삽입:
```csharp
// 소환수 타겟(S3-a). 살아 있고 MaxAggro 안이면 플레이어 타겟보다 먼저 처리한다. 기존 이동/공격 코드(:311-346)와 같은 순서·간격.
if (mob.Value.TargetS != null)
{
    var s = mob.Value.TargetS;
    if (!s.Alive || s.m_Map != mob.Value.m_Map || s.m_Channel != mob.Value.m_Channel || s.m_Loc == null
        || World.Dist2d(mob.Value.m_Loc, s.m_Loc) > mob.Value.MaxAggro)
    {
        mob.Value.TargetS = null;                       // 아래 플레이어 타겟 규칙으로 계속
    }
    else
    {
        var sdist = World.Dist2d(mob.Value.m_Loc, s.m_Loc);
        if (sdist >= 2 && Server.tickcount.ElapsedMilliseconds - mob.Value.WalkSpeed > mob.Value.LastAction)
        {
            mob.Value.LastAction = LKCamelot.Server.tickcount.ElapsedMilliseconds;
            var newp = mob.Value.AIStep(i, Map.loadedmaps[mob.Value.LoadMap], new Point2D(s.m_Loc.X, s.m_Loc.Y), mob.Value.m_Map);
            if (!(newp.X == mob.Value.m_Loc.X && newp.Y == mob.Value.m_Loc.Y))
            {
                mob.Value.Face = World.GetAngle((short)newp.X, (short)newp.Y, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y);
                World.SendToAll(new QueDele(mob.Value.m_Channel, mob.Value.m_Map, new MoveSpriteWalk(mob.Value.m_Serial, (short)mob.Value.Face, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y).Compile()));
                mob.Value.m_Loc.X = newp.X;
                mob.Value.m_Loc.Y = newp.Y;
            }
            newp.Dispose();
        }
        else if (sdist <= 1 && Server.tickcount.ElapsedMilliseconds - mob.Value.AttackSpeed > mob.Value.LastAction)
        {
            mob.Value.LastAction = LKCamelot.Server.tickcount.ElapsedMilliseconds;
            mob.Value.Attack(s);                            // Monster.Attack(Summon) → Summon.TakeDamageFromMonster
            World.SendToAll(new QueDele(mob.Value.m_Channel, mob.Value.m_Map, new SwingAnimation(mob.Value.m_Serial,
                World.AttackRange((short)s.m_Loc.X, (short)s.m_Loc.Y, (short)mob.Value.m_Loc.X, (short)mob.Value.m_Loc.Y)).Compile()));
        }
        continue;                                           // 소환수와 교전 중에는 플레이어 타겟 처리를 하지 않는다
    }
}
```
- `AIStep(int, TiledMap, Point2D, string)`은 좌표 목표 버전(축구공이 사용, 1.7절). 소환수 타일은 다른 몬스터 타일로 벽 처리되어 인접 칸까지 접근한다.
- `MoveSpriteWalk`는 기존 코드와 같이 **이동 전 좌표**를 보낸다(1.4절).
- `LOA_s1_monster_ranged_spell_plan.md`의 M3는 `var mobdist = ...`(`:309`) 아래에 삽입된다. S6-a(`:263` 앞)와 S6-b(`:282` 앞)는 그보다 앞이므로 세 수정이 공존한다. 원거리 몬스터가 소환수에게 원거리 공격을 하게 하려면 M3의 `RangedAttack(Player)`에 `Summon` 버전을 추가해야 하며 이 문서 범위 밖이다.
- `spawnrun4`는 기동되지 않으므로 수정하지 않는다.

### S7. 소환 스펠 4종
공통 규칙: 클래스명은 유지(저장 데이터 호환, 1.2절). `UseSpell` 3종을 모두 구현. `ManaCostPl = 0`.

**S7-a. `script/spells/wizard/-WildMonk.cs` → `script/spells/wizard/WildMonk.cs`로 이름 변경 후 내용 교체**
```csharp
using System;

namespace LKCamelot.script.spells
{
    /// <summary>위저드 소환: 와일드몽크(근접 전용)</summary>
    public class WildMonk : Spell
    {
        public override string Name { get { return "WILD MONK"; } }
        public override int SpellLearnedIcon { get { return 43; } }
        public override LKCamelot.library.MagicType mType { get { return LKCamelot.library.MagicType.Casted; } }

        public override int DamBase { get { return 320; } }              // 소환수 공격력 = DamBase + DamPl*(Level-1)
        public override int DamPl { get { return 10; } }
        public override int ManaCost { get { return Settings.SummonManaCost; } }
        public override int ManaCostPl { get { return 0; } }
        public override SpellSequence Seq { get { return new SpellSequence(0, 0, 0, 0, 0, 0, 0); } }

        public WildMonk() : base(new script.item.WildMonkBook(1)) { }

        public override void UseSpell(model.Player player)
        {
            script.monster.SummonManager.Cast(player, this, () => new script.monster.SummonWildMonk(player, this));
        }
        public override void UseSpell(model.Player player, short X, short Y) { UseSpell(player); }
        public override void UseSpell(model.Player player, int castonid, short castx, short casty) { UseSpell(player); }
    }
}
```

**S7-b. `script/spells/shaman/-DeadlyMessenger.cs` → `script/spells/shaman/DeadlyMessenger.cs`** — 위와 동일 구조. 차이: `Name "DEADLY MESSENGER"`, `SpellLearnedIcon 45`, `DamBase 310`, `DamPl 10`, 생성자 `base(new script.item.DeadlyMessengerBook(1))`, `new script.monster.SummonDeadlyMessenger(player, this)`. 기존 `Seq`의 impact 75는 쓰이지 않으므로 전부 0으로 둔다.

**S7-c. `script/spells/-TwinCobra.cs` 삭제 → `script/spells/wizard/TwinCobra.cs` 신규** — 동일 구조. `Name "TWIN COBRA"`, `SpellLearnedIcon 44`(**검증 필요**, 1.1절), `DamBase 200`, `DamPl 8`, 생성자 `base(new script.item.TwinCobraBook(1))`(S8), `new script.monster.SummonTwinCobra(player, this)`.

**S7-d. `script/spells/shaman/Medusa.cs` 신규** — 동일 구조. `Name "MEDUSA"`, `SpellLearnedIcon 46`(**검증 필요**), `DamBase 300`, `DamPl 10`, 생성자 `base(new script.item.MedusaBook(1))`(S8), `new script.monster.SummonMedusa(player, this)`.

- `Settings`는 `LKCamelot.Settings`. 스펠 파일들이 이미 `Settings.Second` 등을 직접 참조한다(`-TwinCobra.cs` 이외 다수).
- 람다 `() => new ...`는 C# 3 이상 문법으로 .NET 4.5 프로젝트에서 문제없다.

### S8. 스펠북 2종 추가 — `script/item/spellbook/BaseSpellbook.cs`
`DeadlyMessengerBook` 클래스(`:1580-1606`) 뒤, `#endregion` 앞에 추가.
```csharp
public class TwinCobraBook : BaseSpellbook
{
    public override string Name { get { return "BOOK OF TWIN COBRA"; } }
    public override int MenReq { get { return 400; } }          // 권장값. WildMonkBook 518/12, DeadlyMessengerBook 336/9 참고
    public override int MenReqPl { get { return 10; } }
    public override Class ClassReq { get { return Class.Wizard; } }

    public override ulong BuyPrice { get { return 10000; } }
    public override int SellPrice { get { return 50000; } }

    public override spells.Spell SpellTaught { get { return new spells.TwinCobra(); } }

    public TwinCobraBook() : base(3) { }
    public TwinCobraBook(Serial serial) : base(serial) { m_ItemID = 3; }
}

public class MedusaBook : BaseSpellbook
{
    public override string Name { get { return "BOOK OF MEDUSA"; } }
    public override int MenReq { get { return 450; } }          // 권장값
    public override int MenReqPl { get { return 10; } }
    public override Class ClassReq { get { return Class.Shaman; } }   // D1 가정. 위저드면 Class.Wizard

    public override ulong BuyPrice { get { return 10000; } }
    public override int SellPrice { get { return 50000; } }

    public override spells.Spell SpellTaught { get { return new spells.Medusa(); } }

    public MedusaBook() : base(3) { }
    public MedusaBook(Serial serial) : base(serial) { m_ItemID = 3; }
}
```
- `WildMonkBook`, `DeadlyMessengerBook`은 수정하지 않는다(`SpellTaught`가 교체된 스펠 클래스를 그대로 가리킨다).

### S9. csproj — `LKCamelot.csproj`
| 현재 | 변경 |
|---|---|
| `:579` `<Compile Include="script\spells\shaman\-DeadlyMessenger.cs" />` | `script\spells\shaman\DeadlyMessenger.cs` |
| `:601` `<Compile Include="script\spells\-TwinCobra.cs" />` | `script\spells\wizard\TwinCobra.cs` |
| `:621` `<Compile Include="script\spells\wizard\-WildMonk.cs" />` | `script\spells\wizard\WildMonk.cs` |
| (추가) | `<Compile Include="script\spells\shaman\Medusa.cs" />` |
| (추가) | `<Compile Include="script\monster\summon\Summon.cs" />` |
| (추가) | `<Compile Include="script\monster\summon\Summons.cs" />` |

### S10. (선택) 스펠북 드랍 — `script/monster/demon/Venture.cs`
와일드몽크·데들리메신저 책과 같은 방식으로 동굴 몬스터가 떨어뜨리게 한다.
- `Donggul_TwinCobra`의 `return new LootPack(new LootPackEntry[]`(`:192`) 블록 안에 추가: `new LootPackEntry(0.05, typeof(script.item.TwinCobraBook), "15d10+225", 1, 1, 1),`
- `Donggul_Medusa`의 같은 블록(`:124`)에 추가: `new LootPackEntry(0.05, typeof(script.item.MedusaBook), "15d10+225", 1, 1, 1),`
- 드랍 없이 GM 지급으로만 운영하려면 생략한다.

### S11. (선택) 맵 제한 — `Settings.NoSpell` (`Settings.cs:171`)
특정 맵에서 소환을 막으려면 `{ "TWIN COBRA", new List<string>{ "교환", "대전장" } }` 형태로 추가한다. `IOClient.cs:719`가 `castspell.Name`으로 검사한다. 기본은 제한 없음.

---

## 4. 검증

사전 확인 (운영 DB):
```sql
SELECT M_INDEX, ENG_NAME, SPRITE_ID, HP, AC, HIT, DAM, XP, WALKSPEED, ATTACKSPEED, MAX_AGGRO
FROM monstermaster WHERE M_INDEX IN (20, 60, 105, 117);
```
4행이 모두 있어야 한다. 없으면 `SummonManager.Cast`가 "소환에 실패했습니다"를 띄우고 콘솔에 `Summon create fail`을 찍는다.

| 절차 | 기대 결과 |
|---|---|
| 빌드 | 경고 외 오류 없음. 특히 `Summon`/`SummonManager` 네임스페이스, `Settings` 상수 참조 |
| GM으로 `WildMonkBook` 지급 후 사용 → 마법창에 아이콘 43 등록 → 시전 | 시전자 옆 1칸에 WILD MONK 생성, 채팅창 "WILD MONK 마법을 사용했습니다", MP 40% 감소. 콘솔에 `spawner fail` 없음 |
| 아무 것도 하지 않고 대기 | `SummonDuration`(3분) 후 사라지고 "WILD MONK 소환이 해제되었습니다" |
| 소환 후 걷기 | 소환수가 2칸 뒤에서 따라옴(`MoveSpriteWalk`). 450ms 간격 |
| 몬스터 7칸 이내로 접근 | 소환수가 몬스터로 이동해 거리 1에서 `SwingAnimation`, 몬스터 HP 감소(`HitAnimation`) |
| 몬스터 처치 | 시전자 XP 증가(`XPChange`). **전리품은 몬스터 자리 바닥에 떨어짐**(`CreateItemGround2`). 소환수는 그대로 남음 |
| 시전자 자동줍기(`AutoLoot`) ON 상태에서 소환수로 처치 | 그래도 바닥 드랍. 시전자가 직접 밟아야 집힘. 시전자 본인이 직접 처치한 몬스터는 기존대로 인벤토리 지급 |
| 소환수가 때리기 시작한 몬스터(타겟 없던 상태) | 몬스터가 소환수 쪽으로 이동해 거리 1에서 소환수를 공격(`SwingAnimation`). 소환수 HP 바(`HitAnimation`) 감소 |
| 시전자를 때리던 몬스터를 소환수가 공격 | 소환수 누적 피해가 몬스터 HP/5를 넘는 시점에 몬스터가 소환수로 돌아섬 |
| 소환수 HP 0 | 소환수 `DeleteObject`, 시전자에게 "...쓰러져 소환이 해제되었습니다". 시전자 XP·전리품 변화 없음. 몬스터는 다음 틱부터 시전자 등 플레이어를 타겟 |
| 소환수가 몬스터 `MaxAggro`(DB) 밖으로 벗어남 | 몬스터가 소환수 타겟을 해제하고 플레이어 규칙으로 복귀 |
| 몬스터가 시전자에게서 8칸 이상 떨어지도록 유인 | 소환수가 그 대상을 버리고 시전자에게 돌아옴 |
| 다른 플레이어가 소환수를 근접/마법 공격 | 피격 애니메이션·HP 변화·XP 없음 |
| 재시전 | 기존 소환수 `DeleteObject`, 새 소환수 생성. `ActiveSummon`은 1개 |
| 포털로 맵 이동 | 100ms 이내에 새 맵의 시전자 옆에 나타남. 이전 맵 플레이어 화면에서는 사라짐 |
| 텔레포트 마법으로 맵 안 멀리 이동(17칸 이상) | 소환수가 옆으로 순간이동(`MoveSpriteTele`). 그려지지 않으면 S4 주석대로 Delete/Create로 교체 |
| 로그아웃 | 소환수가 100ms 이내에 제거. 재로그인 시 소환수 없음 |
| `TwinCobraBook`(GM 지급) 사용 → 시전 | TWIN COBRA 생성. 몬스터 5칸 이내에서 멈춰 1.5초 간격으로 발사체(`CurveMagic`)와 파이어볼 효과음, 몬스터 HP 감소. **거리 1에서도 근접 모션 없음** |
| 트윈코브라 발사체가 화면에 그려지는지 | 서버로 보증되지 않음. 안 그려지면 S4 주석의 `CreateMagicEffect` 대안 |
| `MedusaBook` 사용 → 시전 | MEDUSA 생성, 파이어샷 연출. 샤먼만 배울 수 있음(D1) |
| 아이콘 44/46 | 클라이언트 마법창에 트윈코브라/메듀사 아이콘으로 보이는지. 다르면 1.1절의 빈 번호(47, 48)로 바꿔 재확인 |
| 시전 opcode | 어느 오버로드가 불려도 동일 동작. 확인하려면 `IOClient.cs:740` `switch (data[0])` 앞에 임시 `Console.WriteLine(data[0])` |
| 콘솔 | `spawner fail`, `Summon create fail` 로그가 없어야 한다. 있으면 스택의 메서드명으로 S3/S4 중 어디인지 확인 |

---

## 5. 범위 외 사항과 후속 과제
- 몬스터의 소환수 공격은 **근접만** 구현한다(S6-b). `LOA_s1_monster_ranged_spell_plan.md`로 원거리 몬스터가 생기면 그쪽 `RangedAttack`에 `Summon` 대상 버전을 추가해야 한다.
- 소환수 HP의 독립 조정: `Monster.HP`는 DB 행에서만 오고 동굴 몬스터와 행을 공유한다. 소환수만 다른 HP를 쓰려면 `monstermaster`에 소환수 전용 행(예: M_INDEX 300번대, 같은 SPRITE_ID)을 추가하고 S5의 `INDEX`를 바꾼다. 이 문서는 기존 행을 쓴다(D5).
- 소환수 HP 회복(시간 경과·소유자 힐 마법)과 소환수 HP 표시 패킷은 하지 않는다. `HitAnimation`으로 맞을 때만 갱신된다.
- PvP: 소환수는 플레이어를 공격하지 않고 플레이어에게 맞지도 않는다(D3). PK 규칙(`Settings.NOPK`, `Map.PKable`, `Settings.PKProtectLevel`)을 적용해 소환수를 때릴 수 있게 하는 것은 후속 과제. 그때도 `Summon.TakeDamage*`는 XP·전리품을 주지 않아야 한다.
- 전리품 바닥 드랍 강제(R6)의 반대 해석(시전자 `AutoLoot`를 존중)이 필요해지면 S3-d의 `ApplyDamageFrom(owner, take, true)`를 `false`로 바꾸는 한 곳만 수정한다.
- 로그아웃·재접속 후 소환수 유지: 하지 않는다(저장 없음).
- 시전자 사망 시 소환수: 사망 처리로 맵이 바뀌면 따라간다. 사망 시 해제가 필요하면 `Player.HPCur` setter의 사망 처리에서 `ActiveSummon.Despawn(...)`을 호출한다.
- `monstermaster` 스키마 변경, 소환수 전용 DB 행 추가: 하지 않는다(기존 4행 재사용).
- `DeadlyMessengerBook`의 `BuyPrice 1000 < SellPrice 50000` 불일치는 기존 데이터이며 이 문서 범위가 아니다.
- `BinaryIO.GetMobDBFile`(`BinarySave.cs:10-36`) 몬스터 목록 내보내기에 살아 있는 소환수가 `MobType=Event`로 포함될 수 있다. GM 몹소환과 같은 기존 동작이다.

---

## 6. LOA_s3 이식 메모
- 이 문서가 수정·참조하는 파일 중 `Monster.cs, World.cs, Spawner.cs, Spell.cs, FireBall.cs, FireShot.cs, Player.cs, Packets.cs, Misc.cs, Map2.cs, Serial.cs, BaseObject.cs, Server.cs, IOClientChat.cs, BaseSpellbook.cs, Geometry.cs, CombatHandler2.cs`는 LOA_s3와 내용이 같다(`CastHandler.cs, Serial.cs, BaseObject.cs`는 공백만 다름). `IOClient.cs`는 다른 곳이 바뀌었고 시전 처리 구간(`:697-767`)은 같다.
- 다른 점: `LKCamelot.csproj`는 s3에 `script\monster\Event.cs`(`:130`)가 추가되어 S9의 라인이 1씩 밀린다(`:580, :602, :622`). `Venture.cs`는 s3에서 `WildMonkBook`/`DeadlyMessengerBook` 드랍이 주석 처리되어 있다(`:298, :307, :385`). S10을 s3에 적용할지는 그 정책에 맞춘다. `Settings.cs`는 값이 다르지만 S1 region 추가에는 영향이 없다.
- s3는 .NET Framework 4.8이지만 이 문서의 코드는 C# 5 문법만 쓰므로 그대로 컴파일된다.
