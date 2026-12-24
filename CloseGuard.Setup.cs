// CloseGuard 安装程序（自带 UI，不依赖 Inno/NSIS）
// 编译：见 build-setup.bat —— 主程序 CloseGuard.exe 以资源 cg_app.exe 编进来，安装时解出
// 支持静默：CloseGuard-Setup-x.y.z.exe /S /D=<目录> /AUTOSTART=0|1 /DESKTOP=0|1 /RUN=0|1
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CloseGuardSetup
{
    static class Ver
    {
        public const string Num = "1.0.2";
        public const string Author = "-anion-";
        public const string AppName = "CloseGuard";
        public const string RunValue = "CloseGuard";
    }

    static class Native
    {
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHFileOperation(ref SHFILEOPSTRUCT op);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            public string pFrom;
            public string pTo;
            public ushort fFlags;
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            public string lpszProgressTitle;
        }

        public static void RecycleBin(string dir)
        {
            if (!Directory.Exists(dir)) return;
            SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
            op.wFunc = 3;                 // FO_DELETE
            op.pFrom = dir + "\0\0";
            op.fFlags = 0x40 | 0x10 | 0x4; // 回收站 + 不弹确认 + 不弹错误
            try { SHFileOperation(ref op); } catch { }
        }
    }

    static class Paths
    {
        public static string DefaultDir
        {
            get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Ver.AppName); }
        }
        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Ver.AppName); }
        }
        public static string DesktopLnk
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Ver.AppName + ".lnk"); }
        }
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CloseGuard";
    }

    static class Inst
    {
        public static bool Desktop = true;
        public static bool Autostart = true;
        public static bool RunAfter = true;

        public static void WriteShortcut(string target, string lnk)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return;
                object sh = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                Type sct = sc.GetType();
                sct.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                sct.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
                sct.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
                sct.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "CloseGuard · 点 X 真正退出" });
                sct.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                Marshal.ReleaseComObject(sc);
                Marshal.ReleaseComObject(sh);
            }
            catch { }
        }

        // 写给安装目标那一个 exe（HKCU\Run，不需要管理员）；失败返回 false，安装完成后按真实结果报状态
        public static bool SetAutostart(string exe, bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Paths.RunKey))
                {
                    if (k == null) return false;
                    if (on) k.SetValue(Ver.RunValue, "\"" + exe + "\" --tray", RegistryValueKind.String);
                    else if (k.GetValue(Ver.RunValue) != null) k.DeleteValue(Ver.RunValue, false);
                }
                return on ? AutostartFor(exe) : !AutostartFor(exe);
            }
            catch { return false; }
        }

        // 回读核对：Run 里的命令是不是指向这个 exe
        public static bool AutostartFor(string exe)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Paths.RunKey))
                {
                    string v = k == null ? null : (k.GetValue(Ver.RunValue) as string);
                    return v != null && v.IndexOf(exe, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static void WriteUninstall(string dir)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Paths.UninstKey))
                {
                    if (k == null) return;
                    string exe = Path.Combine(dir, Ver.AppName + ".exe");
                    long size = 0;
                    try { foreach (string f in Directory.GetFiles(dir)) size += new FileInfo(f).Length; } catch { }
                    k.SetValue("DisplayName", Ver.AppName + "（点 X 真正退出）", RegistryValueKind.String);
                    k.SetValue("DisplayVersion", Ver.Num, RegistryValueKind.String);
                    k.SetValue("Publisher", Ver.Author, RegistryValueKind.String);
                    k.SetValue("DisplayIcon", exe + ",0", RegistryValueKind.String);
                    k.SetValue("InstallLocation", dir, RegistryValueKind.String);
                    k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                    k.SetValue("UninstallString", "\"" + Path.Combine(dir, "Uninstall.exe") + "\" /uninstall", RegistryValueKind.String);
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
                }
            }
            catch { }
        }

        /// <summary>把内嵌的主程序与自己（卸载器）铺到目标目录。</summary>
        public static void DropFiles(string dir)
        {
            Directory.CreateDirectory(dir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("cg_app.exe"))
            {
                if (s == null) throw new Exception("安装包缺少主程序资源");
                using (FileStream fs = new FileStream(Path.Combine(dir, Ver.AppName + ".exe"), FileMode.Create, FileAccess.Write))
                {
                    byte[] buf = new byte[81920];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
            }
            try
            {
                string self = Application.ExecutablePath;
                string un = Path.Combine(dir, "Uninstall.exe");
                if (!string.Equals(self, un, StringComparison.OrdinalIgnoreCase)) File.Copy(self, un, true);
            }
            catch { }
        }
    }

    // ───────────────────────────── 外观小件 ─────────────────────────────

    class Flat : Button
    {
        public Color Face = Color.White, Line = Color.Empty, Ink = Color.Black;
        public bool Hot;
        bool hover, down;
        public Flat()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.5f);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color face = Face;
            if (down) face = Mix(face, Color.Black, 0.10f);
            else if (hover || Hot) face = Mix(face, Color.Black, 0.05f);
            using (GraphicsPath p = R(0, 0, Width - 1, Height - 1, 7))
            {
                using (SolidBrush b = new SolidBrush(face)) g.FillPath(b, p);
                if (Line != Color.Empty) using (Pen pn = new Pen(Line)) g.DrawPath(pn, p);
                if (Enabled == false) g.FillPath(new SolidBrush(Color.FromArgb(90, BackColor)), p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        public static GraphicsPath R(int x, int y, int w, int h, int r)
        {
            GraphicsPath p = new GraphicsPath();
            if (r <= 0) { p.AddRectangle(new Rectangle(x, y, w, h)); return p; }
            p.AddArc(x, y, r * 2, r * 2, 180, 90);
            p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            p.CloseAllFigures();
            return p;
        }
    }

    class HeaderPanel : Panel
    {
        public HeaderPanel() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                Color.FromArgb(14, 22, 34), Color.FromArgb(22, 52, 62), LinearGradientMode.Horizontal))
                g.FillRectangle(b, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Bitmap logo = Program.Icon96();
            if (logo != null)
            {
                using (GraphicsPath p = Flat.R(26, 24, 48, 48, 11))
                {
                    g.SetClip(p);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(logo, new Rectangle(26, 24, 48, 48));
                    g.ResetClip();
                }
            }
            using (Font f1 = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold))
                TextRenderer.DrawText(g, "CloseGuard", f1, new Point(88, 22), Color.White, TextFormatFlags.NoPadding);
            using (Font f2 = new Font("Microsoft YaHei UI", 8.5f))
                TextRenderer.DrawText(g, "点 X 真正退出 · 安装程序 v" + Ver.Num, f2, new Point(89, 52),
                    Color.FromArgb(158, 172, 186), TextFormatFlags.NoPadding);
            using (Font f3 = new Font("Microsoft YaHei UI", 8.5f))
                TextRenderer.DrawText(g, "单文件小工具 · 装完即用", f3, new Point(88, 70), Color.FromArgb(132, 150, 166), TextFormatFlags.NoPadding);
            using (Pen p = new Pen(Color.FromArgb(36, 44, 56)))
                g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    class Card : Panel
    {
        public Card() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); BackColor = Color.FromArgb(238, 242, 247); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Flat.R(0, 0, Width - 1, Height - 1, 12))
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPath(b, p);
            using (GraphicsPath p = Flat.R(0, 0, Width - 1, Height - 1, 12))
            using (Pen pn = new Pen(Color.FromArgb(226, 232, 240))) g.DrawPath(pn, p);
        }
    }

    // ───────────────────────────── 主窗体 ─────────────────────────────

    class SetupForm : Form
    {
        readonly bool silent;
        readonly string silentDir;
        string dir;
        TextBox tbPath;
        CheckBox tgAuto, tgDesk, tgRun;
        Flat bInstall, bCancel, bBrowse;
        EventHandler hInstall;
        Label lbNote, lbDone, lbDone2, lbPath;
        ProgressBar bar;
        Card card;

        public SetupForm(bool silentMode, string silentDir)
        {
            silent = silentMode; this.silentDir = silentDir;
            dir = string.IsNullOrEmpty(silentDir) ? Paths.DefaultDir : silentDir;
            Text = "CloseGuard 安装程序 v" + Ver.Num;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(660, 420);
            BackColor = Color.FromArgb(238, 242, 247);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            DoubleBuffered = true;

            HeaderPanel head = new HeaderPanel();
            head.Bounds = new Rectangle(0, 0, 660, 96);
            Controls.Add(head);

            card = new Card();
            card.Bounds = new Rectangle(24, 112, 612, 232);
            Controls.Add(card);

            lbPath = new Label();
            lbPath.Text = "安装位置"; lbPath.ForeColor = Color.FromArgb(96, 106, 120); lbPath.AutoSize = true;
            lbPath.Location = new Point(24, 18); lbPath.BackColor = Color.White;
            card.Controls.Add(lbPath);

            tbPath = new TextBox();
            tbPath.Text = dir;
            tbPath.Bounds = new Rectangle(24, 40, 448, 26);
            tbPath.BorderStyle = BorderStyle.FixedSingle;
            tbPath.Font = new Font("Microsoft YaHei UI", 9.5f);
            card.Controls.Add(tbPath);

            bBrowse = new Flat();
            bBrowse.Text = "浏览…"; bBrowse.Bounds = new Rectangle(484, 40, 100, 28);
            bBrowse.Face = Color.FromArgb(232, 238, 245); bBrowse.Ink = Color.FromArgb(40, 48, 60);
            bBrowse.Click += delegate { BrowseDir(); };
            card.Controls.Add(bBrowse);

            tgAuto = NewCheck("开机自启动（登录 Windows 后静默进托盘）", 80);
            card.Controls.Add(tgAuto);

            tgDesk = NewCheck("创建桌面快捷方式", 110);
            card.Controls.Add(tgDesk);

            tgRun = NewCheck("安装完成后立即运行 CloseGuard", 140);
            card.Controls.Add(tgRun);

            lbNote = new Label();
            lbNote.Bounds = new Rectangle(24, 178, 560, 40);
            lbNote.ForeColor = Color.FromArgb(120, 130, 144);
            lbNote.BackColor = Color.White;
            lbNote.Font = new Font("Microsoft YaHei UI", 8.5f);
            lbNote.Text = "只写当前用户目录，不需要管理员权限。配置与日志在 " + Paths.DataDir + "（卸载时可选择保留）。";
            card.Controls.Add(lbNote);

            bar = new ProgressBar();
            bar.Bounds = new Rectangle(24, 182, 560, 10);
            bar.Style = ProgressBarStyle.Marquee;
            bar.Visible = false;
            card.Controls.Add(bar);

            lbDone = new Label();
            lbDone.Bounds = new Rectangle(24, 18, 560, 34);
            lbDone.ForeColor = Color.FromArgb(22, 32, 44);
            lbDone.BackColor = Color.White;
            lbDone.Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
            lbDone.Text = "安装完成";
            lbDone.Visible = false;
            card.Controls.Add(lbDone);

            lbDone2 = new Label();
            lbDone2.Bounds = new Rectangle(24, 58, 560, 90);
            lbDone2.ForeColor = Color.FromArgb(96, 106, 120);
            lbDone2.BackColor = Color.White;
            lbDone2.Font = new Font("Microsoft YaHei UI", 9f);
            lbDone2.Visible = false;
            card.Controls.Add(lbDone2);

            bInstall = new Flat();
            bInstall.Text = "安装"; bInstall.Bounds = new Rectangle(440, 364, 96, 36);
            bInstall.Face = Color.FromArgb(0, 158, 120); bInstall.Ink = Color.White;
            bInstall.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            hInstall = delegate { DoInstall(); };
            bInstall.Click += hInstall;
            Controls.Add(bInstall);

            bCancel = new Flat();
            bCancel.Text = "取消"; bCancel.Bounds = new Rectangle(548, 364, 88, 36);
            bCancel.Face = Color.FromArgb(232, 238, 245); bCancel.Ink = Color.FromArgb(40, 48, 60);
            bCancel.Click += delegate { Close(); };
            Controls.Add(bCancel);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 安装器必须落在最前面，否则会被别的窗口压住
            TopMost = true;
            Activate();
            BringToFront();
            TopMost = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Font f = new Font("Microsoft YaHei UI", 8.2f))
                TextRenderer.DrawText(e.Graphics, "CloseGuard · 单文件小工具 · 卸载入口在「设置 → 应用」或安装目录 Uninstall.exe",
                    f, new Point(26, 403), Color.FromArgb(150, 160, 172), TextFormatFlags.NoPadding);
        }

        CheckBox NewCheck(string text, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.Location = new Point(24, y);
            c.Font = new Font("Microsoft YaHei UI", 9.5f);
            c.ForeColor = Color.FromArgb(40, 46, 56);
            c.BackColor = Color.White;
            c.Checked = true;
            c.Cursor = Cursors.Hand;
            return c;
        }

        void BrowseDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "选择 CloseGuard 的安装位置";
                d.SelectedPath = Directory.Exists(tbPath.Text) ? tbPath.Text : Paths.DefaultDir;
                if (d.ShowDialog(this) == DialogResult.OK) tbPath.Text = d.SelectedPath;
            }
        }

        void DoInstall()
        {
            string target = (tbPath.Text ?? "").Trim().Trim('"');
            if (target.Length == 0) target = Paths.DefaultDir;
            try { target = Path.GetFullPath(target); }
            catch { MessageBox.Show(this, "路径不合法，换一个试试。", "CloseGuard 安装程序"); return; }

            bInstall.Enabled = false; bCancel.Enabled = false; bBrowse.Enabled = false;
            tbPath.Enabled = false; tgAuto.Enabled = false; tgDesk.Enabled = false; tgRun.Enabled = false;
            lbNote.Visible = false; bar.Visible = true;
            Application.DoEvents();

            string err = null;
            try
            {
                if (Directory.Exists(target))
                {
                    foreach (Process p in Process.GetProcessesByName(Ver.AppName))
                    {
                        try { p.Kill(); p.WaitForExit(3000); } catch { }
                    }
                }
                Inst.DropFiles(target);
                Inst.WriteUninstall(target);
                string exe = Path.Combine(target, Ver.AppName + ".exe");
                if (tgDesk.Checked) Inst.WriteShortcut(exe, Paths.DesktopLnk);
                else try { if (File.Exists(Paths.DesktopLnk)) File.Delete(Paths.DesktopLnk); } catch { }
                Inst.SetAutostart(exe, tgAuto.Checked);
            }
            catch (Exception ex) { err = ex.Message; }

            bar.Visible = false;
            if (err != null)
            {
                lbNote.Text = "安装失败：" + err;
                lbNote.ForeColor = Color.FromArgb(190, 60, 60);
                lbNote.Visible = true;
                bInstall.Enabled = true; bCancel.Enabled = true; bBrowse.Enabled = true; tbPath.Enabled = true;
                tgAuto.Enabled = true; tgDesk.Enabled = true; tgRun.Enabled = true;
                return;
            }

            HideSetupControls();
            string exe2 = Path.Combine(target, Ver.AppName + ".exe");
            lbDone2.Text = "已经装到：" + target + "\r\n开机自启：" + (tgAuto.Checked ? "已开启" : "未开启")
                + "　桌面快捷方式：" + (tgDesk.Checked ? "已创建" : "未创建") + (tgAuto.Checked ? (Inst.AutostartFor(exe2) ? "" : "（自启写入失败）") : "")
                + (tgAuto.Checked && !Inst.AutostartFor(exe2) ? "`r`n自启没能写进 HKCU\\Run，可以到 设置 → 启动 再开一次" : "")
                + (Directory.Exists(Paths.DataDir) ? "\r\n原有配置与日志保留在 " + Paths.DataDir : "");
            bInstall.Text = "完成";
            bInstall.Bounds = new Rectangle(440, 364, 96, 36);
            bInstall.Enabled = true;
            bInstall.Click -= hInstall;
            bInstall.Click += delegate
            {
                if (tgRun.Checked) { try { Process.Start(new ProcessStartInfo(exe2) { WorkingDirectory = target }); } catch { } }
                Close();
            };
            bCancel.Visible = false;
        }

        void HideSetupControls()
        {
            lbPath.Visible = false;
            tbPath.Visible = false; bBrowse.Visible = false;
            tgAuto.Visible = false; tgDesk.Visible = false; tgRun.Visible = false;
            lbNote.Visible = false;
            lbDone.Visible = true; lbDone2.Visible = true;
        }

        // ── 静默模式：不开窗，直接装 ──
        public void SilentInstall()
        {
            string target;
            try { target = Path.GetFullPath(dir); } catch { target = Paths.DefaultDir; }
            Inst.DropFiles(target);
            Inst.WriteUninstall(target);
            string exe = Path.Combine(target, Ver.AppName + ".exe");
            if (Inst.Desktop) Inst.WriteShortcut(exe, Paths.DesktopLnk);
            Inst.SetAutostart(exe, Inst.Autostart);
            if (Inst.RunAfter) { try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = target }); } catch { } }
        }
    }

    // ───────────────────────────── 卸载 ─────────────────────────────

    static class Uninstaller
    {
        public static void Run(bool silent)
        {
            string dir = Path.GetDirectoryName(Application.ExecutablePath);
            string exe = Path.Combine(dir, Ver.AppName + ".exe");
            if (!silent)
            {
                DialogResult r = MessageBox.Show("要卸载 " + Ver.AppName + " 吗？\r\n\r\n点「是」开始卸载。\r\n卸载后会问你是否保留配置与日志。",
                    "CloseGuard 卸载", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }

            foreach (Process p in Process.GetProcessesByName(Ver.AppName))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }
            Inst.SetAutostart(exe, false);
            try { if (File.Exists(Paths.DesktopLnk)) File.Delete(Paths.DesktopLnk); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(Paths.UninstKey, false); } catch { }

            bool keep = true;
            if (!silent && Directory.Exists(Paths.DataDir))
            {
                DialogResult k = MessageBox.Show("要保留配置和日志吗？\r\n\r\n" + Paths.DataDir + "\r\n\r\n「是」保留（下次装回来接着用）　「否」一并删除",
                    "CloseGuard 卸载", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                keep = k == DialogResult.Yes;
            }

            // 自己删不掉自己：用 cmd 延迟删目录
            StringBuilder sb = new StringBuilder();
            sb.Append("/c ping -n 2 127.0.0.1 >nul & ");
            if (!keep) sb.Append("rd /s /q \"" + Paths.DataDir + "\" & ");
            sb.Append("del /f /q \"" + exe + "\" & ");
            sb.Append("del /f /q \"" + Path.Combine(dir, "Uninstall.exe") + "\" & ");
            sb.Append("rd /s /q \"" + dir + "\"");
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", sb.ToString()) { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
            }
            catch { }
        }
    }

    static class Program
    {
        static Bitmap icon96;

        /// <summary>工程图标是全 PNG 帧的 .ico：按目录找最大一帧直接解 PNG，别用 Icon.ToBitmap（会糊成 32×32）。</summary>
        public static Bitmap Icon96()
        {
            if (icon96 != null) return icon96;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream("cg.ico"))
                {
                    if (s != null)
                    {
                        byte[] all = new byte[s.Length];
                        s.Read(all, 0, all.Length);
                        int count = BitConverter.ToUInt16(all, 4);
                        int best = -1, bestSize = -1, bestLen = 0, bestOff = 0;
                        for (int i = 0; i < count; i++)
                        {
                            int e = 6 + i * 16;
                            int w = all[e] == 0 ? 256 : all[e];
                            int len = BitConverter.ToInt32(all, e + 8);
                            int off = BitConverter.ToInt32(all, e + 12);
                            if (w > bestSize) { bestSize = w; best = i; bestLen = len; bestOff = off; }
                        }
                        if (best >= 0 && bestLen > 0)
                        {
                            using (MemoryStream ms = new MemoryStream(all, bestOff, bestLen))
                            using (Bitmap bmp = new Bitmap(ms))
                                icon96 = new Bitmap(bmp);
                        }
                    }
                }
            }
            catch { }
            if (icon96 == null)
            {
                try { icon96 = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); } catch { }
            }
            return icon96;
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstall = false, silent = false;
            string dir = null;
            foreach (string a in args)
            {
                string s = a.Trim();
                if (s.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) || s.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                else if (s.Equals("/S", StringComparison.OrdinalIgnoreCase) || s.Equals("/silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (s.StartsWith("/D=", StringComparison.OrdinalIgnoreCase) || s.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase)) dir = s.Substring(3).Trim('"');
                else if (s.Equals("/AUTOSTART=0", StringComparison.OrdinalIgnoreCase)) Inst.Autostart = false;
                else if (s.Equals("/AUTOSTART=1", StringComparison.OrdinalIgnoreCase)) Inst.Autostart = true;
                else if (s.Equals("/DESKTOP=0", StringComparison.OrdinalIgnoreCase)) Inst.Desktop = false;
                else if (s.Equals("/DESKTOP=1", StringComparison.OrdinalIgnoreCase)) Inst.Desktop = true;
                else if (s.Equals("/RUN=0", StringComparison.OrdinalIgnoreCase)) Inst.RunAfter = false;
                else if (s.Equals("/RUN=1", StringComparison.OrdinalIgnoreCase)) Inst.RunAfter = true;
            }

            if (uninstall) { Uninstaller.Run(silent); return; }

            if (silent)
            {
                try { new SetupForm(true, dir).SilentInstall(); }
                catch (Exception ex) { try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "cg_setup.log"), DateTime.Now + " " + ex + "\r\n"); } catch { } }
                return;
            }

            Application.Run(new SetupForm(false, dir));
        }
    }
}




