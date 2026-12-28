// LKRestore: 저장 시점 하나를 골라 캐릭터·아이템·거래소·길드 파일을 한 묶음으로 되돌린다. 서버 프로젝트와 무관한 단독 실행 파일이다.
// 빌드: 같은 폴더의 build.bat
//
// 일부 파일만 되돌리면 같은 아이템이 인벤토리와 거래소에 함께 남아 복사되므로, 파일을 골라서 되돌리는 기능은 일부러 넣지 않았다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LKTools;

namespace LKRestore
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    enum State { Ok, Warn, Bad }

    /// <summary>한 시점의 파일 묶음. 백업 하나, 또는 지금 저장 폴더.</summary>
    class Snapshot
    {
        public DateTime Time;               // 이 내용이 저장된 시각
        public DateTime Stamp;              // 백업한 시각(파일 이름)
        public string Kind;
        public Dictionary<string, string> Paths = new Dictionary<string, string>();     // 저장 파일 이름 → 실제 경로
        public string[] Set;                // 묶음 정보 줄. 예전 백업은 null
        public State State = State.Ok;
        public List<string> Notes = new List<string>();
        public int Characters, Items, Guilds, Hostiles, MaxChar;
        public int Market = -1;             // -1 = 거래소 파일이 없음
        public decimal Proceeds;

        public bool Old { get { return Set == null; } }

        void Add(State state, string note)
        {
            if (state > State) State = state;
            Notes.Add(note);
        }

        static IEnumerable<string> Lines(byte[] data)
        {
            using (var reader = new StreamReader(new MemoryStream(data), Encoding.UTF8))
                for (string line; (line = reader.ReadLine()) != null; )
                    if (line.Trim().Length > 0)
                        yield return line;
        }

        /// <summary>
        /// 파일을 읽어 세고 검사한다. 읽은 내용을 돌려주므로, 복구할 때는 검사한 바로 그 내용을 쓴다.
        /// marketStart: 거래소가 들어간 첫 백업 시각. 그 뒤의 백업에 거래소 파일이 없으면 유실이다.
        /// </summary>
        public Dictionary<string, byte[]> Check(DateTime marketStart)
        {
            State = State.Ok;
            Notes.Clear();
            Characters = Items = Guilds = Hostiles = MaxChar = 0;
            Market = -1;
            Proceeds = 0;

            var data = new Dictionary<string, byte[]>();
            foreach (var path in Paths)
            {
                try { if (File.Exists(path.Value)) data[path.Key] = File.ReadAllBytes(path.Value); }
                catch (Exception e) { Add(State.Bad, path.Key + " 파일을 읽지 못했습니다. " + e.Message); }
            }

            if (Set != null)
            {
                if (Set.LastOrDefault() != "end")
                    Add(State.Bad, "묶음 정보 파일이 끝까지 써지지 않았습니다.");
                foreach (string line in Set.Where(x => x.StartsWith("file=")))
                {
                    string[] c = line.Substring(5).Split(',');
                    byte[] bytes;
                    if (!data.TryGetValue(c[0], out bytes))
                        Add(State.Bad, c[0] + " 파일이 없습니다. 파일 목록에는 있으므로 유실된 것입니다.");
                    else if (c.Length < 3 || SaveSet.Hash(bytes) != c[2])
                        Add(State.Bad, c[0] + " 파일이 백업할 때와 다릅니다. 백업 뒤에 바뀌었거나 다른 시점의 파일입니다.");
                }
            }
            else if (Kind != "현재")
                Add(State.Warn, "묶음 정보가 없는 백업입니다. 시각이 가장 가까운 파일끼리 짝지었습니다.");

            foreach (string name in new[] { SaveSet.PlayerFile, SaveSet.ItemFile })
                if (!data.ContainsKey(name) && !Notes.Any(x => x.StartsWith(name)))
                    Add(State.Bad, name + " 파일이 없습니다.");

            var owner = new Dictionary<string, string>();       // 아이템 시리얼 → 들어 있는 파일
            Action<string, string> item = (serial, where) =>
            {
                string first;
                if (!owner.TryGetValue(serial, out first)) owner[serial] = where;
                else if (!Notes.Any(x => x.StartsWith("같은 아이템")))
                    Add(State.Bad, string.Format("같은 아이템이 두 번 있습니다. (시리얼 {0}, {1})", serial, first == where ? where : first + "과 " + where));
            };

            byte[] file;
            if (data.TryGetValue(SaveSet.PlayerFile, out file))
                foreach (string line in Lines(file))
                {
                    int serial;
                    Characters++;
                    if (int.TryParse(line.Split(',')[0], out serial)) MaxChar = Math.Max(MaxChar, serial);
                }
            if (Characters == 0 && data.ContainsKey(SaveSet.PlayerFile))
                Add(State.Warn, "캐릭터가 한 명도 없습니다.");
            if (data.TryGetValue(SaveSet.ItemFile, out file))
                foreach (string line in Lines(file))
                {
                    Items++;
                    item(line.Split(',')[0].Trim(), "아이템 파일");
                }
            if (data.TryGetValue(SaveSet.MarketFile, out file))
            {
                Market = 0;
                foreach (string line in Lines(file))
                {
                    string[] c = line.Split(',');
                    decimal gold;
                    if (c[0] == "L" && c.Length > 1) { Market++; item(c[1].Trim(), "거래소 파일"); }
                    else if (c[0] == "P" && c.Length > 3 && decimal.TryParse(c[3], out gold)) Proceeds += gold;
                }
            }
            else if (Kind != "현재" && !Notes.Any(x => x.StartsWith(SaveSet.MarketFile)))
            {
                if ((Set != null && SaveSet.Get(Set, "market") == "1") || Stamp >= marketStart)
                    Add(State.Bad, "거래소 파일이 없습니다. 거래소를 쓰던 때의 백업이므로 유실된 것입니다.");
                else
                    Add(State.Warn, "거래소가 생기기 전의 백업입니다. 거래소는 빈 상태로 복구됩니다.");
            }
            if (data.TryGetValue(SaveSet.GuildFile, out file)) Guilds = Lines(file).Count();
            else if (Kind != "현재" && !Notes.Any(x => x.StartsWith(SaveSet.GuildFile)))
                Add(State.Warn, "길드 파일이 없습니다. 길드는 빈 상태로 복구됩니다.");
            if (data.TryGetValue(SaveSet.HostileFile, out file)) Hostiles = Lines(file).Count();
            return data;
        }
    }

    static class Store
    {
        const string DayFormat = "yyyyMMdd";

        public static List<string> Days(string folder)
        {
            string root = Path.Combine(folder, "backup");
            DateTime d;
            if (!Directory.Exists(root)) return new List<string>();
            return Directory.GetDirectories(root).Select(Path.GetFileName)
                .Where(x => DateTime.TryParseExact(x, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                .OrderByDescending(x => x).ToList();
        }

        /// <summary>
        /// 거래소가 있는 서버가 만든 첫 백업 시각. 없으면 MaxValue.
        /// 복구 툴과 CharEditor는 이전 서버에서도 쓸 수 있으므로, 두 프로그램이 만든 백업은 보지 않고 서버의 자동 백업만 본다.
        /// </summary>
        public static DateTime MarketStart(string folder)
        {
            foreach (string day in Days(folder).AsEnumerable().Reverse())
                foreach (var file in Stamps(folder, day, "Set", SaveSet.SetFile).OrderBy(x => x.Key))
                {
                    string[] set = File.ReadAllLines(file.Value);
                    if (SaveSet.Get(set, "market") == "1" && SaveSet.Get(set, "kind") == "자동")
                        return file.Key;
                }
            return DateTime.MaxValue;
        }

        // backup\날짜\폴더\이름-HHmmss.txt → (시각, 경로)
        static List<KeyValuePair<DateTime, string>> Stamps(string folder, string day, string dir, string file)
        {
            var result = new List<KeyValuePair<DateTime, string>>();
            string path = Path.Combine(folder, "backup", day, dir), prefix = Path.GetFileNameWithoutExtension(file) + "-";
            if (!Directory.Exists(path)) return result;
            foreach (string f in Directory.GetFiles(path, prefix + "*.txt"))
            {
                DateTime t;
                if (DateTime.TryParseExact(day + Path.GetFileNameWithoutExtension(f).Substring(prefix.Length), DayFormat + "HHmmss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                    result.Add(new KeyValuePair<DateTime, string>(t, f));
            }
            return result;
        }

        /// <summary>하루치 백업 목록. (내용은 아직 읽지 않는다)</summary>
        public static List<Snapshot> List(string folder, string day, DateTime marketStart)
        {
            var result = new List<Snapshot>();
            var files = SaveSet.Files.ToDictionary(x => x.Key, x => Stamps(folder, day, x.Value, x.Key));
            foreach (var set in Stamps(folder, day, "Set", SaveSet.SetFile))
            {
                var snap = new Snapshot { Time = set.Key, Stamp = set.Key, Set = File.ReadAllLines(set.Value) };
                DateTime saved;
                if (DateTime.TryParse(SaveSet.Get(snap.Set, "time"), CultureInfo.InvariantCulture, DateTimeStyles.None, out saved)) snap.Time = saved;
                string kind = SaveSet.Get(snap.Set, "kind");
                snap.Kind = kind == "자동" || kind == null ? "자동 저장" : kind;
                foreach (var f in files)
                    foreach (var x in f.Value.Where(x => x.Key == set.Key).ToList())
                    {
                        snap.Paths[f.Key] = x.Value;
                        f.Value.Remove(x);
                    }
                result.Add(snap);
            }
            // 묶음 정보가 없는 예전 백업: 파일마다 시각을 따로 찍어 조금씩 어긋나 있다. 10초 안에서 가장 가까운 것끼리 짝짓는다.
            // 거래소가 들어간 뒤의 백업은 모든 파일의 시각이 같으므로, 정확히 같은 것만 짝짓는다. (다른 시점의 거래소 파일이 섞이면 복사된다)
            foreach (var player in files[SaveSet.PlayerFile])
            {
                // 이전 서버는 저장하기 직전의 파일을 복사했으므로, 내용이 저장된 때는 이름의 시각이 아니라 파일의 수정 시각이다.
                DateTime written = File.GetLastWriteTime(player.Value);
                var snap = new Snapshot { Time = written < player.Key ? written : player.Key, Stamp = player.Key, Kind = "예전 백업" };
                int within = player.Key >= marketStart ? 0 : 10;
                foreach (var f in files)
                {
                    var near = f.Value.Where(x => Math.Abs((x.Key - player.Key).TotalSeconds) <= within)
                        .OrderBy(x => Math.Abs((x.Key - player.Key).TotalSeconds)).ToList();
                    if (near.Count > 0) snap.Paths[f.Key] = near[0].Value;
                }
                result.Add(snap);
            }
            return result.OrderByDescending(x => x.Time).ToList();
        }

        public static Snapshot Current(string folder)
        {
            var snap = new Snapshot { Kind = "현재" };
            foreach (var f in SaveSet.Files)
                snap.Paths[f.Key] = Path.Combine(folder, f.Key);
            string player = Path.Combine(folder, SaveSet.PlayerFile);
            snap.Time = File.Exists(player) ? File.GetLastWriteTime(player) : DateTime.Now;
            snap.Check(DateTime.MaxValue);
            return snap;
        }

        /// <summary>고른 시점으로 되돌린다. 지금 상태는 먼저 한 묶음으로 백업한다. 실패하면 모두 원래대로 두고 예외를 던진다.</summary>
        public static void Restore(string folder, Snapshot snap)
        {
            var data = snap.Check(MarketStart(folder));
            if (snap.State == State.Bad)
                throw new InvalidOperationException(string.Join("\n", snap.Notes));
            foreach (var f in SaveSet.Files)
                if (!data.ContainsKey(f.Key))
                    data[f.Key] = new byte[0];      // 그때 없던 파일은 비운다. 지금 거래소 파일을 남겨 두면 아이템이 복사된다

            SaveSet.Finish(folder);
            var current = Current(folder);
            int lastChar = new[] { current.MaxChar, snap.MaxChar, snap.Set == null ? 0 : SaveSet.LastChar(snap.Set) }.Max();
            var originals = SaveSet.Backup(folder, "복구 직전 백업");
            SaveSet.Commit(folder, data, lastChar, originals);

            foreach (var f in data)
                if (SaveSet.Hash(File.ReadAllBytes(Path.Combine(folder, f.Key))) != SaveSet.Hash(f.Value))
                    throw new IOException(f.Key + " 파일이 바꾼 내용과 다릅니다. 서버를 켜지 말고 다시 복구하세요.");
        }

        public static bool ServerRunning()
        {
            var list = Process.GetProcessesByName("LKCamelot");
            foreach (var p in list) p.Dispose();
            return list.Length > 0;
        }
    }

    class MainForm : Form
    {
        const string AllDays = "전체";
        static readonly Color Good = Color.FromArgb(29, 107, 42), Caution = Color.FromArgb(138, 90, 0), Error = Color.FromArgb(179, 38, 30);

        TextBox txtFolder;
        Label lblServer, lblMessage;
        ComboBox cboDay;
        CheckBox chkGood;
        DataGridView gridList, gridFiles, gridCompare;
        Button btnRestore;
        readonly Timer timer = new Timer { Interval = 2000 };

        List<Snapshot> snaps = new List<Snapshot>();
        Snapshot current;
        DateTime marketStart = DateTime.MaxValue;
        bool filling;
        int loadNo;

        public MainForm()
        {
            Text = "LKRestore - 저장 시점 복구";
            Font = new Font("맑은 고딕", 9f);
            ClientSize = new Size(960, 680);
            MinimumSize = new Size(860, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();

            string[] args = Environment.GetCommandLineArgs();
            txtFolder.Text = args.Length > 1 ? args[1]
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "LKDB");
            Shown += delegate { Reload(); };
            timer.Tick += delegate { UpdateServer(); };
            timer.Start();
            FormClosed += delegate { loadNo++; timer.Dispose(); };
        }

        #region 화면 구성
        void BuildUi()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(10) };
            foreach (var h in new[] { 34f, 32f, 34f, 0f, 200f, 66f, 40f })
                root.RowStyles.Add(h > 0 ? new RowStyle(SizeType.Absolute, h) : new RowStyle(SizeType.Percent, 100));

            var bar = new Panel { Dock = DockStyle.Fill };
            txtFolder = new TextBox { Left = 66, Top = 4, Width = 690, ReadOnly = true, Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top };
            var btnBrowse = new Button { Text = "찾기...", Left = 762, Top = 3, Width = 70, Anchor = AnchorStyles.Right | AnchorStyles.Top };
            var btnReload = new Button { Text = "새로 읽기", Left = 838, Top = 3, Width = 84, Anchor = AnchorStyles.Right | AnchorStyles.Top };
            bar.Size = new Size(940, 34);
            btnBrowse.Click += delegate
            {
                using (var dlg = new FolderBrowserDialog { Description = "worldsavePl.txt 파일이 있는 폴더를 선택하세요." })
                {
                    if (Directory.Exists(txtFolder.Text)) dlg.SelectedPath = txtFolder.Text;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    txtFolder.Text = dlg.SelectedPath;
                    Reload();
                }
            };
            btnReload.Click += delegate { Reload(); };
            bar.Controls.AddRange(new Control[] { new Label { Text = "저장 폴더", Left = 0, Top = 8, AutoSize = true }, txtFolder, btnBrowse, btnReload });

            lblServer = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6, 0, 0, 0) };

            var filter = new Panel { Dock = DockStyle.Fill };
            cboDay = new ComboBox { Left = 66, Top = 5, Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
            chkGood = new CheckBox { Text = "복구할 수 있는 것만 보기", Left = 212, Top = 7, AutoSize = true };
            cboDay.SelectedIndexChanged += delegate { if (!filling) LoadDay(); };
            chkGood.CheckedChanged += delegate { FillList(); };
            filter.Controls.AddRange(new Control[] { new Label { Text = "날짜", Left = 0, Top = 9, AutoSize = true }, cboDay, chkGood });

            gridList = NewGrid(true, "저장 시점:200", "종류:180", "캐릭터:110:n", "아이템:110:n", "상태:0");
            gridList.SelectionChanged += delegate { if (!filling) ShowSelected(); };

            var two = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 8, 0, 0) };
            two.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            two.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            gridFiles = NewGrid(false, "항목:170", "내용:80:n", "상태:0");
            gridCompare = NewGrid(false, "항목:180", "지금:95:n", "복구 후:95:n", "차이:0:n");
            two.Controls.Add(Box("복구할 파일 (항상 모두 함께)", gridFiles), 0, 0);
            two.Controls.Add(Box("지금과 비교", gridCompare), 1, 0);

            lblMessage = new Label { Dock = DockStyle.Fill, Padding = new Padding(2, 8, 0, 0) };

            var act = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnClose = new Button { Text = "닫기", Width = 90, Height = 30 };
            btnRestore = new Button { Text = "이 시점으로 복구", Width = 150, Height = 30, Enabled = false };
            btnClose.Click += delegate { Close(); };
            btnRestore.Click += delegate { RestoreSelected(); };
            act.Controls.AddRange(new Control[] { btnClose, btnRestore });

            var rows = new Control[] { bar, lblServer, filter, gridList, two, lblMessage, act };
            for (int i = 0; i < rows.Length; i++) root.Controls.Add(rows[i], 0, i);
            Controls.Add(root);
        }

        static GroupBox Box(string title, Control inner)
        {
            var box = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(6, 4, 6, 6) };
            box.Controls.Add(inner);
            return box;
        }

        // 열: "제목:너비[:n]". 너비 0은 남은 자리, n은 오른쪽 정렬
        static DataGridView NewGrid(bool selectable, params string[] columns)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, RowHeadersVisible = false, MultiSelect = false,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                BackgroundColor = SystemColors.Window, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            };
            g.RowTemplate.Height = 23;
            foreach (string c in columns)
            {
                string[] p = c.Split(':');
                var col = new DataGridViewTextBoxColumn { HeaderText = p[0], SortMode = DataGridViewColumnSortMode.NotSortable };
                if (p[1] == "0") col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; else col.Width = int.Parse(p[1]);
                if (p.Length > 2) col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                g.Columns.Add(col);
            }
            if (!selectable)
            {
                g.BorderStyle = BorderStyle.None;
                g.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
                g.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
            }
            return g;
        }
        #endregion

        #region 읽기와 표시
        void Reload()
        {
            UpdateServer();
            string folder = txtFolder.Text;
            string keep = Convert.ToString(cboDay.SelectedItem);
            try
            {
                var days = Days();
                current = Store.Current(folder);
                marketStart = Store.MarketStart(folder);
                filling = true;
                cboDay.Items.Clear();
                foreach (string d in days) cboDay.Items.Add(d);
                if (days.Count > 1) cboDay.Items.Add(AllDays);
                if (keep.Length > 0 && cboDay.Items.Contains(keep)) cboDay.SelectedItem = keep;
                else if (days.Count > 0) cboDay.SelectedIndex = 0;
                filling = false;
                LoadDay();
            }
            catch (Exception e)
            {
                filling = false;
                MessageBox.Show(this, e.Message, "읽기 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        List<string> Days()
        {
            return Store.Days(txtFolder.Text).Select(x => x.Insert(6, "-").Insert(4, "-")).ToList();
        }

        void LoadDay()
        {
            int no = ++loadNo;
            string pick = Convert.ToString(cboDay.SelectedItem);
            snaps = new List<Snapshot>();
            try
            {
                foreach (string day in pick == AllDays ? Days() : pick.Length == 0 ? new List<string>() : new List<string> { pick })
                    snaps.AddRange(Store.List(txtFolder.Text, day.Replace("-", ""), marketStart));
                // 파일이 많으면 오래 걸리므로 화면이 멈추지 않게 하나씩 읽는다. 중간에 다른 날짜를 고르면 그만둔다.
                for (int i = 0; i < snaps.Count; i++)
                {
                    snaps[i].Check(marketStart);
                    if (i % 5 == 4)
                    {
                        Message(string.Format("백업을 읽는 중입니다. ({0}/{1})", i + 1, snaps.Count), Color.Black);
                        Application.DoEvents();
                        if (no != loadNo) return;
                    }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "읽기 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            FillList();
        }

        void FillList()
        {
            var keep = Selected();
            filling = true;
            gridList.Rows.Clear();
            foreach (var s in snaps.Where(x => !chkGood.Checked || x.State != State.Bad))
            {
                int i = gridList.Rows.Add(s.Time.ToString("yyyy-MM-dd HH:mm:ss"), s.Kind, s.Characters.ToString("N0"), s.Items.ToString("N0"),
                    s.State == State.Ok ? "정상" : s.State == State.Warn ? "확인 필요" : "복구 불가");
                gridList.Rows[i].Tag = s;
                gridList.Rows[i].Cells[4].Style.ForeColor = StateColor(s.State);
                if (s == keep) gridList.CurrentCell = gridList.Rows[i].Cells[0];
            }
            filling = false;
            ShowSelected();
        }

        Snapshot Selected()
        {
            return gridList.CurrentRow == null ? null : gridList.CurrentRow.Tag as Snapshot;
        }

        static Color StateColor(State s) { return s == State.Ok ? Good : s == State.Warn ? Caution : Error; }

        void Message(string text, Color color)
        {
            lblMessage.Text = text;
            lblMessage.ForeColor = color;
        }

        static void Row(DataGridView grid, Color color, params string[] cells)
        {
            var row = grid.Rows[grid.Rows.Add(cells)];
            row.Cells[cells.Length - 1].Style.ForeColor = row.Cells[cells.Length - 1].Style.SelectionForeColor = color;
        }

        void CompareRow(string name, decimal now, decimal after, string unit)
        {
            decimal d = after - now;
            Row(gridCompare, d == 0 ? Color.Black : Caution, name, now.ToString("N0") + unit, after.ToString("N0") + unit,
                d == 0 ? "같음" : d.ToString("+#,0;-#,0") + unit);
        }

        void ShowSelected()
        {
            var s = Selected();
            gridFiles.Rows.Clear();
            gridCompare.Rows.Clear();
            UpdateServer();
            if (s == null || current == null)
            {
                Message(snaps.Count == 0 ? "이 폴더에는 백업이 없습니다." : "", Color.Black);
                return;
            }

            Action<string, string, string, string> file = (name, label, count, missing) =>
            {
                bool has = s.Paths.ContainsKey(name) && File.Exists(s.Paths[name]);
                Row(gridFiles, has ? Good : missing == "없음" ? Error : Caution, label, has ? count : "-", has ? "있음" : missing);
            };
            file(SaveSet.PlayerFile, "캐릭터", s.Characters.ToString("N0") + "명", "없음");
            file(SaveSet.ItemFile, "아이템", s.Items.ToString("N0") + "개", "없음");
            file(SaveSet.MarketFile, "거래소, 판매 대금", s.Market.ToString("N0") + "개", s.State == State.Bad ? "없음" : "빈 파일로 만듦");
            file(SaveSet.GuildFile, "길드", s.Guilds.ToString("N0") + "개", "빈 파일로 만듦");
            file(SaveSet.HostileFile, "길드 적대", s.Hostiles.ToString("N0") + "건", "빈 파일로 만듦");
            Row(gridFiles, Color.Black, "마지막 캐릭터 번호", "", "되돌리지 않음");

            CompareRow("캐릭터", current.Characters, s.Characters, "");
            CompareRow("아이템", current.Items, s.Items, "");
            CompareRow("거래소 물건", Math.Max(0, current.Market), Math.Max(0, s.Market), "");
            CompareRow("안 찾은 판매 대금", current.Proceeds, s.Proceeds, "원");
            var lost = current.Time - s.Time;
            Row(gridCompare, Caution, "사라지는 시간", "", "", lost.TotalMinutes < 1 ? "없음"
                : lost.TotalDays >= 1 ? string.Format("{0}일 {1}시간", (int)lost.TotalDays, lost.Hours)
                : lost.TotalHours >= 1 ? string.Format("{0}시간 {1}분", (int)lost.TotalHours, lost.Minutes) : lost.Minutes + "분");

            string text = s.Notes.Count > 0 ? string.Join("\n", s.Notes) : "검사를 통과했습니다. 모든 파일이 같은 시점이고, 겹치는 아이템이 없습니다.";
            Message(text, StateColor(s.State));
        }

        void UpdateServer()
        {
            bool on = Store.ServerRunning();
            bool half = !on && Directory.Exists(txtFolder.Text) && SaveSet.Unfinished(txtFolder.Text);
            lblServer.Text = on ? "서버가 켜져 있습니다. 복구하려면 먼저 서버를 끄세요."
                : "서버가 꺼져 있습니다. 복구할 수 있습니다." + (half ? " (마지막 저장이 중간에 끊겨, 복구하기 전에 먼저 마무리합니다)" : "");
            lblServer.BackColor = on ? Color.FromArgb(253, 226, 224) : Color.FromArgb(227, 243, 227);
            var s = Selected();
            btnRestore.Enabled = !on && s != null && s.State != State.Bad;
        }
        #endregion

        void RestoreSelected()
        {
            var s = Selected();
            if (s == null || s.State == State.Bad) return;

            string text = s.Time.ToString("yyyy-MM-dd HH:mm:ss") + " 시점으로 복구합니다.\n\n이 시점 이후의 사냥, 거래, 캐릭터 생성은 모두 사라집니다.\n"
                + (s.Market < 0 ? string.Format("거래소 물건 {0:N0}개와 유저가 아직 안 찾은 판매 대금 {1:N0}원도 사라집니다.\n", Math.Max(0, current.Market), current.Proceeds) : "")
                + (s.State == State.Warn ? "\n확인 필요: " + string.Join("\n", s.Notes) + "\n" : "")
                + "\n지금 상태는 자동으로 백업하므로 다시 돌아올 수 있습니다.\n계속할까요?";
            if (MessageBox.Show(this, text, "복구 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            if (Store.ServerRunning())
            {
                UpdateServer();
                MessageBox.Show(this, "그사이 서버가 켜졌습니다. 서버를 끈 뒤 다시 하세요.", "복구 안 함", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                Store.Restore(txtFolder.Text, s);
                Cursor = Cursors.Default;
                MessageBox.Show(this, s.Time.ToString("yyyy-MM-dd HH:mm:ss") + " 시점으로 복구했습니다.\n\n파일을 모두 바꿨고, 다시 검사해 이상이 없습니다.\n되돌리려면 오늘 날짜 목록의 \"복구 직전 백업\"을 고르세요.",
                    "복구 완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "복구하지 못했습니다.\n\n" + e.Message, "복구 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Reload();
        }
    }
}
