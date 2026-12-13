using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.script.monster;
namespace LKCamelot.script
{
    
    public static class Packs
    {
        public static Type[] AccessorySet1 = new Type[]{
            typeof(script.item.StrengthAmulet),
            typeof(script.item.StrengthRing),
            typeof(script.item.MentalityAmulet),
            typeof(script.item.MentalityRing),
            typeof(script.item.DexterityAmulet),
            typeof(script.item.DexterityRing),
            typeof(script.item.VitalityAmulet),
            typeof(script.item.VitalityRing)
        };		
		
        public static Type[] AccessorySet6 = new Type[]{
            typeof(script.item.HealthRing),
            typeof(script.item.HealthAmulet),
            typeof(script.item.MagicRing),
            typeof(script.item.MagicAmulet),
            typeof(script.item.SkillRing),
            typeof(script.item.SkillAmulet),
            typeof(script.item.LifeRing),
            typeof(script.item.LifeAmulet)
        };

        public static Type[] AccessorySet21 = new Type[]{
            typeof(script.item.ForceRing),
            typeof(script.item.ForceAmulet),
            typeof(script.item.SoulRing),
            typeof(script.item.SoulAmulet),
            typeof(script.item.AccuracyRing),
            typeof(script.item.AccuracyAmulet),
            typeof(script.item.StaminaRing),
            typeof(script.item.StaminaAmulet)
        };

        public static Type[] AccessorySet26 = new Type[]{
            typeof(script.item.VictoryRing),
            typeof(script.item.VictoryAmulet),
            typeof(script.item.BlackartRing),
            typeof(script.item.BlackartAmulet),
            typeof(script.item.ConcentrationRing),
            typeof(script.item.ConcentrationAmulet),
            typeof(script.item.VigorRing),
            typeof(script.item.VigorAmulet)
        };

        public static Type[] AccessorySet31 = new Type[]{
            typeof(script.item.MightRing),
            typeof(script.item.MightAmulet),
            typeof(script.item.SpriteRing),
            typeof(script.item.SpriteAmulet),
            typeof(script.item.PerfectionRing),
            typeof(script.item.PerfectionAmulet),
            typeof(script.item.AbundanceRing),
            typeof(script.item.AbundanceAmulet)
        };

        public static Type[] StatPotions = new Type[]{
            typeof(script.item.StrStatPotion),
            typeof(script.item.MenStatPotion),
            typeof(script.item.DexStatPotion),
            typeof(script.item.VitStatPotion),
        };		
		
        // 15.01.29
        // GM티리엘
        public static Type[] AccessorySet36 = new Type[]{
            typeof(script.item.BarbarrianRing),
            typeof(script.item.BarbarrianAmulet),
            typeof(script.item.MagicianRing),
            typeof(script.item.MagicianAmulet),
            typeof(script.item.CraftsmanRing),
            typeof(script.item.CraftsmanAmulet),
            typeof(script.item.YoungsterRing),
            typeof(script.item.YoungsterAmulet)
        };

        // 15.01.30
        // GM티리엘
        public static Type[] AccessorySet41 = new Type[]{
            typeof(script.item.FighterRing),
            typeof(script.item.FighterAmulet),
            typeof(script.item.SorcererRing),
            typeof(script.item.SorcererAmulet),
            typeof(script.item.VeteranRing),
            typeof(script.item.VeteranAmulet),
            typeof(script.item.SeniroRing),
            typeof(script.item.SeniroAmulet)
        };

        // 15.01.30
        // GM티리엘
        public static Type[] AccessorySet46 = new Type[]{
            typeof(script.item.WarriorRing),
            typeof(script.item.WarriorAmulet),
            typeof(script.item.ExorcistRing),
            typeof(script.item.ExorcistAmulet),
            typeof(script.item.ExpertRing),
            typeof(script.item.ExpertAmulet),
            typeof(script.item.ToughguyRing),
            typeof(script.item.ToughguyAmulet)
        };

        public static Type[] AccessorySet51 = new Type[]{
            typeof(script.item.BraveAmulet1),
			typeof(script.item.BraveRing1),
			typeof(script.item.WitchAmulet),
			typeof(script.item.WitchRing),
			typeof(script.item.RecluseAmulet),
			typeof(script.item.RecluseRing),
			typeof(script.item.SpecialistAmulet),
			typeof(script.item.SpecialistRing),			
        };		

        public static Type[] AccessorySet56 = new Type[]{
            typeof(script.item.ChampionAmulet),
			typeof(script.item.ChampionRing),
			typeof(script.item.WizardAmulet),
			typeof(script.item.WizardRing),
			typeof(script.item.LeaderAmulet),
			typeof(script.item.LeaderRing),
			typeof(script.item.MaestroAmulet),
			typeof(script.item.MaestroRing),			
        };		

        public static Type[] AccessorySet61 = new Type[]{
            typeof(script.item.SwordmanAmulet),
			typeof(script.item.SwordmanRing),
			typeof(script.item.NecromancerAmulet),
			typeof(script.item.NecromancerRing),
			typeof(script.item.GuruAmulet),
			typeof(script.item.GuruRing),
			typeof(script.item.professionalAmulet),
			typeof(script.item.professionalRing),			
        };	

        public static Type[] AccessorySet66 = new Type[]{
            typeof(script.item.KnightAmulet),
			typeof(script.item.KnightRing),
			typeof(script.item.ShamanAmulet),
			typeof(script.item.ShamanRing),
			typeof(script.item.TaoistAmulet),
			typeof(script.item.TaoistRing),
			typeof(script.item.MasterAmulet),
			typeof(script.item.MasterRing),			
        };	

        public static Type[] AccessorySet71 = new Type[]{
            typeof(script.item.ValorAmulet),
			typeof(script.item.ValorRing),
			typeof(script.item.ProphetAmulet),
			typeof(script.item.ProphetRing),
			typeof(script.item.HighlanderAmulet),
			typeof(script.item.HighlanderRing),
			typeof(script.item.AceAmulet),
			typeof(script.item.AceRing),			
        };	
		
        // 15.02.07
        // GM티리엘
        public static Type[] NewVVArmorPack = new Type[]{
            typeof(script.item.SkellGuard),
            typeof(script.item.GagoilPlate),
            typeof(script.item.CrocodileArmor),
            typeof(script.item.DragonSkin),
            typeof(script.item.Gladiator),
            typeof(script.item.PigBasket),
            typeof(script.item.LaurelCrown),
            typeof(script.item.StormShield),
        };



        public static Type[] CSWSFS = new Type[]{
            typeof(script.item.CurveShockBook),
            typeof(script.item.WindySpiritBook),
            typeof(script.item.FrameStrikeBook)
        };

        public static Type[] VVArmorPack = new Type[]{
            typeof(script.item.DiamondArmor),
            typeof(script.item.GoliathPlate),
            typeof(script.item.HolyDefender),
            typeof(script.item.GrandeurPride)
        };

        public static Type[] GreatArmorPack = new Type[]{
            typeof(script.item.GoliathPlate),
            typeof(script.item.DiamondArmor),
            typeof(script.item.GrandeurPride),
            typeof(script.item.HolyDefender),
            typeof(script.item.GoldVest)
        };

        public static Type[] GreatWeaponPack = new Type[]{
            typeof(script.item.Excalibur),
            typeof(script.item.DaeungDaegum),
            typeof(script.item.Kassandra),
            typeof(script.item.TaegkFan),
        };

        public static Type[] WeaponPack110 = new Type[]{
            typeof(script.item.GreatAxe),
            typeof(script.item.GreatMaul),
            typeof(script.item.GreatSword),
            typeof(script.item.GreatLance),
            typeof(script.item.Halberd),
            typeof(script.item.Troy),
            typeof(script.item.GiantHammer)
        };

        public static Type[] ArmorPack110 = new Type[]{
            typeof(script.item.FullPlate),
            typeof(script.item.WidePlate),
            typeof(script.item.SamuraiPlate),
            typeof(script.item.GrandShield),
            typeof(script.item.MailPlate),
            typeof(script.item.ShineHelmet),
            typeof(script.item.KiteShield),
            typeof(script.item.PigBasket),
            typeof(script.item.GrandeurHelmet),
            typeof(script.item.FieldCap),
        };

        // 15.02.07
        // 짱피
		// Item Monster Park added
         public static Type[] ItemPigmyPark = new Type[]{
			typeof(script.item.Mantle),
			typeof(script.item.Rapier),
			typeof(script.item.Mask),
			typeof(script.item.Saber),
			typeof(script.item.Epee),
			typeof(script.item.SpikedClub),
			typeof(script.item.SquareShield),
			typeof(script.item.TraceBook),
			typeof(script.item.OneEdgedAxe),
			typeof(script.item.SmallAxe),
			typeof(script.item.ComeBackBook),
			typeof(script.item.Cape),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.FlameRoundBook),
        };	
		
		public static Type[] ItemSkelPark = new Type[]{
			typeof(script.item.Mantle),
            typeof(script.item.Rapier),
            typeof(script.item.Mask),
            typeof(script.item.Saber),
            typeof(script.item.Epee),
            typeof(script.item.SpikedClub),
            typeof(script.item.SquareShield),
            typeof(script.item.TraceBook),
            typeof(script.item.OneEdgedAxe),
            typeof(script.item.SmallAxe),
            typeof(script.item.ComeBackBook),
            typeof(script.item.Cape),
            typeof(script.item.ThunderCrossBook),
            typeof(script.item.FlameRoundBook),
			typeof(script.item.PickUpBook),
        };		
 
        public static Type[] ItemStonePark = new Type[]{
			typeof(script.item.ChainMail),
			typeof(script.item.LargeHack),
			typeof(script.item.Maul),
			typeof(script.item.Tuck),
			typeof(script.item.BoneMail),
			typeof(script.item.RingMail),
			typeof(script.item.BroadAxe),
			typeof(script.item.ArmShield),
			typeof(script.item.Gladius),
			typeof(script.item.StoneCurseBook),
			typeof(script.item.FreezingBook),
			typeof(script.item.SharpEyeBook),
       };	
	   
        public static Type[] ItemWarDummyPark = new Type[]{
			typeof(script.item.Javelin),
			typeof(script.item.WarStaff),
			typeof(script.item.BastardSword),
			typeof(script.item.GreatSword),
			typeof(script.item.SevenStarSword),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.RevelationBook),
			typeof(script.item.RainbowArmorBook),
			typeof(script.item.MailPlate),
			typeof(script.item.SamuraiPlate),
			typeof(script.item.WidePlate),
			typeof(script.item.GreatMaul),
			typeof(script.item.FullPlate),
			//은신
       };
	   
        public static Type[] ItemZombiePark = new Type[]{
			typeof(script.item.FlameRoundBook),
			typeof(script.item.ComeBackBook),
			typeof(script.item.MorningStar),
			typeof(script.item.Cloak),
			typeof(script.item.Hanger),
			typeof(script.item.Mantle),
			typeof(script.item.Saber),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.Simitar),
       };	

        public static Type[] ItemButcherPark = new Type[]{
			typeof(script.item.EnamelLeather),
			typeof(script.item.BroadAxe),
			typeof(script.item.FieldCap),
			typeof(script.item.CoatingShield),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.GuardianSwordBook),
			typeof(script.item.TeleportBook),
			typeof(script.item.FireBallBook),
			typeof(script.item.HardLeather),
			typeof(script.item.LeatherArmor),
			typeof(script.item.TowerShield),
			typeof(script.item.BroadSword),
       };	

        public static Type[] ItemDummyPark = new Type[]{
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
			typeof(script.item.BreastPlate),
			typeof(script.item.BattleAxe),
			typeof(script.item.GrandShield),
			typeof(script.item.SamuraiSword),
			typeof(script.item.StoneCurseBook),
			typeof(script.item.FreezingBook),
			typeof(script.item.ScaleMail),
			typeof(script.item.WarHammer),
			typeof(script.item.GrandeurHelmet),
			typeof(script.item.FamilyShield),
			//샤프아이
			//라디에이션
			//은신
       };	   

        public static Type[] ItemGolemPark = new Type[]{
			typeof(script.item.NosebleedBook),
			typeof(script.item.FullPlate),
			typeof(script.item.GrandeurHelmet),
			typeof(script.item.FlyingSwordBook),
			typeof(script.item.MagmaHandBook),
			typeof(script.item.SkillRing),
			typeof(script.item.SkillAmulet),
			typeof(script.item.HealthRing),
			typeof(script.item.HealthAmulet),
			typeof(script.item.SharpEyeBook),
			typeof(script.item.TransparencyBook),
       };	
	   
        public static Type[] ItemHardBoildPark = new Type[]{
			typeof(script.item.NosebleedBook),
			typeof(script.item.MailPlate),
			typeof(script.item.BastardSword),
			typeof(script.item.GreatSword),
			typeof(script.item.SevenStarSword),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.RevelationBook),
			typeof(script.item.SamuraiPlate),
			typeof(script.item.WidePlate),
			typeof(script.item.GreatAxe),
			typeof(script.item.GreatMaul),
			typeof(script.item.FullPlate),
			typeof(script.item.RainbowArmorBook),
			typeof(script.item.SharpEyeBook),
			typeof(script.item.TransparencyBook),
       };

        public static Type[] ItemMummyPark = new Type[]{
			typeof(script.item.TeleportBook),
			typeof(script.item.BattleArmor),
			typeof(script.item.LargeAxe),
			typeof(script.item.FullHelmet),
			typeof(script.item.Claymore),
			typeof(script.item.PlusHealBook),
			typeof(script.item.TeagueShieldBook),
			typeof(script.item.FlameRoundBook),
       };
	   
	   //
	   // 2021 World Drop Renewal
	   //
	   
	   // venture
        public static Type[] Venture12Park = new Type[]{
			typeof(script.item.FlameRoundBook),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.FireWallBook),
			typeof(script.item.LightningWallBook),
			typeof(script.item.IceWallBook),
			typeof(script.item.TeleportBook),
			typeof(script.item.FireShotBook),
			typeof(script.item.FlameWaveBook),
			typeof(script.item.ThunderStrokeBook),
       };

        public static Type[] Venture9Park = new Type[]{
			typeof(script.item.HealthRing),
			typeof(script.item.MagicRing),
			typeof(script.item.SkillRing),
			typeof(script.item.LifeRing),
			typeof(script.item.HealthAmulet),
			typeof(script.item.MagicAmulet),
			typeof(script.item.SkillAmulet),
			typeof(script.item.LifeAmulet),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
       };

        public static Type[] Venture9_BookPark = new Type[]{
			typeof(script.item.MentalSwordBook),			
			typeof(script.item.ExecutionBook),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.DeadlyBoomBook),
			typeof(script.item.FireHawkBook),
			typeof(script.item.RevelationBook),
			typeof(script.item.AssassinBook),
       };
	   
        public static Type[] Venture6Park = new Type[]{
			typeof(script.item.Protectoria),
			typeof(script.item.PythonScale),
			typeof(script.item.GoldPlate),
			typeof(script.item.DarkPlate),
			typeof(script.item.Cadeceus),
			typeof(script.item.ForkedSpear),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
       };

        public static Type[] Venture6_BookPark = new Type[]{
			typeof(script.item.BlackHandBook),
			typeof(script.item.TripleBook),
			typeof(script.item.TwisterBook),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.MedusaBook),
			typeof(script.item.WildMonkBook),
			typeof(script.item.DeadlyMessengerBook),
       };	   
	   
        public static Type[] Venture3_IgPark = new Type[]{
			typeof(script.item.DarkPlate),
			typeof(script.item.GoldPlate),
			typeof(script.item.GrandStaff),
			typeof(script.item.GreatLance),
			typeof(script.item.ArmShield),
			typeof(script.item.KiteShield),
			typeof(script.item.BoneMail),
			typeof(script.item.Excalido),
			typeof(script.item.BarbarianAxe),
			typeof(script.item.MagmaHandBook),
			typeof(script.item.AssassinSpecialBook),
			typeof(script.item.UltraBigBangBook),
			typeof(script.item.GrandBigBangBook),
			typeof(script.item.BlackHandBook),
			typeof(script.item.RecallBook),
       };	   

        public static Type[] Venture3_RiPark = new Type[]{
			typeof(script.item.ExtraScimitar),
			typeof(script.item.VikingHelmet),
			typeof(script.item.AssassinSpecialBook),
			typeof(script.item.GrandBigBangBook),
			typeof(script.item.UltraBigBangBook),
			typeof(script.item.RocketMaul),
			typeof(script.item.WarriorAngel),
			typeof(script.item.FamilyShield),
			typeof(script.item.RecallBook),
       };	   

        public static Type[] MiroPark = new Type[]{
			typeof(script.item.PowerStrong),
			typeof(script.item.GeneralSword),
			typeof(script.item.TitanMace),
			typeof(script.item.RocketMaul),
			typeof(script.item.StormShield),
			typeof(script.item.DiamondArmor),
			typeof(script.item.GoliathPlate),
			typeof(script.item.Calypso),
			typeof(script.item.WarriorAngel),
			typeof(script.item.DiamondStick),
			typeof(script.item.GrandShield),
            typeof(script.item.PigBasket),
            typeof(script.item.VikingHelmet),
            typeof(script.item.Gladiator), 
			typeof(script.item.LaurelCrown), 
		};
	   
        public static Type[] MiroBookPark = new Type[]{
			typeof(script.item.StoneCurseBook),
			typeof(script.item.FreezingBook),
			typeof(script.item.GrandBigBangBook),
			typeof(script.item.AssassinSpecialBook),
       };		   
	   
	   //Biggun
        public static Type[] BiggunPark = new Type[]{
			typeof(script.item.DarkPlate),
			typeof(script.item.Protectoria),
			typeof(script.item.PythonScale),
			typeof(script.item.GoldPlate),
			typeof(script.item.Wand),
			typeof(script.item.WarPike),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
       };	
	   
        public static Type[] BiggunBookPark = new Type[]{
			typeof(script.item.ThunderStormBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.BlackHandBook),
			typeof(script.item.ExecutionBook),
			typeof(script.item.SidewinderBook),
       };	
		
		//vv
        public static Type[] VVBasicPark = new Type[]{
			typeof(script.item.DiamondStick),
			typeof(script.item.Calypso),
			typeof(script.item.AssassinSpecialBook),
			typeof(script.item.GrandBigBangBook),
			typeof(script.item.LionHeart),
			typeof(script.item.DragonBlade),
			typeof(script.item.Haemosu),
			typeof(script.item.Tomahawk),
			typeof(script.item.GiantHammer),
       };	
		
		
		//Item Village
        public static Type[] iHardBoilPark = new Type[]{
			typeof(script.item.NosebleedBook),
			typeof(script.item.UltraBigBangBook),
			typeof(script.item.RecallBook),
			typeof(script.item.MagmaHandBook),
			typeof(script.item.BlackHandBook),
			typeof(script.item.ThunderStormBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.DeadlyBoomBook),
			typeof(script.item.RevelationBook),
			typeof(script.item.AssassinBook),
       };	

        public static Type[] iButcherPark = new Type[]{
			typeof(script.item.TeleportBook),
			typeof(script.item.ShokeBook),
			typeof(script.item.HealBook),
			typeof(script.item.MagicArmorBook),
			typeof(script.item.ZigZagBook),
			typeof(script.item.FireBallBook),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.SquareShield),
			typeof(script.item.Surplice),
			typeof(script.item.Headgear),
       };

        public static Type[] iZombiePark = new Type[]{
			typeof(script.item.RoundShield),
			typeof(script.item.Fleuret),
			typeof(script.item.SpikedClub),
			typeof(script.item.Cape),
			typeof(script.item.Rag),
			typeof(script.item.SmallShield),
			typeof(script.item.Cap),
			typeof(script.item.Suit),
			typeof(script.item.FlameRoundBook),
			typeof(script.item.ThunderCrossBook), 
			typeof(script.item.OblivionBook), 
			typeof(script.item.FlameWaveBook),
			typeof(script.item.ThunderStrokeBook),
			typeof(script.item.ViewBook),
		};

        public static Type[] iSkeletonPark = new Type[]{
            typeof(script.item.SpikedClub),
            typeof(script.item.Rapier), 
			typeof(script.item.Crown),
			typeof(script.item.Robe),
			typeof(script.item.Helmet),
			typeof(script.item.LargeShield),
			typeof(script.item.IronSword),
			typeof(script.item.Saber),
			typeof(script.item.LongSword),
			typeof(script.item.Hanger),
			typeof(script.item.Cape),
			typeof(script.item.Epee), 
			typeof(script.item.SmallAxe),
			typeof(script.item.OblivionBook), 
			typeof(script.item.FlameWaveBook),
			typeof(script.item.ThunderStrokeBook),
			typeof(script.item.ViewBook),
		};		
		
        public static Type[] iPigmyPark = new Type[]{
			typeof(script.item.FlameRoundBook),
			typeof(script.item.FireBallBook),
			typeof(script.item.Hatchet),
			typeof(script.item.Club),
			typeof(script.item.ShortSword),
			typeof(script.item.BambooKnife),
			typeof(script.item.Dagger),
			typeof(script.item.Saw),
			typeof(script.item.Buckler),
			typeof(script.item.Rag),
			typeof(script.item.Hood), 
			typeof(script.item.ViewBook),
		};

        public static Type[] iStonePark = new Type[]{
			typeof(script.item.HailStormBook),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.FireShotBook),
			typeof(script.item.FireWallBook),
			typeof(script.item.LightningWallBook),
			typeof(script.item.IceWallBook),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.FlyingSwordBook),
			typeof(script.item.ToughLeather),
			typeof(script.item.LargeShield),
			typeof(script.item.LongStaff),
			typeof(script.item.Harpoon),
		};

        public static Type[] iMummyPark = new Type[]{
			typeof(script.item.BattleArmor),
			typeof(script.item.Crook),
			typeof(script.item.LargeAxe),
			typeof(script.item.Skewer),
			typeof(script.item.ThunderCrossBook),		
			typeof(script.item.ViewBook),
		};		
		
        public static Type[] iDummyPark = new Type[]{
			typeof(script.item.FireHawkBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.FireShotBook),
			typeof(script.item.FlyingSwordBook),
			typeof(script.item.ThunderStormBook),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.Cain),
			typeof(script.item.Claymore),
			typeof(script.item.FullHelmet),
			typeof(script.item.LargeAxe),
			typeof(script.item.BattleArmor),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),			
		};

        public static Type[] iWarDummyPark = new Type[]{
			typeof(script.item.DragonOfFireBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.ExecutionBook),
			typeof(script.item.FlyingSwordBook),
			typeof(script.item.ThunderStormBook),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.Cain),
			typeof(script.item.Claymore),
			typeof(script.item.FullHelmet),
			typeof(script.item.LargeAxe),
			typeof(script.item.BattleArmor),
			typeof(script.item.TripleBook),
			typeof(script.item.TwisterBook),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
		};

        public static Type[] iGolemPark = new Type[]{
			typeof(script.item.NosebleedBook),
			typeof(script.item.UltraBigBangBook),
			typeof(script.item.MagmaHandBook),
			typeof(script.item.BlackHandBook),
			typeof(script.item.ThunderStormBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.FullPlate),
			typeof(script.item.GreatSword),
			typeof(script.item.WidePlate),
			typeof(script.item.GreatMaul),			
		};		
		
		
		//Begginer
        public static Type[] SkelPark = new Type[]{
			typeof(script.item.Saber),
			typeof(script.item.Rapier),
			typeof(script.item.SpikedClub),
			typeof(script.item.Cape),
			typeof(script.item.SmallAxe),
			typeof(script.item.Cap),
			typeof(script.item.SmallShield),
			typeof(script.item.FlameRoundBook), 
			typeof(script.item.OblivionBook), 
			typeof(script.item.IceBagBook),
			typeof(script.item.ViewBook),
		};
		
        public static Type[] BeginPark = new Type[]{
			typeof(script.item.ViewBook),
			typeof(script.item.LifeDrug),
			typeof(script.item.MagicDrug),               
	        typeof(script.item.Rag),
            typeof(script.item.Buckler),
			typeof(script.item.DogBone),
			typeof(script.item.조약돌),
            typeof(script.item.SmallShield),
            typeof(script.item.Hood),
            typeof(script.item.WoodenSword),
            typeof(script.item.BambooKnife),
		};		

        public static Type[] WeaklyPark = new Type[]{
			typeof(script.item.Hatchet),
			typeof(script.item.Hood),
			typeof(script.item.Buckler),
			typeof(script.item.Rag),
			typeof(script.item.ViewBook),
			typeof(script.item.LifeDrug),
			typeof(script.item.FlameRoundBook),
			typeof(script.item.IceBagBook),
		};		
		
        public static Type[] WeaklyBossPark = new Type[]{
			typeof(script.item.FlameRoundBook),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.Fleuret),
			typeof(script.item.Epee),
			typeof(script.item.Mace),
			typeof(script.item.Headgear),
		};	

		//Level
        public static Type[] Lv010Park = new Type[]{
			typeof(script.item.RoundShield),
			typeof(script.item.ShortStaff),
			typeof(script.item.ShortSpear),
			typeof(script.item.Club),
			typeof(script.item.ShortSword),
			typeof(script.item.Surplice),
			typeof(script.item.FullDress),
			typeof(script.item.BambooHat), 
			typeof(script.item.SmallShield),
			typeof(script.item.Headgear),
			typeof(script.item.QuiltedArmor),
			typeof(script.item.Cap),
			typeof(script.item.Cape),
			typeof(script.item.IronSword),
			typeof(script.item.Rapier),
			typeof(script.item.Saber),
			typeof(script.item.SmallAxe),
			typeof(script.item.FlameRoundBook),
			typeof(script.item.ThunderCrossBook), 
		};		

        public static Type[] Lv020Park = new Type[]{
			typeof(script.item.Simitar),
			typeof(script.item.Cloak),
			typeof(script.item.TriangleShield),
			typeof(script.item.Cape),
			typeof(script.item.Helmet),
			typeof(script.item.Cutlass),
			typeof(script.item.Mantle),
			typeof(script.item.OneEdgedAxe), 
			typeof(script.item.Mask),
			typeof(script.item.SquareShield),
			typeof(script.item.Epee),
			typeof(script.item.HornHelmet),
			typeof(script.item.BroadAxe),
			typeof(script.item.MentalSwordBook),
		};	

        public static Type[] Lv030Park = new Type[]{
			typeof(script.item.IronSword),
			typeof(script.item.BroadSword),
			typeof(script.item.HardLeather),
			typeof(script.item.ThunderCrossBook),
			typeof(script.item.TriangleShield),
			typeof(script.item.Cape),
			typeof(script.item.HornHelmet),
			typeof(script.item.SmallAxe), 
			typeof(script.item.Saber), 
			typeof(script.item.Cutlass),
			typeof(script.item.TeleportBook), 
		};			

        public static Type[] Lv040Park = new Type[]{
			typeof(script.item.Hack),
			typeof(script.item.BroadSword),
			typeof(script.item.SpikedClub),
			typeof(script.item.LeatherArmor),
			typeof(script.item.LargeShield),			
			typeof(script.item.Robe),
			typeof(script.item.IceAxe),
			typeof(script.item.TowerShield), 
			typeof(script.item.FireWallBook), 
			typeof(script.item.LightningWallBook),
			typeof(script.item.IceWallBook),
			typeof(script.item.FireShotBook), 
			typeof(script.item.ThunderCrossBook), 
		};			
		
        public static Type[] Lv050Park = new Type[]{
			typeof(script.item.BroadAxe),	
			typeof(script.item.FieldCap),			
			typeof(script.item.ChestGuard), 
			typeof(script.item.EnamelLeather), 
			typeof(script.item.LargeShield), 
			typeof(script.item.TowerShield), 
			typeof(script.item.LeatherArmor), 
			typeof(script.item.HardLeather),  
			typeof(script.item.LargeAxe),  
			typeof(script.item.Claymore),  
			typeof(script.item.WarStaff), 
			typeof(script.item.Javelin), 
		};	
        public static Type[] Lv050BookPark = new Type[]{
			typeof(script.item.FireHawkBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.FlyingSwordBook),
			typeof(script.item.DragonOfFireBook),			
			typeof(script.item.FireShotBook),
			typeof(script.item.ExecutionBook),
			typeof(script.item.RevelationBook),
			typeof(script.item.ThunderStormBook), 
		};	

        public static Type[] Lv060Park = new Type[]{
			typeof(script.item.BlackHandBook),
			typeof(script.item.ThunderStormBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.FlyingSwordBook),	
			typeof(script.item.DragonOfFireBook),
			typeof(script.item.DeadlyBoomBook),
			typeof(script.item.WarStaff),
			typeof(script.item.Javelin),
		};	

        public static Type[] Lv070Park = new Type[]{
			typeof(script.item.Troy),
			typeof(script.item.DemonDeathBook),
			typeof(script.item.BigBangBook),
			typeof(script.item.AssassinBook),
			typeof(script.item.ThunderStormBook), 
			typeof(script.item.StoneCurseBook), 
			typeof(script.item.FreezingBook), 
			typeof(script.item.MailPlate),
			typeof(script.item.Halberd),
			typeof(script.item.BastardSword), 
			typeof(script.item.GreatSword), 
			typeof(script.item.SevenStarSword),
			typeof(script.item.SamuraiPlate), 
			typeof(script.item.WidePlate), 
			typeof(script.item.GreatAxe), 
			typeof(script.item.GreatMaul),  
			typeof(script.item.FullPlate),	
		};	
		
   }
}
