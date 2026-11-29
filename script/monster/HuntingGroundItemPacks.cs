using System;

namespace LKCamelot.script.monster
{
    /// <summary>
    /// 사냥터별 드랍 아이템 풀의 별도 카탈로그입니다.
    /// 현재 몬스터 스크립트와 기존 비악세서리 팩 내용을 펼쳐 작성했습니다.
    /// Gold와 AccessorySet 계열은 제외했으며, 몬스터의 드랍 코드에는 아직 연결하지 않았습니다.
    /// </summary>
    public static class HuntingGroundItemPacks
    {
        // 사냥터: 010
        // 몬스터: WarButcher, Butcher, WarBadGirl, HeadCutter
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: WarButcher 0.50%, Butcher 0.50%, WarBadGirl 0.50%, HeadCutter 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level010Pack = new Type[]
        {
            typeof(script.item.BambooHat),
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.Club),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FullDress),
            typeof(script.item.Headgear),
            typeof(script.item.IronSword),
            typeof(script.item.QuiltedArmor),
            typeof(script.item.Rapier),
            typeof(script.item.RoundShield),
            typeof(script.item.Saber),
            typeof(script.item.ShortSpear),
            typeof(script.item.ShortStaff),
            typeof(script.item.ShortSword),
            typeof(script.item.SmallAxe),
            typeof(script.item.SmallShield),
            typeof(script.item.Surplice),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: 020
        // 몬스터: BoneDry, BonePatrol, Viking, SkelEscottor
        // 권장 확률: 평균 1.45% (몹별 누적 확률 0.10~5.10%, DropRate[0]=1 기준)
        // 몹별 기준: BoneDry 0.50%, BonePatrol 0.10%, Viking 0.10%, SkelEscottor 5.09%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level020Pack = new Type[]
        {
            typeof(script.item.통뼈),
            typeof(script.item.BroadAxe),
            typeof(script.item.BroadSword),
            typeof(script.item.Cape),
            typeof(script.item.Cloak),
            typeof(script.item.Cutlass),
            typeof(script.item.Epee),
            typeof(script.item.HardLeather),
            typeof(script.item.Helmet),
            typeof(script.item.HornHelmet),
            typeof(script.item.IronSword),
            typeof(script.item.Mantle),
            typeof(script.item.Mask),
            typeof(script.item.MentalSwordBook),
            typeof(script.item.OneEdgedAxe),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.Simitar),
            typeof(script.item.SmallAxe),
            typeof(script.item.SpikedClub),
            typeof(script.item.SquareShield),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.TriangleShield),
        };

        // 사냥터: 030
        // 몬스터: Viking, SkelFighter, WarBone, SkelEscottor
        // 권장 확률: 평균 3.85% (몹별 누적 확률 0.10~5.10%, DropRate[0]=1 기준)
        // 몹별 기준: Viking 0.10%, SkelFighter 5.09%, WarBone 5.09%, SkelEscottor 5.09%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level030Pack = new Type[]
        {
            typeof(script.item.통뼈),
            typeof(script.item.BroadAxe),
            typeof(script.item.BroadSword),
            typeof(script.item.Cape),
            typeof(script.item.Cloak),
            typeof(script.item.Cutlass),
            typeof(script.item.Epee),
            typeof(script.item.HardLeather),
            typeof(script.item.Helmet),
            typeof(script.item.HornHelmet),
            typeof(script.item.IronSword),
            typeof(script.item.Mantle),
            typeof(script.item.Mask),
            typeof(script.item.MentalSwordBook),
            typeof(script.item.OneEdgedAxe),
            typeof(script.item.Saber),
            typeof(script.item.Simitar),
            typeof(script.item.SmallAxe),
            typeof(script.item.SquareShield),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.TriangleShield),
        };

        // 사냥터: 040
        // 몬스터: SkelEscottor, LargeSkel, GeneralSkel, Stone
        // 권장 확률: 평균 3.92% (몹별 누적 확률 0.20~5.19%, DropRate[0]=1 기준)
        // 몹별 기준: SkelEscottor 5.09%, LargeSkel 5.19%, GeneralSkel 5.19%, Stone 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level040Pack = new Type[]
        {
            typeof(script.item.통뼈),
            typeof(script.item.BroadSword),
            typeof(script.item.Cape),
            typeof(script.item.Cutlass),
            typeof(script.item.FireShotBook),
            typeof(script.item.FireWallBook),
            typeof(script.item.Hack),
            typeof(script.item.HardLeather),
            typeof(script.item.HornHelmet),
            typeof(script.item.IceAxe),
            typeof(script.item.IronSword),
            typeof(script.item.LargeShield),
            typeof(script.item.LeatherArmor),
            typeof(script.item.LightningWallBook),
            typeof(script.item.Robe),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SpikedClub),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.TowerShield),
            typeof(script.item.TriangleShield),
        };

        // 사냥터: 050
        // 몬스터: Stone, GreatStone, WarDummy, Dummy
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: Stone 0.20%, GreatStone 0.20%, WarDummy 0.20%, Dummy 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level050Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BroadAxe),
            typeof(script.item.BroadSword),
            typeof(script.item.ChestGuard),
            typeof(script.item.Claymore),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.EnamelLeather),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FireWallBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.Hack),
            typeof(script.item.HardLeather),
            typeof(script.item.IceAxe),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.LargeShield),
            typeof(script.item.LeatherArmor),
            typeof(script.item.LightningWallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.Robe),
            typeof(script.item.SpikedClub),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TowerShield),
            typeof(script.item.WarStaff),
        };

        // 사냥터: 060
        // 몬스터: WarDummy, Mummy060, StoneGolem060, HardBoild060
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.20~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: WarDummy 0.20%, Mummy060 0.20%, StoneGolem060 0.60%, HardBoild060 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level060Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.BroadAxe),
            typeof(script.item.ChestGuard),
            typeof(script.item.Claymore),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.EnamelLeather),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.HardLeather),
            typeof(script.item.Javelin),
            typeof(script.item.KiteShield),
            typeof(script.item.LargeAxe),
            typeof(script.item.LargeShield),
            typeof(script.item.LeatherArmor),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TowerShield),
            typeof(script.item.Troy),
            typeof(script.item.WarStaff),
            typeof(script.item.WidePlate),
        };

        // 사냥터: 070
        // 몬스터: Mummy060, HardBoild060, Hag
        // 권장 확률: 평균 0.33% (몹별 누적 확률 0.20~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: Mummy060 0.20%, HardBoild060 0.60%, Hag 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level070Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BastardSword),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FreezingBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.SevenStarSword),
            typeof(script.item.ShineHelmet),
            typeof(script.item.StoneCurseBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.WidePlate),
        };

        // 사냥터: 080
        // 몬스터: StoneGolem060, HardBoild060, Hag
        // 권장 확률: 평균 0.47% (몹별 누적 확률 0.20~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: StoneGolem060 0.60%, HardBoild060 0.60%, Hag 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Level080Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BastardSword),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FreezingBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.SevenStarSword),
            typeof(script.item.ShineHelmet),
            typeof(script.item.StoneCurseBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.WidePlate),
        };

        // 사냥터: 가디언
        // 몬스터: Saxon, Minotaur, BoneTrio2, Guardian_Devil
        // 권장 확률: 평균 2.34% (몹별 누적 확률 1.00~5.89%, DropRate[0]=1 기준)
        // 몹별 기준: Saxon 1.49%, Minotaur 1.00%, BoneTrio2 1.00%, Guardian_Devil 5.89%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] GuardianPack = new Type[]
        {
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DaeungDaegum),
            typeof(script.item.DiamondArmor),
            typeof(script.item.DragonSkin),
            typeof(script.item.Excalibur),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.Gladiator),
            typeof(script.item.GoldVest),
            typeof(script.item.GoliathPlate),
            typeof(script.item.GrandeurPride),
            typeof(script.item.HolyDefender),
            typeof(script.item.Kassandra),
            typeof(script.item.LaurelCrown),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.TaegkFan),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 가디언1
        // 몬스터: Guardian_SmokeGiant, Mercenary, Saxon
        // 권장 확률: 평균 1.16% (몹별 누적 확률 1.00~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: Guardian_SmokeGiant 1.00%, Mercenary 1.00%, Saxon 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Guardian1Pack = new Type[]
        {
            typeof(script.item.CurveShockBook),
            typeof(script.item.DaeungDaegum),
            typeof(script.item.DiamondArmor),
            typeof(script.item.Excalibur),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GoldVest),
            typeof(script.item.GoliathPlate),
            typeof(script.item.GrandeurPride),
            typeof(script.item.HolyDefender),
            typeof(script.item.Kassandra),
            typeof(script.item.TaegkFan),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 골램
        // 몬스터: GolemGuard
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] GolemPack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: 광산0
        // 몬스터: Iron, Copper, Lead
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Iron 100.00%, Copper 100.00%, Lead 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine0Pack = new Type[]
        {
            typeof(script.item.Copper),
            typeof(script.item.Iron),
            typeof(script.item.Lead),
        };

        // 사냥터: 광산1
        // 몬스터: Aluminium, Bronze, Silver, Cadmium, Topaz
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Aluminium 100.00%, Bronze 100.00%, Silver 100.00%, Cadmium 100.00%, Topaz 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine1Pack = new Type[]
        {
            typeof(script.item.Aluminium),
            typeof(script.item.Bronze),
            typeof(script.item.Cadmium),
            typeof(script.item.Silver),
            typeof(script.item.Topaz),
        };

        // 사냥터: 광산2
        // 몬스터: Quartz, Tungsten, Ruby, Crystal
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Quartz 100.00%, Tungsten 100.00%, Ruby 100.00%, Crystal 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine2Pack = new Type[]
        {
            typeof(script.item.Crystal),
            typeof(script.item.Quartz),
            typeof(script.item.Ruby),
            typeof(script.item.Tungsten),
        };

        // 사냥터: 광산3
        // 몬스터: MoonStone, Steel, Garnet, Nickel, SunStone
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: MoonStone 100.00%, Steel 100.00%, Garnet 100.00%, Nickel 100.00%, SunStone 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine3Pack = new Type[]
        {
            typeof(script.item.Garnet),
            typeof(script.item.MoonStone),
            typeof(script.item.Nickel),
            typeof(script.item.Steel),
            typeof(script.item.SunStone),
        };

        // 사냥터: 광산4
        // 몬스터: Gold, Zirconium, LeopardJesper, Emerald
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Gold 100.00%, Zirconium 100.00%, LeopardJesper 100.00%, Emerald 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine4Pack = new Type[]
        {
            typeof(script.item.Emerald),
            typeof(script.item.GoldOre),
            typeof(script.item.LeopardJesper),
            typeof(script.item.Zirconium),
        };

        // 사냥터: 광산5
        // 몬스터: Cobalt, BloodStone, TigersEye, Jade, Titanium
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Cobalt 100.00%, BloodStone 100.00%, TigersEye 100.00%, Jade 100.00%, Titanium 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine5Pack = new Type[]
        {
            typeof(script.item.BloodStone),
            typeof(script.item.Cobalt),
            typeof(script.item.Jade),
            typeof(script.item.TigersEye),
            typeof(script.item.Titanium),
        };

        // 사냥터: 광산6
        // 몬스터: 헬리도오, Pearl, DarkStone, Platinum
        // 권장 확률: 평균 70.00% (몹별 누적 확률 70.00~70.00%, DropRate[0]=1 기준)
        // 몹별 기준: 헬리도오 70.00%, Pearl 70.00%, DarkStone 70.00%, Platinum 70.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine6Pack = new Type[]
        {
            typeof(script.item.헬리도오),
            typeof(script.item.DarkStone),
            typeof(script.item.Pearl),
            typeof(script.item.Platinum),
        };

        // 사냥터: 광산7
        // 몬스터: Amber, 짱돌, AquaMarine, Sapphire, Alloy
        // 권장 확률: 평균 50.00% (몹별 누적 확률 50.00~50.00%, DropRate[0]=1 기준)
        // 몹별 기준: Amber 50.00%, 짱돌 50.00%, AquaMarine 50.00%, Sapphire 50.00%, Alloy 50.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine7Pack = new Type[]
        {
            typeof(script.item.짱돌),
            typeof(script.item.Alloy),
            typeof(script.item.Amber),
            typeof(script.item.AquaMarine),
            typeof(script.item.Sapphire),
        };

        // 사냥터: 광산8
        // 몬스터: Amethyst, CatsEye, Coral, BlackPearl
        // 권장 확률: 평균 30.00% (몹별 누적 확률 30.00~30.00%, DropRate[0]=1 기준)
        // 몹별 기준: Amethyst 30.00%, CatsEye 30.00%, Coral 30.00%, BlackPearl 30.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Mine8Pack = new Type[]
        {
            typeof(script.item.Amethyst),
            typeof(script.item.BlackPearl),
            typeof(script.item.CatsEye),
            typeof(script.item.Coral),
        };

        // 사냥터: 동굴1층
        // 몬스터: Donggul_Medusa, Donggul_TwinCobra
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Donggul_Medusa 0.50%, Donggul_TwinCobra 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Cave1Pack = new Type[]
        {
            typeof(script.item.BlackHandBook),
            typeof(script.item.Cadeceus),
            typeof(script.item.DarkPlate),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.ForkedSpear),
            typeof(script.item.GoldPlate),
            typeof(script.item.Javelin),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: 동굴2층
        // 몬스터: Donggul_Deadlymessenger, Donggul_Wildmonk
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Donggul_Deadlymessenger 0.50%, Donggul_Wildmonk 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Cave2Pack = new Type[]
        {
            typeof(script.item.BlackHandBook),
            typeof(script.item.Cadeceus),
            typeof(script.item.DarkPlate),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.ForkedSpear),
            typeof(script.item.GoldPlate),
            typeof(script.item.Javelin),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: 동굴3층
        // 몬스터: Donggul_Medusa, Donggul_TwinCobra, Donggul_Deadlymessenger, Donggul_Wildmonk
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Donggul_Medusa 0.50%, Donggul_TwinCobra 0.50%, Donggul_Deadlymessenger 0.50%, Donggul_Wildmonk 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Cave3Pack = new Type[]
        {
            typeof(script.item.BlackHandBook),
            typeof(script.item.Cadeceus),
            typeof(script.item.DarkPlate),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.ForkedSpear),
            typeof(script.item.GoldPlate),
            typeof(script.item.Javelin),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: 마을명,23
        // 몬스터: Leo
        // 권장 확률: 평균 0.66% (몹별 누적 확률 0.66~0.66%, DropRate[0]=1 기준)
        // 몹별 기준: Leo 0.66%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Village23Pack = new Type[]
        {
            typeof(script.item.Calypso),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.PowerStrong),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 바이킹
        // 몬스터: vViking, vButcher
        // 권장 확률: 평균 0.45% (몹별 누적 확률 0.30~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: vViking 0.60%, vButcher 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] VikingPack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.Javelin),
            typeof(script.item.MentalSwordBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: 스켈1
        // 몬스터: Skeleton
        // 권장 확률: 평균 30.35% (몹별 누적 확률 30.35~30.35%, DropRate[0]=1 기준)
        // 몹별 기준: Skeleton 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Skeleton1Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.DogBone),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
        };

        // 사냥터: 스켈2
        // 몬스터: SkeletonRed, Skeleton
        // 권장 확률: 평균 30.35% (몹별 누적 확률 30.35~30.35%, DropRate[0]=1 기준)
        // 몹별 기준: SkeletonRed 30.35%, Skeleton 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Skeleton2Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.DogBone),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
        };

        // 사냥터: 스켈3
        // 몬스터: Skel_LargeSkel, Skeleton
        // 권장 확률: 평균 19.18% (몹별 누적 확률 8.00~30.35%, DropRate[0]=1 기준)
        // 몹별 기준: Skel_LargeSkel 8.00%, Skeleton 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Skeleton3Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.DogBone),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.OblivionBook),
            typeof(script.item.PickUpBook),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
        };

        // 사냥터: 스콜피온
        // 몬스터: Scorpian, BloodShot
        // 권장 확률: 평균 0.10% (몹별 누적 확률 0.09~0.10%, DropRate[0]=1 기준)
        // 몹별 기준: Scorpian 0.10%, BloodShot 0.09%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ScorpionPack = new Type[]
        {
            typeof(script.item.FireWallBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.LightningWallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: 지구라트1
        // 몬스터: Gargoyle, SKELGIANT, DevilGuard
        // 권장 확률: 평균 1.49% (몹별 누적 확률 1.49~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: Gargoyle 1.49%, SKELGIANT 1.49%, DevilGuard 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Ziggurat1Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 지구라트2
        // 몬스터: Gargoyle, SKELGIANT, DevilGuard
        // 권장 확률: 평균 1.49% (몹별 누적 확률 1.49~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: Gargoyle 1.49%, SKELGIANT 1.49%, DevilGuard 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Ziggurat2Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 지구라트3
        // 몬스터: Bloodwing, Necromancer, LoupGarou, Ninja
        // 권장 확률: 평균 1.49% (몹별 누적 확률 1.49~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: Bloodwing 1.49%, Necromancer 1.49%, LoupGarou 1.49%, Ninja 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Ziggurat3Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 지구라트4
        // 몬스터: Bloodwing, Necromancer, LoupGarou, Ninja
        // 권장 확률: 평균 1.49% (몹별 누적 확률 1.49~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: Bloodwing 1.49%, Necromancer 1.49%, LoupGarou 1.49%, Ninja 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Ziggurat4Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 지구라트5
        // 몬스터: GhostKnight, Devil, BoneTrio1
        // 권장 확률: 평균 1.82% (몹별 누적 확률 1.49~2.48%, DropRate[0]=1 기준)
        // 몹별 기준: GhostKnight 2.48%, Devil 1.49%, BoneTrio1 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Ziggurat5Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: 초보
        // 몬스터: Pigmy, WildDog, Beginn_MadDog
        // 권장 확률: 평균 19.28% (몹별 누적 확률 0.50~40.53%, DropRate[0]=1 기준)
        // 몹별 기준: Pigmy 0.50%, WildDog 40.53%, Beginn_MadDog 16.81%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] NewbiePack = new Type[]
        {
            typeof(script.item.조약돌),
            typeof(script.item.BambooKnife),
            typeof(script.item.Buckler),
            typeof(script.item.DogBone),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.LifeDrug),
            typeof(script.item.Rag),
            typeof(script.item.SmallShield),
            typeof(script.item.ViewBook),
            typeof(script.item.WoodenSword),
        };

        // 사냥터: 초보광산
        // 몬스터: Turquoise, Opal, SuperAlloy, Diamond, GrateSapphire, 마왕철, GoldenDiamond
        // 권장 확률: 평균 12.86% (몹별 누적 확률 10.00~30.00%, DropRate[0]=1 기준)
        // 몹별 기준: Turquoise 10.00%, Opal 10.00%, SuperAlloy 30.00%, Diamond 10.00%, GrateSapphire 10.00%, 마왕철 10.00%, GoldenDiamond 10.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] BeginnerMinePack = new Type[]
        {
            typeof(script.item.마왕철),
            typeof(script.item.Diamond),
            typeof(script.item.GoldenDiamond),
            typeof(script.item.GrateSapphire),
            typeof(script.item.Opal),
            typeof(script.item.SuperAlloy),
            typeof(script.item.Turquoise),
        };

        // 사냥터: Biggun1
        // 몬스터: Rowedy, Biggun
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: Rowedy 0.30%, Biggun 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Biggun1Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DarkPlate),
            typeof(script.item.ExecutionBook),
            typeof(script.item.GoldPlate),
            typeof(script.item.Javelin),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.SidewinderBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Wand),
            typeof(script.item.WarPike),
            typeof(script.item.WarStaff),
        };

        // 사냥터: Biggun2
        // 몬스터: Rowedy, Biggun
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: Rowedy 0.30%, Biggun 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Biggun2Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DarkPlate),
            typeof(script.item.ExecutionBook),
            typeof(script.item.GoldPlate),
            typeof(script.item.Javelin),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.SidewinderBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Wand),
            typeof(script.item.WarPike),
            typeof(script.item.WarStaff),
        };

        // 사냥터: Golem1
        // 몬스터: GolemGuard, vIronGolem
        // 권장 확률: 평균 0.12% (몹별 누적 확률 0.05~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%, vIronGolem 0.05%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Golem1Pack = new Type[]
        {
            typeof(script.item.ArmShield),
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.BarbarianAxe),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.BoneMail),
            typeof(script.item.DarkPlate),
            typeof(script.item.Excalido),
            typeof(script.item.FullPlate),
            typeof(script.item.GoldPlate),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.GrandStaff),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.RecallBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: Golem12
        // 몬스터: Rioter
        // 권장 확률: 평균 0.05% (몹별 누적 확률 0.05~0.05%, DropRate[0]=1 기준)
        // 몹별 기준: Rioter 0.05%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Golem12Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.ExtraScimitar),
            typeof(script.item.FamilyShield),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.RecallBook),
            typeof(script.item.RocketMaul),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.VikingHelmet),
            typeof(script.item.WarriorAngel),
        };

        // 사냥터: Golem2
        // 몬스터: GolemGuard, vIronGolem, SuperIronGolem
        // 권장 확률: 평균 0.10% (몹별 누적 확률 0.05~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%, vIronGolem 0.05%, SuperIronGolem 0.05%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Golem2Pack = new Type[]
        {
            typeof(script.item.ArmShield),
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.BarbarianAxe),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.BoneMail),
            typeof(script.item.DarkPlate),
            typeof(script.item.Excalido),
            typeof(script.item.ExtraScimitar),
            typeof(script.item.FamilyShield),
            typeof(script.item.FullPlate),
            typeof(script.item.GoldPlate),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.GrandStaff),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.RecallBook),
            typeof(script.item.RocketMaul),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.VikingHelmet),
            typeof(script.item.WarriorAngel),
            typeof(script.item.WidePlate),
        };

        // 사냥터: Golem3
        // 몬스터: DevilKid, vIronGolem, SuperIronGolem
        // 권장 확률: 평균 0.05% (몹별 누적 확률 0.05~0.05%, DropRate[0]=1 기준)
        // 몹별 기준: DevilKid 0.05%, vIronGolem 0.05%, SuperIronGolem 0.05%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Golem3Pack = new Type[]
        {
            typeof(script.item.ArmShield),
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.BarbarianAxe),
            typeof(script.item.BlackHandBook),
            typeof(script.item.BoneMail),
            typeof(script.item.DarkPlate),
            typeof(script.item.Excalido),
            typeof(script.item.ExtraScimitar),
            typeof(script.item.FamilyShield),
            typeof(script.item.GoldPlate),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.GrandStaff),
            typeof(script.item.GreatLance),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.RecallBook),
            typeof(script.item.RocketMaul),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.VikingHelmet),
            typeof(script.item.WarriorAngel),
        };

        // 사냥터: Great
        // 몬스터: Phantom, Temptress, Solo, FireDragon, Violator, PrincessShea, QueenSpriss, Centeur
        // 권장 확률: 평균 2.08% (몹별 누적 확률 1.00~8.65%, DropRate[0]=1 기준)
        // 몹별 기준: Phantom 1.00%, Temptress 1.00%, Solo 1.00%, FireDragon 8.65%, Violator 1.00%, PrincessShea 1.49%, QueenSpriss 1.00%, Centeur 1.49%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] GreatPack = new Type[]
        {
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DaeungDaegum),
            typeof(script.item.DiamondArmor),
            typeof(script.item.DragonSkin),
            typeof(script.item.Excalibur),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.Gladiator),
            typeof(script.item.GoldVest),
            typeof(script.item.GoliathPlate),
            typeof(script.item.GrandeurPride),
            typeof(script.item.Haemosu),
            typeof(script.item.HolyDefender),
            typeof(script.item.Kassandra),
            typeof(script.item.KnightBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.PigBasket),
            typeof(script.item.ShamanBook),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.SwordmanBook),
            typeof(script.item.TaegkFan),
            typeof(script.item.UnicornProtectoria),
            typeof(script.item.WindySpiritBook),
            typeof(script.item.WizardBook),
        };

        // 사냥터: ItemButcher1
        // 몬스터: iButcher
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iButcher 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemButcher1Pack = new Type[]
        {
            typeof(script.item.ExecutionBook),
            typeof(script.item.FireBallBook),
            typeof(script.item.Headgear),
            typeof(script.item.HealBook),
            typeof(script.item.MagicArmorBook),
            typeof(script.item.SquareShield),
            typeof(script.item.Surplice),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ZigZagBook),
        };

        // 사냥터: ItemButcher2
        // 몬스터: iButcherRed
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iButcherRed 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemButcher2Pack = new Type[]
        {
            typeof(script.item.ExecutionBook),
            typeof(script.item.FireBallBook),
            typeof(script.item.Headgear),
            typeof(script.item.HealBook),
            typeof(script.item.MagicArmorBook),
            typeof(script.item.SquareShield),
            typeof(script.item.Surplice),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ZigZagBook),
        };

        // 사냥터: ItemButcher3
        // 몬스터: ItemButcher, iButcherBlue, iButcherGreen
        // 권장 확률: 평균 33.60% (몹별 누적 확률 0.40~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemButcher 100.00%, iButcherBlue 0.40%, iButcherGreen 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemButcher3Pack = new Type[]
        {
            typeof(script.item.BroadAxe),
            typeof(script.item.BroadSword),
            typeof(script.item.CoatingShield),
            typeof(script.item.EnamelLeather),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FireBallBook),
            typeof(script.item.GuardianSwordBook),
            typeof(script.item.HardLeather),
            typeof(script.item.Headgear),
            typeof(script.item.HealBook),
            typeof(script.item.LeatherArmor),
            typeof(script.item.MagicArmorBook),
            typeof(script.item.SquareShield),
            typeof(script.item.Surplice),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.TowerShield),
            typeof(script.item.ZigZagBook),
        };

        // 사냥터: ItemDummy1
        // 몬스터: iDummy
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: iDummy 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemDummy1Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: ItemDummy2
        // 몬스터: iDummyRed
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: iDummyRed 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemDummy2Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: ItemDummy3
        // 몬스터: iDummyGreen
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: iDummyGreen 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemDummy3Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: ItemDummy4
        // 몬스터: iDummyBlue
        // 권장 확률: 평균 0.30% (몹별 누적 확률 0.30~0.30%, DropRate[0]=1 기준)
        // 몹별 기준: iDummyBlue 0.30%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemDummy4Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.WarStaff),
        };

        // 사냥터: ItemDummy5
        // 몬스터: iWarDummy, ItemDummy
        // 권장 확률: 평균 50.20% (몹별 누적 확률 0.40~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: iWarDummy 0.40%, ItemDummy 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemDummy5Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.BattleAxe),
            typeof(script.item.BreastPlate),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FamilyShield),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FreezingBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.Javelin),
            typeof(script.item.LargeAxe),
            typeof(script.item.SamuraiSword),
            typeof(script.item.ScaleMail),
            typeof(script.item.StoneCurseBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
            typeof(script.item.WarHammer),
            typeof(script.item.WarStaff),
        };

        // 사냥터: ItemGolem1
        // 몬스터: GolemGuard
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemGolem1Pack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemGolem2
        // 몬스터: GolemGuard
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemGolem2Pack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemGolem3
        // 몬스터: GolemGuard
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemGolem3Pack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemGolem4
        // 몬스터: GolemGuard
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemGolem4Pack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemGolem5
        // 몬스터: GolemGuard, ItemGolem
        // 권장 확률: 평균 50.10% (몹별 누적 확률 0.20~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: GolemGuard 0.20%, ItemGolem 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemGolem5Pack = new Type[]
        {
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemHardboil1
        // 몬스터: iHardBoil
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iHardBoil 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemHardboil1Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemHardboil2
        // 몬스터: iHardBoilRed
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iHardBoilRed 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemHardboil2Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemHardboil3
        // 몬스터: iHardBoilGreen
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iHardBoilGreen 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemHardboil3Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemHardboil4
        // 몬스터: iHardBoilBlue
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iHardBoilBlue 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemHardboil4Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemHardboil5
        // 몬스터: iHardBoilBlue, ItemHardBoil
        // 권장 확률: 평균 50.30% (몹별 누적 확률 0.60~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: iHardBoilBlue 0.60%, ItemHardBoil 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemHardboil5Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BastardSword),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FullPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandShield),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Halberd),
            typeof(script.item.KiteShield),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.PigBasket),
            typeof(script.item.RainbowArmorBook),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.SevenStarSword),
            typeof(script.item.ShineHelmet),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.Troy),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemMummy1
        // 몬스터: iMummy
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iMummy 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemMummy1Pack = new Type[]
        {
            typeof(script.item.BattleArmor),
            typeof(script.item.Crook),
            typeof(script.item.LargeAxe),
            typeof(script.item.Skewer),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: ItemMummy2
        // 몬스터: iMummyRed
        // 권장 확률: 평균 0.60% (몹별 누적 확률 0.60~0.60%, DropRate[0]=1 기준)
        // 몹별 기준: iMummyRed 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemMummy2Pack = new Type[]
        {
            typeof(script.item.BattleArmor),
            typeof(script.item.Crook),
            typeof(script.item.LargeAxe),
            typeof(script.item.Skewer),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: ItemMummy3
        // 몬스터: ItemMummy, iMummyGreen, iMummyBlue
        // 권장 확률: 평균 33.73% (몹별 누적 확률 0.60~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemMummy 100.00%, iMummyGreen 0.60%, iMummyBlue 0.60%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemMummy3Pack = new Type[]
        {
            typeof(script.item.BattleArmor),
            typeof(script.item.Claymore),
            typeof(script.item.Crook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.PlusHealBook),
            typeof(script.item.Skewer),
            typeof(script.item.TeagueShieldBook),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: ItemPigmy1
        // 몬스터: Pigmy
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Pigmy 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemPigmy1Pack = new Type[]
        {
            typeof(script.item.Buckler),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.LifeDrug),
            typeof(script.item.Rag),
            typeof(script.item.ViewBook),
        };

        // 사냥터: ItemPigmy2
        // 몬스터: PigmyRed
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: PigmyRed 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemPigmy2Pack = new Type[]
        {
            typeof(script.item.BambooKnife),
            typeof(script.item.Buckler),
            typeof(script.item.Club),
            typeof(script.item.Dagger),
            typeof(script.item.FireBallBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.Rag),
            typeof(script.item.Saw),
            typeof(script.item.ShortSword),
        };

        // 사냥터: ItemPigmy3
        // 몬스터: ItemPigmy, PigmyBlue, PigmyGreen
        // 권장 확률: 평균 33.67% (몹별 누적 확률 0.50~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemPigmy 100.00%, PigmyBlue 0.50%, PigmyGreen 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemPigmy3Pack = new Type[]
        {
            typeof(script.item.BambooKnife),
            typeof(script.item.Buckler),
            typeof(script.item.Cape),
            typeof(script.item.Club),
            typeof(script.item.ComeBackBook),
            typeof(script.item.Dagger),
            typeof(script.item.Epee),
            typeof(script.item.FireBallBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.Mantle),
            typeof(script.item.Mask),
            typeof(script.item.OneEdgedAxe),
            typeof(script.item.Rag),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.Saw),
            typeof(script.item.ShortSword),
            typeof(script.item.SmallAxe),
            typeof(script.item.SpikedClub),
            typeof(script.item.SquareShield),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.TraceBook),
        };

        // 사냥터: ItemSkel1
        // 몬스터: Skeleton
        // 권장 확률: 평균 30.35% (몹별 누적 확률 30.35~30.35%, DropRate[0]=1 기준)
        // 몹별 기준: Skeleton 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemSkel1Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.DogBone),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rapier),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
        };

        // 사냥터: ItemSkel2
        // 몬스터: BoneDryRed, BoneDryGreen
        // 권장 확률: 평균 30.35% (몹별 누적 확률 30.35~30.35%, DropRate[0]=1 기준)
        // 몹별 기준: BoneDryRed 30.35%, BoneDryGreen 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemSkel2Pack = new Type[]
        {
            typeof(script.item.Cape),
            typeof(script.item.Crown),
            typeof(script.item.DogBone),
            typeof(script.item.Epee),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.Hanger),
            typeof(script.item.Helmet),
            typeof(script.item.IronSword),
            typeof(script.item.LargeShield),
            typeof(script.item.LongSword),
            typeof(script.item.OblivionBook),
            typeof(script.item.Robe),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: ItemSkel3
        // 몬스터: ItemSkel, BoneDryBlue
        // 권장 확률: 평균 65.18% (몹별 누적 확률 30.35~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemSkel 100.00%, BoneDryBlue 30.35%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemSkel3Pack = new Type[]
        {
            typeof(script.item.Cape),
            typeof(script.item.ComeBackBook),
            typeof(script.item.Crown),
            typeof(script.item.DogBone),
            typeof(script.item.Epee),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.Hanger),
            typeof(script.item.Helmet),
            typeof(script.item.IronSword),
            typeof(script.item.LargeShield),
            typeof(script.item.LongSword),
            typeof(script.item.Mantle),
            typeof(script.item.Mask),
            typeof(script.item.OblivionBook),
            typeof(script.item.OneEdgedAxe),
            typeof(script.item.PickUpBook),
            typeof(script.item.Rapier),
            typeof(script.item.Robe),
            typeof(script.item.Saber),
            typeof(script.item.SmallAxe),
            typeof(script.item.SpikedClub),
            typeof(script.item.SquareShield),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
            typeof(script.item.TraceBook),
        };

        // 사냥터: ItemStone1
        // 몬스터: iStone
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iStone 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemStone1Pack = new Type[]
        {
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FireWallBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.HailStormBook),
            typeof(script.item.Harpoon),
            typeof(script.item.LargeShield),
            typeof(script.item.LightningWallBook),
            typeof(script.item.LongStaff),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ToughLeather),
        };

        // 사냥터: ItemStone2
        // 몬스터: iStoneRed
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iStoneRed 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemStone2Pack = new Type[]
        {
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FireWallBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.HailStormBook),
            typeof(script.item.Harpoon),
            typeof(script.item.LargeShield),
            typeof(script.item.LightningWallBook),
            typeof(script.item.LongStaff),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ToughLeather),
        };

        // 사냥터: ItemStone3
        // 몬스터: iStoneGreen, iStoneBlue
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iStoneGreen 0.40%, iStoneBlue 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemStone3Pack = new Type[]
        {
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FireWallBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.HailStormBook),
            typeof(script.item.Harpoon),
            typeof(script.item.LargeShield),
            typeof(script.item.LightningWallBook),
            typeof(script.item.LongStaff),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ToughLeather),
        };

        // 사냥터: ItemStone4
        // 몬스터: ItemStone
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemStone 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemStone4Pack = new Type[]
        {
            typeof(script.item.ArmShield),
            typeof(script.item.BoneMail),
            typeof(script.item.BroadAxe),
            typeof(script.item.ChainMail),
            typeof(script.item.FreezingBook),
            typeof(script.item.Gladius),
            typeof(script.item.LargeHack),
            typeof(script.item.Maul),
            typeof(script.item.RingMail),
            typeof(script.item.StoneCurseBook),
            typeof(script.item.Tuck),
        };

        // 사냥터: ItemWarDummy1
        // 몬스터: iWarDummy
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iWarDummy 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemWarDummy1Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
        };

        // 사냥터: ItemWarDummy2
        // 몬스터: iWarDummyRed
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iWarDummyRed 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemWarDummy2Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
        };

        // 사냥터: ItemWarDummy3
        // 몬스터: iWarDummyGreen
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iWarDummyGreen 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemWarDummy3Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
        };

        // 사냥터: ItemWarDummy4
        // 몬스터: iWarDummyBlue
        // 권장 확률: 평균 0.40% (몹별 누적 확률 0.40~0.40%, DropRate[0]=1 기준)
        // 몹별 기준: iWarDummyBlue 0.40%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemWarDummy4Pack = new Type[]
        {
            typeof(script.item.AssassinBook),
            typeof(script.item.BattleArmor),
            typeof(script.item.Cain),
            typeof(script.item.Claymore),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DragonOfFireBook),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderStormBook),
            typeof(script.item.TripleBook),
            typeof(script.item.TwisterBook),
        };

        // 사냥터: ItemWarDummy5
        // 몬스터: ItemWarDummy
        // 권장 확률: 평균 100.00% (몹별 누적 확률 100.00~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemWarDummy 100.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemWarDummy5Pack = new Type[]
        {
            typeof(script.item.BastardSword),
            typeof(script.item.BigBangBook),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.FullPlate),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Javelin),
            typeof(script.item.MailPlate),
            typeof(script.item.RainbowArmorBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.SevenStarSword),
            typeof(script.item.WarStaff),
            typeof(script.item.WidePlate),
        };

        // 사냥터: ItemZomby1
        // 몬스터: Zombie
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: Zombie 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemZomby1Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.Fleuret),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rag),
            typeof(script.item.RoundShield),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
            typeof(script.item.Suit),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: ItemZomby2
        // 몬스터: ZombieRed
        // 권장 확률: 평균 0.20% (몹별 누적 확률 0.20~0.20%, DropRate[0]=1 기준)
        // 몹별 기준: ZombieRed 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemZomby2Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.Fleuret),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rag),
            typeof(script.item.RoundShield),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
            typeof(script.item.Suit),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: ItemZomby3
        // 몬스터: ItemZombie, ZombieGreen, ZombieBlue
        // 권장 확률: 평균 33.47% (몹별 누적 확률 0.20~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: ItemZombie 100.00%, ZombieGreen 0.20%, ZombieBlue 0.20%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] ItemZomby3Pack = new Type[]
        {
            typeof(script.item.Cap),
            typeof(script.item.Cape),
            typeof(script.item.Cloak),
            typeof(script.item.ComeBackBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.Fleuret),
            typeof(script.item.Hanger),
            typeof(script.item.Mantle),
            typeof(script.item.MorningStar),
            typeof(script.item.OblivionBook),
            typeof(script.item.Rag),
            typeof(script.item.RoundShield),
            typeof(script.item.Saber),
            typeof(script.item.Simitar),
            typeof(script.item.SmallShield),
            typeof(script.item.SpikedClub),
            typeof(script.item.Suit),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: Miro1
        // 몬스터: Cyclops, OneEye
        // 권장 확률: 평균 0.09% (몹별 누적 확률 0.09~0.09%, DropRate[0]=1 기준)
        // 몹별 기준: Cyclops 0.09%, OneEye 0.09%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Miro1Pack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.DiamondArmor),
            typeof(script.item.DiamondStick),
            typeof(script.item.FreezingBook),
            typeof(script.item.GeneralSword),
            typeof(script.item.Gladiator),
            typeof(script.item.GoliathPlate),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.GrandShield),
            typeof(script.item.LaurelCrown),
            typeof(script.item.PigBasket),
            typeof(script.item.PowerStrong),
            typeof(script.item.RocketMaul),
            typeof(script.item.StoneCurseBook),
            typeof(script.item.StormShield),
            typeof(script.item.TitanMace),
            typeof(script.item.VikingHelmet),
            typeof(script.item.WarriorAngel),
        };

        // 사냥터: Qweak1
        // 몬스터: Qweak_Hag
        // 권장 확률: 평균 1.21% (몹별 누적 확률 1.21~1.21%, DropRate[0]=1 기준)
        // 몹별 기준: Qweak_Hag 1.21%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Qweak1Pack = new Type[]
        {
            typeof(script.item.BattleArmor),
            typeof(script.item.Claymore),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.LargeAxe),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: Start
        // 몬스터: Venture_MadDog
        // 권장 확률: 평균 0.09% (몹별 누적 확률 0.09~0.09%, DropRate[0]=1 기준)
        // 몹별 기준: Venture_MadDog 0.09%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] StartPack = new Type[]
        {
            typeof(script.item.FireWallBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlameWaveBook),
            typeof(script.item.LightningWallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.TeleportBook),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.ThunderStrokeBook),
        };

        // 사냥터: TreasureLand
        // 몬스터: HoundsOfDoom, BoneTrio1, BoneTrio2, BoneTrio3, BioRubber, Leo, SmokeGiant, Spot
        // 권장 확률: 평균 0.85% (몹별 누적 확률 0.36~1.49%, DropRate[0]=1 기준)
        // 몹별 기준: HoundsOfDoom 0.36%, BoneTrio1 1.49%, BoneTrio2 1.00%, BoneTrio3 0.96%, BioRubber 0.96%, Leo 0.66%, SmokeGiant 0.45%, Spot 0.96%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] TreasureLandPack = new Type[]
        {
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.Calypso),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DiamondStick),
            typeof(script.item.DragonBlade),
            typeof(script.item.DragonSkin),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.GagoilPlate),
            typeof(script.item.GiantHammer),
            typeof(script.item.Gladiator),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.HolyDefender),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LionHeart),
            typeof(script.item.PigBasket),
            typeof(script.item.PowerStrong),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.Tomahawk),
            typeof(script.item.WindySpiritBook),
        };

        // 사냥터: Weakly1
        // 몬스터: Pigmy
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Pigmy 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Weakly1Pack = new Type[]
        {
            typeof(script.item.Buckler),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.LifeDrug),
            typeof(script.item.Rag),
            typeof(script.item.ViewBook),
        };

        // 사냥터: Weakly2
        // 몬스터: Pigmy, PigmyRed
        // 권장 확률: 평균 0.50% (몹별 누적 확률 0.50~0.50%, DropRate[0]=1 기준)
        // 몹별 기준: Pigmy 0.50%, PigmyRed 0.50%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Weakly2Pack = new Type[]
        {
            typeof(script.item.BambooKnife),
            typeof(script.item.Buckler),
            typeof(script.item.Club),
            typeof(script.item.Dagger),
            typeof(script.item.FireBallBook),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Hatchet),
            typeof(script.item.Hood),
            typeof(script.item.LifeDrug),
            typeof(script.item.Rag),
            typeof(script.item.Saw),
            typeof(script.item.ShortSword),
            typeof(script.item.ViewBook),
        };

        // 사냥터: Weakly3
        // 몬스터: PigmyKing
        // 권장 확률: 평균 20.00% (몹별 누적 확률 20.00~20.00%, DropRate[0]=1 기준)
        // 몹별 기준: PigmyKing 20.00%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] Weakly3Pack = new Type[]
        {
            typeof(script.item.Epee),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.Fleuret),
            typeof(script.item.Headgear),
            typeof(script.item.Mace),
            typeof(script.item.ThunderCrossBook),
        };

        // 사냥터: 기타/스폰맵 미확인
        // 몬스터: Beginn_Pigmy, NeoGreatStone, NeoDummy, NeoWarDummy, SD, NeoViking, SevenEvent, NeoSkelEscottor, vGolemGuard, HiddenEvent
        // 권장 확률: 평균 33.18% (몹별 누적 확률 0.05~100.00%, DropRate[0]=1 기준)
        // 몹별 기준: Beginn_Pigmy 100.00%, NeoGreatStone 17.28%, NeoDummy 17.29%, NeoWarDummy 14.04%, SD 3.17%, NeoViking 22.62%, SevenEvent 56.95%, NeoSkelEscottor 36.98%, vGolemGuard 0.05%, HiddenEvent 63.41%
        // 계산: 해당 몹의 비악세서리/비골드 LootPackEntry 중 하나 이상 성공할 확률
        public static Type[] UnmappedPack = new Type[]
        {
            typeof(script.item.ArmShield),
            typeof(script.item.AssassinBook),
            typeof(script.item.AssassinSpecialBook),
            typeof(script.item.BarbarianAxe),
            typeof(script.item.BastardSword),
            typeof(script.item.BattleAxe),
            typeof(script.item.BigBangBook),
            typeof(script.item.BlackHandBook),
            typeof(script.item.BoneMail),
            typeof(script.item.BreastPlate),
            typeof(script.item.BroadAxe),
            typeof(script.item.BroadSword),
            typeof(script.item.Buckler),
            typeof(script.item.Cain),
            typeof(script.item.Cloak),
            typeof(script.item.CoatingShield),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.CurveShockBook),
            typeof(script.item.DaeungDaegum),
            typeof(script.item.DarkPlate),
            typeof(script.item.DeadlyBoomBook),
            typeof(script.item.DemonDeathBook),
            typeof(script.item.DexStatPotion),
            typeof(script.item.DiamondArmor),
            typeof(script.item.DogBone),
            typeof(script.item.DragonSkin),
            typeof(script.item.EnamelLeather),
            typeof(script.item.Epee),
            typeof(script.item.Excalibur),
            typeof(script.item.Excalido),
            typeof(script.item.ExecutionBook),
            typeof(script.item.FieldCap),
            typeof(script.item.FireHawkBook),
            typeof(script.item.FireShotBook),
            typeof(script.item.Flail),
            typeof(script.item.FlameRoundBook),
            typeof(script.item.FlyingSwordBook),
            typeof(script.item.FrameStrikeBook),
            typeof(script.item.FullHelmet),
            typeof(script.item.FullPlate),
            typeof(script.item.GagoilPlate),
            typeof(script.item.Gladiator),
            typeof(script.item.GoldPlate),
            typeof(script.item.GoldVest),
            typeof(script.item.GoliathPlate),
            typeof(script.item.GrandBigBangBook),
            typeof(script.item.GrandShield),
            typeof(script.item.GrandStaff),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.GrandeurPride),
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatLance),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.Haemosu),
            typeof(script.item.HardLeather),
            typeof(script.item.HolyDefender),
            typeof(script.item.IceAxe),
            typeof(script.item.Javelin),
            typeof(script.item.Kassandra),
            typeof(script.item.KiteShield),
            typeof(script.item.KnightBook),
            typeof(script.item.LaurelCrown),
            typeof(script.item.LeatherArmor),
            typeof(script.item.LifeDrug),
            typeof(script.item.LongSpear),
            typeof(script.item.Mace),
            typeof(script.item.MagicDrug),
            typeof(script.item.MagmaHandBook),
            typeof(script.item.MailPlate),
            typeof(script.item.Mantle),
            typeof(script.item.Mask),
            typeof(script.item.MenStatPotion),
            typeof(script.item.PigBasket),
            typeof(script.item.Protectoria),
            typeof(script.item.PythonScale),
            typeof(script.item.RainbowArmorBook),
            typeof(script.item.RecallBook),
            typeof(script.item.RevelationBook),
            typeof(script.item.Saber),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.Saw),
            typeof(script.item.SevenStarSword),
            typeof(script.item.ShamanBook),
            typeof(script.item.Simitar),
            typeof(script.item.SkellGuard),
            typeof(script.item.StormShield),
            typeof(script.item.StrStatPotion),
            typeof(script.item.SwordmanBook),
            typeof(script.item.TaegkFan),
            typeof(script.item.ToughLeather),
            typeof(script.item.TowerShield),
            typeof(script.item.TriangleShield),
            typeof(script.item.UltraBigBangBook),
            typeof(script.item.UnicornProtectoria),
            typeof(script.item.ViewBook),
            typeof(script.item.VitStatPotion),
            typeof(script.item.WarStaff),
            typeof(script.item.WidePlate),
            typeof(script.item.WindySpiritBook),
            typeof(script.item.WizardBook),
            typeof(script.item.조약돌),
        };
    }
}

