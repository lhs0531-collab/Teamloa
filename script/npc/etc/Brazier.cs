using LKCamelot.library;
using LKCamelot.model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.npc
{
    public class Brazier : BaseInstance, IDisposable
    {
        public script.item.Item it;
        public script.item.Item it2;        // 합금 제련용 두 번째 재료 (구리 + 철 = 청동)
        private bool soloNoticeSent;        // 청동 짝이 안 맞아 단독 재련으로 넘어간 것을 알렸는지 (같은 안내를 때릴 때마다 반복하지 않는다)

        public override string Name { get { return "화덕"; } }
        public override byte Sprite { get { return 9; } }
        public override byte aSpeed { get { return 1; } }                 // 프레임 속도
        public override byte aFrames { get { return 4; } }                // 프레임수

        public Brazier(Player player, Point2D loc)
            : base(player, loc, Serial.NewMobile)
        {
            World.SendToAll(new QueDele(player.m_Channel, this.m_Map, new CreateGem(this).Compile()));
        }


        public override bool Alive
        {
            get { return base.Alive; }
            set {
                if (base.Alive == value) return;

                if (value == false)
                {
                    script.item.Item item = new script.item.Brazier();
                    script.npc.BaseNPC npc;

                    World.NewItems.TryAdd(item.m_Serial, item);
                    World.NewNpcs[this.m_Channel].TryRemove(this.m_Serial, out npc);

                    item.Drop(this.m_Channel, this.m_Loc, this.m_Map);

                    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new CreateItemGround2(item, item.m_Serial).Compile()));
                    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new DeleteObject(this.m_Serial).Compile()));
                }
                    
                base.Alive = value; 
            
            }

        }

        public override void Event_Give(Player player, item.Item giveitem, int amount = 1)
        {
            if (giveitem is script.item.장작)
            {
                SetTime(20 * Settings.Second * amount);
                if (giveitem.Quantity <= amount)
                    giveitem.Delete(player);
                else
                {
                    giveitem.Quantity -= amount;
                    player.client.SendPacket(new AddItemToInventory2(giveitem).Compile());
                }
            }
            else if (giveitem is script.item.BasePotion)
            {
                Alive = false;
                World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new DeleteObject(this.m_Serial).Compile()));
                this.Dispose();
            }
            else if (giveitem is script.item.BaseOre && !(giveitem as script.item.BaseOre).IsJewelry)
            {
                if (it == null)
                    it = PutOre(player, giveitem, amount);
                else if (it.Name == giveitem.Name && it.Stage == giveitem.Stage)
                    AddOre(player, it, giveitem, amount);
                // 구리와 철은 함께 넣을 수 있다. 같이 들어 있으면 청동으로 제련된다.
                else if (it2 == null && IsBronzePair(it, giveitem))
                {
                    it2 = PutOre(player, giveitem, amount);
                    Hits = 0;       // 청동 제련은 구리·철을 둘 다 넣은 뒤부터 센다
                }
                else if (it2 != null && it2.Name == giveitem.Name && it2.Stage == giveitem.Stage)
                    AddOre(player, it2, giveitem, amount);
            }
        }

        // 화덕 칸에 처음 넣는 광석
        private script.item.Item PutOre(Player player, item.Item giveitem, int amount)
        {
            var slot = giveitem.Clone();
            slot.Parent = null;
            slot.ParSer = 0;

            if (giveitem.Quantity <= amount)
            {
                giveitem.Delete(player);
            }
            else
            {
                slot.Quantity = amount;
                giveitem.Quantity -= amount;
                player.client.SendPacket(new AddItemToInventory2(giveitem).Compile());
            }
            return slot;
        }

        // 같은 광석(이름·등급)을 화덕 칸에 더 넣는다
        private void AddOre(Player player, item.Item slot, item.Item giveitem, int amount)
        {
            if (slot.Quantity + amount > slot.Limit)
                return;

            else if (giveitem.Quantity <= amount)
            {
                slot.Quantity += amount;
                giveitem.Delete(player);
            }
            else
            {
                slot.Quantity += amount;
                giveitem.Quantity -= amount;
                player.client.SendPacket(new AddItemToInventory2(giveitem).Compile());
            }
        }

        private static bool IsBronzePair(item.Item a, item.Item b)
        {
            return (a is script.item.Copper && b is script.item.Iron) ||
                   (a is script.item.Iron && b is script.item.Copper);
        }

        // 한 번 제련할 때 등급만큼 쓴다 (PG 1, PN 2, PB 3)
        private static bool HasEnough(item.Item ore)
        {
            return ore != null && ore.Stage > 0 && ore.Quantity >= ore.Stage;
        }

        public override void TakeDamage(Player player)
        {
            if (!player.Equipped2.Where(xe=>xe.Value.GetType() == typeof(script.item.MinerSuit)).Any())
                return;

            
            // 첫 칸이 한 번 정련할 만큼 남지 않았고 둘째 칸은 남았으면 자리를 바꿔 둘째 칸을 정련한다.
            // (구리·철 등급이 달라 한쪽만 조금 남으면 청동도, 남은 광석의 단독 정련도 막히던 문제)
            if (it2 != null && !HasEnough(it) && HasEnough(it2))
            {
                var tmp = it;
                it = it2;
                it2 = tmp;
            }
            // 구리·철 둘 다 한 번 쓸 만큼 있을 때만 청동, 아니면 첫 칸만 정련한다.
            bool bronze = it2 != null && IsBronzePair(it, it2) && HasEnough(it) && HasEnough(it2);

            // 구리·철이 함께 들어 있는데 한쪽이 모자라 청동을 못 만들면, 단독 재련으로 넘어간다고 한 번 알린다.
            // 계속 때려 남은 광석만 재련할지, 멈추고 모자란 광석을 더 넣을지는 유저가 정한다.
            if (!bronze && it2 != null && IsBronzePair(it, it2) && HasEnough(it))
            {
                if (!soloNoticeSent)
                {
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1,
                        string.Format("재료가 부족합니다. {0}만 재련합니다.", it.Name)).Compile());
                    soloNoticeSent = true;
                }
            }
            else
                soloNoticeSent = false;

            if (HasEnough(it))
                Hits++;
            else
            {
                player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "재료가 없습니다.").Compile());
            }
            
            if (Hits != 0 && Hits % 10 == 0)
            {                
                // 구리 + 철이 같이 들어 있으면 청동, 아니면 넣은 광석을 정련한다
                var drop = bronze ? new script.item.Bronze() : (it as script.item.BaseOre).OreTaught;
                World.NewItems.TryAdd(drop.m_Serial, drop);
                try
                {
                    player.MinerXP = checked(player.MinerXP + Settings.ScaleSubJobXP((drop as script.item.BaseOre).XP, Settings.MinerRate[0]));
                    drop.Drop(player);

                    World.SendToAll(new QueDele(player.m_Channel, player.Map, new CreateItemGround2(drop, drop.m_Serial).Compile()));
                    Hits = 0;
                }
                catch (OverflowException)
                {
                    player.client.SendPacket(new UpdateChatBox(0x00, 0xff, 1, "경험치를 누적할 수 없습니다.").Compile());
                }
                
                it.Quantity -= it.Stage;
                if (bronze)
                    it2.Quantity -= it2.Stage;

                if (it2 != null && it2.Quantity < 1)
                    it2 = null;
                if (it.Quantity < 1)
                {
                    it = it2;       // 남은 재료를 첫 칸으로 당긴다
                    it2 = null;
                }
            }
        }

        public override List<string> ViewInfo()
        {
            var info = new List<string>() { Name };
            var ore = it;
            if (ore == null)
                info.Add("재료 : 없음");
            else
            {
                // 한 번 제련할 때 등급(PG 1, PN 2, PB 3)만큼 쓴다.
                string line = string.Format("재료 : {0}({1}) {2}개", ore.Name, (script.item.BaseOre.OreTypeE)ore.Stage, ore.Quantity);
                if (ore.Stage > 0)
                    line += string.Format(" (제련 {0}회분)", ore.Quantity / ore.Stage);
                info.Add(line);
            }
            if (it2 != null)
            {
                info.Add(string.Format("재료 : {0}({1}) {2}개 (제련 {3}회분)", it2.Name, (script.item.BaseOre.OreTypeE)it2.Stage, it2.Quantity, it2.Stage > 0 ? it2.Quantity / it2.Stage : 0));
                if (IsBronzePair(it, it2))
                    info.Add("구리 + 철 → 청동");
            }
            info.Add(RemainTimeText());
            return info;
        }

        public override void Dispose()
        {
            if (it != null)
                it.Drop(this.m_Channel, this.m_Loc, this.m_Map);
            if (it2 != null)
                it2.Drop(this.m_Channel, this.m_Loc, this.m_Map);
        }


    }
}
