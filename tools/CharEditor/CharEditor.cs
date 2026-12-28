// 캐릭터 저장 파일(worldsavePl.txt) 편집기. 캐릭터를 삭제하면 길드 파일(worldsaveGuild.txt)과 거래소 파일(worldsaveAi.txt)도 함께 고친다. 서버 프로젝트와 무관한 단독 실행 파일이다.
// 빌드: 같은 폴더의 build.bat
//
// 파일 형식은 서버의 BinarySave.cs(SavePlayers/SaveItems)와 Player.Load를 따른다.
// 서버는 기동할 때만 파일을 읽고 저장할 때마다 메모리 내용으로 덮어쓰므로, 반드시 서버를 끈 상태에서 수정한다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LKTools;

namespace LKCharEditor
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

    enum FieldType { Text, Name, Bool, Number }

    class FieldDef
    {
        public int Index;
        public string Label;
        public FieldType Type;
        public decimal Min, Max;
        public bool ReadOnly;

        public FieldDef(int index, string label, FieldType type, decimal min = 0, decimal max = 0, bool readOnly = false)
        {
            Index = index; Label = label; Type = type; Min = min; Max = max; ReadOnly = readOnly;
        }
    }

    class PlayerRow
    {
        public string[] Cols;
        public bool Editable;       // 39·40컬럼 형식만 수정한다. 그 외(구형 38컬럼 등)는 그대로 보존만 한다.

        public string Get(int index) { return index < Cols.Length ? Cols[index] : ""; }
    }

    class ItemRow
    {
        public string[] Cols;       // 시리얼, 종류, 내구도, 소유자, 슬롯, 단수, 수량
        public string Get(int index) { return index < Cols.Length ? Cols[index] : ""; }
    }

    class MainForm : Form
    {
        const string PlayerFile = "worldsavePl.txt";
        const string ItemFile = "worldsaveIt.txt";
        // 서버 BaseGuild(string[]) 형식: 0 이름, 1 길드맵 사용, 2~6 표지판, 7~12 직책명, 13~ "시리얼-직책번호"(0이 수장)
        const string GuildFile = "worldsaveGuild.txt";
        const string HostileFile = "worldsaveGuildHostile.txt";   // 길드명,상대 길드명,적대여부,시각
        const int GuildMemberStart = 13;
        const int MagicIndex = 34;
        const int ColumnCount = 40;

        // 서버 Player.Load의 40컬럼 형식. 34번(마법)은 마법 탭에서 따로 다룬다.
        static readonly FieldDef[] Fields = new FieldDef[]
        {
            new FieldDef(0,  "시리얼", FieldType.Number, 0, int.MaxValue, true),
            new FieldDef(1,  "이름", FieldType.Name),
            new FieldDef(2,  "비밀번호", FieldType.Text),
            new FieldDef(3,  "직업 (1기사 2검객 4위저드 8샤먼 16평민, +32광부 +64대장장이)", FieldType.Number, 0, 127),
            new FieldDef(4,  "Stage", FieldType.Number, 0, 255),
            new FieldDef(5,  "PK 기록 시간", FieldType.Number, long.MinValue, long.MaxValue),
            new FieldDef(6,  "이웃 벤 (BenNeighbor)", FieldType.Bool),
            new FieldDef(7,  "이웃 설정 (neighbor)", FieldType.Bool),
            new FieldDef(8,  "맵", FieldType.Text),
            new FieldDef(9,  "좌표 X", FieldType.Number, 0, int.MaxValue),
            new FieldDef(10, "좌표 Y", FieldType.Number, 0, int.MaxValue),
            new FieldDef(11, "방향 (Face)", FieldType.Number, 0, 255),
            new FieldDef(12, "힘 (Str)", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(13, "정신 (Men)", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(14, "민첩 (Dex)", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(15, "체력 (Vit)", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(16, "Extra", FieldType.Number, 0, uint.MaxValue),
            new FieldDef(17, "b_Str", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(18, "b_Men", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(19, "b_Dex", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(20, "b_Vit", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(21, "HP", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(22, "현재 HP", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(23, "MP", FieldType.Number, 0, ushort.MaxValue),
            new FieldDef(24, "현재 MP", FieldType.Number, 0, int.MaxValue),
            new FieldDef(25, "레벨", FieldType.Number, 0, short.MaxValue),
            new FieldDef(26, "경험치", FieldType.Number, int.MinValue, int.MaxValue),
            new FieldDef(27, "광부 레벨", FieldType.Number, 0, int.MaxValue),
            new FieldDef(28, "광부 경험치", FieldType.Number, 0, int.MaxValue),
            new FieldDef(29, "대장장이 레벨", FieldType.Number, 0, int.MaxValue),
            new FieldDef(30, "대장장이 경험치", FieldType.Number, 0, int.MaxValue),
            new FieldDef(31, "HelperLevel", FieldType.Number, 0, int.MaxValue),
            new FieldDef(32, "골드", FieldType.Number, 0, ulong.MaxValue),
            new FieldDef(33, "보관 골드", FieldType.Number, 0, long.MaxValue),
            new FieldDef(35, "생성 시각", FieldType.Text),
            new FieldDef(36, "최근 접속 시각", FieldType.Text),
            new FieldDef(37, "IP", FieldType.Text),
            new FieldDef(38, "접속 차단 (Ben)", FieldType.Bool),
            new FieldDef(39, "미분배 턴 (b_Extra)", FieldType.Number, 0, uint.MaxValue),
        };

        List<PlayerRow> players = new List<PlayerRow>();
        List<ItemRow> items = new List<ItemRow>();
        bool itemsLoaded;
        bool playersDirty, itemsDirty;
        DateTime playerFileTime, itemFileTime;
        // 길드 파일은 캐릭터를 삭제할 때만 고친다. (길드원 제외, 수장이면 길드 해산)
        List<string> guildLines = new List<string>(), hostileLines = new List<string>();
        bool guildsLoaded, hostileLoaded, guildsDirty;
        DateTime guildFileTime, hostileFileTime;
        // 거래소 파일은 캐릭터를 삭제하거나 이름을 바꿀 때만 고친다. 서버 Market.ToLines 형식:
        // L,시리얼,종류,내구도,단수,수량,가격,판매자 시리얼,판매자 이름,번호,만료 / P,판매자 시리얼,판매자 이름,금액
        List<string> marketLines = new List<string>();
        bool marketLoaded, marketDirty;
        DateTime marketFileTime;
        PlayerRow current;
        bool loadingDetail;

        TextBox txtFolder, txtSearch;
        DataGridView gridList, gridFields, gridMagic, gridItems;
        ToolStripStatusLabel status;
        Button btnSave, btnDelete;
        Label lblCount;

        public MainForm()
        {
            Text = "캐릭터 DB 편집기";
            Font = new Font("맑은 고딕", 9f);
            Width = 1180; Height = 760;
            StartPosition = FormStartPosition.CenterScreen;
            BuildUi();

            // 기본은 서버와 같은 바탕화면\LKDB. 실행 인자로 다른 폴더를 줄 수 있다.
            string[] args = Environment.GetCommandLineArgs();
            txtFolder.Text = args.Length > 1
                ? args[1]
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "LKDB");
            Shown += delegate { if (File.Exists(Path.Combine(txtFolder.Text, PlayerFile))) LoadAll(); else SetStatus("DB 폴더를 선택하세요."); };
            FormClosing += OnClosing;
        }

        #region 화면 구성
        void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 68 };

            var lblFolder = new Label { Text = "DB 폴더", Left = 10, Top = 12, AutoSize = true };
            txtFolder = new TextBox { Left = 70, Top = 8, Width = 520 };
            var btnBrowse = new Button { Text = "찾기...", Left = 596, Top = 7, Width = 70 };
            var btnReload = new Button { Text = "다시 읽기", Left = 672, Top = 7, Width = 80 };
            btnSave = new Button { Text = "저장", Left = 758, Top = 7, Width = 80 };
            btnDelete = new Button { Text = "선택 캐릭터 삭제", Left = 844, Top = 7, Width = 120 };

            var lblSearch = new Label { Text = "검색", Left = 10, Top = 42, AutoSize = true };
            txtSearch = new TextBox { Left = 70, Top = 38, Width = 220 };
            lblCount = new Label { Left = 300, Top = 42, AutoSize = true };

            btnBrowse.Click += delegate
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = PlayerFile + " 파일이 있는 폴더를 선택하세요.";
                    if (Directory.Exists(txtFolder.Text)) dlg.SelectedPath = txtFolder.Text;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    if (!ConfirmDiscard()) return;
                    txtFolder.Text = dlg.SelectedPath;
                    LoadAll();
                }
            };
            btnReload.Click += delegate { if (ConfirmDiscard()) LoadAll(); };
            btnSave.Click += delegate { SaveAll(); };
            btnDelete.Click += delegate { DeleteCurrent(); };
            txtSearch.TextChanged += delegate { FillList(); };

            top.Controls.AddRange(new Control[] { lblFolder, txtFolder, btnBrowse, btnReload, btnSave, btnDelete, lblSearch, txtSearch, lblCount });

            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
            // 폭이 정해진 뒤에 나눠야 한다. (만들 때 주면 기본 폭 기준으로 계산되어 오른쪽이 좁아진다)
            Load += delegate { split.SplitterDistance = Math.Min(540, Math.Max(100, split.Width / 2)); };

            gridList = NewGrid();
            gridList.ReadOnly = true;
            gridList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridList.MultiSelect = false;
            gridList.AllowUserToAddRows = false;
            gridList.AllowUserToDeleteRows = false;
            AddColumn(gridList, "시리얼", 80);
            AddColumn(gridList, "이름", 110);
            AddColumn(gridList, "직업", 90);
            AddColumn(gridList, "레벨", 50);
            AddColumn(gridList, "골드", 90);
            AddColumn(gridList, "최근 접속", 130).AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            gridList.SortCompare += NumericSortCompare;
            gridList.SelectionChanged += delegate { OnSelectPlayer(); };
            split.Panel1.Controls.Add(gridList);

            var tabs = new TabControl { Dock = DockStyle.Fill };

            var tabFields = new TabPage("기본 정보");
            gridFields = NewGrid();
            gridFields.AllowUserToAddRows = false;
            gridFields.AllowUserToDeleteRows = false;
            gridFields.EditMode = DataGridViewEditMode.EditOnEnter;
            AddColumn(gridFields, "항목", 250).ReadOnly = true;
            AddColumn(gridFields, "값", 300).AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            foreach (DataGridViewColumn c in gridFields.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            gridFields.CellValidating += FieldValidating;
            gridFields.CellEndEdit += FieldEndEdit;
            gridFields.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            tabFields.Controls.Add(gridFields);

            var tabMagic = new TabPage("마법");
            gridMagic = NewGrid();
            AddColumn(gridMagic, "마법 클래스명", 220);
            AddColumn(gridMagic, "슬롯", 70);
            AddColumn(gridMagic, "숙련도 (SLevel2)", 120);
            AddColumn(gridMagic, "권수 (Level)", 100);
            gridMagic.CellValidating += MagicValidating;
            gridMagic.CellEndEdit += delegate { StoreMagic(); };
            gridMagic.UserDeletedRow += delegate { StoreMagic(); };
            var magicNote = new Label
            {
                Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(6),
                Text = "마지막 빈 줄에 입력하면 추가, 줄 머리를 선택하고 Delete 키를 누르면 삭제됩니다.\n클래스명은 서버의 마법 클래스 이름과 정확히 같아야 합니다(틀리면 서버가 그 마법을 건너뜁니다)."
            };
            tabMagic.Controls.Add(gridMagic);
            tabMagic.Controls.Add(magicNote);

            var tabItems = new TabPage("아이템");
            gridItems = NewGrid();
            gridItems.AllowUserToAddRows = false;
            AddColumn(gridItems, "시리얼", 90).ReadOnly = true;
            AddColumn(gridItems, "종류", 170).ReadOnly = true;
            AddColumn(gridItems, "위치", 70).ReadOnly = true;
            AddColumn(gridItems, "슬롯", 60);
            AddColumn(gridItems, "단수", 60);
            AddColumn(gridItems, "수량", 60);
            AddColumn(gridItems, "내구도", 70);
            gridItems.SortCompare += NumericSortCompare;
            gridItems.CellValidating += ItemValidating;
            gridItems.CellEndEdit += ItemEndEdit;
            gridItems.UserDeletingRow += ItemDeleting;
            var itemNote = new Label
            {
                Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(6),
                Text = "슬롯: 0~23 인벤토리, 25~30 장착, 40~51 보관함. 줄 머리를 선택하고 Delete 키를 누르면 삭제됩니다.\n아이템 추가는 지원하지 않습니다."
            };
            tabItems.Controls.Add(gridItems);
            tabItems.Controls.Add(itemNote);

            tabs.TabPages.AddRange(new[] { tabFields, tabMagic, tabItems });
            split.Panel2.Controls.Add(tabs);

            var strip = new StatusStrip();
            status = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            strip.Items.Add(status);

            Controls.Add(split);
            Controls.Add(top);
            Controls.Add(strip);
        }

        static DataGridView NewGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                RowHeadersWidth = 28,
                AllowUserToResizeRows = false,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
            };
            g.RowTemplate.Height = 24;
            return g;
        }

        static DataGridViewColumn AddColumn(DataGridView grid, string header, int width)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, Width = width };
            grid.Columns.Add(col);
            return col;
        }

        // 숫자로 읽히는 값끼리는 숫자로, 아니면 글자로 정렬한다.
        static void NumericSortCompare(object sender, DataGridViewSortCompareEventArgs e)
        {
            string a = Convert.ToString(e.CellValue1), b = Convert.ToString(e.CellValue2);
            decimal x, y;
            if (decimal.TryParse(a, out x) && decimal.TryParse(b, out y))
                e.SortResult = x.CompareTo(y);
            else
                e.SortResult = string.Compare(a, b, StringComparison.CurrentCulture);
            e.Handled = true;
        }

        void SetStatus(string text) { status.Text = text; }

        void UpdateTitle()
        {
            Text = "캐릭터 DB 편집기" + (AnyDirty ? " *" : "");
        }

        bool AnyDirty { get { return playersDirty || itemsDirty || guildsDirty || marketDirty; } }

        static List<string> ReadLinesIfExists(string path, out bool exists)
        {
            exists = File.Exists(path);
            if (!exists) return new List<string>();
            return File.ReadAllLines(path, Encoding.UTF8).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        }
        #endregion

        #region 읽기
        void LoadAll()
        {
            string folder = txtFolder.Text.Trim();
            string playerPath = Path.Combine(folder, PlayerFile);
            string itemPath = Path.Combine(folder, ItemFile);

            if (!File.Exists(playerPath))
            {
                MessageBox.Show(this, playerPath + "\n\n파일이 없습니다.", "읽기 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (SaveSet.Unfinished(folder))
            {
                MessageBox.Show(this, "서버의 마지막 저장이 중간에 끊긴 상태입니다.\n지금 고치면 서버를 켤 때 덮어써집니다.\n\n서버를 한 번 켰다가 끈 뒤 다시 읽으세요.",
                    "읽기 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var newPlayers = new List<PlayerRow>();
                foreach (string raw in File.ReadAllLines(playerPath, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] cols = raw.Split(',');
                    newPlayers.Add(new PlayerRow { Cols = cols, Editable = cols.Length == 39 || cols.Length == 40 });
                }

                var newItems = new List<ItemRow>();
                bool hasItems = File.Exists(itemPath);
                if (hasItems)
                {
                    foreach (string raw in File.ReadAllLines(itemPath, Encoding.UTF8))
                    {
                        if (string.IsNullOrWhiteSpace(raw)) continue;
                        newItems.Add(new ItemRow { Cols = raw.Split(',') });
                    }
                }

                string guildPath = Path.Combine(folder, GuildFile);
                string hostilePath = Path.Combine(folder, HostileFile);
                string marketPath = Path.Combine(folder, SaveSet.MarketFile);
                bool hasGuilds, hasHostile, hasMarket;
                var newMarketLines = ReadLinesIfExists(marketPath, out hasMarket);
                var newGuildLines = ReadLinesIfExists(guildPath, out hasGuilds);
                var newHostileLines = ReadLinesIfExists(hostilePath, out hasHostile);

                players = newPlayers;
                items = newItems;
                itemsLoaded = hasItems;
                guildLines = newGuildLines;
                hostileLines = newHostileLines;
                marketLines = newMarketLines;
                marketLoaded = hasMarket;
                marketFileTime = hasMarket ? File.GetLastWriteTimeUtc(marketPath) : DateTime.MinValue;
                guildsLoaded = hasGuilds;
                hostileLoaded = hasHostile;
                playerFileTime = File.GetLastWriteTimeUtc(playerPath);
                itemFileTime = hasItems ? File.GetLastWriteTimeUtc(itemPath) : DateTime.MinValue;
                guildFileTime = hasGuilds ? File.GetLastWriteTimeUtc(guildPath) : DateTime.MinValue;
                hostileFileTime = hasHostile ? File.GetLastWriteTimeUtc(hostilePath) : DateTime.MinValue;
                playersDirty = itemsDirty = guildsDirty = marketDirty = false;
                current = null;
                UpdateTitle();
                FillList();

                int locked = players.Count(p => !p.Editable);
                SetStatus(string.Format("캐릭터 {0}명, 아이템 {1}개, 길드 {2}개를 읽었습니다.{3}{4}{5}",
                    players.Count, items.Count, guildLines.Count,
                    hasItems ? "" : " (" + ItemFile + " 없음)",
                    hasGuilds ? "" : " (" + GuildFile + " 없음)",
                    locked > 0 ? " 형식이 달라 수정할 수 없는 캐릭터 " + locked + "명." : ""));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "읽기 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void FillList()
        {
            string keyword = txtSearch.Text.Trim();
            PlayerRow keep = current;

            gridList.Rows.Clear();
            foreach (var p in players)
            {
                if (keyword.Length > 0
                    && p.Get(1).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0
                    && p.Get(0) != keyword
                    && p.Get(37).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                int i = gridList.Rows.Add();
                gridList.Rows[i].Tag = p;
                FillListRow(gridList.Rows[i], p);
            }
            lblCount.Text = string.Format("{0} / {1}명  (이름, 시리얼, IP로 검색)", gridList.Rows.Count, players.Count);

            gridList.ClearSelection();
            DataGridViewRow target = null;
            foreach (DataGridViewRow r in gridList.Rows)
                if (r.Tag == keep) { target = r; break; }
            if (target == null && gridList.Rows.Count > 0) target = gridList.Rows[0];
            if (target != null)
            {
                target.Selected = true;
                gridList.CurrentCell = target.Cells[0];
            }
            OnSelectPlayer();
        }

        static void FillListRow(DataGridViewRow row, PlayerRow p)
        {
            row.Cells[0].Value = p.Get(0);
            row.Cells[1].Value = p.Get(1);
            if (p.Editable)
            {
                row.Cells[2].Value = ClassName(p.Get(3));
                row.Cells[3].Value = p.Get(25);
                row.Cells[4].Value = p.Get(32);
                row.Cells[5].Value = p.Get(36);
            }
            else
            {
                row.Cells[2].Value = "(형식 다름)";
                row.DefaultCellStyle.ForeColor = Color.Gray;
            }
        }

        static string ClassName(string value)
        {
            int c;
            if (!int.TryParse(value, out c)) return value;
            string name;
            switch (c & 31)
            {
                case 1: name = "기사"; break;
                case 2: name = "검객"; break;
                case 4: name = "위저드"; break;
                case 8: name = "샤먼"; break;
                case 16: name = "평민"; break;
                default: name = (c & 31).ToString(); break;
            }
            if ((c & 32) != 0) name += "+광부";
            if ((c & 64) != 0) name += "+대장";
            return name;
        }
        #endregion

        #region 캐릭터 상세
        void OnSelectPlayer()
        {
            PlayerRow selected = gridList.SelectedRows.Count > 0 ? gridList.SelectedRows[0].Tag as PlayerRow : null;
            if (selected == current && gridFields.Rows.Count > 0) return;
            current = selected;

            loadingDetail = true;
            try
            {
                gridFields.Rows.Clear();
                gridMagic.Rows.Clear();
                gridItems.Rows.Clear();

                bool editable = current != null && current.Editable;
                gridFields.Enabled = gridMagic.Enabled = current != null;
                gridMagic.ReadOnly = !editable;
                gridMagic.AllowUserToAddRows = editable;
                gridMagic.AllowUserToDeleteRows = editable;
                btnDelete.Enabled = current != null;
                if (current == null) return;

                if (!editable)
                {
                    // 형식이 다른 줄은 원본 컬럼을 그대로 보여 주기만 한다.
                    for (int i = 0; i < current.Cols.Length; i++)
                    {
                        int r = gridFields.Rows.Add("컬럼 " + i, current.Cols[i]);
                        gridFields.Rows[r].ReadOnly = true;
                    }
                }
                else
                {
                    foreach (var f in Fields)
                    {
                        int r = gridFields.Rows.Add();
                        var row = gridFields.Rows[r];
                        row.Tag = f;
                        row.Cells[0].Value = f.Label;

                        string value = current.Get(f.Index);
                        if (f.Index == 39 && current.Cols.Length < ColumnCount) value = "0";

                        if (f.Type == FieldType.Bool)
                        {
                            var combo = new DataGridViewComboBoxCell();
                            combo.Items.AddRange("True", "False");
                            bool b;
                            combo.Value = (bool.TryParse(value, out b) && b) ? "True" : "False";
                            row.Cells[1] = combo;
                        }
                        else
                            row.Cells[1].Value = value;

                        if (f.ReadOnly)
                        {
                            row.Cells[1].ReadOnly = true;
                            row.Cells[1].Style.ForeColor = Color.Gray;
                        }
                    }

                    string magic = current.Get(MagicIndex);
                    if (magic.Length > 3)
                    {
                        foreach (string spell in magic.Split('-'))
                        {
                            if (spell == "") continue;
                            string[] part = spell.Split(' ');
                            gridMagic.Rows.Add(part.Length > 0 ? part[0] : "", part.Length > 1 ? part[1] : "0",
                                part.Length > 2 ? part[2] : "0", part.Length > 3 ? part[3] : "0");
                        }
                    }
                }

                string serial = current.Get(0);
                foreach (var it in items.Where(x => x.Get(3) == serial))
                {
                    int r = gridItems.Rows.Add(it.Get(0), it.Get(1), SlotName(it.Get(4)), it.Get(4), it.Get(5), it.Get(6), it.Get(2));
                    gridItems.Rows[r].Tag = it;
                }
                gridItems.Sort(gridItems.Columns[3], System.ComponentModel.ListSortDirection.Ascending);
            }
            finally { loadingDetail = false; }
        }

        static string SlotName(string value)
        {
            int slot;
            if (!int.TryParse(value, out slot)) return "?";
            if (slot >= 0 && slot < 24) return "인벤토리";
            if (slot >= 25 && slot <= 30) return "장착";
            if (slot >= 40 && slot <= 51) return "보관함";
            return "기타";
        }

        void MarkPlayersDirty() { playersDirty = true; UpdateTitle(); }
        void MarkItemsDirty() { itemsDirty = true; UpdateTitle(); }

        void SetColumn(PlayerRow p, int index, string value)
        {
            if (index >= p.Cols.Length)
            {
                // 39컬럼 줄에 40번째(미분배 턴)를 쓰면 40컬럼으로 늘린다.
                var cols = new string[ColumnCount];
                for (int i = 0; i < cols.Length; i++) cols[i] = i < p.Cols.Length ? p.Cols[i] : "0";
                p.Cols = cols;
            }
            if (p.Cols[index] == value) return;
            p.Cols[index] = value;
            MarkPlayersDirty();
        }

        static string CheckNumber(string text, decimal min, decimal max)
        {
            decimal v;
            if (!decimal.TryParse(text, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out v))
                return "숫자를 입력하세요.";
            if (v < min || v > max)
                return string.Format("{0} ~ {1} 사이여야 합니다.", min, max);
            return null;
        }

        void FieldValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (loadingDetail || e.ColumnIndex != 1 || current == null) return;
            var row = gridFields.Rows[e.RowIndex];
            var f = row.Tag as FieldDef;
            if (f == null || f.ReadOnly || !row.Cells[1].IsInEditMode) return;

            string text = Convert.ToString(e.FormattedValue).Trim();
            string error = null;

            if (f.Type == FieldType.Number)
                error = CheckNumber(text, f.Min, f.Max);
            else if (f.Type == FieldType.Text || f.Type == FieldType.Name)
            {
                if (text.IndexOf(',') >= 0) error = "쉼표(,)는 쓸 수 없습니다.";
                else if (text.IndexOfAny(new[] { '\r', '\n' }) >= 0) error = "줄바꿈은 쓸 수 없습니다.";
                else if (f.Type == FieldType.Name)
                {
                    string name = text.ToUpper();
                    if (name.Length == 0) error = "이름을 입력하세요.";
                    else if (players.Any(p => p != current && p.Get(1) == name)) error = "같은 이름의 캐릭터가 이미 있습니다.";
                }
            }

            row.ErrorText = error ?? "";
            if (error != null)
            {
                e.Cancel = true;
                SetStatus(f.Label + ": " + error);
            }
        }

        void FieldEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (loadingDetail || e.ColumnIndex != 1 || current == null) return;
            var row = gridFields.Rows[e.RowIndex];
            var f = row.Tag as FieldDef;
            if (f == null || f.ReadOnly) return;

            string value = Convert.ToString(row.Cells[1].Value).Trim();
            if (f.Type == FieldType.Name)
            {
                // 서버는 이름을 대문자로 저장하고 대문자로 찾는다.
                value = value.ToUpper();
                row.Cells[1].Value = value;
            }
            if (f.Type == FieldType.Number && CheckNumber(value, f.Min, f.Max) != null) return;

            SetColumn(current, f.Index, value);
            if (f.Type == FieldType.Name) RenameSeller(current.Get(0), value);
            row.ErrorText = "";

            foreach (DataGridViewRow r in gridList.Rows)
                if (r.Tag == current) { FillListRow(r, current); break; }
        }

        void MagicValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (loadingDetail || current == null || !current.Editable) return;
            var row = gridMagic.Rows[e.RowIndex];
            if (row.IsNewRow || !row.Cells[e.ColumnIndex].IsInEditMode) return;

            string text = Convert.ToString(e.FormattedValue).Trim();
            string error = null;
            if (e.ColumnIndex == 0)
            {
                if (text.IndexOfAny(new[] { ',', ' ', '-' }) >= 0) error = "클래스명에는 쉼표, 공백, 하이픈(-)을 쓸 수 없습니다.";
            }
            else if (text.Length > 0)
                error = CheckNumber(text, 0, int.MaxValue);

            row.ErrorText = error ?? "";
            if (error != null)
            {
                e.Cancel = true;
                SetStatus("마법: " + error);
            }
        }

        // 마법 표를 서버 형식("클래스명 슬롯 숙련도 권수-" 반복, 없으면 "0")으로 되돌려 저장한다.
        void StoreMagic()
        {
            if (loadingDetail || current == null || !current.Editable) return;

            var sb = new StringBuilder();
            foreach (DataGridViewRow row in gridMagic.Rows)
            {
                if (row.IsNewRow) continue;
                string name = Convert.ToString(row.Cells[0].Value).Trim();
                if (name.Length == 0) continue;

                sb.Append(name);
                for (int c = 1; c <= 3; c++)
                {
                    string v = Convert.ToString(row.Cells[c].Value).Trim();
                    if (CheckNumber(v, 0, int.MaxValue) != null) { v = "0"; row.Cells[c].Value = v; }
                    sb.Append(' ').Append(v);
                }
                sb.Append('-');
            }
            SetColumn(current, MagicIndex, sb.Length == 0 ? "0" : sb.ToString());
        }

        // 아이템 표의 칸 → 저장 파일 컬럼 (슬롯 4, 단수 5, 수량 6, 내구도 2)
        static int ItemColumnToIndex(int gridColumn)
        {
            switch (gridColumn)
            {
                case 3: return 4;
                case 4: return 5;
                case 5: return 6;
                case 6: return 2;
                default: return -1;
            }
        }

        void ItemValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (loadingDetail || ItemColumnToIndex(e.ColumnIndex) < 0) return;
            var row = gridItems.Rows[e.RowIndex];
            if (!row.Cells[e.ColumnIndex].IsInEditMode) return;

            string error = CheckNumber(Convert.ToString(e.FormattedValue).Trim(), e.ColumnIndex == 3 ? -1 : 0, int.MaxValue);
            row.ErrorText = error ?? "";
            if (error != null)
            {
                e.Cancel = true;
                SetStatus("아이템: " + error);
            }
        }

        void ItemEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            int index = ItemColumnToIndex(e.ColumnIndex);
            if (loadingDetail || index < 0) return;
            var row = gridItems.Rows[e.RowIndex];
            var it = row.Tag as ItemRow;
            if (it == null || index >= it.Cols.Length) return;

            string value = Convert.ToString(row.Cells[e.ColumnIndex].Value).Trim();
            if (CheckNumber(value, e.ColumnIndex == 3 ? -1 : 0, int.MaxValue) != null || it.Cols[index] == value) return;

            it.Cols[index] = value;
            if (e.ColumnIndex == 3) row.Cells[2].Value = SlotName(value);
            MarkItemsDirty();
        }

        void ItemDeleting(object sender, DataGridViewRowCancelEventArgs e)
        {
            var it = e.Row.Tag as ItemRow;
            if (it == null) return;
            items.Remove(it);
            MarkItemsDirty();
        }

        void DeleteCurrent()
        {
            if (current == null) return;
            string serial = current.Get(0);
            int owned = items.Count(x => x.Get(3) == serial);

            // 이 캐릭터가 속한 길드를 찾는다. 수장이면 길드를 해산하고, 아니면 길드원에서만 뺀다.
            var guildNotes = new List<string>();
            foreach (string line in guildLines)
            {
                string[] cols = line.Split(',');
                int position;
                if (!TryGetGuildPosition(cols, serial, out position)) continue;
                int memberCount = cols.Length - GuildMemberStart;
                guildNotes.Add(position == 0
                    ? string.Format("[{0}] 길드의 수장이라 길드가 해산됩니다. (길드원 {1}명)", cols[0], memberCount)
                    : string.Format("[{0}] 길드에서 빠집니다.", cols[0]));
            }
            string guildText = !guildsLoaded ? GuildFile + " 파일이 없어 길드는 건드리지 않습니다."
                : guildNotes.Count == 0 ? "가입한 길드가 없습니다."
                : string.Join("\n", guildNotes);

            // 거래소에 올린 물건(만료 포함)과 안 받은 판매 대금도 함께 삭제한다.
            var market = marketLines.Select(x => x.Split(',')).Where(x => IsSeller(x, serial)).ToList();
            int listed = market.Count(x => x[0] == "L");
            decimal gold, proceeds = market.Where(x => x[0] == "P" && x.Length > 3).Sum(x => decimal.TryParse(x[3], out gold) ? gold : 0);
            string marketText = !marketLoaded ? SaveSet.MarketFile + " 파일이 없어 거래소는 건드리지 않습니다."
                : market.Count == 0 ? "거래소에 올린 물건과 받을 대금이 없습니다."
                : string.Format("거래소에 올린 물건 {0}개와 안 받은 판매 대금 {1:N0}원도 삭제됩니다.", listed, proceeds);

            string message = string.Format("{0} (시리얼 {1}) 캐릭터를 삭제합니다.\n가진 아이템 {2}개도 함께 삭제됩니다.\n{3}\n\n{4}\n\n계속할까요?",
                current.Get(1), serial, owned, marketText, guildText);
            if (MessageBox.Show(this, message, "캐릭터 삭제", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            players.Remove(current);
            MarkPlayersDirty();
            if (owned > 0)
            {
                items.RemoveAll(x => x.Get(3) == serial);
                MarkItemsDirty();
            }
            if (guildNotes.Count > 0)
                RemoveFromGuilds(serial);
            if (market.Count > 0)
            {
                marketLines.RemoveAll(x => IsSeller(x.Split(','), serial));
                marketDirty = true;
                UpdateTitle();
            }
            current = null;
            FillList();
            SetStatus("삭제했습니다. [저장]을 눌러야 파일에 반영됩니다.");
        }

        // 거래소 줄(split한 것)이 이 캐릭터의 물건이나 판매 대금인가
        static bool IsSeller(string[] c, string serial)
        {
            return (c[0] == "L" && c.Length > 8 && c[7] == serial) || (c[0] == "P" && c.Length > 2 && c[1] == serial);
        }

        // 서버는 판매자의 시리얼과 이름을 함께 대조하므로, 이름을 바꾸면 거래소의 이름도 맞춘다.
        void RenameSeller(string serial, string name)
        {
            for (int i = 0; i < marketLines.Count; i++)
            {
                string[] c = marketLines[i].Split(',');
                int at = c[0] == "L" ? 8 : 2;
                if (!IsSeller(c, serial) || c[at] == name) continue;
                c[at] = name;
                marketLines[i] = string.Join(",", c);
                marketDirty = true;
            }
            UpdateTitle();
        }

        // 길드 줄에서 serial의 직책 번호를 찾는다. (0이 수장)
        static bool TryGetGuildPosition(string[] cols, string serial, out int position)
        {
            position = -1;
            for (int i = GuildMemberStart; i < cols.Length; i++)
            {
                string[] m = cols[i].Split('-');
                if (m.Length == 2 && m[0].Trim() == serial && int.TryParse(m[1].Trim(), out position))
                    return true;
            }
            return false;
        }

        // 서버 BaseGuild.RemoveDeletedMembers와 같은 규칙: 수장이면 길드 줄과 그 길드의 적대 기록을 지우고, 아니면 길드원에서만 뺀다.
        void RemoveFromGuilds(string serial)
        {
            var disbanded = new List<string>();
            var result = new List<string>();
            foreach (string line in guildLines)
            {
                string[] cols = line.Split(',');
                int position;
                if (!TryGetGuildPosition(cols, serial, out position))
                {
                    result.Add(line);
                    continue;
                }
                if (position == 0)
                {
                    disbanded.Add(cols[0]);
                    continue;
                }
                var kept = cols.Take(GuildMemberStart)
                    .Concat(cols.Skip(GuildMemberStart).Where(c => c.Split('-')[0].Trim() != serial));
                result.Add(string.Join(",", kept));
            }
            guildLines = result;

            if (disbanded.Count > 0 && hostileLoaded)
            {
                hostileLines = hostileLines.Where(line =>
                {
                    string[] c = line.Split(',');
                    return !disbanded.Any(g => string.Equals(c[0], g, StringComparison.OrdinalIgnoreCase)
                        || (c.Length > 1 && string.Equals(c[1], g, StringComparison.OrdinalIgnoreCase)));
                }).ToList();
            }

            guildsDirty = true;
            UpdateTitle();
        }
        #endregion

        #region 저장
        bool ConfirmDiscard()
        {
            if (!AnyDirty) return true;
            return MessageBox.Show(this, "저장하지 않은 변경이 있습니다. 버릴까요?", "확인",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (!AnyDirty) return;
            var answer = MessageBox.Show(this, "저장하지 않은 변경이 있습니다. 저장할까요?", "종료",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) e.Cancel = true;
            else if (answer == DialogResult.Yes && !SaveAll()) e.Cancel = true;
        }

        bool SaveAll()
        {
            // 편집 중인 칸을 먼저 확정한다. 검증에 걸리면 저장하지 않는다.
            if (!Validate() || !gridFields.EndEdit() || !gridMagic.EndEdit() || !gridItems.EndEdit())
            {
                SetStatus("입력 중인 값에 오류가 있어 저장하지 않았습니다.");
                return false;
            }
            if (!AnyDirty)
            {
                SetStatus("변경된 내용이 없습니다.");
                return true;
            }

            string folder = txtFolder.Text.Trim();
            string playerPath = Path.Combine(folder, PlayerFile);
            string itemPath = Path.Combine(folder, ItemFile);
            string guildPath = Path.Combine(folder, GuildFile);
            string hostilePath = Path.Combine(folder, HostileFile);
            string marketPath = Path.Combine(folder, SaveSet.MarketFile);

            if (SaveSet.Unfinished(folder))
            {
                MessageBox.Show(this, "서버의 마지막 저장이 중간에 끊긴 상태라 저장할 수 없습니다.\n서버를 한 번 켰다가 끈 뒤 [다시 읽기]를 누르세요.",
                    "저장 실패", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (Process.GetProcessesByName("LKCamelot").Length > 0)
            {
                var answer = MessageBox.Show(this,
                    "서버(LKCamelot)가 실행 중입니다.\n서버는 저장할 때마다 메모리 내용으로 파일을 덮어쓰므로, 지금 수정한 내용은 곧 사라집니다.\n\n그래도 저장할까요?",
                    "서버 실행 중", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) return false;
            }

            bool changedOutside =
                (playersDirty && File.Exists(playerPath) && File.GetLastWriteTimeUtc(playerPath) != playerFileTime) ||
                (itemsDirty && File.Exists(itemPath) && File.GetLastWriteTimeUtc(itemPath) != itemFileTime) ||
                (guildsDirty && File.Exists(guildPath) && File.GetLastWriteTimeUtc(guildPath) != guildFileTime) ||
                (guildsDirty && File.Exists(hostilePath) && File.GetLastWriteTimeUtc(hostilePath) != hostileFileTime) ||
                (marketDirty && File.Exists(marketPath) && File.GetLastWriteTimeUtc(marketPath) != marketFileTime);
            if (changedOutside)
            {
                var answer = MessageBox.Show(this,
                    "파일을 읽은 뒤에 다른 프로그램이 파일을 바꿨습니다.\n저장하면 그 변경은 사라집니다. 그래도 저장할까요?",
                    "파일이 변경됨", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes) return false;
            }

            try
            {
                var files = new Dictionary<string, byte[]>();
                if (playersDirty) files[PlayerFile] = SaveSet.ToBytes(players.Select(p => string.Join(",", p.Cols)));
                if (itemsDirty && itemsLoaded) files[ItemFile] = SaveSet.ToBytes(items.Select(x => string.Join(",", x.Cols)));
                if (guildsDirty && guildsLoaded) files[GuildFile] = SaveSet.ToBytes(guildLines);
                if (guildsDirty && hostileLoaded) files[HostileFile] = SaveSet.ToBytes(hostileLines);
                if (marketDirty && marketLoaded) files[SaveSet.MarketFile] = SaveSet.ToBytes(marketLines);

                // 삭제한 캐릭터의 번호도 다시 쓰이지 않게, 고치기 전 파일의 가장 큰 번호를 남긴다.
                int serial, lastChar = 0;
                if (File.Exists(playerPath))
                    foreach (string line in File.ReadAllLines(playerPath, Encoding.UTF8))
                        if (int.TryParse(line.Split(',')[0], out serial)) lastChar = Math.Max(lastChar, serial);

                // 고친 파일만이 아니라 전체를 한 묶음으로 백업한다. 복구 툴(LKRestore)에서 이 시점으로 되돌릴 수 있다.
                SaveSet.Commit(folder, files, lastChar, SaveSet.Backup(folder, "편집기 저장 전"));

                playerFileTime = File.GetLastWriteTimeUtc(playerPath);
                if (itemsLoaded) itemFileTime = File.GetLastWriteTimeUtc(itemPath);
                if (guildsLoaded) guildFileTime = File.GetLastWriteTimeUtc(guildPath);
                if (hostileLoaded) hostileFileTime = File.GetLastWriteTimeUtc(hostilePath);
                if (marketLoaded) marketFileTime = File.GetLastWriteTimeUtc(marketPath);
                playersDirty = itemsDirty = guildsDirty = marketDirty = false;

                UpdateTitle();
                SetStatus("저장했습니다. 이전 상태는 백업했으며, 복구 툴(LKRestore)에서 \"편집기 저장 전\"으로 되돌릴 수 있습니다.");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "저장 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
        #endregion
    }
}
