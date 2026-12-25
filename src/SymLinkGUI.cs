using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;

class MainForm : Form, IMessageFilter
{
    // Theme
    static readonly Color Bg = Color.FromArgb(24, 24, 28);
    internal static readonly Color PanelBg = Color.FromArgb(34, 34, 40);
    static readonly Color AccentBlue = Color.FromArgb(76, 139, 245);
    static readonly Color Amber = Color.FromArgb(200, 60, 40);
    internal static readonly Color TextColor = Color.FromArgb(230, 230, 236);
    internal static readonly Color Muted = Color.FromArgb(150, 150, 160);
    internal static readonly Color Danger = Color.FromArgb(232, 80, 80);
    static readonly Color Success = Color.FromArgb(80, 200, 120);

    Color currentAccent = AccentBlue;

    Panel titleBar;
    Label titleLabel;
    ModernButton btnClose, btnMin;
    Panel pnlStage1, pnlStage2, pnlStage3;
    CircleCloseButton btnStageClose;
    Timer hoverTimer;
    bool closeRed = false;
    int currentStage = 1;
    Label lblDropTitle, lblDropHint, lblDropIcon;
    Panel dropZone;

    ListView listView, lvVerify;
    ImageList imageList;

    ModernButton btnClear, btnRemove;
    DarkComboBox txtDest;
    ModernButton btnBrowse;
    CheckBox chkJunction;
    ToggleSwitch btnToggleMode;
    Label lblModeText;

    ModernButton btnCreate;
    Label lblDone, lblOKCount, lblFailCount;
    ModernButton btnOpenDest, btnReset, btnGitHub, btnKofi, btnOptions, btnCloseOpt;
    Label lblVersion;
    ModernButton btnVerifyGitHub, btnVerifyKofi;
    Label lblVerifyVersion;
    ModernButton btnVerifyBrowse, btnVerifyScan, btnVerifyOpen, btnVerifyRemove, btnVerifyExport, btnVerifyCopy;
    DarkComboBox txtVerifyFolder;
    CheckBox chkVerifyRecursive, chkVerifyBrokenOnly;
    Label lblVerifySummary, lblVerifyStatus;
    TextBox txtVerifySearch;
    ContextMenuStrip cmsVerify;
    Timer verifyScanTimer;
    System.Windows.Forms.Timer verifyTooltipTimer;
    int verifyScanDots = 0;
    ToggleSwitch togMode;

    Panel pnlOptions;
    ToggleSwitch togView, togDefault;
    bool optionsOpen = false;
    Timer slideTimer;
    int slideStep, slideStartWidth, slideTargetWidth;

    Dictionary<int, bool> results = new Dictionary<int, bool>();
    Dictionary<int, string> failReasons = new Dictionary<int, string>();
    List<string> items = new List<string>();

    Timer animTimer;
    Size animStart, animTarget;
    int animStep;

    Point dragStart;
    bool dragging;

    ToolTip toolTip;

    bool overwriteMode = false;
    bool gridView = false;
    bool defaultOverwrite = false;
    int opacityPercent = 90;
    MetallicSlider slOpacity;
    Label lblOpacityVal;

    public MainForm()
    {
        Text = "Symbolic Link Creator";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);
        BackColor = Bg;
        ForeColor = TextColor;
        TopMost = true;
        KeyPreview = true;
                Size = new Size(280, 280);
        MinimumSize = new Size(280, 280);
        DoubleBuffered = true;
        Application.AddMessageFilter(this);

        RestoreSettings();
        Opacity = opacityPercent / 100f;

        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icons8-link.ico"))
        {
            if (s != null) Icon = new Icon(s);
        }

        ApplyRounded(this, 12);

        toolTip = new ToolTip { AutoPopDelay = 32767, InitialDelay = 400, ShowAlways = true };

        // Title bar
        titleBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = PanelBg };
        titleLabel = new Label
        {
            Text = "Symbolic Link Creator",
            ForeColor = TextColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(12, 8),
            AutoSize = true
        };
        btnMin = MakeIconButton("—");
        btnMin.Location = new Point(Width - 64, 2);
        btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
        btnClose = MakeIconButton("✕");
        btnClose.Location = new Point(Width - 32, 2);
        btnClose.Click += (s, e) => Close();
        togMode = new ToggleSwitch { LeftText = "Create", RightText = "Verify", OnTint = Color.FromArgb(70, 76, 139, 245), OffTint = Color.FromArgb(40, 40, 48) };
        togMode.Size = new Size(96, 26);
        togMode.Location = new Point(140, 3);
        togMode.Click += (s, e) => SwitchMode(togMode.IsOn);
        titleBar.Controls.AddRange(new Control[] { titleLabel, togMode, btnMin, btnClose });
        WireDrag(titleBar);

        // Stage 1: drop (full background)
        pnlStage1 = new Panel { Dock = DockStyle.Fill, BackColor = Bg };
        dropZone = new Panel { Dock = DockStyle.Fill, BackColor = PanelBg };
        dropZone.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(currentAccent, 2) { DashStyle = DashStyle.Dash })
            using (var path = RoundedRect(new Rectangle(6, 6, dropZone.ClientSize.Width - 12, dropZone.ClientSize.Height - 12), 6))
                e.Graphics.DrawPath(pen, path);
        };
        lblDropIcon = new Label
        {
            Text = "⬇",
            Font = new Font("Segoe UI Emoji", 40F),
            ForeColor = currentAccent,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false
        };
        lblDropIcon.Height = TextRenderer.MeasureText(lblDropIcon.Text, lblDropIcon.Font).Height + 4;
        lblDropTitle = new Label
        {
            Text = "Drop files or folders",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = TextColor,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Height = 24
        };
        lblDropHint = new Label
        {
            Text = "Drag items from Explorer",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Muted,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoSize = false,
            Height = 18
        };
        dropZone.Controls.AddRange(new Control[] { lblDropIcon, lblDropTitle, lblDropHint });
        WireDrag(dropZone);
        dropZone.Resize += (s, e) =>
        {
            int totalH = lblDropIcon.Height + lblDropTitle.Height + lblDropHint.Height + 12;
            int y = Math.Max(8, (dropZone.ClientSize.Height - totalH) / 2);
            int w = dropZone.ClientSize.Width - 24;
            lblDropIcon.Width = w;
            lblDropIcon.Location = new Point(12, y);
            lblDropTitle.Width = w;
            lblDropTitle.Location = new Point(12, y + lblDropIcon.Height + 10);
            lblDropHint.Width = w;
            lblDropHint.Location = new Point(12, y + lblDropIcon.Height + lblDropTitle.Height + 16);
        };
        btnStageClose = new CircleCloseButton { Location = new Point(280 - 24 - 8, 8), Visible = false };
        btnStageClose.Click += (s, e) => Close();
        pnlStage1.Controls.Add(dropZone);
        pnlStage1.Controls.Add(btnStageClose);
        btnStageClose.BringToFront();
        pnlStage1.Resize += (s, e) => btnStageClose.Location = new Point(pnlStage1.ClientSize.Width - btnStageClose.Width - 8, 8);

        // Stage 2
        pnlStage2 = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Bg, Padding = new Padding(16), Visible = false };
        pnlStage3 = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Bg, Padding = new Padding(16), Visible = false };

        var lblItems = new Label { Text = "Dropped items", ForeColor = TextColor, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(60, 16), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left };

        btnClear = MakeButton("Clear All", PanelBg, TextColor);
        btnClear.Size = new Size(84, 26);
        btnClear.Location = new Point(0, 12);
        btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRemove = MakeButton("Remove", PanelBg, TextColor);
        btnRemove.Size = new Size(80, 26);
        btnRemove.Location = new Point(0, 12);
        btnRemove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRemove.Enabled = false;

        imageList = new ImageList { ImageSize = new Size(48, 48), ColorDepth = ColorDepth.Depth32Bit };
        listView = new ListView
        {
            Location = new Point(16, 44),
            Size = new Size(416, 216),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = BorderStyle.None,
            BackColor = PanelBg,
            ForeColor = TextColor,
            FullRowSelect = true,
            MultiSelect = true,
            HideSelection = false,
            LargeImageList = imageList,
            SmallImageList = imageList
        };
        listView.Columns.Add("Name", 250);
        listView.Columns.Add("Type", 90);
        listView.Columns.Add("Status", 180);
        listView.SelectedIndexChanged += (s, e) => btnRemove.Enabled = listView.SelectedItems.Count > 0;
        listView.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Delete && listView.SelectedItems.Count > 0)
            {
                RemoveSelectedItems();
                e.Handled = true;
            }
        };

        var lblDest = new Label { Text = "Destination", ForeColor = TextColor, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(16, 266), AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left };
        txtDest = new DarkComboBox
        {
            Location = new Point(16, 292),
            Size = new Size(318, 26),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        txtDest.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        RestoreDestination();
        btnBrowse = MakeButton("Browse", AccentBlue, Color.White);
        btnBrowse.Size = new Size(80, 26);
        btnBrowse.Location = new Point(0, 292);
        btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;

        chkJunction = new CheckBox
        {
            Text = "Junctions (folders only, no admin)",
            ForeColor = TextColor,
            Location = new Point(160, 354),
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Size = new Size(250, 22),
            BackColor = Color.Transparent
        };
        toolTip.SetToolTip(chkJunction, "Junction mode links two folders on the same drive.\nWindows and apps treat the junction as the source folder.\nIt works for folders only and needs no admin rights.");

        btnToggleMode = new ToggleSwitch { OnTint = Color.FromArgb(85, 200, 60, 40), OffTint = Color.FromArgb(85, 50, 190, 110) };
        btnToggleMode.Size = new Size(120, 42);
        btnToggleMode.Location = new Point(16, 344);
        btnToggleMode.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        btnToggleMode.Click += (s, e) => { overwriteMode = !overwriteMode; UpdateToggleMode(); };
        lblModeText = new Label
        {
            Text = "Skip existing?",
            ForeColor = TextColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Location = new Point(6, 320),
            Size = new Size(140, 20),
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.Top | AnchorStyles.Left
        };

        btnOptions = MakeButton("☰", PanelBg, TextColor);
        btnOptions.Size = new Size(36, 28);
        btnOptions.Location = new Point(16, 12);
        btnOptions.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        btnOptions.MenuIcon = true;
        btnOptions.AccessibleName = "Options";
        btnOptions.Click += (s, e) => ToggleOptions();

        btnCreate = MakeButton("Create Symbolic Links", AccentBlue, Color.White);
        btnCreate.Size = new Size(528, 40);
        btnCreate.Location = new Point(16, 396);
        btnCreate.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        btnCreate.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        btnCreate.Click += OnCreate;

        lblDone = new Label { Location = new Point(16, 444), Size = new Size(300, 20), ForeColor = Muted };
        lblOKCount = new Label { Location = new Point(16, 444), Size = new Size(150, 20), ForeColor = Success, Visible = false };
        lblFailCount = new Label { Location = new Point(16, 444), Size = new Size(150, 20), ForeColor = Danger, Visible = false };

        btnOpenDest = MakeButton("Open Dest", PanelBg, TextColor);
        btnOpenDest.Size = new Size(96, 30);
        btnOpenDest.Location = new Point(16, 472);
        btnOpenDest.Click += (s, e) =>
        {
            string d = txtDest.Text.Trim();
            if (Directory.Exists(d))
            {
                try { Process.Start(new ProcessStartInfo(d) { UseShellExecute = true }); }
                catch { }
            }
        };
        btnReset = MakeButton("Reset", PanelBg, TextColor);
        btnReset.Size = new Size(74, 30);
        btnReset.Location = new Point(120, 472);
        btnReset.Click += (s, e) => { items.Clear(); results.Clear(); failReasons.Clear(); RefreshItemsView(); AnimateTo(new Size(280, 280)); ShowStage(1); };
        btnGitHub = MakeButton("GitHub", PanelBg, TextColor);
        btnGitHub.Size = new Size(96, 30);
        btnGitHub.Location = new Point(336, 472);
        var v = typeof(MainForm).Assembly.GetName().Version;
        lblVersion = new Label { Text = $"v{v.Major}.{v.Minor}.{v.Build}", ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoSize = true };
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("github_icon.png"))
        {
            if (s != null)
                using (var raw = new Bitmap(s))
                    btnGitHub.Icon = TintIcon(raw, 16, TextColor);
        }
        btnGitHub.Click += (s, e) =>
        {
            try { Process.Start(new ProcessStartInfo("https://github.com/IRocK93/Symbolic-Link-Creator") { UseShellExecute = true }); }
            catch { }
        };
        btnKofi = MakeButton("☕ Ko-fi", PanelBg, TextColor);
        btnKofi.Size = new Size(96, 30);
        btnKofi.Location = new Point(232, 472);
        btnKofi.Click += (s, e) =>
        {
            try { Process.Start(new ProcessStartInfo("https://ko-fi.com/IRocK") { UseShellExecute = true }); }
            catch { }
        };

        btnBrowse.Click += (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.SelectedPath = txtDest.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtDest.Text = dlg.SelectedPath;
            }
        };

        btnClear.Click += (s, e) => { items.Clear(); RefreshItemsView(); };
        btnRemove.Click += (s, e) => RemoveSelectedItems();

        // Options slide panel
        pnlOptions = new BufferedPanel
        {
            BackColor = Color.FromArgb(40, 40, 48),
            Width = 0,
            Height = 0,
            Visible = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
        };
        pnlOptions.Paint += (s, e) =>
        {
            using (var pen = new Pen(Color.FromArgb(80, 80, 90), 1))
                e.Graphics.DrawLine(pen, pnlOptions.Width - 1, 0, pnlOptions.Width - 1, pnlOptions.Height);
        };
        var lblOptTitle = new Label { Text = "Options", ForeColor = TextColor, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Location = new Point(12, 12), AutoSize = true };
        var lblView = new Label { Text = "Item view", ForeColor = Muted, Location = new Point(12, 46), AutoSize = true };
        togView = new ToggleSwitch { LeftText = "List", RightText = "Grid", OnTint = Color.FromArgb(70, 76, 139, 245), Size = new Size(120, 42), Location = new Point(12, 68) };
        togView.SetOn(gridView);
        var lblDef = new Label { Text = "Default behavior if file exists in destination", ForeColor = Muted, Location = new Point(12, 122), AutoSize = false, Size = new Size(172, 36) };
        togDefault = new ToggleSwitch { LeftText = "Skip", RightText = "Overwrite", OnTint = Color.FromArgb(85, 200, 60, 40), OffTint = Color.FromArgb(85, 50, 190, 110), Size = new Size(120, 42), Location = new Point(12, 164) };
        togDefault.SetOn(defaultOverwrite);
        var lblOpacity = new Label { Text = "Window opacity", ForeColor = Muted, Location = new Point(12, 220), AutoSize = true };
        lblOpacityVal = new Label { Text = opacityPercent + "%", ForeColor = TextColor, Location = new Point(12, 220), Size = new Size(172, 16), TextAlign = ContentAlignment.MiddleRight };
        slOpacity = new MetallicSlider { Minimum = 30, Maximum = 100, Value = opacityPercent, Location = new Point(12, 240) };
        slOpacity.ValueChanged += (s, e) =>
        {
            opacityPercent = slOpacity.Value;
            Opacity = opacityPercent / 100f;
            lblOpacityVal.Text = opacityPercent + "%";
            SaveSettings();
        };
        btnCloseOpt = MakeButton("Close", PanelBg, TextColor);
        btnCloseOpt.Size = new Size(172, 28);
        btnCloseOpt.Location = new Point(12, 0);
        btnCloseOpt.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        pnlOptions.Controls.AddRange(new Control[] { lblOptTitle, lblView, togView, lblDef, togDefault, lblOpacity, lblOpacityVal, slOpacity, btnCloseOpt });
        btnCloseOpt.Click += (s, e) => ToggleOptions();

        togView.Click += (s, e) => { gridView = togView.IsOn; ApplyViewMode(); SaveSettings(); };
        togDefault.Click += (s, e) => { defaultOverwrite = togDefault.IsOn; SaveSettings(); };

        toolTip.SetToolTip(btnOptions, "Options");
        toolTip.SetToolTip(btnClear, "Remove all items from the list");
        toolTip.SetToolTip(btnRemove, "Remove the selected items from the list");
        toolTip.SetToolTip(btnBrowse, "Choose the destination folder");
        toolTip.SetToolTip(btnCreate, "Create symbolic links in the destination folder");
        toolTip.SetToolTip(btnOpenDest, "Open the destination folder in File Explorer");
        toolTip.SetToolTip(btnReset, "Clear all items and return to the drop window");
        toolTip.SetToolTip(btnGitHub, "Open the project page on GitHub");
        toolTip.SetToolTip(btnKofi, "Support the project on Ko-fi");
        toolTip.SetToolTip(btnCloseOpt, "Close options");
        toolTip.SetToolTip(btnMin, "Minimize");
        toolTip.SetToolTip(btnClose, "Close");
        toolTip.SetToolTip(btnStageClose, "Close the drop window (Esc)");

        // Stage 3: verify links
        var lblVerifyTitle = new Label { Text = "Verify links", ForeColor = TextColor, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Location = new Point(16, 16), AutoSize = true };
        txtVerifyFolder = new DarkComboBox { Location = new Point(16, 44), Size = new Size(318, 26), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        txtVerifyFolder.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        btnVerifyBrowse = MakeButton("Browse", AccentBlue, Color.White);
        btnVerifyBrowse.Size = new Size(80, 26);
        btnVerifyBrowse.Location = new Point(342, 44);
        btnVerifyBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnVerifyBrowse.Click += (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.SelectedPath = txtVerifyFolder.Text;
                if (dlg.ShowDialog() == DialogResult.OK) txtVerifyFolder.Text = dlg.SelectedPath;
            }
        };
        chkVerifyRecursive = new CheckBox { Text = "Include subfolders", ForeColor = TextColor, Location = new Point(16, 76), Size = new Size(150, 22), BackColor = Color.Transparent, Checked = true };
        chkVerifyBrokenOnly = new CheckBox { Text = "Show broken only", ForeColor = TextColor, Location = new Point(180, 76), Size = new Size(150, 22), BackColor = Color.Transparent };
        chkVerifyBrokenOnly.CheckedChanged += (s, e) => RenderVerify();
        btnVerifyScan = MakeButton("Scan", AccentBlue, Color.White);
        btnVerifyScan.Size = new Size(120, 30);
        btnVerifyScan.Location = new Point(16, 104);
        btnVerifyScan.Click += async (s, e) => await ScanVerifyFolder();
        lblVerifyStatus = new Label { Text = "Ready", ForeColor = Muted, Location = new Point(144, 110), Size = new Size(120, 20) };
        txtVerifySearch = new TextBox { Location = new Point(360, 108), Size = new Size(160, 26), BackColor = PanelBg, ForeColor = TextColor, BorderStyle = BorderStyle.FixedSingle };
        txtVerifySearch.PlaceholderText = "Search file name";
        txtVerifySearch.TextChanged += (s, e) => RenderVerify();
        verifyScanTimer = new Timer { Interval = 400 };
        verifyScanTimer.Tick += (s, e) =>
        {
            verifyScanDots = (verifyScanDots + 1) % 4;
            lblVerifyStatus.Text = "Scanning" + new string('.', verifyScanDots + 1);
        };
        lvVerify = new ListView
        {
            View = View.Details,
            Location = new Point(16, 140),
            Size = new Size(416, 230),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = BorderStyle.None,
            BackColor = PanelBg,
            ForeColor = TextColor,
            FullRowSelect = true,
            MultiSelect = true,
            HideSelection = false,
            OwnerDraw = true
        };
        lvVerify.Columns.Add("Name (full path)", 360);
        lvVerify.Columns.Add("Target", 260);
        lblVerifySummary = new Label { Text = "No scan yet", ForeColor = Muted, Location = new Point(16, 378), Size = new Size(416, 20) };
        btnVerifyOpen = MakeButton("Open Folder", PanelBg, TextColor);
        btnVerifyOpen.Size = new Size(100, 30);
        btnVerifyOpen.Location = new Point(16, 472);
        btnVerifyOpen.Click += (s, e) =>
        {
            string d = txtVerifyFolder.Text.Trim();
            if (Directory.Exists(d)) try { Process.Start(new ProcessStartInfo(d) { UseShellExecute = true }); } catch { }
        };
        btnVerifyCopy = MakeButton("Copy Target", PanelBg, TextColor);
        btnVerifyCopy.Size = new Size(100, 30);
        btnVerifyCopy.Location = new Point(124, 472);
        btnVerifyCopy.Click += (s, e) =>
        {
            if (lvVerify.SelectedItems.Count == 0) return;
            var t = lvVerify.SelectedItems.Count > 0 ? lvVerify.SelectedItems[0].SubItems[2].Text : "";
            if (!string.IsNullOrEmpty(t)) try { Clipboard.SetText(t); } catch { }
        };
        btnVerifyRemove = MakeButton("Remove Broken", PanelBg, TextColor);
        btnVerifyRemove.Size = new Size(108, 30);
        btnVerifyRemove.Location = new Point(232, 472);
        btnVerifyRemove.Click += async (s, e) => await RemoveBrokenVerify();
        btnVerifyExport = MakeButton("Export", PanelBg, TextColor);
        btnVerifyExport.Size = new Size(88, 30);
        btnVerifyExport.Location = new Point(348, 472);
        btnVerifyExport.Click += (s, e) => ExportVerify();
        btnVerifyGitHub = MakeButton("GitHub", PanelBg, TextColor);
        btnVerifyGitHub.Size = new Size(96, 30);
        btnVerifyGitHub.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://github.com/IRocK93/Symbolic-Link-Creator") { UseShellExecute = true }); } catch { } };
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("github_icon.png"))
        {
            if (s != null)
                using (var raw = new Bitmap(s))
                    btnVerifyGitHub.Icon = TintIcon(raw, 16, TextColor);
        }
        btnVerifyKofi = MakeButton("☕ Ko-fi", PanelBg, TextColor);
        btnVerifyKofi.Size = new Size(96, 30);
        btnVerifyKofi.Click += (s, e) => { try { Process.Start(new ProcessStartInfo("https://ko-fi.com/IRocK") { UseShellExecute = true }); } catch { } };
        var vv = typeof(MainForm).Assembly.GetName().Version;
        lblVerifyVersion = new Label { Text = $"v{vv.Major}.{vv.Minor}.{vv.Build}", ForeColor = Muted, Font = new Font("Segoe UI", 8F), AutoSize = true };
        cmsVerify = new ContextMenuStrip();
        var miOpenLinkLoc = new ToolStripMenuItem("Open link location");
        var miOpenTargetLoc = new ToolStripMenuItem("Open target location");
        cmsVerify.Items.AddRange(new ToolStripItem[] { miOpenLinkLoc, miOpenTargetLoc });
        miOpenLinkLoc.Click += (s, e) =>
        {
            if (lvVerify.SelectedItems.Count == 0) return;
            string p = lvVerify.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(p)) return;
            try { Process.Start("explorer.exe", $"/select,\"{p}\""); } catch { }
        };
        miOpenTargetLoc.Click += (s, e) =>
        {
            if (lvVerify.SelectedItems.Count == 0) return;
            string p = lvVerify.SelectedItems[0].Tag as string;
            string target = verifyData.FirstOrDefault(d => d.path == p).target ?? "";
            if (string.IsNullOrEmpty(target)) return;
            try
            {
                if (File.Exists(target) || Directory.Exists(target))
                    Process.Start("explorer.exe", $"/select,\"{target}\"");
                else
                {
                    string d = Path.GetDirectoryName(target);
                    if (Directory.Exists(d)) Process.Start(new ProcessStartInfo(d) { UseShellExecute = true });
                }
            }
            catch { }
        };
        lvVerify.ContextMenuStrip = cmsVerify;
        lvVerify.DrawColumnHeader += (s, e) => e.DrawDefault = true;
        lvVerify.DrawItem += (s, e) => e.DrawDefault = false;
        lvVerify.DrawSubItem += (s, e) =>
        {
            e.DrawDefault = false;
            Color back = e.Item.Selected ? SystemColors.Highlight : lvVerify.BackColor;
            Color fore = e.Item.Selected ? SystemColors.HighlightText : e.Item.ForeColor;
            using (var br = new SolidBrush(back)) e.Graphics.FillRectangle(br, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, lvVerify.Font, e.Bounds, fore,
                TextFormatFlags.PathEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        };
        toolTip.SetToolTip(txtVerifyFolder, "Folder to scan for symbolic links and junctions");
        toolTip.SetToolTip(btnVerifyBrowse, "Choose the folder to scan");
        toolTip.SetToolTip(chkVerifyRecursive, "Scan subfolders too");
        toolTip.SetToolTip(chkVerifyBrokenOnly, "Show only links whose target is missing");
        toolTip.SetToolTip(btnVerifyScan, "Scan the folder and list all links");
        toolTip.SetToolTip(lvVerify, null);
        toolTip.SetToolTip(txtVerifySearch, "Filter results by file name");
        lvVerify.ShowItemToolTips = false;
        verifyTooltipTimer = new System.Windows.Forms.Timer { Interval = 250 };
        verifyTooltipTimer.Tick += (s, e) =>
        {
            if (!lvVerify.Visible || !lvVerify.IsHandleCreated) return;
            var clientPos = lvVerify.PointToClient(Cursor.Position);
            if (!lvVerify.ClientRectangle.Contains(clientPos))
            {
                toolTip.Hide(lvVerify);
                return;
            }
            var hit = lvVerify.HitTest(clientPos);
            if (hit.SubItem == null)
            {
                toolTip.Hide(lvVerify);
                return;
            }
            int col = hit.Item.SubItems.IndexOf(hit.SubItem);
            string full = null;
            if (col == 0) full = hit.Item.Tag as string;
            else if (col == 1)
            {
                string p = hit.Item.Tag as string;
                var entry = verifyData.FirstOrDefault(d => d.path == p);
                if (entry.path == p) full = entry.target;
            }
            if (string.IsNullOrEmpty(full))
            {
                toolTip.Hide(lvVerify);
                return;
            }
            try { toolTip.Show(full, lvVerify, clientPos.X + 12, clientPos.Y + 12); }
            catch { }
        };
        verifyTooltipTimer.Start();
        toolTip.SetToolTip(btnVerifyOpen, "Open the scanned folder in File Explorer");
        toolTip.SetToolTip(btnVerifyCopy, "Copy the selected link's target path");
        toolTip.SetToolTip(btnVerifyRemove, "Delete all broken links (links only, never real files)");
        toolTip.SetToolTip(btnVerifyExport, "Save the list to a CSV file");
        pnlStage3.Controls.AddRange(new Control[] { lblVerifyTitle, txtVerifyFolder, btnVerifyBrowse, chkVerifyRecursive, chkVerifyBrokenOnly, btnVerifyScan, lblVerifyStatus, txtVerifySearch, lvVerify, lblVerifySummary, btnVerifyOpen, btnVerifyCopy, btnVerifyRemove, btnVerifyExport, btnVerifyGitHub, btnVerifyKofi, lblVerifyVersion });

        pnlStage2.Controls.AddRange(new Control[] {
            lblItems, btnClear, btnRemove, listView,
            lblDest, txtDest, btnBrowse,
            chkJunction, btnToggleMode, lblModeText, btnOptions,
            btnCreate, lblDone, lblOKCount, lblFailCount,
            btnOpenDest, btnReset, btnGitHub, btnKofi, lblVersion, pnlOptions
        });

        // Drop handlers
        WireDrop(pnlStage1);
        WireDrop(pnlStage2);
        WireDrop(this);
        WireDrop(dropZone);

        Controls.Add(pnlStage3);
        Controls.Add(pnlStage2);
        Controls.Add(pnlStage1);
        Controls.Add(titleBar);

        Shown += (s, e) => _ = CheckForUpdatesAsync();

        Resize += (s, e) =>
        {
            ApplyRounded(this, 12);
            btnMin.Location = new Point(Width - 64, 2);
            btnClose.Location = new Point(Width - 32, 2);
            AdjustControlWidths();
        };

        animTimer = new Timer { Interval = 16 };
        animTimer.Tick += AnimTimer_Tick;

        slideTimer = new Timer { Interval = 16 };
        slideTimer.Tick += SlideTimer_Tick;

        hoverTimer = new Timer { Interval = 60 };
        hoverTimer.Tick += (s, e) =>
        {
            bool over = ClientRectangle.Contains(PointToClient(Cursor.Position));
            btnStageClose.WindowHover = over;
            if (currentStage == 1 && btnStageClose.Visible != over) btnStageClose.Visible = over;
            bool red = currentStage != 1 && over;
            if (red != closeRed)
            {
                closeRed = red;
                btnClose.BackColor = closeRed ? Danger : titleBar.BackColor;
            }
        };
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape && currentStage == 1) Close();
        };

        FormClosing += (s, e) => SaveDestination();
        FormClosed += (s, e) => Application.RemoveMessageFilter(this);

        overwriteMode = defaultOverwrite;
        UpdateToggleMode();
        ApplyViewMode();
        AdjustControlWidths();
        ShowStage(1);
    }

    ModernButton MakeButton(string text, Color back, Color fore)
    {
        return new ModernButton
        {
            Text = text,
            BackColor = back,
            ForeColor = fore,
            BorderColor = back == PanelBg ? Color.FromArgb(60, 60, 74) : Color.Empty
        };
    }

    static Bitmap TintIcon(Image src, int size, Color color)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);
            g.DrawImage(src, new Rectangle(0, 0, size, size));
        }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color c = bmp.GetPixel(x, y);
                if (c.A > 0) bmp.SetPixel(x, y, Color.FromArgb(c.A, color.R, color.G, color.B));
            }
        return bmp;
    }

    ModernButton MakeIconButton(string text)
    {
        return new ModernButton
        {
            Text = text,
            BackColor = PanelBg,
            ForeColor = TextColor,
            Font = new Font("Segoe UI", 9F),
            Size = new Size(28, 28),
            CornerRadius = 6
        };
    }

    void WireDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += OnDragEnter;
        c.DragDrop += OnDragDrop;
    }

    void TitleBar_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            dragging = true;
            dragStart = e.Location;
        }
    }

    void TitleBar_MouseMove(object sender, MouseEventArgs e)
    {
        if (dragging)
        {
            Location = new Point(Location.X + e.X - dragStart.X, Location.Y + e.Y - dragStart.Y);
        }
    }

    void WireDrag(Control c)
    {
        c.MouseDown += TitleBar_MouseDown;
        c.MouseMove += TitleBar_MouseMove;
        c.MouseUp += (s, e) => dragging = false;
        foreach (Control child in c.Controls)
        {
            if (child is Button) continue;
            WireDrag(child);
        }
    }

    List<(string path, string name, string target, bool ok)> verifyData = new List<(string, string, string, bool)>();

    void SwitchMode(bool verify)
    {
        if (verify)
        {
            if (Size.Width < 962) AnimateTo(new Size(962, 544));
            else MinimumSize = new Size(448, 544);
            ShowStage(3);
        }
        else
        {
            if (items.Count > 0)
            {
                if (Size.Width != 448 || Size.Height != 544) AnimateTo(new Size(448, 544));
                else MinimumSize = new Size(448, 544);
                ShowStage(2);
            }
            else
            {
                AnimateTo(new Size(280, 280));
                MinimumSize = new Size(280, 280);
                ShowStage(1);
            }
        }
    }

    async Task ScanVerifyFolder()
    {
        string root = txtVerifyFolder.Text.Trim();
        if (!Directory.Exists(root)) { lblVerifyStatus.Text = "Folder not found"; return; }
        btnVerifyScan.Enabled = false;
        btnVerifyScan.Text = "Scanning...";
        verifyScanDots = 0;
        lblVerifyStatus.Text = "Scanning.";
        verifyScanTimer.Start();
        var data = new List<(string path, string name, string target, bool ok)>();
        bool recursive = chkVerifyRecursive.Checked;
        await Task.Run(() => CollectVerifyLinks(root, recursive, data));
        verifyScanTimer.Stop();
        verifyData = data;
        RenderVerify();
        lblVerifyStatus.Text = "Done";
        btnVerifyScan.Text = "Scan";
        btnVerifyScan.Enabled = true;
    }

    void CollectVerifyLinks(string dir, bool recursive, List<(string path, string name, string target, bool ok)> data)
    {
        IEnumerable<string> entries;
        try { entries = Directory.EnumerateFileSystemEntries(dir); }
        catch { return; }
        foreach (var entry in entries)
        {
            try
            {
                var attr = File.GetAttributes(entry);
                bool isDir = (attr & FileAttributes.Directory) != 0;
                if ((attr & FileAttributes.ReparsePoint) != 0)
                {
                    string target = "";
                    bool ok = false;
                    try
                    {
                        FileSystemInfo info = isDir ? new DirectoryInfo(entry) : new FileInfo(entry);
                        target = info.LinkTarget ?? "";
                        if (string.IsNullOrEmpty(target))
                        {
                            var resolved = info.ResolveLinkTarget(false);
                            target = resolved?.FullName ?? "";
                        }
                        if (!string.IsNullOrEmpty(target) && !Path.IsPathRooted(target))
                        {
                            string linkDir = Path.GetDirectoryName(entry);
                            target = Path.GetFullPath(Path.Combine(linkDir ?? "", target));
                        }
                        ok = !string.IsNullOrEmpty(target) && (File.Exists(target) || Directory.Exists(target));
                    }
                    catch { }
                    data.Add((entry, Path.GetFileName(entry), target, ok));
                }
                if (recursive && isDir && (attr & FileAttributes.ReparsePoint) == 0)
                    CollectVerifyLinks(entry, recursive, data);
            }
            catch { }
        }
    }

    void RenderVerify()
    {
        lvVerify.Items.Clear();
        string q = txtVerifySearch?.Text.Trim() ?? "";
        foreach (var d in verifyData)
        {
            if (chkVerifyBrokenOnly.Checked && d.ok) continue;
            if (!string.IsNullOrEmpty(q) && !d.name.Contains(q, StringComparison.OrdinalIgnoreCase)) continue;
            var it = new ListViewItem(d.path);
            it.SubItems.Add(d.target);
            it.Tag = d.path;
            it.ForeColor = d.ok ? Success : Danger;
            lvVerify.Items.Add(it);
        }
        int total = verifyData.Count;
        int broken = verifyData.Count(d => !d.ok);
        lblVerifySummary.Text = $"{total} links found, {broken} broken";
    }

    async Task RemoveBrokenVerify()
    {
        var brokenPaths = verifyData.Where(d => !d.ok).Select(d => d.path).ToList();
        if (brokenPaths.Count == 0)
        {
            lblVerifyStatus.Text = "No broken links";
            return;
        }
        var confirm = MessageBox.Show($"Remove {brokenPaths.Count} broken link(s)?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;
        int removed = 0;
        int failed = 0;
        foreach (var path in brokenPaths)
        {
            FileAttributes attr;
            try { attr = File.GetAttributes(path); }
            catch { removed++; continue; }
            if ((attr & FileAttributes.ReparsePoint) == 0)
            {
                failed++;
                continue;
            }
            try
            {
                if ((attr & FileAttributes.Directory) != 0)
                    Directory.Delete(path);
                else
                    File.Delete(path);
                removed++;
            }
            catch
            {
                failed++;
            }
        }
        lblVerifyStatus.Text = $"Removed {removed}, failed {failed}";
        await ScanVerifyFolder();
    }

    void ExportVerify()
    {
        using (var dlg = new SaveFileDialog())
        {
            dlg.Filter = "CSV files|*.csv|Text files|*.txt";
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                var lines = new List<string> { "Path,Target,Status" };
                foreach (var d in verifyData)
                {
                    string q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
                    lines.Add($"{q(d.path)},{q(d.target)},{q(d.ok ? "OK" : "Broken")}");
                }
                try { File.WriteAllLines(dlg.FileName, lines); } catch { }
            }
        }
    }

    bool updateChecked;
    static bool IsDotNet8Installed()
    {
        // Check the dotnet CLI first.
        try
        {
            var psi = new ProcessStartInfo("dotnet", "--list-runtimes")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(5000);
                if (output.IndexOf("Microsoft.WindowsDesktop.App 8.", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
        }
        catch { }
        // Fall back to the shared runtime folder.
        try
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.WindowsDesktop.App");
            if (Directory.Exists(root))
            {
                foreach (string d in Directory.GetDirectories(root))
                {
                    string name = Path.GetFileName(d);
                    if (name.StartsWith("8.", StringComparison.Ordinal))
                        return true;
                }
            }
        }
        catch { }
        return false;
    }

    async Task CheckForUpdatesAsync()
    {
        if (updateChecked) return;
        updateChecked = true;
        try
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("SymLinkGUI/2.0");
                string json = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    try
                    {
                        using (var response = await client.GetAsync("https://api.github.com/repos/IRocK93/Symbolic-Link-Creator/releases/latest"))
                        {
                            if (response.IsSuccessStatusCode)
                            {
                                json = await response.Content.ReadAsStringAsync();
                                break;
                            }
                        }
                    }
                    catch { }
                    if (attempt < 2) await Task.Delay(1000);
                }
                if (string.IsNullOrEmpty(json)) return;
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    if (!doc.RootElement.TryGetProperty("tag_name", out JsonElement tagEl)) return;
                    string tag = tagEl.GetString();
                    if (string.IsNullOrEmpty(tag)) return;
                    string latest = tag.StartsWith("v") ? tag.Substring(1) : tag;
                    Version current = typeof(MainForm).Assembly.GetName().Version;
                    if (Version.TryParse(latest, out Version remote) && current != null && remote > current)
                    {
                        string assetUrl = null;
                        string assetDigest = null;
                        string preferred = IsDotNet8Installed() ? "Symbolic.Link.Creator.exe" : "SymLinkGUI.exe";
                        if (doc.RootElement.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
                        {
                            // Pick the preferred asset if present; otherwise the first .exe.
                            JsonElement? chosen = null;
                            string chosenName = null;
                            foreach (JsonElement a in assets.EnumerateArray())
                            {
                                if (!a.TryGetProperty("name", out JsonElement nameEl) || !a.TryGetProperty("browser_download_url", out JsonElement urlEl))
                                    continue;
                                string name = nameEl.GetString();
                                if (string.IsNullOrEmpty(name))
                                    continue;
                                if (string.Equals(name, preferred, StringComparison.OrdinalIgnoreCase))
                                {
                                    chosen = a;
                                    chosenName = name;
                                    break;
                                }
                                if (chosen == null && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                                {
                                    chosen = a;
                                    chosenName = name;
                                }
                            }
                            if (chosen.HasValue)
                            {
                                assetUrl = chosen.Value.GetProperty("browser_download_url").GetString();
                                if (chosen.Value.TryGetProperty("digest", out JsonElement digestEl))
                                    assetDigest = digestEl.GetString();
                                try
                                {
                                    string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SymLinkGUI");
                                    Directory.CreateDirectory(logDir);
                                    File.AppendAllText(Path.Combine(logDir, "updater.log"), $"{DateTime.Now:O} chosen={chosenName} url={assetUrl}\n");
                                }
                                catch { }
                            }
                        }
                        if (!IsDisposed && IsHandleCreated)
                        {
                            Invoke(new Action(() =>
                            {
                                if (IsDisposed) return;
                                if (MessageBox.Show(this, $"Version {latest} is available. Download and install now?", "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                                {
                                    if (!string.IsNullOrEmpty(assetUrl))
                                        _ = ApplyUpdateAsync(assetUrl, assetDigest);
                                    else
                                        try { Process.Start(new ProcessStartInfo($"https://github.com/IRocK93/Symbolic-Link-Creator/releases/tag/{tag}") { UseShellExecute = true }); } catch { }
                                }
                            }));
                        }
                    }
                }
            }
        }
        catch { }
    }

    async Task ApplyUpdateAsync(string assetUrl, string expectedDigest)
    {
        string tempFile = Path.Combine(Path.GetTempPath(), "SymLinkGUI_update.exe");
        Form dlg = null;
        ProgressBar bar = null;
        Label lbl = null;
        try
        {
            dlg = new Form { Text = "Updating", Width = 360, Height = 120, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
            lbl = new Label { Text = "Downloading update...", Dock = DockStyle.Top, Height = 24, TextAlign = ContentAlignment.MiddleLeft };
            bar = new ProgressBar { Dock = DockStyle.Bottom, Height = 24, Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous };
            dlg.Controls.Add(bar);
            dlg.Controls.Add(lbl);
            this.Enabled = false;
            dlg.Show(this);
            var updateStart = DateTime.UtcNow;

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromMinutes(5);
                using (var response = await client.GetAsync(assetUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();
                    long total = response.Content.Headers.ContentLength ?? -1;
                    using (var contentStream = await response.Content.ReadAsStreamAsync())
                    using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var buffer = new byte[8192];
                        long read = 0;
                        int n;
                        while ((n = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fs.WriteAsync(buffer, 0, n);
                            read += n;
                            if (total > 0)
                            {
                                int pct = (int)(read * 100 / total);
                                bar.Value = Math.Min(100, pct);
                                lbl.Text = $"Downloading update... {pct}%";
                            }
                        }
                    }
                }
            }

            lbl.Text = "Verifying update...";
            bar.Value = 100;
            var fi = new FileInfo(tempFile);
            if (!fi.Exists || fi.Length < 100 * 1024)
                throw new Exception("Downloaded file is too small or missing.");
            byte[] header = new byte[2];
            using (var fs = new FileStream(tempFile, FileMode.Open, FileAccess.Read))
                fs.Read(header, 0, 2);
            if (header[0] != 0x4D || header[1] != 0x5A)
                throw new Exception("Downloaded file is not a valid executable.");

            if (!string.IsNullOrEmpty(expectedDigest))
            {
                string expected = expectedDigest;
                if (expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    expected = expected.Substring(7);
                using (var sha = System.Security.Cryptography.SHA256.Create())
                using (var fs = new FileStream(tempFile, FileMode.Open, FileAccess.Read))
                {
                    byte[] hash = sha.ComputeHash(fs);
                    string actual = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                    if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Downloaded file failed integrity check.");
                }
            }

            string currentExe = Application.ExecutablePath;
            string dir = Path.GetDirectoryName(currentExe);
            bool writable = false;
            try
            {
                string test = Path.Combine(dir, ".writetest");
                File.WriteAllText(test, "");
                File.Delete(test);
                writable = true;
            }
            catch { }

            int parentPid = Process.GetCurrentProcess().Id;
            string script = Path.Combine(Path.GetTempPath(), "sym_update.ps1");
            string scriptContent =
                "param([string]$TempFile, [string]$TargetExe, [int]$ParentPid)\n" +
                "try { Wait-Process -Id $ParentPid -Timeout 30 -ErrorAction SilentlyContinue } catch { }\n" +
                "$retries = 0\n" +
                "while ($retries -lt 10) {\n" +
                "    try {\n" +
                "        Move-Item $TempFile $TargetExe -Force -ErrorAction Stop\n" +
                "        break\n" +
                "    } catch {\n" +
                "        $retries++\n" +
                "        Start-Sleep -Seconds 2\n" +
                "    }\n" +
                "}\n" +
                "if (Test-Path $TargetExe) { Start-Process $TargetExe }\n" +
                "Remove-Item $TempFile -Force -ErrorAction SilentlyContinue\n" +
                "Remove-Item $PSCommandPath -Force -ErrorAction SilentlyContinue\n";
            File.WriteAllText(script, scriptContent);

            var psi = new ProcessStartInfo("powershell.exe",
                $"-ExecutionPolicy Bypass -NoProfile -File \"{script}\" -TempFile \"{tempFile}\" -TargetExe \"{currentExe}\" -ParentPid {parentPid}");
            if (writable)
            {
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
            }
            else
            {
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WindowStyle = ProcessWindowStyle.Hidden;
            }
            var elapsed = DateTime.UtcNow - updateStart;
            if (elapsed.TotalSeconds < 5)
                await Task.Delay(TimeSpan.FromSeconds(5) - elapsed);
            try { if (dlg != null) dlg.Close(); } catch { }
            Process.Start(psi);
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            try { if (dlg != null) dlg.Close(); } catch { }
            try { this.Enabled = true; } catch { }
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            try { string b = Path.Combine(Path.GetTempPath(), "sym_update.ps1"); if (File.Exists(b)) File.Delete(b); } catch { }
            if (!IsDisposed && IsHandleCreated)
                Invoke(new Action(() => MessageBox.Show(this, "Update failed: " + ex.Message, "Update", MessageBoxButtons.OK, MessageBoxIcon.Error)));
        }
    }

    void ShowStage(int stage)
    {
        currentStage = stage;
        titleBar.Visible = true;
        pnlStage1.Visible = stage == 1;
        pnlStage2.Visible = stage == 2;
        pnlStage3.Visible = stage == 3;
        hoverTimer.Start();
        if (stage == 1)
        {
            btnStageClose.Visible = false;
        }
        else
        {
            btnStageClose.Visible = false;
            btnStageClose.WindowHover = false;
        }
    }

    void AnimateTo(Size target)
    {
        animStart = Size;
        animTarget = target;
        animStep = 0;
        MinimumSize = new Size(1, 1);
        animTimer.Start();
    }

    void AnimTimer_Tick(object sender, EventArgs e)
    {
        animStep++;
        double t = Math.Min(1.0, animStep / 12.0);
        t = 1 - Math.Pow(1 - t, 3);
        Width = animStart.Width + (int)((animTarget.Width - animStart.Width) * t);
        Height = animStart.Height + (int)((animTarget.Height - animStart.Height) * t);
        if (animStep >= 12)
        {
            Size = animTarget;
            animTimer.Stop();
            MinimumSize = animTarget.Width >= 400 ? new Size(448, 544) : new Size(280, 280);
            if (currentStage == 1)
            {
                pnlStage1.Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
                dropZone.Bounds = new Rectangle(0, 0, pnlStage1.ClientSize.Width, pnlStage1.ClientSize.Height);
                dropZone.Invalidate();
                dropZone.Update();
            }
        }
    }

    void SlideTimer_Tick(object sender, EventArgs e)
    {
        slideStep++;
        double t = Math.Min(1.0, slideStep / 10.0);
        t = 1 - Math.Pow(1 - t, 3);
        int w = slideStartWidth + (int)((slideTargetWidth - slideStartWidth) * t);
        w = Math.Max(0, w);
        pnlOptions.Width = w;
        pnlOptions.Height = pnlStage2.Height;
        pnlOptions.Location = new Point(0, 0);
        if (btnCloseOpt != null)
            btnCloseOpt.Location = new Point(12, pnlOptions.Height - 40);
        pnlOptions.BringToFront();
        pnlStage2.Refresh();
        if (slideStep >= 10)
        {
            slideTimer.Stop();
            if (slideTargetWidth == 0)
                pnlOptions.Visible = false;
            else
                pnlOptions.BringToFront();
        }
    }

    void ToggleOptions()
    {
        if (optionsOpen)
        {
            slideStartWidth = pnlOptions.Width;
            slideTargetWidth = 0;
            optionsOpen = false;
        }
        else
        {
            pnlOptions.Visible = true;
            pnlOptions.BringToFront();
            slideStartWidth = pnlOptions.Width;
            slideTargetWidth = 196;
            optionsOpen = true;
        }
        slideStep = 0;
        slideTimer.Start();
    }

    void AdjustControlWidths()
    {
        if (pnlStage2 == null) return;
        int w = ClientSize.Width - 32;
        listView.Width = w;
        int nameW = (int)(w * 0.48);
        int typeW = (int)(w * 0.14);
        int statusW = w - nameW - typeW - 4;
        if (listView.Columns.Count >= 3)
        {
            listView.Columns[0].Width = nameW;
            listView.Columns[1].Width = typeW;
            listView.Columns[2].Width = statusW;
        }
        txtDest.Width = w - 90 - 8;
        btnBrowse.Location = new Point(16 + txtDest.Width + 8, btnBrowse.Location.Y);
        btnCreate.Width = w;
        btnClear.Location = new Point(ClientSize.Width - 16 - btnClear.Width, btnClear.Location.Y);
        btnRemove.Location = new Point(btnClear.Location.X - 8 - btnRemove.Width, btnRemove.Location.Y);
        btnOptions.Location = new Point(16, btnOptions.Location.Y);
        int footerY = pnlStage2.ClientSize.Height - btnOpenDest.Height - 10;
        btnOpenDest.Location = new Point(16, footerY);
        btnReset.Location = new Point(16 + btnOpenDest.Width + 8, footerY);
        btnGitHub.Location = new Point(ClientSize.Width - 16 - btnGitHub.Width, footerY);
        if (lblVersion != null) lblVersion.Location = new Point(btnGitHub.Location.X + (btnGitHub.Width - lblVersion.Width) / 2, footerY - lblVersion.Height - 2);
        btnKofi.Location = new Point(btnGitHub.Location.X - 8 - btnKofi.Width, footerY);
        if (pnlStage3 != null)
        {
            int w3 = ClientSize.Width - 32;
            txtVerifyFolder.Width = w3 - 90 - 8;
            btnVerifyBrowse.Location = new Point(16 + txtVerifyFolder.Width + 8, btnVerifyBrowse.Location.Y);
            lvVerify.Width = w3;
            if (lvVerify.Columns.Count >= 2)
            {
                int vTargetW = (int)(w3 * 0.42);
                int vNameW = w3 - vTargetW - 4;
                lvVerify.Columns[0].Width = vNameW;
                lvVerify.Columns[1].Width = vTargetW;
            }
            if (txtVerifySearch != null)
            {
                txtVerifySearch.Location = new Point(144 + lblVerifyStatus.Width + 8, 108);
                txtVerifySearch.Width = Math.Max(80, ClientSize.Width - txtVerifySearch.Location.X - 16);
            }
            int footerY3 = pnlStage3.ClientSize.Height - btnVerifyOpen.Height - 10;
            btnVerifyOpen.Location = new Point(16, footerY3);
            btnVerifyCopy.Location = new Point(16 + btnVerifyOpen.Width + 8, footerY3);
            btnVerifyRemove.Location = new Point(16 + btnVerifyOpen.Width + 8 + btnVerifyCopy.Width + 8, footerY3);
            btnVerifyExport.Location = new Point(ClientSize.Width - 16 - btnVerifyExport.Width, footerY3);
            if (btnVerifyKofi != null)
            {
                btnVerifyKofi.Location = new Point(btnVerifyExport.Location.X - 8 - btnVerifyKofi.Width, footerY3);
                btnVerifyGitHub.Location = new Point(btnVerifyKofi.Location.X - 8 - btnVerifyGitHub.Width, footerY3);
                if (lblVerifyVersion != null)
                {
                    lblVerifyVersion.AutoSize = true;
                    lblVerifyVersion.BringToFront();
                    lblVerifyVersion.Location = new Point(btnVerifyGitHub.Location.X, footerY3 - 18);
                }
            }
            lvVerify.Height = Math.Max(120, footerY3 - lvVerify.Top - 8 - 24);
                            if (lblVerifySummary != null)
                {
                    lblVerifySummary.Width = (btnVerifyGitHub != null) ? (btnVerifyGitHub.Location.X - 32) : w3;
                    lblVerifySummary.Location = new Point(16, lvVerify.Bottom + 4);
                }
            if (pnlStage3.Visible) RenderVerify();
        }
        pnlOptions.Height = pnlStage2.Height;
        pnlOptions.Location = new Point(0, 0);
        pnlOptions.BringToFront();
        if (btnCloseOpt != null)
            btnCloseOpt.Location = new Point(12, pnlOptions.Height - 40);
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (!optionsOpen || pnlOptions == null || !pnlOptions.Visible || pnlOptions.Width <= 0) return false;
        if (m.Msg != 0x0201 && m.Msg != 0x0204 && m.Msg != 0x0207) return false;
        Point screen = Cursor.Position;
        if (!Bounds.Contains(screen)) return false;
        Rectangle panelScreen = pnlOptions.RectangleToScreen(pnlOptions.ClientRectangle);
        if (panelScreen.Contains(screen)) return false;
        ToggleOptions();
        return true;
    }

    void PositionStatus()
    {
        int x = 16;
        lblDone.Location = new Point(x, lblDone.Location.Y);
        x += TextRenderer.MeasureText(lblDone.Text, lblDone.Font).Width + 12;
        lblOKCount.Location = new Point(x, lblDone.Location.Y);
        if (lblOKCount.Visible) x += TextRenderer.MeasureText(lblOKCount.Text, lblOKCount.Font).Width + 12;
        lblFailCount.Location = new Point(x, lblDone.Location.Y);
    }

    void OnDragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effect = DragDropEffects.Copy;
        }
    }

    void OnDragDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            foreach (string f in files)
                if (!items.Contains(f)) items.Add(f);
            RefreshItemsView();
            if (items.Count > 0)
            {
                ShowStage(2);
                AnimateTo(new Size(448, 544));
            }
        }
    }

    void RefreshItemsView()
    {
        results.Clear();
        failReasons.Clear();
        listView.BeginUpdate();
        listView.Items.Clear();
        imageList.Images.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            string path = items[i];
            string name = Path.GetFileName(path);
            string type = Directory.Exists(path) ? "Folder" : (Path.GetExtension(path).TrimStart('.').ToUpperInvariant());
            if (type.Length == 0) type = "File";
            var item = new ListViewItem(name);
            item.SubItems.Add(type);
            item.SubItems.Add("");
            int idx = imageList.Images.Count;
            imageList.Images.Add(GetIcon(path));
            item.ImageIndex = idx;
            item.ForeColor = TextColor;
            listView.Items.Add(item);
        }
        listView.EndUpdate();
        btnClear.Enabled = items.Count > 0;
        btnRemove.Enabled = false;
        ApplyViewMode();
    }

    void RemoveSelectedItems()
    {
        var idxs = listView.SelectedIndices.Cast<int>().OrderByDescending(x => x).ToList();
        foreach (int idx in idxs)
            if (idx >= 0 && idx < items.Count) items.RemoveAt(idx);
        RefreshItemsView();
    }

    Image GetIcon(string path)
    {
        Bitmap bmp = new Bitmap(48, 48);
        try
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (Directory.Exists(path))
                {
                    using (Brush b = new SolidBrush(Color.FromArgb(220, 180, 60)))
                    {
                        g.FillRectangle(b, 6, 14, 36, 26);
                    }
                    using (Brush b = new SolidBrush(Color.FromArgb(240, 200, 80)))
                    {
                        g.FillRectangle(b, 6, 10, 16, 8);
                    }
                }
                else
                {
                    using (var icon = Icon.ExtractAssociatedIcon(path))
                    {
                        if (icon != null)
                            g.DrawIcon(icon, new Rectangle(0, 0, 48, 48));
                    }
                }
            }
        }
        catch
        {
            using (Graphics g = Graphics.FromImage(bmp))
                g.Clear(Color.Transparent);
        }
        return bmp;
    }

    void ApplyViewMode()
    {
        listView.View = gridView ? View.LargeIcon : View.Details;
    }

        void UpdateToggleMode()
    {
        btnToggleMode.SetOn(overwriteMode);
        currentAccent = overwriteMode ? Amber : AccentBlue;
        btnCreate.BackColor = currentAccent;
        btnBrowse.BackColor = currentAccent;
        lblDropIcon.ForeColor = currentAccent;
        dropZone.Invalidate();
        titleBar.BackColor = overwriteMode ? Color.FromArgb(60, 24, 24) : PanelBg;
        btnMin.BackColor = titleBar.BackColor;
        btnClose.BackColor = closeRed ? Danger : titleBar.BackColor;
        titleBar.ForeColor = TextColor;
        titleLabel.ForeColor = overwriteMode ? Color.FromArgb(255, 200, 200) : TextColor;
        pnlStage1.BackColor = overwriteMode ? Color.FromArgb(28, 20, 20) : Bg;
        pnlStage2.BackColor = overwriteMode ? Color.FromArgb(28, 20, 20) : Bg;
        dropZone.BackColor = overwriteMode ? Color.FromArgb(44, 24, 24) : PanelBg;
        listView.BackColor = overwriteMode ? Color.FromArgb(38, 24, 24) : PanelBg;
        pnlStage2.Invalidate(true);
    }

    void SetStatus(string text, Color color)
    {
        lblDone.Text = text;
        lblDone.ForeColor = color;
        lblOKCount.Visible = false;
        lblFailCount.Visible = false;
        PositionStatus();
    }

    void SetResult(int ok, int fail)
    {
        lblDone.Text = "Done.";
        lblDone.ForeColor = Muted;
        if (ok > 0)
        {
            lblOKCount.Text = "\u2713 " + ok + " created";
            lblOKCount.ForeColor = Success;
            lblOKCount.Visible = true;
        }
        else lblOKCount.Visible = false;
        if (fail > 0)
        {
            lblFailCount.Text = "\u2717 " + fail + " failed";
            lblFailCount.ForeColor = Danger;
            lblFailCount.Visible = true;
        }
        else lblFailCount.Visible = false;
        PositionStatus();
    }

    void OnCreate(object sender, EventArgs e)
    {
        if (items.Count == 0)
        {
            SetStatus("No items to process.", Muted);
            return;
        }

        string dest = txtDest.Text.Trim();
        if (!Directory.Exists(dest))
        {
            SetStatus("Destination folder does not exist.", Danger);
            return;
        }

        bool useJunction = chkJunction.Checked;
        bool overwrite = overwriteMode;

        string scriptFile = Path.Combine(Path.GetTempPath(), "SymLink_" + Guid.NewGuid().ToString("N") + ".ps1");
        string resultFile = Path.Combine(Path.GetTempPath(), "SymLink_result_" + Guid.NewGuid().ToString("N") + ".txt");

        using (var writer = new StreamWriter(scriptFile))
        {
            writer.WriteLine("$dest = '" + PsQuote(dest) + "'");
            writer.WriteLine("$resultFile = '" + PsQuote(resultFile) + "'");
            writer.WriteLine("$overwrite = " + (overwrite ? "$true" : "$false"));
            if (!useJunction)
                writer.WriteLine("Add-Type -MemberDefinition '[DllImport(\"kernel32.dll\", SetLastError=true, CharSet=CharSet.Unicode)] public static extern bool CreateSymbolicLink(string lpSymlinkFileName, string lpTargetFileName, int dwFlags);' -Name Kernel32 -Namespace Win32");
            writer.WriteLine("$targets = @(");
            foreach (string t in items)
                writer.WriteLine("    '" + PsQuote(t) + "'");
            writer.WriteLine(")");
            writer.WriteLine("[System.IO.File]::WriteAllText($resultFile, '', [System.Text.Encoding]::ASCII)");
            writer.WriteLine("foreach ($target in $targets) {");
            writer.WriteLine("    try {");
            writer.WriteLine("        if (-not ([System.IO.File]::Exists($target) -or [System.IO.Directory]::Exists($target))) { throw 'source missing' }");
            writer.WriteLine("        $link = Join-Path $dest ([System.IO.Path]::GetFileName($target))");
            writer.WriteLine("        if (Test-Path -LiteralPath $link) {");
            writer.WriteLine("            $existing = Get-Item -LiteralPath $link -ErrorAction SilentlyContinue");
            writer.WriteLine("            if (-not ($existing -and ($existing.Attributes -band [System.IO.FileAttributes]::ReparsePoint))) { throw 'target exists and is not a link' }");
            writer.WriteLine("            if ($overwrite) {");
            writer.WriteLine("                Remove-Item -LiteralPath $link -Force -ErrorAction SilentlyContinue");
            writer.WriteLine("            } else {");
            writer.WriteLine("                throw 'already exists (skipped)' ");
            writer.WriteLine("            }");
            writer.WriteLine("        }");
            if (useJunction)
            {
                writer.WriteLine("        if (-not [System.IO.Directory]::Exists($target)) { throw 'not a folder' }");
                writer.WriteLine("        $p = Start-Process -FilePath cmd -ArgumentList '/c','mklink','/J',$link,$target -Wait -PassThru -WindowStyle Hidden");
                writer.WriteLine("        if ($p.ExitCode -ne 0) { throw 'mklink failed' }");
            }
            else
            {
                writer.WriteLine("        $flags = 0");
                writer.WriteLine("        if ([System.IO.Directory]::Exists($target)) { $flags = 1 }");
                writer.WriteLine("        $ok = [Win32.Kernel32]::CreateSymbolicLink($link, $target, $flags)");
                writer.WriteLine("        if (-not $ok) { throw 'CreateSymbolicLink failed' }");
            }
            writer.WriteLine("        'OK' | Out-File -FilePath $resultFile -Append -Encoding ascii");
            writer.WriteLine("    } catch {");
            writer.WriteLine("        ('FAIL: ' + ($_.Exception.Message -replace '\\r?\\n', ' ')) | Out-File -FilePath $resultFile -Append -Encoding ascii");
            writer.WriteLine("    }");
            writer.WriteLine("}");
        }

        btnCreate.Enabled = false;
        SetStatus("Creating links...", Muted);
        Application.DoEvents();

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptFile + "\"",
                UseShellExecute = true
            };
            if (!useJunction)
                psi.Verb = "runas";
            using (Process proc = Process.Start(psi))
            {
                proc.WaitForExit();
            }

            results.Clear();
            failReasons.Clear();
            string[] lines = File.Exists(resultFile) ? File.ReadAllLines(resultFile) : new string[0];
            for (int i = 0; i < items.Count && i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("OK"))
                {
                    results[i] = true;
                }
                else
                {
                    results[i] = false;
                    string reason = line;
                    int colon = line.IndexOf(':');
                    if (colon >= 0 && line.StartsWith("FAIL", StringComparison.OrdinalIgnoreCase))
                        reason = line.Substring(colon + 1).Trim();
                    if (reason.Length == 0) reason = "failed";
                    failReasons[i] = reason;
                }
            }

            // update listview colors/status
            for (int i = 0; i < listView.Items.Count && i < items.Count; i++)
            {
                if (results.TryGetValue(i, out bool ok))
                {
                    listView.Items[i].ForeColor = ok ? Success : Danger;
                    string status = ok ? "OK" : (failReasons.TryGetValue(i, out var r) ? r : "Failed");
                    if (listView.Items[i].SubItems.Count > 2)
                        listView.Items[i].SubItems[2].Text = status;
                }
            }
            listView.Invalidate();
            int okCount = 0;
            foreach (var r in results.Values)
                if (r) okCount++;
            int fail = items.Count - okCount;
            SetResult(okCount, fail);
        }
        catch (Win32Exception ex)
        {
            if (ex.NativeErrorCode == 1223)
                SetStatus("Operation canceled by user.", Danger);
            else
                SetStatus("Error: " + ex.Message, Danger);
        }
        catch (Exception ex)
        {
            SetStatus("Error: " + ex.Message, Danger);
        }
        finally
        {
            btnCreate.Enabled = true;
            try { if (File.Exists(scriptFile)) File.Delete(scriptFile); } catch { }
            try { if (File.Exists(resultFile)) File.Delete(resultFile); } catch { }
        }
    }

    void SaveDestination()
    {
        try
        {
            string dir = DataDir;
            var history = new List<string>();
            string current = txtDest.Text.Trim();
            if (current.Length > 0) history.Add(current);
            foreach (var item in txtDest.Items)
            {
                string v = item.ToString().Trim();
                if (v.Length > 0 && !history.Contains(v)) history.Add(v);
                if (history.Count >= 10) break;
            }
            File.WriteAllLines(Path.Combine(dir, "last_dest.txt"), history);
        }
        catch { }
    }

    void RestoreDestination()
    {
        try
        {
            string file = Path.Combine(DataDir, "last_dest.txt");
            if (File.Exists(file))
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    string v = line.Trim();
                    if (v.Length > 0 && !txtDest.Items.Contains(v))
                        txtDest.Items.Add(v);
                }
                if (txtDest.Items.Count > 0)
                    txtDest.Text = txtDest.Items[0].ToString();
            }
        }
        catch { }
    }

    void RestoreSettings()
    {
        try
        {
            string file = Path.Combine(DataDir, "settings.txt");
            if (File.Exists(file))
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    string[] parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    if (parts[0].Trim() == "view") gridView = parts[1].Trim() == "grid";
                    if (parts[0].Trim() == "defaultOverwrite") defaultOverwrite = parts[1].Trim() == "1";
                    if (parts[0].Trim() == "opacity")
                    {
                        int.TryParse(parts[1].Trim(), out int op);
                        opacityPercent = Math.Max(30, Math.Min(100, op));
                    }
                }
            }
        }
        catch { }
    }

    void SaveSettings()
    {
        try
        {
            File.WriteAllLines(Path.Combine(DataDir, "settings.txt"), new[] { "view=" + (gridView ? "grid" : "list"), "defaultOverwrite=" + (defaultOverwrite ? "1" : "0"), "opacity=" + opacityPercent });
        }
        catch { }
    }

    static string DataDir
    {
        get
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SymLinkGUI");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    static string PsQuote(string s)
    {
        return s.Replace("'", "''");
    }

    static void ApplyRounded(Control c, int radius)
    {
        if (c.Width <= 0 || c.Height <= 0) return;
        using (var path = RoundedRect(new Rectangle(0, 0, c.Width, c.Height), radius))
        {
            c.Region = new Region(path);
        }
    }

    internal static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84;
        const int HTCLIENT = 1;
        const int HTCAPTION = 2;
        const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
        if (m.Msg == WM_NCHITTEST)
        {
            base.WndProc(ref m);
            if ((int)m.Result == HTCLIENT)
            {
                Point pos = PointToClient(new Point(m.LParam.ToInt32() & 0xFFFF, m.LParam.ToInt32() >> 16));
                int grip = 8;
                bool left = pos.X < grip;
                bool right = pos.X > ClientSize.Width - grip;
                bool top = pos.Y < grip;
                bool bottom = pos.Y > ClientSize.Height - grip;
                if (top && left) m.Result = (IntPtr)HTTOPLEFT;
                else if (top && right) m.Result = (IntPtr)HTTOPRIGHT;
                else if (bottom && left) m.Result = (IntPtr)HTBOTTOMLEFT;
                else if (bottom && right) m.Result = (IntPtr)HTBOTTOMRIGHT;
                else if (left) m.Result = (IntPtr)HTLEFT;
                else if (right) m.Result = (IntPtr)HTRIGHT;
                else if (top) m.Result = (IntPtr)HTTOP;
                else if (bottom) m.Result = (IntPtr)HTBOTTOM;
                if ((int)m.Result == HTCLIENT && titleBar.Visible && pos.Y < titleBar.Height)
                {
                    Rectangle rMin = new Rectangle(btnMin.Location, btnMin.Size);
                    Rectangle rClose = new Rectangle(btnClose.Location, btnClose.Size);
                    if (!rMin.Contains(pos) && !rClose.Contains(pos))
                        m.Result = (IntPtr)HTCAPTION;
                }
            }
            return;
        }
        base.WndProc(ref m);
    }
}

class ModernButton : Button
{
    bool hover, pressed;
    public int CornerRadius { get; set; } = 8;
    public Color BorderColor { get; set; } = Color.Empty;
    public Color HoverColor { get; set; } = Color.Empty;
    public Image Icon { get; set; }
    public int IconSize { get; set; } = 16;
    public bool MenuIcon { get; set; }

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (pressed) { pressed = false; Invalidate(); }
        base.OnMouseUp(e);
    }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnBackColorChanged(EventArgs e) { Invalidate(); base.OnBackColorChanged(e); }
    protected override void OnForeColorChanged(EventArgs e) { Invalidate(); base.OnForeColorChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        int rr = Math.Min(CornerRadius, Math.Min(Width, Height) / 2);
        using (var path = MainForm.RoundedRect(new Rectangle(0, 0, Width, Height), rr))
            Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color parentBg = Parent != null ? Parent.BackColor : BackColor;
        using (var pb = new SolidBrush(parentBg))
            g.FillRectangle(pb, ClientRectangle);
        Color baseColor = Enabled ? BackColor : Blend(BackColor, parentBg, 0.55f);
        Color hoverColor = HoverColor != Color.Empty ? HoverColor : Blend(baseColor, Color.White, 0.12f);
        Color fill = !Enabled ? baseColor : (pressed ? Blend(hover ? hoverColor : baseColor, Color.Black, 0.18f) : (hover ? hoverColor : baseColor));
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        int r = Math.Min(CornerRadius, Math.Min(Width, Height) / 2);
        using (var path = MainForm.RoundedRect(rect, r))
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            if (BorderColor != Color.Empty && Enabled)
                using (var pen = new Pen(BorderColor, 1)) g.DrawPath(pen, path);
        }
        Color fore = Enabled ? ForeColor : MainForm.Muted;
        if (MenuIcon)
        {
            using (var pen = new Pen(fore, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float cx = Width / 2f, cy = Height / 2f;
                g.DrawLine(pen, cx - 7, cy - 5, cx + 7, cy - 5);
                g.DrawLine(pen, cx - 7, cy, cx + 7, cy);
                g.DrawLine(pen, cx - 7, cy + 5, cx + 7, cy + 5);
            }
            return;
        }
        int textLeft = 8;
        if (Icon != null)
        {
            int ix = 12;
            g.DrawImage(Icon, new Rectangle(ix, (Height - IconSize) / 2, IconSize, IconSize));
            textLeft = ix + IconSize + 4;
        }
        var textRect = new Rectangle(textLeft, 0, Width - textLeft - 8, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    static Color Blend(Color a, Color b, float t)
    {
        return Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
}

class DarkPopupRenderer : ToolStripProfessionalRenderer
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(MainForm.PanelBg);
    }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using (var pen = new Pen(Color.FromArgb(76, 76, 90)))
            e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
    }
}

class DarkComboBox : Control
{
    readonly TextBox box = new TextBox();
    readonly ListBox list = new ListBox();
    ToolStripDropDown menu;
    bool arrowHover;
    public List<string> Items { get; } = new List<string>();
    public override string Text { get { return box.Text; } set { box.Text = value; } }

    public DarkComboBox()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleName = "Destination";
        box.BorderStyle = BorderStyle.None;
        box.BackColor = MainForm.PanelBg;
        box.ForeColor = MainForm.TextColor;
        box.AccessibleName = "Destination";
        Controls.Add(box);

        list.BorderStyle = BorderStyle.None;
        list.BackColor = MainForm.PanelBg;
        list.ForeColor = MainForm.TextColor;
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = 26;
        list.IntegralHeight = false;
        list.DrawItem += (s, e) =>
        {
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (var b = new SolidBrush(selected ? Color.FromArgb(52, 90, 170) : MainForm.PanelBg))
                e.Graphics.FillRectangle(b, e.Bounds);
            if (e.Index >= 0)
                TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height),
                    MainForm.TextColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        list.Click += (s, e) => Commit();
        list.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { Commit(); e.Handled = true; }
            else if (e.KeyCode == Keys.Escape) { CloseMenu(); e.Handled = true; }
        };
        box.KeyDown += (s, e) =>
        {
            if (e.Alt && e.KeyCode == Keys.Down) { ShowDropDown(); e.Handled = true; }
        };
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        box.Font = Font;
        LayoutBox();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutBox();
    }

    void LayoutBox()
    {
        int ph = box.PreferredHeight;
        box.SetBounds(10, Math.Max(0, (Height - ph) / 2), Math.Max(10, Width - 40), ph);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool over = e.X >= Width - 28;
        if (over != arrowHover) { arrowHover = over; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (arrowHover) { arrowHover = false; Invalidate(); }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.X < Width - 28) box.Focus();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.X >= Width - 28) ShowDropDown();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = MainForm.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 6))
        {
            using (var b = new SolidBrush(MainForm.PanelBg)) g.FillPath(b, path);
            using (var pen = new Pen(Color.FromArgb(76, 76, 90), 1)) g.DrawPath(pen, path);
        }
        if (arrowHover)
            using (var b = new SolidBrush(Color.FromArgb(48, 48, 58)))
                g.FillRectangle(b, Width - 28, 2, 25, Height - 5);
        using (var pen = new Pen(arrowHover ? MainForm.TextColor : MainForm.Muted, 2f)
        { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            int cx = Width - 15;
            int cy = Height / 2;
            g.DrawLines(pen, new[] { new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2) });
        }
    }

    void ShowDropDown()
    {
        if (Items.Count == 0) { box.Focus(); return; }
        list.Items.Clear();
        list.Items.AddRange(Items.Cast<object>().ToArray());
        list.Font = Font;
        list.Width = Width;
        list.Height = Math.Min(26 * 8 + 2, Items.Count * 26 + 2);
        menu = new ToolStripDropDown { Padding = Padding.Empty, BackColor = MainForm.PanelBg, Renderer = new DarkPopupRenderer(), AutoSize = true };
        menu.Items.Add(new ToolStripControlHost(list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = list.Size });
        menu.Show(this, new Point(0, Height + 2));
        list.Focus();
    }

    void Commit()
    {
        if (list.SelectedIndex >= 0) Text = list.Items[list.SelectedIndex].ToString();
        CloseMenu();
    }

    void CloseMenu()
    {
        if (menu != null && menu.Visible) menu.Close();
    }
}

class CircleCloseButton : Control
{
    bool hover;
    public bool WindowHover
    {
        get { return windowHover; }
        set { if (windowHover != value) { windowHover = value; Invalidate(); } }
    }
    bool windowHover;
    public CircleCloseButton()
    {
        Size = new Size(24, 24);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(0, 0, Width, Height);
            Region = new Region(path);
        }
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var circle = new Rectangle(0, 0, Width - 1, Height - 1);
        bool red = hover || windowHover;
        using (var b = new SolidBrush(red ? MainForm.Danger : Color.FromArgb(44, 44, 52)))
            g.FillEllipse(b, circle);
        using (var pen = new Pen(red ? Color.White : MainForm.Muted, 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            float m = Width * 0.3f;
            float max = Width - 1 - m;
            g.DrawLine(pen, m, m, max, max);
            g.DrawLine(pen, max, m, m, max);
        }
    }
}

class BufferedPanel : Panel
{
    public BufferedPanel()
    {
        DoubleBuffered = true;
    }
}

class ToggleSwitch : Control
{
    bool isOn;
    float thumb;
    Timer anim;
    public string LeftText { get; set; } = "Skip";
    public string RightText { get; set; } = "Overwrite";
    public Color OnTint { get; set; } = Color.FromArgb(70, 200, 60, 40);
    public Color OffTint { get; set; } = Color.Transparent;
    public bool IsOn { get { return isOn; } }
    public void SetOn(bool value)
    {
        if (isOn == value) { thumb = value ? 1f : 0f; Invalidate(); return; }
        isOn = value;
        anim.Start();
        Invalidate();
    }
    protected override void OnClick(EventArgs e)
    {
        SetOn(!isOn);
        base.OnClick(e);
    }
    public ToggleSwitch()
    {
        Size = new Size(120, 42);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        thumb = 0f;
        anim = new Timer { Interval = 16 };
        anim.Tick += (s, e) =>
        {
            float target = isOn ? 1f : 0f;
            thumb += (target - thumb) * 0.22f;
            if (Math.Abs(thumb - target) < 0.005f) { thumb = target; anim.Stop(); }
            Invalidate();
        };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = ClientRectangle;
        int radius = rect.Height / 2;
        using (var path = MainForm.RoundedRect(rect, radius))
        {
            using (var brush = new LinearGradientBrush(rect, Color.FromArgb(90, 95, 105), Color.FromArgb(170, 175, 185), LinearGradientMode.Vertical))
                e.Graphics.FillPath(brush, path);
            Color tint = isOn ? OnTint : OffTint;
            if (tint.A > 0)
                using (var tb = new SolidBrush(tint))
                    e.Graphics.FillPath(tb, path);
            using (var pen = new Pen(Color.FromArgb(60, 65, 75), 1))
                e.Graphics.DrawPath(pen, path);
        }
        int thumbH = rect.Height - 4;
        int thumbW = thumbH + 24;
        int x = 2 + (int)((rect.Width - thumbW - 4) * thumb);
        var thumbRect = new Rectangle(x, 2, thumbW, thumbH);
        using (var path = MainForm.RoundedRect(thumbRect, thumbH / 2))
        {
            using (var brush = new LinearGradientBrush(thumbRect, Color.FromArgb(153, 230, 235, 245), Color.FromArgb(153, 150, 155, 165), LinearGradientMode.Vertical))
                e.Graphics.FillPath(brush, path);
            using (var pen = new Pen(Color.FromArgb(110, 80, 85, 95), 1))
                e.Graphics.DrawPath(pen, path);
        }
        using (var f = new Font("Segoe UI", 8F, FontStyle.Bold))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            Color light = Color.FromArgb(230, 230, 236);
            Color dark = Color.FromArgb(24, 24, 30);
            var leftRect = new Rectangle(0, 0, rect.Width / 2, rect.Height);
            var rightRect = new Rectangle(rect.Width / 2, 0, rect.Width / 2, rect.Height);
            using (var b = new SolidBrush(thumbRect.Contains(rect.Width / 4, rect.Height / 2) ? dark : light))
                e.Graphics.DrawString(LeftText, f, b, leftRect, sf);
            using (var b = new SolidBrush(thumbRect.Contains(rect.Width * 3 / 4, rect.Height / 2) ? dark : light))
                e.Graphics.DrawString(RightText, f, b, rightRect, sf);
        }
    }
}

class MetallicSlider : Control
{
    int min = 30, max = 100, value = 50;
    public event EventHandler ValueChanged;
    public int Minimum { get { return min; } set { min = value; Value = this.value; } }
    public int Maximum { get { return max; } set { max = value; Value = this.value; } }
    public int Value
    {
        get { return value; }
        set
        {
            int v = Math.Max(min, Math.Min(max, value));
            if (v == this.value) return;
            this.value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    public MetallicSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(172, 28);
        Cursor = Cursors.Hand;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { SetFromX(e.X); Capture = true; }
        base.OnMouseDown(e);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) SetFromX(e.X);
        base.OnMouseMove(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Capture = false;
        base.OnMouseUp(e);
    }
    void SetFromX(int x)
    {
        int pad = 13;
        float f = (float)(x - pad) / (Width - pad * 2);
        f = Math.Max(0f, Math.Min(1f, f));
        Value = min + (int)Math.Round(f * (max - min));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new Rectangle(8, (Height - 10) / 2, Width - 16, 10);
        using (var path = MainForm.RoundedRect(track, 5))
        {
            using (var brush = new LinearGradientBrush(track, Color.FromArgb(90, 95, 105), Color.FromArgb(170, 175, 185), LinearGradientMode.Vertical))
                g.FillPath(brush, path);
            using (var pen = new Pen(Color.FromArgb(60, 65, 75), 1))
                g.DrawPath(pen, path);
        }
        int thumbW = 26, thumbH = 20;
        int x1 = 13, x2 = Width - 13;
        float f = (float)(value - min) / (max - min);
        int cx = x1 + (int)Math.Round((x2 - x1) * f);
        var thumb = new Rectangle(cx - thumbW / 2, (Height - thumbH) / 2, thumbW, thumbH);
        using (var path = MainForm.RoundedRect(thumb, thumbH / 2))
        {
            using (var brush = new LinearGradientBrush(thumb, Color.FromArgb(153, 230, 235, 245), Color.FromArgb(153, 150, 155, 165), LinearGradientMode.Vertical))
                g.FillPath(brush, path);
            using (var pen = new Pen(Color.FromArgb(110, 80, 85, 95), 1))
                g.DrawPath(pen, path);
        }
    }
}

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