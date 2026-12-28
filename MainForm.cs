using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace LKCamelot
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            BuildRateTab();
            BuildEventMobTab();
        }

        #region 이벤트몹 탭 (마을·이벤트몹·@이동 장소를 골라 만들고 "마을 @이동 장소 (X, Y)에 OOO 출현!"을 외치기로 알린다)
        private ComboBox eventVillageComboBox;
        private ComboBox eventMobComboBox;
        private ComboBox eventPlaceComboBox;
        private RadioButton eventRandomRadio, eventCustomRadio;
        private Control[] eventCustomControls;
        private NumericUpDown eventXInput;
        private NumericUpDown eventYInput;
        private NumericUpDown eventRangeInput;
        private CheckBox eventAnnounceCheckBox;
        private TextBox eventLogTextBox;

        private void BuildEventMobTab()
        {
            var page = new TabPage("이벤트몹");
            page.Padding = new Padding(3);
            page.UseVisualStyleBackColor = true;

            // 1) 마을·이벤트몹
            page.Controls.Add(new Label { Text = "마을", Location = new Point(8, 13), AutoSize = true });
            eventVillageComboBox = new ComboBox { Location = new Point(42, 9), Size = new Size(100, 20), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var v in Settings.VillageName)
                eventVillageComboBox.Items.Add(v);
            page.Controls.Add(eventVillageComboBox);

            page.Controls.Add(new Label { Text = "이벤트몹", Location = new Point(156, 13), AutoSize = true });
            eventMobComboBox = new ComboBox { Location = new Point(212, 9), Size = new Size(120, 20), DropDownStyle = ComboBoxStyle.DropDownList };
            eventMobComboBox.Items.AddRange(LKCamelot.script.monster.EventSpawn.Types);
            eventMobComboBox.SelectedIndex = 0;
            page.Controls.Add(eventMobComboBox);

            var create = new Button { Text = "생성", Location = new Point(468, 8), Size = new Size(76, 23) };
            create.Click += (s, e) => CreateEventMob();
            page.Controls.Add(create);

            // 2) @이동 장소와 위치 방식
            page.Controls.Add(new Label { Text = "@이동", Location = new Point(8, 44), AutoSize = true });
            eventPlaceComboBox = new ComboBox { Location = new Point(52, 40), Size = new Size(110, 20), DropDownStyle = ComboBoxStyle.DropDownList };
            page.Controls.Add(eventPlaceComboBox);
            eventRandomRadio = new RadioButton { Text = "랜덤", Location = new Point(180, 41), AutoSize = true, Checked = true };
            eventCustomRadio = new RadioButton { Text = "직접설정", Location = new Point(240, 41), AutoSize = true };
            page.Controls.Add(eventRandomRadio);
            page.Controls.Add(eventCustomRadio);

            // 3) 직접설정일 때만 보이는 좌표·범위 (처음에는 고른 장소의 @이동 좌표가 들어간다)
            var xLabel = new Label { Text = "X", Location = new Point(8, 75), AutoSize = true };
            eventXInput = new NumericUpDown { Location = new Point(24, 71), Size = new Size(56, 21), Minimum = 0, Maximum = 999, TextAlign = HorizontalAlignment.Right };
            var yLabel = new Label { Text = "Y", Location = new Point(88, 75), AutoSize = true };
            eventYInput = new NumericUpDown { Location = new Point(104, 71), Size = new Size(56, 21), Minimum = 0, Maximum = 999, TextAlign = HorizontalAlignment.Right };
            var rangeLabel = new Label { Text = "범위", Location = new Point(170, 75), AutoSize = true };
            eventRangeInput = new NumericUpDown { Location = new Point(204, 71), Size = new Size(46, 21), Minimum = 0, Maximum = 30, Value = 3, TextAlign = HorizontalAlignment.Right };
            eventCustomControls = new Control[] { xLabel, eventXInput, yLabel, eventYInput, rangeLabel, eventRangeInput };
            page.Controls.AddRange(eventCustomControls);

            eventAnnounceCheckBox = new CheckBox { Text = "외치기로 알림", Location = new Point(8, 102), AutoSize = true, Checked = true };
            page.Controls.Add(eventAnnounceCheckBox);

            eventLogTextBox = new TextBox
            {
                Location = new Point(8, 128),
                Size = new Size(538, 170),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical
            };
            page.Controls.Add(eventLogTextBox);

            EventHandler modeChanged = (s, e) =>
            {
                foreach (var c in eventCustomControls)
                    c.Visible = eventCustomRadio.Checked;
            };
            eventRandomRadio.CheckedChanged += modeChanged;
            eventCustomRadio.CheckedChanged += modeChanged;
            eventVillageComboBox.SelectedIndexChanged += (s, e) => FillEventPlaces();
            // 콘솔 화면은 서버가 DB(GotoCmd)를 읽기 전에 만들어지므로, 탭을 열거나 목록을 펼칠 때 비어 있으면 다시 채운다.
            page.Enter += (s, e) => { if (eventPlaceComboBox.Items.Count == 0) FillEventPlaces(); };
            eventPlaceComboBox.DropDown += (s, e) => { if (eventPlaceComboBox.Items.Count == 0) FillEventPlaces(); };
            eventPlaceComboBox.SelectedIndexChanged += (s, e) =>
            {
                var g = eventPlaceComboBox.SelectedItem as EventPlaceItem;
                if (g == null) return;
                eventXInput.Value = Math.Min(eventXInput.Maximum, g.Info.Loc.X);
                eventYInput.Value = Math.Min(eventYInput.Maximum, g.Info.Loc.Y);
            };
            eventVillageComboBox.SelectedIndex = 0;
            modeChanged(null, null);

            tabControl1.Controls.Add(page);
        }

        private class EventPlaceItem
        {
            public LKCamelot.script.map.GotoInfo Info;
            public override string ToString() { return Info.GoName; }
        }

        /// <summary>고른 마을의 @이동 장소를 직접설정 목록에 채운다. (서버가 GotoCmd를 읽기 전이면 비어 있다)</summary>
        private void FillEventPlaces()
        {
            eventPlaceComboBox.Items.Clear();
            int channel = eventVillageComboBox.SelectedIndex;
            foreach (var g in LKCamelot.script.monster.EventSpawn.GotoPlaces(channel))
                eventPlaceComboBox.Items.Add(new EventPlaceItem { Info = g });
            if (eventPlaceComboBox.Items.Count == 0)
                return;
            // 처음 선택은 "마을" (@이동 마을)
            int village = -1;
            for (int i = 0; i < eventPlaceComboBox.Items.Count; i++)
                if (((EventPlaceItem)eventPlaceComboBox.Items[i]).Info.GoName == "마을")
                    village = i;
            eventPlaceComboBox.SelectedIndex = village >= 0 ? village : 0;
        }

        private void CreateEventMob()
        {
            try
            {
                CreateEventMobCore();
            }
            catch (Exception e)
            {
                // 버튼 처리에서 예외가 빠져나가면 WinForms 예외 창이 뜨고 콘솔 조작이 멈추므로 기록만 남긴다.
                LogEventMob("생성 실패 (예외): " + e.Message);
            }
        }

        private void CreateEventMobCore()
        {
            int channel = eventVillageComboBox.SelectedIndex;
            string mob = eventMobComboBox.SelectedItem as string;
            if (channel < 0 || mob == null)
                return;
            if (eventPlaceComboBox.Items.Count == 0)
                FillEventPlaces();      // 탭을 만들 때 아직 GotoCmd를 읽지 않았던 경우

            var item = eventPlaceComboBox.SelectedItem as EventPlaceItem;
            if (item == null)
            {
                LogEventMob(string.Format("생성 실패 ({0}): @이동 장소를 찾지 못했습니다. (DB GotoCmd 확인)", mob));
                return;
            }
            var place = item.Info;

            // 랜덤: 그 장소의 맵 안 아무 빈 곳 / 직접설정: 넣은 좌표(0이면 @이동 좌표) 주변 범위 안
            int x = 0, y = 0, range = 0;
            if (eventCustomRadio.Checked)
            {
                x = (int)eventXInput.Value;
                y = (int)eventYInput.Value;
                range = (int)eventRangeInput.Value;
                if (x <= 0 || y <= 0)
                {
                    x = place.Loc.X;
                    y = place.Loc.Y;
                }
            }

            LKCamelot.model.Point2D loc;
            string shout;
            string error = LKCamelot.script.monster.EventSpawn.Spawn(mob, channel, place.Map, x, y, range,
                eventAnnounceCheckBox.Checked, place.GoName, out loc, out shout);

            // 성공하면 실제 외치기 문장을 그대로 남긴다. (알림을 끈 경우에는 [알림 안 함]을 붙인다)
            LogEventMob(error != null
                ? string.Format("생성 실패 (@이동 {0}, {1}): {2}", place.GoName, mob, error)
                : (eventAnnounceCheckBox.Checked ? shout : "[알림 안 함] " + shout));
        }

        private void LogEventMob(string message)
        {
            eventLogTextBox.AppendText(string.Format("[{0}] {1}" + Environment.NewLine, DateTime.Now.ToString("HH:mm:ss"), message));
            this.EnqueueCmdChat("[서버창] " + message);     // CmdChat 탭과 로그 파일에도 남긴다
        }
        #endregion

        #region 배율 탭 (운영자가 게임에 접속하지 않고 배율·이웃해제 이벤트를 걸고 끝내는 화면)
        private class RateRow
        {
            public string Label;         // 화면에 보이는 이름
            public string Name;          // 공지에 쓰는 이름
            public float[] Setting;
            public decimal MaxRate;
            public Label Status;         // 현재 배율과 남은 시간
            public Button Stop;

            public override string ToString() { return Label; }
        }

        private readonly List<RateRow> rateRows = new List<RateRow>();
        // 이웃해제 이벤트. 배율이 없어 Setting이 null이고, rateRows와 따로 처리한다.
        private readonly RateRow neighborRow = new RateRow { Label = "이웃해제", Name = "이웃해제" };
        private ComboBox rateKindComboBox;
        private NumericUpDown rateValueInput;
        private NumericUpDown rateHoursInput;
        private NumericUpDown rateMinutesInput;

        /// <summary>분을 "66:00"(시:분) 형식으로 바꾼다.</summary>
        private static string FormatHourMinute(long minutes)
        {
            return string.Format("{0}:{1:00}", minutes / 60, minutes % 60);
        }
        private TextBox rateLogTextBox;

        private void BuildRateTab()
        {
            var page = new TabPage("배율");
            page.Padding = new Padding(3);
            page.UseVisualStyleBackColor = true;

            rateRows.Add(new RateRow { Label = "경험치", Name = "경험치", Setting = Settings.XPrate, MaxRate = 1000 });
            rateRows.Add(new RateRow { Label = "골드", Name = "골드", Setting = Settings.GOLDRate, MaxRate = 1000 });
            rateRows.Add(new RateRow { Label = "드랍", Name = "드랍", Setting = Settings.DropRate, MaxRate = 1000 });
            rateRows.Add(new RateRow { Label = "아발론", Name = "아발론", Setting = Settings.ABALRate, MaxRate = 50 });
            rateRows.Add(new RateRow { Label = "광부", Name = "광부 경험치", Setting = Settings.MinerRate, MaxRate = 1000 });
            rateRows.Add(new RateRow { Label = "대장장이", Name = "대장장이 경험치", Setting = Settings.BSRate, MaxRate = 1000 });

            // 1) 적용: 종류를 고르고 배율·시간을 넣어 한 줄로 적용한다.
            page.Controls.Add(new Label { Text = "종류", Location = new Point(8, 13), AutoSize = true });
            rateKindComboBox = new ComboBox { Location = new Point(42, 9), Size = new Size(110, 20), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var row in rateRows)
                rateKindComboBox.Items.Add(row);
            rateKindComboBox.Items.Add(neighborRow);
            page.Controls.Add(rateKindComboBox);

            page.Controls.Add(new Label { Text = "배율", Location = new Point(170, 13), AutoSize = true });
            rateValueInput = new NumericUpDown
            {
                Location = new Point(204, 9),
                Size = new Size(66, 21),
                DecimalPlaces = 1,
                Increment = 0.5m,
                Minimum = 0.1m,
                Maximum = 1000,
                Value = 2m
            };
            page.Controls.Add(rateValueInput);

            // 시간은 인게임 명령어(#경험치배율 2 66:00)처럼 시:분으로 넣는다.
            page.Controls.Add(new Label { Text = "시간", Location = new Point(288, 13), AutoSize = true });
            rateHoursInput = new NumericUpDown
            {
                Location = new Point(322, 9),
                Size = new Size(56, 21),
                Minimum = 0,
                Maximum = 365 * 24,
                Value = 1,
                TextAlign = HorizontalAlignment.Right
            };
            page.Controls.Add(rateHoursInput);

            page.Controls.Add(new Label { Text = ":", Location = new Point(380, 13), AutoSize = true });
            rateMinutesInput = new NumericUpDown
            {
                Location = new Point(392, 9),
                Size = new Size(44, 21),
                Minimum = 0,
                Maximum = 59,
                Increment = 10,
                Value = 0,
                TextAlign = HorizontalAlignment.Right
            };
            page.Controls.Add(rateMinutesInput);

            var apply = new Button { Text = "적용", Location = new Point(468, 8), Size = new Size(76, 23) };
            apply.Click += (s, e) => ApplyRate();
            page.Controls.Add(apply);

            // 종류마다 배율 상한이 다르다(아발론 50, 나머지 1000).
            rateKindComboBox.SelectedIndexChanged += (s, e) =>
            {
                var row = rateKindComboBox.SelectedItem as RateRow;
                if (row == null) return;
                rateValueInput.Enabled = row != neighborRow;    // 이웃해제는 배율이 없다
                if (row == neighborRow) return;
                if (rateValueInput.Value > row.MaxRate) rateValueInput.Value = row.MaxRate;
                rateValueInput.Maximum = row.MaxRate;
            };
            rateKindComboBox.SelectedIndex = 0;

            // 2) 현재 상태: 종류별 배율과 남은 시간, 진행 중인 것은 종료 버튼으로 바로 끝낸다.
            //    두 줄(열)로 놓는다: 왼쪽은 경험치 계열(경험치·광부·대장장이), 오른쪽은 골드·드랍·아발론.
            var box = new GroupBox { Text = "현재 배율", Location = new Point(8, 40), Size = new Size(538, 155) };
            var statusFont = new Font(this.Font, FontStyle.Bold);
            int[] cellOrder = { 0, 4, 5, 1, 2, 3 };     // rateRows 순번을 화면 칸 순서(왼쪽 열 위→아래, 오른쪽 열 위→아래)로
            for (int i = 0; i < cellOrder.Length; i++)
            {
                var row = rateRows[cellOrder[i]];
                int x = 14 + (i / 3) * 266;
                int y = 24 + (i % 3) * 31;

                box.Controls.Add(new Label { Text = row.Label, Location = new Point(x, y + 4), Size = new Size(62, 16) });

                row.Status = new Label { Text = "-", Location = new Point(x + 66, y + 4), Size = new Size(118, 16), Font = statusFont };
                box.Controls.Add(row.Status);

                row.Stop = new Button { Text = "종료", Location = new Point(x + 188, y), Size = new Size(56, 23), Enabled = false };
                row.Stop.Click += (s, e) => StopRate(row);
                box.Controls.Add(row.Stop);
            }

            // 이웃해제는 왼쪽 열 대장장이 아래에 같은 간격으로 놓는다.
            box.Controls.Add(new Label { Text = neighborRow.Label, Location = new Point(14, 121), Size = new Size(62, 16) });
            neighborRow.Status = new Label { Text = "-", Location = new Point(80, 121), Size = new Size(118, 16), Font = statusFont };
            box.Controls.Add(neighborRow.Status);
            neighborRow.Stop = new Button { Text = "종료", Location = new Point(202, 117), Size = new Size(56, 23), Enabled = false };
            neighborRow.Stop.Click += (s, e) => StopNeighborEvent();
            box.Controls.Add(neighborRow.Stop);
            page.Controls.Add(box);

            // 3) 기록
            rateLogTextBox = new TextBox
            {
                Location = new Point(8, 203),
                Size = new Size(538, 95),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical
            };
            page.Controls.Add(rateLogTextBox);

            tabControl1.Controls.Add(page);
        }

        private void ApplyRate()
        {
            var row = rateKindComboBox.SelectedItem as RateRow;
            if (row == null)
                return;

            float rate = (float)rateValueInput.Value;
            long minutes = (long)rateHoursInput.Value * 60 + (long)rateMinutesInput.Value;
            if (minutes <= 0)
            {
                rateLogTextBox.AppendText("시간을 1분 이상으로 입력하세요." + Environment.NewLine);
                return;
            }

            long duration = minutes * Settings.Minute;
            if (row == neighborRow)
            {
                model.NeighborEvent.Start(duration);
                LogRate(string.Format("이웃해제 이벤트, {0} 적용", FormatHourMinute(minutes)));
                UpdateRateTab();
                return;
            }

            if (row.Setting == Settings.XPrate)
                Settings.StartXPRateEvent(rate, duration);
            else
                Settings.StartRateEvent(row.Setting, rate, duration, row.Name);

            LogRate(string.Format("{0} 배율 x{1:0.##}, {2} 적용", row.Name, rate, FormatHourMinute(minutes)));
            UpdateRateTab();
        }

        private void StopRate(RateRow row)
        {
            if (row.Setting[1] == 0)
                return;

            if (Settings.StopRateEvent(row.Setting, row.Name))
                LogRate(row.Name + " 배율 종료");
            UpdateRateTab();
        }

        private void StopNeighborEvent()
        {
            if (model.NeighborEvent.Stop())
                LogRate("이웃해제 이벤트 종료");
            UpdateRateTab();
        }

        private void LogRate(string message)
        {
            rateLogTextBox.AppendText(string.Format("[{0}] {1}" + Environment.NewLine, DateTime.Now.ToString("HH:mm:ss"), message));
            this.EnqueueCmdChat("[서버창] " + message);     // CmdChat 탭과 로그 파일에도 남긴다
        }

        private void UpdateRateTab()
        {
            long now = Server.tickcount.ElapsedMilliseconds;
            foreach (var row in rateRows)
            {
                float expiresAt = row.Setting[1];
                bool running = expiresAt != 0 && expiresAt > now;
                string text = running
                    ? string.Format("x{0:0.##}  (남은 {1})", row.Setting[0], FormatHourMinute((long)Math.Ceiling((expiresAt - now) / Settings.Minute)))
                    : string.Format("x{0:0.##}", row.Setting[0]);
                ShowRateStatus(row, running, text);
            }

            bool released = model.NeighborEvent.Running;
            ShowRateStatus(neighborRow, released, released
                ? string.Format("(남은 {0})", FormatHourMinute(model.NeighborEvent.RemainingMinutes))
                : "꺼짐");

            // 보안확인으로 접속이 끊긴 유저와 시간 종료를 기록에 남긴다.
            string message;
            while (model.NeighborEvent.Log.TryDequeue(out message))
                LogRate(message);
        }

        private static void ShowRateStatus(RateRow row, bool running, string text)
        {
            Color color = running ? Color.RoyalBlue : SystemColors.GrayText;

            if (row.Status.Text != text)
                row.Status.Text = text;
            if (row.Status.ForeColor != color)
                row.Status.ForeColor = color;
            if (row.Stop.Enabled != running)
                row.Stop.Enabled = running;
        }
        #endregion

        private static readonly ConcurrentQueue<string> ChatLog = new ConcurrentQueue<string>();
        private static readonly ConcurrentQueue<string> BubbleChatLog = new ConcurrentQueue<string>();
        private static readonly ConcurrentQueue<string> GuildChatLog = new ConcurrentQueue<string>();
        private static readonly ConcurrentQueue<string> WispChatLog = new ConcurrentQueue<string>();
        private static readonly ConcurrentQueue<string> CmdChatLog = new ConcurrentQueue<string>();

        private static readonly ConcurrentQueue<string> CmdGlobalLog = new ConcurrentQueue<string>();

        private void textBox2_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (textBox2.Text == string.Empty)
                return;

            switch (e.KeyChar)
            {
                case (char)Keys.Enter:
                    {
                        if (textBox2.Text[0] == '#')
                        {

                        }
                        else if (textBox2.Text[0] == '/')
                        {
                            string[] line = textBox2.Text.Split(' ');
                            var player = model.PlayerHandler.getSingleton().Total.Where(xe => xe.Value.loggedIn && xe.Value.Name == line[0].Remove(0, 1).ToUpper()).FirstOrDefault();
                            if (player.Value != null)
                            {
                                this.EnqueueWispChat(textBox2.Text);

                                string message = textBox2.Text.Remove(0, line[0].Length);
                                player.Value.client.SendPacket(new model.UpdateChatBox(0x94, 0x52, 1, "<서버운영자> : " + message).Compile());
                            }
                        }
                        else
                        {
                            this.EnqueueChat(textBox2.Text);
                            LKCamelot.model.World.SendToAll(new model.QueDele("all", new LKCamelot.model.UpdateChatBox(0xff, 0x7e, 15461, textBox2.Text).Compile()));
                        }
                        textBox2.Clear();
                        break;
                    }
            }
        }
        public void EnqueueCmdChat(string msg)
        {
            if (CmdChatLog.Count < 100)
            {
                //SocketHandler.SendMsg(msg);
                CmdChatLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, DateTime.Now, msg));
            }
        }
        public void EnqueueWispChat(string msg)
        {
            if (WispChatLog.Count < 100)
            {
                if (SocketHandler.ISGM)
                    SocketHandler.SendMsg(msg + "\r\n");
                WispChatLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, DateTime.Now, msg));
            }
        }

        public void EnqueueGuildChat(string msg)
        {
            if (GuildChatLog.Count < 100)
            {
                if (SocketHandler.ISGM)
                    SocketHandler.SendMsg(msg + "\r\n");
                GuildChatLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, DateTime.Now, msg));
            }
        }
        public void EnqueueBubbleChat(string msg)
        {
            if (BubbleChatLog.Count < 100)
            {
                if (SocketHandler.ISGM)
                    SocketHandler.SendMsg(msg + "\r\n");
                BubbleChatLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, DateTime.Now, msg));
            }
        }
        public void EnqueueChat(string msg)
        {
            if (ChatLog.Count < 100)
            {
                if (SocketHandler.ISGM)
                    SocketHandler.SendMsg(msg + "\r\n");
                ChatLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, DateTime.Now, msg));
            }
        }
        public void EnqueueGlobalChat(string msg)
        {
            if (CmdChatLog.Count < 100)
            {
                if (SocketHandler.ISGM)
                    SocketHandler.SendMsg(msg + "\r\n");
                CmdGlobalLog.Enqueue(String.Format("[{0}]: {1}" + Environment.NewLine, "GM", msg));
            }
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            int count = 0;
            int Alive = 0;

            if (model.World.NewMonsters != null && model.World.NewMonsters.Count() == Settings.VillageName.Count)
            {
                for (int i = 0; i < Settings.VillageName.Count; i++)
                    count += model.World.NewMonsters[i].Count();
                for (int i = 0; i < Settings.VillageName.Count; i++)
                    Alive += model.World.NewMonsters[i].Where(xe => xe.Value.Alive).Count();
            }
            MonsterCountLabel.Text = Alive.ToString() + " / " + count.ToString();

            GuildCountLabel.Text = "" + model.World.NewGuilds.Count();
            PlayerCountLabel.Text = Server.playerHandler.Total.Where(xe=>xe.Value.loggedIn).Count().ToString() + " / " + Server.playerHandler.Total.Count().ToString();
            VilageCountLabel.Text = Settings.VillageName.Count().ToString();
            GMLabel.Text = Server.playerHandler.Total.Where(xe => xe.Value.loggedIn && Settings.GMS.Contains(xe.Key)).Count() +" / " + Settings.GMS.Count();

            int Day = (int)(Server.tickcount.ElapsedMilliseconds / Settings.Day);
            int Hour = (int)((Server.tickcount.ElapsedMilliseconds%Settings.Day) / Settings.Hour);
            int Min = (int)(((Server.tickcount.ElapsedMilliseconds%Settings.Day) % Settings.Hour) / Settings.Minute);
            int Sec = (int)((((Server.tickcount.ElapsedMilliseconds % Settings.Day) % Settings.Hour)  % Settings.Minute) / Settings.Second);

            Time.Text = Day + "일 " + Hour +"시 " + Min + "분 " +Sec  + "초";

            UpdateRateTab();
            
            while (!ChatLog.IsEmpty)
            {
                string message;

                if (!ChatLog.TryDequeue(out message)) continue;

                ChatLogTextBox.AppendText(message);
                this.CreateLog("_Log_Chat.txt", message);
            }
            while (!WispChatLog.IsEmpty)
            {
                string message;

                if (!WispChatLog.TryDequeue(out message)) continue;

                WispChatLogTextBox.AppendText(message);
                this.CreateLog("_Log_WispChat.txt", message);
            }
            while (!BubbleChatLog.IsEmpty)
            {
                string message;

                if (!BubbleChatLog.TryDequeue(out message)) continue;

                BubbleChatLogTextBox.AppendText(message);
                this.CreateLog("_Log_BubbleChat.txt", message);
            }
            while (!GuildChatLog.IsEmpty)
            {
                string message;

                if (!GuildChatLog.TryDequeue(out message)) continue;

                GuildChatLogTextBox.AppendText(message);
                this.CreateLog("_Log_GuildChat.txt", message);
            }
            while (!CmdChatLog.IsEmpty)
            {
                string message;

                if (!CmdChatLog.TryDequeue(out message)) continue;

                CommandtextBox.AppendText(message);
                this.CreateLog("_Log_CmdChat.txt", message);
            }
            while (!CmdGlobalLog.IsEmpty)
            {
                string message;

                if (!CmdGlobalLog.TryDequeue(out message)) continue;

                ChatLogTextBox.AppendText(message);

                LKCamelot.model.World.SendToAll(new model.QueDele("all", new LKCamelot.model.UpdateChatBox(0xff, 0x7e, 15461, message).Compile()));

               // this.CreateLog("_Log_GlobalChat.txt", message);
            }
        }


        private object writer = new object();
        public void CreateLog(string fileName, string message)
        {
            lock (writer)
            {
                string path = Settings.LogPath + DateTime.Now.ToString("yyyyMMdd") + "\\";
                if (!Directory.Exists(path))
                    Directory.CreateDirectory(path);

                System.IO.StreamWriter sr = new System.IO.StreamWriter(path + DateTime.Now.ToString("yyyyMMdd") + fileName, true);
                sr.Write(message);
                sr.Close(); sr.Dispose();
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            model.World.SaveAll();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            this.Text = Settings.Version;
            timer1.Start();

            //IPLabel.Text = Settings.ServerIPAddress;
            IPLabel.Text = string.Format("{0} ({1})", Settings.ServerIPAddress, Dns.GetHostByName(Dns.GetHostName()).AddressList[0].ToString());
            PortLabel.Text = Settings.ServerPort.ToString();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
        }
    }
}
