using System;
using System.Collections.Generic;

namespace LKCamelot.script
{
    /// <summary>
    /// 누적 턴 보상 정책. 지급 품목을 바꾸려면 이 파일의 Rewards만 고치면 된다.
    ///
    /// - 누적 턴은 Player.TotalBounsStat(힘·지력·숙련·생명 턴 + 미분배 턴)이다.
    /// - 아론에게 경험치로 턴을 올려 누적 턴이 정확히 아래 수가 되는 순간 한 번 지급한다.
    /// - 턴 초기화 후 재분배는 누적 턴을 바꾸지 않으므로 같은 보상을 다시 받을 수 없다.
    /// - 이미 해당 턴을 넘긴 캐릭터에게 소급 지급하지 않는다.
    /// - 한 줄에 여러 품목을 적으면 모두 지급한다. 받을 소지품 칸이 모자라면 아론이 그 턴을 올려주지 않는다.
    /// </summary>
    public static class TurnRewardPolicy
    {
        public static readonly SortedDictionary<int, Type[]> Rewards = new SortedDictionary<int, Type[]>
        {
            //  누적 턴     지급 품목
            { 1000,   new Type[] { typeof(item.VeteranRing), typeof(item.VeteranAmulet) } },    // S-악세 숙련 세트 (S-RING/S-AMULET OF VETERAN)
            { 3000,   new Type[] { typeof(item.ExpertRing), typeof(item.ExpertAmulet) } },      // H-악세 숙련 세트 (H-RING/H-AMULET OF EXPERT)
            { 5000,   new Type[] { typeof(item.SpecialistRing), typeof(item.SpecialistAmulet) } },  // H 다음 단계 숙련 세트 (RING/AMULET OF SPECIALIST, 150레벨)
            { 7000,   new Type[] { typeof(item.MaestroRing), typeof(item.MaestroAmulet) } },        // 그다음 단계 숙련 세트 (RING/AMULET OF MAESTRO, 160레벨)
            { 10000,  new Type[] { typeof(item.UGloryAmulet) } },                               // U아뮬렛
            { 30000,  new Type[] { typeof(item.UGloryRing) } },                                 // U링
            { 50000,  new Type[] { typeof(item.BSRing) } },                                     // BS링
            { 70000,  new Type[] { typeof(item.BSAmulet) } },                                   // BS아뮬렛
            { 100000, new Type[] { typeof(item.AmityPlate) } },                                 // 아미티플레이트
        };

        /// <summary>누적 턴이 turn이 될 때 지급할 품목. 보상이 없는 턴이면 null.</summary>
        public static Type[] GetReward(int turn)
        {
            Type[] reward;
            return Rewards.TryGetValue(turn, out reward) ? reward : null;
        }
    }
}
