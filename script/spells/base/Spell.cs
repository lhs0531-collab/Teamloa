using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.spells
{
    public interface ISingle
    {
    }
    public interface Wall
    {
        
    }
    public enum BuffCase
    {
        ManaAsHP = 1,
        ReflectDamage = 2,
        Triple = 4,
        Twister = 8,
        Freezing = 16,
        Wall = 32,
        Slow = 64,
    }
    
    /// <summary>
    /// 숙련도가 오르는 시점과 효과를 정하는 마법 종류. (Spell.ProfKind)
    /// </summary>
    public enum ProficiencyKind
    {
        Attack,     // 공격 마법: 몬스터에게 맞을 때 오름. 피해 +0.3%/숙련도
        Buff,       // 버프: 시간제(와콘다 등)는 걸기에 성공했을 때, 지속(멘탈소드 등)은 싸울 때 오름. 효과 +0.1%/숙련도
        Debuff,     // 디버프: 대상에게 걸기에 성공했을 때 오름. 효과 +0.1%/숙련도
        Control,    // 제어(프리징·스톤커즈·오블리비언 등): 대상에게 걸기에 성공했을 때 오름. 효과 변화 없음
        Heal,       // 회복(힐·플러스힐): 숙련도 없음 (오르지 않고 효과도 없음)
        Summon,     // 소환: 숙련도 없음 (오르지 않고 효과도 없음)
        Utility,    // 이동·기타(텔레포트 등): 쓸 때 오름. 효과 변화 없음
    }

    public class Buff
    {
        public float fAC = 0f, fDam = 0f, fHit = 0f, fACpl = 0f, fDampl = 0f, fHitpl = 0f;
        public int AC = 0, Dam = 0, Hit = 0, ACpl = 0, Dampl = 0, Hitpl = 0;

        //public int Time = 180 * Settings.Second;
        //public int TimePI = 0;

        public Point2D Loc;
        public string Map;
        public short Dir;

        public int Time = Int32.MaxValue;
        public int TimePI = 0;
        public BuffCase BuffType;

        // 이동속도 감소율(%). BuffType이 Slow일 때 몬스터의 걷기 간격에 반영된다. (Monster.EffectiveWalkSpeed)
        public int MoveSlowPercent = 0;

        // 지속 피해 주기(ms). 0보다 크면 이 버프가 걸린 몬스터는 주기마다 마법 피해를 받는다. (Monster.ProcessDot)
        public int TickInterval = 0;
    }
    
	public class Spell
	{
        public long CastTime;
        public virtual string Name { get { return ""; } }

        public Player Caster;
        public int m_Level = 1, SLevel2 = 1, Slot;

        /// <summary>마법창에 마지막으로 보낸 적용 권수. CreateSlotMagic2가 정한다. -1이면 아직 보내지 않았다.
        /// 능력치가 바뀌어 적용 권수가 달라졌을 때 그 칸만 다시 보내는 데 쓴다(Player.RefreshMagicSlots).</summary>
        public int SentLevel = -1;
        public long Cooldown;
        public library.Class ClassReq = 0;
        public int LevelReq, LevelReqPl, StrReq, StrReqPl, MenReq, MenReqPl, DexReq, DexReqPl;

        public virtual LKCamelot.library.MagicType mType { get { return 0; } }
        public virtual int SpellLearnedIcon { get { return 0; } }
        public virtual SpellSequence Seq { get { return null; } }
        public virtual Buff BuffEffect { get { return null; } }
        //public virtual LKCamelot.library.Class ClassReq { get { return 0; } }
        public virtual int Range { get { return 7; } }
        public virtual int RecastTime { get { return 300; } }
        public virtual script.item.Item SpellBook { get { return null; } }

        //데미지
        public virtual int DamBase { get { return 0; } }
        public virtual int DamPl { get { return 0; } }
        
        //마나 소모
        public virtual int ManaCost { get { return 0; } }
        public virtual int ManaCostPl { get { return 0; } }

        //가중치
        public virtual int menCoff { get { return 16; } }
        public virtual int strCoff { get { return 5000; } }
        public virtual int dexCoff { get { return 5000; } }

        //최대 권수
        public virtual int Limit { get { return 12; } }

        public Spell(script.item.BaseSpellbook item)
        {
            ClassReq = item.ClassReq;

            LevelReq = item.LevelReq;
            LevelReqPl = item.LevelReqPl;
            StrReq = item.StrReq;
            StrReqPl = item.StrReqPl;
            MenReq = item.MenReq;
            MenReqPl = item.MenReqPl;
            DexReq = item.DexReq;
            DexReqPl = item.DexReqPl;
        }
        public int Level
        {
            get 
            {
                int LowLevel;
                if (Settings.GMS.Contains(Caster.Name))
                    return m_Level;

                for (LowLevel = 0; LowLevel <= m_Level; LowLevel++)
                {
                    if (Caster.GetStat("men") < MenReq + (MenReqPl * LowLevel)
                    || Caster.GetStat("dex") < DexReq + (DexReqPl * LowLevel)
                    || Caster.GetStat("str") < StrReq + (StrReqPl * LowLevel)
                    || Caster.Level < LevelReq + (LevelReqPl * LowLevel))
                    {
                        return LowLevel;
                    }
                }
                return m_Level;
            }
            set
            {
                if (m_Level == value) return;
                m_Level = value;
            }
        }
        public int RealManaCost(Player play)
        {
                int temp = 0;
                if (ManaCost >= 0)
                    temp = ManaCost + (ManaCostPl * (Level-1));
                if (ManaCost < 0)                               // 0보다 작을 경우 퍼센트 적용
                {
                    double tt = (ManaCost*-0.01);               
                    tt = tt + ((ManaCostPl * (Level-1)) * -0.01);
                    if (this.Name == "DEMON DEATH")
                    {
                        temp = (int)(tt * play.HP);
                    }
                    else
                    {
                        temp = (int)(tt * play.MP);
                    }
                }
                return temp;
        }

        /// <summary>숙련도(SLevel2) 범위. 저장 파일에서 읽을 때도 이 범위로 맞춘다.</summary>
        public const int MinSLevel2 = 1, MaxSLevel2 = 99;

        /// <summary>
        /// 숙련도 보정을 더한 피해. 방어력을 빼기 전의 피해(take)를 넘긴다.
        /// 데몬데스는 체력 기반 공식이라 비율 대신 고정값을, 나머지 공격 마법은 비율을 더한다.
        /// </summary>
        public int ApplyProficiency(int take)
        {
            int steps = Math.Max(0, Math.Min(MaxSLevel2, SLevel2) - MinSLevel2);
            if (steps == 0 || take <= 0)
                return take;
            if (this is DemonDeath)
                return take + Settings.ProficiencyDemonDeathBonus * steps;
            return (int)(take * (1.0 + Settings.ProficiencyDamagePercent / 100.0 * steps));
        }

        /// <summary>
        /// 이 마법의 숙련도 종류. 오르는 시점과 효과가 종류마다 다르다. (ProficiencyKind 참고)
        /// </summary>
        public virtual ProficiencyKind ProfKind
        {
            get
            {
                if (this is Heal || this is PlusHeal)
                    return ProficiencyKind.Heal;
                if (this is TwinCobra || this is Medusa || this is WildMonk || this is DeadlyMessenger)
                    return ProficiencyKind.Summon;
                if (this is DemonDeath)
                    return ProficiencyKind.Attack;

                var b = BuffEffect;
                if (b != null)
                {
                    // 피해를 주는 마법(벽, 감속, 지속 피해)은 몬스터에게 맞을 때 오른다.
                    if ((b.BuffType & (BuffCase.Wall | BuffCase.Slow)) != 0 || b.TickInterval > 0 || this is Wall)
                        return ProficiencyKind.Attack;
                    if ((b.BuffType & BuffCase.Freezing) != 0 || this is Oblivion)
                        return ProficiencyKind.Control;
                    if (this is Transparency)
                        return ProficiencyKind.Utility;
                    bool lower = b.AC < 0 || b.ACpl < 0 || b.Dam < 0 || b.Dampl < 0 || b.Hit < 0 || b.Hitpl < 0
                        || b.fAC < 0 || b.fACpl < 0 || b.fDam < 0 || b.fDampl < 0 || b.fHit < 0 || b.fHitpl < 0;
                    return lower ? ProficiencyKind.Debuff : ProficiencyKind.Buff;
                }

                if (DamBase != 0 || DamPl != 0)
                    return ProficiencyKind.Attack;
                return ProficiencyKind.Utility;
            }
        }

        /// <summary>
        /// 지속 시간 없이 계속 유지되는 버프(멘탈소드·매직아머·가디언소드·트리플·트위스터·매직실드 등).
        /// 다시 걸 일이 없으므로 걸 때가 아니라 싸울 때 숙련도가 오른다. (Player.ProficiencyFromCombat)
        /// </summary>
        public bool IsLastingBuff
        {
            get
            {
                if (ProfKind != ProficiencyKind.Buff)
                    return false;
                var b = BuffEffect;
                return b != null && b.Time == Int32.MaxValue;
            }
        }

        /// <summary>공격 쪽 버프(피해 증가, 트리플·트위스터). 아니면 방어 쪽 버프로 본다.</summary>
        public bool IsAttackBuff
        {
            get
            {
                var b = BuffEffect;
                if (b == null)
                    return false;
                return b.Dam > 0 || b.Dampl > 0 || b.fDam > 0 || b.fDampl > 0
                    || (b.BuffType & (BuffCase.Triple | BuffCase.Twister)) != 0;
            }
        }

        /// <summary>
        /// 버프·디버프 효과(방어·피해·적중 가감)에 곱하는 숙련도 배율. 그 밖의 마법은 1.
        /// </summary>
        public double ProficiencyEffectScale
        {
            get
            {
                int steps = Math.Max(0, Math.Min(MaxSLevel2, SLevel2) - MinSLevel2);
                if (steps == 0)
                    return 1.0;
                var kind = ProfKind;
                if (kind == ProficiencyKind.Buff)
                    return 1.0 + Settings.ProficiencyBuffPercent / 100.0 * steps;
                if (kind == ProficiencyKind.Debuff)
                    return 1.0 + Settings.ProficiencyDebuffPercent / 100.0 * steps;
                return 1.0;
            }
        }

        // 이번 시전에서 숙련도 기회를 아직 쓰지 않았는지. 시전할 때(BeginCast) 켜지고, 첫 기회에서 꺼진다.
        bool m_CastProficiencyReady;

        /// <summary>마법을 쓸 때(IOClient 시전 처리, 마나를 쓴 뒤) 부른다. 이번 시전의 숙련도 기회를 1번 준다.</summary>
        public void BeginCast()
        {
            m_CastProficiencyReady = true;
        }

        /// <summary>
        /// 시전 1번에 숙련도 기회 1번. 다중 타겟·범위·지속 피해 마법이 여러 마리를 맞혀도 첫 기회만 굴린다.
        /// (예전에는 맞은 몬스터·걸린 대상마다 굴려서 몹이 많을수록 숙련도가 빨리 올랐다)
        /// </summary>
        public void CheckLevelUpForCast(Player player)
        {
            if (!m_CastProficiencyReady)
                return;
            m_CastProficiencyReady = false;
            CheckLevelUp(player);
        }

        /// <summary>
        /// 숙련도를 올릴 기회. 확률은 1/(Settings.ProficiencyCoefficient × 지금 숙련도)이고, 99에서 멈춘다.
        /// 공격 마법은 몬스터에게 맞았을 때(Monster.TakeDamage), 시간제 버프·디버프·제어는 대상에게 걸기에 성공했을 때(BaseObject.AddBuff),
        /// 지속 버프는 몬스터를 근접으로 때리거나(공격 버프) 몬스터에게 맞을 때(방어 버프)(Player.ProficiencyFromCombat),
        /// 이동·기타는 쓸 때(IOClient 시전 처리) 부른다. 회복·소환은 숙련도가 없다.
        /// 지속 버프 외에는 CheckLevelUpForCast를 거쳐 시전 1번에 1번만 굴린다.
        /// </summary>
        public virtual void CheckLevelUp(Player player)
        {
            if (player == null || player.client == null || SLevel2 >= MaxSLevel2)
                return;
            // 배운 마법만 오른다. (도우미 NPC처럼 임시로 만든 마법이 마법창 칸을 덮어쓰지 않게)
            if (!player.MagicLearned.Contains(this))
                return;
            if (Util.Random(0, Settings.ProficiencyCoefficient * SLevel2) == 0)
            {
                SLevel2++;
                player.client.SendPacket(new CreateSlotMagic2(this).Compile());
                int mobile = Serial.NewMobile;
                World.SendToAll(new QueDele(player.m_Channel, player.m_Map, new CreateMagicEffect(mobile, 1, (short)player.m_Loc.X, (short)player.m_Loc.Y, new byte[] { 4, 0, 0, 0, 0, 0, 0, 0, 0, 85 }, 0).Compile()));
                var tmp = new QueDele(LKCamelot.Server.tickcount.ElapsedMilliseconds + 2000, player.m_Channel, player.m_Map, new DeleteObject(mobile).Compile());
                tmp.tempser = mobile;
                World.TickQue.Add(tmp);
            }
        }



        /// <summary>
        /// 범위 마법
        /// </summary>
        /// <param name="Serial">시리얼</param>
        /// <param name="PK">피케이사용 여부</param>
        /// <returns></returns>
        protected List<Object> TargetDistance(Player play, int width, int Dist, bool PK)
        {
            List<Point2D> List = World.FireWalAttackRage(play.Face, play.Loc, width);
            List<Object> Result = new List<Object>();
            foreach (var point in List)
            {
                Result.AddRange(
                    World.NewMonsters[play.m_Channel].Values.Where(xe => xe.Alive && xe.m_Map == play.Map &&
                            World.GetAngle((short)xe.m_Loc.X, (short)xe.m_Loc.Y, (short)point.X, (short)point.Y) == play.Face &&
                            World.Dist2d(point.X, point.Y, xe.m_Loc.X, xe.m_Loc.Y) <= Dist).ToList()
                    );
            }
            // 출발점이 여러 개라 한 몬스터가 여러 출발점에서 함께 잡힐 수 있다(특히 대각선). 시전 1번에 1번만 맞도록 중복을 뺀다.
            return Result.Distinct().ToList();
        }
        /// <summary>
        /// 누른 좌표를 시전자에서 그 방향으로 Settings.WaveReach칸까지 늘린 좌표를 돌려준다.
        /// 뻗어 나가는 마법(프레임웨이브, 썬더스트록)이 누른 곳에서 끊기지 않고 화면 끝까지 가게 한다.
        /// </summary>
        protected Point2D ExtendCast(Player player, short castx, short casty)
        {
            int dx = castx - player.Loc.X;
            int dy = casty - player.Loc.Y;
            int longest = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (longest == 0)
                return new Point2D(castx, casty);

            int x = player.Loc.X + dx * Settings.WaveReach / longest;
            int y = player.Loc.Y + dy * Settings.WaveReach / longest;

            // 맵 밖으로 나가지 않게 자른다.
            int maxX = short.MaxValue, maxY = short.MaxValue;
            try
            {
                var full = model.Map.FullMaps[player.m_Channel].Where(xe => xe.Key == player.Map).FirstOrDefault().Value;
                if (full != null && model.Map.loadedmaps.ContainsKey(full.Filename))
                {
                    maxX = model.Map.loadedmaps[full.Filename].sizeX - 1;
                    maxY = model.Map.loadedmaps[full.Filename].sizeY - 1;
                }
            }
            catch { }

            x = Math.Max(0, Math.Min(maxX, x));
            y = Math.Max(0, Math.Min(maxY, y));
            return new Point2D(x, y);
        }

        /// <summary>
        /// 단일 타켓팅을 위한 함수
        /// </summary>
        /// <param name="Serial">시리얼</param>
        /// <param name="PK">피케이사용 여부</param>
        /// <returns></returns>
        protected BaseObject SerialTarget(int Channel, int Serial, bool PK)
        {
            BaseObject target = null;
            target = World.NewMonsters[Channel].Where(xe => xe.Value.Alive && xe.Value.m_Serial == Serial).FirstOrDefault().Value;
            
            if (PK == true && target == null)
                target = PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.m_Serial == Serial && !xe.Value.GMHidden).FirstOrDefault().Value;    // 운영자 #은신은 대상에서 뺀다

            if (target == null)
                return null;
            return target;
        }

        protected Object DirTarget(int Channel, Point2D Loc, string Map, int Dir = 12, bool PK = false) 
        {            
            Object target = null;
            target = World.NewMonsters[Channel].Where(xe => xe.Value.Alive && 
                                             xe.Value.m_Map == Map &&
                                             xe.Value.m_Loc.X == Loc.X && xe.Value.m_Loc.Y == Loc.Y &&
                                             World.Dist2d(xe.Value.m_Loc, Loc) <= Dir
                                             ).FirstOrDefault().Value;

            if (PK == true && target == null)
                target = PlayerHandler.getSingleton().add[Channel].Where(xe => 
                                                                xe.Value.loggedIn &&
                                                                !xe.Value.GMHidden &&
                                                                xe.Value.m_Map == Map &&
                                                                xe.Value.Loc.X == Loc.X && xe.Value.Loc.Y == Loc.Y &&
                                                                World.Dist2d(xe.Value.Loc, Loc) <= Dir).FirstOrDefault().Value;

            if (target == null)
                return null;
            return target;
        }
        protected List<BaseObject> RangeTarget(Player player, int x, int y)
        {
            List<BaseObject> Target = new List<BaseObject>();
            Target.AddRange(World.NewMonsters[player.m_Channel].Where(xe => xe.Value.m_Map != null
                                                    && xe.Value.m_Loc != null
                                                    && xe.Value.m_Map == player.Map
                                                    && World.Dist2d(xe.Value.m_Loc.X, xe.Value.m_Loc.Y, x, y) <= this.Range
                                                    && xe.Value.Alive).Select(xe=>xe.Value).ToList());
            if (player.PK)
            {
                Target.AddRange(PlayerHandler.getSingleton().add[player.m_Channel].Where(xe => xe.Value.loggedIn 
                                                                        && xe.Value.Map != null
                                                                        && xe.Value.Map == player.Map
                                                                        && xe.Value.m_Serial != player.m_Serial
                                                                        && !xe.Value.GMHidden
                                                                        && World.Dist2d(xe.Value.Loc.X, xe.Value.Loc.Y, x, y) <= this.Range).Select(xe => xe.Value));
            }

            return Target;
        }

        protected script.item.Item SerialItem(int castonid)
        {
            item.Item item;
            World.NewItems.TryGetValue(castonid, out item);
            return item;
        }
        protected Player SerialPlayerTarget(int Channel, int castonid)
        {
            return PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && !xe.Value.GMHidden && xe.Value.m_Serial == castonid).FirstOrDefault().Value;    // 운영자 #은신은 대상에서 뺀다
        }
        /// <summary>
        /// 버프 대상 찾기. 시전자와 같은 맵의 접속자만 대상으로 한다.
        /// 1) 시리얼이 맞는 유저가 있으면 그 유저.
        /// 2) 없으면 누른 좌표가 다른 유저의 몸통 범위(Settings.BuffTarget*) 안일 때 가장 가까운 유저.
        /// 3) 그 외(빈 땅 등)에는 시전자 자신.
        /// 운영자 #은신 중인 다른 유저는 대상에서 뺀다 (시전자 본인은 은신 중이어도 자신에게 걸 수 있다).
        /// </summary>
        protected Player FindBuffTarget(Player caster, int castonid, int x, int y)
        {
            var candidates = PlayerHandler.getSingleton().add[caster.m_Channel].Values
                .Where(xe => xe.loggedIn && xe.Map == caster.Map && xe.Loc != null && (xe == caster || !xe.GMHidden))
                .ToList();

            if (castonid != 0)
            {
                var bySerial = candidates.FirstOrDefault(xe => xe.m_Serial == castonid);
                if (bySerial != null)
                    return bySerial;
            }

            // 캐릭터 그림은 서 있는 칸보다 위쪽으로 그려지므로, 몸통을 누르면 발밑 칸보다 위(Y가 작은 쪽) 좌표가 온다.
            var near = candidates
                .Where(xe => xe != caster
                    && Math.Abs(xe.Loc.X - x) <= Settings.BuffTargetRangeX
                    && (xe.Loc.Y - y) <= Settings.BuffTargetRangeUp
                    && (y - xe.Loc.Y) <= Settings.BuffTargetRangeDown)
                .OrderBy(xe => World.Dist2d(xe.Loc.X, xe.Loc.Y, x, y))
                .FirstOrDefault();

            return near ?? caster;
        }

        /// <summary>
        /// 디버프(FIREFLY, RADIATION, NOSEBLEED) 시전. 찍은 대상이 같은 맵의 몬스터면 그대로 걸고,
        /// 유저면 쌍방 @대인공격 ON + PK 가능 맵일 때만 건다. 이미 걸려 있으면 실패한다.
        /// </summary>
        protected void CastDebuff(Player player, int castonid)
        {
            World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicMotion(player).Compile()));

            var Target = castonid != 0 ? SerialTarget(player.m_Channel, castonid, true) : null;
            if (Target == null || Target == player || Target.m_Map != player.Map)
                return;

            var TargetPlayer = Target as Player;
            if (TargetPlayer != null)
            {
                if (!TargetPlayer.loggedIn)
                    return;

                if (!player.PK || !TargetPlayer.PK)
                {
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "서로 대인공격이 ON인 상태에서만 사용할 수 있습니다.").Compile());
                    return;
                }

                model.Map.MapAttribute currMap = null;
                if (player.Map != null)
                    model.Map.FullMaps[player.m_Channel].TryGetValue(player.Map, out currMap);
                if (currMap == null || currMap.PKable == model.Map.PKType.ImpossiblePK)
                {
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "이곳에서는 사용할 수 없습니다.").Compile());
                    return;
                }
            }

            if (!Target.AddBuff(this))
            {
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법이 실패하였습니다", this.Name)).Compile());
                return;
            }

            if (TargetPlayer != null)
            {
                TargetPlayer.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법에 걸렸습니다.", this.Name)).Compile());
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0}님에게 {1} 마법을 사용하였습니다.", TargetPlayer.Name, this.Name)).Compile());
            }
            else
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, string.Format("{0} 마법을 사용하였습니다.", this.Name)).Compile());
            World.SendToAll(new QueDele(player.m_Channel, player.Map, new MagicEffect(Target.m_Serial, Seq.OnImpactSprite).Compile()));
        }

        protected Player SerialPlayerTarget(int Channel, int castonid, int x, int y)
        {
            return PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && !xe.Value.GMHidden &&
                                                                        (xe.Value.m_Serial == castonid || (xe.Value.Loc.X == x && xe.Value.Loc.Y == y))).FirstOrDefault().Value;
        }




        /// <summary>
        /// 마법 사용 함수
        /// </summary>
        /// <param name="player">시전자</param>
        /// <param name="Target">타겟팅</param>
        public virtual void UseSpell(Player player)
        {
        }
        public virtual void UseSpell(Player player, short X, short Y)
        {

        }
        public virtual void UseSpell(Player player, int castonid, short castx, short casty)
        {
        }
    }
}