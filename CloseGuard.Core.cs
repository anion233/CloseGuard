using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CloseGuard
{
    // ==================== 配置模型（与旧版 config.json 完全兼容）====================
    public class Rule
    {
        public string name { get; set; }
        public bool enabled { get; set; }
        public List<string> processes { get; set; }
        public string trigger { get; set; }
        public string quitMethod { get; set; }
        public bool resetSystemProxy { get; set; }
        public bool killChildProcesses { get; set; }
        public List<string> killExtraProcesses { get; set; }
        // 有些程序点 X 不是隐藏而是「最小化到任务栏」（Electron 类常见），勾上这项就一起算关闭
        public bool minimizeAsClose { get; set; }
        // 主进程的 exe 路径：只用来取界面图标，丢了也不影响结束逻辑
        public string exePath { get; set; }

        public Rule()
        {
            processes = new List<string>();
            killExtraProcesses = new List<string>();
            trigger = "hidden";
            quitMethod = "kill";
            enabled = true;
        }

        public Rule Clone()
        {
            Rule r = new Rule();
            r.name = name; r.enabled = enabled; r.trigger = trigger; r.quitMethod = quitMethod;
            r.resetSystemProxy = resetSystemProxy; r.killChildProcesses = killChildProcesses;
            r.minimizeAsClose = minimizeAsClose;
            r.processes = new List<string>(processes ?? new List<string>());
            r.killExtraProcesses = new List<string>(killExtraProcesses ?? new List<string>());
            r.exePath = exePath;
            return r;
        }

        public void Normalize()
        {
            name = name == null ? "" : name.Trim();
            processes = CleanNames(processes);
            killExtraProcesses = CleanNames(killExtraProcesses);
            trigger = "hidden";
            quitMethod = "kill";
            exePath = exePath == null ? "" : exePath.Trim();
            if (exePath.Length > 0 && !File.Exists(exePath)) exePath = "";
        }

        // 用进程名反查 exe 路径：进程在跑就直接取；没在跑就翻注册表 App Paths 和开始菜单快捷方式。
        // 只为了界面好看，取不到就返回空，绝不影响结束逻辑
        public static string ResolveExePath(string procName)
        {
            if (string.IsNullOrEmpty(procName)) return "";
            string pn = procName.Trim();
            if (pn.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) pn = pn.Substring(0, pn.Length - 4);
            try
            {
                Process[] arr = Process.GetProcessesByName(pn);
                try
                {
                    foreach (Process p in arr)
                    {
                        try
                        {
                            string f = p.MainModule.FileName;
                            if (!string.IsNullOrEmpty(f) && File.Exists(f)) return f;
                        }
                        catch { }
                    }
                }
                finally { foreach (Process p in arr) if (p != null) p.Dispose(); }
            }
            catch { }

            string fromReg = FromAppPaths(pn);
            if (fromReg.Length > 0) return fromReg;

            return FromStartMenu(pn);
        }

        static string FromAppPaths(string pn)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + pn + ".exe"))
                    if (k != null)
                    {
                        string v = k.GetValue("") as string;
                        if (!string.IsNullOrEmpty(v) && File.Exists(v)) return v;
                    }
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + pn + ".exe"))
                    if (k != null)
                    {
                        string v = k.GetValue("") as string;
                        if (!string.IsNullOrEmpty(v) && File.Exists(v)) return v;
                    }
            }
            catch { }
            return "";
        }

        static Dictionary<string, string> lnkMap;
        static readonly object lnkGate = new object();

        // 开始菜单快捷方式 → 目标 exe，第一次要花几百毫秒，之后走缓存
        static string FromStartMenu(string pn)
        {
            lock (lnkGate)
            {
                if (lnkMap == null)
                {
                    lnkMap = new Dictionary<string, string>();
                    BuildLnkMap();
                }
                string hit;
                if (lnkMap.TryGetValue(pn.ToLowerInvariant(), out hit)) return hit;
            }
            return "";
        }

        static void BuildLnkMap()
        {
            object shell = null;
            try { shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); } catch { return; }
            if (shell == null) return;
            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
            };
            int budget = 900;
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                string[] files;
                try { files = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); }
                catch { continue; }
                foreach (string f in files)
                {
                    if (budget-- <= 0) return;
                    try
                    {
                        object sc = shell.GetType().InvokeMember("CreateShortcut",
                            System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { f });
                        if (sc == null) continue;
                        string tgt = sc.GetType().InvokeMember("TargetPath",
                            System.Reflection.BindingFlags.GetProperty, null, sc, null) as string;
                        if (string.IsNullOrEmpty(tgt) || !File.Exists(tgt)) continue;
                        if (!tgt.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                        string key = Path.GetFileNameWithoutExtension(tgt).ToLowerInvariant();
                        if (!lnkMap.ContainsKey(key)) lnkMap[key] = tgt;
                    }
                    catch { }
                }
            }
        }

        static List<string> CleanNames(List<string> src)
        {
            List<string> res = new List<string>();
            if (src == null) return res;
            foreach (string raw in src)
            {
                string s = Watcher.Norm(raw);
                if (s.Length == 0 || s.Length > 64 || s.IndexOf('\\') >= 0 || s.IndexOf('/') >= 0) continue;
                if (!res.Contains(s)) res.Add(s);
            }
            return res;
        }
    }

    public class AppConfig
    {
        public int pollMs { get; set; }
        public int confirmDelayMs { get; set; }
        public int cooldownSeconds { get; set; }

        // ---- 外观（v1.7.0 设置界面）----
        public string theme { get; set; }          // glass＝雾玻璃 / flat＝平面
        public string accent { get; set; }         // blue / emerald / violet / amber / rose
        public int glassOpacity { get; set; }      // 45 - 100，玻璃与卡片的不透明度
        public string wallpaper { get; set; }      // 背景图片或视频的绝对路径，空＝纯柔光
        public string wallpaperKind { get; set; }  // "" / image / video
        public string wpMode { get; set; }         // fill / fit / tile / center
        public int wpBlur { get; set; }            // 0 - 30，壁纸模糊强度
        public int wpScrim { get; set; }           // 0 - 70，壁纸上方压的奶白纱浓度

        public List<Rule> rules { get; set; }

        public AppConfig()
        {
            pollMs = 500;
            confirmDelayMs = 700;
            cooldownSeconds = 3;
            theme = "glass";
            accent = "blue";
            glassOpacity = 100;
            wallpaper = "";
            wallpaperKind = "";
            wpMode = "fill";
            wpBlur = 0;
            wpScrim = 22;
            rules = new List<Rule>();
        }

        public void Normalize()
        {
            if (pollMs < 200) pollMs = 500;
            else if (pollMs > 10000) pollMs = 10000;
            if (confirmDelayMs < 100) confirmDelayMs = 700;
            else if (confirmDelayMs > 10000) confirmDelayMs = 10000;
            if (cooldownSeconds < 1) cooldownSeconds = 3;
            else if (cooldownSeconds > 3600) cooldownSeconds = 3600;

            if (theme != "flat" && theme != "pixel") theme = "glass";
            if (accent != "emerald" && accent != "violet" && accent != "amber"
                && accent != "rose" && accent != "blue") accent = "blue";
            if (glassOpacity < 30) glassOpacity = 30;
            else if (glassOpacity > 100) glassOpacity = 100;
            if (wallpaper == null) wallpaper = "";
            if (wallpaperKind == null) wallpaperKind = "";
            if (wallpaper.Trim().Length == 0) wallpaperKind = "";
            else if (wallpaperKind != "video") wallpaperKind = "image";
            if (wpMode != "fit" && wpMode != "tile" && wpMode != "center" && wpMode != "stretch") wpMode = "fill";
            if (wpBlur < 0) wpBlur = 0; else if (wpBlur > 48) wpBlur = 48;
            if (wpScrim < 0) wpScrim = 0; else if (wpScrim > 100) wpScrim = 100;

            if (rules == null) rules = new List<Rule>();
            List<Rule> clean = new List<Rule>();
            foreach (Rule r in rules)
            {
                if (r == null) continue;
                r.Normalize();
                if (r.processes.Count > 0) clean.Add(r);
            }
            rules = clean;
            // 启动后把「已启用」的规则排到前面；OrderByDescending 是稳定排序，
            // 同一组内保持用户拖动排序后的相对位置，不会随机打乱。
            rules = rules.OrderByDescending(r => r.enabled).ToList();
        }
    }

    // ==================== 系统 API ====================
    internal static class Native
    {
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int c);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [DllImport("wininet.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern bool InternetSetOption(IntPtr h, int opt, IntPtr buf, int len);
        [DllImport("kernel32.dll")] public static extern bool ProcessIdToSessionId(uint pid, out uint sessionId);

        public delegate bool EnumProc(IntPtr h, IntPtr l);
    }

    // ==================== 路径与日志 ====================
    internal static class AppPaths
    {
        public static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CloseGuard");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }
        public static string ConfigFile { get { return Path.Combine(Dir, "config.json"); } }
        public static string LogFile { get { return Path.Combine(Dir, "CloseGuard.log"); } }
    }

    internal static class Logger
    {
        static readonly object gate = new object();
        public static Action<string> OnLine;

        public static void Write(string msg)
        {
            string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + msg;
            try
            {
                lock (gate)
                {
                    File.AppendAllText(AppPaths.LogFile, line + Environment.NewLine, Encoding.UTF8);
                    FileInfo fi = new FileInfo(AppPaths.LogFile);
                    if (fi.Length > 256 * 1024)
                    {
                        string[] all = File.ReadAllLines(AppPaths.LogFile, Encoding.UTF8);
                        int keep = Math.Min(all.Length, 300);
                        File.WriteAllLines(AppPaths.LogFile, all.Skip(all.Length - keep), Encoding.UTF8);
                    }
                }
            }
            catch { }
            Action<string> h = OnLine;
            if (h != null) { try { h(line); } catch { } }
        }
    }

    // ==================== 监听引擎 ====================
    public class Watcher
    {
        class St
        {
            public bool Armed;
            public bool PendingSet;
            public DateTime Pending;
        }

        class WndStat
        {
            public int Normal;
            public int Minimized;
        }

        // 数一个进程真正「看得见的顶层窗口」：有标题、非 1x1 托盘窗口、可见。
        // 只认 MainWindowHandle 会在窗口被销毁/换句柄时漏判（SakuraCat 这类 Electron 程序点 X 是缩小化）
        static WndStat ScanWindows(int pid)
        {
            WndStat s = new WndStat();
            IntPtr zero = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint p;
                Native.GetWindowThreadProcessId(h, out p);
                if ((int)p != pid) return true;
                if (Native.GetWindowTextLength(h) <= 0) return true;
                if (!Native.IsWindowVisible(h)) return true;
                Native.RECT r;
                if (!Native.GetWindowRect(h, out r)) return true;
                if (r.R - r.L < 60 || r.B - r.T < 40) return true;
                if (Native.IsIconic(h)) s.Minimized++; else s.Normal++;
                return true;
            }, zero);
            return s;
        }

        class ProcRef
        {
            public int Pid;
            public string Name;
            public long StartTicks;
            public string Path;
        }

        static readonly object closeGate = new object();

        readonly Dictionary<string, St> states = new Dictionary<string, St>();
        readonly Dictionary<string, DateTime> cooldowns = new Dictionary<string, DateTime>();

        public AppConfig Config { get; set; }
        public bool Paused { get; set; }
        public Action OnHit;

        internal static string Norm(string s)
        {
            if (s == null) return "";
            s = s.Trim();
            if (s.Length == 0) return "";
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s;
        }

        public void Tick()
        {
            AppConfig cfg = Config;
            if (cfg == null || Paused) return;

            DateTime now = DateTime.Now;
            HashSet<string> alive = new HashSet<string>();
            int self;
            using (Process cur = Process.GetCurrentProcess()) { self = cur.Id; }

            List<string> stale = new List<string>();
            foreach (KeyValuePair<string, DateTime> kv in cooldowns)
                if ((now - kv.Value).TotalMinutes > 10) stale.Add(kv.Key);
            foreach (string k in stale) cooldowns.Remove(k);

            if (cfg.rules != null)
            foreach (Rule rule in cfg.rules)
            {
                if (rule == null || !rule.enabled || rule.processes == null) continue;
                foreach (string raw in rule.processes)
                {
                    string pn = Norm(raw);
                    if (pn.Length == 0) continue;
                    Process[] ps = null;
                    try { ps = Process.GetProcessesByName(pn); }
                    catch { continue; }
                    if (ps == null) continue;

                    try
                    {
                        foreach (Process p in ps)
                        {
                            if (p == null || p.Id == self) continue;
                            string key = rule.name + "|" + p.Id;
                            alive.Add(key);

                            St st;
                            if (!states.TryGetValue(key, out st)) { st = new St(); states[key] = st; }

                            WndStat ws = ScanWindows(p.Id);

                            // 只要还看得见一个正常窗口，就说明它没被关掉，重新武装
                            if (ws.Normal > 0)
                            {
                                st.Armed = true; st.PendingSet = false;
                                continue;
                            }

                            // 没有正常窗口了：可能是隐藏到托盘、窗口被销毁，也可能只是最小化到任务栏。
                            // 最小化要不要算「关闭」由每条规则自己决定（Electron 程序点 X 常常就是最小化）
                            bool gone = ws.Minimized > 0 ? rule.minimizeAsClose : true;
                            if (!st.Armed || !gone)
                            {
                                if (!gone) st.PendingSet = false;
                                continue;
                            }

                            if (!st.PendingSet)
                            {
                                st.PendingSet = true; st.Pending = now;
                                Logger.Write("【" + rule.name + "】窗口已隐藏/缩到托盘（PID " + p.Id + "），等待确认");
                                continue;
                            }
                            if ((now - st.Pending).TotalMilliseconds < cfg.confirmDelayMs) continue;

                            Fire(rule, p, ws.Minimized > 0 ? "窗口缩到托盘" : "窗口被隐藏到托盘", key);
                        }
                    }
                    finally
                    {
                        foreach (Process p in ps)
                            if (p != null) p.Dispose();
                    }
                }
            }

            foreach (string k in states.Keys.ToList())
                if (!alive.Contains(k)) states.Remove(k);
        }

        static ProcRef Capture(Process p)
        {
            ProcRef r = new ProcRef();
            r.Pid = p.Id;
            r.Name = p.ProcessName;
            try { r.StartTicks = p.StartTime.Ticks; } catch { r.StartTicks = 0; }
            try { r.Path = p.MainModule.FileName; } catch { r.Path = ""; }
            return r;
        }

        static bool SameProcess(ProcRef r)
        {
            try
            {
                using (Process p = Process.GetProcessById(r.Pid))
                {
                    if (!string.Equals(p.ProcessName, r.Name, StringComparison.OrdinalIgnoreCase)) return false;
                    if (r.StartTicks != 0 && p.StartTime.Ticks != r.StartTicks) return false;
                    if (!string.IsNullOrEmpty(r.Path))
                    {
                        string cur = "";
                        try { cur = p.MainModule.FileName; } catch { return false; }
                        if (!string.Equals(cur, r.Path, StringComparison.OrdinalIgnoreCase)) return false;
                    }
                    return true;
                }
            }
            catch { return false; }
        }

        void Fire(Rule rule, Process p, string why, string key)
        {
            DateTime last;
            if (cooldowns.TryGetValue(rule.name, out last)
                && (DateTime.Now - last).TotalSeconds < Math.Max(1, Config.cooldownSeconds))
            {
                states.Remove(key);
                return;
            }
            cooldowns[rule.name] = DateTime.Now;
            states.Remove(key);

            int pid = p.Id;
            ProcRef target = Capture(p);
            uint session;
            using (Process cur = Process.GetCurrentProcess()) { session = (uint)cur.SessionId; }
            Logger.Write("【" + rule.name + "】命中（" + why + "），PID " + pid);
            Action hit = OnHit;
            if (hit != null) { try { hit(); } catch { } }
            Rule copy = rule.Clone();
            Task.Factory.StartNew(delegate { DoClose(copy, target, session); });
        }

        void DoClose(Rule rule, ProcRef target, uint session)
        {
            lock (closeGate)
            {
                try
                {
                    if (!SameProcess(target))
                    {
                        Logger.Write("  跳过收尾：目标进程已退出或更换（PID " + target.Pid + "）");
                        return;
                    }
                    if (rule.resetSystemProxy) DisableProxy();
                    if (rule.killChildProcesses) KillChildren(target);
                    foreach (string ex in rule.killExtraProcesses) KillByName(Norm(ex), session);

                    // 精简后统一直接结束，不再等待 WM_CLOSE（避免 PID 复用窗口）
                    if (!SameProcess(target))
                    {
                        Logger.Write("  跳过结束主进程：PID " + target.Pid + " 已复用");
                        return;
                    }
                    try
                    {
                        using (Process p2 = Process.GetProcessById(target.Pid)) { p2.Kill(); }
                        Logger.Write("  已结束主进程 " + target.Name + " (" + target.Pid + ")");
                    }
                    catch (ArgumentException) { Logger.Write("  主进程已自行退出"); }
                    catch (Exception ex) { Logger.Write("  结束主进程失败: " + ex.Message); }

                    Thread.Sleep(300);
                    if (rule.resetSystemProxy) DisableProxy();
                    foreach (string ex in rule.killExtraProcesses) KillByName(Norm(ex), session);
                }
                catch (Exception ex) { Logger.Write("  收尾异常: " + ex.Message); }
            }
        }

        static void DisableProxy()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings", true))
                {
                    if (k == null) return;
                    object v = k.GetValue("ProxyEnable");
                    int enabled;
                    if (v == null || !int.TryParse(v.ToString(), out enabled) || enabled != 1) return;
                    k.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                    Native.InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
                    Native.InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);
                    Logger.Write("  已断开系统代理（ProxyEnable=0）");
                }
            }
            catch (Exception ex) { Logger.Write("  恢复系统代理失败: " + ex.Message); }
        }

        // 自动检测：把规则进程当前正在运行的子进程（含往下两层）收集成名字，供「自动检测」按钮填入
        public static List<string> FindChildNames(List<string> procs)
        {
            List<string> found = new List<string>();
            if (procs == null) return found;

            List<int> level = new List<int>();
            HashSet<int> seen = new HashSet<int>();
            foreach (string raw in procs)
            {
                string pn = Norm(raw);
                if (pn.Length == 0) continue;
                Process[] ps = null;
                try { ps = Process.GetProcessesByName(pn); }
                catch { continue; }
                if (ps == null) continue;
                try
                {
                    foreach (Process p in ps)
                        if (p != null && seen.Add(p.Id)) level.Add(p.Id);
                }
                finally { foreach (Process p in ps) if (p != null) p.Dispose(); }
            }

            for (int depth = 0; depth < 2 && level.Count > 0; depth++)
            {
                List<int> next = new List<int>();
                foreach (int pid in level)
                {
                    try
                    {
                        string q = "SELECT ProcessId, Name, ExecutablePath FROM Win32_Process WHERE ParentProcessId=" + pid;
                        using (System.Management.ManagementObjectSearcher s = new System.Management.ManagementObjectSearcher(q))
                        using (System.Management.ManagementObjectCollection coll = s.Get())
                        {
                            foreach (System.Management.ManagementObject o in coll)
                            {
                                using (o)
                                {
                                    int cid = Convert.ToInt32(o["ProcessId"]);
                                    string cn = Convert.ToString(o["Name"]);
                                    string cp = Convert.ToString(o["ExecutablePath"]);
                                    if (cid <= 0 || !seen.Add(cid)) continue;
                                    if (AppScanner.IsSystem(cn, cp)) continue;
                                    string n = Norm(cn);
                                    if (n.Length == 0) continue;
                                    if (!found.Contains(n)) found.Add(n);
                                    next.Add(cid);
                                }
                            }
                        }
                    }
                    catch (Exception ex) { Logger.Write("  检测子进程失败: " + ex.Message); }
                }
                level = next;
            }

            // 规则本身的进程名不算「附加进程」
            foreach (string raw in procs)
            {
                string pn = Norm(raw);
                if (pn.Length > 0)
                    found.RemoveAll(delegate(string x) { return string.Equals(x, pn, StringComparison.OrdinalIgnoreCase); });
            }
            return found;
        }

        static void KillChildren(ProcRef owner)
        {
            if (!SameProcess(owner)) return;
            try
            {
                string q = "SELECT ProcessId, Name, ExecutablePath FROM Win32_Process WHERE ParentProcessId=" + owner.Pid;
                using (System.Management.ManagementObjectSearcher s = new System.Management.ManagementObjectSearcher(q))
                using (System.Management.ManagementObjectCollection coll = s.Get())
                {
                    foreach (System.Management.ManagementObject o in coll)
                    {
                        using (o)
                        {
                            int cid = Convert.ToInt32(o["ProcessId"]);
                            string cn = Convert.ToString(o["Name"]);
                            string cp = Convert.ToString(o["ExecutablePath"]);
                            if (AppScanner.IsSystem(cn, cp)) continue;
                            try
                            {
                                using (Process c = Process.GetProcessById(cid))
                                {
                                    if (!string.Equals(c.ProcessName, cn, StringComparison.OrdinalIgnoreCase)) continue;
                                    c.Kill();
                                    Logger.Write("  已结束子进程 " + cn + " (" + cid + ")");
                                }
                            }
                            catch (Exception ex) { Logger.Write("  结束子进程失败 " + cn + ": " + ex.Message); }
                        }
                    }
                }
            }
            catch (Exception ex) { Logger.Write("  枚举子进程失败: " + ex.Message); }
        }

        static void KillByName(string name, uint session)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 64) return;
            if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0) return;
            Process[] ps = null;
            try { ps = Process.GetProcessesByName(name); }
            catch { return; }
            if (ps == null) return;
            try
            {
                foreach (Process p in ps)
                {
                    if (p == null) continue;
                    try
                    {
                        uint sid;
                        if (!Native.ProcessIdToSessionId((uint)p.Id, out sid) || sid != session) continue;
                        string path = "";
                        try { path = p.MainModule.FileName; } catch { continue; }
                        if (AppScanner.IsSystem(p.ProcessName, path)) continue;
                        int id = p.Id;
                        p.Kill();
                        Logger.Write("  已结束附加进程 " + name + " (" + id + ")");
                    }
                    catch (Exception ex) { Logger.Write("  结束附加进程失败 " + name + ": " + ex.Message); }
                }
            }
            finally
            {
                foreach (Process p in ps)
                    if (p != null) p.Dispose();
            }
        }
    }

    // ==================== 扫描模型 ====================
    public class ScanItem
    {
        public string Proc;
        public string Title;
        public string State;
        public bool Exists;
        public string Path;
    }

    public static class AppScanner
    {
        static readonly string[] Blacklist = new string[]
        {
            "explorer","svchost","dwm","conhost","csrss","winlogon","services","lsass","smss","wininit",
            "spoolsv","taskhostw","RuntimeBroker","dllhost","sihost","fontdrvhost","ctfmon","TextInputHost",
            "ApplicationFrameHost","ShellHost","SystemSettings","SearchHost","StartMenuExperienceHost",
            "SearchApp","ShellExperienceHost","LockApp","UserOOBEBroker","WmiPrvSE","SearchIndexer",
            "SecurityHealthSystray","SecurityHealthService","SystrayComponent","backgroundTaskHost","Widgets",
            "PhoneExperienceHost","YourPhone","CrossDeviceResume","MicrosoftStartFeedProvider","GCUService",
            "aha_doctor","GameViewerServer","OSDTpDetect","NahimicSvc64","nahimicNotifSys","nvcontainer",
            "NVDisplay.Container","nvsphelper64","amdow","AMDRSServ","AMDRSSrcExt","atieclxx","RadeonSoftware",
            "SenaryAudioApp","wallpaper64","TabTip","MSCTFIME","SystemSettings","Registry","audiodg",
            "WUDFHost","taskeng","MoUsoCoreWorker","TrustedInstaller","smartscreen","MsMpEng","NisSrv"
        };

        static readonly Regex Noise = new Regex(
            @"^(Default IME|MSCTFIME UI|GDI\+ Window.*|.*Hidden Window.*|DDE Server Window|\.NET-BroadcastEventWindow.*|MediaContextNotificationWindow|SystemResourceNotifyWindow|WISPTIS|DesktopWindowXamlSource|Windows Push Notifications Platform|Task Host Window|NvContainerWindowClass.*|CiceroUIWndFrame|Shell Handwriting Canvas|__wglDummyWindowFodder|NVOGLDC invisible|CallBackWindowThread|MiracastConnectionWindow|MS_WebcheckMonitor|SonicMapperOSD|PToyTrayIconWindow|TrayIconWindow.*)$",
            RegexOptions.IgnoreCase);

        public static bool IsSystem(string name, string exePath)
        {
            if (string.IsNullOrEmpty(name)) return true;
            if (Blacklist.Any(b => string.Equals(b, name, StringComparison.OrdinalIgnoreCase))) return true;
            try
            {
                if (!string.IsNullOrEmpty(exePath))
                {
                    string full = System.IO.Path.GetFullPath(exePath);
                    string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                    if (full.StartsWith(win, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }
            return false;
        }

        public static List<ScanItem> Scan(HashSet<string> existing, string selfName)
        {
            Dictionary<int, ScanItem> map = new Dictionary<int, ScanItem>();
            Dictionary<int, bool[]> flags = new Dictionary<int, bool[]>(); // [hidden, minimized, normal]

            Native.EnumProc cb = delegate(IntPtr hwnd, IntPtr lp)
            {
                int len = Native.GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                StringBuilder sb = new StringBuilder(len + 2);
                Native.GetWindowText(hwnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (string.IsNullOrEmpty(title)) return true;

                uint pid;
                Native.GetWindowThreadProcessId(hwnd, out pid);
                int p = (int)pid;
                bool vis = Native.IsWindowVisible(hwnd);
                bool ico = Native.IsIconic(hwnd);

                if (!vis && Noise.IsMatch(title)) return true;

                string pname = null, ppath = null;
                try
                {
                    using (Process proc = Process.GetProcessById(p))
                    {
                        pname = proc.ProcessName;
                        try { ppath = proc.MainModule.FileName; } catch { }
                    }
                }
                catch { return true; }

                if (pname == selfName) return true;
                if (IsSystem(pname, ppath)) return true;

                bool[] f;
                if (!flags.TryGetValue(p, out f)) { f = new bool[3]; flags[p] = f; }
                if (!vis) f[0] = true;
                else if (ico) f[1] = true;
                else f[2] = true;

                ScanItem it;
                if (!map.TryGetValue(p, out it))
                {
                    it = new ScanItem();
                    it.Proc = pname;
                    it.Title = title;
                    it.Path = ppath;
                    map[p] = it;
                }
                else if (title.Length > it.Title.Length) it.Title = title;

                return true;
            };

            Native.EnumWindows(cb, IntPtr.Zero);

            List<ScanItem> list = new List<ScanItem>();
            foreach (int p in map.Keys)
            {
                ScanItem it = map[p];
                bool[] f = flags[p];
                if (f[1]) it.State = "最小化残留";
                else if (f[0]) it.State = "托盘隐藏";
                else it.State = "正常显示";
                it.Exists = existing.Contains(it.Proc.ToLowerInvariant());
                list.Add(it);
            }

            return list
                .OrderBy(delegate(ScanItem i) { return i.State == "正常显示" ? 1 : 0; })
                .ThenBy(delegate(ScanItem i) { return i.Proc; })
                .ToList();
        }
    }


    // ==================== 入口 ====================
    internal static class Program
    {
        [STAThread]
        // 隐藏自检入口：把当前配置下的壁纸加载 / 模糊 / 取色结果写进日志，方便不开界面验收
        static void ProbeWallpaper()
        {
            try
            {
                AppConfig c = new AppConfig();
                if (File.Exists(AppPaths.ConfigFile))
                {
                    string txt = File.ReadAllText(AppPaths.ConfigFile, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        AppConfig l = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<AppConfig>(txt);
                        if (l != null) c = l;
                    }
                }
                c.Normalize();
                Appearance.Apply(c);
                Logger.Write("PROBE theme=" + c.theme + " accent=" + Appearance.AccentKey
                    + " mode=" + Appearance.WpMode + " blur=" + Appearance.WpBlur + " scrim=" + Appearance.WpScrim
                    + " wp=" + (c.wallpaper == null ? "" : c.wallpaper) + " kind=" + c.wallpaperKind
                    + " has=" + Appearance.HasWallpaper + " video=" + Appearance.IsVideo);
                Bitmap f = Appearance.WallpaperFrame;
                if (f != null)
                {
                    Logger.Write("PROBE frame=" + f.Width + "x" + f.Height);
                    string o = Path.Combine(AppPaths.Dir, "probe_wallpaper.png");
                    f.Save(o, System.Drawing.Imaging.ImageFormat.Png);
                    Logger.Write("PROBE saved=" + o + " accentOfWall=" + Appearance.ExtractAccent());
                }
                if (Appearance.IsVideo) Logger.Write("PROBE videoframe=" + (VideoBackground.CurrentFrame == null ? "null" : "ok"));
            }
            catch (Exception ex) { Logger.Write("PROBE fail: " + ex.Message); }
        }

        static void Main(string[] args)
        {
            bool tray = args != null && args.Any(delegate(string a) { return string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase); });

            try { Native.SetProcessDPIAware(); } catch { }

            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\CloseGuardApp", out created))
            {
                if (!created)
                {
                    IntPtr h = Native.FindWindow(null, "CloseGuard - 点 X 真正退出");
                    if (h != IntPtr.Zero)
                    {
                        Native.ShowWindow(h, 9);
                        Native.SetForegroundWindow(h);
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Logger.Write("CloseGuard 启动" + (tray ? "（托盘模式）" : ""));
                if (args != null && args.Any(delegate(string a) { return string.Equals(a, "--probe", StringComparison.OrdinalIgnoreCase); }))
                {
                    ProbeWallpaper();
                    return;
                }
                // 排障：--menushot[=glass|flat|pixel] 离屏渲染托盘右键菜单到 %TEMP%\cg_menu.png，锁屏也能核对主题
                string msArg = null;
                if (args != null)
                    foreach (string a0 in args)
                        if (a0 != null && a0.StartsWith("--menushot", StringComparison.OrdinalIgnoreCase)) { msArg = a0; break; }
                if (msArg != null)
                {
                    string th = msArg.Contains("=") ? msArg.Substring(msArg.IndexOf('=') + 1) : "glass";
                    AppConfig mc = new AppConfig();
                    mc.theme = th;
                    mc.Normalize();
                    Appearance.Apply(mc);
                    using (MiniMenu m = new MiniMenu())
                    {
                        m.Items.Add("打开主界面");
                        m.Items.Add("暂停 / 继续监听");
                        m.Items.Add(new ToolStripSeparator());
                        m.Items.Add("退出 CloseGuard");
                        m.CreateControl();
                        m.PerformLayout();
                        Size ps = m.GetPreferredSize(Size.Empty);
                        m.Size = new Size(Math.Max(ps.Width, 196), ps.Height);
                        m.PerformLayout();
                        string outp = Path.Combine(Path.GetTempPath(), "cg_menu_" + th + ".png");
                        using (Bitmap bmp = new Bitmap(m.Width, m.Height))
                        {
                            m.DrawToBitmap(bmp, new Rectangle(0, 0, m.Width, m.Height));
                            bmp.Save(outp, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        Logger.Write("--menushot：" + outp + " " + m.Width + "x" + m.Height);
                    }
                    return;
                }

                MainForm win = new MainForm(tray);
                win.SyncAutostartPath();   // 换过目录/安装位置后把 Run 里的旧路径改成现在这一个
                // 排障：--demo=alert|toast|pop|tip 启动后把某一层"弹出来的东西"摊出来，供无鼠标环境核对三主题
                string demoArg = null;
                if (args != null)
                    foreach (string a1 in args)
                        if (a1 != null && a1.StartsWith("--demo=", StringComparison.OrdinalIgnoreCase)) { demoArg = a1.Substring(7); break; }
                if (demoArg != null)
                {
                    string kind = demoArg;
                    win.Shown += delegate
                    {
                        System.Windows.Forms.Timer dt = new System.Windows.Forms.Timer();
                        dt.Interval = 900;
                        dt.Tick += delegate
                        {
                            dt.Stop();
                            dt.Dispose();
                            win.PlayDemo(kind);
                        };
                        dt.Start();
                    };
                }
                // 排障：--menu 启动后把托盘右键菜单摊在屏幕左上，供无鼠标环境截图核对主题
                if (args != null && args.Any(delegate(string a) { return string.Equals(a, "--menu", StringComparison.OrdinalIgnoreCase); }))
                {
                    win.Shown += delegate
                    {
                        System.Windows.Forms.Timer mt = new System.Windows.Forms.Timer();
                        mt.Interval = 1500;
                        mt.Tick += delegate
                        {
                            mt.Stop();
                            mt.Dispose();
                            win.ShowTrayMenuForShot(new Point(360, 360));
                        };
                        mt.Start();
                    };
                }
                Application.Run(win);
                GC.KeepAlive(mutex);

            }
        }
    }
}
