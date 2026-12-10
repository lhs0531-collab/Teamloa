using LKCamelot.model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.npc
{
    public class Aron : BaseNPC
    {
        // 누적 턴 보상을 지급한다. 지급 품목은 script.TurnRewardPolicy에서 정한다.
        private void GiveTurnReward(Player player, string stat, int turn, Type[] reward)
        {
            var names = new List<string>();
            foreach (var type in reward)
            {
                try
                {
                    var rewardItem = (script.item.Item)Activator.CreateInstance(type);
                    // 반지·목걸이는 만들 때 옵션 단계(+0~+4)가 무작위로 정해진다. 턴 보상은 최대(+4)로 고정해 준다.
                    if (rewardItem is script.item.BaseAccessory)
                        rewardItem.Stage = 4;
                    var prize = rewardItem.Inventory(player);
                    if (prize != null)
                        names.Add(prize.Name);
                    else
                        Console.WriteLine(string.Format("{0} : failed to add turn reward {1} ({2}턴)", player.Name, type.Name, turn));
                }
                catch (Exception e)
                {
                    Console.WriteLine(string.Format("{0} : failed to add turn reward {1} ({2}턴) {3}", player.Name, type.Name, turn, e));
                }
            }

            io.IOClient.WriteTurnLog(DateTime.Now.ToString("[yyyy/MM/dd HH:mm:ss]: ") + "[턴보상 " + turn + "] " + player.Name + " : " + string.Join(", ", names));
            this.Event_Chat(string.Format("{0}속성이 올랐다네. {1}턴을 이루었으니 보상을 주겠네.", stat, turn), true);
        }

        public override string Name { get { return "아론"; } }
        public override List<string> ChatString
        {
            get
            {
                return new List<string>()
                {
                    "승급하고 싶으면, 작은체력시약을 나에게 주시오.",
                    "요즘 알리아스는 잘있는지 궁금하구나...",
                    "\"힘속성 올려주세요\"하면 경험치를 힘속성으로 바꿔준다네.",
                    "\"지력속성 올려주세요\"하면 경험치를 지력속성으로 바꿔준다네.",
                    "\"숙련속성 올려주세요\"하면 경험치를 숙련속성으로 바꿔준다네.",
                    "\"생명속성 올려주세요\"하면 경험치를 생명속성으로 바꿔준다네.",
                    "\"기사 시켜주세요\"하면 기사가 됩니다.",
                    "\"검객 시켜주세요\"하면 검객이 됩니다.",
                    "\"샤먼 시켜주세요\"하면 샤먼이 됩니다.",
                    "\"위저드 시켜주세요\"하면 위저드가 됩니다.",
                    "\"턴 초기화 해주세요\"하면 턴 속성을 다시 나눌 수 있다네.",

                };
            }
        }
        public override byte Sprite { get { return (int)4; } }
        public override byte aSpeed { get { return 4; } }
        public override byte aFrames { get { return 7; } }

        public Aron(Serial serial, int Channel, string Map, Point2D Loc)
            : base(serial)
        {
            base.m_Channel = Channel;
            base.m_Map = Map;
            base.m_Loc = new Point2D(Loc.X, Loc.Y);
        }

        public override void Event_Message(Player player, string[] str2, string str)
        {
            #region 시켜줘
            if ((str2[0] == "기사" || str2[0] == "검객" || str2[0] == "위저드" || str2[0] == "샤먼" || str2[0] == "승급") && str2[1] == "시켜줘")
            {
                this.Event_Chat("버르장머리가 없구나", true);
            }
            #endregion

            #region 시켜주세요
            else if ((str2[0] == "기사" || str2[0] == "검객" || str2[0] == "위저드" || str2[0] == "샤먼" || str2[0] == "승급") && str2[1] == "시켜주세요")
            {
                if (str2[0] == "승급")
                {
                    if (player.Promo >= 6)
                    {
                        this.Event_Chat("작은 마력시약을 나에게 건내주게나..", true);
                        player.client.AronStage = 3;
                    }
                    else if (player.Level >= 80)
                    {
                        this.Event_Chat("작은 체력시약을 나에게 건내주게나..", true);
                        player.client.AronStage = 4;
                    }
                    else
                        this.Event_Chat("아직 수련이 부족하구나..", true);
                }
                else
                {
                    if (player.Level >= 5 && player.Promo == 0)
                    {
                        if (player.GetFreeSlots() >= player.Equipped2.Count)
                        {
                            foreach (var it in player.Equipped2.Values)
                            {
                                it.Unequip(player, it.InvSlot);
                            }
                            switch (str2[0])
                            {
                                case "기사":
                                    player.Class = LKCamelot.library.Class.Knight;
                                    break;
                                case "검객":
                                    player.Class = LKCamelot.library.Class.Swordsman;
                                    break;
                                case "위저드":
                                    player.Class = LKCamelot.library.Class.Wizard;
                                    break;
                                case "샤먼":
                                    player.Class = LKCamelot.library.Class.Shaman;
                                    break;
                                default:
                                    return;
                            }
                            this.Event_Chat(string.Format("넌 이제 {0} 되었다.", str2[0]), true);
                        }
                        else
                            this.Event_Chat(string.Format("짐이 많아보이는구나."), true);
                    }
                    else
                    {
                        this.Event_Chat("아직 수련이 부족하구나..", true);
                    }

                }
            }
            #endregion

            #region 턴 초기화해주세요
            // 흐름: "턴 초기화 해주세요" -> "하겠느냐?" -> "예" -> 초기화 + 골드 지불(전직 책 가격). 띄어쓰기는 무시한다.
            else if (str.Replace(" ", "") == "턴초기화해주세요")
            {
                if (player.b_Str + player.b_Men + player.b_Dex + player.b_Vit == 0)
                    this.Event_Chat("턴 속성이 없구나.", true);
                else if (player.Gold < Settings.ClassBookPrice)
                    this.Event_Chat("정성이 부족하구나.", true);
                else
                {
                    this.Event_Chat("하겠느냐?", true);
                    player.client.AronStage = 5;
                }
            }
            #endregion

            #region 예
            else if (str == "예")
            {
                // 턴 초기화 확인 (AronStage 5)
                if (player.client.AronStage == 5)
                {
                    player.client.AronStage = 0;

                    // "하겠느냐?" 이후 골드를 썼거나 턴 상태가 바뀐 경우에만 걸린다. 다시 묻지 않고 같은 답을 한다.
                    if (player.b_Str + player.b_Men + player.b_Dex + player.b_Vit == 0)
                    {
                        this.Event_Chat("턴 속성이 없구나.", true);
                        return;
                    }
                    if (player.Gold < Settings.ClassBookPrice)
                    {
                        this.Event_Chat("정성이 부족하구나.", true);
                        return;
                    }

                    player.Gold -= Settings.ClassBookPrice;
                    uint moved = player.ResetTurnStats();
                    io.IOClient.WriteTurnLog(DateTime.Now.ToString("[yyyy/MM/dd HH:mm:ss]: ") + "[초기화 " + moved + "] " + player.Name);
                    this.Event_Chat("턴 속성을 초기화했다네.", true);
                    player.NotifyUnspentTurn();
                    return;
                }

                if (player.Class == library.Class.BlackSmith || player.Class == library.Class.Miner)
                    return;

                if (
                    (player.Level >= 80 && player.Level <= 99) || 
                    ( (player.Level >= (90 + (20 * player.Promo)) && (player.Level <= (100 + (20 * player.Promo)))) )
                    )
                {
                    if (player.Level >= Settings.MaxLevel)
                        return;

                    if (player.client.AronStage == 1)
                    {
                        player.client.AronStage = 0;
                        if (player.Promo == 0)
                        {
                            player.XP = 0;
                            player.Level = 101;
                            player.Extra += 30;
                        }
                        else if (player.Promo >= 1)
                        {
                            player.XP = 0;
                            if (player.Promo == 1) player.Extra += 50;
                            if (player.Promo == 2) player.Extra += 80;
                            if (player.Promo == 3) player.Extra += 120;
                            if (player.Promo == 4) player.Extra += 180;
                            if (player.Promo == 5) player.Extra += 260;
                            if (player.Promo == 6) player.Extra += 360;

                            if (player.Promo == 7) player.Extra += 480;
                            if (player.Promo == 8) player.Extra += 620;
                            if (player.Promo == 9) player.Extra += 780;
                            if (player.Promo == 10) player.Extra += 960;
                            if (player.Promo == 11) player.Extra += 1160;

                            if (player.Promo == 6 && player.GetFreeSlots() > 0)
                            {
                                script.item.Item prize = null;
                                if (player.Class == LKCamelot.library.Class.Knight)
                                    prize = new script.item.Excalibur().Inventory(player);
                                if (player.Class == LKCamelot.library.Class.Swordsman)
                                    prize = new script.item.DaeungDaegum().Inventory(player);
                                if (player.Class == LKCamelot.library.Class.Wizard)
                                    prize = new script.item.Kassandra().Inventory(player);
                                if (player.Class == LKCamelot.library.Class.Shaman)
                                    prize = new script.item.TaegkFan().Inventory(player);
                                if (player.Class == library.Class.Beginner)
                                    prize = new script.item.GoldVest().Inventory(player);
                                try
                                {
                                    World.NewItems.TryAdd(prize.m_Serial, prize);
                                    player.client.SendPacket(new AddItemToInventory2(prize).Compile());
                                }
                                catch { Console.WriteLine(player.Name + " : failed to add promo item"); }
                            }

                            player.Level = (short)((100 + (20 * player.Promo)) + 1);

                            if (Settings.PromoAlarm)
                            {
                                string message = string.Format("[시스템] {0}님께서 {1}승이 되었습니다.", player.Name, player.Promo);
                                World.SendToAll(new QueDele("all", new UpdateChatBox(0x80, 0x03, 384, message).Compile()));
                            }
                        }

                        this.Event_Chat("넌 이제 승급이 되었다.", true);
                        player.client.SendPacket(new SetLevelGold(player).Compile());
                        player.client.SendPacket(new UpdateCharStats(player).Compile());
                    }
                }

                else
                {
                    this.Event_Chat("아직 수련이 부족하구나..", true);
                    player.client.AronStage = 0;
                }
            }
            #endregion

            #region 미분배 턴 올려주세요
            // 전직·초기화로 회수된 턴이 남아 있으면 경험치 없이 그 턴부터 쓴다.
            // "힘 올려주세요"(1) 또는 "힘 100 올려주세요"(수량 지정)
            else if ((str2[0] == "힘" || str2[0] == "지력" || str2[0] == "숙련" || str2[0] == "생명")
                && player.b_Extra > 0
                && ((str2.Length == 2 && str2[1] == "올려주세요") || (str2.Length == 3 && str2[2] == "올려주세요")))
            {
                uint amount = 1;
                if (str2.Length == 3
                    && (!uint.TryParse(str2[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out amount) || amount == 0))
                {
                    this.Event_Chat("\"힘 100 올려주세요\"처럼 말하게나.", true);
                    return;
                }

                if (amount > player.b_Extra)
                    amount = player.b_Extra;

                ushort current = str2[0] == "힘" ? player.b_Str : str2[0] == "지력" ? player.b_Men : str2[0] == "숙련" ? player.b_Dex : player.b_Vit;
                uint room = (uint)(ushort.MaxValue - current);
                if (amount > room)
                    amount = room;
                if (amount == 0)
                {
                    this.Event_Chat("그 속성은 더 올릴 수 없구나.", true);
                    return;
                }

                switch (str2[0])
                {
                    case "힘":
                        player.b_Str += (ushort)amount;
                        break;
                    case "지력":
                        player.b_Men += (ushort)amount;
                        break;
                    case "숙련":
                        player.b_Dex += (ushort)amount;
                        break;
                    case "생명":
                        player.b_Vit += (ushort)amount;
                        break;
                }
                player.b_Extra -= amount;

                io.IOClient.WriteTurnLog(DateTime.Now.ToString("[yyyy/MM/dd HH:mm:ss]: ") + "[재분배 " + str2[0] + " " + amount + "] " + player.Name);
                player.client.SendPacket(new UpdateCharStats(player).Compile());
                this.Event_Chat(string.Format("{0}속성이 {1} 올랐다네. 남은 턴은 {2}이라네.", str2[0], amount, player.b_Extra), true);
            }
            #endregion

            #region 올려주세요
            else if ( (str2[0] == "힘" || str2[0] == "지력" || str2[0] == "숙련" || str2[0] == "생명") && str2[1] == "올려주세요")
            {
                if (Settings.MaxLevel != player.Level || (Settings.MaxLevel == player.Level && player.XP < Settings.TrunXP))
                {
                    this.Event_Chat("아직 수련이 부족하구나..", true);
                    return;
                }

                // 턴 속성은 ushort라 최대치에서 더 올리면 0으로 돌아간다.
                ushort currentTurn = str2[0] == "힘" ? player.b_Str : str2[0] == "지력" ? player.b_Men : str2[0] == "숙련" ? player.b_Dex : player.b_Vit;
                if (currentTurn == ushort.MaxValue)
                {
                    this.Event_Chat("그 속성은 더 올릴 수 없구나.", true);
                    return;
                }

                // 이번 턴으로 보상 턴에 도달하면 받을 자리가 있어야 올려준다. (자리가 없어 보상을 놓치는 일을 막는다)
                int nextTurn = player.TotalBounsStat + 1;
                Type[] turnReward = script.TurnRewardPolicy.GetReward(nextTurn);
                if (turnReward != null && player.GetFreeSlots() < turnReward.Length)
                {
                    this.Event_Chat(string.Format("{0}턴 보상을 받을 자리가 없구나. 소지품을 {1}칸 비우고 오게나.", nextTurn, turnReward.Length), true);
                    return;
                }

                player.m_XP -= Settings.TrunXP;
                io.IOClient.WriteTurnLog(DateTime.Now.ToString("[yyyy/MM/dd HH:mm:ss]: ") + "["+str2[0] +"] " + player.Name);
                switch (str2[0])
                {
                    case "힘":
                        player.b_Str += 1;
                        break;
                    case "지력":
                        player.b_Men += 1;
                        break;
                    case "숙련":
                        player.b_Dex += 1;
                        break;
                    case "생명":
                        player.b_Vit += 1;
                        break;
                }

                player.client.SendPacket(new XPChange(player.m_XP).Compile());
                player.client.SendPacket(new UpdateCharStats(player).Compile());
                if (turnReward != null)
                    GiveTurnReward(player, str2[0], nextTurn, turnReward);
                else
                    this.Event_Chat(string.Format("{0}속성이 올랐다네", str2[0]), true);
            }
            #endregion

        }
        public override void Event_Give(Player player, item.Item giveitem, int amount = 0)
        {
            if (giveitem.GetType() == typeof(script.item.PromoteLifeDrug) && player.client.AronStage == 4)
            {
                player.client.AronStage = 1;
                giveitem.Delete(player);
                this.Event_Chat("이제 승급해도 되겠느냐?", true);
            }
            else if (giveitem.GetType() == typeof(script.item.PromoteMagicDrug) && player.client.AronStage == 3)
            {
                player.client.AronStage = 1;
                giveitem.Delete(player);
                this.Event_Chat("이제 승급해도 되겠느냐?", true);
            }
        }


    }
}
