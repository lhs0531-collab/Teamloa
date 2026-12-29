
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Data;
namespace LKCamelot.script.monster
{
    public enum Race
    {
        Magical = 1,
        Animal = 2,
        Undead = 4,
        Demon = 8,
        Human = 16,

        Gem = 128,
    }
    public enum MobType
    {
        ShortDistMob = 1,
        LongDistMob = 2,
        ShortDistSummonmob = 4,
        LongDistSummonmob = 8,
        Event = 16,
    }

    /// <summary>
    /// 몬스터 마법의 발사체 연출. 플레이어 마법(FireBall, ElectronicBall)의 Seq와 같은 값이다.
    /// </summary>
    public static class MonsterSpellSeq
    {
        public static readonly script.spells.SpellSequence FireBall = new script.spells.SpellSequence(40, 23, 15, 0, 0, 16, 0);
        public static readonly script.spells.SpellSequence ElectronicBall = new script.spells.SpellSequence(45, 32, 18, 0, 0, 16, 0);
        public static readonly script.spells.SpellSequence FireShot = new script.spells.SpellSequence(41, 26, 16, 0, 0, 18, 0);
    }

    public class Monster : BaseObject
    {
        public DataRow MonsterData
        {
            get
            { 
                return LKCamelot.GameData.getInstance().GetMob(this.INDEX);
            }
        }
        public MobType MobType;
        public bool RandomSpawn = true;

        public int m_MonsterID { get { return Convert.ToInt32(MonsterData["SPRITE_ID"]); } }
        public string LoadMap { get { return LKCamelot.model.Map.FullMaps[this.m_Channel].Where(xe => xe.Key == m_Map).FirstOrDefault().Value.Filename; } }


        public Point2D m_SpawnLoc;
        public List<Point2D> SpawnLoc_List = new List<Point2D>();
        // 젠 될 때마다 처음 배치한 범위(맵 전체·반경·구역)에서 좌표를 새로 뽑는다. 없으면 기준 좌표 주변에서만 다시 나온다.
        public Func<Point2D> RespawnPicker = null;


        private int m_HPCur;
        public bool SpawnReady, m_Alive = false;
        public Serial Target;
        public Player TargetP;
        // 소환수 대상. 살아 있고 MaxAggro 안이면 플레이어 대상보다 먼저 쫓는다.
        public Summon TargetS;
        // 소환수에게 받은 누적 피해. HP/5를 넘으면 대상을 소환수로 바꾼다.
        public int SummonAggro;
        public long LastAction = 0;
        public long LastSpawn = 0;

        //public virtual string Name { get { return ""; } }
        public virtual int INDEX { get { return -1; } }
        public virtual byte FrameType { get { return 1; } }
        //public virtual int MinAggro { get { return 7; } }
        //public virtual int MaxAggro { get { return 12; } }

        //public virtual int Level { get { return 0; } }
        //public virtual int HP { get { return 0; } }
        //public virtual int Dam { get { return 0; } }
        //public virtual int AC { get { return 0; } }
        //public virtual int Hit { get { return 0; } }
        //public virtual int XP { get { return 0; } }
        //public virtual int Color { get { return 0; } } 

        public string Name { get { return MonsterData["ENG_NAME"].ToString(); } }
        public int Level { get { return Convert.ToInt32(MonsterData["LEVEL"]); }} 
        // AC·Hit는 소환수(Summon)가 DB 값 대신 자기 수치로 덮어쓴다. HP는 소환수도 DB 값을 쓴다.
        public virtual int HP { get { return Convert.ToInt32(MonsterData["HP"]); } }
        public int Dam { get { return Math.Max(0, Convert.ToInt32(MonsterData["DAM"]) + BuffStat(2)); } }
        // 데미지/방어/적중은 걸려 있는 마법(NOSEBLEED, RADIATION, FIREFLY)의 가감치를 반영한다. 데미지와 방어는 0, 적중은 1 밑으로 내려가지 않는다.
        public virtual int AC { get { return Math.Max(0, Convert.ToInt32(MonsterData["AC"]) + BuffStat(0)); } }
        public virtual int Hit { get { return Math.Max(1, Convert.ToInt32(MonsterData["HIT"]) + BuffStat(1)); } }
        /// <param name="stat">0 방어, 1 적중, 2 데미지</param>
        int BuffStat(int stat)
        {
            if (m_Buffs.IsEmpty)
                return 0;
            int sum = 0;
            foreach (var buff in m_Buffs.Values)
            {
                var eff = buff.BuffEffect;
                if (eff == null)
                    continue;
                int lv = buff.Level - 1;
                double pscale = buff.ProficiencyEffectScale;     // 디버프 숙련도 보정
                if (stat == 0) sum += (int)((eff.AC + eff.ACpl * lv) * pscale);
                else if (stat == 1) sum += (int)((eff.Hit + eff.Hitpl * lv) * pscale);
                else sum += (int)((eff.Dam + eff.Dampl * lv) * pscale);
            }
            return sum;
        }
        public int XP { get { return Convert.ToInt32(MonsterData["XP"]); } }
        public virtual library.Color Color { get { return (library.Color)Convert.ToInt32(MonsterData["COLOR"]); } }
        public int MinAggro { get { return Convert.ToInt32(MonsterData["MIN_AGGRO"]); } }
        public int MaxAggro { get { return Convert.ToInt32(MonsterData["MAX_AGGRO"]); } }
        public virtual int WalkSpeed { get { return Convert.ToInt32(MonsterData["WALKSPEED"]); } }
        public int AttackSpeed { get { return Convert.ToInt32(MonsterData["ATTACKSPEED"]); } }

        /// <summary>
        /// 감속(Slow) 버프를 반영한 걷기 간격(ms). 이동속도가 N% 줄면 간격은 100/(100-N)배가 된다.
        /// 감속이 여러 개 걸려 있으면 가장 강한 것 하나만 적용한다(합산하지 않음).
        /// </summary>
        public int EffectiveWalkSpeed
        {
            get
            {
                int walk = WalkSpeed;
                if (m_Buffs.IsEmpty)
                    return walk;

                int slow = 0;
                foreach (var buff in m_Buffs.Values)
                {
                    var effect = buff.BuffEffect;
                    if (effect != null && effect.BuffType == script.spells.BuffCase.Slow && effect.MoveSlowPercent > slow)
                        slow = effect.MoveSlowPercent;
                }
                if (slow <= 0)
                    return walk;
                if (slow > Settings.SlowPercentMax)
                    slow = Settings.SlowPercentMax;

                return (int)((long)walk * 100 / (100 - slow));
            }
        }

        /// <summary>
        /// 감속 마법을 건다. 같은 마법이 이미 걸려 있으면 지우고 다시 걸어 지속시간을 갱신한다.
        /// (AddBuff는 같은 이름의 버프가 있으면 거부하므로 갱신이 되지 않는다)
        /// </summary>
        public void ApplySlow(script.spells.Spell spell)
        {
            RefreshBuff(spell);
        }

        /// <summary>
        /// 버프를 건다. 같은 이름의 버프가 이미 있으면 지우고 다시 걸어 지속시간을 갱신한다.
        /// </summary>
        public void RefreshBuff(script.spells.Spell spell)
        {
            foreach (var old in m_Buffs.Where(xe => xe.Value.Name == spell.Name).ToList())
            {
                script.spells.Spell removed;
                m_Buffs.TryRemove(old.Key, out removed);
            }
            AddBuff(spell);
        }

        // 다음 지속 피해 시각(ms)
        public long NextDotTick;

        /// <summary>
        /// 지속 피해 마법을 건다. 첫 피해는 한 주기 뒤에 들어간다.
        /// </summary>
        public void ApplyDot(script.spells.Spell spell)
        {
            RefreshBuff(spell);
            var effect = spell.BuffEffect;
            if (effect != null && effect.TickInterval > 0)
                NextDotTick = Server.tickcount.ElapsedMilliseconds + effect.TickInterval;
        }

        /// <summary>
        /// 지속 피해 처리. 몬스터 AI 루프가 매번 호출한다.
        /// 버프는 지속시간이 끝나거나 몬스터가 죽을 때까지 유지된다.
        /// </summary>
        public void ProcessDot()
        {
            if (!Alive || m_Buffs.IsEmpty)
                return;

            long now = Server.tickcount.ElapsedMilliseconds;
            if (now < NextDotTick)
                return;

            foreach (var buff in m_Buffs)
            {
                var effect = buff.Value.BuffEffect;
                if (effect == null || effect.TickInterval <= 0)
                    continue;

                NextDotTick = now + effect.TickInterval;

                // 버프는 지속시간이 끝나거나 몬스터가 죽을 때까지 유지한다.
                // 시전자가 접속 중이 아니면 피해와 경험치를 받을 대상이 없으므로 그 주기의 피해만 건너뛴다.
                var caster = buff.Value.Caster;
                if (caster == null || !caster.loggedIn || caster.client == null)
                    continue;

                TakeDamage(caster, buff.Value);
                if (!Alive)
                    break;
            }
        }

        public virtual int SpawnTime { get { return 30000; } }
        public virtual int AliveTime { get { return 0; } }
        public virtual Race Race { get { return 0; } }

        //public virtual int WalkSpeed { get { return 500; } }
        //public virtual int AttackSpeed { get { return 1000; } }
        public virtual LootPack Loot { get { return null; } }

        MySolver<MyPathNode, Object> aStar;
        LKCamelot.model.SpatialAStar<MyPathNode, object>.PathNode path;


        public ConcurrentDictionary<Player, int> Exp = new ConcurrentDictionary<Player, int>();


        public Monster(Serial serial)
            : base(serial)
        {
            HPCur = HP;

        }
        public Monster(int MonsterID)
            : this()
        {
            m_HPCur = HP;
        }
        public Monster()
            : base(Serial.NewMobile)
        {
            HPCur = HP;
        }





















        public virtual void GenerateLoot()
        {
        }

        public MyPathNode AIStep(int Channel, Map.TiledMap map, Point2D Loc, string Map)
        {
            if (map.sizeX <= Loc.X)
                Loc.X = map.sizeX-1;
            else if (map.sizeY <= Loc.Y)
                Loc.Y = map.sizeX-1;
            else if (0 >= Loc.X)
                Loc.X = 0;
            else if (0 >= Loc.X)
                Loc.X = 0;


            var mobs = World.NewMonsters[Channel].Where(xe => xe.Value != this && xe.Value.Alive && xe.Value.m_Map == Map);
            var play = PlayerHandler.getSingleton().add[Channel].Where(xe => xe.Value.loggedIn && xe.Value.m_Map == Map);

            List<MyPathNode> tempsquares = new List<MyPathNode>();

            foreach (var pl in play)
            {
                var tile = map.tiles[pl.Value.m_Loc.X, pl.Value.m_Loc.Y];
                tile.IsWall = true;
                tempsquares.Add(tile);
            }
            foreach (var mob in mobs)
            {
                var tile = map.tiles[mob.Value.m_Loc.X, mob.Value.m_Loc.Y];
                tile.IsWall = true;
                tempsquares.Add(tile);
            }

            aStar = new MySolver<MyPathNode, Object>(map.tiles);
            path = aStar.SearchOnce(new Point(m_Loc.X, m_Loc.Y), new Point(Loc.X, Loc.Y), null);

            foreach (var tile in tempsquares)
                map.tiles[tile.X, tile.Y].IsWall = false;
            //   foreach (var mob in mobs)
            //      map.tiles[mob.Value.m_Loc.X, mob.Value.m_Loc.Y].IsWall = false;

            MyPathNode p = new MyPathNode(m_Loc.X, m_Loc.Y);
            if (path != null)
            {
                p.X = path.X;
                p.Y = path.Y;
            }
            path = null;
            aStar.Dispose();
            aStar = null;
            return p;
        }
        public MyPathNode AIStep(Map.TiledMap map, Player target)
        {
            List<MyPathNode> tempsquares = new List<MyPathNode>();

            var play = PlayerHandler.getSingleton().add[this.m_Channel].Where(xe => xe.Value.loggedIn && xe.Value.m_Map == target.Map);
            foreach (var pl in play)
            {
                var tile = map.tiles[pl.Value.m_Loc.X, pl.Value.m_Loc.Y];
                tile.IsWall = true;
                tempsquares.Add(tile);
            }

            var mobs = World.NewMonsters[this.m_Channel].Where(xe => xe.Value != this && xe.Value.Alive && xe.Value.m_Map == target.Map);
            foreach (var mob in mobs)
            {
                var tile = map.tiles[mob.Value.m_Loc.X, mob.Value.m_Loc.Y];
                tile.IsWall = true;
                tempsquares.Add(tile);
            }

            aStar = new MySolver<MyPathNode, Object>(map.tiles);
            try
            {
                path = aStar.SearchOnce(new Point(m_Loc.X, m_Loc.Y), new Point(target.m_Loc.X, target.m_Loc.Y), null);
            }
            catch {
                Console.WriteLine("SearchOnec " + map + " " + m_Loc.X + " " + m_Loc.Y + " " + target.m_Loc.X + " " + target.m_Loc.Y);
            }
            foreach (var tile in tempsquares)
                map.tiles[tile.X, tile.Y].IsWall = false;
         //   foreach (var mob in mobs)
          //      map.tiles[mob.Value.m_Loc.X, mob.Value.m_Loc.Y].IsWall = false;

            MyPathNode p = new MyPathNode(m_Loc.X, m_Loc.Y);
            if (path != null)
            {
                p.X = path.X;
                p.Y = path.Y;
            }
            path = null;
            aStar.Dispose();
            aStar = null;
            return p;
        }

        public virtual void DropLoot(Player play)
        {
            DropLoot(play, false);
        }

        /// <summary>
        /// forceGround면 play의 자동줍기 설정과 무관하게 몬스터 자리 바닥에 떨어뜨린다(소환수가 처치한 경우).
        /// </summary>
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
                            var amount = ScaleGoldQuantity(loot.m_Quantity.Roll(), Settings.GOLDRate[0]);
                            (inst as script.item.Gold).Quantity = amount;
                        }
                        if (play.AutoLoot && !forceGround)
                        {
                            if (inst is script.item.Gold)
                                AddGoldSafely(play, (inst as script.item.Item).Quantity);
                            else lock (play.InvLock)        // 빈 칸을 확인하고 넣는 사이에 칸이 차면 보상을 잃는다
                            {
                                if (play.GetFreeSlots() > 0)
                                {
                                    inst = (inst as script.item.Item).Inventory(play);
                                    string itdrop = this.Name +" gave you " + (inst as script.item.Item).Name+".";
                                    play.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, itdrop).Compile());
                                    play.client.SendPacket(new LKCamelot.model.AddItemToInventory2((inst as script.item.Item)).Compile());
                                }
                                else
                                {
                                    (inst as script.item.Item).Drop(play, 0);
                                }
                                World.NewItems.TryAdd((inst as script.item.Item).m_Serial, (inst as script.item.Item));
                            }  
                        }
                        else
                        {
                            (inst as script.item.Item).Drop(this, play);
                            (inst as script.item.Item).DropTime = Server.tickcount.ElapsedMilliseconds;
                            World.NewItems.TryAdd((inst as script.item.Item).m_Serial, (inst as script.item.Item));
                            World.SendToAll(new QueDele(play.m_Channel, play.Map, new CreateItemGround2((inst as script.item.Item), (inst as script.item.Item).m_Serial).Compile()));
                        }
                        return;
                    }
                }
            }
        }

        private static int ScaleGoldQuantity(int amount, float rate)
        {
            double scaled = (double)amount * rate;
            if (double.IsNaN(scaled) || scaled <= 0)
                return 0;
            if (double.IsInfinity(scaled) || scaled >= int.MaxValue)
                return int.MaxValue;
            return (int)scaled;
        }

        private static void AddGoldSafely(Player player, int amount)
        {
            if (amount <= 0)
                return;

            lock (player.InvLock)
            {
                ulong current = player.Gold;
                ulong addition = (uint)amount;
                player.Gold = ulong.MaxValue - current < addition ? ulong.MaxValue : current + addition;
            }
        }

        private static void AwardExperience(Player recipient, float amount)
        {
            if (recipient == null || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount))
                return;

            try
            {
                // Preserve the existing promotion reduction before applying the event multiplier.
                if (recipient.Promo > 0)
                    amount = (int)(amount * 0.01f);

                double scaled = (double)amount * Settings.XPrate[0];
                if (double.IsNaN(scaled) || scaled <= 0)
                    return;

                long current = recipient.XP;
                long room = int.MaxValue - current;
                if (room <= 0)
                    return;

                long gain = scaled >= room ? room : (long)scaled;
                if (gain > 0)
                    recipient.XP = (int)(current + gain);
            }
            catch (Exception e)
            {
                Console.WriteLine("Experience award failed for {0}: {1}", recipient.Name, e);
            }
        }

        public bool Alive
        {
            get { return m_Alive; }
            set
            {
                if (value == false)
                {
                    LastSpawn = LKCamelot.Server.tickcount.ElapsedMilliseconds;
                    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new DeleteObject(m_Serial).Compile()));
                    if ( (this.MobType & script.monster.MobType.Event) != 0 )
                    {
                        script.monster.Monster mob;
                        World.NewMonsters[this.m_Channel].TryRemove(this.m_Serial, out mob);
                    }
                }

                if (m_Alive == false && value == true)
                {
                    HPCur = HP;
                    Target = 0;
                    TargetS = null;
                    SummonAggro = 0;
                    
                    #region Random
                    int Rand = Util.RandomMinMax(0, this.SpawnLoc_List.Count() - 1);
                    if (!this.RandomSpawn)
                    {
                        try
                        {
                            this.m_Loc = new Point2D(this.SpawnLoc_List[Rand].X, this.SpawnLoc_List[Rand].Y);
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine(Rand);
                        }
                    }
                    else
                    {
                        Point2D temp = null;
                        int count = 0;
                        // 매번 리붓한 것처럼 배치를 섞는다. 광석은 제자리에서 다시 나온다.
                        // 처음 배치된 땅과 걸어서 이어진 곳만 고른다. (갈 수 없는 섬에 몹이 쌓이는 것을 막는다)
                        if (this.RespawnPicker != null && !(this is script.monster.BaseNode))
                        {
                            for (int tries = 0; tries < 200 && temp == null; tries++)
                            {
                                temp = this.RespawnPicker();
                                if (temp != null && !Map.SameRegion(this.m_Channel, this.m_Map, this.SpawnLoc_List[Rand], temp))
                                    temp = null;
                            }
                        }
                        while (temp == null && (temp = Map.SpawnPointFixed(this.m_Channel, this.m_Map, this.SpawnLoc_List[Rand].X, this.SpawnLoc_List[Rand].Y, 5)) == null)
                        {
                            if (++count > 50)
                            {
                                temp = new Point2D(this.SpawnLoc_List[Rand].X, this.SpawnLoc_List[Rand].Y);
                                Console.WriteLine(this.m_Map + " " + temp.X + ":" + temp.Y);
                                break;
                            }
                        };
                        this.m_Loc = temp;
                    }
                    #endregion

                    //        play.Value.InstancedObjects.Add(m_Serial);
                    if (this is script.monster.BaseNode)
                        World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new CreateGem((this as script.monster.BaseNode)).Compile()));
                    else
                    {
                        World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new CreateMonster(this, m_Serial).Compile()));
                        //World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new SetObjectEffects(this).Compile()));
                    }
                }
                m_Alive = value;
            }
        }

        public int HPCur
        {
            get { return m_HPCur; }
            set
            {
                if (value > HP)
                    value = HP;
                if (value <= 0)
                {
                    value = 0;
                    Alive = false;
                    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new DeleteObject(m_Serial).Compile()));
                }

                if (value < m_HPCur)
                {

                }

                m_HPCur = value;
            }
        }




        public virtual void Attack(Player player)
        {
            float h = ((float)Hit / ((float)player.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                var take = Dam - player.AC;
                if (take <= 0)
                    take = 1;
                player.HPCur -= take;
                player.ProficiencyFromCombat(false);     // 방어 쪽 지속 버프 숙련도
            }
        }

        /// <summary>소환수를 공격한다. 명중·피해 공식은 Attack(Player)와 같다.</summary>
        public virtual void Attack(Summon target)
        {
            if (target == null || !target.Alive)
                return;

            float h = ((float)Hit / ((float)target.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                var take = Dam - target.AC;
                if (take <= 0)
                    take = 1;
                target.TakeDamageFromMonster(this, take);
            }
        }

        // ---- 원거리(마법) 공격. RangedSeq가 null이면 근접 전용 몬스터다. ----
        public virtual script.spells.SpellSequence RangedSeq { get { return null; } }
        // library.EffectSound 상수. 0이면 소리를 내지 않는다.
        public virtual short RangedSound { get { return 0; } }
        // 발사 가능한 거리(타일). MaxAggro보다 크면 사거리 안에서 대상을 놓치므로 그 이하로 둔다.
        public virtual int RangedRange { get { return 0; } }
        // 대상을 처음 알아채는 거리. 원거리 몬스터는 DB의 MIN_AGGRO가 사거리보다 짧아도 사거리 안이면 알아챈다.
        public int DetectRange { get { return CanRanged ? Math.Max(MinAggro, RangedRange) : MinAggro; } }
        // 이미 전투 중인 원거리 몬스터는 플레이어가 도망가도 사거리만큼 더 추격한다.
        public int PursuitRange { get { return MaxAggro + (CanRanged ? RangedRange : 0); } }
        // 발사 간격(ms). 기본은 DB ATTACKSPEED의 절반으로 빠르게 발사한다.
        public virtual int RangedAttackSpeed { get { return Math.Max(1, AttackSpeed / 2); } }
        // 마법 피해. 기본은 DB의 DAM
        public virtual int RangedDam { get { return Dam; } }

        public bool CanRanged { get { return RangedSeq != null && RangedRange >= 2; } }

        /// <summary>
        /// 대상에게 마법 발사체를 쏜다. 명중 판정은 근접 공격(Attack)과 같고 피해만 RangedDam을 쓴다.
        /// 플레이어용 Spell 객체는 시전자가 Player여야 하고 만들 때마다 아이템 시리얼을 쓰므로 사용하지 않는다.
        /// </summary>
        public virtual void RangedAttack(Player target)
        {
            if (target == null || target.Loc == null)
                return;

            ShootEffect(target.Loc.X, target.Loc.Y, target);

            float h = ((float)Hit / ((float)target.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                var take = RangedDam - target.AC;
                if (take <= 0)
                    take = 1;
                target.HPCur -= take;
                target.ProficiencyFromCombat(false);     // 방어 쪽 지속 버프 숙련도
            }
        }

        /// <summary>
        /// (x, y)를 향해 돌아서서 RangedSeq 발사체와 착탄 이펙트, 효과음을 보낸다. 피해는 주지 않는다.
        /// 효과음은 listener 주변 플레이어에게 들린다.
        /// </summary>
        protected void ShootEffect(int x, int y, Player listener)
        {
            Face = World.GetAngle((short)x, (short)y, (short)m_Loc.X, (short)m_Loc.Y);
            World.SendToAll(new QueDele(m_Channel, m_Map, new ChangeFace(m_Serial, Face).Compile()));

            World.SendToAll(new QueDele(m_Channel, m_Map, new CurveMagic(m_Serial, (short)x, (short)y, RangedSeq).Compile()));
            // CurveMagic의 클라이언트 충돌 이펙트가 캐릭터 스프라이트 뒤에 가려지는 경우를 보정한다.
            int impactEffect = Serial.NewMobile;
            World.SendToAll(new QueDele(m_Channel, m_Map, new CreateMagicEffect(impactEffect, 1,
                (short)x, (short)y,
                new byte[] { 4, 0, 0, 0, 0, 0, 0, 0, 0, (byte)RangedSeq.OnImpactSprite }, 0).Compile()));
            var deleteEffect = new QueDele(LKCamelot.Server.tickcount.ElapsedMilliseconds + 1500,
                m_Channel, m_Map, new DeleteObject(impactEffect).Compile());
            deleteEffect.tempser = impactEffect;
            World.TickQue.Add(deleteEffect);
            if (RangedSound != 0 && listener != null)
                World.SendToSoundRange(new QueDele(m_Channel, m_Map, new model.EffectSound(RangedSound).Compile()), listener);
        }

        // 불벽·전기벽 위에서 가운데 몬스터를 공격할지 다음에 판정할 시각(ms)
        public long NextInfightRoll;

        /// <summary>
        /// 다른 몬스터를 공격한다(불벽·전기벽의 가운데 자리 다툼).
        /// 이 공격으로 죽은 몬스터는 아이템을 떨어뜨리지 않고, 경험치는 그때까지 유저가 준 피해만큼만 나뉜다.
        /// </summary>
        public void AttackMonster(Monster victim)
        {
            // 소환수는 Monster.Attack(Summon)으로만 피해를 받는다.
            if (victim == null || !victim.Alive || victim is Summon)
                return;

            World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new SwingAnimation(m_Serial, World.AttackRange((short)victim.m_Loc.X, (short)victim.m_Loc.Y, (short)m_Loc.X, (short)m_Loc.Y)).Compile()));

            float total = (float)Hit + (float)victim.Hit;
            float h = total <= 0 ? 100 : ((float)Hit / total) * 200;
            if (h < 100 && Util.Random(100) >= (int)h)
                return;

            int take = Dam - victim.AC;
            if (take <= 0)
                take = 1;
            if (victim.HPCur - take <= 0)
                take = victim.HPCur;

            victim.HPCur -= take;
            World.SendToAll(new QueDele(victim.m_Channel, victim.m_Map, new HitAnimation(victim.m_Serial,
                Convert.ToByte(((float)victim.m_HPCur / (float)victim.HP) * 100)).Compile()));

            if (victim.HPCur <= 0)
            {
                foreach (var p in victim.Exp)
                {
                    if (victim.m_Channel != p.Key.m_Channel || victim.m_Map != p.Key.Map)
                        continue;
                    if (World.Dist2d(victim.m_Loc.X, victim.m_Loc.Y, p.Key.Loc.X, p.Key.Loc.Y) > 12)
                        continue;

                    float temp = (float)p.Value / victim.HP;
                    temp = victim.XP * temp;

                    var currMap = model.Map.FullMaps[victim.m_Channel].Where(Xe => Xe.Key == victim.m_Map).FirstOrDefault().Value;
                    if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                        temp = 0;

                    AwardExperience(p.Key, temp);
                }
                victim.Exp.Clear();
            }
        }

        public virtual void TakeDamage(Player player)
        {
            // 이미 죽은 몬스터는 무시한다. 한 번의 공격에서 같은 몬스터를 여러 번 때려도(대상 목록 중복 등) 죽음 처리·드랍이 다시 돌지 않게 한다.
            if (player == null || !Alive)
                return;

            if (Target == 0)
            {
                Target = player.m_Serial;
                TargetP = player;
            }


            float h = ((float)player.Hit / ((float)player.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                var take = (player.Dam - player.MeleeTargetAC(AC, m_Loc));     // 멘탈소드: 바라보는 방향 대상만 방어 일부 무시
                if (take <= 0)
                    take = 1;
                player.ProficiencyFromCombat(true);     // 공격 쪽 지속 버프 숙련도

                var swingbuff = player.m_Buffs.Where(xe => xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Triple || xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Twister).FirstOrDefault().Value;
                if (swingbuff != null)
                {
                    var ttt = swingbuff.Level * 0.05;
                    take = (int)(take * (ttt + 0.40d));
                }

                if (HPCur - take <= 0)
                    take = HPCur;
                
                Exp.AddOrUpdate(player, take, (key, oldValue) => oldValue + take);


                int total = 0;
                Exp.TryGetValue(player, out total);
                if (total > (HP / 5) && Target != player.m_Serial)
                {
                    Target = player.m_Serial;
                    TargetP = player;
                }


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
                        
                        //if (p.Key.Level == Settings.MaxLevel && )


                        float temp = (float)p.Value / this.HP;      // 피해입힌 체력 / 총 체력
                        temp = XP * temp;                           // 총경험치를 나눔


                        var currMap = model.Map.FullMaps[this.m_Channel].Where(Xe => Xe.Key == this.m_Map).FirstOrDefault().Value;
                        if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                            temp = 0;

                        AwardExperience(p.Key, temp);
                    }
                    Exp.Clear();
                    DropLoot(player);
                    //m_Loc.X = m_SpawnLoc.X;
                    //m_Loc.Y = m_SpawnLoc.Y;
                }
            }
        }
        public virtual void TakeDamage(Player player, script.spells.Spell spell)
        {
            // 이미 죽은 몬스터는 무시한다. 한 번의 공격에서 같은 몬스터를 여러 번 때려도(대상 목록 중복 등) 죽음 처리·드랍이 다시 돌지 않게 한다.
            if (player == null || !Alive)
                return;

            if (Target == 0)
            {
                Target = player.m_Serial;
                TargetP = player;
            }

            float h = ((float)player.Hit / ((float)player.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                if (spell.ProfKind == script.spells.ProficiencyKind.Attack)
                    spell.CheckLevelUpForCast(player);     // 공격 마법은 몬스터에게 맞았을 때 숙련도 기회. 여러 마리를 맞혀도 시전 1번에 1번
                int take = spell.DamBase + (spell.DamPl * spell.Level-1);// + (spell.DamPl * spell.SLevel2);
                if (spell.ManaCostPl != 0)
                {
                    take += (player.GetStat("men") / spell.menCoff);
                    take += (player.GetStat("str") / spell.strCoff);
                    take += (player.GetStat("dex") / spell.dexCoff);
                }
                if (spell is script.spells.DemonDeath)
                    take = Convert.ToInt32( (player.m_HPCur + (player.HP * 0.30)) * 0.5) + player.GetStat("dex");
                take = spell.ApplyProficiency(take);     // 숙련도 보정 (방어력 빼기 전)

                take = (take - AC);
                if (take < 0)
                    take = 0;
                if (HPCur - take <= 0)
                    take = HPCur;
                Exp.AddOrUpdate(player, take, (key, oldValue) => oldValue + take);


                int total = 0;
                Exp.TryGetValue(player, out total);
                if (total > (HP / 5) && Target != player.m_Serial)
                {
                    Target = player.m_Serial;
                    TargetP = player;
                }

                HPCur -= take;
                World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new HitAnimation(m_Serial, Convert.ToByte(((((float)m_HPCur / (float)HP) * 100) * 1))).Compile()));
                if (HPCur <= 0)
                {
                    foreach (var p in Exp)
                    {
                        if (this.m_Map != p.Key.Map)
                            continue;
                        if (World.Dist2d(this.m_Loc.X, this.m_Loc.Y, p.Key.Loc.X, p.Key.Loc.Y) > 12)
                            continue;

                        float temp = (float)p.Value / this.HP;      // 피해입힌 체력 / 총 체력
                        temp = XP * temp;                           // 총경험치를 나눔

                        var currMap = model.Map.FullMaps[this.m_Channel].Where(Xe => Xe.Key == this.m_Map).FirstOrDefault().Value;
                        if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                            temp = 0;

                        AwardExperience(p.Key, temp);
                    }
                    Exp.Clear();
                    DropLoot(player);

                }
            }
        }
        public virtual void TakeDamage(Player player, script.spells.Spell spell, short castx, short casty)
        {
            // 이미 죽은 몬스터는 무시한다. 한 번의 공격에서 같은 몬스터를 여러 번 때려도(대상 목록 중복 등) 죽음 처리·드랍이 다시 돌지 않게 한다.
            if (player == null || !Alive)
                return;

            if (Target == 0)
            {
                Target = player.m_Serial;
                TargetP = player;
            }

            float h = ((float)player.Hit / ((float)player.Hit + (float)Hit)) * 200;

            if (h >= 100 || Util.Random(100) < (int)h)
            {
                if (spell.ProfKind == script.spells.ProficiencyKind.Attack)
                    spell.CheckLevelUpForCast(player);     // 공격 마법은 몬스터에게 맞았을 때 숙련도 기회. 여러 마리를 맞혀도 시전 1번에 1번
                int take = spell.DamBase + (spell.DamPl * spell.Level - 1);// + (spell.DamPl * spell.SLevel2);
                if (spell.ManaCostPl != 0)
                {
                    take += (player.GetStat("men") / spell.menCoff);
                    take += (player.GetStat("str") / spell.strCoff);
                    take += (player.GetStat("dex") / spell.dexCoff);
                }
                if (spell is script.spells.DemonDeath)
                    take = Convert.ToInt32((player.m_HPCur + (player.HP * 0.30)) * 0.5) + player.GetStat("dex");
                take = spell.ApplyProficiency(take);     // 숙련도 보정 (방어력 빼기 전)

                take = (take - AC);
                if (take < 0)
                    take = 0;
                if (HPCur - take <= 0)
                    take = HPCur;
                Exp.AddOrUpdate(player, take, (key, oldValue) => oldValue + take);

                int total = 0;
                Exp.TryGetValue(player, out total);
                if (total > (HP / 5) && Target != player.m_Serial)
                {
                    Target = player.m_Serial;
                    TargetP = player;
                }

                HPCur -= take;
                World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new HitAnimation(m_Serial, Convert.ToByte(((((float)m_HPCur / (float)HP) * 100) * 1))).Compile()));
                if (HPCur <= 0)
                {
                    foreach (var p in Exp)
                    {
                        if (this.m_Map != p.Key.Map)
                            continue;
                        if (World.Dist2d(this.m_Loc.X, this.m_Loc.Y, p.Key.Loc.X, p.Key.Loc.Y) > 12)
                            continue;

                        float temp = (float)p.Value / this.HP;      // 피해입힌 체력 / 총 체력
                        temp = XP * temp;                           // 총경험치를 나눔

                        var currMap = model.Map.FullMaps[this.m_Channel].Where(Xe => Xe.Key == this.m_Map).FirstOrDefault().Value;
                        if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                            temp = 0;

                        AwardExperience(p.Key, temp);
                    }
                    Exp.Clear();
                    DropLoot(player);

                }
            }
        }

        /// <summary>
        /// 소환수에게 맞는다. 명중은 소환수의 Hit, 피해는 소환수의 AttackDam(소환 마법 수치)으로 계산한다.
        /// 경험치 지분은 소유자(owner)에게 쌓이고, 어그로는 소환수가 받고, 죽으면 전리품은 바닥에 떨어진다.
        /// </summary>
        public virtual void TakeDamage(Player owner, Summon summon)
        {
            if (owner == null || summon == null || !Alive)
                return;

            float h = ((float)summon.Hit / ((float)summon.Hit + (float)Hit)) * 200;
            if (h < 100 && Util.Random(100) >= (int)h)
                return;

            int take = summon.AttackDam - AC;
            if (take < 1)
                take = 1;
            if (HPCur - take <= 0)
                take = HPCur;

            // 대상이 없으면 바로, 플레이어를 쫓는 중이면 누적 피해가 HP/5를 넘을 때 소환수로 돌아선다.
            SummonAggro += take;
            if (TargetS == null && Target == 0)
                TargetS = summon;
            else if (TargetS != summon && SummonAggro > (HP / 5))
                TargetS = summon;

            Exp.AddOrUpdate(owner, take, (key, oldValue) => oldValue + take);

            HPCur -= take;
            World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new HitAnimation(m_Serial,
                Convert.ToByte(((float)m_HPCur / (float)HP) * 100)).Compile()));

            if (HPCur <= 0)
            {
                foreach (var p in Exp)
                {
                    if (this.m_Channel != p.Key.m_Channel || this.m_Map != p.Key.Map)
                        continue;
                    if (World.Dist2d(this.m_Loc.X, this.m_Loc.Y, p.Key.Loc.X, p.Key.Loc.Y) > 12)
                        continue;

                    float temp = (float)p.Value / this.HP;      // 피해입힌 체력 / 총 체력
                    temp = XP * temp;                           // 총경험치를 나눔

                    var currMap = model.Map.FullMaps[this.m_Channel].Where(Xe => Xe.Key == this.m_Map).FirstOrDefault().Value;
                    if (p.Key.Level == Settings.MaxLevel && !currMap.isLegend)
                        temp = 0;

                    AwardExperience(p.Key, temp);
                }
                Exp.Clear();
                SummonAggro = 0;
                TargetS = null;
                DropLoot(owner, true);
            }
        }
    }
}
