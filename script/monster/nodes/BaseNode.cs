
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.library;
using LKCamelot.model;
namespace LKCamelot.script.monster
{
    public class BaseNode : monster.Monster
    {
        public int Hits = 0;

        protected bool IsAbalRewardHit()
        {
            double rate = Settings.ABALRate[0];
            if (rate <= 0 || double.IsNaN(rate) || double.IsInfinity(rate))
                return false;

            int interval = Math.Max(1, (int)Math.Round(50.0 / rate, MidpointRounding.AwayFromZero));
            return Hits % interval == 0;
        }

        public virtual int aFrames { get { return 0; } }
        public virtual int aStartFrames { get { return 0; } }

        public override void TakeDamage(Player player, spells.Spell spell) { }
        public override void TakeDamage(Player player, spells.Spell spell, short castx, short casty) { }    // 울트라 빅뱅. 광맥은 마법으로 부서지지 않는다
        public override void TakeDamage(Player player)
        {
            if (!player.Equipped2.Where(xe=>xe.Value.GetType() == typeof(script.item.MinerSuit)).Any())
                return;
            
            Hits++;
            if (Hits % 10 == 0)
            {
                if (player.MinerLevel < Level - 5)
                {
                    // 광부 레벨보다 6 이상 높은 광석: 경험치가 깎인다(0 아래로는 내려가지 않는다).
                    int levelBefore = player.MinerLevel;
                    player.MinerXP = Math.Max(0, player.MinerXP - this.XP);

                    string msg = player.MinerLevel < levelBefore
                        ? string.Format("레벨이 부족하여 광부 경험치가 감소했습니다. 광부 레벨이 {0}(으)로 내려갔습니다.", player.MinerLevel)
                        : "레벨이 부족하여 광부 경험치가 감소했습니다.";
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, msg).Compile());
                }
                else
                {
                    try
                    {
                        var item = DropLoot(player);

                        if (item != null)
                        {
                            int gain;
                            if (item.Stage == 1)
                                gain = this.XP;
                            else if (item.Stage == 2)
                                gain = (int)(0.80 * this.XP);
                            else
                                gain = (int)(0.60 * this.XP);

                            player.MinerXP = checked(player.MinerXP + Settings.ScaleSubJobXP(gain, Settings.MinerRate[0]));
                        }

                        if (Hits >= 100)
                        {
                            Alive = false;
                            Hits = 0;
                        }
                    }
                    catch (OverflowException)
                    {
                        player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "더 이상 경험치를 누적할 수 없습니다.").Compile());
                    }
                }
            }
        }


        public script.item.Item DropLoot(Player play)
        {
            if (Loot != null)
            {
                foreach (var loot in Loot.m_Entries)
                {
                    if (loot.TryDrop())
                    {
                        var inst = Activator.CreateInstance(Type.GetType(loot.t_item.ToString()));

                        if (play.AutoLoot) lock (play.InvLock)
                        {
                            if (play.GetFreeSlots() > 0)
                            {
                                inst = (inst as script.item.Item).Inventory(play);
                                string itdrop = this.Name + " gave you " + (inst as script.item.Item).Name + ".";
                                play.client.SendPacket(new UpdateChatBox(0xff, 0xff, 1, itdrop).Compile());
                                play.client.SendPacket(new LKCamelot.model.AddItemToInventory2((inst as script.item.Item)).Compile());
                            }
                            else
                            {
                                (inst as script.item.Item).Drop(play);
                            }
                            World.NewItems.TryAdd((inst as script.item.Item).m_Serial, (inst as script.item.Item));
                        }
                        else
                        {
                            if (!(inst as script.item.BaseOre).IsJewelry)
                            {
                                if (play.MinerLevel >= this.Level)                                                      // 최상
                                    (inst as script.item.BaseOre).Stage = 1;
                                else if (play.MinerLevel >= this.Level - 2 && play.MinerLevel >= this.Level - 1)        // 중간
                                    (inst as script.item.BaseOre).Stage = 2;
                                else                                                                                    // 하위
                                    (inst as script.item.BaseOre).Stage = 3;
                            }
                            else
                                (inst as script.item.BaseOre).Stage = 1;

                            (inst as script.item.Item).Drop(play);
                            World.NewItems.TryAdd((inst as script.item.Item).m_Serial, (inst as script.item.Item));
                            World.SendToAll(new QueDele(play.m_Channel, play.Map, new CreateItemGround2((inst as script.item.Item), (inst as script.item.Item).m_Serial).Compile()));
                        }
                        return (inst as script.item.Item);
                    }
                }
            }
            return null;
        }

        public BaseNode(Serial serial)
        {
            this.m_Serial = serial;
            HPCur = HP;
        }

        public BaseNode()
        {
            if (m_Serial == 0)
                m_Serial = Serial.NewMobile;
            HPCur = HP;
        }
    }
}
