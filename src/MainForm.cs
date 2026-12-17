using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace OpenCTT
{
    public class MainForm : Form
    {
        // State
        private List<List<string>> _rawMatrix;
        private string _rawText = "";
        private string _sourceName = "";
        private ParsedDataset _parsed;
        private AnalysisResult _result;
        private bool _updatingGrid = false;

        // Top UI
        private MenuStrip _menu;
        private TabControl _tabs;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;

        // Tab 1: Files & Input
        private TextBox _txtFilePath;
        private TextBox _txtRunTitle;
        private RadioButton _rbClassic;
        private RadioButton _rbMC;
        private RadioButton _rbBinary;
        private TextBox _txtKeys;
        private Button _btnBrowseKey;
        private ComboBox _cmbOptSet;
        private CheckBox _chkHasHeader;
        private CheckBox _chkHasId;
        private TextBox _txtPaste;
        private ComboBox _cmbFormula;
        private NumericUpDown _numVeryHard, _numHard, _numEasy, _numVeryEasy;
        private NumericUpDown _numDiscLow, _numDiscGood, _numUliPct, _numDistMin;

        // Tab 2: Summary & Items
        private Label _lblKpi1, _lblKpi2, _lblKpi3, _lblKpi4, _lblKpi5;
        private Label _lblRelStrip;
        private ComboBox _cmbItemFilter;
        private TextBox _txtItemSearch;
        private DataGridView _dgvItems;

        // Tab 3: Laporan Teks Klasik
        private TextBox _txtClassicOutput;

        // Tab 4: Option Stats & Quantile Plot
        private CheckBox _chkOnlyFlaggedOpt;
        private ListBox _lstOptItems;
        private Label _lblOptItemHeader;
        private DataGridView _dgvOptions;
        private QuantilePlotControl _quantilePlot;
        private List<int> _optListMap = new List<int>();

        // Tab 5: Charts & Frequency
        private DDPlotControl _ddPlot;
        private HistogramControl _histPlot;
        private DataGridView _dgvFreqScore, _dgvFreqP, _dgvFreqR;

        // Tab 6: Respondents
        private TextBox _txtRespSearch;
        private DataGridView _dgvRespondents;

        public MainForm()
        {
            this.Text = "OpenCTT - Analisis Butir Soal (Classical Test Theory)";
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            this.Size = new Size(1240, 790);
            this.MinimumSize = new Size(1020, 660);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9f);
            this.BackColor = Color.FromArgb(244, 246, 249);
            this.AllowDrop = true;
            this.DragEnter += MainForm_DragEnter;
            this.DragDrop += MainForm_DragDrop;

            BuildUi();
            UpdateModeControls();
        }

        private void BuildUi()
        {
            // MenuStrip
            _menu = new MenuStrip();
            ToolStripMenuItem mFile = new ToolStripMenuItem("&File");
            mFile.DropDownItems.Add("Buka File Data (.ods / .xlsx / .csv / .txt)...", null, (s, e) => BrowseDataFile());
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("Unduh Template Pilihan Ganda (.xlsx)...", null, (s, e) => SaveTemplate(false));
            mFile.DropDownItems.Add("Unduh Template Skor Biner (.xlsx)...", null, (s, e) => SaveTemplate(true));
            mFile.DropDownItems.Add(new ToolStripSeparator());
            mFile.DropDownItems.Add("Keluar", null, (s, e) => Close());

            ToolStripMenuItem mSample = new ToolStripMenuItem("&Contoh Data");
            mSample.DropDownItems.Add("Muat Contoh Format Header Klasik (10 Soal x 40 Peserta)", null, (s, e) => LoadSampleClassic());
            mSample.DropDownItems.Add("Muat Contoh Pilihan Ganda (20 Soal x 60 Peserta)", null, (s, e) => LoadSamplePG());

            ToolStripMenuItem mExport = new ToolStripMenuItem("&Export");
            mExport.DropDownItems.Add("Export Laporan Teks Klasik (.txt)...", null, (s, e) => ExportClassicTxt());
            mExport.DropDownItems.Add("Export Laporan Excel (.xlsx)...", null, (s, e) => ExportXlsx());
            mExport.DropDownItems.Add("Export Input Header Klasik (.txt)...", null, (s, e) => ExportInputTxt());
            mExport.DropDownItems.Add("Export Tabel Butir Soal (.csv)...", null, (s, e) => ExportCsv());

            ToolStripMenuItem mHelp = new ToolStripMenuItem("&Bantuan");
            mHelp.DropDownItems.Add("Tentang OpenCTT", null, (s, e) => ShowAbout());

            _menu.Items.AddRange(new ToolStripItem[] { mFile, mSample, mExport, mHelp });
            this.MainMenuStrip = _menu;

            // Header Banner
            Panel banner = new Panel();
            banner.Dock = DockStyle.Top;
            banner.Height = 56;
            banner.BackColor = Color.FromArgb(30, 58, 138);
            banner.Padding = new Padding(16, 8, 16, 8);

            Label lblTitle = new Label();
            lblTitle.Text = "OpenCTT  -  Classical Item & Test Analysis";
            lblTitle.ForeColor = Color.White;
            lblTitle.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 7);

            Label lblSub = new Label();
            lblSub.Text = "Free & Open Source  |  100% Offline  |  Input: .ods / .xlsx / .csv / .txt  |  Output: Laporan Teks (.txt) & Excel (.xlsx)";
            lblSub.ForeColor = Color.FromArgb(219, 234, 254);
            lblSub.Font = new Font("Segoe UI", 8.5f);
            lblSub.AutoSize = true;
            lblSub.Location = new Point(18, 33);

            banner.Controls.Add(lblTitle);
            banner.Controls.Add(lblSub);

            // StatusStrip
            _statusStrip = new StatusStrip();
            _statusLabel = new ToolStripStatusLabel("Siap. Pilih file (.ods / .xlsx / .csv / .txt) atau seret file ke jendela ini.");
            _statusStrip.Items.Add(_statusLabel);

            // Tabs
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Padding = new Point(12, 6);
            _tabs.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);

            _tabs.TabPages.Add(BuildTabInput());
            _tabs.TabPages.Add(BuildTabItems());
            _tabs.TabPages.Add(BuildTabClassicTxt());
            _tabs.TabPages.Add(BuildTabOptions());
            _tabs.TabPages.Add(BuildTabCharts());
            _tabs.TabPages.Add(BuildTabRespondents());

            // Add controls in correct docking order
            this.Controls.Add(_tabs);
            this.Controls.Add(banner);
            this.Controls.Add(_menu);
            this.Controls.Add(_statusStrip);
        }

        private TabPage BuildTabInput()
        {
            TabPage tp = new TabPage("1. Files && Input");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(14);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 30f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

            // Top-Left: File & Mode GroupBox
            GroupBox gbFiles = new GroupBox();
            gbFiles.Text = "File Data & Mode Input (Drag && Drop file ke jendela juga didukung)";
            gbFiles.Dock = DockStyle.Fill;
            gbFiles.Padding = new Padding(12);
            gbFiles.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            Panel pFiles = new Panel { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f, FontStyle.Regular), AutoScroll = true };
            int y = 6;

            // Mode radios
            _rbClassic = new RadioButton { Text = "Format Header Klasik (.ods / .xlsx / .txt 4 Baris)", Location = new Point(4, y), AutoSize = true, Checked = true };
            _rbMC = new RadioButton { Text = "Pilihan Ganda (Excel / CSV)", Location = new Point(315, y), AutoSize = true };
            _rbBinary = new RadioButton { Text = "Skor Biner (0/1)", Location = new Point(4, y + 24), AutoSize = true };
            _rbClassic.CheckedChanged += (s, e) => UpdateModeControls();
            _rbMC.CheckedChanged += (s, e) => UpdateModeControls();
            _rbBinary.CheckedChanged += (s, e) => UpdateModeControls();
            pFiles.Controls.AddRange(new Control[] { _rbClassic, _rbMC, _rbBinary });
            y += 54;

            // Data file row
            pFiles.Controls.Add(new Label { Text = "Data matrix file:", Location = new Point(4, y + 4), Width = 115 });
            _txtFilePath = new TextBox { Location = new Point(122, y), Width = 335, ReadOnly = true, BackColor = Color.White };
            Button btnBrowse = new Button { Text = "Browse...", Location = new Point(464, y - 1), Width = 86, Height = 26 };
            btnBrowse.Click += (s, e) => BrowseDataFile();
            pFiles.Controls.AddRange(new Control[] { _txtFilePath, btnBrowse });
            y += 34;

            // Run Title row
            pFiles.Controls.Add(new Label { Text = "Run title (Judul):", Location = new Point(4, y + 4), Width = 115 });
            _txtRunTitle = new TextBox { Location = new Point(122, y), Width = 428 };
            pFiles.Controls.Add(_txtRunTitle);
            y += 34;

            // Tabular checkboxes
            _chkHasHeader = new CheckBox { Text = "Baris pertama nama soal (header)", Location = new Point(122, y), AutoSize = true, Checked = true };
            _chkHasId = new CheckBox { Text = "Kolom pertama ID / Nama Peserta", Location = new Point(340, y), AutoSize = true, Checked = true };
            pFiles.Controls.AddRange(new Control[] { _chkHasHeader, _chkHasId });
            y += 30;

            // Keys row
            pFiles.Controls.Add(new Label { Text = "Kunci Jawaban:", Location = new Point(4, y + 4), Width = 115 });
            _txtKeys = new TextBox { Location = new Point(122, y), Width = 335 };
            _btnBrowseKey = new Button { Text = "File Kunci...", Location = new Point(464, y - 1), Width = 86, Height = 26 };
            _btnBrowseKey.Click += (s, e) => BrowseKeyFile();
            pFiles.Controls.AddRange(new Control[] { _txtKeys, _btnBrowseKey });
            y += 34;

            // Option Set row
            pFiles.Controls.Add(new Label { Text = "Daftar Opsi:", Location = new Point(4, y + 4), Width = 115 });
            _cmbOptSet = new ComboBox { Location = new Point(122, y), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbOptSet.Items.AddRange(new object[] {
                "auto - Otomatis (A-D/E atau 1-5)",
                "ABCD - 4 Opsi Huruf (A, B, C, D)",
                "ABCDE - 5 Opsi Huruf (A, B, C, D, E)",
                "1234 - 4 Opsi Angka (1, 2, 3, 4)",
                "12345 - 5 Opsi Angka (1, 2, 3, 4, 5)",
                "observed - Hanya opsi yang muncul di data"
            });
            _cmbOptSet.SelectedIndex = 0;
            pFiles.Controls.Add(_cmbOptSet);

            gbFiles.Controls.Add(pFiles);

            // Top-Right: Paste Area
            GroupBox gbPaste = new GroupBox();
            gbPaste.Text = "Atau Copy-Paste Langsung (Teks Header Klasik / Tabel Excel)";
            gbPaste.Dock = DockStyle.Fill;
            gbPaste.Padding = new Padding(10);
            gbPaste.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            _txtPaste = new TextBox();
            _txtPaste.Multiline = true;
            _txtPaste.ScrollBars = ScrollBars.Both;
            _txtPaste.WordWrap = false;
            _txtPaste.Dock = DockStyle.Fill;
            _txtPaste.Font = new Font("Consolas", 9f);
            gbPaste.Controls.Add(_txtPaste);

            // Middle: Settings spanning 2 columns
            GroupBox gbCfg = new GroupBox();
            gbCfg.Text = "Pengaturan Rumus & Ambang Batas Kategori (Scoring Options)";
            gbCfg.Dock = DockStyle.Fill;
            gbCfg.Padding = new Padding(10);
            gbCfg.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            Panel pCfg = new Panel { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.8f, FontStyle.Regular), AutoScroll = true };
            pCfg.Controls.Add(new Label { Text = "Mode Rumus Statistik:", Location = new Point(6, 10), AutoSize = true });
            _cmbFormula = new ComboBox { Location = new Point(142, 6), Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbFormula.Items.AddRange(new object[] {
                "Klasik CTT (Uncorrected Point-Biserial + 27% Score Cutoff)",
                "Klasik CTT Terkoreksi (Corrected R-pbis + KR-20)",
                "Standar CTT Modern (R / SPSS / jamovi)"
            });
            _cmbFormula.SelectedIndex = 0;
            _cmbFormula.SelectedIndexChanged += (s, e) => { if (_parsed != null) RunAnalysis(true); };
            pCfg.Controls.Add(_cmbFormula);

            int sx = 6, sy = 42;
            _numVeryHard = AddNumField(pCfg, "Sangat Sukar / LP (P <)", 0.20m, 0.05m, 0m, 0.5m, 2, sx, sy); sx += 145;
            _numHard = AddNumField(pCfg, "Sukar (P <)", 0.30m, 0.05m, 0m, 0.6m, 2, sx, sy); sx += 120;
            _numEasy = AddNumField(pCfg, "Mudah (P >)", 0.70m, 0.05m, 0.4m, 1m, 2, sx, sy); sx += 120;
            _numVeryEasy = AddNumField(pCfg, "Sangat Mudah / HP (P >)", 0.85m, 0.05m, 0.5m, 1m, 2, sx, sy); sx += 150;
            _numDiscLow = AddNumField(pCfg, "R Rendah / LR (<)", 0.20m, 0.05m, 0m, 0.5m, 2, sx, sy); sx += 125;
            _numDiscGood = AddNumField(pCfg, "R Baik (>=)", 0.30m, 0.05m, 0.1m, 0.9m, 2, sx, sy); sx += 110;
            _numUliPct = AddNumField(pCfg, "Kel. Atas/Bawah (%)", 27m, 1m, 10m, 50m, 0, sx, sy); sx += 130;
            _numDistMin = AddNumField(pCfg, "Min Distraktor (%)", 5m, 1m, 1m, 20m, 0, sx, sy);

            gbCfg.Controls.Add(pCfg);

            // Bottom Action Bar
            Panel pRun = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
            Button btnRun = new Button();
            btnRun.Text = "  Run Analisis Butir Soal  ";
            btnRun.BackColor = Color.FromArgb(37, 99, 235);
            btnRun.ForeColor = Color.White;
            btnRun.FlatStyle = FlatStyle.Flat;
            btnRun.FlatAppearance.BorderSize = 0;
            btnRun.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            btnRun.Size = new Size(220, 38);
            btnRun.Location = new Point(0, 8);
            btnRun.Cursor = Cursors.Hand;
            btnRun.Click += (s, e) => RunAnalysis(false);

            Button btnSampleCl = new Button { Text = "Contoh Header Klasik", Size = new Size(148, 34), Location = new Point(236, 10) };
            btnSampleCl.Click += (s, e) => LoadSampleClassic();

            Button btnSamplePg = new Button { Text = "Contoh Pilihan Ganda", Size = new Size(148, 34), Location = new Point(392, 10) };
            btnSamplePg.Click += (s, e) => LoadSamplePG();

            Button btnReset = new Button { Text = "Reset", Size = new Size(80, 34), Location = new Point(548, 10) };
            btnReset.Click += (s, e) => ResetAll();

            pRun.Controls.AddRange(new Control[] { btnRun, btnSampleCl, btnSamplePg, btnReset });

            root.Controls.Add(gbFiles, 0, 0);
            root.Controls.Add(gbPaste, 1, 0);
            root.Controls.Add(gbCfg, 0, 1);
            root.SetColumnSpan(gbCfg, 2);
            root.Controls.Add(pRun, 0, 2);
            root.SetColumnSpan(pRun, 2);

            tp.Controls.Add(root);
            return tp;
        }

        private NumericUpDown AddNumField(Panel parent, string label, decimal val, decimal inc, decimal min, decimal max, int dec, int x, int y)
        {
            parent.Controls.Add(new Label { Text = label, Location = new Point(x, y), AutoSize = true, ForeColor = Color.FromArgb(71, 85, 105) });
            NumericUpDown nud = new NumericUpDown {
                Location = new Point(x, y + 18),
                Width = 86,
                DecimalPlaces = dec,
                Increment = inc,
                Minimum = min,
                Maximum = max,
                Value = val
            };
            parent.Controls.Add(nud);
            return nud;
        }

        private TabPage BuildTabItems()
        {
            TabPage tp = new TabPage("2. Ringkasan && Butir Soal");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(10);

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // KPI strip (5 cards)
            TableLayoutPanel kpiGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
            for (int i = 0; i < 5; i++) kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            _lblKpi1 = MakeKpiCard(kpiGrid, 0, "PESERTA & SOAL");
            _lblKpi2 = MakeKpiCard(kpiGrid, 1, "MEAN / SD / VAR");
            _lblKpi3 = MakeKpiCard(kpiGrid, 2, "MEAN P / R / R-BIS");
            _lblKpi4 = MakeKpiCard(kpiGrid, 3, "ALPHA (KR-20) & SEM");
            _lblKpi5 = MakeKpiCard(kpiGrid, 4, "STATUS FLAG SOAL");

            // Secondary stats bar
            Panel relPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(8, 4, 8, 4) };
            _lblRelStrip = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.8f), Text = "Jalankan analisis terlebih dahulu." };
            relPanel.Controls.Add(_lblRelStrip);

            // Toolbar (Filter + Search + Export buttons)
            FlowLayoutPanel toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            toolbar.Controls.Add(new Label { Text = "Filter:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
            _cmbItemFilter = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbItemFilter.Items.AddRange(new object[] { "Semua Soal", "Baik", "Ada Flag (K/LR/LP/HP)", "Sukar / LP", "Mudah / HP", "R Rendah / LR", "Cek Kunci (K)" });
            _cmbItemFilter.SelectedIndex = 0;
            _cmbItemFilter.SelectedIndexChanged += (s, e) => RenderItemsGrid();

            toolbar.Controls.Add(_cmbItemFilter);
            toolbar.Controls.Add(new Label { Text = "Cari:", AutoSize = true, Margin = new Padding(10, 6, 4, 0) });
            _txtItemSearch = new TextBox { Width = 130 };
            _txtItemSearch.TextChanged += (s, e) => RenderItemsGrid();
            toolbar.Controls.Add(_txtItemSearch);

            Button bOutTxt = new Button { Text = "Output Teks (.txt)", AutoSize = true, BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(18, 1, 4, 0) };
            bOutTxt.Click += (s, e) => ExportClassicTxt();
            Button bXlsx = new Button { Text = "Export Excel (.xlsx)", AutoSize = true, BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(4, 1, 4, 0) };
            bXlsx.Click += (s, e) => ExportXlsx();
            Button bInTxt = new Button { Text = "Input Klasik (.txt)", AutoSize = true, Margin = new Padding(4, 1, 4, 0) };
            bInTxt.Click += (s, e) => ExportInputTxt();
            Button bCsv = new Button { Text = "CSV", AutoSize = true, Margin = new Padding(4, 1, 4, 0) };
            bCsv.Click += (s, e) => ExportCsv();

            toolbar.Controls.AddRange(new Control[] { bOutTxt, bXlsx, bInTxt, bCsv });

            // Items DataGridView
            _dgvItems = MakeStyledGrid();
            _dgvItems.ReadOnly = false;
            _dgvItems.CellEndEdit += DgvItems_CellEndEdit;
            _dgvItems.CellDoubleClick += DgvItems_CellDoubleClick;

            root.Controls.Add(kpiGrid, 0, 0);
            root.Controls.Add(relPanel, 0, 1);
            root.Controls.Add(toolbar, 0, 2);
            root.Controls.Add(_dgvItems, 0, 3);
            tp.Controls.Add(root);
            return tp;
        }

        private Label MakeKpiCard(TableLayoutPanel parent, int col, string caption)
        {
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(3), Padding = new Padding(8, 5, 8, 5) };
            Label lblCap = new Label { Text = caption, Dock = DockStyle.Top, Height = 16, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), ForeColor = Color.FromArgb(100, 116, 139) };
            Label lblVal = new Label { Text = "-", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            card.Controls.Add(lblVal);
            card.Controls.Add(lblCap);
            parent.Controls.Add(card, col, 0);
            return lblVal;
        }

        private TabPage BuildTabClassicTxt()
        {
            TabPage tp = new TabPage("3. Laporan Teks Klasik");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(10);

            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 36 };
            Label lbl = new Label { Text = "Format laporan teks CTT klasik (Summary, Item & Alternative Statistics, Scale Statistics, Score Distribution):", Location = new Point(2, 9), AutoSize = true };
            Button btnCopy = new Button { Text = "Salin Semua Teks", Location = new Point(625, 3), Width = 125, Height = 27 };
            btnCopy.Click += (s, e) => {
                if (!string.IsNullOrEmpty(_txtClassicOutput.Text))
                {
                    Clipboard.SetText(_txtClassicOutput.Text);
                    _statusLabel.Text = "Laporan teks klasik berhasil disalin ke clipboard.";
                }
            };
            Button btnSave = new Button { Text = "Simpan Output (.txt)...", Location = new Point(758, 3), Width = 145, Height = 27, BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnSave.Click += (s, e) => ExportClassicTxt();
            topBar.Controls.AddRange(new Control[] { lbl, btnCopy, btnSave });

            _txtClassicOutput = new TextBox();
            _txtClassicOutput.Multiline = true;
            _txtClassicOutput.ReadOnly = true;
            _txtClassicOutput.ScrollBars = ScrollBars.Both;
            _txtClassicOutput.WordWrap = false;
            _txtClassicOutput.Dock = DockStyle.Fill;
            _txtClassicOutput.Font = new Font("Consolas", 9.5f);
            _txtClassicOutput.BackColor = Color.White;

            tp.Controls.Add(_txtClassicOutput);
            tp.Controls.Add(topBar);
            return tp;
        }

        private TabPage BuildTabOptions()
        {
            TabPage tp = new TabPage("4. Option Statistics && Quantile Plot");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(10);

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 225 };

            // Left: Item selector
            Panel leftP = new Panel { Dock = DockStyle.Fill };
            _chkOnlyFlaggedOpt = new CheckBox { Text = "Hanya soal bermasalah", Dock = DockStyle.Top, Height = 26 };
            _chkOnlyFlaggedOpt.CheckedChanged += (s, e) => RenderOptionsTab();
            _lstOptItems = new ListBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f), IntegralHeight = false };
            _lstOptItems.SelectedIndexChanged += (s, e) => RenderSelectedOptionDetail();
            leftP.Controls.Add(_lstOptItems);
            leftP.Controls.Add(_chkOnlyFlaggedOpt);
            split.Panel1.Controls.Add(leftP);

            // Right: Header + Option table + Quantile Plot
            TableLayoutPanel rightP = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            rightP.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            rightP.RowStyles.Add(new RowStyle(SizeType.Percent, 46f));
            rightP.RowStyles.Add(new RowStyle(SizeType.Percent, 54f));

            _lblOptItemHeader = new Label { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Text = "Pilih soal di panel kiri." };
            _dgvOptions = MakeStyledGrid();
            _quantilePlot = new QuantilePlotControl { Dock = DockStyle.Fill };

            rightP.Controls.Add(_lblOptItemHeader, 0, 0);
            rightP.Controls.Add(_dgvOptions, 0, 1);
            rightP.Controls.Add(_quantilePlot, 0, 2);
            split.Panel2.Controls.Add(rightP);

            tp.Controls.Add(split);
            return tp;
        }

        private TabPage BuildTabCharts()
        {
            TabPage tp = new TabPage("5. Grafik && Distribusi Frekuensi");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(10);

            SplitContainer splitV = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 365 };

            SplitContainer splitTop = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 640 };
            _ddPlot = new DDPlotControl { Dock = DockStyle.Fill };
            _ddPlot.ItemClicked += idx => {
                if (_result == null || _result.Mode == AnalysisMode.Binary) return;
                _chkOnlyFlaggedOpt.Checked = false;
                RenderOptionsTab(idx);
                _tabs.SelectedIndex = 3;
            };
            _histPlot = new HistogramControl { Dock = DockStyle.Fill };
            splitTop.Panel1.Controls.Add(_ddPlot);
            splitTop.Panel2.Controls.Add(_histPlot);
            splitV.Panel1.Controls.Add(splitTop);

            TableLayoutPanel freqPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            for (int i = 0; i < 3; i++) freqPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            _dgvFreqScore = AddFreqGroup(freqPanel, 0, "Distribusi Frekuensi Skor Total");
            _dgvFreqP = AddFreqGroup(freqPanel, 1, "Distribusi Frekuensi Nilai P");
            _dgvFreqR = AddFreqGroup(freqPanel, 2, "Distribusi Frekuensi Nilai R-pbis");
            splitV.Panel2.Controls.Add(freqPanel);

            tp.Controls.Add(splitV);
            return tp;
        }

        private DataGridView AddFreqGroup(TableLayoutPanel parent, int col, string title)
        {
            GroupBox gb = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(6) };
            DataGridView dgv = MakeStyledGrid();
            gb.Controls.Add(dgv);
            parent.Controls.Add(gb, col, 0);
            return dgv;
        }

        private TabPage BuildTabRespondents()
        {
            TabPage tp = new TabPage("6. Skor Peserta");
            tp.BackColor = Color.FromArgb(248, 250, 252);
            tp.Padding = new Padding(10);

            Panel topBar = new Panel { Dock = DockStyle.Top, Height = 34 };
            topBar.Controls.Add(new Label { Text = "Cari ID / Nama Peserta:", Location = new Point(2, 8), AutoSize = true });
            _txtRespSearch = new TextBox { Location = new Point(145, 4), Width = 220 };
            _txtRespSearch.TextChanged += (s, e) => RenderRespondentsGrid();
            topBar.Controls.Add(_txtRespSearch);

            _dgvRespondents = MakeStyledGrid();
            tp.Controls.Add(_dgvRespondents);
            tp.Controls.Add(topBar);
            return tp;
        }

        private DataGridView MakeStyledGrid()
        {
            DataGridView dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.RowHeadersVisible = false;
            dgv.ReadOnly = true;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 28;
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 8.8f);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 255);
            return dgv;
        }

        // ---------------- EVENT HANDLERS & LOGIC ----------------

        private AnalysisMode GetSelectedMode()
        {
            if (_rbClassic.Checked) return AnalysisMode.ClassicHeader;
            if (_rbMC.Checked) return AnalysisMode.MultipleChoice;
            return AnalysisMode.Binary;
        }

        private void SetSelectedMode(AnalysisMode mode)
        {
            _rbClassic.Checked = (mode == AnalysisMode.ClassicHeader);
            _rbMC.Checked = (mode == AnalysisMode.MultipleChoice);
            _rbBinary.Checked = (mode == AnalysisMode.Binary);
            UpdateModeControls();
        }

        private void UpdateModeControls()
        {
            bool isMC = _rbMC.Checked;
            bool isClassic = _rbClassic.Checked;
            _txtKeys.Enabled = isMC;
            _btnBrowseKey.Enabled = isMC;
            _cmbOptSet.Enabled = isMC;
            _chkHasHeader.Enabled = !isClassic;
            _chkHasId.Enabled = !isClassic;
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0) LoadDataFile(files[0]);
        }

        private void BrowseDataFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Pilih File Data Jawaban";
                ofd.Filter = "Semua File Didukung (*.ods;*.xlsx;*.csv;*.tsv;*.txt)|*.ods;*.xlsx;*.csv;*.tsv;*.txt|LibreOffice Calc (*.ods)|*.ods|Excel (*.xlsx)|*.xlsx|Teks & CSV (*.txt;*.csv)|*.txt;*.csv|Semua File (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK) LoadDataFile(ofd.FileName);
            }
        }

        private void LoadDataFile(string filePath)
        {
            try
            {
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                _sourceName = Path.GetFileName(filePath);
                _txtFilePath.Text = filePath;
                _txtPaste.Text = "";
                _txtKeys.Text = "";

                if (ext == ".ods" || ext == ".xlsx")
                {
                    _rawMatrix = (ext == ".ods") ? FileParsers.ReadOdsFile(filePath) : FileParsers.ReadXlsxFile(filePath);
                    _rawText = "";
                    if (FileParsers.IsClassicHeaderMatrix(_rawMatrix))
                    {
                        SetSelectedMode(AnalysisMode.ClassicHeader);
                        _statusLabel.Text = string.Format("Spreadsheet Format Header Klasik terdeteksi ({0}): {1} ({2} baris)", ext.ToUpperInvariant(), _sourceName, _rawMatrix.Count);
                    }
                    else
                    {
                        if (GetSelectedMode() == AnalysisMode.ClassicHeader) SetSelectedMode(AnalysisMode.MultipleChoice);
                        _statusLabel.Text = string.Format("File dimuat: {0} ({1} baris x {2} kolom)", _sourceName, _rawMatrix.Count, _rawMatrix.Count > 0 ? _rawMatrix[0].Count : 0);
                    }
                }
                else
                {
                    string txt = File.ReadAllText(filePath);
                    _rawText = txt;
                    if (FileParsers.IsClassicHeaderText(txt))
                    {
                        SetSelectedMode(AnalysisMode.ClassicHeader);
                        _rawMatrix = null;
                        _txtPaste.Text = txt;
                        _statusLabel.Text = "File Teks Format Header Klasik terdeteksi: " + _sourceName;
                    }
                    else
                    {
                        _rawMatrix = FileParsers.ParseDelimitedText(txt);
                        if (FileParsers.IsClassicHeaderMatrix(_rawMatrix))
                        {
                            SetSelectedMode(AnalysisMode.ClassicHeader);
                            _statusLabel.Text = "Header Klasik terdeteksi pada file: " + _sourceName;
                        }
                        else
                        {
                            if (GetSelectedMode() == AnalysisMode.ClassicHeader) SetSelectedMode(AnalysisMode.MultipleChoice);
                            _statusLabel.Text = string.Format("File dimuat: {0} ({1} baris)", _sourceName, _rawMatrix.Count);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca file:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BrowseKeyFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Pilih File Kunci Jawaban";
                ofd.Filter = "Spreadsheet & Teks (*.xlsx;*.ods;*.csv;*.txt)|*.xlsx;*.ods;*.csv;*.txt|Semua File (*.*)|*.*";
                if (ofd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string ext = Path.GetExtension(ofd.FileName).ToLowerInvariant();
                    List<List<string>> mat = (ext == ".xlsx") ? FileParsers.ReadXlsxFile(ofd.FileName)
                        : (ext == ".ods" ? FileParsers.ReadOdsFile(ofd.FileName) : FileParsers.ParseDelimitedText(File.ReadAllText(ofd.FileName)));
                    List<string> keys = new List<string>();
                    if (mat.Count >= 4 && mat[0].Count == 2)
                    {
                        int st = System.Text.RegularExpressions.Regex.IsMatch(mat[0][0], @"^(item|soal|no)", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? 1 : 0;
                        for (int r = st; r < mat.Count; r++) if (!string.IsNullOrWhiteSpace(mat[r][1])) keys.Add(mat[r][1].Trim().ToUpperInvariant());
                    }
                    else if (mat.Count > 0)
                    {
                        var row = (mat.Count >= 2 && System.Text.RegularExpressions.Regex.IsMatch(mat[0][0], @"^(soal|item|no|peserta)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) ? mat[1] : mat[0];
                        foreach (string v in row)
                            if (!string.IsNullOrWhiteSpace(v) && !System.Text.RegularExpressions.Regex.IsMatch(v.Trim(), @"^(key|kunci|jawaban)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                                keys.Add(v.Trim().ToUpperInvariant());
                    }
                    _txtKeys.Text = string.Join(",", keys);
                    _statusLabel.Text = string.Format("Kunci jawaban dimuat ({0} soal).", keys.Count);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal membaca file kunci:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private AnalysisConfig BuildConfig()
        {
            string optPref = "auto";
            if (_cmbOptSet.SelectedIndex >= 0)
            {
                string sel = _cmbOptSet.SelectedItem.ToString();
                int sp = sel.IndexOf(' ');
                optPref = sp > 0 ? sel.Substring(0, sp) : "auto";
            }
            FormulaMode fm = _cmbFormula.SelectedIndex == 0 ? FormulaMode.ClassicUncorrected
                : (_cmbFormula.SelectedIndex == 1 ? FormulaMode.ClassicCorrected : FormulaMode.StandardCtt);

            return new AnalysisConfig {
                FormulaMode = fm,
                OptionSetPref = optPref,
                VeryHard = (double)_numVeryHard.Value,
                Hard = (double)_numHard.Value,
                Easy = (double)_numEasy.Value,
                VeryEasy = (double)_numVeryEasy.Value,
                DiscLow = (double)_numDiscLow.Value,
                DiscGood = (double)_numDiscGood.Value,
                UliPct = (double)_numUliPct.Value,
                DistMinPct = (double)_numDistMin.Value
            };
        }

        private void RunAnalysis(bool keepParsed)
        {
            try
            {
                if (!keepParsed)
                {
                    string pasted = _txtPaste.Text.Trim();
                    string textCheck = pasted.Length > 0 ? pasted : _rawText;
                    List<List<string>> mat = _rawMatrix;
                    if (pasted.Length > 0 && !FileParsers.IsClassicHeaderText(pasted))
                        mat = FileParsers.ParseDelimitedText(pasted);

                    if (textCheck.Length > 0 && FileParsers.IsClassicHeaderText(textCheck))
                    {
                        SetSelectedMode(AnalysisMode.ClassicHeader);
                        _parsed = FileParsers.ParseClassicHeaderText(textCheck, string.IsNullOrEmpty(_sourceName) ? "Teks Header Klasik" : _sourceName);
                    }
                    else if (mat != null && FileParsers.IsClassicHeaderMatrix(mat))
                    {
                        SetSelectedMode(AnalysisMode.ClassicHeader);
                        _parsed = FileParsers.ParseClassicHeaderMatrix(mat, string.IsNullOrEmpty(_sourceName) ? "Spreadsheet Header Klasik" : _sourceName);
                    }
                    else if (GetSelectedMode() == AnalysisMode.ClassicHeader)
                    {
                        if (textCheck.Length > 0) _parsed = FileParsers.ParseClassicHeaderText(textCheck, _sourceName);
                        else if (mat != null) _parsed = FileParsers.ParseClassicHeaderMatrix(mat, _sourceName);
                        else throw new Exception("Silakan pilih file data (.ods / .xlsx / .txt) atau klik Contoh Data.");
                    }
                    else
                    {
                        if (mat == null) throw new Exception("Silakan pilih file data (.ods / .xlsx / .csv / .txt) atau paste tabel dari Excel.");
                        _parsed = FileParsers.ParseTabularMatrix(mat, GetSelectedMode(), _chkHasHeader.Checked, _chkHasId.Checked, _txtKeys.Text, string.IsNullOrEmpty(_sourceName) ? "Copy-Paste" : _sourceName);
                        if (_parsed.Mode == AnalysisMode.MultipleChoice && string.IsNullOrWhiteSpace(_txtKeys.Text))
                            _txtKeys.Text = string.Join(",", _parsed.Keys);
                    }
                }

                AnalysisConfig cfg = BuildConfig();
                _result = PsychometricEngine.Analyze(_parsed, cfg, _txtRunTitle.Text.Trim());

                RenderAll();
                if (!keepParsed) _tabs.SelectedIndex = 1; // Switch to Results tab automatically!

                string fName = cfg.FormulaMode == FormulaMode.ClassicUncorrected ? "Klasik CTT" : (cfg.FormulaMode == FormulaMode.ClassicCorrected ? "Klasik Terkoreksi" : "Standar CTT");
                _statusLabel.Text = string.Format("Analisis selesai ({0}): {1} peserta x {2} soal ({3} diskor) | Alpha = {4} | Mean = {5}",
                    fName, _result.N, _result.K, _result.KScored, Exporters.Fmt(_result.Summary.Alpha, 3), Exporters.Fmt(_result.Summary.Mean, 3));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Tidak dapat menjalankan analisis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RenderAll()
        {
            if (_result == null) return;
            TestSummary s = _result.Summary;
            _lblKpi1.Text = string.Format("{0} peserta / {1} soal\nLow (<= {2}): {3} | High (>= {4}): {5}",
                _result.N, _result.KScored, s.LowCutoff, s.LowGroupN, s.HighCutoff, s.HighGroupN);
            _lblKpi2.Text = string.Format("Mean: {0} ({1}%)\nSD: {2} | Var: {3}",
                Exporters.Fmt(s.Mean, 3), Exporters.Fmt(s.MeanPct, 1), Exporters.Fmt(s.SD, 3), Exporters.Fmt(s.Variance, 3));
            _lblKpi3.Text = string.Format("Mean P: {0}\nMean R: {1} | R-bis: {2}",
                Exporters.Fmt(s.MeanP, 3), Exporters.Fmt(s.MeanRpbis, 3), Exporters.Fmt(s.MeanBiserial, 3));
            _lblKpi4.Text = string.Format("Alpha: {0}\nSEM: {1}",
                Exporters.Fmt(s.Alpha, 3), Exporters.Fmt(s.SEM, 3));
            _lblKpi5.Text = string.Format("Baik: {0} | Tinjau: {1}\nKritis: {2} (Flag: {3})",
                s.GoodCount, s.WarnCount, s.DangerCount, s.FlaggedCount);

            _lblRelStrip.Text = string.Format(
                "Min: {0}  |  Median: {1}  |  Max: {2}  |  Skew: {3}  |  Kurtosis: {4}  |  S-B First-Last: {5}  |  S-B Odd-Even: {6}   (Tips: Edit kolom 'Kunci' di tabel untuk simulasi ulang live; klik ganda baris untuk Option Statistics)",
                s.Min, Exporters.Fmt(s.Median, 1), s.Max, Exporters.Fmt(s.Skew, 3), Exporters.Fmt(s.Kurtosis, 3),
                Exporters.Fmt(s.SBFirstLast, 3), Exporters.Fmt(s.SBOddEven, 3));

            RenderItemsGrid();
            _txtClassicOutput.Text = Exporters.GenerateClassicTextReport(_result, "OUTPUT.txt");
            RenderOptionsTab();
            RenderChartsAndFreq();
            RenderRespondentsGrid();
        }

        private void RenderItemsGrid()
        {
            if (_result == null) return;
            _updatingGrid = true;
            try
            {
                bool isMC = (_result.Mode == AnalysisMode.MultipleChoice || _result.Mode == AnalysisMode.ClassicHeader);
                string search = _txtItemSearch.Text.Trim().ToLowerInvariant();
                int filterIdx = _cmbItemFilter.SelectedIndex;

                List<ItemResult> list = _result.Items.Where(it => {
                    if (search.Length > 0 && !it.Name.ToLowerInvariant().Contains(search) && !it.Index.ToString().Contains(search)) return false;
                    if (filterIdx == 1) return it.OverallStatus == "good";
                    if (filterIdx == 2) return it.Flags.Count > 0;
                    if (filterIdx == 3) return !double.IsNaN(it.P) && it.P < _result.Config.Hard;
                    if (filterIdx == 4) return !double.IsNaN(it.P) && it.P > _result.Config.Easy;
                    if (filterIdx == 5) return double.IsNaN(it.Rpbis) || it.Rpbis < _result.Config.DiscLow;
                    if (filterIdx == 6) return it.SuspectWrongKey;
                    return true;
                }).ToList();

                _dgvItems.Columns.Clear();
                _dgvItems.Rows.Clear();

                _dgvItems.Columns.Add("No", "No");
                _dgvItems.Columns.Add("Soal", "Soal");
                _dgvItems.Columns.Add("Kunci", "Kunci");
                _dgvItems.Columns.Add("N", "N");
                _dgvItems.Columns.Add("Benar", "Benar");
                _dgvItems.Columns.Add("Omit", "Omit");
                _dgvItems.Columns.Add("P", "Kesukaran (P)");
                _dgvItems.Columns.Add("KatP", "Kategori P");
                _dgvItems.Columns.Add("Rpbis", "R-pbis");
                _dgvItems.Columns.Add("Rbis", "R-bis");
                _dgvItems.Columns.Add("Disc", "Disc. Index");
                _dgvItems.Columns.Add("AlphaWO", "Alpha w/o");
                _dgvItems.Columns.Add("Flag", "Flag CTT");
                _dgvItems.Columns.Add("Ket", "Keterangan");

                foreach (DataGridViewColumn col in _dgvItems.Columns)
                {
                    col.ReadOnly = !(isMC && col.Name == "Kunci");
                    if (col.Name == "No" || col.Name == "Kunci") col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    else if (col.Name == "N" || col.Name == "Benar" || col.Name == "Omit" || col.Name == "P" || col.Name == "Rpbis" || col.Name == "Rbis" || col.Name == "Disc" || col.Name == "AlphaWO")
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                _dgvItems.Columns["Kunci"].Visible = isMC;

                foreach (ItemResult it in list)
                {
                    string ket = it.Flags.Count > 0 ? string.Join("; ", it.Flags.Select(f => f.Code + ": " + f.Text).ToArray()) : "Baik";
                    int rowIdx = _dgvItems.Rows.Add(
                        it.Index, it.Name + (it.Scored ? "" : " [N]"), it.Key, it.N, it.Correct, it.Omit,
                        Exporters.Fmt(it.P, 3), it.DiffCat, Exporters.Fmt(it.Rpbis, 3), Exporters.Fmt(it.Rbis, 3),
                        Exporters.Fmt(it.Uli, 3), Exporters.Fmt(it.AlphaDrop, 3),
                        string.IsNullOrEmpty(it.FlagCodes) ? "-" : it.FlagCodes, ket
                    );
                    DataGridViewRow row = _dgvItems.Rows[rowIdx];
                    row.Tag = it.Index - 1;
                    if (it.OverallStatus == "danger") row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                    else if (it.OverallStatus == "warning") row.DefaultCellStyle.BackColor = Color.FromArgb(254, 249, 195);
                    if (isMC) row.Cells["Kunci"].Style.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
                }
            }
            finally { _updatingGrid = false; }
        }

        private void DgvItems_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_updatingGrid || _parsed == null || e.RowIndex < 0) return;
            if (_dgvItems.Columns[e.ColumnIndex].Name != "Kunci") return;
            int itemIdx = (int)_dgvItems.Rows[e.RowIndex].Tag;
            string newKey = Convert.ToString(_dgvItems.Rows[e.RowIndex].Cells[e.ColumnIndex].Value ?? "").Trim().ToUpperInvariant();
            if (newKey.Length > 0 && itemIdx >= 0 && itemIdx < _parsed.Keys.Count)
            {
                _parsed.Keys[itemIdx] = newKey;
                if (_parsed.Mode == AnalysisMode.MultipleChoice) _txtKeys.Text = string.Join(",", _parsed.Keys);
                RunAnalysis(true);
            }
        }

        private void DgvItems_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || _result == null || _result.Mode == AnalysisMode.Binary) return;
            int itemIdx = (int)_dgvItems.Rows[e.RowIndex].Tag;
            _chkOnlyFlaggedOpt.Checked = false;
            RenderOptionsTab(itemIdx);
            _tabs.SelectedIndex = 3;
        }

        private void RenderOptionsTab(int selectItemIdx = -1)
        {
            _lstOptItems.Items.Clear();
            _optListMap.Clear();
            if (_result == null || _result.Mode == AnalysisMode.Binary)
            {
                _lblOptItemHeader.Text = "Option Statistics hanya tersedia pada mode Pilihan Ganda / Header Klasik.";
                _dgvOptions.DataSource = null;
                _dgvOptions.Rows.Clear();
                _quantilePlot.SetItem(null, null);
                return;
            }

            bool onlyFlagged = _chkOnlyFlaggedOpt.Checked;
            int listTarget = 0;
            for (int i = 0; i < _result.Items.Count; i++)
            {
                ItemResult it = _result.Items[i];
                if (onlyFlagged && it.Flags.Count == 0 && it.IneffectiveDistCount == 0) continue;
                string tag = it.Flags.Count > 0 ? (" [" + it.FlagCodes + "]") : "";
                _lstOptItems.Items.Add(string.Format("{0}. {1}{2}", it.Index, it.Name, tag));
                _optListMap.Add(i);
                if (i == selectItemIdx) listTarget = _optListMap.Count - 1;
            }
            if (_lstOptItems.Items.Count > 0) _lstOptItems.SelectedIndex = listTarget;
            else RenderSelectedOptionDetail();
        }

        private void RenderSelectedOptionDetail()
        {
            if (_result == null || _lstOptItems.SelectedIndex < 0 || _lstOptItems.SelectedIndex >= _optListMap.Count)
            {
                _dgvOptions.Rows.Clear();
                _quantilePlot.SetItem(null, null);
                return;
            }

            int idx = _optListMap[_lstOptItems.SelectedIndex];
            ItemResult it = _result.Items[idx];
            _lblOptItemHeader.Text = string.Format("{0} (No. {1})  |  Kunci: {2}  |  P = {3}  |  R-pbis = {4}  |  R-bis = {5}  |  Flag: {6}",
                it.Name, it.Index, it.Key, Exporters.Fmt(it.P, 3), Exporters.Fmt(it.Rpbis, 3), Exporters.Fmt(it.Rbis, 3),
                string.IsNullOrEmpty(it.FlagCodes) ? "Baik" : it.FlagCodes);

            _dgvOptions.Columns.Clear();
            _dgvOptions.Rows.Clear();
            _dgvOptions.Columns.Add("Opsi", "Opsi");
            _dgvOptions.Columns.Add("N", "N");
            _dgvOptions.Columns.Add("Prop", "Prop.");
            _dgvOptions.Columns.Add("Low", "Low");
            _dgvOptions.Columns.Add("High", "High");
            _dgvOptions.Columns.Add("Rpbis", "R-pbis");
            _dgvOptions.Columns.Add("Rbis", "R-bis");
            _dgvOptions.Columns.Add("Mean", "Mean Skor");
            _dgvOptions.Columns.Add("SD", "SD Skor");
            _dgvOptions.Columns.Add("Status", "Evaluasi");

            foreach (OptionStat d in it.Distractors)
            {
                int ri = _dgvOptions.Rows.Add(
                    d.Option + (d.IsKey ? " *" : (d.IsBetterThanKey ? " ?" : "")),
                    d.Count, Exporters.Fmt(d.Prop, 3), Exporters.Fmt(d.LowProp, 3), Exporters.Fmt(d.HighProp, 3),
                    Exporters.Fmt(d.Rpbis, 3), Exporters.Fmt(d.Rbis, 3), Exporters.Fmt(d.Mean, 3), Exporters.Fmt(d.SD, 3), d.Status
                );
                if (d.IsKey) _dgvOptions.Rows[ri].DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
                else if (d.IsBetterThanKey) _dgvOptions.Rows[ri].DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
            }
            if (it.NotAdmin > 0)
                _dgvOptions.Rows.Add("Not Admin", it.NotAdmin, "-", "-", "-", "-", "-", "-", "-", "Tidak diujikan");

            _quantilePlot.SetItem(it, _result.QLabels);
        }

        private void RenderChartsAndFreq()
        {
            _ddPlot.SetData(_result);
            _histPlot.SetData(_result);
            FillFreqGrid(_dgvFreqScore, "Skor", _result.ScoreFreq);
            FillFreqGrid(_dgvFreqP, "Rentang P", _result.PFreq);
            FillFreqGrid(_dgvFreqR, "Rentang R-pbis", _result.RFreq);
        }

        private void FillFreqGrid(DataGridView dgv, string col1, List<FreqBin> bins)
        {
            dgv.Columns.Clear();
            dgv.Rows.Clear();
            dgv.Columns.Add("Lbl", col1);
            dgv.Columns.Add("Cnt", "Frekuensi");
            dgv.Columns["Cnt"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (FreqBin b in bins) dgv.Rows.Add(b.Label, b.Count);
        }

        private void RenderRespondentsGrid()
        {
            if (_result == null) return;
            string q = _txtRespSearch.Text.Trim().ToLowerInvariant();
            _dgvRespondents.Columns.Clear();
            _dgvRespondents.Rows.Clear();
            _dgvRespondents.Columns.Add("Rank", "Peringkat");
            _dgvRespondents.Columns.Add("Id", "ID / Nama Peserta");
            _dgvRespondents.Columns.Add("Score", "Skor Benar");
            _dgvRespondents.Columns.Add("Pct", "Nilai (0-100)");
            _dgvRespondents.Columns.Add("Omit", "Omit");
            _dgvRespondents.Columns.Add("Grp", "Kelompok ULI");
            _dgvRespondents.Columns.Add("Q", "Kuantil");

            foreach (RespondentResult r in _result.Respondents)
            {
                if (q.Length > 0 && !r.Id.ToLowerInvariant().Contains(q)) continue;
                int ri = _dgvRespondents.Rows.Add(r.Rank, r.Id, r.Score + " / " + _result.KScored, Exporters.Fmt(r.Pct, 1), r.Omits, r.Group, r.Quantile);
                if (r.Group == "Atas") _dgvRespondents.Rows[ri].DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
                else if (r.Group == "Bawah") _dgvRespondents.Rows[ri].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
            }
        }

        // ---------------- SAMPLES & EXPORTS ----------------

        private void LoadSampleClassic()
        {
            SetSelectedMode(AnalysisMode.ClassicHeader);
            string txt = FileParsers.GetSampleClassicText();
            _rawText = txt;
            _rawMatrix = null;
            _sourceName = "Contoh_Header_Klasik.txt";
            _txtFilePath.Text = "(Data Contoh Bawaan: 10 Soal x 40 Peserta)";
            _txtRunTitle.Text = "Ujicoba Tes Prestasi Belajar";
            _txtPaste.Text = txt;
            RunAnalysis(false);
        }

        private void LoadSamplePG()
        {
            SetSelectedMode(AnalysisMode.MultipleChoice);
            _chkHasHeader.Checked = true;
            _chkHasId.Checked = true;
            _txtKeys.Text = "";
            _rawMatrix = FileParsers.GenerateSamplePG();
            _rawText = "";
            _sourceName = "Contoh_Pilihan_Ganda.xlsx";
            _txtFilePath.Text = "(Data Contoh Bawaan: 20 Soal x 60 Peserta)";
            _txtRunTitle.Text = "Simulasi Pilihan Ganda 20 Soal";
            _txtPaste.Text = string.Join("\r\n", _rawMatrix.Select(r => string.Join("\t", r.ToArray())).ToArray());
            RunAnalysis(false);
        }

        private void ResetAll()
        {
            _rawMatrix = null; _rawText = ""; _sourceName = ""; _parsed = null; _result = null;
            _txtFilePath.Text = ""; _txtRunTitle.Text = ""; _txtKeys.Text = ""; _txtPaste.Text = "";
            _txtClassicOutput.Text = "";
            _dgvItems.Rows.Clear(); _dgvOptions.Rows.Clear(); _dgvRespondents.Rows.Clear();
            _ddPlot.SetData(null); _histPlot.SetData(null); _quantilePlot.SetItem(null, null);
            _statusLabel.Text = "Data direset.";
        }

        private void ExportClassicTxt()
        {
            if (_result == null) { MessageBox.Show("Jalankan analisis terlebih dahulu.", "Info"); return; }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Text File (*.txt)|*.txt", FileName = "OUTPUT_CTT.txt" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, Exporters.GenerateClassicTextReport(_result, Path.GetFileName(sfd.FileName)));
                    _statusLabel.Text = "Berhasil disimpan: " + sfd.FileName;
                }
            }
        }

        private void ExportInputTxt()
        {
            if (_parsed == null || _parsed.Mode == AnalysisMode.Binary)
            {
                MessageBox.Show("Export Input Header Klasik (.txt) hanya tersedia untuk mode Pilihan Ganda / Format Header Klasik.", "Info");
                return;
            }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Text File (*.txt)|*.txt", FileName = "INPUT_CTT.txt" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, Exporters.BuildClassicInputTxt(_parsed));
                    _statusLabel.Text = "Berhasil disimpan: " + sfd.FileName;
                }
            }
        }

        private void ExportXlsx()
        {
            if (_result == null) { MessageBox.Show("Jalankan analisis terlebih dahulu.", "Info"); return; }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "Laporan_Analisis_Butir_Soal.xlsx" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    Exporters.ExportXlsx(_result, sfd.FileName);
                    _statusLabel.Text = "Berhasil disimpan: " + sfd.FileName;
                }
            }
        }

        private void ExportCsv()
        {
            if (_result == null) { MessageBox.Show("Jalankan analisis terlebih dahulu.", "Info"); return; }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File (*.csv)|*.csv", FileName = "Hasil_Analisis_Butir_Soal.csv" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    Exporters.ExportCsvItems(_result, sfd.FileName);
                    _statusLabel.Text = "Berhasil disimpan: " + sfd.FileName;
                }
            }
        }

        private void SaveTemplate(bool binary)
        {
            using (SaveFileDialog sfd = new SaveFileDialog {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = binary ? "Template_Skor_Biner.xlsx" : "Template_Pilihan_Ganda.xlsx"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    Exporters.ExportTemplateXlsx(binary, sfd.FileName);
                    _statusLabel.Text = "Template disimpan: " + sfd.FileName;
                }
            }
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "OpenCTT - Aplikasi Native Windows Analisis Butir Soal (Classical Test Theory)\n\n"
                + "Perangkat lunak alternatif gratis & open source untuk analisis psikometri tes objektif.\n"
                + "Mendukung input .ods (LibreOffice), .xlsx (Excel), .csv, dan .txt format header klasik.\n"
                + "Output: Laporan Teks Klasik (.txt), Excel (.xlsx), CSV, serta Grafik Interaktif.\n\n"
                + "Lisensi: MIT (Free & Open Source, 100% Offline).",
                "Tentang OpenCTT", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
