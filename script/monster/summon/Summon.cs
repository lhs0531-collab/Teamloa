using System;
using System.Collections.Generic;
using System.Linq;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    /// <summary>
    /// 플레이어 소환수. 겉모습은 monstermaster 행(INDEX)에서, 공격력은 소환 마법에서 받는다.
    /// HP·방어·명중은 DB 값이 아니라 아래 Summon* 수치를 쓴다(방어·명중은 마법 레벨에 따라 오른다).
    /// World.spawnrun3가 차례마다 SummonTick()을 부른다.
    /// - 소유자를 따라다니며 주변 몬스터를 공격한다. 경험치는 소유자가 받고 전리품은 바닥에 떨어진다.
    /// - 몬스터에게 맞으면 HP가 줄고 0이 되면 사라진다. 회복·재생성은 없다.
    /// - 플레이어와 다른 소환수의 공격은 받지 않으며, 죽어도 경험치·전리품을 주지 않는다.
    /// </summary>
    public abstract class Summon : Monster
    {
        public Player Owner;
        public script.spells.Spell SourceSpell;
        public long SummonedAt;                 // Server.tickcount 기준(ms)
        public int Duration;                    // 지속시간(ms). 소환 시점의 마법 레벨로 정한다
        public int SpellLevel = 1;              // 소환 시점의 마법 레벨(권)
        public int AttackDam;                   // 소환 시점에 정한다: DamBase + DamPl * (Level - 1)
        public Monster TargetM;                 // 공격 대상 몬스터. Monster.Target/TargetP는 플레이어 전용이라 따로 둔다
        long LastMove, LastAttack;

        // 소환수 능력치. 방어·명중 = 기본값 + 레벨당 증가 * (마법 레벨 - 1). 종류별로 덮어쓴다.
        public virtual int SummonHP { get { return 800; } }
        public virtual int SummonAC { get { return 100; } }
        public virtual int SummonACPl { get { return 2; } }
        public virtual int SummonHit { get { return 100; } }
        public virtual int SummonHitPl { get { return 2; } }

        public override int HP { get { return SummonHP; } }
        public override int AC { get { return SummonAC + SummonACPl * (SpellLevel - 1); } }
        public override int Hit { get { return SummonHit + SummonHitPl * (SpellLevel - 1); } }

        // true면 원거리 전용(RangedSeq 발사체). 근접 공격은 하지 않는다.
        public virtual bool IsRanged { get { return false; } }
        public override int RangedRange { get { return IsRanged ? Settings.SummonRangedRange : 0; } }

        // 죽으면 MobType.Event 처리로 목록에서 바로 빠진다. 혹시 남더라도 재생성되지 않게 한다.
        public override int SpawnTime { get { return int.MaxValue; } }
        public override LootPack Loot { get { return null; } }

        protected Summon(Player owner, script.spells.Spell spell)
            : base(Serial.NewMobile)
        {
            Owner = owner;
            SourceSpell = spell;
            m_Channel = owner.m_Channel;
            m_Map = owner.Map;
            MobType |= script.monster.MobType.Event;
            RandomSpawn = false;                // SpawnLoc_List의 좌표를 그대로 쓴다
            SummonedAt = Server.tickcount.ElapsedMilliseconds;
            int level = Math.Max(1, spell.Level);
            SpellLevel = level;
            AttackDam = spell.DamBase + spell.DamPl * (level - 1);
            Duration = Settings.SummonDuration + Settings.SummonDurationPl * (level - 1);
        }

        #region 생성 / 해제
        /// <summary>소유자 옆 빈 칸에 만들어 맵에 보여 준다.</summary>
        public void Spawn()
        {
            SpawnLoc_List.Clear();
            SpawnLoc_List.Add(FindTileBeside(Owner.Loc));
            Face = Owner.Face;

            Spawnere.AddMonster(this);
            Alive = true;                       // 위치를 잡고 맵 전체에 CreateMonster를 보낸다
            RegisterToPlayers();
        }

        /// <summary>없앤다. reason이 null이면 소유자에게 안내하지 않는다.</summary>
        public void Despawn(string reason)
        {
            if (Alive)
                Alive = false;                  // DeleteObject를 보내고 몬스터 목록에서 뺀다
            else
            {
                Monster removed;
                World.NewMonsters[m_Channel].TryRemove(m_Serial, out removed);
            }
            UnregisterFromPlayers();

            Serial tmp;
            World.m_MObjects.TryRemove(m_Serial, out tmp);

            if (Owner != null)
            {
                if (Owner.ActiveSummon == this)
                    Owner.ActiveSummon = null;
                if (reason != null && Owner.loggedIn && Owner.client != null)
                    Owner.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, reason).Compile());
            }
        }

        /// <summary>center 둘레 1칸 안에서 center가 아닌 걸을 수 있는 칸. 못 찾으면 center.</summary>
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

        /// <summary>
        /// 같은 맵 플레이어가 이 소환수를 알게 한다. 실행 중에 생긴 몬스터는 플레이어의 목록에 저절로 들어가지 않아서,
        /// 등록하지 않으면 멀리 있다 다가온 플레이어에게 보이지 않는다.
        /// </summary>
        void RegisterToPlayers()
        {
            foreach (var p in PlayerHandler.getSingleton().add[m_Channel].Values.Where(xe => xe.loggedIn && xe.Map == m_Map).ToList())
            {
                p.InstancedObjects.TryAdd(m_Serial, this);
                // 방금 CreateMonster를 받은 화면 안 플레이어에게 이동할 때 한 번 더 보내지 않게 한다.
                if (p.Loc != null && World.Dist2d(m_Loc, p.Loc) <= Settings.ShowRange)
                    p.InstancedRangeObjects.TryAdd(m_Serial, this);
            }
        }

        void UnregisterFromPlayers()
        {
            BaseObject tmp;
            foreach (var p in PlayerHandler.getSingleton().add[m_Channel].Values.ToList())
            {
                p.InstancedObjects.TryRemove(m_Serial, out tmp);
                p.InstancedRangeObjects.TryRemove(m_Serial, out tmp);
            }
        }
        #endregion

        #region AI
        public void SummonTick()
        {
            long now = Server.tickcount.ElapsedMilliseconds;

            // 소유자가 없거나 나갔거나, 다른 소환수로 바뀌었으면 조용히 사라진다.
            if (Owner == null || !Owner.loggedIn || Owner.client == null || Owner.m_Channel != m_Channel || Owner.ActiveSummon != this)
            {
                Despawn(null);
                return;
            }

            if (now - SummonedAt > Duration)
            {
                Despawn(string.Format("{0} 소환이 해제되었습니다.", Name));
                return;
            }

            if (Owner.Map != m_Map)
            {
                FollowToMap();
                return;
            }

            // 맵 안에서 멀리 순간이동한 경우
            int dOwner = World.Dist2d(m_Loc, Owner.Loc);
            if (dOwner > Settings.SummonLeashRange * 2)
            {
                TeleportBesideOwner();
                return;
            }

            if (!ValidTarget())
                TargetM = FindTarget();

            if (TargetM != null)
            {
                int dTarget = World.Dist2d(m_Loc, TargetM.m_Loc);
                if (IsRanged)
                {
                    // 사거리 안이면 붙어 있어도 제자리에서 쏜다. 근접 공격은 없다.
                    if (dTarget <= RangedRange)
                    {
                        if (now - LastAttack >= Settings.SummonRangedAttackSpeed)
                        {
                            LastAttack = now;
                            ShootEffect(TargetM.m_Loc.X, TargetM.m_Loc.Y, Owner);
                            TargetM.TakeDamage(Owner, this);
                        }
                        return;
                    }
                }
                else if (dTarget <= 1)
                {
                    if (now - LastAttack >= Settings.SummonMeleeAttackSpeed)
                    {
                        LastAttack = now;
                        Face = World.AttackRange((short)TargetM.m_Loc.X, (short)TargetM.m_Loc.Y, (short)m_Loc.X, (short)m_Loc.Y);
                        World.SendToAll(new QueDele(m_Channel, m_Map, new SwingAnimation(m_Serial, Face).Compile()));
                        World.SendToSoundRange(new QueDele(m_Channel, m_Map, new EffectSound(library.EffectSound.Attack).Compile()), Owner);
                        TargetM.TakeDamage(Owner, this);
                    }
                    return;
                }

                StepToward(TargetM.m_Loc, now);
                return;
            }

            if (dOwner > Settings.SummonFollowDist)
                StepToward(Owner.Loc, now);
        }

        bool ValidTarget()
        {
            if (TargetM == null)
                return false;
            if (!TargetM.Alive || TargetM.m_Map != m_Map || TargetM.m_Channel != m_Channel || TargetM.m_Loc == null)
                return false;
            // 소유자에게서 너무 멀어진 대상은 버린다.
            return World.Dist2d(TargetM.m_Loc, Owner.Loc) <= Settings.SummonLeashRange;
        }

        /// <summary>소유자 주변의 몬스터 하나. 나를 공격 중인 몬스터가 먼저, 그다음은 가까운 순.</summary>
        Monster FindTarget()
        {
            return World.NewMonsters[m_Channel].Values
                .Where(xe => xe.Alive && xe.m_Map == m_Map && xe.m_Loc != null
                    && !(xe is Summon) && !(xe is BaseNode) && !(xe is Ball)
                    && xe.MonsterData != null
                    && World.Dist2d(xe.m_Loc, Owner.Loc) <= Settings.SummonSearchRange)
                .OrderBy(xe => xe.TargetS == this ? 0 : 1)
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

            // AIStep이 좌표를 보정하며 값을 바꾸므로 복사본을 넘긴다.
            var next = AIStep(m_Channel, map, new Point2D(goal.X, goal.Y), m_Map);
            if (!(next.X == m_Loc.X && next.Y == m_Loc.Y))
            {
                // 다른 몬스터와 같이 이동 전 좌표와 방향을 보낸 뒤 좌표를 바꾼다.
                Face = World.GetAngle((short)next.X, (short)next.Y, (short)m_Loc.X, (short)m_Loc.Y);
                World.SendToAll(new QueDele(m_Channel, m_Map, new MoveSpriteWalk(m_Serial, Face, (short)m_Loc.X, (short)m_Loc.Y).Compile()));
                m_Loc.X = next.X;
                m_Loc.Y = next.Y;
            }
            next.Dispose();
        }

        /// <summary>소유자가 맵을 옮겼으면 새 맵의 소유자 옆에 다시 나타난다.</summary>
        void FollowToMap()
        {
            // 맵 이동 도중이라 소유자 좌표가 아직 새 맵의 것이 아니면 다음 차례에 다시 본다.
            string newMap = Owner.Map;
            Point2D ownerLoc = Owner.Loc;
            if (newMap == null || ownerLoc == null || !InsideMap(newMap, ownerLoc))
                return;

            World.SendToAll(new QueDele(m_Channel, m_Map, new DeleteObject(m_Serial).Compile()));
            UnregisterFromPlayers();

            m_Map = newMap;
            TargetM = null;
            m_Loc = FindTileBeside(ownerLoc);

            World.SendToAll(new QueDele(m_Channel, m_Map, new CreateMonster(this, m_Serial).Compile()));
            RegisterToPlayers();
        }

        /// <summary>같은 맵 안에서 소유자가 멀리 순간이동했으면 지우고 소유자 옆에 다시 그린다.</summary>
        void TeleportBesideOwner()
        {
            Point2D ownerLoc = Owner.Loc;
            if (ownerLoc == null || !InsideMap(m_Map, ownerLoc))
                return;

            World.SendToAll(new QueDele(m_Channel, m_Map, new DeleteObject(m_Serial).Compile()));
            UnregisterFromPlayers();

            TargetM = null;
            m_Loc = FindTileBeside(ownerLoc);

            World.SendToAll(new QueDele(m_Channel, m_Map, new CreateMonster(this, m_Serial).Compile()));
            RegisterToPlayers();
        }

        bool InsideMap(string mapName, Point2D p)
        {
            var full = Map.FullMaps[m_Channel].Where(xe => xe.Key == mapName).FirstOrDefault().Value;
            Map.TiledMap tiled;
            if (full == null || !Map.loadedmaps.TryGetValue(full.Filename, out tiled))
                return false;
            return p.X >= 0 && p.Y >= 0 && p.X < tiled.sizeX && p.Y < tiled.sizeY;
        }
        #endregion

        #region 피해
        /// <summary>몬스터에게 맞는다(Monster.Attack(Summon)). HP가 0이 되면 사라진다.</summary>
        public void TakeDamageFromMonster(Monster attacker, int take)
        {
            if (!Alive || take <= 0)
                return;

            HPCur -= take;                      // 0 이하가 되면 Alive가 꺼지며 화면과 몬스터 목록에서 빠진다

            if (HPCur > 0)
                World.SendToAll(new QueDele(m_Channel, m_Map, new HitAnimation(m_Serial, Convert.ToByte(((float)HPCur / (float)HP) * 100)).Compile()));
            else
                Despawn(string.Format("{0}이(가) 쓰러져 소환이 해제되었습니다.", Name));
        }

        // 플레이어와 다른 소환수의 공격은 받지 않는다. 소환수를 잡아 경험치·전리품을 얻는 길을 막는다.
        public override void TakeDamage(Player player) { }
        public override void TakeDamage(Player player, script.spells.Spell spell) { }
        public override void TakeDamage(Player player, script.spells.Spell spell, short castx, short casty) { }
        public override void TakeDamage(Player owner, Summon summon) { }
        public override void DropLoot(Player play) { }
        public override void DropLoot(Player play, bool forceGround) { }
        // 소환수는 플레이어도, 다른 소환수도 공격하지 않는다.
        public override void Attack(Player player) { }
        public override void Attack(Summon target) { }
        public override void RangedAttack(Player target) { }
        #endregion
    }

    /// <summary>소환 마법 공통 처리. 마나는 시전 처리(IOClient)가 이미 뺀 뒤에 들어온다.</summary>
    public static class SummonManager
    {
        public static void Cast(Player player, script.spells.Spell spell, Func<Summon> create)
        {
            if (player == null || player.client == null)
                return;

            // 소환수는 1마리. 다시 쓰면 기존 소환수를 없애고 새로 부른다.
            if (player.ActiveSummon != null)
                player.ActiveSummon.Despawn(null);

            Summon summon;
            try
            {
                summon = create();              // monstermaster에 해당 INDEX 행이 없으면 여기서 예외가 난다
            }
            catch (Exception e)
            {
                Console.WriteLine(string.Format("Summon create fail: {0} {1}", spell.Name, e));
                player.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, string.Format("{0} 소환에 실패했습니다.", spell.Name)).Compile());
                return;
            }

            player.ActiveSummon = summon;
            summon.Spawn();
            player.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, string.Format("{0} 마법을 사용했습니다.", spell.Name)).Compile());
        }
    }
}
