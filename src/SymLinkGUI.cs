using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;

class MainForm : Form
{
    Panel dropPanel;
    ListBox listBox;
    TextBox txtDest;
    Button btnBrowse, btnCreate, btnClear, btnGitHub;
    Label lblDone, lblOKCount, lblFailCount;
    Dictionary<string, bool> results = new Dictionary<string, bool>();
    List<string> items = new List<string>();

    public MainForm()
    {
        Text = "Symbolic Link Creator v1.0";
        Size = new Size(640, 540);
        MinimumSize = new Size(640, 540);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.White;
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icons8-link-100.png"))
        {
            if (s != null)
            {
                using (Bitmap bmp = new Bitmap(s))
                    Icon = Icon.FromHandle(bmp.GetHicon());
            }
        }

        // Drop panel
        dropPanel = new Panel
        {
            Location = new Point(12, 12),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(580, 100),
            AllowDrop = true,
            BackColor = Color.FromArgb(240, 248, 255),
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };
        var lblDrop = new Label
        {
            Text = "Drag and Drop files/folders here",
            Location = new Point(0, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(580, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 11F, FontStyle.Italic),
            ForeColor = Color.Gray,
            BackColor = Color.Transparent
        };
        dropPanel.Controls.Add(lblDrop);
        dropPanel.DragEnter += OnDragEnter;
        dropPanel.DragLeave += (s, e) => dropPanel.BackColor = Color.FromArgb(240, 248, 255);
        dropPanel.DragDrop += OnDragDrop;

        // Items header
        var lblItems = new Label { Text = "Dropped items:", Location = new Point(12, 122), Size = new Size(100, 20) };
        btnClear = new Button
        {
            Text = "Clear All",
            Location = new Point(520, 120),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Size = new Size(72, 23),
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };
        btnClear.Click += (s, e) => { items.Clear(); UpdateList(); };

        // Items list
        listBox = new ListBox
        {
            Location = new Point(12, 145),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(580, 130),
            BorderStyle = BorderStyle.FixedSingle,
            IntegralHeight = false,
            HorizontalScrollbar = true,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = Font.Height + 3
        };
        listBox.DrawItem += OnDrawItem;

        // Destination
        var lblDest = new Label { Text = "Destination:", Location = new Point(12, 290), Size = new Size(70, 20) };
        txtDest = new TextBox
        {
            Location = new Point(85, 288),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(425, 20),
            Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
        };
        RestoreDestination();
        btnBrowse = new Button { Text = "Browse...", Location = new Point(516, 287), Anchor = AnchorStyles.Bottom | AnchorStyles.Right, Size = new Size(76, 23), FlatStyle = FlatStyle.Flat };
        btnBrowse.Click += (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.SelectedPath = txtDest.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtDest.Text = dlg.SelectedPath;
            }
        };

        // Create button
        btnCreate = new Button
        {
            Text = "Create Symbolic Links",
            Location = new Point(12, 325),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(580, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnCreate.Click += OnCreate;

        // Status labels
        lblDone = new Label
        {
            Location = new Point(12, 375),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(500, 20),
            ForeColor = Color.Gray,
            AutoSize = false
        };
        lblOKCount = new Label
        {
            Location = new Point(12, 395),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(500, 20),
            ForeColor = Color.Green,
            AutoSize = false,
            Visible = false
        };
        lblFailCount = new Label
        {
            Location = new Point(12, 415),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Size = new Size(500, 20),
            ForeColor = Color.Red,
            AutoSize = false,
            Visible = false
        };

        // GitHub button
        btnGitHub = new Button
        {
            Location = new Point(510, 440),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Size = new Size(125, 45),
            Cursor = Cursors.Hand,
            Text = " GitHub",
            ImageAlign = ContentAlignment.MiddleCenter,
            TextAlign = ContentAlignment.MiddleCenter,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("github_icon.png"))
        {
            if (s != null)
                btnGitHub.Image = Image.FromStream(s);
        }
        btnGitHub.Click += (s, e) =>
        {
            try { Process.Start("https://github.com/IRocK93/Symbolic-Link-Creator"); }
            catch { }
        };
        new ToolTip().SetToolTip(btnGitHub, "Open GitHub Repository");

        Controls.AddRange(new Control[] {
            dropPanel, lblItems, btnClear, listBox,
            lblDest, txtDest, btnBrowse, btnCreate,
            lblDone, lblOKCount, lblFailCount, btnGitHub
        });

        AdjustControlWidths();
        FormClosing += (s, e) => SaveDestination();
    }

    void SaveDestination()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SymLinkGUI");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "last_dest.txt"), txtDest.Text);
        }
        catch { }
    }

    void RestoreDestination()
    {
        try
        {
            string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SymLinkGUI", "last_dest.txt");
            if (File.Exists(file))
            {
                string saved = File.ReadAllText(file).Trim();
                if (Directory.Exists(saved))
                    txtDest.Text = saved;
            }
        }
        catch { }
    }

    void AdjustControlWidths()
    {
        int margin = 12;
        int w = ClientSize.Width - margin * 2;
        dropPanel.Width = w;
        listBox.Width = w;
        btnCreate.Width = w;
        lblDone.Width = w - 80;
        lblOKCount.Width = w - 80;
        lblFailCount.Width = w - 80;
        if (dropPanel.Controls.Count > 0)
            dropPanel.Controls[0].Width = w;
        txtDest.Width = w - txtDest.Left - btnBrowse.Width - 12;
        btnGitHub.Left = ClientSize.Width - 12 - btnGitHub.Width;
    }

    void OnDragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effect = DragDropEffects.Copy;
            dropPanel.BackColor = Color.FromArgb(210, 230, 255);
        }
    }

    void OnDragDrop(object sender, DragEventArgs e)
    {
        dropPanel.BackColor = Color.FromArgb(240, 248, 255);
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            items.AddRange(files);
            UpdateList();
        }
    }

    void UpdateList()
    {
        results.Clear();
        listBox.DataSource = null;
        listBox.DataSource = items;
        btnClear.Enabled = items.Count > 0;
    }

    void OnDrawItem(object sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;
        string path = items[e.Index];
        string name = Path.GetFileName(path);
        Color color = Color.Black;
        string prefix = "  ";
        if (results.ContainsKey(path))
        {
            if (results[path])
            {
                color = Color.Green;
                prefix = "\u2705 ";
            }
            else
            {
                color = Color.Red;
                prefix = "\u274C ";
            }
        }
        using (Brush b = new SolidBrush(color))
        {
            e.Graphics.DrawString(prefix + name, e.Font, b, e.Bounds);
        }
        e.DrawFocusRectangle();
    }

    void SetStatus(string text, Color color)
    {
        lblDone.Text = text;
        lblDone.ForeColor = color;
        lblOKCount.Visible = false;
        lblFailCount.Visible = false;
    }

    void SetResult(int ok, int fail)
    {
        lblDone.Text = "Done.";
        lblDone.ForeColor = Color.Gray;
        if (ok > 0)
        {
            lblOKCount.Text = "\u2713 " + ok + " created";
            lblOKCount.ForeColor = Color.Green;
            lblOKCount.Visible = true;
        }
        else
            lblOKCount.Visible = false;
        if (fail > 0)
        {
            lblFailCount.Text = "\u2717 " + fail + " failed";
            lblFailCount.ForeColor = Color.Red;
            lblFailCount.Visible = true;
        }
        else
            lblFailCount.Visible = false;
    }

    void OnCreate(object sender, EventArgs e)
    {
        if (items.Count == 0)
        {
            SetStatus("No items to process.", Color.Gray);
            return;
        }

        string dest = txtDest.Text.Trim();
        if (!Directory.Exists(dest))
        {
            SetStatus("Destination folder does not exist.", Color.DarkRed);
            return;
        }

        string tempFile = Path.Combine(
            Path.GetTempPath(),
            "SymLink_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bat"
        );
        string resultFile = Path.Combine(
            Path.GetTempPath(),
            "SymLink_result_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".txt"
        );

        using (var writer = new StreamWriter(tempFile))
        {
            writer.WriteLine("@echo off");
            writer.WriteLine("> \"" + resultFile + "\" echo.");
            writer.WriteLine("echo Creating symbolic links...");
            writer.WriteLine("echo.");

            foreach (string target in items)
            {
                try
                {
                    if (!File.Exists(target) && !Directory.Exists(target))
                        continue;

                    string name = Path.GetFileName(target);
                    string link = Path.Combine(dest, name);
                    bool isDir = (File.GetAttributes(target) & FileAttributes.Directory)
                        == FileAttributes.Directory;
                    string dirFlag = isDir ? "/D " : "";

                    writer.WriteLine(
                        "mklink " + dirFlag + "\"" + link + "\" \"" + target
                        + "\" >nul 2>&1 && >> \"" + resultFile + "\" echo OK || >> \""
                        + resultFile + "\" echo FAIL"
                    );
                }
                catch { }
            }

            writer.WriteLine("echo.");
            writer.WriteLine("echo Done.");
        }

        btnCreate.Enabled = false;
        SetStatus("Creating symbolic links...", Color.Gray);
        Application.DoEvents();

        try
        {
            Process proc = Process.Start(new ProcessStartInfo
            {
                FileName = "cmd",
                Arguments = "/c \"" + tempFile + "\"",
                Verb = "runas",
                UseShellExecute = true
            });
            proc.WaitForExit();

            results.Clear();
            string[] lines = File.ReadAllLines(resultFile);
            int idx = 0;
            foreach (string target in items)
            {
                try
                {
                    if (!File.Exists(target) && !Directory.Exists(target))
                        continue;
                    if (idx < lines.Length)
                        results[target] = lines[idx].Trim() == "OK";
                    idx++;
                }
                catch { }
            }

            listBox.Invalidate();
            int ok = 0, fail = 0;
            foreach (var r in results.Values)
            {
                if (r) ok++; else fail++;
            }
            SetResult(ok, fail);
        }
        catch (Win32Exception ex)
        {
            if (ex.NativeErrorCode == 1223)
                SetStatus("Operation canceled by user.", Color.DarkRed);
            else
                SetStatus("Error: " + ex.Message, Color.DarkRed);
        }
        catch (Exception ex)
        {
            SetStatus("Error: " + ex.Message, Color.DarkRed);
        }
        finally
        {
            btnCreate.Enabled = true;
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
