using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

sealed class Fielddraft : Form
{
    static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    readonly ListBox chapters = new ListBox { Dock = DockStyle.Left, Width = 205, BorderStyle = BorderStyle.None };
    readonly TextBox editor = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, AcceptsTab = true, Enabled = false };
    readonly Label status = new Label { Dock = DockStyle.Bottom, Height = 33, Padding = new Padding(12, 8, 0, 0) };
    readonly Label title = new Label { Dock = DockStyle.Top, Height = 41, Padding = new Padding(8, 6, 0, 0) };
    readonly Timer autosave = new Timer { Interval = 750 };
    string folder, active, original = "";
    bool loading;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var app = new Fielddraft();
        if (args.Length > 0 && Directory.Exists(args[0])) app.OpenProject(Path.GetFullPath(args[0]));
        Application.Run(app);
    }

    Fielddraft()
    {
        Text = "Fielddraft";
        ClientSize = new Size(960, 610);
        MinimumSize = new Size(790, 445);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        BackColor = Color.FromArgb(245, 241, 232);
        Font = new Font("Segoe UI", 10);
        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(12, 5, 0, 5), BackColor = BackColor };
        Add(bar, "Open folder", OpenFolder);
        Add(bar, "New chapter", NewChapter);
        Add(bar, "Notes", Notes);
        Add(bar, "Snapshot", Snapshot);
        Add(bar, "Export manuscript", Export);
        Add(bar, "Focus", FocusMode);

        chapters.Font = new Font("Segoe UI", 11);
        chapters.BackColor = Color.FromArgb(232, 227, 215);
        editor.BackColor = Color.FromArgb(255, 253, 247);
        editor.ForeColor = Color.FromArgb(38, 42, 34);
        editor.Font = new Font("Georgia", 14);
        editor.BorderStyle = BorderStyle.None;
        title.Font = new Font("Georgia", 16);
        title.Text = "Open a folder to start";
        status.Text = "Choose a project folder on your computer or USB drive.";

        var page = new Panel { Dock = DockStyle.Fill, Padding = new Padding(23, 3, 18, 12) };
        page.Controls.Add(editor);
        page.Controls.Add(title);
        Controls.Add(page);
        Controls.Add(chapters);
        Controls.Add(status);
        Controls.Add(bar);

        editor.TextChanged += (sender, args) => { if (!loading && active != null) { autosave.Stop(); Report("Editing"); autosave.Start(); } };
        autosave.Tick += (sender, args) => Save();
        chapters.SelectedIndexChanged += (sender, args) =>
        {
            if (loading || chapters.SelectedItem == null) return;
            var target = Path.Combine(folder, (string)chapters.SelectedItem);
            if (target != active && (!Save() || !LoadFile(target))) SelectCurrent();
        };
        FormClosing += (sender, args) => {
            if (!Save()) args.Cancel = MessageBox.Show(this, "Close and discard your unsaved edits?", "Unsaved edits", MessageBoxButtons.YesNo) != DialogResult.Yes;
        };
    }

    static void Add(ToolStrip bar, string label, Action action)
    {
        var button = new ToolStripButton(label) { DisplayStyle = ToolStripItemDisplayStyle.Text, Padding = new Padding(6, 6, 6, 6) };
        button.Click += (sender, args) => action();
        bar.Items.Add(button);
    }

    protected override bool ProcessCmdKey(ref Message message, Keys key)
    {
        switch (key) {
            case Keys.Control | Keys.S: Save(); return true;
            case Keys.Control | Keys.O: OpenFolder(); return true;
            case Keys.Control | Keys.N: NewChapter(); return true;
            case Keys.F11: FocusMode(); return true;
            default: return base.ProcessCmdKey(ref message, key);
        }
    }

    void Report(string message)
    {
        int count = Regex.Matches(editor.Text, @"\b\w+(?:[’'-]\w+)*\b").Count;
        status.Text = active == null ? message : String.Format("{0}    ·    {1:N0} words", message, count);
    }

    static bool IsLink(string path) { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool MoveFileEx(string from, string to, int flags);

    static void WriteAtomic(string path, string content)
    {
        string temporary = Path.Combine(Path.GetDirectoryName(path), ".fielddraft-" + Guid.NewGuid().ToString("N") + ".tmp");
        try {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                var bytes = Utf8.GetBytes(content);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (!MoveFileEx(temporary, path, 0x1 | 0x8)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        } finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    bool Save()
    {
        autosave.Stop();
        if (active == null || editor.Text == original) return true;
        try {
            if (IsLink(active) || File.ReadAllText(active, Utf8) != original)
                throw new IOException("This file changed outside Fielddraft. Your edits are still in the editor.");
            WriteAtomic(active, editor.Text);
            original = editor.Text;
            Report("Saved");
            return true;
        } catch (Exception error) { Report("Unsaved: " + error.Message); return false; }
    }

    void OpenFolder()
    {
        if (!Save()) return;
        using (var dialog = new FolderBrowserDialog())
            if (dialog.ShowDialog(this) == DialogResult.OK) OpenProject(dialog.SelectedPath);
    }

    static string[] Manuscript(string path)
    {
        return Directory.GetFiles(path, "*.md").Where(item => !IsLink(item))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    void OpenProject(string path)
    {
        try {
            var list = Manuscript(path);
            if (!LoadFile(list.FirstOrDefault())) return;
            folder = path;
            Text = Path.GetFileName(path) + " — Fielddraft";
            Populate(list);
        } catch (Exception error) { Report(error.Message); }
    }

    bool LoadFile(string path)
    {
        string content;
        try {
            if (path != null && IsLink(path)) throw new IOException("The file is a symbolic link.");
            content = path == null ? "" : File.ReadAllText(path, Utf8);
        } catch (Exception error) { Report(error.Message); return false; }
        loading = true;
        active = path;
        editor.Enabled = path != null;
        editor.Text = content;
        original = content;
        editor.ClearUndo();
        title.Text = path == null ? "Create a chapter" : Path.GetFileNameWithoutExtension(path);
        loading = false;
        Report(path == null ? "No chapters yet." : "Opened");
        return true;
    }

    void Populate(string[] list)
    {
        loading = true;
        chapters.Items.Clear();
        foreach (var item in list) chapters.Items.Add(Path.GetFileName(item));
        loading = false;
        SelectCurrent();
    }

    void SelectCurrent()
    {
        loading = true;
        if (active != null && Path.GetDirectoryName(active) == folder) chapters.SelectedItem = Path.GetFileName(active);
        else chapters.ClearSelected();
        loading = false;
    }

    void NewChapter()
    {
        if (folder == null) OpenFolder();
        if (folder == null || !Save()) return;
        using (var prompt = new Form { Text = "New chapter", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(360, 97), MaximizeBox = false, MinimizeBox = false }) {
            var input = new TextBox { Left = 12, Top = 12, Width = 336, MaxLength = 90, TabIndex = 0 };
            var ok = new Button { Left = 248, Top = 52, Width = 100, Text = "Create", DialogResult = DialogResult.OK };
            prompt.Controls.Add(input); prompt.Controls.Add(ok); prompt.AcceptButton = ok;
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            string name = new string(input.Text.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray()).Trim(' ', '.');
            if (name.Length == 0 || Regex.IsMatch(name.Split('.')[0], @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$", RegexOptions.IgnoreCase)) { Report("Choose a valid chapter name."); return; }
            try {
                string path = Path.Combine(folder, name + ".md");
                using (File.Open(path, FileMode.CreateNew)) {}
                LoadFile(path);
                Populate(Manuscript(folder));
                editor.Focus();
            } catch (Exception error) { Report(error.Message); }
        }
    }

    string ProjectSubfolder(string name)
    {
        string path = Path.Combine(folder, name);
        Directory.CreateDirectory(path);
        if (IsLink(path)) throw new IOException("Project support folder points outside the manuscript.");
        return path;
    }

    void Notes()
    {
        if (folder == null || !Save()) return;
        try {
            string path = Path.Combine(ProjectSubfolder(".fielddraft"), "Notes.md");
            if (!File.Exists(path)) using (File.Open(path, FileMode.CreateNew)) {}
            if (LoadFile(path)) { SelectCurrent(); editor.Focus(); }
        } catch (Exception error) { Report(error.Message); }
    }

    void Snapshot()
    {
        if (active == null || !Save()) return;
        try {
            string name = Path.GetFileNameWithoutExtension(active) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff") + ".md";
            WriteAtomic(Path.Combine(ProjectSubfolder(".fielddraft-snapshots"), name), original);
            Report("Snapshot saved");
        } catch (Exception error) { Report(error.Message); }
    }

    void Export()
    {
        if (folder == null || !Save()) return;
        using (var dialog = new SaveFileDialog { Filter = "Markdown (*.md)|*.md", DefaultExt = "md", FileName = "Manuscript.md" }) {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try {
                if (String.Equals(Path.GetDirectoryName(dialog.FileName), folder, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Choose a folder outside the chapter folder for the combined manuscript.");
                var list = Manuscript(folder);
                if (list.Length == 0) throw new IOException("Add a chapter before exporting.");
                WriteAtomic(dialog.FileName, String.Join("\r\n\r\n---\r\n\r\n", list.Select(item => File.ReadAllText(item, Utf8).TrimEnd('\r', '\n'))) + "\r\n");
                Report("Manuscript exported");
            } catch (Exception error) { Report(error.Message); }
        }
    }

    void FocusMode() { chapters.Visible = !chapters.Visible; editor.Focus(); }
}
