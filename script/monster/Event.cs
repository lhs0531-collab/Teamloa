using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using LKCamelot.model;
namespace LKCamelot.script.monster
{
    /// <summary>
    /// 운영자 이벤트몹 생성(서버 콘솔 "이벤트몹" 탭, 인게임 #이벤트몹)과 외치기 공지.
    /// 생성한 몹은 #몹소환과 같이 MobType.Event로 표시되어 죽으면 다시 생기지 않는다.
    /// </summary>
    public static class EventSpawn
    {
        /// <summary>이름이 Event로 끝나지 않지만 이벤트몹 목록에 넣을 몬스터</summary>
        public static readonly string[] ExtraTypes = { "FireDragon" };

        /// <summary>이름이 Event로 끝나는 이벤트몹의 공지 이름 (DisplayNames에 따로 적으면 그 이름을 쓴다)</summary>
        public const string DefaultEventName = "산타클로스";

        /// <summary>공지 이름을 따로 정할 몹. 없으면 Event로 끝나는 몹은 DefaultEventName, 나머지는 몬스터 DB의 KOR_NAME → ENG_NAME</summary>
        public static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>()
        {
            { "FireDragon", "용가리" },
        };

        private static string[] types;
        /// <summary>
        /// 콘솔 목록에 보일 이벤트몹 클래스 이름. 이 네임스페이스의 몬스터 클래스 중 이름이 "Event"로 끝나는 것을 자동으로 찾고,
        /// ExtraTypes를 뒤에 붙인다. (Event.cs에 XxxEvent 클래스를 추가하면 따로 등록하지 않아도 목록에 나온다)
        /// </summary>
        public static string[] Types
        {
            get
            {
                if (types == null)
                {
                    var found = typeof(EventSpawn).Assembly.GetTypes()
                        .Where(t => t.Namespace == typeof(EventSpawn).Namespace && t.IsClass && !t.IsAbstract
                                 && typeof(Monster).IsAssignableFrom(t) && t.Name.EndsWith("Event", StringComparison.Ordinal))
                        .Select(t => t.Name)
                        .OrderBy(n => n, StringComparer.Ordinal)
                        .ToList();
                    foreach (var extra in ExtraTypes)
                        if (!found.Contains(extra))
                            found.Add(extra);
                    types = found.ToArray();
                }
                return types;
            }
        }

        /// <summary>같은 장소로 가는 별칭이라 목록에서 뺄 @이동 이름 (휴게실=쉼터=죽음, 퀘스트=오지마세요, 대전장=이기자, 마을 근처의 알리아스)</summary>
        public static readonly HashSet<string> HiddenPlaces = new HashSet<string>() { "쉼터", "죽음", "오지마세요", "이기자", "알리아스" };

        /// <summary>
        /// 이 마을(채널)에서 쓸 수 있는 @이동 장소. 한글 이름만, 이름이 겹치면 처음 것만 쓴다.
        /// (DB GotoCmd 테이블. 영문 별칭(village, aron 등)은 같은 장소라 뺀다)
        /// </summary>
        public static List<script.map.GotoInfo> GotoPlaces(int channel)
        {
            var list = new List<script.map.GotoInfo>();
            if (script.map.GotoCmd.Gotocmd == null || channel < 0 || channel >= script.map.GotoCmd.Gotocmd.Length)
                return list;
            foreach (var g in script.map.GotoCmd.Gotocmd[channel])
            {
                if (g.GoName.All(ch => ch < 128))
                    continue;
                if (HiddenPlaces.Contains(g.GoName))
                    continue;
                if (list.Any(xe => xe.GoName == g.GoName))
                    continue;
                list.Add(g);
            }
            // "마을"을 목록 맨 앞에 둔다 (서버창 이벤트몹 탭의 첫 항목·기본 선택)
            var village = list.FirstOrDefault(xe => xe.GoName == "마을");
            if (village != null)
            {
                list.Remove(village);
                list.Insert(0, village);
            }
            return list;
        }

        /// <summary>마을 안(맵 이름이 "마을이름,구역")의 @이동 장소</summary>
        public static List<script.map.GotoInfo> VillagePlaces(int channel)
        {
            string village = Settings.VillageName.ElementAt(channel);
            return GotoPlaces(channel).Where(xe => xe.Map.StartsWith(village + ",")).ToList();
        }

        public static script.map.GotoInfo FindPlace(int channel, string goName)
        {
            return GotoPlaces(channel).FirstOrDefault(xe => xe.GoName == goName);
        }

        public static string DisplayName(Monster mob, string typeName)
        {
            string name;
            if (DisplayNames.TryGetValue(typeName, out name))
                return name;
            if (typeName.EndsWith("Event", StringComparison.Ordinal))
                return DefaultEventName;
            try
            {
                var row = GameData.getInstance().GetMob(mob.INDEX);
                if (row != null && row["KOR_NAME"] != null && row["KOR_NAME"].ToString().Trim() != "")
                    return row["KOR_NAME"].ToString().Trim();
            }
            catch { }
            return mob.Name;
        }

        /// <summary>공지에 쓰는 장소 이름. 마을 맵("영혼의마을,23")은 마을 이름만 쓴다.</summary>
        public static string PlaceName(string map)
        {
            if (map == null)
                return "";
            foreach (var v in Settings.VillageName)
                if (map.StartsWith(v + ","))
                    return v;
            return map;
        }

        /// <summary>
        /// 이벤트몹 하나를 만든다. x·y가 0 이하이면 맵에서 아무 빈 곳을, 아니면 (x, y) 주변 range 칸 안의 빈 곳을 고른다.
        /// announce가 true이면 "OOO마을 (X, Y)에 OOO 출현!"을 시스템 외치기로 보낸다.
        /// 성공하면 null, 실패하면 이유를 돌려준다.
        /// </summary>
        public static string Spawn(string typeName, int channel, string map, int x, int y, int range, bool announce, out Point2D loc)
        {
            string message;
            return Spawn(typeName, channel, map, x, y, range, announce, null, out loc, out message);
        }

        /// <summary>gotoName이 있으면 공지를 "마을 @이동 장소 (X, Y)" 형식으로 보내 찾아가는 방법을 알려 준다.</summary>
        /// <param name="message">외치기 문장 (announce가 false여도 채운다. 실패하면 null)</param>
        public static string Spawn(string typeName, int channel, string map, int x, int y, int range, bool announce, string gotoName, out Point2D loc, out string message)
        {
            loc = null;
            message = null;
            if (channel < 0 || channel >= Settings.VillageName.Count)
                return "마을 번호가 올바르지 않습니다.";
            if (LKCamelot.model.Map.FullMaps == null || LKCamelot.model.Map.FullMaps[channel] == null)
                return "서버가 아직 맵을 읽지 않았습니다. 서버가 다 켜진 뒤 다시 시도하세요.";
            if (!LKCamelot.model.Map.FullMaps[channel].ContainsKey(map))
                return string.Format("맵을 찾을 수 없습니다: {0}", map);

            // 좌표를 맵 크기 안으로 맞춘다. (맵보다 큰 좌표를 넣으면 맵 밖 칸을 골라 예외가 난다)
            LKCamelot.model.Map.TiledMap tiled;
            if (!LKCamelot.model.Map.loadedmaps.TryGetValue(LKCamelot.model.Map.FullMaps[channel][map].Filename, out tiled) || tiled == null)
                return string.Format("맵 파일을 찾을 수 없습니다: {0}", map);
            if (x > 0 && y > 0)
            {
                x = Math.Min(x, tiled.sizeX - 1);
                y = Math.Min(y, tiled.sizeY - 1);
            }
            var type = Type.GetType("LKCamelot.script.monster." + typeName);
            if (type == null || !typeof(Monster).IsAssignableFrom(type))
                return string.Format("몬스터를 찾을 수 없습니다: {0}", typeName);

            for (int i = 0; i < 300 && loc == null; i++)
                loc = (x > 0 && y > 0)
                    ? LKCamelot.model.Map.SpawnPointFixed(channel, map, x, y, Math.Max(0, range))
                    : LKCamelot.model.Map.SpawnPointFixed(channel, map);
            if (loc == null)
                return "빈 자리를 찾지 못했습니다. 좌표나 범위를 바꿔 보세요.";

            Monster mob;
            try
            {
                mob = (Monster)Activator.CreateInstance(type, new object[] { (Serial)Spawnere.temps, channel, loc.X, loc.Y, map });
            }
            catch (Exception e)
            {
                return string.Format("생성 실패(몬스터 DB에 {0}이 있는지 확인): {1}", typeName, e.InnerException != null ? e.InnerException.Message : e.Message);
            }
            mob.m_Loc = loc;
            mob.MobType |= MobType.Event;
            mob.Alive = true;
            World.NewMonsters[channel].TryAdd(Spawnere.temps++, mob);

            // 예) 영혼의마을 @이동 보물섬 (152, 58)에 산타클로스 출현!  (채팅창 길이 때문에 [시스템] 머리말은 붙이지 않는다)
            message = string.IsNullOrEmpty(gotoName)
                    ? string.Format("{0} ({1}, {2})에 {3} 출현!", PlaceName(map), loc.X, loc.Y, DisplayName(mob, typeName))
                    : string.Format("{0} @이동 {1} ({2}, {3})에 {4} 출현!", Settings.VillageName.ElementAt(channel), gotoName, loc.X, loc.Y, DisplayName(mob, typeName));
            if (announce)
            {
                World.SendToAll(new QueDele("all", new UpdateChatBox(0x80, 0x03, 384, message).Compile()));     // 시스템 외치기 (운영자 `할말과 같은 형식)
            }
            return null;
        }
    }

	//   Name : Santa Claus
	//  Image : 싼타클로스 (북미서버 ; 템하보 이미지)
	// Chance : 0.025~0.0075 (범위내에서)
	// Status : 용가리 그대로
	
    public class AccEvent : Monster
    {
        public override int INDEX { get { return 176; } }
        //public override string Name { get { return "Santa Claus"; } }
        //public override int HP { get { return 1500000; } }
        //public override int Dam { get { return 6500; } }
        //public override int AC { get { return 10000; } }
        //public override int Hit { get { return 6500; } }
        //public override int XP { get { return 0; } }          //2000000
        //public override int Color { get { return 0; } }
        public override byte FrameType { get { return 0; } }
        public override int SpawnTime { get { return 30 * Settings.Minute; } } //이벤끝나면
        //public override int SpawnTime { get { return 3600000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					//S링부터 만들어 놓은 모든 스텟 악세 (수치별로 드랍률 차증적용 왠만하면 36셋 나오게)
					//1,000,000 마돈 (확률 25%)
					new LootPackEntry(15, LKCamelot.script.Packs.AccessorySet36, "10d22+250", 40, 1, 1),
                    new LootPackEntry(10, typeof(script.item.BSRing), "10d22+250", 40, 1, 1),
                    new LootPackEntry(10, typeof(script.item.BSAmulet), "10d22+250", 40, 1, 1),					
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet41, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet46, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet51, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet56, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet61, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet66, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.AccessorySet71, "10d22+250", 40, 1, 1),
                    new LootPackEntry(25, typeof(script.item.Gold), "d+1000000", 40, 1, 1),
                });
            }
        }

        public AccEvent()
            : base(9)
        {
        }
        public AccEvent(Serial serial)
            : base(serial)
        {
        }
        public AccEvent(Serial temp, int Channel, int x, int y, string map)
            : this(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public AccEvent(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : this(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }
    }

	//7승들을 위한 이벤트 몬스터
    public class SevenEvent : Monster
    {
        public override int INDEX { get { return 177; } }
        //public override string Name { get { return "Santa Claus"; } }
        //public override int HP { get { return 1500000; } }
        //public override int Dam { get { return 6500; } }
        //public override int AC { get { return 10000; } }
        //public override int Hit { get { return 6500; } }
        //public override int XP { get { return 0; } }          //2000000
        //public override int Color { get { return 0; } }
        public override byte FrameType { get { return 0; } }
        public override int SpawnTime { get { return 30 * Settings.Minute; } } //이벤끝나면
        //public override int SpawnTime { get { return 3600000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					//새마(기,위,샤)
					//카산, 엑칼, 대웅, 태극펜, 골드베스트, 해모수
					//전직책(기,위,샤,검)
					//올스텟 초기화물약 (있으면) => 없음
					//1,000,000 마돈 (확률 25%)
					new LootPackEntry(10, LKCamelot.script.Packs.CSWSFS, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.GreatWeaponPack, "10d22+250", 40, 1, 1),
                    new LootPackEntry(10, typeof(script.item.GoldVest), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.ShamanBook), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.WizardBook), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.SwordmanBook), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.KnightBook), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.Haemosu), "10d22+250", 40, 1, 1),
					new LootPackEntry(25, typeof(script.item.Gold), "d+1000000", 40, 1, 1),
                });
            }
        }

        public SevenEvent()
            : base(9)
        {
        }
        public SevenEvent(Serial serial)
            : base(serial)
        {
        }
        public SevenEvent(Serial temp, int Channel, int x, int y, string map)
            : this(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public SevenEvent(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : this(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }
    }	

	//유니크템 드랍되는 이벤트 몬스터
    public class HiddenEvent : Monster
    {
        public override int INDEX { get { return 178; } }
        //public override string Name { get { return "Santa Claus"; } }
        //public override int HP { get { return 1500000; } }
        //public override int Dam { get { return 6500; } }
        //public override int AC { get { return 10000; } }
        //public override int Hit { get { return 6500; } }
        //public override int XP { get { return 0; } }          //2000000
        //public override int Color { get { return 0; } }
        public override byte FrameType { get { return 0; } }
        public override int SpawnTime { get { return 30 * Settings.Minute; } } //이벤끝나면
        //public override int SpawnTime { get { return 3600000; } }
        public override Race Race { get { return Race.Demon; } }

        public override LootPack Loot
        {
            get
            {
                return new LootPack(new LootPackEntry[]
                {
					//히트셋 (옵션수정필요) <- 아이템 골램드랍이 되있는데  철회해야됨?
					//U셋
					//BS셋
					//숏소드, 에페, 크라운, 칠성검, 바타소드 <- 1순위
					//승갑(기,위,샤,검) <- 2순위
					//골리앗, 가고일, 다갑, 용비  <- 3순위
					//1,000,000 마돈 (확률 25%)
					new LootPackEntry(0.01, typeof(script.item.UGloryRing), "10d22+250", 40, 1, 1),
					new LootPackEntry(0.01, typeof(script.item.UGloryAmulet), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.GoldPlate), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.DarkPlate), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.Protectoria), "10d22+250", 40, 1, 1),
					new LootPackEntry(10, typeof(script.item.PythonScale), "10d22+250", 40, 1, 1),
					new LootPackEntry(15, LKCamelot.script.Packs.StatPotions, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.NewVVArmorPack, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.GreatArmorPack, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.ItemGolemPark, "10d22+250", 40, 1, 1),
					new LootPackEntry(10, LKCamelot.script.Packs.ItemHardBoildPark, "10d22+250", 40, 1, 1),
					new LootPackEntry(50, typeof(script.item.Gold), "d+1000000", 40, 1, 1),
                });
            }
        }

        public HiddenEvent()
            : base(9)
        {
        }
        public HiddenEvent(Serial serial)
            : base(serial)
        {
        }
        public HiddenEvent(Serial temp, int Channel, int x, int y, string map)
            : this(temp)
        {
            this.m_Channel = Channel;
            this.SpawnLoc_List.Add(new Point2D(x, y));
            m_Map = map;
            m_Serial = temp;
        }
        public HiddenEvent(Serial temp, int Channel, string map, List<Point2D> list, bool RandomGan = true)
            : this(temp)
        {
            this.m_Channel = Channel;
            m_Serial = temp;
            this.m_Map = map;
            this.SpawnLoc_List.AddRange(list);
            this.RandomSpawn = RandomGan;
        }
    }		
}
