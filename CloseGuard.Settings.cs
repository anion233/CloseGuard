using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CloseGuard
{
    // ==================== 外观状态（主题 / 主题色 / 透明度 / 背景） ====================
    internal static class Appearance
    {
        public static bool Flat;                 // true＝平面（v1.4.1 的味道），false＝雾玻璃
        public static bool Pixel;                // true＝像素风（v1.8.0：直角硬边 + 点阵底）
        public static float GlassAlpha = 1f;     // 0.45 - 1，玻璃与卡片的不透明度
        public static string AccentKey = "blue";
        public static string WpMode = "fill";    // fill / fit / tile / center / stretch
        public static int WpBlur;                // 0 - 48
        public static int WpScrim = 22;          // 0 - 100，压在上面的奶白纱

        static string wpPath = "";
        static bool wpVideo;
        static Bitmap wpImage;
        static Bitmap wpSmall;                   // 缩小后再放大＝廉价高斯，用来做模糊壁纸

        public static bool HasWallpaper
        {
            get { return WallpaperFrame != null; }
        }

        public static bool IsVideo
        {
            get { return wpVideo && wpPath.Length > 0; }
        }

        public static Bitmap WallpaperFrame
        {
            get
            {
                if (wpPath.Length == 0) return null;
                if (wpVideo) return VideoBackground.CurrentFrame;
                return Blurred();
            }
        }

        // 模糊用的是"先缩小再放大"的两步模糊，代价几乎为零；模糊 0 就直接用原图
        static Bitmap Blurred()
        {
            if (wpImage == null) return null;
            if (WpBlur <= 0) return wpImage;
            int div = 2 + WpBlur / 4;                       // 0 -> 2, 48 -> 14
            int w = Math.Max(8, wpImage.Width / div), h = Math.Max(8, wpImage.Height / div);
            if (wpSmall != null && wpSmall.Width == w && wpSmall.Height == h) return wpSmall;
            if (wpSmall != null) { wpSmall.Dispose(); wpSmall = null; }
            try
            {
                Bitmap small = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(wpImage, new Rectangle(0, 0, w, h));
                }
                wpSmall = small;
            }
            catch { wpSmall = null; }
            return wpSmall ?? wpImage;
        }

        // 从壁纸里挑一颗主题色：扔掉灰的、过暗过亮的，按色相投票，再落到五颗预设里
        public static string ExtractAccent()
        {
            Bitmap src = WallpaperFrame;
            if (src == null) return "";
            float[] w = new float[5];
            string[] keys = new string[] { "blue", "emerald", "violet", "amber", "rose" };
            float[] hue = new float[] { 210f, 158f, 250f, 33f, 340f };
            try
            {
                int step = Math.Max(1, Math.Min(src.Width, src.Height) / 48);
                for (int y = 0; y < src.Height; y += step)
                {
                    for (int x = 0; x < src.Width; x += step)
                    {
                        Color c = src.GetPixel(x, y);
                        float hh, ss, ll;
                        ToHsl(c, out hh, out ss, out ll);
                        if (ss < 0.16f || ll < 0.16f || ll > 0.86f) continue;
                        float weight = ss * (1f - Math.Abs(ll - 0.5f));
                        for (int i = 0; i < 5; i++)
                        {
                            float d = Math.Abs(hh - hue[i]);
                            if (d > 180f) d = 360f - d;
                            w[i] += weight / (1f + d / 24f);
                        }
                    }
                }
            }
            catch { return ""; }
            int best = -1;
            float bw = 0f;
            for (int i = 0; i < 5; i++) if (w[i] > bw) { bw = w[i]; best = i; }
            return best < 0 ? "" : keys[best];
        }

        static void ToHsl(Color c, out float h, out float s, out float l)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2f;
            float d = max - min;
            if (d < 0.0001f) { h = 0f; s = 0f; return; }
            s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
            if (max == r) h = ((g - b) / d + (g < b ? 6f : 0f)) * 60f;
            else if (max == g) h = ((b - r) / d + 2f) * 60f;
            else h = ((r - g) / d + 4f) * 60f;
        }

        public static void Apply(AppConfig cfg)
        {
            if (cfg == null) return;
            Flat = cfg.theme == "flat";
            Pixel = cfg.theme == "pixel";
            T.Pixel = Pixel;
            float a = cfg.glassOpacity / 100f;
            if (a < 0.30f) a = 0.30f;
            if (a > 1f) a = 1f;
            GlassAlpha = a;
            AccentKey = cfg.accent;
            T.SetAccent(cfg.accent);
            T.ReduceMotion = U.SystemReduceMotion();   // 尊重系统「减少动态效果」
            WpMode = cfg.wpMode;
            WpBlur = cfg.wpBlur;
            WpScrim = cfg.wpScrim;
            if (wpSmall != null) { wpSmall.Dispose(); wpSmall = null; }   // 模糊档位变了就重算

            string p = cfg.wallpaper == null ? "" : cfg.wallpaper.Trim();
            bool video = cfg.wallpaperKind == "video";
            if (p != wpPath || video != wpVideo)
            {
                wpPath = p;
                wpVideo = video;
                DropImage();
                if (p.Length == 0) VideoBackground.Stop();
                else if (video) VideoBackground.Start(p);
                else
                {
                    VideoBackground.Stop();
                    try
                    {
                        byte[] raw = File.ReadAllBytes(p);
                        using (MemoryStream ms = new MemoryStream(raw))
                        using (Image img = Image.FromStream(ms))
                            wpImage = new Bitmap(img);
                    }
                    catch { wpImage = null; }
                }
            }
            else if (!video && wpImage == null && p.Length > 0)
            {
                try
                {
                    using (Image img = Image.FromFile(p))
                        wpImage = new Bitmap(img);
                }
                catch { wpImage = null; }
            }
        }

        static void DropImage()
        {
            if (wpImage != null) { wpImage.Dispose(); wpImage = null; }
            if (wpSmall != null) { wpSmall.Dispose(); wpSmall = null; }
        }

        public static string Describe(AppConfig cfg)
        {
            string th = cfg.theme == "flat" ? "平面" : (cfg.theme == "pixel" ? "像素风" : "雾玻璃");
            string bg = string.IsNullOrEmpty(cfg.wallpaper) ? "纯柔光"
                : (cfg.wallpaperKind == "video" ? "视频" : "图片") + " " + Path.GetFileName(cfg.wallpaper);
            return th + " · 主题色 " + cfg.accent + " · 透明度 " + cfg.glassOpacity + "% · " + bg;
        }
    }

    // ==================== 视频背景（WPF MediaPlayer 抓帧 → GDI+ 直接贴） ====================
    // WinForms 没有视频控件；这里用一个 STA 线程 + Dispatcher 跑 MediaPlayer，
    // 每 90ms 把当前帧渲染成位图交给界面当"会动的壁纸"。取不到帧就当作没有背景，不会崩。
    internal static class VideoBackground
    {
        const int FrameW = 1024, FrameH = 576;

        static readonly object gate = new object();
        static Bitmap[] bufs;
        static int writeIdx;
        static Bitmap published;
        static Thread thread;
        static System.Windows.Threading.Dispatcher dispatcher;
        static System.Windows.Media.MediaPlayer player;
        static System.Windows.Threading.DispatcherTimer tick;
        static string current = "";

        public static event Action FrameTick;

        public static Bitmap CurrentFrame
        {
            get { lock (gate) { return published; } }
        }

        public static void Start(string file)
        {
            if (file == current && thread != null && thread.IsAlive) return;
            Stop();
            current = file;
            try
            {
                thread = new Thread(delegate() { Run(file); });
                thread.IsBackground = true;
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
            catch { thread = null; }
        }

        public static void Stop()
        {
            current = "";
            try
            {
                System.Windows.Threading.Dispatcher d = dispatcher;
                if (d != null)
                    d.BeginInvoke(new Action(delegate
                    {
                        try { if (tick != null) tick.Stop(); } catch { }
                        try { if (player != null) { player.Stop(); player.Close(); player = null; } } catch { }
                        d.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority.Background);
                    }));
            }
            catch { }
            dispatcher = null;
            lock (gate) { published = null; }
        }

        static void Run(string file)
        {
            try
            {
                dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                bufs = new Bitmap[2];
                for (int i = 0; i < 2; i++) bufs[i] = new Bitmap(FrameW, FrameH, PixelFormat.Format32bppPArgb);

                player = new System.Windows.Media.MediaPlayer();
                player.Volume = 0;
                player.ScrubbingEnabled = true;
                player.Open(new Uri(file));
                player.Play();

                tick = new System.Windows.Threading.DispatcherTimer();
                tick.Interval = TimeSpan.FromMilliseconds(90);
                tick.Tick += delegate { Grab(); };
                tick.Start();
                System.Windows.Threading.Dispatcher.Run();
            }
            catch
            {
                lock (gate) { published = null; }
            }
        }

        static void Grab()
        {
            try
            {
                if (player == null || bufs == null) return;
                System.Windows.Media.Imaging.RenderTargetBitmap rtb =
                    new System.Windows.Media.Imaging.RenderTargetBitmap(FrameW, FrameH, 96, 96,
                        System.Windows.Media.PixelFormats.Pbgra32);
                System.Windows.Media.DrawingVisual dv = new System.Windows.Media.DrawingVisual();
                System.Windows.Media.DrawingContext dc = dv.RenderOpen();
                dc.DrawVideo(player, new System.Windows.Rect(0, 0, FrameW, FrameH));
                dc.Close();
                rtb.Render(dv);
                rtb.Freeze();
                Bitmap target = bufs[writeIdx];
                BitmapData bd = target.LockBits(new Rectangle(0, 0, FrameW, FrameH),
                    ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
                try { rtb.CopyPixels(new System.Windows.Int32Rect(0, 0, FrameW, FrameH), bd.Scan0, bd.Stride * FrameH, bd.Stride); }
                finally { target.UnlockBits(bd); }
                lock (gate) { published = target; writeIdx ^= 1; }
                Action h = FrameTick;
                if (h != null) h();
            }
            catch { }
        }
    }

    // ==================== 配置文件（.txt）读写 ====================
    internal static class ConfigIO
    {
        public const string Header = "CloseGuard 配置导出";

        public static void Export(AppConfig cfg, string path)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# " + Header + " v1（文本可直接手改，导入按 [rule] 分块读）");
            sb.AppendLine("# 布尔值写 1 / 0；processes 与 extra 用英文逗号分隔");
            sb.AppendLine("[meta]");
            sb.AppendLine("version=" + Ver());
            sb.AppendLine("exported=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("pollMs=" + cfg.pollMs);
            sb.AppendLine("confirmDelayMs=" + cfg.confirmDelayMs);
            sb.AppendLine("cooldownSeconds=" + cfg.cooldownSeconds);
            sb.AppendLine("[appearance]");
            sb.AppendLine("theme=" + cfg.theme);
            sb.AppendLine("accent=" + cfg.accent);
            sb.AppendLine("glassOpacity=" + cfg.glassOpacity);
            sb.AppendLine("wallpaper=" + (cfg.wallpaper ?? ""));
            sb.AppendLine("wallpaperKind=" + (cfg.wallpaperKind ?? ""));
            sb.AppendLine("wpMode=" + cfg.wpMode);
            sb.AppendLine("wpBlur=" + cfg.wpBlur);
            sb.AppendLine("wpScrim=" + cfg.wpScrim);
            foreach (Rule r in cfg.rules)
            {
                sb.AppendLine("[rule]");
                sb.AppendLine("name=" + r.name);
                sb.AppendLine("enabled=" + (r.enabled ? "1" : "0"));
                sb.AppendLine("processes=" + string.Join(",", r.processes.ToArray()));
                sb.AppendLine("trigger=" + r.trigger);
                sb.AppendLine("quitMethod=" + r.quitMethod);
                sb.AppendLine("resetSystemProxy=" + (r.resetSystemProxy ? "1" : "0"));
                sb.AppendLine("killChildProcesses=" + (r.killChildProcesses ? "1" : "0"));
                sb.AppendLine("minimizeAsClose=" + (r.minimizeAsClose ? "1" : "0"));
                sb.AppendLine("extra=" + string.Join(",", (r.killExtraProcesses ?? new List<string>()).ToArray()));
                sb.AppendLine("exePath=" + (r.exePath ?? ""));
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        static string Ver()
        {
            try { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(); }
            catch { return "0"; }
        }

        // 读进 outCfg；失败给 outMsg。合法但空规则的文件也接受（等于清空后重新配）
        public static bool Import(string path, out AppConfig outCfg, out string outMsg)
        {
            outCfg = null;
            outMsg = "";
            string[] lines;
            try { lines = File.ReadAllLines(path, Encoding.UTF8); }
            catch (Exception ex) { outMsg = "读不到文件：" + ex.Message; return false; }

            AppConfig cfg = new AppConfig();
            cfg.rules = new List<Rule>();
            Rule cur = null;
            string section = "meta";
            int ruleCount = 0;

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant();
                    if (section == "rule")
                    {
                        cur = new Rule();
                        cfg.rules.Add(cur);
                        ruleCount++;
                    }
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                string v = line.Substring(eq + 1).Trim();
                if (section == "rule" && cur != null)
                {
                    switch (k)
                    {
                        case "name": cur.name = v; break;
                        case "enabled": cur.enabled = Flag(v); break;
                        case "processes": cur.processes = Split(v); break;
                        case "trigger": cur.trigger = v; break;
                        case "quitmethod": cur.quitMethod = v; break;
                        case "resetsystemproxy": cur.resetSystemProxy = Flag(v); break;
                        case "killchildprocesses": cur.killChildProcesses = Flag(v); break;
                        case "minimizeasclose": cur.minimizeAsClose = Flag(v); break;
                        case "extra": cur.killExtraProcesses = Split(v); break;
                        case "exepath": cur.exePath = v; break;
                    }
                }
                else if (section == "appearance")
                {
                    switch (k)
                    {
                        case "theme": cfg.theme = v; break;
                        case "accent": cfg.accent = v; break;
                        case "glassopacity": { int n; if (int.TryParse(v, out n)) cfg.glassOpacity = n; break; }
                        case "wallpaper": cfg.wallpaper = v; break;
                        case "wallpaperkind": cfg.wallpaperKind = v; break;
                        case "wpmode": cfg.wpMode = v; break;
                        case "wpblur": { int n; if (int.TryParse(v, out n)) cfg.wpBlur = n; break; }
                        case "wpscrim": { int n; if (int.TryParse(v, out n)) cfg.wpScrim = n; break; }
                    }
                }
                else if (section == "meta")
                {
                    int n;
                    switch (k)
                    {
                        case "pollms": if (int.TryParse(v, out n)) cfg.pollMs = n; break;
                        case "confirmdelayms": if (int.TryParse(v, out n)) cfg.confirmDelayMs = n; break;
                        case "cooldownseconds": if (int.TryParse(v, out n)) cfg.cooldownSeconds = n; break;
                    }
                }
            }

            if (ruleCount == 0 && cfg.rules.Count == 0 && !HasAny(lines))
            {
                outMsg = "这个文件里没有可识别的配置";
                return false;
            }
            cfg.Normalize();
            outCfg = cfg;
            outMsg = "导入 " + cfg.rules.Count + " 条规则";
            return true;
        }

        static bool HasAny(string[] lines)
        {
            foreach (string l in lines)
            {
                string t = l.Trim();
                if (t.Length == 0 || t.StartsWith("#")) continue;
                if (t.StartsWith("[")) return true;
                if (t.IndexOf('=') > 0) return true;
            }
            return false;
        }

        static bool Flag(string v)
        {
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase)
                || v.Equals("yes", StringComparison.OrdinalIgnoreCase);
        }

        static List<string> Split(string v)
        {
            List<string> outp = new List<string>();
            foreach (string s in v.Split(new char[] { ',', '，', ';', '；' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = s.Trim();
                if (t.Length > 0) outp.Add(t);
            }
            return outp;
        }
    }

    // ==================== 滑块（透明度）：水滴张力 ====================
    public class Slider : Control, IAnim
    {
        float v = 1f, target = 1f;   // 0 - 1
        bool hot, dragging;
        float hv, drag;

        public event EventHandler ValueChanged;

        public Slider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 30;
            Anim.Add(this);
        }

        public float Value
        {
            get { return target; }
            set
            {
                float nv = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(nv - target) < 0.0001f) return;
                target = nv;
                Invalidate();
            }
        }

        public int Percent { get { return (int)Math.Round(target * 100); } }

        public bool Busy { get { return Math.Abs(v - target) > 0.004f || Math.Abs(hv - (hot ? 1f : 0f)) > 0.02f || drag > 0.02f; } }

        protected override void Dispose(bool d) { Anim.Remove(this); base.Dispose(d); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; if (!dragging) drag = 0f; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            dragging = true;
            drag = 1f;
            Capture = true;              // 拖出控件范围也要继续跟手
            v = target;                  // 一按下去就不做缓动，直接贴着指针
            Seek(e.X);
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) Seek(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            Seek(e.X);
            base.OnMouseUp(e);
        }

        void Seek(int x)
        {
            int pad = 11;
            float w = Math.Max(1, Width - pad * 2);
            float p = (x - pad) / w;
            p = Math.Max(0f, Math.Min(1f, p));
            if (Math.Abs(p - target) < 0.0005f) return;
            target = p;
            Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 拖动时不做缓动（跟手），松手后的键盘/程序改值才走一点点过渡
            if (dragging) v = target;
            else v = U.Approach(v, target, 0.28f);
            hv = U.Approach(hv, hot ? 1f : 0f, 0.2f);
            if (!dragging) drag = Math.Max(0f, drag - 0.12f);
            Graphics g = e.Graphics;
            if (Appearance.Pixel)
            {
                // 像素风滑块：方轨道 + 1/16 步进 + 方块滑块
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                U.BackFromParent(g, this, T.PxCard);
                int pad2 = 11, h2 = Height;
                Rectangle track2 = new Rectangle(pad2, h2 / 2 - 5, Math.Max(4, Width - pad2 * 2), 10);
                float vq = (float)Math.Round(v * 16f) / 16f;
                using (SolidBrush tb = new SolidBrush(T.PxWell))
                    g.FillRectangle(tb, track2);
                using (Pen tp = new Pen(T.PxEdge, 1f))
                    g.DrawRectangle(tp, track2);
                int fw2 = (int)(track2.Width * vq);
                if (fw2 > 2)
                    using (SolidBrush fb = new SolidBrush(T.Accent))
                        g.FillRectangle(fb, new Rectangle(track2.X + 1, track2.Y + 1, fw2 - 1, track2.Height - 2));
                int ksz = 18;
                int kx2 = track2.X + (int)Math.Round(track2.Width * vq) - ksz / 2;
                if (kx2 < track2.X - 2) kx2 = track2.X - 2;
                if (kx2 > track2.Right - ksz + 2) kx2 = track2.Right - ksz + 2;
                Rectangle kr2 = new Rectangle(kx2, h2 / 2 - ksz / 2, ksz, ksz);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(70, T.PxEdge)))
                    g.FillRectangle(sb, new Rectangle(kr2.X + 2, kr2.Y + 2, ksz, ksz));
                using (SolidBrush kb = new SolidBrush(T.PxCard))
                    g.FillRectangle(kb, kr2);
                using (Pen kp = new Pen(dragging || hot ? T.Accent : T.PxEdge, 2f))
                    g.DrawRectangle(kp, kr2);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            U.BackFromParent(g, this, T.Card);

            int pad = 11, h = Height;
            Rectangle track = new Rectangle(pad, h / 2 - 5, Math.Max(4, Width - pad * 2), 10);
            U.Fill(g, track, 5, Color.FromArgb(226, 232, 242));
            int fw = (int)((track.Width) * v);
            if (fw > 3)
            {
                Rectangle fill = new Rectangle(track.X, track.Y, fw, track.Height);
                using (GraphicsPath fp = U.Round(fill, 5))
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(fill.X, fill.Y, Math.Max(1, fill.Width), Math.Max(1, fill.Height)),
                    U.Mix(T.Accent, Color.White, 0.18f), T.AccentDeep, LinearGradientMode.Vertical))
                    g.FillPath(lb, fp);
            }

            // 滑块就是个圆：不再随拖动横向拉伸成椭圆（之前一拖就瘦一圈，看着像坏了）
            // 固定大小的圆：拖动/悬停都不再放大（放大就会盖断轨道线，也显得比轨道粗一圈）
            float kd = 20f;
            float kw = kd, kh = kd;
            float kx = track.X + track.Width * v;
            RectangleF kr = new RectangleF(kx - kw / 2f, h / 2f - kh / 2f, kw, kh);
            using (GraphicsPath sp = new GraphicsPath())
            {
                sp.AddEllipse(kr.X + 0.5f, kr.Y + 1.6f, kr.Width, kr.Height);
                using (PathGradientBrush sh = new PathGradientBrush(sp))
                {
                    sh.CenterColor = Color.FromArgb(52, 30, 52, 88);
                    sh.SurroundColors = new Color[] { Color.FromArgb(0, 30, 52, 88) };
                    g.FillPath(sh, sp);
                }
            }
            using (GraphicsPath kp = new GraphicsPath())
            {
                kp.AddEllipse(kr);
                // 先铺不透明白底：径向渐变的外圈是半透的，会透出轨道那条线，看着就像"圈里断了一截"
                using (SolidBrush solid = new SolidBrush(Color.White))
                    g.FillPath(solid, kp);
                using (PathGradientBrush kb = new PathGradientBrush(kp))
                {
                    kb.CenterColor = Color.FromArgb(0, 255, 255, 255);
                    kb.SurroundColors = new Color[] { Color.FromArgb(40, 186, 208, 236) };
                    kb.FocusScales = new PointF(0.30f, 0.26f);
                    g.FillPath(kb, kp);
                }
                using (Pen ring = new Pen(Color.FromArgb(dragging ? 220 : 150, T.Accent), 1.4f))
                    g.DrawEllipse(ring, kr.X, kr.Y, kr.Width, kr.Height);
            }
        }
    }

    // ==================== 主题色圆点 ====================
    public class Swatch : Control
    {
        public string Key = "blue";
        public Color Tint = Color.FromArgb(10, 132, 255);
        bool on, hot;

        public Swatch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(34, 34);
        }

        public bool On { get { return on; } set { if (on == value) return; on = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            U.BackFromParent(g, this, T.Card);
            if (Appearance.Pixel)
            {
                // 像素风色卡：方块 + 深边 + 选中时外一层无间隙的方框，不用圆环
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int d2 = Math.Min(Width, Height) - 8;
                Rectangle q = new Rectangle((Width - d2) / 2, (Height - d2) / 2, d2, d2);
                using (SolidBrush b = new SolidBrush(Tint))
                    g.FillRectangle(b, q);
                using (Pen edge = new Pen(T.PxEdge, 1f))
                    g.DrawRectangle(edge, q);
                if (on)
                    using (Pen ring = new Pen(T.PxEdge, 2f))
                        g.DrawRectangle(ring, q.X - 3, q.Y - 3, q.Width + 6, q.Height + 6);
                else if (hot)
                    using (Pen ring = new Pen(T.PxEdgeSoft, 1f))
                        g.DrawRectangle(ring, q.X - 3, q.Y - 3, q.Width + 6, q.Height + 6);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            U.BackFromParent(g, this, T.Card);
            int d = Math.Min(Width, Height) - 8;
            Rectangle r = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);
            if (on) U.Caustic(g, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), d / 2, Tint, 3);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    U.Mix(Tint, Color.White, 0.34f), Tint, LinearGradientMode.Vertical))
                    g.FillPath(lb, p);
                using (Pen edge = new Pen(Color.FromArgb(150, 255, 255, 255), 1f))
                    g.DrawPath(edge, p);
            }
            if (on)
            {
                using (Pen ring = new Pen(Color.FromArgb(hot ? 255 : 220, T.Ink), 1.6f))
                    g.DrawEllipse(ring, r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6);
            }
            else if (hot)
            {
                using (Pen ring = new Pen(Color.FromArgb(90, T.Ink), 1.2f))
                    g.DrawEllipse(ring, r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6);
            }
        }
    }

    // ==================== 主题分段按钮 ====================
    // 关键点：不管当前主题是哪一个，每颗按钮都按「自己代表的那套风格」来画 ——
    // 雾玻璃永远是玻璃、平面永远是干净的纸、像素风永远是硬边点阵，选中只加一圈标记。
    public class ThemeSeg : Control
    {
        public string Style = "glass";   // glass / flat / pixel
        public string Caption = "";
        bool on, hot;

        public ThemeSeg()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(128, 36);
        }

        public bool On { get { return on; } set { if (on == value) return; on = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            U.BackFromParent(g, this, T.Card);
            if (Style == "pixel") PaintPixel(g);
            else if (Style == "flat") PaintFlat(g);
            else PaintGlass(g);
        }

        Font LabelFont { get { return T.F(9.6f, on); } }

        // —— 雾玻璃：圆角、半透白渐变、镜面棱、很淡的同色散光 ——
        void PaintGlass(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            int rad = 12;
            if (on)
                for (int i = 4; i >= 1; i--)
                    using (GraphicsPath gp = U.Round(new Rectangle(r.X - i, r.Y - i + 1, r.Width + i * 2, r.Height + i * 2), rad + i))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 44, 132, 255)))
                        g.FillPath(b, gp);
            using (GraphicsPath p = U.Round(r, rad))
            {
                Color c0 = hot ? Color.FromArgb(255, 255, 255) : Color.FromArgb(252, 253, 255);
                Color c1 = hot ? Color.FromArgb(226, 240, 255) : Color.FromArgb(232, 241, 253);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)), c0, c1, LinearGradientMode.Vertical))
                    g.FillPath(lb, p);

                // 镜面棱：左上偏白，右下几乎消失
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    Color.FromArgb(235, 255, 255, 255), Color.FromArgb(20, 120, 160, 210), LinearGradientMode.ForwardDiagonal))
                using (Pen pen = new Pen(lg, 1.3f))
                    g.DrawPath(pen, p);

                using (Pen bord = new Pen(Color.FromArgb(on ? 170 : 90, 96, 150, 214), 1f))
                    g.DrawPath(bord, p);
            }
            // 选中：外面一圈主题色细环 + 文字加粗
            if (on)
                using (GraphicsPath ring = U.Round(new Rectangle(0, 0, Width - 1, Height - 1), rad + 2))
                using (Pen rp = new Pen(Color.FromArgb(200, T.Accent), 2f))
                    g.DrawPath(rp, ring);
            U.TextCenter(g, Caption, LabelFont, on ? Color.FromArgb(8, 66, 140) : Color.FromArgb(46, 68, 96),
                new Rectangle(r.X, r.Y, r.Width, r.Height));
        }

        // —— 平面：一块干净的纸，无渐变无阴影，只有 1px 冷边 ——
        void PaintFlat(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Rectangle r = new Rectangle(2, 2, Width - 5, Height - 6);
            using (SolidBrush b = new SolidBrush(hot ? Color.FromArgb(252, 253, 255) : Color.FromArgb(247, 250, 255)))
                g.FillRectangle(b, r);
            using (Pen p = new Pen(on ? Color.FromArgb(150, 10, 132, 255) : Color.FromArgb(214, 225, 239), on ? 2f : 1f))
                g.DrawRectangle(p, r);
            if (on)
                using (SolidBrush t = new SolidBrush(T.Accent))
                    g.FillRectangle(t, new Rectangle(r.X + 1, r.Y + 1, 3, r.Height - 1));
            U.TextCenter(g, Caption, LabelFont, on ? Color.FromArgb(12, 66, 132) : Color.FromArgb(64, 78, 96),
                new Rectangle(r.X + 6, r.Y, r.Width - 8, r.Height));
        }

        // —— 像素风：直角、纸面、点阵、3px 硬偏移影 ——
        void PaintPixel(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Rectangle r = new Rectangle(1, 1, Width - 5, Height - 6);
            Color face = hot ? U.Mix(T.PxCard, T.Accent, 0.16f) : T.PxCard;
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(60, T.PxEdge)))
                g.FillRectangle(sh, new Rectangle(r.X + 3, r.Y + 3, r.Width, r.Height));
            using (SolidBrush fb = new SolidBrush(face))
                g.FillRectangle(fb, r);
            using (SolidBrush d = new SolidBrush(Color.FromArgb(20, T.PxEdge)))
                U.PixelDither(g, new Rectangle(r.X + 2, r.Y + 2, Math.Max(0, r.Width - 3), Math.Max(0, r.Height - 3)), d, 6);
            using (SolidBrush band = new SolidBrush(U.Mix(face, T.PxEdge, 0.22f)))
                g.FillRectangle(band, new Rectangle(r.X + 1, r.Bottom - 3, Math.Max(1, r.Width - 2), 2));
            using (Pen edge = new Pen(T.PxEdge, 1f))
                g.DrawRectangle(edge, r);
            using (Pen hi = new Pen(Color.FromArgb(220, T.PxHighlight), 1f))
            {
                g.DrawLine(hi, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
                g.DrawLine(hi, r.X + 1, r.Y + 1, r.X + 1, r.Bottom - 2);
            }
            if (on)
            {
                using (Pen ring = new Pen(T.Accent, 2f))
                    g.DrawRectangle(ring, r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4);
                // 左侧一个 4px 的方块当"光标"，8-bit 菜单里就是这么指当前项
                using (SolidBrush cur = new SolidBrush(T.Accent))
                    g.FillRectangle(cur, new Rectangle(r.X + 5, r.Y + r.Height / 2 - 2, 4, 4));
            }
            Rectangle tr = new Rectangle(r.X + (on ? 12 : 6), r.Y, r.Width - (on ? 16 : 10), r.Height);
            U.TextCenter(g, Caption, T.F(9.6f, true), Color.FromArgb(26, 28, 44), tr);
        }
    }

    // ==================== 设置窗口 ====================
    public class SettingsForm : GlowForm
    {
        readonly MainForm main;
        readonly AppConfig cfg;
        readonly Action onSave, onAppearance;

        Card cPage;
        ThemeSeg bGlass, bFlat, bPixel;
        FlatBtn bExtract, bPickImg, bPickVid, bClearBg;
        FlatBtn bModeFill, bModeFit, bModeTile, bModeCenter, bModeStretch;
        FlatBtn bExport, bImport, bOpenDir, bLog, bReset, bClearRules, bClose;
        FlatBtn bCheckUpd, bOpenExe;
        LinkText lnAuthor;            // 关于页「作者 -anion-」：点开 GitHub 主页
        LinkText lnRepo;              // 关于页「更新状态」后面的仓库地址：点开仓库
        Toggle tgStart;
        bool lockStart;               // 自启写失败回弹开关时拦住 CheckedChanged 再触发一次
        Slider slAlpha, slBlur, slScrim;
        Swatch[] sw;
        ToastPill toast;
        System.Windows.Forms.Timer apTick;   // 滑块拖动时的外观重绘节拍：合并成 ~11fps，避免每个像素都重算一遍壁纸模糊

        int page;                     // 0 主题 1 界面 2 背景 3 配置 4 启动 5 维护
        int hotNav = -1;
        DateTime clearArmAt = DateTime.MinValue;   // 旧版"连点两次"的计时，气泡确认接手后已不再使用
        string bgName = "";

        static readonly string[] NavText = new string[] { "主题", "配置", "启动", "维护", "关于" };
        static readonly string[] NavHint = new string[] {
            "主题 · 主题色 · 界面 · 背景", "导出与导入", "启动与自启", "日志与重置", "版本信息与更新" };

        public SettingsForm(MainForm ownerForm, AppConfig config, Action save, Action appearance)
        {
            main = ownerForm;
            cfg = config;
            onSave = save;
            onAppearance = appearance;
            Text = "CloseGuard 设置";
            ClientSize = new Size(900, 680);
            MinimumSize = new Size(840, 620);
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = false;
            try { Icon = ownerForm.Icon; } catch { }

            cPage = new Card();
            cPage.Backing = T.Card;
            cPage.Radius = T.ROuter;
            cPage.CausticTint = T.CausticBlue;
            cPage.Content = delegate(Graphics g, Card c) { PaintPage(g, c); };
            Controls.Add(cPage);

            // ---- 主题 ----
            bGlass = ThemeBtn("glass", "雾玻璃");
            bFlat = ThemeBtn("flat", "平面");
            bPixel = ThemeBtn("pixel", "像素风");
            bGlass.Click += delegate { SetTheme("glass"); };
            bFlat.Click += delegate { SetTheme("flat"); };
            bPixel.Click += delegate { SetTheme("pixel"); };

            sw = new Swatch[5];
            string[] keys = new string[] { "blue", "emerald", "violet", "amber", "rose" };
            Color[] cols = new Color[] {
                Color.FromArgb(10,132,255), Color.FromArgb(12,168,122), Color.FromArgb(122,96,240),
                Color.FromArgb(228,146,40), Color.FromArgb(232,88,132) };
            for (int i = 0; i < sw.Length; i++)
            {
                sw[i] = new Swatch();
                sw[i].Key = keys[i];
                sw[i].Tint = cols[i];
                sw[i].On = keys[i] == cfg.accent;
                string k = keys[i];
                sw[i].Click += delegate { SetAccent(k); };
                Controls.Add(sw[i]);
            }
            bExtract = Btn("从背景提取", 132, false);
            bExtract.Click += delegate
            {
                string k = Appearance.ExtractAccent();
                if (k.Length == 0) { Tip("背景里没找到能用的颜色"); return; }
                SetAccent(k);
                Tip("已按背景取色：" + k);
            };

            // ---- 界面 ----
            slAlpha = new Slider();
            slAlpha.Value = (cfg.glassOpacity - 30) / 70f;
            slAlpha.ValueChanged += delegate
            {
                cfg.glassOpacity = 30 + (int)Math.Round(slAlpha.Percent * 0.7);
                PreviewAppearance();
                if (cPage != null) cPage.Invalidate();
            };
            slAlpha.MouseUp += delegate { Commit(false); };
            Controls.Add(slAlpha);

            // ---- 背景 ----
            bPickImg = Btn("选择图片", 104, false);
            bPickVid = Btn("选择视频", 104, false);
            bClearBg = Btn("清除", 68, false);
            bPickImg.Click += delegate { PickWallpaper(false); };
            bPickVid.Click += delegate { PickWallpaper(true); };
            bClearBg.Click += delegate
            {
                cfg.wallpaper = "";
                cfg.wallpaperKind = "";
                UpdateBgName();
                Commit(true);
                Tip("背景已清空");
            };
            bModeFill = Seg("填充");
            bModeFit = Seg("适应");
            bModeTile = Seg("平铺");
            bModeCenter = Seg("居中");
            bModeStretch = Seg("拉伸");
            bModeFill.Click += delegate { SetMode("fill"); };
            bModeFit.Click += delegate { SetMode("fit"); };
            bModeTile.Click += delegate { SetMode("tile"); };
            bModeCenter.Click += delegate { SetMode("center"); };
            bModeStretch.Click += delegate { SetMode("stretch"); };

            slBlur = new Slider();
            slBlur.Value = cfg.wpBlur / 48f;
            slBlur.ValueChanged += delegate
            {
                cfg.wpBlur = Math.Max(0, Math.Min(48, (int)Math.Round(slBlur.Percent * 0.48)));
                PreviewAppearance();
                if (cPage != null) cPage.Invalidate();
            };
            slBlur.MouseUp += delegate { Commit(false); };
            Controls.Add(slBlur);

            slScrim = new Slider();
            slScrim.Value = cfg.wpScrim / 100f;
            slScrim.ValueChanged += delegate
            {
                cfg.wpScrim = Math.Max(0, Math.Min(100, slScrim.Percent));
                PreviewAppearance();
                if (cPage != null) cPage.Invalidate();
            };
            slScrim.MouseUp += delegate { Commit(false); };
            Controls.Add(slScrim);

            // ---- 配置 ----
            bExport = Btn("保存并导出配置", 200, true);
            bImport = Btn("导入配置", 150, false);
            bOpenDir = Btn("打开配置文件夹", 160, false);
            bExport.Click += delegate { DoExport(); };
            bImport.Click += delegate { DoImport(); };
            bOpenDir.Click += delegate { OpenFolder(AppPaths.Dir); };

            // ---- 启动 ----
            tgStart = new Toggle();
            tgStart.Checked = main != null && main.AutostartOn();
            tgStart.CheckedChanged += delegate
            {
                if (main == null || lockStart) return;
                bool want = tgStart.Checked;
                if (main.Autostart(want))
                    Tip(want ? "开机自启已开启，登录后静默进托盘" : "开机自启已关闭");
                else
                {
                    lockStart = true;          // 没写进注册表就别让开关骗人，弹回去
                    tgStart.Checked = !want;
                    lockStart = false;
                    Tip("开机自启没写进去，详见日志");
                }
            };
            Controls.Add(tgStart);

            // ---- 维护 ----
            bLog = Btn("打开日志", 118, false);
            bReset = Btn("恢复出厂设置", 132, false);
            bClearRules = Btn("清空所有规则", 132, false);
            bLog.Click += delegate
            {
                try
                {
                    if (!File.Exists(AppPaths.LogFile)) File.WriteAllText(AppPaths.LogFile, "", Encoding.UTF8);
                    OpenFolder(AppPaths.LogFile);
                }
                catch { }
            };
            bReset.Click += delegate
            {
                // 出厂态＝第一次运行的样子：规则清空、外观回雾玻璃、时间参数回默认、开机自启关掉
                Pop.Confirm(bReset, "恢复出厂设置？",
                    "规则会全部清空，主题回到雾玻璃、主题色回蓝、背景清空，监听与冷却参数也回默认，开机自启关掉。这一步没法撤销。",
                    "确认恢复", true, delegate
                    {
                        AppConfig def = new AppConfig();
                        cfg.rules.Clear();
                        cfg.pollMs = def.pollMs;
                        cfg.confirmDelayMs = def.confirmDelayMs;
                        cfg.cooldownSeconds = def.cooldownSeconds;
                        cfg.theme = def.theme;
                        cfg.accent = def.accent;
                        cfg.glassOpacity = def.glassOpacity;
                        cfg.wallpaper = def.wallpaper;
                        cfg.wallpaperKind = def.wallpaperKind;
                        cfg.wpMode = def.wpMode;
                        cfg.wpBlur = def.wpBlur;
                        cfg.wpScrim = def.wpScrim;
                        if (main != null) main.Autostart(false);
                        if (tgStart != null) tgStart.Checked = false;
                        UpdateBgName();
                        slAlpha.Value = (cfg.glassOpacity - 30) / 70f;
                        slBlur.Value = cfg.wpBlur / 48f;
                        slScrim.Value = cfg.wpScrim / 100f;
                        SyncSeg();
                        SyncMode();
                        SyncSwatch();
                        Commit(true);
                        Tip("已恢复出厂设置");
                    });
            };
            bClearRules.Click += delegate
            {
                // 气泡确认（Popconfirm）：就在按钮旁边问一句，不再让用户"点第二遍"当确认
                Pop.Confirm(bClearRules, "清空所有规则？", "9 条规则会一起消失，守卫名单就空了。这一步没法撤销。",
                    "清空全部", true, delegate
                    {
                        cfg.rules.Clear();
                        Commit(true);
                        Tip("规则已清空");
                    });
            };

            // ---- 关于 ----
            bCheckUpd = Btn("检查更新", 118, false);
            bOpenExe = Btn("打开程序位置", 132, false);
            bCheckUpd.Click += delegate { CheckUpdate(); };
            Pop.AttachTip(bCheckUpd, "连 GitHub 查最新发布，跟当前版本比一比");

            // 作者名做成真的链接：悬停出下划线，点开 anion233 的 GitHub 主页
            lnAuthor = new LinkText();
            lnAuthor.Text = "作者 -anion-";
            lnAuthor.Url = AuthorUrl;
            Controls.Add(lnAuthor);

            // 更新状态后面的仓库地址同样可点：直接打开仓库首页
            lnRepo = new LinkText();
            lnRepo.Text = "GitHub · anion233/CloseGuard";
            lnRepo.Url = RepoUrl;
            T.Bind(lnRepo, 9f, false);
            Controls.Add(lnRepo);
            bOpenExe.Click += delegate { OpenFolder(Path.GetDirectoryName(Application.ExecutablePath)); };

            bClose = Btn("完成", 84, true);
            bClose.Click += delegate { Close(); };

            toast = new ToastPill();
            toast.Visible = false;
            Controls.Add(toast);

            UpdateBgName();
            SyncSeg();
            SyncMode();
            SyncSwatch();
            ShowPage(0, false);
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                {
                    int n;
                    if (int.TryParse(a.Substring(7), out n)) ShowPage(n, false);
                }
            }

            Load += delegate { LayoutSettings(); };
            Resize += delegate { LayoutSettings(); };
            FormClosed += delegate { VideoBackground.Stop(); };

            // 排障：--demo=setpop 直接把「清空所有规则」的气泡摊出来给截图用
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (string.Equals(a, "--demo=setpop", StringComparison.OrdinalIgnoreCase))
                {
                    Shown += delegate
                    {
                        System.Windows.Forms.Timer dt = new System.Windows.Forms.Timer();
                        dt.Interval = 900;
                        dt.Tick += delegate
                        {
                            dt.Stop();
                            dt.Dispose();
                            Pop.Confirm(bClearRules, "清空所有规则？",
                                "9 条规则会一起消失，守卫名单就空了。这一步没法撤销。", "清空全部", true, null);
                        };
                        dt.Start();
                    };
                }
            }
        }

        Card MakeSeg() { return null; }   // 兼容占位（无实际用途）

        FlatBtn Btn(string text, int w, bool primary)
        {
            FlatBtn b = new FlatBtn();
            b.Text = text;
            b.Primary = primary;
            b.Width = w;
            b.Height = 34;
            b.Radius = 11;
            b.Backing = T.Card;
            Controls.Add(b);
            return b;
        }

        FlatBtn Seg(string text) { return Btn(text, 140, false); }

        // 主题分段按钮：自己画自己的风格，不走 FlatBtn
        ThemeSeg ThemeBtn(string style, string caption)
        {
            ThemeSeg b = new ThemeSeg();
            b.Style = style;
            b.Caption = caption;
            b.Size = new Size(128, 36);
            Controls.Add(b);
            return b;
        }

        // ---------------- 页面切换 ----------------
        void ShowPage(int index, bool animate)
        {
            if (index < 0 || index >= NavText.Length) return;
            page = index;
            LayoutSettings();
            if (animate && cPage != null) { cPage.DropBack(); }
            Invalidate(true);
        }

        // ---------------- 外观改动 ----------------
        void SetTheme(string mode)
        {
            if (cfg.theme == mode) return;
            cfg.theme = mode;
            SyncSeg();
            Commit(true);
            // 三套主题各自的提示：像素风以前会错报成雾玻璃
            string say = mode == "flat" ? "已切到平面主题"
                       : mode == "pixel" ? "已切到像素风主题"
                       : "已切到雾玻璃主题";
            Tip(say);
        }

        void SetAccent(string key)
        {
            if (cfg.accent == key) return;
            cfg.accent = key;
            SyncSwatch();
            Commit(true);
            Tip("主题色已更新");
        }

        void SetMode(string mode)
        {
            if (cfg.wpMode == mode) return;
            cfg.wpMode = mode;
            SyncMode();
            Commit(true);
            Tip("背景布局：" + ModeName(mode));
        }

        static string ModeName(string m)
        {
            if (m == "fit") return "适应";
            if (m == "tile") return "平铺";
            if (m == "center") return "居中";
            return "填充";
        }

        void SyncSeg()
        {
            bool flat = cfg.theme == "flat", px = cfg.theme == "pixel";
            bGlass.On = !flat && !px;
            bFlat.On = flat;
            bPixel.On = px;
        }

        void SyncMode()
        {
            FlatBtn[] all = new FlatBtn[] { bModeFill, bModeFit, bModeTile, bModeCenter, bModeStretch };
            string[] keys = new string[] { "fill", "fit", "tile", "center", "stretch" };
            Color t0 = Appearance.Flat ? U.Mix(Color.White, T.Accent, 0.10f) : Color.FromArgb(246, 249, 253);
            for (int i = 0; i < all.Length; i++)
            {
                bool on = cfg.wpMode == keys[i];
                all[i].Primary = on;
                all[i].Tint = on ? Color.Empty : t0;
                all[i].Invalidate();
            }
        }

        void SyncSwatch()
        {
            foreach (Swatch s in sw) s.On = s.Key == cfg.accent;
        }

        void PickWallpaper(bool video)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = video ? "选一个视频当背景" : "选一张图片当背景";
                d.Filter = video
                    ? "视频|*.mp4;*.mkv;*.avi;*.mov;*.wmv;*.m4v|所有文件|*.*"
                    : "图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|所有文件|*.*";
                d.CheckFileExists = true;
                d.InitialDirectory = StartDir(video);
                // 这里必须用老式 GetOpenFileName：新式 IFileDialog 在本程序（自绘/分层窗体 + WPF 抓帧线程）里
                // 会死等激活，点了按钮窗口根本不出现、整个进程"未响应"
                d.AutoUpgradeEnabled = false;
                DialogResult r = d.ShowDialog(this);
                if (r != DialogResult.OK) return;
                cfg.wallpaper = d.FileName;
                cfg.wallpaperKind = video ? "video" : "image";
                UpdateBgName();
                Commit(true);
                Logger.Write("背景已设置：" + d.FileName);
                Tip(video ? "视频背景已设置（约 10 帧 / 秒）" : "图片背景已设置");
            }
        }

        // 对话框一开始停在哪：选视频直接落到系统壁纸目录（动态壁纸/视频素材都爱放这儿），
        // 目录不存在就退回"我的视频"，再不行交给系统默认（上次用过的位置或首页）
        string StartDir(bool video)
        {
            try
            {
                if (!string.IsNullOrEmpty(cfg.wallpaper))
                {
                    string dir = Path.GetDirectoryName(cfg.wallpaper);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) return dir;
                }
                if (video)
                {
                    // 选视频默认落到 Wallpaper Engine（Steam 小黄车）的壁纸库：
                    // 先创意工坊下载目录（里面全是可以直接当背景的壁纸），再作者工程目录
                    string we = WallpaperEngineDir();
                    if (we != null) return we;
                    string vid = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
                    if (!string.IsNullOrEmpty(vid) && Directory.Exists(vid)) return vid;
                }
            }
            catch { }
            return "";
        }

        // 本机找 Wallpaper Engine 的壁纸目录：注册表里的 Steam 路径最准，
        // 找不到再按常见盘符/目录名扫一遍，最后才认 myprojects
        static string WallpaperEngineDir()
        {
            List<string> roots = new List<string>();
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (v != null) roots.Add(Convert.ToString(v));
                v = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null);
                if (v != null) roots.Add(Convert.ToString(v));
            }
            catch { }
            foreach (char d in "CDEFGH")
            {
                roots.Add(d + @":\Steam");
                roots.Add(d + @":\SteamLibrary");
                roots.Add(d + @":\Program Files (x86)\Steam");
            }
            string[] subs = new string[]
            {
                @"steamapps\workshop\content\431960",           // 创意工坊里下载的动态壁纸
                @"steamapps\common\wallpaper_engine\projects",  // 工程目录（myprojects 的上一级）
            };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                foreach (string sub in subs)
                {
                    try
                    {
                        string p = Path.GetFullPath(Path.Combine(root, sub));   // 注册表里是 d:/steam 这种混斜杠，先规范化，老式对话框才认
                        if (Directory.Exists(p)) return p;
                    }
                    catch { }
                }
            }
            return null;
        }

        void UpdateBgName()
        {
            bgName = string.IsNullOrEmpty(cfg.wallpaper) ? "" : Path.GetFileName(cfg.wallpaper);
        }

        void PreviewAppearance()
        {
            if (onAppearance == null) return;
            if (apTick == null)
            {
                apTick = new System.Windows.Forms.Timer();
                apTick.Interval = 90;
                apTick.Tick += delegate
                {
                    apTick.Stop();
                    if (!IsDisposed && onAppearance != null) onAppearance();
                };
            }
            apTick.Stop();
            apTick.Start();
        }

        void FlushAppearance()
        {
            if (apTick != null) apTick.Stop();
        }

        void Commit(bool save)
        {
            FlushAppearance();
            if (save && onSave != null) onSave();
            else if (onAppearance != null) onAppearance();
            T.Reskin(this);   // 切到像素风时整套文字换成点阵宋体，切回来再换回雅黑
            if (cPage != null) cPage.DropBack();
            DropGlow();
            // 主题页会按"用不用得上"收放透明度与背景细节，改完外观就地重排一次
            if (page == 0 && IsHandleCreated) LayoutSettings();
            Invalidate(true);
        }

        void Tip(string s) { if (toast != null) toast.ShowToast(s); }

        static void OpenFolder(string target)
        {
            try
            {
                if (Directory.Exists(target)) Process.Start("explorer.exe", "\"" + target + "\"");
                else if (File.Exists(target)) Process.Start("notepad.exe", "\"" + target + "\"");
            }
            catch { }
        }

        // ---------------- 导出 / 导入 ----------------
        void DoExport()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "导出配置";
                d.Filter = "CloseGuard 配置|*.txt|所有文件|*.*";
                d.FileName = "CloseGuard配置-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt";
                d.AutoUpgradeEnabled = false;   // 同选图片：新式对话框在本程序里会卡死
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ConfigIO.Export(cfg, d.FileName);
                    Logger.Write("已导出配置：" + d.FileName);
                    Tip("配置已导出");
                }
                catch (Exception ex) { Tip("导出失败：" + ex.Message); }
            }
        }

        void DoImport()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "导入配置（.txt）";
                d.Filter = "CloseGuard 配置|*.txt|所有文件|*.*";
                d.AutoUpgradeEnabled = false;   // 同上
                if (d.ShowDialog(this) != DialogResult.OK) return;
                AppConfig loaded;
                string msg;
                if (!ConfigIO.Import(d.FileName, out loaded, out msg)) { Tip(msg); return; }

                // 导入是整份覆盖：气泡就地确认，说清"当前会被替掉几条"，不用另开一个框
                Pop.Confirm(bImport, "覆盖当前配置？",
                    "当前 " + cfg.rules.Count + " 条规则会被文件里的 " + loaded.rules.Count + " 条替掉，外观也会一起改。",
                    "覆盖并导入", true, delegate
                    {
                        ApplyImport(loaded, msg, d.FileName);
                    });
            }
        }

        void ApplyImport(AppConfig loaded, string msg, string file)
        {
                cfg.rules.Clear();
                foreach (Rule r in loaded.rules) cfg.rules.Add(r);
                cfg.pollMs = loaded.pollMs;
                cfg.confirmDelayMs = loaded.confirmDelayMs;
                cfg.cooldownSeconds = loaded.cooldownSeconds;
                cfg.theme = loaded.theme;
                cfg.accent = loaded.accent;
                cfg.glassOpacity = loaded.glassOpacity;
                cfg.wallpaper = loaded.wallpaper;
                cfg.wallpaperKind = loaded.wallpaperKind;
                cfg.wpMode = loaded.wpMode;
                cfg.wpBlur = loaded.wpBlur;
                cfg.wpScrim = loaded.wpScrim;
                UpdateBgName();
                slAlpha.Value = (cfg.glassOpacity - 30) / 70f;
                slBlur.Value = cfg.wpBlur / 48f;
                slScrim.Value = cfg.wpScrim / 100f;
                SyncSeg();
                SyncMode();
                SyncSwatch();
                Commit(true);
                Logger.Write("已导入配置：" + file + "（" + cfg.rules.Count + " 条规则）");
                Tip(msg);
        }

        // ---------------- 布局 ----------------
        Rectangle RailRect()
        {
            return new Rectangle(14, 96, 168, ClientSize.Height - 96 - 14);
        }

        Rectangle NavRect(int i)
        {
            Rectangle r = RailRect();
            return new Rectangle(r.X + 8, r.Y + 10 + i * 46, r.Width - 16, 40);
        }

        int CardHeight(int H)
        {
            int want;
            switch (page)
            {
                // 主题页把界面（透明度）和背景（布局/模糊/纱浓度）并进来了，高度跟着"当前用不用得上"走
                case 0:
                    want = HasBg ? 350 : (cfg.theme == "glass" ? 300 : 246);
                    break;
                case 1: want = 230; break;
                case 2: want = 160; break;
                case 3: want = 230; break;
                case 4: want = 300; break;
                default: want = 230; break;
            }
            return Math.Min(want, H - 176 - 14);
        }

        // 有没有设背景：布局/模糊/纱浓度只有设了背景才需要露出来
        bool HasBg { get { return cfg.wallpaper != null && cfg.wallpaper.Trim().Length > 0; } }

        void Show(params Control[] cs)
        {
            foreach (Control c in cs) if (c != null) c.Visible = true;
        }

        void LayoutSettings()
        {
            if (cPage == null) return;
            int W = ClientSize.Width, H = ClientSize.Height;
            bClose.SetBounds(W - 14 - 84, 26, 84, 34);

            Rectangle card = new Rectangle(196, 176, W - 196 - 14, CardHeight(H));
            cPage.SetBounds(card.X, card.Y, card.Width, card.Height);
            // 像素风：卡顶一条本页颜色的彩条，换页即换色
            Color want = Appearance.Pixel ? T.PxC(page) : Color.Empty;
            if (cPage.Stripe != want) { cPage.Stripe = want; cPage.DropBack(); }

            // 先把所有页面控件藏起来，再按当前页打开
            Control[] all = new Control[] {
                bGlass, bFlat, bPixel, bExtract, bPickImg, bPickVid, bClearBg, bModeFill, bModeFit, bModeTile, bModeCenter, bModeStretch,
                slAlpha, slBlur, slScrim, bExport, bImport, bOpenDir, bLog, bReset, bClearRules, bCheckUpd, bOpenExe, tgStart,
                lnAuthor, lnRepo };
            foreach (Control c in all) if (c != null) c.Visible = false;
            foreach (Swatch s in sw) s.Visible = false;

            int cx = card.Left + 26;
            int cw = card.Width - 52;

            if (page == 0)
            {
                // 主题页：左列＝主题 + 主题色 + 界面（透明度），右列＝背景。
                // 透明度只有雾玻璃才用得上；布局/模糊/纱浓度只有设了背景才出现，其余直接不露头。
                int lw = 286;
                int rx = cx + lw + 22;
                int rw = card.Width - 26 - 22 - lw - 26;
                if (rw < 240) { lw = card.Width - 26 - 22 - 240 - 26; rx = cx + lw + 22; rw = card.Width - 26 - 22 - lw - 26; }

                Show(bGlass, bFlat, bPixel, bPickImg, bPickVid, bClearBg);
                int tw = Math.Max(78, (lw - 20) / 3);
                bGlass.SetBounds(cx, card.Top + 44, tw, 34);
                bFlat.SetBounds(cx + tw + 10, card.Top + 44, tw, 34);
                bPixel.SetBounds(cx + (tw + 10) * 2, card.Top + 44, tw, 34);
                for (int i = 0; i < sw.Length; i++)
                {
                    sw[i].Visible = true;
                    sw[i].SetBounds(cx + i * 42, card.Top + 118, 34, 34);
                }
                // 没有背景就没有色可取，这颗按钮直接不出现（只留一句说明）
                if (HasBg)
                {
                    Show(bExtract);
                    bExtract.SetBounds(cx, card.Top + 158, 132, 32);
                }

                bool glass = cfg.theme == "glass";
                if (glass)
                {
                    Show(slAlpha);
                    slAlpha.SetBounds(cx, card.Top + 226, lw, 26);
                }

                bPickImg.SetBounds(rx, card.Top + 44, 96, 32);
                bPickVid.SetBounds(rx + 104, card.Top + 44, 96, 32);
                bClearBg.SetBounds(rx + 208, card.Top + 44, 62, 32);

                if (HasBg)
                {
                    Show(bModeFill, bModeFit, bModeTile, bModeCenter, bModeStretch, slBlur, slScrim);
                    int mw = Math.Max(52, (rw - 32) / 5);
                    bModeFill.SetBounds(rx, card.Top + 128, mw, 32);
                    bModeFit.SetBounds(rx + mw + 8, card.Top + 128, mw, 32);
                    bModeTile.SetBounds(rx + (mw + 8) * 2, card.Top + 128, mw, 32);
                    bModeCenter.SetBounds(rx + (mw + 8) * 3, card.Top + 128, mw, 32);
                    bModeStretch.SetBounds(rx + (mw + 8) * 4, card.Top + 128, mw, 32);
                    slBlur.SetBounds(rx, card.Top + 192, rw, 26);
                    slScrim.SetBounds(rx, card.Top + 252, rw, 26);
                }
            }
            else if (page == 1)
            {
                Show(bExport, bImport, bOpenDir);
                bExport.SetBounds(cx, card.Top + 84, Math.Min(210, cw), 36);
                bImport.SetBounds(cx, card.Top + 132, 150, 34);
                bOpenDir.SetBounds(cx + 162, card.Top + 132, Math.Min(170, cw - 162), 34);
            }
            else if (page == 2)
            {
                Show(tgStart);
                tgStart.SetBounds(card.Right - 26 - 44, card.Top + 20, 44, 26);
            }
            else if (page == 4)
            {
                Show(bCheckUpd, bOpenExe, lnAuthor, lnRepo);
                bCheckUpd.SetBounds(cx, card.Top + 236, 118, 34);
                bOpenExe.SetBounds(cx + 128, card.Top + 236, 132, 34);
                // 跟画出来的「作者 -anion-」同一处：卡片左边距 26 + 图标列 72 + 版本号让位 132
                lnAuthor.SetBounds(card.Left + 26 + 72 + 132, card.Top + 44, 150, 22);
                // 更新状态那一行的值：标签宽 76 + 让位 8，占满剩余宽度
                lnRepo.SetBounds(card.Left + 26 + 84, card.Top + 200, card.Width - 52 - 84, 22);
            }
            else
            {
                Show(bLog, bReset, bClearRules);
                bLog.SetBounds(cx, card.Top + 84, 118, 34);
                bReset.SetBounds(cx + 128, card.Top + 84, 132, 34);
                bClearRules.SetBounds(cx, card.Top + 128, 132, 34);
            }

            if (toast != null) { toast.Reposition(); toast.BringToFront(); }
            foreach (Control c in Controls)
                if (!(c is Card)) c.BringToFront();
            bClose.BringToFront();
        }

        // ---------------- 导航交互 ----------------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitNav(e.Location);
            if (h != hotNav) { hotNav = h; Invalidate(RailRect()); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hotNav != -1) { hotNav = -1; Invalidate(RailRect()); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = HitNav(e.Location);
            if (i >= 0 && i != page) { ShowPage(i, true); return; }
            base.OnMouseDown(e);
        }

        int HitNav(Point p)
        {
            for (int i = 0; i < NavText.Length; i++)
                if (NavRect(i).Contains(p)) return i;
            return -1;
        }

        // ---------------- 绘制 ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = ClientSize.Width;

            // 左导航：一块轻玻璃 + 每项一条圆角行，选中项是实心白胶囊（对齐参考稿的做法）
            Rectangle rail = RailRect();
            if (Appearance.Pixel)
            {
                // 像素风：硬边导航板 + 抖动格，选中项是主题色实块（不再用白胶囊，白块压在纸底上很脏）
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(46, T.PxEdge)))
                    g.FillRectangle(sh, new Rectangle(rail.X + 3, rail.Y + 3, rail.Width, rail.Height));
                using (SolidBrush b = new SolidBrush(T.PxCard))
                    g.FillRectangle(b, rail);
                using (SolidBrush d = new SolidBrush(Color.FromArgb(20, T.PxEdge)))
                    U.PixelDither(g, new Rectangle(rail.X + 2, rail.Y + 2, rail.Width - 3, rail.Height - 3), d, 6);
                using (Pen p = new Pen(T.PxEdge, 1f))
                    g.DrawRectangle(p, new Rectangle(rail.X, rail.Y, rail.Width - 1, rail.Height - 1));

                for (int i = 0; i < NavText.Length; i++)
                {
                    Rectangle nr = NavRect(i);
                    bool act = i == page, hot = i == hotNav;
                    if (act)
                    {
                        using (SolidBrush b = new SolidBrush(T.PxC(i)))
                            g.FillRectangle(b, nr);
                        using (Pen p = new Pen(T.PxEdge, 1f))
                            g.DrawRectangle(p, new Rectangle(nr.X, nr.Y, nr.Width - 1, nr.Height - 1));
                        // 选中项右侧留一颗深色小方块当"插头"，跟左侧彩条呼应
                        using (SolidBrush cb = new SolidBrush(T.PxEdge))
                            g.FillRectangle(cb, new Rectangle(nr.Right - 9, nr.Y + nr.Height / 2 - 3, 4, 6));
                    }
                    else if (hot)
                    {
                        using (SolidBrush b = new SolidBrush(U.Mix(T.PxCard, T.PxC(i), 0.22f)))
                            g.FillRectangle(b, nr);
                    }
                    else
                    {
                        // 未选中也给一条 3px 本项颜色，整列读起来是彩色的索引条
                        using (SolidBrush b = new SolidBrush(T.PxC(i)))
                            g.FillRectangle(b, new Rectangle(nr.X, nr.Y + 10, 3, nr.Height - 20));
                    }
                    DrawNavIcon(g, new Rectangle(nr.X + 14, nr.Y + 12, 16, 16), i, act);
                    U.Text(g, NavText[i], T.F(9.6f, act), act ? Color.FromArgb(20, 22, 34) : T.Ink,
                        new Rectangle(nr.X + 38, nr.Y, nr.Width - 48, nr.Height),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }

                U.Text(g, "CloseGuard", T.F(8.6f, true), T.Muted,
                    new Rectangle(rail.X + 14, rail.Bottom - 42, rail.Width, 18),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                U.Text(g, "v" + VersionText(), T.F(8f, false), T.PxEdgeSoft,
                    new Rectangle(rail.X + 14, rail.Bottom - 26, rail.Width, 18),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                DrawSettingsHeader(g, W);
                return;
            }
            if (!Appearance.Flat)
                U.Halo(g, new Rectangle(rail.X, rail.Y + 3, rail.Width, rail.Height), T.ROuter, T.CausticViolet, 24, 30);
            using (GraphicsPath rp = U.Round(rail, T.ROuter))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(
                    Appearance.Flat ? 232 : 178, 255, 255, 255)))
                    g.FillPath(b, rp);
                using (Pen p = new Pen(Color.FromArgb(52, T.Accent), 1f)) g.DrawPath(p, rp);
            }

            for (int i = 0; i < NavText.Length; i++)
            {
                Rectangle nr = NavRect(i);
                bool act = i == page;
                bool hot = i == hotNav;
                if (act || hot)
                {
                    using (GraphicsPath np = U.Round(new Rectangle(nr.X, nr.Y, nr.Width, nr.Height), 12))
                    {
                        Color fill = act
                            ? (Appearance.Flat ? Color.White : Color.FromArgb(236, 255, 255, 255))
                            : Color.FromArgb(46, 255, 255, 255);
                        using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, np);
                        if (act)
                            using (Pen p = new Pen(Color.FromArgb(46, T.Accent), 1f)) g.DrawPath(p, np);
                    }
                }
                DrawNavIcon(g, new Rectangle(nr.X + 12, nr.Y + 12, 16, 16), i, act);
                U.Text(g, NavText[i], T.F(9.6f, act), act ? T.AccentDeep : T.Sub,
                    new Rectangle(nr.X + 36, nr.Y, nr.Width - 44, nr.Height),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }

            // 导航栏页脚：版本号，别让左栏下半截空着
            U.Text(g, "CloseGuard", T.F(8.6f, true), T.Muted,
                new Rectangle(rail.X + 14, rail.Bottom - 42, rail.Width, 18),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, "v" + VersionText(), T.F(8f, false), Color.FromArgb(150, T.Muted),
                new Rectangle(rail.X + 14, rail.Bottom - 26, rail.Width, 18),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            DrawSettingsHeader(g, W);
        }

        // 顶栏 + 内容区抬头（三主题共用）
        void DrawSettingsHeader(Graphics g, int W)
        {
            Bitmap logo = U.LoadAppBitmap();
            if (logo != null)
            {
                InterpolationMode om = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, new Rectangle(24, 22, 34, 34), 0, 0, logo.Width, logo.Height, GraphicsUnit.Pixel);
                g.InterpolationMode = om;
            }
            U.Text(g, "设置", T.F(14f, true), T.Ink,
                new Rectangle(68, 18, 240, 30), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, NavHint[page], T.F(9f, false), T.Muted, new Rectangle(68, 46, W - 300, 20),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            // 内容区抬头：小字眉 + 大标题 + 说明（参考稿的三段式）
            if (Appearance.Pixel)
            {
                // 像素风抬头：小字眉用本页颜色，标题右侧接一条四色 8-bit 方块，页页不同
                U.Text(g, "SETTINGS · " + NavText[page].ToUpperInvariant(), T.F(7.8f, true), T.PxC(page),
                    new Rectangle(196, 96, 260, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                U.Text(g, PageTitle(), T.F(13.5f, true), T.Ink,
                    new Rectangle(196, 114, W - 220, 28), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                g.SmoothingMode = SmoothingMode.None;
                for (int k = 0; k < 4; k++)
                    using (SolidBrush b = new SolidBrush(T.PxC(page + k)))
                        g.FillRectangle(b, new Rectangle(196 + k * 12, 148, 8, 8));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                U.Text(g, PageDesc(), T.F(9f, false), T.Muted,
                    new Rectangle(196 + 60, 144, W - 280, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                return;
            }
            U.Text(g, "SETTINGS · " + NavText[page].ToUpperInvariant(), T.F(7.8f, true), T.AccentDeep,
                new Rectangle(196, 96, 260, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, PageTitle(), T.F(13.5f, true), T.Ink,
                new Rectangle(196, 114, W - 220, 28), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, PageDesc(), T.F(9f, false), T.Muted,
                new Rectangle(196, 144, W - 220, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        // 仓库地址只在这一处：检查更新、发布页、作者链接都从它派生
        internal const string RepoUrl = "https://github.com/anion233/CloseGuard";
        internal const string ReleasesUrl = "https://github.com/anion233/CloseGuard/releases";
        internal const string ReleasesLatestUrl = "https://github.com/anion233/CloseGuard/releases/latest";
        internal const string AuthorUrl = "https://github.com/anion233";

        static void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(url); } catch { }
            }
        }

        // ---------------- 检查更新：读 GitHub 最新 release 的 tag，和本机版本比 ----------------
        void CheckUpdate()
        {
            if (bCheckUpd == null || bCheckUpd.Text == "检查中…") return;
            bCheckUpd.Text = "检查中…";
            bCheckUpd.Invalidate();
            string ua = "CloseGuard/" + VersionText();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string tag = null, err = null;
                try
                {
                    // 老 .NET Framework 默认还是 TLS1.0，GitHub 早就只收 1.2 了
                    try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; }
                    catch { }
                    tag = LatestTag(ua);
                }
                catch (Exception ex) { err = ex.Message; }
                try { BeginInvoke((Action)delegate { AfterCheckUpdate(tag, err); }); }
                catch { }
            });
        }

        // 首选 releases/latest 的 302 跳转：不用 API，不会被 60 次/小时的匿名限额卡住
        static string LatestTag(string ua)
        {
            try
            {
                System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(ReleasesLatestUrl);
                rq.AllowAutoRedirect = false;
                rq.UserAgent = ua;
                rq.Timeout = 8000;
                rq.ReadWriteTimeout = 8000;
                using (System.Net.HttpWebResponse rs = (System.Net.HttpWebResponse)rq.GetResponse())
                {
                    string t = TagFromLocation(rs.Headers["Location"]);
                    if (!string.IsNullOrEmpty(t)) return t;
                }
            }
            catch (System.Net.WebException we)
            {
                System.Net.HttpWebResponse rs = we.Response as System.Net.HttpWebResponse;
                if (rs != null)
                {
                    string t = TagFromLocation(rs.Headers["Location"]);
                    if (!string.IsNullOrEmpty(t)) return t;
                }
            }

            // 兜底：跳转拿不到再问 API
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", ua);
                wc.Headers.Add("Accept", "application/vnd.github+json");
                string json = wc.DownloadString("https://api.github.com/repos/anion233/CloseGuard/releases/latest");
                return JsonValue(json, "tag_name");
            }
        }

        static string TagFromLocation(string loc)
        {
            if (string.IsNullOrEmpty(loc)) return null;
            int i = loc.LastIndexOf("/tag/", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return null;
            return loc.Substring(i + 5).Trim('/');
        }

        void AfterCheckUpdate(string tag, string err)
        {
            if (IsDisposed) return;
            bCheckUpd.Text = "检查更新";
            bCheckUpd.Invalidate();
            string cur = VersionText();

            if (string.IsNullOrEmpty(tag))
            {
                string why = string.IsNullOrEmpty(err) ? "没拿到发布信息" : err;
                if (why.IndexOf("403") >= 0 || why.IndexOf("已禁止") >= 0) why = "GitHub 暂时限流";
                else if (why.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0
                    || why.IndexOf("超时") >= 0) why = "连接超时";
                if (why.Length > 46) why = why.Substring(0, 46) + "…";
                Pop.Confirm(bCheckUpd, "没查到更新",
                    "连不上 GitHub：" + why + "。可以自己去发布页看有没有新版。",
                    "打开发布页", false, delegate { OpenUrl(ReleasesUrl); });
                return;
            }

            string remote = tag.TrimStart('v', 'V');
            if (CompareVersion(remote, cur) <= 0) { Tip("已是最新版本 v" + cur); return; }

            Pop.Confirm(bCheckUpd, "发现新版本 v" + remote,
                "当前是 v" + cur + "，GitHub 上已经有 v" + remote + " 的安装包和更新说明。",
                "去下载", false, delegate { OpenUrl(RepoUrl + "/releases/tag/" + tag); });
        }

        // 版本号只按数字段比：1.0.10 > 1.0.9，缺位按 0 补
        static int CompareVersion(string a, string b)
        {
            string[] x = (a ?? "").Split('.'), y = (b ?? "").Split('.');
            int n = Math.Max(x.Length, y.Length);
            for (int i = 0; i < n; i++)
            {
                int vx = 0, vy = 0;
                if (i < x.Length) int.TryParse(x[i].Trim(), out vx);
                if (i < y.Length) int.TryParse(y[i].Trim(), out vy);
                if (vx != vy) return vx > vy ? 1 : -1;
            }
            return 0;
        }

        // 只挖一层字符串字段，够用就行，不引第三方 JSON
        static string JsonValue(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int k = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
            if (k < 0) return null;
            int c = json.IndexOf(':', k + key.Length + 2);
            if (c < 0) return null;
            int q1 = json.IndexOf('"', c + 1);
            if (q1 < 0) return null;
            int q2 = json.IndexOf('"', q1 + 1);
            if (q2 < 0) return null;
            return json.Substring(q1 + 1, q2 - q1 - 1);
        }

        static string VersionText()
        {
            try
            {
                Version v = typeof(SettingsForm).Assembly.GetName().Version;
                return v.Major + "." + v.Minor + "." + v.Build;
            }
            catch { return "1.8.2"; }
        }

        static string BuildTimeText()
        {
            try
            {
                DateTime t = File.GetLastWriteTime(Application.ExecutablePath);
                if (t.Year < 2000) return "未知";
                return t.ToString("yyyy-MM-dd HH:mm");
            }
            catch { return "未知"; }
        }

        static string EnvText()
        {
            try
            {
                string os = Environment.OSVersion.Version.Major + "." + Environment.OSVersion.Version.Minor;
                string clr = Environment.Version.Major + "." + Environment.Version.Minor;
                string bits = Environment.Is64BitProcess ? "64 位" : "32 位";
                return "Windows " + os + " · .NET " + clr + " · " + bits;
            }
            catch { return "未知"; }
        }

        static void VersionRow(Graphics g, Card c, int pad, ref int y, string label, string value)
        {
            U.Text(g, label, T.F(8.8f, false), T.Sub,
                new Rectangle(pad, y, 76, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, value, T.F(9f, false), T.Ink,
                new Rectangle(pad + 84, y, c.Width - pad * 2 - 84, 22),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix);
            y += 26;
        }

        string PageTitle()
        {
            switch (page)
            {
                case 0: return "主题 · 界面 · 背景";
                case 1: return "配置导出与导入";
                case 2: return "启动设置";
                case 3: return "维护";
                default: return "关于 CloseGuard";
            }
        }

        string PageDesc()
        {
            switch (page)
            {
                case 0: return "主题、主题色、界面透明度和背景都在这一页；用不上的项会自动收起来";
                case 1: return "导出一份 .txt（可直接手改），换电脑或重装时再导回来";
                case 2: return "开机自启动与静默进托盘都在这一页；开关即时生效，不用点保存";
                case 3: return "日志、恢复出厂设置与清空规则";
                default: return "版本、运行位置与更新都在这；作者名和发布页都能点开";
            }
        }

        void DrawNavIcon(Graphics g, Rectangle r, int i, bool active)
        {
            Color c = T.Pixel
                ? (active ? Color.FromArgb(22, 24, 36) : T.PxC(i))
                : (active ? T.AccentDeep : Color.FromArgb(150, T.Sub));
            using (Pen p = new Pen(c, 1.5f))
            {
                switch (i)
                {
                    case 0: // 主题：圆
                        g.DrawEllipse(p, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(active ? 150 : 60, c)))
                            g.FillEllipse(b, r.X + 5.5f, r.Y + 5.5f, r.Width - 11, r.Height - 11);
                        break;
                    case 1: // 配置：三条
                        g.DrawLine(p, r.X + 1, r.Y + 4, r.Right - 1, r.Y + 4);
                        g.DrawLine(p, r.X + 1, r.Y + 8, r.Right - 4, r.Y + 8);
                        g.DrawLine(p, r.X + 1, r.Y + 12, r.Right - 1, r.Y + 12);
                        break;
                    case 2: // 启动：电源
                        g.DrawArc(p, r.X + 2, r.Y + 3, r.Width - 4, r.Height - 4, -60, 300);
                        g.DrawLine(p, r.X + r.Width / 2, r.Y + 1, r.X + r.Width / 2, r.Y + 6);
                        break;
                    case 3: // 维护：圈 + 十字
                        g.DrawEllipse(p, r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
                        g.DrawLine(p, r.X + r.Width / 2, r.Y + 1, r.X + r.Width / 2, r.Bottom - 1);
                        g.DrawLine(p, r.X + 1, r.Y + r.Height / 2, r.Right - 1, r.Y + r.Height / 2);
                        break;
                    default: // 关于：圈 + i
                        g.DrawEllipse(p, r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
                        g.DrawLine(p, r.X + r.Width / 2, r.Y + 8, r.X + r.Width / 2, r.Bottom - 5);
                        using (SolidBrush db = new SolidBrush(c))
                            g.FillEllipse(db, r.X + r.Width / 2 - 1, r.Y + 5, 2.6f, 2.6f);
                        break;
                }
            }
        }

        void PaintPage(Graphics g, Card c)
        {
            int pad = 26;
            switch (page)
            {
                case 0:
                    {
                        // 左列：主题 / 主题色 / 界面（透明度，仅雾玻璃）
                        int lw = 286;
                        int rx = pad + lw + 22;
                        int rw = c.Width - pad - rx;
                        if (rw < 240) { lw = c.Width - pad * 2 - 22 - 240; rx = pad + lw + 22; rw = c.Width - pad - rx; }

                        U.Text(g, "主题", T.F(9.2f, false), T.Sub,
                            new Rectangle(pad, 20, 200, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        U.Text(g, "主题色", T.F(9.2f, false), T.Sub,
                            new Rectangle(pad, 94, 200, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        if (HasBg)
                            U.Text(g, "取壁纸里最显眼的色", T.F(8.2f, false), T.Muted,
                                new Rectangle(pad + 140, 158, lw - 140, 32),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        else
                            U.Text(g, "设了背景才能从图里取色", T.F(8.2f, false), T.Muted,
                                new Rectangle(pad, 158, lw, 32),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                        if (cfg.theme == "glass")
                        {
                            // 界面：只有雾玻璃才有"玻璃本身"的透明度可言，平面/像素风直接不露这一块
                            U.Text(g, "界面不透明度", T.F(9.2f, false), T.Sub,
                                new Rectangle(pad, 202, 160, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                            U.Text(g, cfg.glassOpacity + "%", T.F(9.4f, true), T.AccentDeep,
                                new Rectangle(pad, 202, lw, 22), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                            U.Text(g, "数值越小背景透出来越多，30% 以下开始糊字",
                                T.F(8.2f, false), T.Muted, new Rectangle(pad, 256, lw, 18),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        }
                        else
                        {
                            U.Text(g, cfg.theme == "flat" ? "平面主题是一张不透明的纸，没有透明度可调" : "像素风是实心硬边色块，没有透明度可调",
                                T.F(8.2f, false), T.Muted, new Rectangle(pad, 202, lw, 40),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                        }

                        // 右列：背景（选了图/视频之后才展开布局、模糊、纱浓度）
                        U.Text(g, "背景", T.F(9.2f, false), T.Sub,
                            new Rectangle(rx, 20, 200, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        string bg = bgName.Length == 0 ? "现在没有背景，只有底层柔光" : bgName;
                        U.Text(g, bg, T.F(8.2f, false), bgName.Length == 0 ? T.Muted : T.Sub,
                            new Rectangle(rx, 80, rw, 18),
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                        if (HasBg)
                        {
                            U.Text(g, "布局", T.F(9.2f, false), T.Sub,
                                new Rectangle(rx, 100, 120, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                            U.Text(g, "模糊", T.F(9.2f, false), T.Sub,
                                new Rectangle(rx, 164, 120, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                            U.Text(g, cfg.wpBlur + "", T.F(9.4f, true), T.AccentDeep,
                                new Rectangle(rx, 164, rw, 22), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                            U.Text(g, "纱浓度", T.F(9.2f, false), T.Sub,
                                new Rectangle(rx, 224, 120, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                            U.Text(g, cfg.wpScrim + "%", T.F(9.4f, true), T.AccentDeep,
                                new Rectangle(rx, 224, rw, 22), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                            U.Text(g, "布局：铺满裁切 / 整张适应 / 小图平铺 / 原尺寸居中",
                                T.F(8.2f, false), T.Muted, new Rectangle(rx, 280, rw, 18),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                            U.Text(g, "模糊 0 是原图，越大越磨砂；纱浓度是压在背景上的奶白厚度",
                                T.F(8.2f, false), T.Muted, new Rectangle(rx, 298, rw, 18),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        }
                        else
                        {
                            U.Text(g, "选一张图片或视频，布局、模糊、纱浓度才会出现；不选就只用主题自带的光影底",
                                T.F(8.2f, false), T.Muted, new Rectangle(rx, 108, rw, 56),
                                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                        }
                    }
                    break;

                case 1:
                    U.Text(g, "配置", T.F(11.5f, true), T.Ink,
                        new Rectangle(pad, 20, 240, 26), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "导出文件里 [meta] 是节奏参数，[appearance] 是外观，每条规则一个 [rule]",
                        T.F(8.6f, false), T.Muted, new Rectangle(pad, 48, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "导入会整份覆盖当前规则与外观，导入前建议先导出一份备份",
                        T.F(8.4f, false), T.Muted, new Rectangle(pad, 180, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "配置文件：" + AppPaths.ConfigFile, T.F(8.2f, false), T.Muted,
                        new Rectangle(pad, 204, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
                    break;

                case 2:
                    // 页面标题「启动设置」在内容区抬头（PageTitle），卡片里这行才是真正的开关名
                    U.Text(g, "开机自启动", T.F(11.5f, true), T.Ink,
                        new Rectangle(pad, 20, 240, 26), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "登录 Windows 后静默进托盘，不弹界面（写 HKCU\\Run）",
                        T.F(8.8f, false), T.Muted, new Rectangle(pad, 58, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "登记命令：" + (main == null ? "还没写入开机自启" : main.AutostartHint()), T.F(8.2f, false), T.Muted,
                        new Rectangle(pad, 104, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
                    U.Text(g, "关掉自启也不会影响正在运行的监听；随时可以在这里改回来",
                        T.F(8.6f, false), T.Muted, new Rectangle(pad, 78, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    break;

                case 4:
                    {
                        // 版本号前面立一枚应用图标：统一走 PickIcoPngFrame 自己解 PNG 帧，
                        // 别用 Icon.ToBitmap（那会把多尺寸帧缩成 32×32 糊掉）
                        Bitmap logo = U.LoadAppBitmap(128);
                        // 图标放大到 58：纵向上正好对上「v1.x.x」那行到下面 CloseGuard 副标题这一整块
                        Rectangle icoR = new Rectangle(pad, 14, 58, 58);
                        if (logo != null)
                        {
                            using (GraphicsPath cp = U.Round(new Rectangle(icoR.X, icoR.Y, icoR.Width, icoR.Height), 14))
                            {
                                g.SetClip(cp);
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.DrawImage(logo, icoR);
                                g.ResetClip();
                            }
                        }
                        int tx = pad + 72;
                        U.Text(g, "版本", T.F(9.2f, false), T.Sub,
                            new Rectangle(tx, 18, 200, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        U.Text(g, "v" + VersionText(), T.F(15f, true), T.Ink,
                            new Rectangle(tx, 38, 240, 30), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        // 「作者 -anion-」不在这里画：换成 LinkText 控件，鼠标能点开主页
                        U.Text(g, "CloseGuard · 点 X 真正退出", T.F(8.6f, false), T.Muted,
                            new Rectangle(tx, 68, c.Width - pad * 2 - 60, 20),
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                        int y = 96;
                        VersionRow(g, c, pad, ref y, "编译时间", BuildTimeText());
                        VersionRow(g, c, pad, ref y, "程序位置", Application.ExecutablePath);
                        VersionRow(g, c, pad, ref y, "数据目录", AppPaths.Dir);
                        VersionRow(g, c, pad, ref y, "运行环境", EnvText());
                        // 这一行只画标签，值由 lnRepo 控件画（可点开仓库）
                        U.Text(g, "更新状态", T.F(8.8f, false), T.Sub,
                            new Rectangle(pad, y, 76, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                        y += 26;
                    }
                    break;

                default:
                    U.Text(g, "维护", T.F(11.5f, true), T.Ink,
                        new Rectangle(pad, 20, 240, 26), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "出问题先看日志；外观调坏了可以一键回到出厂",
                        T.F(8.8f, false), T.Muted, new Rectangle(pad, 48, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    U.Text(g, "恢复出厂设置和清空规则都会在按钮旁弹一颗气泡再问一句，不再让你连点两次",
                        T.F(8.4f, false), T.Muted, new Rectangle(pad, 176, c.Width - pad * 2, 18),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    break;
            }
        }
    }
}
















namespace CloseGuard
{
    // 「看起来还是文字、点下去开浏览器」的链接：不加胶囊底、不描边，
    // 悬停压一条下划线，像素风下换成 2px 直角线，跟卡片排版融在一起。
    internal class LinkText : Control
    {
        bool hot, down;

        public string Url = "";

        public LinkText()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            T.Bind(this, 9.2f, false);
            Height = 22;
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            if (ClientRectangle.Contains(e.Location) && !string.IsNullOrEmpty(Url)) Open();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 从别的窗口回来时 MouseLeave 收不到，指针不在就当场退掉悬停态
            if (hot && !ClientRectangle.Contains(PointToClient(Cursor.Position))) { hot = false; down = false; }

            Graphics g = e.Graphics;
            U.BackFromParent(g, this, T.Card);
            g.SmoothingMode = T.Pixel ? SmoothingMode.None : SmoothingMode.AntiAlias;

            Color fg = hot ? T.Accent : T.AccentDeep;
            if (down) fg = U.Mix(fg, T.Ink, 0.35f);
            U.Text(g, Text, Font, fg, new Rectangle(0, 0, Width, Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (hot)
            {
                int w = Math.Min(Width, TextRenderer.MeasureText(Text, Font).Width);
                int y = Height - (T.Pixel ? 4 : 3);
                using (Pen p = new Pen(fg, T.Pixel ? 2f : 1f))
                    g.DrawLine(p, 0, y, Math.Max(1, w), y);
            }
        }

        void Open()
        {
            try { Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true }); }
            catch
            {
                try { Process.Start(Url); } catch { }
            }
        }
    }
}
