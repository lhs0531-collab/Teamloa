using LKCamelot.library;
using LKCamelot.model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.script.npc
{
    public class Anvil : BaseInstance, IDisposable
    {
        public script.item.Item Upgrade;

        int reqLevel = 0, GiveXP = 0;
        string Enable = string.Empty;
        script.item.Item Result;

        // 강화는 첫 망치질에서 성공 여부만 정해 두고, 망치질이 끝났을 때 넣어 둔 아이템(Upgrade) 자체의 단수를 올린다.
        // (예전에는 첫 망치질에서 한 단 높은 복제본을 미리 만들어 두어, 망치질이 끝나기 전에는 같은 아이템이 두 개 존재했다)
        bool Upgrading = false, UpgradeSuccess = false;

        public Dictionary<string, script.item.Item> it = new Dictionary<string, item.Item>();

        public override string Name { get { return "모루"; } }
        public override byte Sprite { get { return 10; } }
        public override byte aSpeed { get { return 1; } }                 // 프레임 속도
        public override byte aFrames { get { return 4; } }                // 프레임수

        public Anvil(Player player, Point2D loc)
            : base(player, loc, Serial.NewMobile)
        {
            World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new CreateGem(this).Compile()));
        }

        public override bool Alive
        {
            get { return base.Alive; }
            set
            {
                if (base.Alive == value) return;

                if (value == false)
                {
                    script.item.Item item = new script.item.Anvil();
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


        public override void Event_Give(Player player, item.Item giveitem, int amount)
        {
            // 악세는 제작·강화에 쓰지 않는다. 받으면 이름만 같은 것끼리 합쳐져 등급이 복사된다.
            if (giveitem is script.item.BaseAccessory)
                return;

            Hits = 0;

            if ((giveitem is script.item.BaseArmor) || (giveitem is script.item.BaseWeapon))
            {
                // 이미 강화할 아이템이 있거나 제작이 진행 중이면 받지 않는다.
                if (Upgrade != null || Enable != string.Empty)
                    return;
                Upgrade = giveitem.Clone();
                giveitem.Delete(player);
            }
            else if (giveitem is script.item.BasePotion)
            {
                Alive = false;
                World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new DeleteObject(this.m_Serial).Compile()));
                this.Dispose();
            }
            //장작일경우
            else if (giveitem is script.item.장작)
            {
                if (giveitem.Quantity <= amount)
                {
                    giveitem.Delete(player);
                    SetTime(20 * Settings.Second * amount);
                }
                else
                {
                    giveitem.Quantity -= amount;
                    SetTime(20 * Settings.Second * amount);
                    player.client.SendPacket(new AddItemToInventory2(giveitem).Compile());
                }
            }
            // 보석일 경우
            else if (!(giveitem is script.item.BaseOre && !(giveitem as script.item.BaseOre).IsJewelry))
            {
                if (giveitem.Quantity <= amount)
                {
                    var item = it.Where(xe => xe.Key == giveitem.Name).FirstOrDefault().Value;
                    if (item == null)
                    {
                        script.item.Item clone = giveitem.Clone();
                        clone.Parent = null;
                        clone.ParSer = 0;
                        it.Add(giveitem.Name, clone);
                    }
                    else if (item != null && item.Quantity + amount <= item.Limit)
                        item.Quantity += amount;
                    else
                        return;
                    giveitem.Delete(player);
                }
                else
                {
                    int gap = giveitem.Quantity - amount;

                    var item = it.Where(xe => xe.Key == giveitem.Name).FirstOrDefault().Value;
                    if (item == null)
                    {
                        var its = giveitem.Clone();
                        its.Quantity = amount;
                        its.Parent = null;
                        its.ParSer = 0;
                        giveitem.Quantity = gap;

                        it.Add(its.Name, its);
                    }

                    else if (item != null && item.Quantity + amount <= item.Limit)
                    {
                        item.Quantity += amount;
                        giveitem.Quantity = giveitem.Quantity - amount;
                    }
                    else
                        return;
                    player.client.SendPacket(new AddItemToInventory2(giveitem).Compile());
                }
            }
        }

        public override void TakeDamage(Player player)
        {
            if (!player.Equipped2.Where(xe=>xe.Value.GetType() == typeof(script.item.BlackSmithSuit)).Any())
                return;



            if (Enable == string.Empty)
                Enable = Process(player, ref Result, ref reqLevel, ref GiveXP);
            else if (Enable != string.Empty && reqLevel <= player.BSLevel)
                Hits++;
            else
                return;

            if (Enable != string.Empty)
            {
                #region 멘트
                if (Hits == 1)
                {
                    Event_Chat(Enable + " 아이템 제작을 시작합니다.", true);
                }
                else if (Hits == 10)
                {
                    Event_Chat("영차~! 영차~!", true);
                }
                else if (Hits == 20)
                {
                    Event_Chat("거의 완성됬습니다.", true);
                }
                #endregion
                else if (Hits != 0 && Hits % 30 == 0)
                {
                    if (Upgrading)
                    {
                        if (Upgrade != null && UpgradeSuccess)
                        {
                            Upgrade.Stage++;
                            Upgrade.Drop(player);
                            Event_Chat(Enable + " 제작에 성공하였습니다.", true);
                        }
                        else
                        {
                            if (Upgrade != null && Upgrade.Stage <= 3)
                            {
                                Upgrade.Stage = 0;
                                Upgrade.Drop(player);
                            }
                            else if (Upgrade != null)
                                Upgrade.Delete(player);
                            Event_Chat("아이템 제작에 실패하였습니다.", true);
                        }
                    }
                    else if (Result != null)
                    {
                        try
                        {
                            player.BSXP = checked(player.BSXP + Settings.ScaleSubJobXP(GiveXP, Settings.BSRate[0]));
                            Result.Drop(player);
                            Event_Chat(Enable + " 제작에 성공하였습니다.", true);
                        }
                        catch (OverflowException)
                        {
                            Event_Chat(Enable + "경험치를 누적할 수 없습니다.", true);
                        }
                    }
                    else
                        Event_Chat("아이템 제작에 실패하였습니다.", true);

                    Upgrade = Result = null;
                    Upgrading = UpgradeSuccess = false;
                    Enable = string.Empty;
                    GiveXP = 0;
                    Hits = 0;
                    reqLevel = 0;
                }
            }
            else if (Upgrade == null && player.BSCraftTarget != null)
                Event_Chat(string.Format("{0} 재료가 맞지 않습니다.", ItemKoreanName(player.BSCraftTarget)));
            else
                Event_Chat("재료가 부족합니다.");
        }

        private string Process(Player player, ref item.Item Result, ref int reqLevel, ref int GiveXP)
        {

            if (Upgrade != null)
            {
                if (Upgrade.Stage >= 10)
                    return string.Empty;

                #region 방어구
                if (Upgrade is script.item.BaseArmor)
                {
                    var item = it.Where(xe=> xe.Value is script.item.BaseOre && (xe.Value as script.item.BaseOre).IsJewelry && xe.Value.Name == Settings.BSArmor[Upgrade.Stage] ).FirstOrDefault();

                    // 보석이 필요한 개수만큼 있어야 시작한다 (모자라면 시작하지 않고 보석도 그대로 둔다)
                    int need = UpgradeGemCount(Upgrade.Stage);
                    if (item.Value == null || item.Value.Quantity < need || Settings.BSUpgradeLevelTable[Upgrade.Stage] > player.BSLevel)
                        return string.Empty;

                    item.Value.Quantity -= need;


                    if (item.Value.Quantity < 1)
                        it.Remove(item.Value.Name);

                    Upgrading = true;
                    UpgradeSuccess = RollUpgrade(Upgrade.Stage);
                    return string.Format("{0} {1}", Upgrade.NPrefix(Upgrade.Stage + 1), Upgrade.Name);
                }
                #endregion

                #region 무기
                else if (Upgrade is script.item.BaseWeapon)
                {
                    var item = it.Where(xe => xe.Value is script.item.BaseOre && (xe.Value as script.item.BaseOre).IsJewelry && xe.Value.Name == Settings.BSWeapons[Upgrade.Stage]).FirstOrDefault();

                    // 보석이 필요한 개수만큼 있어야 시작한다 (모자라면 시작하지 않고 보석도 그대로 둔다)
                    int need = UpgradeGemCount(Upgrade.Stage);
                    if (item.Value == null || item.Value.Quantity < need || Settings.BSUpgradeLevelTable[Upgrade.Stage] > player.BSLevel)
                        return string.Empty;

                    item.Value.Quantity -= need;


                    if (item.Value.Quantity < 1)
                        it.Remove(item.Value.Name);

                    Upgrading = true;
                    UpgradeSuccess = RollUpgrade(Upgrade.Stage);
                    return string.Format("{0} {1}", Upgrade.NPrefix(Upgrade.Stage + 1), Upgrade.Name);
                }
                #endregion

                else
                    return string.Empty;
            }
            else if (Upgrade == null && it.Count() != 0)
            {
                #region 아이템 만들기 V2
                //foreach (var table in Settings.BSItemsTable2.Reverse())
                //{
                //    bool check = false;

                //    //bool t = table.Value.Keys.ToList().Contains(it.Values);
                //}
                #endregion


                // 아이템 만들기
                #region 아이템 만들기 V1
                foreach (var table in Settings.BSItemsTable.Reverse())
                {
                    bool check = false;
                    // @아이템제작으로 정해 둔 아이템이 있으면 그 제작식만 본다 (재료가 맞지 않으면 다른 아이템으로 넘어가지 않는다)
                    if (!IsCraftTarget(table.Key, player.BSCraftTarget))
                        continue;
                    // 리스트가 같은지 비교
                    if ( World.ArrayEqual(table.Value.Keys.ToList(), it.Keys.ToList()) )
                    {
                        check = true;
                        var key = table.Key.Split(',');

                        if (Convert.ToInt32(key[0]) > player.BSLevel)
                        {
                            check = false;
                            continue;
                        }

                        Dictionary<string, script.item.Item> copy = new Dictionary<string, item.Item>(it);
                        foreach (var ii in copy)
                        {
                            int decrease;
                            table.Value.TryGetValue(ii.Key, out decrease);
                            if (ii.Value.Quantity < decrease)
                            {
                                check = false;
                                break;
                            }
                        }
                        if (check == false)
                            continue;


                        reqLevel = Convert.ToInt32(key[0]);
                        foreach (var ii in copy)
                        {
                            int decrease;
                            table.Value.TryGetValue(ii.Key, out decrease);

                            it[ii.Key].Quantity -= decrease;
                            if (it[ii.Key].Quantity < 1)
                                it.Remove(ii.Key);
                        }

                        Result = (script.item.Item)Activator.CreateInstance(System.Type.GetType("LKCamelot.script.item." + key[3]));

                        var roll = Util.Random(1, 10000);
                        if (roll > Convert.ToInt32(key[2]))
                        {
                            string re = Result.NPrefix() + " " + Result.Name;
                            Result = null;
                            return re;
                        }   
                        
                        GiveXP = Convert.ToInt32(key[1]);
                        World.NewItems.TryAdd(Result.m_Serial, Result);
                        return Result.NPrefix() + " " + Result.Name;
                    }
                }
                return string.Empty;
                #endregion
            }
            return string.Empty;
        }

        public override List<string> ViewInfo()
        {
            return ViewInfo(null);
        }

        public override List<string> ViewInfo(Player viewer)
        {
            var info = new List<string>() { Name };

            List<script.item.Item> mats;
            try { mats = it.Values.ToList(); }
            catch (InvalidOperationException) { mats = new List<script.item.Item>(); }   // 다른 사람이 동시에 넣는 중이면 이번엔 비워서 보여 준다

            if (mats.Count == 0)
                info.Add("재료 : 없음");
            foreach (var m in mats)
                info.Add(string.Format("재료 : {0} {1}개", m.Name, m.Quantity));

            var up = Upgrade;
            if (up != null)
            {
                info.Add(string.Format("강화 : {0} {1}", up.NPrefix(up.Stage), up.Name));
                info.AddRange(UpgradeText(up, mats, viewer));
            }
            else if (viewer != null && mats.Count != 0)
                info.Add(CraftableText(mats, viewer.BSLevel, viewer.BSCraftTarget));

            info.Add(RemainTimeText());
            return info;
        }

        /// <summary>강화에 드는 보석 개수: 7단계 2개, 8단계 3개, 9단계 4개, 그 아래 1개</summary>
        private static int UpgradeGemCount(int stage)
        {
            return stage >= 9 ? 4 : stage >= 8 ? 3 : stage >= 7 ? 2 : 1;
        }

        /// <summary>
        /// 강화할 때 필요한 보석·개수·레벨·성공 확률. 실제 강화(Process, RollUpgrade)와 같은 기준이다.
        /// </summary>
        private static List<string> UpgradeText(script.item.Item up, List<script.item.Item> mats, Player viewer)
        {
            var lines = new List<string>();
            int stage = up.Stage;
            if (stage >= 10)
            {
                lines.Add("더 이상 강화할 수 없습니다.");
                return lines;
            }

            List<string> gems;
            if (up is script.item.BaseArmor) gems = Settings.BSArmor;
            else if (up is script.item.BaseWeapon) gems = Settings.BSWeapons;
            else return lines;

            string gem = gems[stage];
            int need = UpgradeGemCount(stage);
            int have = mats.Where(m => m is script.item.BaseOre && (m as script.item.BaseOre).IsJewelry && m.Name == gem).Sum(m => m.Quantity);
            int reqLevel = Settings.BSUpgradeLevelTable[stage];

            lines.Add(string.Format("다음 단계 : {0} {1}", up.NPrefix(stage + 1), up.Name));
            lines.Add(string.Format("필요 재료 : {0} {1}개 (넣은 수량 {2}개)", gem, need, have));
            lines.Add(string.Format("필요 레벨 : 대장장이 {0}{1}", reqLevel,
                viewer != null && viewer.BSLevel < reqLevel ? " (레벨 부족)" : ""));
            lines.Add(string.Format("성공 확률 : {0}%", 100 - 10 * stage));          // RollUpgrade: Random(0~99) >= 10 × 단계
            return lines;
        }

        /// <summary>
        /// 지금 재료로 몇 개를 만들 수 있는지. 실제 제작(TakeDamage)과 같은 순서로 고른다:
        /// 제작표를 뒤에서부터 보며 재료 종류가 똑같고, 레벨이 되고, 수량이 충분한 첫 아이템을 만든다.
        /// 재료 종류가 같은 아이템이 여럿이면(예: 대거·플뢰레·마스크) 높은 것부터 만들어지므로 섞여서 나올 수 있다.
        /// </summary>
        private static string CraftableText(List<script.item.Item> mats, int bsLevel, string target)
        {
            var left = mats.ToDictionary(m => m.Name, m => m.Quantity);
            var made = new List<KeyValuePair<string, int>>();

            for (int guard = 0; guard < 10000; guard++)
            {
                KeyValuePair<string, Dictionary<string, int>> pick = default(KeyValuePair<string, Dictionary<string, int>>);
                foreach (var table in Settings.BSItemsTable.Reverse())
                {
                    if (!IsCraftTarget(table.Key, target))
                        continue;
                    if (!World.ArrayEqual(table.Value.Keys.ToList(), left.Keys.ToList()))
                        continue;
                    if (Convert.ToInt32(table.Key.Split(',')[0]) > bsLevel)
                        continue;
                    if (table.Value.Any(r => left[r.Key] < r.Value))
                        continue;
                    pick = table;
                    break;
                }
                if (pick.Value == null)
                    break;

                foreach (var r in pick.Value)
                    left[r.Key] -= r.Value;

                string name = ItemKoreanName(pick.Key.Split(',')[3]);
                int idx = made.FindIndex(x => x.Key == name);
                if (idx < 0) made.Add(new KeyValuePair<string, int>(name, 1));
                else made[idx] = new KeyValuePair<string, int>(name, made[idx].Value + 1);
            }

            if (made.Count == 0)
                return target != null
                    ? string.Format("제작 : {0} 재료가 맞지 않음 (@아이템제작 으로 해제)", ItemKoreanName(target))
                    : "제작 : 만들 수 있는 아이템 없음";
            return (target != null ? "제작(고정) : " : "제작 : ")
                + string.Join(", ", made.Select(x => string.Format("{0} {1}개", x.Key, x.Value)));
        }

        /// <summary>
        /// @아이템제작으로 정한 아이템(target, 클래스 이름)이 없으면 모든 제작식이 대상, 있으면 그 아이템의 제작식만 대상이다.
        /// </summary>
        private static bool IsCraftTarget(string tableKey, string target)
        {
            return target == null || tableKey.Split(',')[3] == target;
        }

        /// <summary>
        /// @아이템제작 [이름] 에 쓴 이름으로 제작표의 아이템을 찾는다. 한글 이름이나 영어 클래스 이름 모두 되고,
        /// 띄어쓰기와 대소문자는 가리지 않는다. 찾으면 클래스 이름, 필요 레벨, 재료를 돌려주고 못 찾으면 null.
        /// </summary>
        public static string FindCraftItem(string name, out string koreanName, out int reqLevel, out string materials)
        {
            koreanName = materials = null;
            reqLevel = 0;
            string want = (name ?? "").Replace(" ", "").ToUpperInvariant();
            if (want.Length == 0)
                return null;

            foreach (var table in Settings.BSItemsTable)
            {
                var key = table.Key.Split(',');
                string kor = ItemKoreanName(key[3]);
                if (kor.Replace(" ", "").ToUpperInvariant() != want && key[3].ToUpperInvariant() != want)
                    continue;
                koreanName = kor;
                reqLevel = Convert.ToInt32(key[0]);
                materials = string.Join(", ", table.Value.Select(r => string.Format("{0} {1}개", r.Key, r.Value)));
                return key[3];
            }
            return null;
        }

        // 제작표의 영어 클래스 이름 → 아이템 한글 이름. 처음 한 번만 만들어 보고 기억해 둔다.
        private static readonly Dictionary<string, string> s_ItemNames = new Dictionary<string, string>();
        private static string ItemKoreanName(string className)
        {
            lock (s_ItemNames)
            {
                string name;
                if (s_ItemNames.TryGetValue(className, out name))
                    return name;
                try
                {
                    var type = System.Type.GetType("LKCamelot.script.item." + className);
                    name = ((script.item.Item)Activator.CreateInstance(type)).Name;
                }
                catch
                {
                    name = className;
                }
                s_ItemNames[className] = name;
                return name;
            }
        }

        public override void Dispose()
        {
            if (it == null)
                return;

            foreach (var i in it.Values)
                i.Drop(this.m_Channel, this.m_Loc, this.m_Map);
            it.Clear();


            if (Upgrade != null)
                Upgrade.Drop(this.m_Channel, this.m_Loc, this.m_Map);

            // 제작 도중에 꺼지면 미리 만들어 둔 완성품은 지급하지 않고 없앤다. (주인 없는 아이템으로 남지 않게)
            if (Result != null)
            {
                script.item.Item removed;
                World.NewItems.TryRemove(Result.m_Serial, out removed);
            }

            Upgrade = Result = null;
            Upgrading = UpgradeSuccess = false;
            Enable = string.Empty;
            GiveXP = 0;
            Hits = 0;
            reqLevel = 0;
        }

        /// <summary>
        /// 강화 성공 여부. 확률은 Item.TryUpgrade와 같다(현재 단수 x 10% 확률로 실패).
        /// </summary>
        private static bool RollUpgrade(int stage)
        {
            return Util.Random(0, 100) >= 100 * (stage * 0.1);
        }
    }
}
