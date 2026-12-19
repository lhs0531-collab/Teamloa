using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LKCamelot.model
{
    public class BaseObject
    {
        public int m_Channel;
        public Serial m_Serial;
        public string m_Map;
        public Point2D m_Loc;

        public short Face;


        public byte WalkingMode, Transparancy, LightRad = 0x02;
        public ConcurrentDictionary<long, script.spells.Spell> m_Buffs = new ConcurrentDictionary<long, script.spells.Spell>();


        public BaseObject(Serial Serial)
        {
            m_Serial = Serial;
            model.Serial.Reserve(Serial);
        }

        public byte[] BuffArray
        {
            get
            {
                byte[] buffs = new byte[4] { 0, 0, 0, 0 };
                int itrx = 0;
                foreach (var buff in m_Buffs.Values)
                {
                    if (buff.Name == "MENTAL SWORD")
                        continue;
                    if (buff.Seq.OnCastSprite == 0)
                        continue;
                    if (itrx > 3)
                        break;

                    buffs[itrx++] = (byte)buff.Seq.OnCastSprite;
                }
                if (this is model.Player)
                {
                    var aura = (this as model.Player).Equipped2.Where(xe => (xe.Value is script.item.IAura)).FirstOrDefault();
                    if (aura.Value != null)
                    {
                        buffs[3] = (byte)(aura.Value as script.item.IAura).Aura();
                    }
                }

                return buffs;
            }
        }
        public bool AddBuff(script.spells.Spell buff)
        {
            bool added = AddBuffInner(buff);
            // 시간제 버프(와콘다·버터플라이·실버스크린 등)·디버프·제어 마법은 대상(유저·몬스터)에게 걸기에 성공했을 때 숙련도가 오를 기회가 생긴다.
            // 지속 버프(멘탈소드·매직아머 등)는 걸 때가 아니라 싸울 때 오른다. (Player.ProficiencyFromCombat)
            if (added && buff.Caster != null)
            {
                var kind = buff.ProfKind;
                if ((kind == script.spells.ProficiencyKind.Buff && !buff.IsLastingBuff) || kind == script.spells.ProficiencyKind.Debuff || kind == script.spells.ProficiencyKind.Control)
                    buff.CheckLevelUp(buff.Caster);
            }
            return added;
        }

        bool AddBuffInner(script.spells.Spell buff)
        {
            lock (m_Buffs)
            {
                if (!m_Buffs.Values.Where(xe => xe.Name == buff.Name).Any())
                {
                    m_Buffs.TryAdd(Server.tickcount.ElapsedMilliseconds + (buff.BuffEffect.Time + ((buff.Level - 1) * buff.BuffEffect.TimePI)), buff);

                    if (this is Player && !(buff is script.spells.Wall))
                        (this as Player).client.SendPacket(new UpdateCharStats((this as Player)).Compile());
                    World.SendToAll(new QueDele(this.m_Channel, this.m_Map, new LKCamelot.model.SetObjectEffects(this).Compile()));
                    // 완전 투명 상태면 위 패킷에 빛 반경이 0으로 들어가므로, 본인에게는 원래 값을 다시 보낸다.
                    if (this is Player && this.Transparancy >= 100 && (this as Player).client != null)
                        (this as Player).client.SendPacket(new LKCamelot.model.SetObjectEffects(this, true).Compile());
                    return true;
                }
                else
                    return false;
            }
        }
    }





    public class BaseGuild
    {
        public string Name;                             // 길드 이름
        public string[] PostionName = new string[6]{ "수장", "부수장", "행동대장", "특수부", "행동대", "맴버" };    // 길드 직책명

        //길드맵 관련
        public bool GuildMapEnabled = true;
        public script.npc.BoardSign Board;

        //길드원 정보
        public Dictionary<Serial, int> Member = new Dictionary<Serial, int>();

        // 이 길드가 적대를 건 길드 이름. 길드 키는 생성 직후와 재시작 후의 대소문자가 달라 대소문자 구분 없이 비교한다.
        public HashSet<string> Hostile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // 길드별로 적대를 등록한 시각. Settings.GuildHostileDelay 동안은 해제할 수 없다.
        public Dictionary<string, DateTime> HostileChanged = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        /// <summary>해당 길드에 건 적대를 해제할 수 있을 때까지 남은 시간. 해제할 수 있으면 0 이하.</summary>
        public TimeSpan HostileWait(string guildName)
        {
            DateTime changed;
            lock (Hostile)
                if (!HostileChanged.TryGetValue(guildName, out changed))
                    return TimeSpan.Zero;
            return changed.AddMilliseconds(Settings.GuildHostileDelay) - DateTime.Now;
        }

        public bool IsHostileTo(BaseGuild other)
        {
            return other != null && other != this && Hostile.Contains(other.Name);
        }

        /// <summary>서로 적대를 건 상태인지</summary>
        public static bool IsMutualHostile(BaseGuild a, BaseGuild b)
        {
            return a != null && b != null && a.IsHostileTo(b) && b.IsHostileTo(a);
        }

        /// <summary>접속 중인 길드원 전원에게 안내 메시지를 보낸다.</summary>
        /// 기본 색은 하늘색(적대 등록·해제 안내), 사망 알림은 빨강(0x00, 0x7C)을 넘긴다.
        public void Notify(string message, byte color1 = 0xFF, byte color2 = 0x03)
        {
            foreach (var member in PlayerHandler.getSingleton().Total.Values.Where(xe => xe != null && xe.Guild == this && xe.loggedIn && xe.client != null).ToList())
                member.client.SendPacket(new UpdateChatBox(color1, color2, 1, message).Compile());
        }

        /// <summary>해체된 길드를 모든 길드의 적대 목록에서 지운다.</summary>
        public static void RemoveHostileReferences(string guildName)
        {
            foreach (var guild in World.NewGuilds.Values)
                lock (guild.Hostile)
                {
                    guild.Hostile.Remove(guildName);
                    guild.HostileChanged.Remove(guildName);
                }
        }


        public BaseGuild()
        {
        }
        public BaseGuild(string[] line)
        {
            this.Name = line[0].ToUpper();
            this.GuildMapEnabled = Convert.ToBoolean(line[1]);


            int Channel = Convert.ToInt32(line[2]);
            string Map = line[3];
            Point2D Loc = new Point2D(Convert.ToInt32(line[4]), Convert.ToInt32(line[5]));
            string Message = line[6];

            if (!this.GuildMapEnabled)
            {
                //길드 표지판 생성            
                Board = new script.npc.BoardSign(model.Spawnere.SignSerial++, Channel, Settings.VillageName.ElementAt(Channel) + "," + Map, Loc, 2, Message);
                World.NewNpcs[Channel].TryAdd(Board.m_Serial, Board);
            }

            for (int i = 0; i < 6; i++)
            {
                PostionName[i] = line[7 + i];
            }

            foreach (var p in line.Skip(13))
            {
                string[] temp = p.Split('-');
                Member.Add(Convert.ToInt32(temp[0]), Convert.ToInt32(temp[1]));
            }
            
        }


        public string ToStringPostionName()
        {
            string result = "";
            foreach (var p in PostionName)
            {
                result += "," + p;
            }

            result = result.Remove(0, 1);

            return result;
        }

        public string ToStringNember(List<Serial> list)
        {
            string result = "";
            foreach (var m in Member)
            {
                if(!list.Contains(m.Key) && PlayerHandler.getSingleton().Total.Any(xe=>xe.Value.m_Serial == m.Key) )
                    result += "," + (int)m.Key + "-" + m.Value;
            }

            result = result.Remove(0, 1);

            return result;
        }

        /// <summary>
        /// 직책명으로 해당 직책의 번호를 얻는다
        /// </summary>
        /// <param name="Potion">직책명</param>
        /// <returns>직책번호</returns>
        public int FindPosition(string Potion)
        {
            if (!PostionName.Where(xe => xe.Equals(Potion)).Any())
                return -1;

            int i = 5;
            foreach (var p in PostionName.Reverse())
            {
                if (p == Potion)
                    return i;
                --i;
            }
            return i;
        }

        /// <summary>
        /// 해당유저의 직책을 검색한다.
        /// </summary>
        /// <param name="PlayerName">유저명</param>
        /// <returns>직책명</returns>
        public string GetPositionString(string PlayerName)
        {
            var player = PlayerHandler.getSingleton().Total.Where(xe => xe.Value.Name == PlayerName).FirstOrDefault();
            if (player.Value == null)
                return "";
            int position;

            Member.TryGetValue(player.Value.m_Serial, out position);

            return PostionName[position];
        }
    }
}
