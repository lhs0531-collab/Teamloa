using LKCamelot.library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.model
{
    public class CombatHandler2
    {
        io.IOClient client;
        PlayerHandler handler;
        public CombatHandler2(io.IOClient client, PlayerHandler handler)
        {
            this.client = client;
            this.handler = handler;
        }

        public void HandleCast(int header, script.spells.Spell spell, Player player, int target = 0, short castx = 0, short casty = 0)
        {
            
        }

        public void HandleMelee(Player play, int swingdir)
        {
            List<BaseObject> target = World.GetTileTarget(play, AdjecentTile(play, swingdir), swingdir);

            if (target == null)
                return;
            var take = play.Dam;
            play.MeleeFrontTile = AdjecentTile(play, swingdir);     // 멘탈소드 방어 무시는 이 칸의 대상에만 적용한다
            play.LastMeleeHitTime = LKCamelot.Server.tickcount.ElapsedMilliseconds;     // 대상이 있을 때만 온다(없으면 위에서 return)

            SendBuffExtraSwings(play);

            foreach (var tar in target)
            {
                if (tar is Player)
                {
                    // 대상마다 따로 계산한다. (예전에는 take에서 방어를 계속 빼 여러 명을 치면 뒤 대상일수록 피해가 줄었다)
                    int ptake = play.Dam - play.MeleeTargetAC((tar as Player).AC, (tar as Player).Loc);     // 멘탈소드: 바라보는 방향 대상만 방어 일부 무시
                    if (ptake <= 0)
                        ptake = 1;
                    (tar as Player).TakeDamage(play, ptake);
                }


                else if (tar is script.monster.Monster)
                {
                    take -= (tar as script.monster.Monster).AC;
                    if (take <= 0)
                        take = 1;

                    (tar as script.monster.Monster).TakeDamage(play);
                }

                else
                    (tar as script.npc.BaseNPC).TakeDamage(play);
            }
        }

        /// <summary>
        /// 트리플/트위스터의 추가 방향 모션. S3처럼 시리얼을 넣어 시전자 본인은 건너뛰고 주변 유저에게만 보낸다.
        /// (본인에게도 보내 보았으나, 평타 중 마법 키를 누르면 클라이언트가 추가 모션을 끊어 트위스터가 뚝뚝 끊겨 보였다.
        ///  본인은 버프를 걸 때 "마법을 사용하였습니다" 안내로 확인한다)
        /// </summary>
        public static void SendBuffExtraSwings(Player play)
        {
            if (play.m_Buffs.Where(Xe => Xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Triple).Any())
            {
                SendExtraSwing(play, (int)play.Face - 1);
                SendExtraSwing(play, (int)play.Face + 1);
            }
            else if (play.m_Buffs.Where(Xe => Xe.Value.BuffEffect.BuffType == script.spells.BuffCase.Twister).Any())
            {
                SendExtraSwing(play, (int)play.Face - 2);
                SendExtraSwing(play, (int)play.Face + 2);
                SendExtraSwing(play, (int)play.Face + 4);
            }
            else
                return;

            // 클라이언트는 휘두르기 모션의 방향으로 캐릭터를 돌려 놓는다. 추가 방향 모션만 보내면 마지막 방향
            // (트위스터는 바라보던 방향의 반대쪽)을 보게 되어, 스페이스를 누르고 있으면 그쪽으로 공격해 사냥이 끊겼다.
            // 마지막에 원래 방향으로 다시 돌려 놓는다.
            World.SendToAll(new QueDele(play.m_Serial, play.m_Channel, play.Map, new ChangeFace(play.m_Serial, (short)play.Face).Compile()));     // 본인 제외
        }

        private static void SendExtraSwing(Player play, int dir)
        {
            Point2D tile = AdjecentTile(play, dir);
            short face = World.AttackRange((short)tile.X, (short)tile.Y, (short)play.Loc.X, (short)play.Loc.Y);
            World.SendToAll(new QueDele(play.m_Serial, play.m_Channel, play.Map, new SwingAnimation(play.m_Serial, face).Compile()));     // 시리얼을 넣으면 본인은 건너뛴다
        }

        public static Point2D AdjecentTile(Player player, int swingloc)
        {
            if (swingloc == -1)
                swingloc = 7;
            if (swingloc == -2)
                swingloc = 6;
            if (swingloc == -3)
                swingloc = 5;
            if (swingloc == -4)
                swingloc = 4;
            if (swingloc == 8)
                swingloc = 0;
            if (swingloc == 9)
                swingloc = 1;
            if (swingloc == 10)
                swingloc = 2;
            if (swingloc == 11)
                swingloc = 3;

            if (swingloc == 0)
                return new Point2D(player.Loc.X, player.Loc.Y - 1);
            if (swingloc == 1)
                return new Point2D(player.Loc.X + 1, player.Loc.Y - 1);
            if (swingloc == 2)
                return new Point2D(player.Loc.X + 1, player.Loc.Y);
            if (swingloc == 3)
                return new Point2D(player.Loc.X + 1, player.Loc.Y + 1);
            if (swingloc == 4)
                return new Point2D(player.Loc.X, player.Loc.Y + 1);
            if (swingloc == 5)
                return new Point2D(player.Loc.X - 1, player.Loc.Y + 1);
            if (swingloc == 6)
                return new Point2D(player.Loc.X - 1, player.Loc.Y);
            if (swingloc == 7)
                return new Point2D(player.Loc.X - 1, player.Loc.Y - 1);

            return new Point2D(1, 1);
        }
    }
}
