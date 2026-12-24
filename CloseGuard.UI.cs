using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CloseGuard
{
    // ==================== 设计令牌 · 空间液态光学（Spatial Liquid Optics） ====================
    // 规则取自 app-craft-pro V3.0：柔光场铺底、正面清透 + 顶左亮棱 + 同色焦散彩影、同心圆角、二八配色
    internal static class T
    {
        public static readonly Color Bg = Color.FromArgb(228, 237, 249);
        public static readonly Color FieldBase = Color.FromArgb(226, 236, 248);
        public static readonly Color Card = Color.FromArgb(250, 252, 254);
        public static readonly Color CardList = Color.FromArgb(250, 252, 255);
        public static readonly Color CardDetail = Color.FromArgb(251, 253, 255);
        public static readonly Color Border = Color.FromArgb(224, 231, 240);
        public static readonly Color BorderSoft = Color.FromArgb(235, 240, 246);
        public static readonly Color Ink = Color.FromArgb(16, 26, 40);
        public static Color Sub = Color.FromArgb(78, 94, 112);
        public static Color Muted = Color.FromArgb(128, 143, 160);
        // 主题色：v1.7.0 起可由设置界面改写（不改 readonly，改字段）
        public static Color Accent = Color.FromArgb(10, 132, 255);
        public static Color AccentDeep = Color.FromArgb(8, 96, 190);
        public static Color AccentSoft = Color.FromArgb(235, 244, 255);
        public static Color Green = Color.FromArgb(16, 185, 129);
        public static Color GreenDeep = Color.FromArgb(4, 120, 87);
        public static Color GreenSoft = Color.FromArgb(228, 249, 241);
        public static Color Orange = Color.FromArgb(196, 129, 26);
        public static Color OrangeSoft = Color.FromArgb(254, 246, 232);
        public static Color Slate = Color.FromArgb(94, 124, 158);
        public static Color Danger = Color.FromArgb(198, 62, 56);
        public static readonly Color Track = Color.FromArgb(238, 243, 249);
        public static readonly Color Chip = Color.FromArgb(236, 242, 250);
        // 输入框：比玻璃低一档的冷色凹槽
        public static readonly Color Field = Color.FromArgb(236, 243, 252);
        public static readonly Color FieldFocus = Color.FromArgb(250, 253, 255);
        public static readonly Color FieldEdge = Color.FromArgb(217, 226, 237);
        public static readonly Color Selection = Color.FromArgb(236, 243, 250);
        // 焦散彩光：阴影绝不用死灰，核心透一抹同色系彩
        public static readonly Color CausticBlue = Color.FromArgb(14, 116, 233);
        public static readonly Color CausticEmerald = Color.FromArgb(16, 185, 129);
        public static readonly Color CausticAmber = Color.FromArgb(235, 150, 60);
        public static readonly Color CausticViolet = Color.FromArgb(124, 108, 232);
        // 同心圆角：外 24 → 内 24-10=14（规则 3）
        public const int ROuter = 24;
        public const int PadCard = 10;
        public const int RInner = ROuter - PadCard;
        public static bool ReduceTransparency = false;
        // 系统开了「减少动态效果」就少动一点（动效设计原则第三条）：所有新加的进场动画都尊重它
        public static bool ReduceMotion = false;

        // ===== 像素风（v1.8.0）：全部直角、硬边、点阵底；中文仍用雅黑保证可读 =====
        public static bool Pixel = false;
        public static readonly Color PxPaper = Color.FromArgb(237, 233, 220);     // 纸底
        public static readonly Color PxPaperAlt = Color.FromArgb(226, 221, 205);  // 抖动格
        public static readonly Color PxCard = Color.FromArgb(251, 247, 234);      // 卡片
        public static readonly Color PxWell = Color.FromArgb(224, 218, 200);      // 凹槽/输入框
        public static readonly Color PxEdge = Color.FromArgb(26, 28, 44);         // 硬描边
        public static readonly Color PxEdgeSoft = Color.FromArgb(150, 143, 124);  // 次描边
        public static readonly Color PxHighlight = Color.FromArgb(255, 255, 250); // 左上内亮棱
        // 五彩：PICO-8 六色轮盘，导航项、页眉、色块按序号取色，同一个界面里自然错开
        public static readonly Color[] PxPalette = new Color[] {
            Color.FromArgb(41, 173, 255), Color.FromArgb(255, 119, 168), Color.FromArgb(255, 163, 0),
            Color.FromArgb(0, 228, 54), Color.FromArgb(176, 108, 255), Color.FromArgb(255, 0, 77) };
        public static Color PxC(int i)
        {
            int n = PxPalette.Length;
            return PxPalette[((i % n) + n) % n];
        }
        static readonly Dictionary<string, Font> fontCache = new Dictionary<string, Font>();

        // 主题色：整块界面只允许换"一颗"品牌色，深/浅两档按同一色相推导，避免出现花掉的配色
        public static void SetAccent(string key)
        {
            // 先回到现代默认状态色，再从像素分支覆盖：主题来回切也不会留下上一套颜色
            Green = Color.FromArgb(16, 185, 129); GreenDeep = Color.FromArgb(4, 120, 87);
            GreenSoft = Color.FromArgb(228, 249, 241);
            Orange = Color.FromArgb(196, 129, 26); OrangeSoft = Color.FromArgb(254, 246, 232);
            Danger = Color.FromArgb(198, 62, 56);
            Sub = Color.FromArgb(78, 94, 112);
            Muted = Color.FromArgb(128, 143, 160);
            switch (key)
            {
                case "emerald": Accent = Color.FromArgb(12, 168, 122); AccentDeep = Color.FromArgb(6, 116, 84); AccentSoft = Color.FromArgb(232, 249, 243); break;
                case "violet": Accent = Color.FromArgb(122, 96, 240); AccentDeep = Color.FromArgb(82, 62, 184); AccentSoft = Color.FromArgb(242, 239, 255); break;
                case "amber": Accent = Color.FromArgb(228, 146, 40); AccentDeep = Color.FromArgb(166, 96, 16); AccentSoft = Color.FromArgb(255, 246, 233); break;
                case "rose": Accent = Color.FromArgb(232, 88, 132); AccentDeep = Color.FromArgb(174, 52, 92); AccentSoft = Color.FromArgb(255, 238, 244); break;
                default: Accent = Color.FromArgb(10, 132, 255); AccentDeep = Color.FromArgb(8, 96, 190); AccentSoft = Color.FromArgb(235, 244, 255); break;
            }
            if (!Pixel) return;
            // 像素风：主题色换成 8-bit 高饱和版本（PICO-8 色卡），低饱和的现代色在硬边里会发灰
            switch (key)
            {
                case "emerald": Accent = Color.FromArgb(0, 228, 54); AccentDeep = Color.FromArgb(0, 135, 18); break;
                case "violet": Accent = Color.FromArgb(176, 108, 255); AccentDeep = Color.FromArgb(98, 46, 170); break;
                case "amber": Accent = Color.FromArgb(255, 163, 0); AccentDeep = Color.FromArgb(171, 96, 0); break;
                case "rose": Accent = Color.FromArgb(255, 119, 168); AccentDeep = Color.FromArgb(178, 52, 96); break;
                default: Accent = Color.FromArgb(41, 173, 255); AccentDeep = Color.FromArgb(0, 92, 176); break;
            }
            AccentSoft = Color.FromArgb(246, 243, 232);
            // 状态色同样换成 8-bit 版本，绿/橙/红在纸底上要够跳，不然整屏只有一颗蓝
            Green = Color.FromArgb(0, 228, 54); GreenDeep = Color.FromArgb(0, 135, 18); GreenSoft = Color.FromArgb(226, 247, 214);
            Orange = Color.FromArgb(255, 163, 0); OrangeSoft = Color.FromArgb(255, 243, 216);
            Danger = Color.FromArgb(255, 0, 77);
            // 次级文字在纸底上要够深，12px 点阵宋体的单像素笔画太淡会发虚
            Sub = Color.FromArgb(58, 66, 86);
            Muted = Color.FromArgb(92, 102, 122);
        }

        // 记下每个控件"该用多大字"，切主题时按新主题重建字型（像素风换点阵宋体，其它回雅黑）
        class FontSpec { public float Size; public bool Bold; }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, FontSpec> fontSpecs =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Control, FontSpec>();

        public static void Bind(Control c, float size, bool bold)
        {
            if (c == null) return;
            FontSpec sp;
            if (!fontSpecs.TryGetValue(c, out sp))
            {
                sp = new FontSpec();
                fontSpecs.Add(c, sp);
            }
            sp.Size = size;
            sp.Bold = bold;
            c.Font = F(size, bold);
        }

        public static void Reskin(Control root)
        {
            if (root == null) return;
            FontSpec sp;
            if (fontSpecs.TryGetValue(root, out sp)) root.Font = F(sp.Size, sp.Bold);
            foreach (Control ch in root.Controls) Reskin(ch);
        }

        public static Font F(float size, bool bold)
        {
            string key = (Pixel ? "px|" : "ui|") + size.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "|" + (bold ? "1" : "0");
            Font f;
            if (!fontCache.TryGetValue(key, out f))
            {
                if (Pixel) f = PixelFont(size, bold);
                if (f == null)
                    f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
                fontCache[key] = f;
            }
            return f;
        }

        // ===== 像素风字体：GDI 建 NONANTIALIASED 字型，全部文字变成硬边点阵，不再有 ClearType 的灰边 =====
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFont(int h, int w, int esc, int orient, int weight, uint italic,
            uint underline, uint strike, uint charset, uint outPrec, uint clipPrec, uint quality, uint pitch, string face);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr h);

        static Font PixelFont(float pt, bool bold)
        {
            try
            {
                // 点值换像素：小字用 12px 点阵、正文 14px、标题 16/18/20px，全部是整数像素，边缘天然是方的
                int px;
                if (pt <= 8.7f) px = 12;
                else if (pt <= 10.6f) px = 14;
                else if (pt <= 12.4f) px = 16;
                else if (pt <= 14.4f) px = 18;
                else px = 20;
                IntPtr hf = CreateFont(px, 0, 0, 0, bold ? 700 : 400, 0, 0, 0, 134, 0, 0, 2, 0, "宋体");
                if (hf == IntPtr.Zero) return null;
                Font f = Font.FromHfont(hf);
                DeleteObject(hf);   // GDI+ 已经把字型信息接过去了
                return f;
            }
            catch { return null; }
        }
    }

    // ==================== 绘制工具 ====================
    internal static class U
    {
        // 三次贝塞尔圆角：消除 AddArc 四段接缝与半像素黑边，半径自动钳制到短边一半
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            if (T.Pixel) { p.AddRectangle(r); return p; }   // 像素风：一律直角，不留任何圆角
            int d = Math.Min(Math.Max(0, radius) * 2, Math.Min(r.Width, r.Height));
            if (d <= 2) { p.AddRectangle(r); return p; }
            float rr = d / 2f;
            float k = rr * 0.55228475f;
            float x = r.X, y = r.Y, right = r.X + r.Width, bottom = r.Y + r.Height;
            p.AddLine(x + rr, y, right - rr, y);
            p.AddBezier(right - rr, y, right - rr + k, y, right, y + rr - k, right, y + rr);
            p.AddLine(right, y + rr, right, bottom - rr);
            p.AddBezier(right, bottom - rr, right, bottom - rr + k, right - rr + k, bottom, right - rr, bottom);
            p.AddLine(right - rr, bottom, x + rr, bottom);
            p.AddBezier(x + rr, bottom, x + rr - k, bottom, x, bottom - rr + k, x, bottom - rr);
            p.AddLine(x, bottom - rr, x, y + rr);
            p.AddBezier(x, y + rr, x, y + rr - k, x + rr - k, y, x + rr, y);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Rectangle r, int radius, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        // 先把整块客户区铺一层底色：圆角之外的半像素否则会和未初始化的黑色缓冲混色，形成黑边
        public static void Back(Graphics g, Control c, Color col)
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            using (SolidBrush b = new SolidBrush(col))
                g.FillRectangle(b, new Rectangle(0, 0, c.Width, c.Height));
        }

        // 取控件「视觉上」的真实背景铺底：圆角按钮/输入框的四个角才不会露出异色块。
        // 先看有没有同级的卡片（Card）盖在自己身下——控件虽然挂在窗体上，但视觉上压在卡片上，
        // 这时必须用卡片的底色；只有确实落在窗体柔光上的控件才去取窗体渐变。
        public static void BackFromParent(Graphics g, Control c, Color fallback)
        {
            if (c.Width <= 0 || c.Height <= 0) return;
            Rectangle dest = new Rectangle(0, 0, c.Width, c.Height);

            Control p = c.Parent;
            if (p != null)
            {
                foreach (Control sib in p.Controls)
                {
                    Card cd0 = sib as Card;
                    if (cd0 == null || cd0 == c || !cd0.Visible) continue;
                    if (cd0.Width <= 0 || cd0.Height <= 0) continue;
                    if (!cd0.Bounds.Contains(c.Bounds)) continue;
                    Rectangle src = new Rectangle(c.Left - cd0.Left, c.Top - cd0.Top, c.Width, c.Height);
                    if (cd0.BlitBack(g, dest, src)) return;   // 卡片是半透明玻璃，必须贴卡片的真实像素
                    using (SolidBrush b0 = new SolidBrush(cd0.Backing))
                        g.FillRectangle(b0, dest);
                    return;
                }
            }

            GlowForm gf = p as GlowForm;
            if (gf != null && gf.PaintBackRect(g, c.Bounds, dest)) return;

            Card cd = p as Card;
            Color col = cd != null ? cd.Backing : fallback;
            if (cd == null && p != null && p.BackColor.A > 200) col = p.BackColor;
            using (SolidBrush b = new SolidBrush(col))
                g.FillRectangle(b, dest);
        }

        // 透明子控件（列表等）铺底：找到盖在自己身上的卡片，贴它的玻璃像素
        public static bool CardUnder(Graphics g, Control c)
        {
            if (c.Width <= 0 || c.Height <= 0) return false;
            Control p = c.Parent;
            if (p == null) return false;
            Rectangle dest = new Rectangle(0, 0, c.Width, c.Height);
            foreach (Control sib in p.Controls)
            {
                Card cd = sib as Card;
                if (cd == null || cd == c || !cd.Visible) continue;
                if (cd.Width <= 0 || cd.Height <= 0) continue;
                if (!cd.Bounds.Contains(c.Bounds)) continue;
                Rectangle src = new Rectangle(c.Left - cd.Left, c.Top - cd.Top, c.Width, c.Height);
                if (cd.BlitBack(g, dest, src)) return true;
            }
            GlowForm gf = p as GlowForm;
            if (gf != null && gf.PaintBackRect(g, c.Bounds, dest)) return true;
            return false;
        }

        public static void Stroke(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            Rectangle rr = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
            using (GraphicsPath p = Round(rr, radius))
            using (Pen pen = new Pen(c, w))
                g.DrawPath(pen, p);
        }

        public static void Shadow(Graphics g, Rectangle r, int radius, int depth)
        {
            if (T.Pixel)
            {
                // 像素风：不模糊，直接一块 3px 硬偏移的深色块（8-bit 的"投影"就该是实心的）
                using (SolidBrush b = new SolidBrush(Color.FromArgb(46, T.PxEdge)))
                    g.FillRectangle(b, new Rectangle(r.X + 3, r.Y + 3, r.Width, r.Height));
                return;
            }
            int d = Math.Max(0, Math.Min(depth, 3));
            for (int i = d; i >= 1; i--)
            {
                int a = 4 + (d - i) * 3;
                Rectangle rr = new Rectangle(r.X - i + 1, r.Y - i + 2, r.Width + i * 2 - 2, r.Height + i * 2 - 2);
                using (GraphicsPath p = Round(rr, radius + i))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a, 62, 88, 128)))
                    g.FillPath(b, p);
            }
        }

        // ==================== 液态玻璃三件套（规则 2） ====================
        // 同色焦散彩影：一圈很淡的同心外扩，越往外越透；不用灰阴影，也不用生硬的分层矩形
        public static void Caustic(Graphics g, Rectangle r, int radius, Color tint, int depth)
        {
            if (T.Pixel) return;   // 像素风没有柔光，彩影一律不画
            if (r.Width <= 4 || r.Height <= 4) return;
            int d = Math.Max(1, Math.Min(depth, 10));
            for (int i = d; i >= 1; i--)
            {
                int a = (int)(3 + (1f - (i - 1f) / d) * 9);
                Rectangle rr = new Rectangle(r.X - i, r.Y - i + 2, r.Width + i * 2, r.Height + i * 2);
                using (GraphicsPath p = Round(rr, radius + i))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a, tint)))
                    g.FillPath(b, p);
            }
        }

        // 柔光晕（卡片浮起的"同色系彩影"）：先画圆角块，再缩小→放大插值当一次廉价高斯，
        // 边缘完全软掉，不会像多层同心描边那样在四个角上留出"灰色直角"的硬边
        static readonly Dictionary<string, Bitmap> haloCache = new Dictionary<string, Bitmap>();

        public static void Halo(Graphics g, Rectangle r, int radius, Color tint, int spread, int peak)
        {
            if (T.Pixel) return;   // 像素风不飘光晕
            if (r.Width <= 8 || r.Height <= 8 || spread < 2) return;
            string key = r.Width + "x" + r.Height + "|" + radius + "|" + spread + "|" + peak
                + "|" + tint.R + "." + tint.G + "." + tint.B;
            Bitmap bmp;
            if (!haloCache.TryGetValue(key, out bmp))
            {
                bmp = BuildHalo(r.Width, r.Height, radius, tint, spread, peak);
                haloCache[key] = bmp;
            }
            if (bmp != null) g.DrawImage(bmp, r.X - spread, r.Y - spread);
        }

        static Bitmap BuildHalo(int w, int h, int radius, Color tint, int spread, int peak)
        {
            int bw = w + spread * 2, bh = h + spread * 2;
            if (bw <= 0 || bh <= 0) return null;
            Bitmap bmp = new Bitmap(bw, bh, PixelFormat.Format32bppPArgb);
            int sw = Math.Max(6, bw / 3), sh = Math.Max(6, bh / 3);
            using (Bitmap small = new Bitmap(sw, sh, PixelFormat.Format32bppPArgb))
            {
                using (Graphics sg = Graphics.FromImage(small))
                {
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    float k = (float)sw / bw;
                    Rectangle sr = new Rectangle((int)(spread * k), (int)(spread * k),
                        Math.Max(2, (int)(w * k)), Math.Max(2, (int)(h * k)));
                    using (GraphicsPath p = Round(sr, Math.Max(2, (int)(radius * k))))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(1, Math.Min(255, peak)), tint)))
                        sg.FillPath(b, p);
                }
                using (Graphics og = Graphics.FromImage(bmp))
                {
                    og.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    og.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    og.DrawImage(small, new Rectangle(0, 0, bw, bh));
                }
            }
            return bmp;
        }

        // 正面清透：154° 三段白玻璃，中心不糊厚白底；顶部 1.5px 镜面亮棱 + 底部内阴影
        public static void GlassSurface(Graphics g, Rectangle r, int radius, float opacity)
        {
            if (r.Width <= 2 || r.Height <= 2) return;
            if (opacity < 0) opacity = 0; if (opacity > 1) opacity = 1;
            if (T.Pixel)
            {
                // 像素风「玻璃」＝一块硬边面板：实色 + 1px 深边 + 内圈白棱，没有渐变没有折射
                using (SolidBrush b = new SolidBrush(T.PxCard))
                    g.FillRectangle(b, r);
                using (Pen pen = new Pen(T.PxEdge, 1f))
                    g.DrawRectangle(pen, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1));
                using (Pen hi = new Pen(Color.FromArgb(210, T.PxHighlight), 1f))
                {
                    g.DrawLine(hi, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
                    g.DrawLine(hi, r.X + 1, r.Y + 1, r.X + 1, r.Bottom - 2);
                }
                using (Pen lo = new Pen(Color.FromArgb(90, T.PxEdgeSoft), 1f))
                {
                    g.DrawLine(lo, r.X + 1, r.Bottom - 2, r.Right - 2, r.Bottom - 2);
                    g.DrawLine(lo, r.Right - 2, r.Y + 1, r.Right - 2, r.Bottom - 2);
                }
                return;
            }
            using (GraphicsPath p = Round(r, radius))
            {
                // 有壁纸时先垫一层白纱：图案透过玻璃会让文字掉对比度，垫底比加厚渐变更干净
                if (Appearance.HasWallpaper)
                    using (SolidBrush baseWash = new SolidBrush(Color.FromArgb((int)(146 * opacity), 250, 252, 255)))
                        g.FillPath(baseWash, p);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    Color.White, Color.White, LinearGradientMode.ForwardDiagonal))
                {
                    ColorBlend cb = new ColorBlend(3);
                    cb.Positions = new float[] { 0f, 0.52f, 1f };
                    cb.Colors = new Color[] {
                        Color.FromArgb((int)(184 * opacity), 255, 255, 255),
                        Color.FromArgb((int)(98 * opacity), 234, 245, 255),
                        Color.FromArgb((int)(160 * opacity), 255, 255, 255) };
                    lb.InterpolationColors = cb;
                    g.FillPath(lb, p);
                }
            }
            // 镜面亮棱：左上最亮，右下几乎消失
            Rectangle r2 = new Rectangle(r.X, r.Y, Math.Max(1, r.Width - 1), Math.Max(1, r.Height - 1));
            using (GraphicsPath p2 = Round(r2, radius))
            using (LinearGradientBrush rim = new LinearGradientBrush(
                new Rectangle(r2.X, r2.Y, Math.Max(1, r2.Width), Math.Max(1, r2.Height)),
                Color.FromArgb((int)(242 * opacity), 255, 255, 255),
                Color.FromArgb((int)(54 * opacity), 168, 196, 226), LinearGradientMode.ForwardDiagonal))
            using (Pen pen = new Pen(rim, 1.4f))
                g.DrawPath(pen, p2);
        }

        // 内嵌浅槽（输入框、列表底、开关轨道）：比玻璃低一档的通透感，不描灰边
        public static void Inset(Graphics g, Rectangle r, int radius, Color tint, int strength)
        {
            if (r.Width <= 2 || r.Height <= 2) return;
            if (T.Pixel)
            {
                // 像素风凹槽：实色深一档 + 1px 深边 + 顶部一条更深的 1px 内影
                using (SolidBrush b = new SolidBrush(T.PxWell))
                    g.FillRectangle(b, r);
                using (Pen pen = new Pen(T.PxEdge, 1f))
                    g.DrawRectangle(pen, new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1));
                using (Pen tp = new Pen(Color.FromArgb(120, T.PxEdge), 1f))
                    g.DrawLine(tp, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
                return;
            }
            using (GraphicsPath p = Round(r, radius))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    Color.FromArgb(58, tint), Color.FromArgb(16, tint), LinearGradientMode.Vertical))
                    g.FillPath(lb, p);
                int a = Math.Max(6, Math.Min(40, strength));
                using (Pen ip = new Pen(Color.FromArgb(a, 96, 122, 156), 1f))
                    g.DrawPath(ip, p);
                // 顶部 1px 内阴影，做出"凹下去"的厚度
                g.SetClip(p);
                using (LinearGradientBrush tp = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), 14),
                    Color.FromArgb(26, 60, 92, 130), Color.FromArgb(0, 60, 92, 130), LinearGradientMode.Vertical))
                    g.FillRectangle(tp, new Rectangle(r.X, r.Y, r.Width, 14));
                g.ResetClip();
            }
        }

        // 像素网点抖动：cell 为格距，每格填左上半块（自然形成 45° 斜纹），8-bit 的层次全靠它
        public static void PixelDither(Graphics g, Rectangle r, Brush b, int cell)
        {
            if (cell < 2) cell = 2;
            int half = Math.Max(1, cell / 2);
            for (int y = r.Y; y < r.Bottom; y += cell)
                for (int x = r.X + (((y / cell) % 2 == 0) ? 0 : half); x < r.Right; x += cell)
                    g.FillRectangle(b, x, y, Math.Min(half, r.Right - x), Math.Min(half, r.Bottom - y));
        }

        // 彩色光斑（柔光场 / 悬停追光共用）：中心亮、边缘完全透明
        public static void Blob(Graphics g, Rectangle r, Color c)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush br = new PathGradientBrush(p))
                {
                    br.CenterColor = c;
                    br.SurroundColors = new Color[] { Color.FromArgb(0, c.R, c.G, c.B) };
                    br.FocusScales = new PointF(0.15f, 0.15f);
                    g.FillPath(br, p);
                }
            }
        }

        public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags extra)
        {
            TextRenderer.DrawText(g, s == null ? "" : s, f, r, c,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | extra);
        }

        public static void TextMid(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            Text(g, s, f, c, r, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public static void TextCenter(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            Text(g, s, f, c, r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public static void TextRight(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            Text(g, s, f, c, r, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // 按字形的真实像素盒子居中：TextRenderer 的 VerticalCenter 会带上行高与字体上下留白，
        // 点阵字（宋体 NONANTIALIASED）尤其容易偏一两像素，图标里的单字必须自己量
        public static Size MeasureText(Graphics g, string s, Font f)
        {
            return TextRenderer.MeasureText(g, s == null ? "" : s, f, new Size(100000, 100000),
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        public static void TextBoxCenter(Graphics g, string s, Font f, Color c, Rectangle box)
        {
            s = s == null ? "" : s;
            Size sz = MeasureText(g, s, f);
            if (sz.Width > box.Width)
            {
                TextRenderer.DrawText(g, s, f, new Rectangle(box.X, box.Y, box.Width, box.Height), c,
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine
                    | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            int x = box.X + (box.Width - sz.Width) / 2;
            int y = box.Y + (box.Height - sz.Height) / 2;
            TextRenderer.DrawText(g, s, f, new Rectangle(x, y, sz.Width + 2, sz.Height + 2), c,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static float Ease(float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return 1f - (float)Math.Pow(1f - t, 3);
        }

        public static float Approach(float cur, float target, float step)
        {
            if (cur < target) { cur += step; if (cur > target) cur = target; }
            else if (cur > target) { cur -= step; if (cur < target) cur = target; }
            return cur;
        }

        // Ease Out Back：进门时轻微过冲再回弹（"弹层像弹簧落位"），过冲量 s 越小越含蓄
        public static float EaseBack(float t, float s)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            t = t - 1f;
            return 1f + (s + 1f) * t * t * t + s * t * t;
        }

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint act, uint param, ref int buf, uint winIni);

        // 系统「减少动态效果」：设置里关掉动画就整屏少动，不做无谓的飞入
        public static bool SystemReduceMotion()
        {
            try
            {
                int v = 1;
                if (SystemParametersInfo(0x1042, 0, ref v, 0)) return v == 0;
            }
            catch { }
            return false;
        }

        static readonly Dictionary<int, Bitmap> appBitmaps = new Dictionary<int, Bitmap>();
        static Icon appIconCache;

        static byte[] ReadBytes(Stream s)
        {
            byte[] buf = new byte[s.Length];
            int n = 0;
            while (n < buf.Length)
            {
                int r = s.Read(buf, n, buf.Length - n);
                if (r <= 0) break;
                n += r;
            }
            return buf;
        }

        // 本程序的 ico 全部是 PNG 压缩帧，而 .NET Framework 的 Icon 类只会解 BMP 帧，
        // 直接 new Icon / ToBitmap 会得到花屏方框，所以这里自己按 ico 目录取出 PNG 帧再用 Bitmap 解码。
        static byte[] PickIcoPngFrame(byte[] ico, int want)
        {
            if (ico == null || ico.Length < 22) return null;
            int count = BitConverter.ToUInt16(ico, 4);
            byte[] best = null;
            int bestScore = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                int o = 6 + 16 * i;
                if (o + 16 > ico.Length) break;
                int w = ico[o]; if (w == 0) w = 256;
                int size = (int)BitConverter.ToUInt32(ico, o + 8);
                int off = (int)BitConverter.ToUInt32(ico, o + 12);
                if (size <= 0 || off <= 0 || off + size > ico.Length) continue;
                if (!(ico[off] == 0x89 && ico[off + 1] == 0x50)) continue; // 只认 PNG 帧
                int score = Math.Abs(w - want);
                if (score < bestScore || (score == bestScore && best != null && size > best.Length))
                {
                    bestScore = score;
                    best = new byte[size];
                    Buffer.BlockCopy(ico, off, best, 0, size);
                }
            }
            return best;
        }

        public static Bitmap LoadAppBitmap() { return LoadAppBitmap(128); }

        public static Bitmap LoadAppBitmap(int want)
        {
            Bitmap cached;
            if (appBitmaps.TryGetValue(want, out cached)) return cached;
            Bitmap bmp = null;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("CloseGuard.app.ico"))
                {
                    byte[] frame = PickIcoPngFrame(s == null ? null : ReadBytes(s), want);
                    if (frame != null)
                        using (MemoryStream ms = new MemoryStream(frame))
                        using (Image img = Image.FromStream(ms))
                            bmp = new Bitmap(img);
                }
            }
            catch { }
            if (bmp == null)
            {
                try
                {
                    using (Icon ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                        if (ico != null) bmp = ico.ToBitmap();
                }
                catch { }
            }
            appBitmaps[want] = bmp;
            return bmp;
        }

        public static Icon LoadAppIcon()
        {
            if (appIconCache != null) return appIconCache;
            try
            {
                Bitmap bm = LoadAppBitmap(32);
                if (bm != null) appIconCache = Icon.FromHandle(bm.GetHicon());
                if (appIconCache != null) return appIconCache;
            }
            catch { }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return SystemIcons.Shield; }
        }

        // ==================== 程序图标 ====================
        static readonly Dictionary<string, Bitmap> procIconCache = new Dictionary<string, Bitmap>();

        static readonly Color[] iconTints = new Color[]
        {
            Color.FromArgb(92, 146, 214), Color.FromArgb(120, 158, 120), Color.FromArgb(198, 144, 96),
            Color.FromArgb(150, 128, 196), Color.FromArgb(96, 172, 172), Color.FromArgb(196, 122, 142),
            Color.FromArgb(112, 136, 198), Color.FromArgb(186, 166, 96)
        };

        // 取某个程序的真实图标：优先 exe 路径，其次拿正在跑的进程路径；
        // 都拿不到就画一块带首字母的圆角色块，保证列表左侧永远有东西
        public static Bitmap AppIcon(string exePath, string procName, int size)
        {
            string pn = procName == null ? "" : procName.Trim();
            string key = (string.IsNullOrEmpty(exePath) ? "" : exePath) + "|" + pn + "|" + size;
            Bitmap hit;
            if (procIconCache.TryGetValue(key, out hit)) return hit;

            string path = exePath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) path = Rule.ResolveExePath(pn);

            Bitmap bmp = TryExtractIcon(path, size);
            if (bmp == null) bmp = LetterTile(pn, size);
            procIconCache[key] = bmp;
            return bmp;
        }

        static Bitmap TryExtractIcon(string path, int size)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (Icon ico = Icon.ExtractAssociatedIcon(path))
                {
                    if (ico == null) return null;
                    using (Bitmap raw = ico.ToBitmap())
                    {
                        Bitmap res = new Bitmap(size, size);
                        using (Graphics g = Graphics.FromImage(res))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.Clear(Color.Transparent);
                            g.DrawImage(raw, new Rectangle(0, 0, size, size));
                        }
                        return res;
                    }
                }
            }
            catch { return null; }
        }

        static Bitmap LetterTile(string procName, int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                string s = string.IsNullOrEmpty(procName) ? "?" : procName.Substring(0, 1).ToUpperInvariant();
                int h = 0;
                for (int i = 0; i < procName.Length; i++) h = (h * 31 + procName[i]) & 0x7fffffff;
                Color tint = iconTints[h % iconTints.Length];
                U.Fill(g, new Rectangle(0, 0, size, size), size / 3, U.Mix(tint, Color.White, 0.16f));
                using (Font f = new Font("Microsoft YaHei UI", size * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel))
                    U.TextCenter(g, s, f, Color.White, new Rectangle(0, 0, size, size));
            }
            return bmp;
        }

        // 以圆角裁切的方式贴图标：四个角跟着行底色走，不会出现方形硬边
        public static void DrawIcon(Graphics g, Bitmap bmp, Rectangle r)
        {
            DrawIcon(g, bmp, r, 1f);
        }

        static readonly Dictionary<Bitmap, Bitmap> dimCache = new Dictionary<Bitmap, Bitmap>();

        // alpha < 1 用于"已停用"的行：图标跟着变淡，不会比启用行还显眼
        public static void DrawIcon(Graphics g, Bitmap bmp, Rectangle r, float alpha)
        {
            if (bmp == null || r.Width <= 0 || r.Height <= 0) return;
            Bitmap src = bmp;
            if (alpha < 0.99f)
            {
                Bitmap faded;
                if (!dimCache.TryGetValue(bmp, out faded) || faded == null)
                {
                    faded = new Bitmap(bmp.Width, bmp.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using (Graphics dg = Graphics.FromImage(faded))
                    using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                        cm.Matrix33 = alpha;
                        ia.SetColorMatrix(cm);
                        dg.Clear(Color.Transparent);
                        dg.DrawImage(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height),
                            0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, ia);
                    }
                    dimCache[bmp] = faded;
                }
                src = faded;
            }
            using (GraphicsPath p = Round(r, 8))
            using (TextureBrush tb = new TextureBrush(src))
            {
                tb.WrapMode = System.Drawing.Drawing2D.WrapMode.Clamp;
                tb.TranslateTransform(r.X, r.Y);
                g.FillPath(tb, p);
            }
        }
    }

    // ==================== 托盘线条图标（盾 + X，背景全透明）====================
    internal enum TrayState { Normal, Paused, Hit }

    internal static class TrayIcons
    {
        static readonly Dictionary<string, Icon> cache = new Dictionary<string, Icon>();

        // 任务栏明暗：优先 SystemUsesLightTheme，回退 AppsUseLightTheme，默认浅色
        public static bool UseLightTaskbar()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                    if (v == null) v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    if (v != null) return Convert.ToInt32(v) != 0;
                }
            }
            catch { }
            return true;
        }

        public static Icon Get(TrayState state, bool light)
        {
            string key = ((int)state) + "|" + (light ? "L" : "D");
            Icon cached;
            if (cache.TryGetValue(key, out cached) && cached != null) return cached;

            Color line;
            if (state == TrayState.Hit) line = Color.FromArgb(214, 62, 56);
            else if (state == TrayState.Paused)
                line = light ? Color.FromArgb(148, 158, 170) : Color.FromArgb(132, 144, 158);
            else
                line = light ? Color.FromArgb(36, 52, 72) : Color.FromArgb(236, 242, 250);

            Icon result = null;
            using (Bitmap bm = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bm))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (GraphicsPath shield = new GraphicsPath())
                {
                    shield.AddLine(16f, 3.2f, 26.6f, 7.0f);
                    shield.AddLine(26.6f, 7.0f, 26.6f, 16.2f);
                    shield.AddBezier(26.6f, 16.2f, 26.6f, 23.2f, 21.6f, 28.0f, 16f, 30.0f);
                    shield.AddBezier(16f, 30.0f, 10.4f, 28.0f, 5.4f, 23.2f, 5.4f, 16.2f);
                    shield.AddLine(5.4f, 16.2f, 5.4f, 7.0f);
                    shield.CloseFigure();
                    using (Pen pen = new Pen(line, 2.2f))
                    {
                        pen.LineJoin = LineJoin.Round;
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawPath(pen, shield);
                    }
                }
                using (Pen pen = new Pen(line, 2.2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 11.6f, 11.6f, 20.4f, 20.4f);
                    g.DrawLine(pen, 20.4f, 11.6f, 11.6f, 20.4f);
                }
                result = Icon.FromHandle(bm.GetHicon());
            }
            cache[key] = result;
            return result;
        }

        public static void DisposeCache()
        {
            foreach (Icon ic in cache.Values)
                try { if (ic != null) ic.Dispose(); } catch { }
            cache.Clear();
        }
    }

    // ==================== 动画驱动 ====================
    internal interface IAnim
    {
        bool Busy { get; }
    }

    internal static class Anim
    {
        static Timer timer;
        static bool paused;
        static readonly List<IAnim> items = new List<IAnim>();

        public static void Add(IAnim c)
        {
            lock (items) { if (!items.Contains(c)) items.Add(c); }
            if (timer == null && !paused)
            {
                timer = new Timer();
                timer.Interval = 32;
                timer.Tick += delegate { Tick(); };
                timer.Start();
            }
        }

        public static void Remove(IAnim c) { lock (items) { items.Remove(c); } }

        public static void Pause()
        {
            paused = true;
            if (timer != null) { timer.Stop(); timer.Dispose(); timer = null; }
        }

        public static void Resume()
        {
            paused = false;
            if (timer == null)
            {
                timer = new Timer();
                timer.Interval = 32;
                timer.Tick += delegate { Tick(); };
                timer.Start();
            }
        }

        public static void Stop() { Pause(); }

        static void Tick()
        {
            IAnim[] arr;
            lock (items) { arr = items.ToArray(); }
            foreach (IAnim a in arr)
            {
                if (!a.Busy) continue;
                Control c = a as Control;
                if (c != null && !c.IsDisposed && c.IsHandleCreated) c.Invalidate();
            }
        }
    }

    // ==================== 柔光背景窗体 ====================
    public class GlowForm : Form
    {
        Bitmap glowCache;
        Size glowSize = Size.Empty;
        bool glowDirty = true;

        public GlowForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = T.Bg;
            T.Bind(this, 9f, false);
            TopMost = false;
            VideoBackground.FrameTick += OnVideoFrame;
        }

        // 视频背景每来一帧就让柔光缓存作废；限速避免视频比界面还忙
        DateTime lastFrame = DateTime.MinValue;
        bool frameQueued;

        void OnVideoFrame()
        {
            if (!IsHandleCreated || IsDisposed) return;
            if (frameQueued) return;
            frameQueued = true;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    frameQueued = false;
                    if (IsDisposed) return;
                    if ((DateTime.Now - lastFrame).TotalMilliseconds < 110) return;
                    lastFrame = DateTime.Now;
                    DropGlow();
                    OnFrameDropped();
                }));
            }
            catch { frameQueued = false; }
        }

        protected virtual void OnFrameDropped() { }

        protected override void Dispose(bool disposing)
        {
            if (disposing) VideoBackground.FrameTick -= OnVideoFrame;
            if (disposing && glowCache != null) { glowCache.Dispose(); glowCache = null; }
            base.Dispose(disposing);
        }

        // 像素风背景：8-bit 蓝天 + 云 + 远山 + 草地，全部按 4px/6px 格子对齐，不做渐变与柔光
        static readonly string[] PxCloudArt = new string[] {
            "    ####    ",
            "  ########  ",
            " ########## ",
            "############",
            "############",
            " ########## " };
        static readonly string[] PxSunArt = new string[] {
            "   ##   ",
            " ###### ",
            "########",
            "########",
            " ###### ",
            "   ##   " };
        static readonly int[] PxHillArt = new int[] { 5, 8, 11, 13, 12, 9, 6, 4, 5, 7, 10, 12, 14, 13, 10, 7 };

        static void PixelScenery(Graphics g, int w, int h)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int band = GroundBand(h);
            int horizon = h - band;
            Color[] sky = new Color[] {
                Color.FromArgb(122, 197, 244), Color.FromArgb(145, 209, 247),
                Color.FromArgb(168, 220, 250), Color.FromArgb(192, 231, 252) };
            int skyBand = Math.Max(16, Math.Max(1, horizon) / 4);

            // 天空：四段色带，交界处用下一档颜色做 4px 抖动过渡
            for (int i = 0; i < sky.Length; i++)
            {
                int y0 = i == 0 ? 0 : skyBand * i;
                int y1 = i == sky.Length - 1 ? horizon : skyBand * (i + 1);
                if (y1 <= y0) continue;
                using (SolidBrush b = new SolidBrush(sky[i])) g.FillRectangle(b, 0, y0, w, Math.Min(y1, horizon) - y0);
                if (i < sky.Length - 1 && y1 + 8 < horizon)
                    using (SolidBrush d = new SolidBrush(sky[i + 1]))
                        U.PixelDither(g, new Rectangle(0, y1 - 4, w, 10), d, 4);
            }

            // 太阳与云：贴着顶栏最上面一条摆，避开左标题与右侧开关，别压在文字上
            // 太阳放大到 3 倍格子（24×18），成为右上角的视觉点，不再是颗小黄点
            PixelArt(g, PxSunArt, new Rectangle(w - 44, 2, 8 * 3, 6 * 3), 3,
                Color.FromArgb(255, 214, 61), Color.FromArgb(255, 244, 170));
            int cc = w > 1000 ? 4 : 3;
            PixelArt(g, PxCloudArt, new Rectangle((int)(w * 0.46), 2, 12 * cc, 6 * cc), cc,
                Color.FromArgb(255, 255, 255), Color.FromArgb(222, 240, 252));
            PixelArt(g, PxCloudArt, new Rectangle((int)(w * 0.60), 22, 12 * (cc - 1), 6 * (cc - 1)), cc - 1,
                Color.FromArgb(252, 254, 255), Color.FromArgb(226, 242, 253));

            // 远山：只留一条矮矮的阶梯轮廓，给草原一点纵深，不再抢画面
            int cell = 16;
            Color far = Color.FromArgb(158, 202, 152);
            for (int x = 0, i = 0; x < w; x += cell, i++)
            {
                int hh = (PxHillArt[i % PxHillArt.Length] % 5 + 1) * 5;
                using (SolidBrush b = new SolidBrush(far))
                    g.FillRectangle(b, x, horizon - hh, cell, hh + 2);
            }

            Rectangle ground = new Rectangle(0, horizon, w, band);
            if (!PxTerrain.Ready)
            {
                // 素材没读到时退回旧画法：一片草绿 + 抖动，不至于开天窗
                using (SolidBrush b = new SolidBrush(Color.FromArgb(174, 219, 148))) g.FillRectangle(b, ground);
                using (SolidBrush d = new SolidBrush(Color.FromArgb(148, 203, 118)))
                    U.PixelDither(g, new Rectangle(0, horizon, w, 10), d, 4);
                return;
            }

            // 草原带：草丛 / 花丛按列交错平铺（四张瓦片里的三张在这里用上）
            PxTerrain.DrawGround(g, ground, -34);
            // 池塘：鼠标贴上去会荡开像素波纹（视频里的水面动态改成了悬停触发）
            PxTerrain.DrawPond(g, PondRect(w, h));
            // 小树：只放在右侧，左边整条留给状态文字，别压字
            int baseY = h - 4;
            PxTerrain.DrawTree(g, (int)(w * 0.775), baseY);
            PxTerrain.DrawTree(g, (int)(w * 0.815), baseY + 2);
            PxTerrain.DrawTree(g, (int)(w * 0.855), baseY - 2);
            PxTerrain.DrawTree(g, (int)(w * 0.925), baseY + 1);
        }

        // 点阵图：'#' 按格子填主色，底部一行用暗色做出一点点体积
        static void PixelArt(Graphics g, string[] art, Rectangle box, int cell, Color main, Color shade)
        {
            for (int r = 0; r < art.Length; r++)
                for (int c = 0; c < art[r].Length; c++)
                {
                    if (art[r][c] != '#') continue;
                    bool bottom = r + 1 >= art.Length || art[r + 1][c] != '#';
                    using (SolidBrush b = new SolidBrush(bottom ? shade : main))
                        g.FillRectangle(b, box.X + c * cell, box.Y + r * cell, cell, cell);
                }
        }

        void EnsureGlow()
        {
            Rectangle b = ClientRectangle;
            if (b.Width <= 0 || b.Height <= 0) return;
            if (glowCache != null && glowSize == b.Size && !glowDirty) return;
            if (glowCache != null) glowCache.Dispose();
            glowSize = b.Size;
            glowDirty = false;
            glowCache = new Bitmap(b.Width, b.Height);
            using (Graphics cg = Graphics.FromImage(glowCache))
            {
                cg.SmoothingMode = SmoothingMode.AntiAlias;
                int w = b.Width, h = b.Height;

                // 像素风：纸底 + 4px 点阵抖动格，不铺光斑不做渐变；壁纸也允许保留但压一层抖动纹理
                if (Appearance.Pixel)
                {
                    cg.SmoothingMode = SmoothingMode.None;
                    cg.PixelOffsetMode = PixelOffsetMode.Half;
                    if (Appearance.HasWallpaper)
                    {
                        // 纱浓度 0~100 映射到 105~235 的白纱：以前只有 120~190，拖到底也看不出差
                        int pw = 105 + (int)(Appearance.WpScrim * 1.6);
                        if (pw > 230) pw = 230;
                        DrawWallpaper(cg, w, h, pw);
                        using (SolidBrush d = new SolidBrush(Color.FromArgb(30, T.PxEdge)))
                            U.PixelDither(cg, new Rectangle(0, 0, w, h), d, 8);
                    }
                    else
                    {
                        PixelScenery(cg, w, h);
                        // 极淡的斜向扫描纹，做出 CRT 的"有信号"感，但别抢文字
                        using (SolidBrush s = new SolidBrush(Color.FromArgb(10, T.PxEdge)))
                            for (int y = 0; y < h; y += 3) cg.FillRectangle(s, 0, y, w, 1);
                    }
                    return;
                }

                // 平面主题：只留一片干净的浅色竖向渐变，不铺光斑、不做玻璃（回到 v1.4.1 的味道）
                if (Appearance.Flat)
                {
                    using (LinearGradientBrush fl = new LinearGradientBrush(
                        new Rectangle(0, 0, w, Math.Max(1, h)),
                        Color.FromArgb(238, 244, 252), Color.FromArgb(250, 252, 255), LinearGradientMode.Vertical))
                        cg.FillRectangle(fl, new Rectangle(0, 0, w, h));
                    if (Appearance.HasWallpaper)
                    {
                        // 平面：纱浓度 0~100 → 175~250 的白纸厚度（原来只有 200~235，几乎拖不动）
                        int fw2 = 175 + (int)(Appearance.WpScrim * 1.6);
                        if (fw2 > 250) fw2 = 250;
                        DrawWallpaper(cg, w, h, fw2);
                    }
                    return;
                }

                using (SolidBrush br = new SolidBrush(T.FieldBase))
                    cg.FillRectangle(br, new Rectangle(0, 0, w, h));

                // 背景图/视频：先铺图，再压一层奶白纱，光斑只留一点点，文字才看得清
                if (Appearance.HasWallpaper)
                {
                    // 雾玻璃：纱浓度 0~100 撑到约 80~200，再叠一层随透明度走的 20~80；
                    // 默认档（22%/46%）落在原来看惯的 157 附近，两端才有明显差别
                    int gw = 78 + (int)(Appearance.WpScrim * 1.4) + (int)(20 + 60 * Appearance.GlassAlpha);
                    if (gw > 238) gw = 238;
                    DrawWallpaper(cg, w, h, gw);
                    U.Blob(cg, new Rectangle((int)(w * -0.06), (int)(h * -0.08), (int)(w * 0.62), (int)(h * 0.62)),
                           Color.FromArgb(58, 56, 152, 255));
                    U.Blob(cg, new Rectangle((int)(w * 0.60), (int)(h * 0.50), (int)(w * 0.60), (int)(h * 0.60)),
                           Color.FromArgb(40, 36, 200, 150));
                }
                else
                {
                    // 规则 1：玻璃背后先铺 4 团低饱和彩色柔光，真玻璃才有光可折
                    U.Blob(cg, new Rectangle((int)(w * -0.06), (int)(h * -0.08), (int)(w * 0.62), (int)(h * 0.62)),
                           Color.FromArgb(86, 56, 152, 255));
                    U.Blob(cg, new Rectangle((int)(w * 0.58), (int)(h * -0.10), (int)(w * 0.56), (int)(h * 0.56)),
                           Color.FromArgb(74, 255, 166, 108));
                    U.Blob(cg, new Rectangle((int)(w * 0.22), (int)(h * 0.52), (int)(w * 0.62), (int)(h * 0.60)),
                           Color.FromArgb(66, 36, 200, 150));
                    U.Blob(cg, new Rectangle((int)(w * 0.66), (int)(h * 0.54), (int)(w * 0.46), (int)(h * 0.52)),
                           Color.FromArgb(50, 138, 122, 248));
                }

                // 顶部一抹白光：让顶栏有"空气感"，但别把整片柔光洗成灰白
                using (LinearGradientBrush tp = new LinearGradientBrush(
                    new Rectangle(0, 0, w, Math.Max(1, (int)(h * 0.24))),
                    Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255),
                    LinearGradientMode.Vertical))
                    cg.FillRectangle(tp, new Rectangle(0, 0, w, (int)(h * 0.24)));
            }
        }

        // 背景图/视频帧按「铺满裁切」画进缓存，再压一层 wash 透明度做奶白纱
        void DrawWallpaper(Graphics cg, int w, int h, int wash)
        {
            Bitmap bmp = Appearance.WallpaperFrame;
            if (bmp == null) return;
            cg.InterpolationMode = InterpolationMode.HighQualityBicubic;
            cg.PixelOffsetMode = PixelOffsetMode.HighQuality;
            string mode = Appearance.WpMode;
            if (mode == "tile")
            {
                using (TextureBrush tb = new TextureBrush(bmp))
                {
                    tb.WrapMode = WrapMode.Tile;
                    cg.FillRectangle(tb, new Rectangle(0, 0, w, h));
                }
            }
            else if (mode == "center")
            {
                int cw = Math.Min(bmp.Width, w), ch = (int)((float)bmp.Height * cw / bmp.Width);
                if (ch > h) { ch = h; cw = (int)((float)bmp.Width * ch / bmp.Height); }
                cg.DrawImage(bmp, new Rectangle((w - cw) / 2, (h - ch) / 2, cw, ch));
            }
            else if (mode == "stretch")
            {
                cg.DrawImage(bmp, new Rectangle(0, 0, w, h));
            }
            else
            {
                // fill＝铺满裁切（默认） / fit＝整张放进窗口，两边留白
                float sw = (float)w / bmp.Width, sh = (float)h / bmp.Height;
                float s = mode == "fit" ? Math.Min(sw, sh) : Math.Max(sw, sh);
                int dw = Math.Max(1, (int)(bmp.Width * s)), dh = Math.Max(1, (int)(bmp.Height * s));
                cg.DrawImage(bmp, new Rectangle((w - dw) / 2, (h - dh) / 2, dw, dh));
            }
            using (SolidBrush washB = new SolidBrush(Color.FromArgb(wash, 246, 250, 255)))
                cg.FillRectangle(washB, new Rectangle(0, 0, w, h));
        }

        // 外观（主题/主题色/透明度/背景）一变就让缓存作废
        public void DropGlow()
        {
            glowDirty = true;
            if (IsHandleCreated) Invalidate();
        }

        // 像素风草原带高度 / 池塘位置：画背景与判鼠标共用同一套算法，不会画一个地方判另一个地方
        internal static int GroundBand(int h)
        {
            return Math.Max(46, Math.Min(70, h / 14));
        }

        internal static Rectangle PondRect(int w, int h)
        {
            int band = GroundBand(h);
            int top = h - band + 16;
            int height = Math.Max(14, h - 12 - top);
            return new Rectangle((int)(w * 0.455), top, Math.Max(90, (int)(w * 0.27)), height);
        }

        // 供子控件（圆角按钮、输入框）取用窗体真实渐变：把 inParent 区域画到 dest，角上就不会出现白块
        public bool PaintBackRect(Graphics g, Rectangle inParent, Rectangle dest)
        {
            if (inParent.Width <= 0 || inParent.Height <= 0) return false;
            if (T.ReduceTransparency)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(238, 242, 246)))
                    g.FillRectangle(br, dest);
                return true;
            }
            EnsureGlow();
            if (glowCache == null) return false;
            Rectangle src = Rectangle.Intersect(inParent, new Rectangle(0, 0, glowCache.Width, glowCache.Height));
            if (src.Width <= 0 || src.Height <= 0) return false;
            g.DrawImage(glowCache, dest, src, GraphicsUnit.Pixel);
            return true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle b = ClientRectangle;
            if (b.Width <= 0 || b.Height <= 0) return;
            if (T.ReduceTransparency)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(238, 242, 246)))
                    g.FillRectangle(br, b);
                return;
            }
            EnsureGlow();
            if (glowCache != null) g.DrawImageUnscaled(glowCache, 0, 0);
        }

        static void DrawGlow(Graphics g, Rectangle r, Color c)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (PathGradientBrush br = new PathGradientBrush(p))
                {
                    br.CenterColor = c;
                    br.SurroundColors = new Color[] { Color.FromArgb(0, c.R, c.G, c.B) };
                    br.FocusScales = new PointF(0.15f, 0.15f);
                    g.FillPath(br, p);
                }
            }
        }
    }

    // ==================== 像素地形瓦片（照视频做法：4 张无缝小图 + 平铺算法） ====================
    // 四张图：草丛 / 花丛 / 水面 / 小树。平铺时"偶数块正向、奇数块镜像"交替，
    // 接缝处像素天然连上，既不用羽化也不用再生成大图（视频里 Image Quilting 的落地版）。
    internal static class PxTerrain
    {
        public static Bitmap Grass, Flower, Water, Tree;
        static bool tried;
        static readonly Dictionary<int, Bitmap> mirrored = new Dictionary<int, Bitmap>();

        static void Ensure()
        {
            if (tried) return;
            tried = true;
            Grass = Load("grass128");
            Flower = Load("flower128");
            Water = Load("water128");
            Tree = Load("tree");
        }

        public static bool Ready { get { Ensure(); return Grass != null && Water != null && Tree != null; } }

        static Bitmap Load(string name)
        {
            try
            {
                using (Stream s = typeof(PxTerrain).Assembly.GetManifestResourceStream("cg_" + name + ".png"))
                {
                    if (s == null) return null;
                    using (Image img = Image.FromStream(s)) return new Bitmap(img);
                }
            }
            catch { return null; }
        }

        static Bitmap Mirror(Bitmap src, bool fx, bool fy)
        {
            int key = (fx ? 1 : 0) | (fy ? 2 : 0);
            Bitmap b;
            if (mirrored.TryGetValue(key, out b) && b != null && b.Width == src.Width) return b;
            b = new Bitmap(src.Width, src.Height);
            using (Graphics g = Graphics.FromImage(b))
            {
                if (fx) g.ScaleTransform(-1f, 1f);
                if (fy) g.ScaleTransform(1f, -1f);
                g.DrawImage(src, new Rectangle(fx ? -src.Width : 0, fy ? -src.Height : 0, src.Width, src.Height));
            }
            if (mirrored.ContainsKey(key))
            {
                Bitmap old = mirrored[key];
                if (old != null) old.Dispose();
                mirrored[key] = b;
            }
            else mirrored[key] = b;
            return b;
        }

        public static void Tile(Graphics g, Bitmap src, Rectangle area, int ox, int oy)
        {
            if (src == null || area.Width <= 0 || area.Height <= 0) return;
            int tw = src.Width, th = src.Height;
            int sx = area.X - ((((area.X + ox) % tw) + tw) % tw);
            int sy = area.Y - ((((area.Y + oy) % th) + th) % th);
            GraphicsState st = g.Save();
            g.SetClip(area, CombineMode.Intersect);
            int ry = 0;
            for (int y = sy; y < area.Bottom; y += th, ry++)
            {
                int rx = 0;
                for (int x = sx; x < area.Right; x += tw, rx++)
                {
                    bool fx = (rx & 1) == 1, fy = (ry & 1) == 1;
                    g.DrawImage((fx || fy) ? Mirror(src, fx, fy) : src, new Rectangle(x, y, tw, th));
                }
            }
            g.Restore(st);
        }

        // 草原带：草丛打底，花只零星点几朵（不再整列换成花丛瓦片，那是"集中花"的来源）
        public static void DrawGround(Graphics g, Rectangle band, int oy)
        {
            Ensure();
            if (Grass == null) return;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 202, 124))) g.FillRectangle(b, band);
            int tw = Grass.Width;
            int startX = band.X - ((((band.X) % tw) + tw) % tw);
            for (int x = startX; x < band.Right; x += tw)
                Tile(g, Grass, new Rectangle(x, band.Y, tw, band.Height), 0, oy);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(104, 160, 90)))
                g.FillRectangle(b, band.X, band.Y, band.Width, 2);
            using (SolidBrush d = new SolidBrush(Color.FromArgb(124, 178, 104)))
                U.PixelDither(g, new Rectangle(band.X, band.Y + 2, band.Width, 6), d, 4);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(58, 108, 74)))
                g.FillRectangle(b, band.X, band.Bottom - 4, band.Width, 4);
            SparseFlowers(g, band);
        }

        // 零星小花：每 96px 才考虑一朵，位置由 x 的散列定，抖动过草面不会排成行；
        // 每朵只有 1px 花心 + 4 瓣 + 2px 花茎，撒在草里像野花，不会聚成一片色块
        static readonly Color[] PetalCols = new Color[] {
            Color.FromArgb(255, 246, 214), Color.FromArgb(255, 214, 232),
            Color.FromArgb(226, 240, 255), Color.FromArgb(255, 236, 170) };

        static void SparseFlowers(Graphics g, Rectangle band)
        {
            if (band.Width <= 0 || band.Height < 18) return;
            int top = band.Y + 8, bottom = band.Bottom - 8;
            if (bottom <= top) return;
            for (int x = band.X; x < band.Right; x += 96)
            {
                int h1 = (x * 37 + 11) & 1023;
                int fx = x + 16 + (h1 % 56);
                if (fx + 6 >= band.Right) continue;
                int fy = top + ((h1 * 7 + 23) % Math.Max(1, bottom - top));
                Color c = PetalCols[(h1 >> 3) % PetalCols.Length];
                using (SolidBrush st = new SolidBrush(Color.FromArgb(52, 132, 74)))
                    g.FillRectangle(st, fx + 2, fy + 2, 1, 3);          // 花茎
                using (SolidBrush p = new SolidBrush(c))
                {
                    g.FillRectangle(p, fx + 1, fy, 3, 1);              // 上瓣
                    g.FillRectangle(p, fx, fy + 1, 5, 1);              // 中瓣
                    g.FillRectangle(p, fx + 1, fy + 2, 3, 1);          // 下瓣
                }
                using (SolidBrush core = new SolidBrush(Color.FromArgb(255, 208, 92)))
                    g.FillRectangle(core, fx + 2, fy + 1, 1, 1);       // 花心
            }
        }

        // 池塘：2px 深墨绿岸线 + 亮水线 + 两撮芦草，水块镜像平铺；不要奶油边，否则像浴缸
        public static void DrawPond(Graphics g, Rectangle r)
        {
            Ensure();
            if (Water == null || r.Width <= 10 || r.Height <= 8) return;
            using (GraphicsPath p = PixelRound(r, 8))
            using (SolidBrush rim = new SolidBrush(Color.FromArgb(36, 78, 52)))
                g.FillPath(rim, p);
            Rectangle water = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
            if (water.Width <= 0 || water.Height <= 0) return;
            Tile(g, Water, water, 0, 0);
            // 水纹只留两笔：上沿 2px 亮水线 + 一小段反光。之前三撮断线太密，看着像水面在起皱
            using (SolidBrush b = new SolidBrush(Color.FromArgb(104, 226, 250, 255)))
                g.FillRectangle(b, water.X + 10, water.Y + 1, Math.Max(0, (int)(water.Width * 0.55)), 2);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(130, 236, 254, 255)))
                g.FillRectangle(b, water.X + water.Width / 2, water.Y + 7, 10, 2);
            // 岸边芦草：两侧各三根 2px 竖线，把池塘"钉"在草里
            using (SolidBrush b = new SolidBrush(Color.FromArgb(74, 132, 62)))
            {
                g.FillRectangle(b, r.X + 2, r.Y - 6, 2, 7);
                g.FillRectangle(b, r.X + 7, r.Y - 9, 2, 10);
                g.FillRectangle(b, r.Right - 9, r.Y - 8, 2, 9);
                g.FillRectangle(b, r.Right - 4, r.Y - 5, 2, 6);
            }
        }

        public static void DrawTree(Graphics g, int x, int baseY)
        {
            Ensure();
            if (Tree == null) return;
            g.DrawImageUnscaled(Tree, x, baseY - Tree.Height);
        }

        static GraphicsPath PixelRound(Rectangle r, int step)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(new Point[] {
                new Point(r.X + step, r.Y), new Point(r.Right - step, r.Y),
                new Point(r.Right, r.Y + step), new Point(r.Right, r.Bottom - step),
                new Point(r.Right - step, r.Bottom), new Point(r.X + step, r.Bottom),
                new Point(r.X, r.Bottom - step), new Point(r.X, r.Y + step) });
            return p;
        }
    }

    // ==================== 卡片（液态玻璃板） ====================
    public class Card : Panel
    {
        public int Radius = T.ROuter;
        public bool Shadow = false;
        public bool Borderless = false;
        public bool Frosted = false;
        public Color Backing = T.Card;
        public Color CausticTint = T.CausticBlue;
        public Color Stripe = Color.Empty;   // 像素风卡顶彩条（各页/各卡不同色）
        public Action<Graphics, Card> Content;

        // 规则 6：0.20s 原位缩放 + 零重影。内容先画进离屏位图，再整体缩放/淡入，
        // 旧内容从不与新内容同屏叠加，所以永远不会出重影。
        public float ContentAlpha = 1f;
        public float ContentScale = 1f;

        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        Bitmap back;
        Size backSize = Size.Empty;

        // 卡片背景（柔光 + 玻璃）只渲染一次缓存，子控件铺底时直接裁块贴，不重复算渐变
        public void DropBack()
        {
            if (back != null) { back.Dispose(); back = null; }
            backSize = Size.Empty;
            Invalidate();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            DropBack();
        }

        protected override void Dispose(bool d)
        {
            if (back != null) { back.Dispose(); back = null; }
            base.Dispose(d);
        }

        void EnsureBack()
        {
            if (Width <= 0 || Height <= 0) return;
            if (back != null && backSize == Size) return;
            if (back != null) back.Dispose();
            backSize = Size;
            back = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            using (Graphics cg = Graphics.FromImage(back))
            {
                cg.SmoothingMode = SmoothingMode.AntiAlias;
                GlowForm gf = Parent as GlowForm;
                bool sampled = gf != null && gf.PaintBackRect(cg, Bounds, new Rectangle(0, 0, Width, Height));
                if (!sampled)
                    using (SolidBrush b = new SolidBrush(T.FieldBase))
                        cg.FillRectangle(b, new Rectangle(0, 0, Width, Height));
                if (Borderless)
                {
                    U.Fill(cg, new Rectangle(0, 0, Width, Height), Radius, Backing);
                }
                else if (Appearance.Pixel)
                {
                    // 像素风卡片：硬偏移影 + 实色面 + 1px 深边 + 左上白棱、右下暗棱
                    cg.SmoothingMode = SmoothingMode.None;
                    Rectangle pr = new Rectangle(0, 0, Math.Max(4, Width - 4), Math.Max(4, Height - 4));
                    if (Shadow) U.Shadow(cg, pr, Radius, 2);
                    using (SolidBrush pb = new SolidBrush(T.PxCard))
                        cg.FillRectangle(pb, pr);
                    using (SolidBrush d = new SolidBrush(Color.FromArgb(22, T.PxEdge)))
                        U.PixelDither(cg, new Rectangle(2, 2, Math.Max(0, Width - 5), Math.Max(0, Height - 5)), d, 6);
                    U.GlassSurface(cg, pr, Radius, 1f);
                    if (Stripe != Color.Empty)
                    {
                        // 卡顶 4px 彩条 + 右端一颗 8px 方块，像素卡带的味道，给整张卡定个色相
                        using (SolidBrush sb = new SolidBrush(Stripe))
                        {
                            cg.FillRectangle(sb, new Rectangle(2, 1, Math.Max(0, pr.Width - 4), 4));
                            cg.FillRectangle(sb, new Rectangle(pr.Width - 12, 1, 8, 4));
                        }
                    }
                }
                else if (Appearance.Flat)
                {
                    // 平面主题：一块干净的浅色板 + 1px 冷边 + 极浅同色影，不做折射与高光
                    if (Shadow) U.Shadow(cg, new Rectangle(2, 2, Math.Max(1, Width - 4), Math.Max(1, Height - 4)), Radius, 2);
                    // 透明度 30%~100% 撑到 160~255 的板底：原来 198~255，拖到底也像没变
                    int a = (int)(160 + 95 * Appearance.GlassAlpha);
                    using (GraphicsPath fp = U.Round(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
                    using (SolidBrush fb = new SolidBrush(Color.FromArgb(a, Backing)))
                        cg.FillPath(fb, fp);
                    U.Stroke(cg, new Rectangle(0, 0, Width - 1, Height - 1), Radius, T.Border, 1f);
                }
                else
                {
                    if (Shadow) U.Caustic(cg, new Rectangle(3, 3, Width - 6, Height - 6), Radius, CausticTint, 6);
                    // 0.30~1.0：低透明度真的是"一块薄玻璃"，拖到右端才是厚白玻璃（原来 0.52~1.0 太窄）
                    U.GlassSurface(cg, new Rectangle(0, 0, Width - 1, Height - 1), Radius,
                                   0.30f + 0.70f * Appearance.GlassAlpha);
                }
            }
        }

        // 把本卡背景的某一小块贴到 g 上（子控件铺底用），dest 是控件坐标，src 是卡片坐标
        public bool BlitBack(Graphics g, Rectangle dest, Rectangle src)
        {
            EnsureBack();
            if (back == null) return false;
            Rectangle inter = Rectangle.Intersect(src, new Rectangle(0, 0, back.Width, back.Height));
            if (inter.Width <= 0 || inter.Height <= 0) return false;
            Rectangle d = new Rectangle(dest.X + (inter.X - src.X), dest.Y + (inter.Y - src.Y),
                                        inter.Width, inter.Height);
            g.DrawImage(back, d, inter.X, inter.Y, inter.Width, inter.Height, GraphicsUnit.Pixel);
            return true;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            EnsureBack();
            if (back != null) g.DrawImage(back, 0, 0);
            if (Content == null) return;

            bool plain = ContentAlpha > 0.995f && Math.Abs(ContentScale - 1f) < 0.004f;
            if (plain) { Content(g, this); return; }

            using (Bitmap buf = new Bitmap(Math.Max(1, Width), Math.Max(1, Height), PixelFormat.Format32bppPArgb))
            {
                using (Graphics cg = Graphics.FromImage(buf))
                {
                    cg.SmoothingMode = SmoothingMode.AntiAlias;
                    cg.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    try { Content(cg, this); } catch { }
                }
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = Math.Max(0f, Math.Min(1f, ContentAlpha));
                    ia.SetColorMatrix(cm);
                    float s = ContentScale;
                    float cx = Width * 0.5f, cy = Height * 0.42f;
                    g.TranslateTransform(cx, cy);
                    g.ScaleTransform(s, s);
                    g.TranslateTransform(-cx, -cy);
                    g.DrawImage(buf, new Rectangle(0, 0, buf.Width, buf.Height),
                        0, 0, buf.Width, buf.Height, GraphicsUnit.Pixel, ia);
                    g.ResetTransform();
                }
            }
        }
    }

    // ==================== 扁平按钮 ====================
    public class FlatBtn : Control, IAnim
    {
        bool primary, hot, down, quiet, danger;
        float hv;
        int radius = 11;
        int mx = -100, my = -100;

        public FlatBtn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            T.Bind(this, 9.5f, false);
            Height = 34;
            Anim.Add(this);
        }

        public Color Backing = T.Card;
        public Color Tint = Color.Empty;      // 非空：用这个浅色替代默认白底（做成淡蓝胶囊）
        public Color TintHot = Color.Empty;   // 悬停时更深的一档，配合 hv 连续过渡
        public Color TintText = Color.Empty;  // 文字基础色
        public bool Primary { get { return primary; } set { primary = value; Invalidate(); } }
        public bool Quiet { get { return quiet; } set { quiet = value; Invalidate(); } }
        public bool Danger { get { return danger; } set { danger = value; Invalidate(); } }
        public int Radius
        {
            get { return radius; }
            set { radius = value; Invalidate(); }
        }
        public bool Busy { get { return Math.Abs((hot ? 1f : 0f) - hv) > 0.02f; } }

        protected override void Dispose(bool d) { Anim.Remove(this); base.Dispose(d); }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; mx = my = -100; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            mx = e.X; my = e.Y;
            if (hot && !quiet && !T.ReduceTransparency) Invalidate();
            base.OnMouseMove(e);
        }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        // 像素风按钮：硬边直角 + 硬偏移投影 + steps(4) 的 4 档悬停，按下时整块下沉吃掉投影
        void PixelPaint(Graphics g, float t)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            U.BackFromParent(g, this, Backing);
            float tq = (float)Math.Floor(Math.Max(0f, Math.Min(1f, t)) * 4f) / 4f;   // 量化成帧，不做缓动
            int drop = down ? 3 : 0;
            Rectangle r = new Rectangle(drop, drop, Width - 1 - drop, Height - 1 - drop);

            Color face;
            // 像素风按钮该是色块，不是灰白片：同一排按钮吃同一块主题实色，不再只亮一颗
            if (danger) face = U.Mix(Color.FromArgb(255, 236, 242), T.Danger, 0.34f + 0.30f * tq);
            else if (quiet) face = U.Mix(T.PxCard, T.Accent, 0.30f + 0.10f * tq);
            else face = U.Mix(T.PxCard, T.Accent, 0.74f + 0.12f * tq);

            if (!down)
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(60, T.PxEdge)))
                    g.FillRectangle(sb, new Rectangle(r.X + 3, r.Y + 3, r.Width, r.Height));
            using (SolidBrush fb = new SolidBrush(face))
                g.FillRectangle(fb, r);
            using (SolidBrush bs = new SolidBrush(U.Mix(face, T.PxEdge, 0.22f)))
                g.FillRectangle(bs, new Rectangle(r.X + 1, r.Bottom - 3, Math.Max(1, r.Width - 2), 2));
            using (Pen edge = new Pen(T.PxEdge, 1f))
                g.DrawRectangle(edge, r);
            using (Pen hi = new Pen(Color.FromArgb(220, T.PxHighlight), 1f))
            {
                g.DrawLine(hi, r.X + 1, r.Y + 1, r.Right - 2, r.Y + 1);
                g.DrawLine(hi, r.X + 1, r.Y + 1, r.X + 1, r.Bottom - 2);
            }
            using (Pen lo = new Pen(Color.FromArgb(96, T.PxEdgeSoft), 1f))
            {
                g.DrawLine(lo, r.X + 1, r.Bottom - 2, r.Right - 2, r.Bottom - 2);
                g.DrawLine(lo, r.Right - 2, r.Y + 1, r.Right - 2, r.Bottom - 2);
            }
            if (hot && !down && !quiet)
                using (SolidBrush d = new SolidBrush(Color.FromArgb(26, T.PxEdge)))
                    U.PixelDither(g, new Rectangle(r.X + 2, r.Y + 2, Math.Max(0, r.Width - 3), Math.Max(0, r.Height - 3)), d, 4);

            Color fg = danger ? Color.FromArgb(158, 12, 48) : Color.FromArgb(18, 20, 32);
            Rectangle tr = new Rectangle(r.X + 6, r.Y + (down ? 1 : 0), Math.Max(1, r.Width - 12), Math.Max(1, r.Height));
            U.TextCenter(g, Text, Font, fg, tr);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 弹过窗口（比如扫描程序）回来，鼠标其实已经不在按钮上，但 MouseLeave 收不到，
            // 按钮会一直亮着像被选中。每帧自己核一遍指针位置，不在就立刻退掉悬停态。
            if (hot && !ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                hot = false; down = false; mx = my = -100;
            }
            hv = U.Approach(hv, hot ? 1f : 0f, 0.2f);
            float t = U.Ease(hv);
            Graphics g = e.Graphics;
            if (Appearance.Pixel) { PixelPaint(g, t); return; }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            U.BackFromParent(g, this, Backing);
            int lift = hot ? 0 : 1;
            Rectangle r = new Rectangle(0, lift, Width - 1, Height - 1 - lift);

            Color bg;
            // 平面主题的白卡上没有柔光托底，浅色按钮会糊成一片，所以两套底色分开给
            bool flat = Appearance.Flat;
            Color flatT0 = U.Mix(Color.White, T.Accent, 0.10f);
            Color flatT1 = U.Mix(Color.White, T.Accent, 0.22f);
            if (quiet)
            {
                // 次要按钮也只是深浅差一点点，不能整颗发白：一样吃主题色，只是更浅
                Color b0 = Tint.IsEmpty ? (flat ? flatT0 : U.Mix(Color.White, T.Accent, 0.09f)) : Tint;
                Color b1 = Tint.IsEmpty ? (flat ? flatT1 : U.Mix(Color.White, T.Accent, 0.19f))
                                        : (TintHot.IsEmpty ? U.Mix(b0, T.Accent, 0.18f) : TintHot);
                bg = U.Mix(b0, b1, t);
            }
            else
            {
                // 一排按钮只该有一种长相：主次靠位置和文案区分，不靠「只有一颗吃到主题色」
                Color b0 = Tint.IsEmpty ? (flat ? flatT0 : U.Mix(Color.White, T.Accent, 0.13f)) : Tint;
                Color b1 = TintHot.IsEmpty ? (flat ? flatT1 : U.Mix(Color.White, T.Accent, 0.26f)) : TintHot;
                bg = U.Mix(b0, b1, t);
            }
            if (down) bg = U.Mix(bg, T.Border, 0.34f);
            // 平面主题统一走一条冷蓝底，避免有的按钮白得看不见、有的偏紫，看起来像没做完
            if (flat && !quiet && !danger) bg = U.Mix(Color.White, T.Accent, 0.13f + 0.10f * t);

            Color fg;
            if (quiet) fg = U.Mix(TintText.IsEmpty ? T.AccentDeep : TintText, T.Accent, t * 0.5f);
            else if (TintText.IsEmpty) fg = U.Mix(T.AccentDeep, T.Accent, t * 0.30f);
            else fg = U.Mix(TintText, T.AccentDeep, t);
            if (danger && hot) fg = T.Danger;
            int textDy = (down && !quiet) ? 1 : 0;

            // 同色焦散彩影：主按钮透蓝、安静按钮透灰蓝，不用死灰阴影。
            // 注意要往里缩 2px，否则外扩的光晕会被控件矩形裁出一条直边（看起来就像"四角发灰"）
            Color caustic = danger && hot ? T.Danger : (quiet ? T.CausticViolet : T.CausticBlue);
            Rectangle cr = new Rectangle(r.X + 2, r.Y + 2, Math.Max(4, r.Width - 4), Math.Max(4, r.Height - 4));
            U.Caustic(g, cr, radius, caustic, quiet ? 2 : (down ? 2 : 3));

            using (GraphicsPath gp = U.Round(r, radius))
            {
                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    U.Mix(bg, Color.White, 0.46f), U.Mix(bg, T.Border, 0.06f), LinearGradientMode.Vertical))
                    g.FillPath(fill, gp);

                // 指针追光：小范围冷白光，跟手但不糊
                if (t > 0.03f && !T.ReduceTransparency)
                {
                    g.SetClip(gp);
                    using (GraphicsPath cp = new GraphicsPath())
                    {
                        cp.AddEllipse(mx - 44, my - 44, 88, 88);
                        using (PathGradientBrush pb = new PathGradientBrush(cp))
                        {
                            int a = (int)((primary ? 46 : 62) * t);
                            pb.CenterColor = Color.FromArgb(a, primary ? 190 : 210, primary ? 226 : 232, 255);
                            pb.SurroundColors = new Color[] { Color.FromArgb(0, 200, 226, 255) };
                            g.FillPath(pb, cp);
                        }
                    }
                    g.ResetClip();
                }

                // 顶左 1.4px 镜面亮棱：左上纯白 → 右下几乎消失（收得很淡，避免底边出现灰线）
                using (LinearGradientBrush lg = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    Color.FromArgb(235, 255, 255, 255), Color.FromArgb(26, 152, 178, 214),
                    LinearGradientMode.ForwardDiagonal))
                using (Pen pen = new Pen(lg, 1.2f))
                    g.DrawPath(pen, gp);
            }
            U.TextCenter(g, Text, Font, fg, new Rectangle(6, textDy + lift, Width - 12, Height - lift));
        }
    }

    // ==================== 开关 ====================
    public class Toggle : Control, IAnim
    {
        bool on, hot;
        float pos, vel;

        public event EventHandler CheckedChanged;

        public Toggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(44, 26);
            Anim.Add(this);
        }

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                if (!IsHandleCreated) { pos = value ? 1f : 0f; vel = 0f; }
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public bool Busy { get { return Math.Abs((on ? 1f : 0f) - pos) > 0.012f || Math.Abs(vel) > 0.04f; } }

        protected override void Dispose(bool d) { Anim.Remove(this); base.Dispose(d); }
        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        // 平滑滑动：临界阻尼（不来回弹），速度只用来做很轻的水滴形变
        void Step()
        {
            float target = on ? 1f : 0f;
            const float dt = 0.032f, k = 300f;
            float c = 2f * (float)Math.Sqrt(k) * 1.02f;   // 略过阻尼，保证绝不震荡
            float acc = -k * (pos - target) - c * vel;
            vel += acc * dt;
            pos += vel * dt;
            if (pos < 0f) { pos = 0f; if (vel < 0f) vel = 0f; }
            if (pos > 1f) { pos = 1f; if (vel > 0f) vel = 0f; }
            if (Math.Abs(pos - target) < 0.001f && Math.Abs(vel) < 0.02f) { pos = target; vel = 0f; }
        }

        // 像素风开关：方轨道 + 方块滑块，pos 按 1/4 帧落位（steps，不做弹簧）
        void PixelPaint(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int h = Height, w = Width;
            U.BackFromParent(g, this, T.PxCard);
            float p = Math.Max(0f, Math.Min(1f, pos));
            p = (float)Math.Round(p * 4f) / 4f;
            Rectangle track = new Rectangle(0, Math.Max(0, (h - 18) / 2), w - 1, 18);
            Color fill = p >= 0.5f ? T.Accent : T.PxWell;
            using (SolidBrush b = new SolidBrush(fill))
                g.FillRectangle(b, track);
            using (Pen pen = new Pen(T.PxEdge, 1f))
                g.DrawRectangle(pen, track);
            if (p >= 0.5f)
            {
                using (Pen hl = new Pen(Color.FromArgb(180, T.PxHighlight), 1f))
                    g.DrawLine(hl, track.X + 1, track.Y + 1, track.Right - 1, track.Y + 1);
            }
            int knob = 14;
            int travel = track.Width - 4 - knob;
            int kx = track.X + 2 + (int)Math.Round(travel * p);
            Rectangle kr = new Rectangle(kx, track.Y + 2, knob, knob);
            using (SolidBrush kb = new SolidBrush(T.PxCard))
                g.FillRectangle(kb, kr);
            using (Pen kp = new Pen(T.PxEdge, 1f))
                g.DrawRectangle(kp, kr);
            using (Pen kh = new Pen(Color.FromArgb(235, T.PxHighlight), 1f))
                g.DrawLine(kh, kr.X + 1, kr.Y + 1, kr.Right - 1, kr.Y + 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Step();
            Graphics g = e.Graphics;
            if (Appearance.Pixel) { PixelPaint(g); return; }
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int h = Height, w = Width;
            U.BackFromParent(g, this, T.Card);
            int ty = h / 2, th = Math.Max(12, h - 6), trackH = th;
            Rectangle track = new Rectangle(0, (h - trackH) / 2, w - 1, trackH - 1);
            float p = Math.Max(0f, Math.Min(1f, pos));

            Color off = hot ? Color.FromArgb(206, 216, 229) : Color.FromArgb(218, 226, 235);
            Color onC = T.Green;
            // 开启时轨道外一层同色彩光，像液体在发光
            if (p > 0.05f && !T.ReduceTransparency)
                U.Blob(g, new Rectangle(-8, -6, w + 14, h + 12), Color.FromArgb((int)(52 * p), 16, 185, 129));
            using (GraphicsPath tp = U.Round(track, track.Height / 2))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(track.X, track.Y, Math.Max(1, track.Width), Math.Max(1, track.Height)),
                    U.Mix(off, onC, p), U.Mix(Color.FromArgb(198, 208, 220), T.GreenDeep, p), LinearGradientMode.Vertical))
                    g.FillPath(lb, tp);
                // 顶部 1px 内阴影：轨道有"凹槽"厚度，不是一块平色
                g.SetClip(tp);
                using (LinearGradientBrush inTop = new LinearGradientBrush(
                    new Rectangle(track.X, track.Y, Math.Max(1, track.Width), 10),
                    Color.FromArgb(40, 32, 60, 96), Color.FromArgb(0, 32, 60, 96), LinearGradientMode.Vertical))
                    g.FillRectangle(inTop, new Rectangle(track.X, track.Y, track.Width, 10));
                g.ResetClip();
                using (Pen rim = new Pen(Color.FromArgb(46, 255, 255, 255), 1f))
                    g.DrawPath(rim, tp);
            }

            int knob = track.Height - 4;
            float stretch = 1f + Math.Min(0.10f, Math.Abs(vel) * 0.030f);
            float squash = 1f / (float)Math.Sqrt(stretch);
            float kw = knob * stretch, kh = knob * squash;
            float travel = track.Width - 4 - knob;
            float kcx = 2 + knob / 2f + travel * p;

            RectangleF kr = new RectangleF(kcx - kw / 2f, ty - kh / 2f, kw, kh);
            // 落影：偏下偏右一点点，玻璃珠才有重量
            using (GraphicsPath sp = new GraphicsPath())
            {
                sp.AddEllipse(kr.X + 0.6f, kr.Y + 1.6f, kr.Width, kr.Height);
                using (PathGradientBrush sh = new PathGradientBrush(sp))
                {
                    sh.CenterColor = Color.FromArgb(46, 26, 46, 78);
                    sh.SurroundColors = new Color[] { Color.FromArgb(0, 26, 46, 78) };
                    g.FillPath(sh, sp);
                }
            }
            using (GraphicsPath kp = new GraphicsPath())
            {
                kp.AddEllipse(kr);
                using (PathGradientBrush kb = new PathGradientBrush(kp))
                {
                    kb.CenterColor = Color.White;
                    kb.SurroundColors = new Color[] { Color.FromArgb(255, 226, 235, 245) };
                    kb.FocusScales = new PointF(0.34f, 0.30f);
                    g.FillPath(kb, kp);
                }
                // 顶部玻璃高光
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddEllipse(kr.X + kr.Width * 0.20f, kr.Y + kr.Height * 0.10f,
                                  kr.Width * 0.60f, kr.Height * 0.40f);
                    using (PathGradientBrush hb = new PathGradientBrush(hp))
                    {
                        hb.CenterColor = Color.FromArgb(230, 255, 255, 255);
                        hb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(hb, hp);
                    }
                }
            }
        }
    }

    // ==================== 输入框 ====================
    public class Field : Panel
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        readonly TextBox box;
        readonly bool multiline;
        string placeholder = "";
        bool focused;

        public event EventHandler ValueChanged;

        public Field(bool isMultiline, int h)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = h;
            multiline = isMultiline;

            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.Font = T.F(9.5f, false);
            T.Bind(box, 9.5f, false);
            box.BackColor = T.Field;
            box.ForeColor = T.Ink;
            box.Multiline = isMultiline;
            if (isMultiline) box.ScrollBars = ScrollBars.None;
            box.TextChanged += delegate { if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); };
            box.GotFocus += delegate { focused = true; box.BackColor = T.FieldFocus; Invalidate(); };
            box.LostFocus += delegate { focused = false; box.BackColor = T.Field; Invalidate(); };
            Controls.Add(box);
            Resize += delegate { LayoutBox(); };
            LayoutBox();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!multiline && !string.IsNullOrEmpty(placeholder) && box.IsHandleCreated)
                SendMessage(box.Handle, 0x1501, (IntPtr)1, placeholder);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width > 0 && Height > 0)
            {
            }
        }

        void LayoutBox()
        {
            if (multiline) box.SetBounds(14, 10, Width - 28, Height - 20);
            else box.SetBounds(14, (Height - box.PreferredHeight) / 2 + 1, Width - 28, box.PreferredHeight);
        }

        public string Placeholder
        {
            get { return placeholder; }
            set
            {
                placeholder = value == null ? "" : value;
                if (!multiline && box.IsHandleCreated && placeholder.Length > 0)
                    SendMessage(box.Handle, 0x1501, (IntPtr)1, placeholder);
            }
        }

        public TextBox Box { get { return box; } }

        public string Value
        {
            get { return box.Text; }
            set { box.Text = value == null ? "" : value; }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // 输入框是唯一带真实 TextBox 的控件：TextBox 自己刷底色，主题一换必须立刻同步，
            // 否则从像素风切回雾玻璃/平面时它还留着像素风的纸白底，打字时先闪一段白底。
            Color wantFace = Appearance.Pixel ? T.PxCard : (focused ? T.FieldFocus : T.Field);
            if (box.BackColor != wantFace) box.BackColor = wantFace;
            if (Appearance.Pixel)
            {
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                U.BackFromParent(g, this, T.PxCard);
                Rectangle fr = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SolidBrush fb = new SolidBrush(T.PxCard))
                    g.FillRectangle(fb, fr);
                using (Pen pen = new Pen(focused ? T.Accent : T.PxEdge, focused ? 2f : 1f))
                    g.DrawRectangle(pen, fr);
                using (Pen top = new Pen(Color.FromArgb(110, T.PxEdge), 1f))
                    g.DrawLine(top, fr.X + 1, fr.Y + 1, fr.Right - 1, fr.Y + 1);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // 玻璃上的凹槽式输入框：面比卡片低一档冷色，靠上沿内阴影 + 下沿 1px 亮边交代"凹进去"，
            // 不描灰边、不硬切白角（TextBox 是不透明控件，面色必须和 TextBox.BackColor 完全一致）
            U.BackFromParent(g, this, T.CardDetail);
            Color face = focused ? T.FieldFocus : T.Field;
            U.Fill(g, new Rectangle(0, 0, Width, Height), 9, face);
            using (Pen top = new Pen(Color.FromArgb(focused ? 20 : 34, 68, 100, 142), 1f))
            using (Pen bot = new Pen(Color.FromArgb(focused ? 120 : 150, 255, 255, 255), 1f))
            {
                g.DrawLine(top, 12, 1, Width - 12, 1);
                g.DrawLine(bot, 12, Height - 2, Width - 12, Height - 2);
            }
            if (focused)
                U.Stroke(g, new Rectangle(1, 1, Width - 2, Height - 2), 8, T.Accent, 2f);
        }
    }

    // ==================== 列表行 ====================
    public class GuardRow
    {
        public string Title = "";
        public string Sub = "";
        public string Badge = "";
        public Color BadgeFg = T.Muted;
        public Color BadgeBg = T.Chip;
        public bool Checked = true;
        public bool Picked;
        public bool Dim;
        public Bitmap Icon;
        public object Tag;
    }

    // ==================== 自绘列表 ====================
    public class GuardList : Control, IAnim
    {
        public readonly List<GuardRow> Rows = new List<GuardRow>();
        public int SelectedIndex = -1;
        public bool ShowCheck = true;
        // 扫描窗口里整行可勾选（点哪里都算），主列表仍只认左侧圆圈
        public bool ClickRowToggles = false;
        public bool PlusMode = false;
        public int RowHeight = 58;
        // 同心圆角：列表是卡片内层，取 T.RInner；所有行填充都裁进这个圆角，
        // 否则首/末行的悬停底色会在四个角上露出直角（扫描窗口"边角没处理干净"就是这个）
        public int Radius = T.RInner;
        public string EmptyTitle = "还没有规则";
        public string EmptySub = "";

        // 长按拖动排序：按住 320ms 后进入拖动，松手把 from 行移到 to 行的位置
        public bool AllowDrag = false;
        public event Action<int, int> ReorderRequested;

        public event EventHandler SelectionChanged;
        public event EventHandler CheckChanged;
        public event EventHandler PickedChanged;
        public Action<int> RowMenu;

        public int PickedCount()
        {
            int n = 0;
            foreach (GuardRow r in Rows) if (r.Picked) n++;
            return n;
        }

        public void ClearPicked()
        {
            foreach (GuardRow r in Rows) r.Picked = false;
            Invalidate();
            if (PickedChanged != null) PickedChanged(this, EventArgs.Empty);
        }

        int hover = -1;
        int scroll;

        // ===== 拖动排序状态 =====
        Timer holdTimer;            // 长按计时器
        bool pressed;               // 左键按在行上
        bool dragArmed;             // 按够 0.05s，等手指真的上下动才抬行
        Point pressPt;              // 按下的位置
        int pressIndex = -1;
        int dragIndex = -1;         // 正在拖的行
        int dropIndex = -1;         // 松手会落到的位置
        int grabDy;                 // 按住点相对行顶的偏移
        int dragY;                  // 拖动行当前 Y
        float[] disp = new float[0];// 每行的位移动画（当前）
        float[] tgt = new float[0]; // 每行的位移动画（目标）
        // 进场错峰（Stagger）：行不是一起冒出来，从上到下各迟 26ms 滑入 10px
        float[] enter = new float[0];
        float enterClock;
        bool enterRun;

        public void PlayEnter()
        {
            enter = new float[Rows.Count];
            for (int i = 0; i < enter.Length; i++) enter[i] = T.ReduceMotion ? 1f : 0f;
            enterClock = 0f;
            enterRun = !T.ReduceMotion && Rows.Count > 0;
            Invalidate();
        }

        public bool Busy
        {
            get
            {
                if (dragIndex >= 0 || enterRun) return true;
                for (int i = 0; i < disp.Length && i < tgt.Length; i++)
                    if (Math.Abs(disp[i] - tgt[i]) > 0.4f) return true;
                return false;
            }
        }

        // 行序变化后清掉动画残留，避免新行带着旧位移进场
        public void ResetMotion()
        {
            dragIndex = -1; dropIndex = -1; pressIndex = -1; pressed = false;
            if (holdTimer != null) { holdTimer.Stop(); }
            disp = new float[Rows.Count];
            tgt = new float[Rows.Count];
            enter = new float[Rows.Count];
            for (int i = 0; i < enter.Length; i++) enter[i] = 1f;
            enterRun = false;
            Cursor = Cursors.Default;
        }

        void EnsureMotion()
        {
            if (disp.Length != Rows.Count)
            {
                float[] d = new float[Rows.Count];
                float[] t = new float[Rows.Count];
                for (int i = 0; i < d.Length; i++)
                {
                    d[i] = i < disp.Length ? disp[i] : 0f;
                    t[i] = 0f;
                }
                disp = d; tgt = t;
            }
            if (enter.Length != Rows.Count)
            {
                float[] e = new float[Rows.Count];
                for (int i = 0; i < e.Length; i++) e[i] = 1f;   // 新冒出来的行不再重播进场
                enter = e;
                enterRun = false;
            }
        }

        public GuardList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            T.Bind(this, 9.5f, false);
            Anim.Add(this);
        }

        protected override void Dispose(bool d)
        {
            if (holdTimer != null) { holdTimer.Stop(); holdTimer.Dispose(); holdTimer = null; }
            Anim.Remove(this);
            base.Dispose(d);
        }

        public void Clear()
        {
            Rows.Clear();
            SelectedIndex = -1;
            scroll = 0;
            Invalidate();
        }

        int ContentHeight { get { return Rows.Count * RowHeight; } }

        int IndexAt(int y)
        {
            int i = (y + scroll) / RowHeight;
            if (i < 0 || i >= Rows.Count) return -1;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragArmed && dragIndex < 0)
            {
                // 已经按够 0.05s：真正上下移动超过 3px 才把行抬起来，静止久按不会闪
                if (Math.Abs(e.Y - pressPt.Y) >= 3)
                {
                    EnsureMotion();
                    dragIndex = pressIndex;
                    dropIndex = pressIndex;
                    dragY = e.Y;
                    hover = -1;
                    Cursor = Cursors.SizeNS;
                    Capture = true;
                    UpdateDragTargets();
                    Invalidate();
                    return;
                }
            }
            if (dragIndex >= 0)
            {
                // 拖动中：整行跟着指针走，落点随 Y 变化，其它行用动画让位
                dragY = e.Y;
                int di = IndexAt(e.Y);
                if (di < 0) di = e.Y < 0 ? 0 : Rows.Count - 1;
                if (di != dropIndex) { dropIndex = di; UpdateDragTargets(); }
                Invalidate();
                return;
            }
            if (pressed && !dragArmed && (Math.Abs(e.X - pressPt.X) > 6 || Math.Abs(e.Y - pressPt.Y) > 6))
            {
                // 长按还没到就直接划走了：当作普通点击，取消拖动准备
                pressed = false;
                if (holdTimer != null) holdTimer.Stop();
            }
            int i = IndexAt(e.Y);
            if (i != hover) { hover = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            if (dragIndex < 0) Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int max = Math.Max(0, ContentHeight - Height);
            scroll -= e.Delta / 120 * RowHeight;
            if (scroll < 0) scroll = 0;
            if (scroll > max) scroll = max;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = IndexAt(e.Y);
            if (e.Button == MouseButtons.Right)
            {
                if (i >= 0 && SelectedIndex != i)
                {
                    SelectedIndex = i;
                    Invalidate();
                    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                }
                return;
            }
            if (i >= 0 && e.Button == MouseButtons.Left)
            {
                if (ClickRowToggles && ShowCheck && !Rows[i].Dim)
                {
                    Rows[i].Checked = !Rows[i].Checked;
                    Invalidate();
                    if (CheckChanged != null) CheckChanged(this, EventArgs.Empty);
                    return;
                }
                Rectangle cb = CheckRect(i);
                if (cb.Contains(e.Location))
                {
                    if (PlusMode)
                    {
                        Rows[i].Picked = !Rows[i].Picked;
                        Invalidate();
                        if (PickedChanged != null) PickedChanged(this, EventArgs.Empty);
                    }
                    else if (ShowCheck)
                    {
                        Rows[i].Checked = !Rows[i].Checked;
                        Invalidate();
                        if (CheckChanged != null) CheckChanged(this, EventArgs.Empty);
                    }
                    return;
                }
                if (SelectedIndex != i)
                {
                    SelectedIndex = i;
                    Invalidate();
                    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                }
                if (AllowDrag && i >= 0)
                {
                    pressed = true;
                    dragArmed = false;
                    pressIndex = i;
                    pressPt = e.Location;
                    grabDy = e.Y - (i * RowHeight - scroll);
                    if (holdTimer != null) { holdTimer.Stop(); holdTimer.Dispose(); }
                    holdTimer = new Timer();
                    holdTimer.Interval = 50;    // 按住 0.05s 就进入拖动（用户要求更跟手）
                    holdTimer.Tick += delegate
                    {
                        holdTimer.Stop();
                        if (!pressed || pressIndex < 0 || pressIndex >= Rows.Count) return;
                        dragArmed = true;       // 记下"按够了"，等移动再抬行
                        Cursor = Cursors.SizeNS;
                    };
                    holdTimer.Start();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                int i = IndexAt(e.Y);
                if (i >= 0 && RowMenu != null) RowMenu(i);
                pressed = false;
                dragArmed = false;
                if (holdTimer != null) holdTimer.Stop();
                base.OnMouseUp(e);
                return;
            }
            pressed = false;
            dragArmed = false;
            if (holdTimer != null) holdTimer.Stop();
            if (dragIndex >= 0)
            {
                int from = dragIndex, to = dropIndex;
                dragIndex = -1;
                dropIndex = -1;
                Capture = false;
                Cursor = Cursors.Default;
                if (tgt.Length != 0)
                    for (int k = 0; k < tgt.Length; k++) tgt[k] = 0f;
                Invalidate();
                if (from != to && ReorderRequested != null) ReorderRequested(from, to);
            }
            base.OnMouseUp(e);
        }

        // 拖动时其它行的目标位移：跨过的行整体让出一行
        void UpdateDragTargets()
        {
            EnsureMotion();
            for (int i = 0; i < tgt.Length; i++)
            {
                float v = 0f;
                if (dragIndex >= 0 && i != dragIndex)
                {
                    if (dragIndex < dropIndex && i > dragIndex && i <= dropIndex) v = -RowHeight;
                    else if (dragIndex > dropIndex && i >= dropIndex && i < dragIndex) v = RowHeight;
                }
                tgt[i] = v;
            }
        }

        Rectangle CheckRect(int i)
        {
            int cy = i * RowHeight - scroll + RowHeight / 2;
            return new Rectangle(24, cy - 10, 20, 20);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // 列表自身也是玻璃洞里的一块：先把卡片的真实玻璃像素铺上来，
            // 空态、行间留白、圆角缺口都不会露出背后的柔光（那看起来就像"没处理干净"）
            U.CardUnder(g, this);

            if (Rows.Count == 0)
            {
                U.TextCenter(g, EmptyTitle, T.F(9.5f, false), T.Muted,
                    new Rectangle(0, Height / 2 - 26, Width, 24));
                U.TextCenter(g, EmptySub, T.F(8.5f, false), Color.FromArgb(190, 198, 212),
                    new Rectangle(0, Height / 2 - 2, Width, 20));
                return;
            }

            EnsureMotion();
            // 每行位移向目标缓动：拖动时其它行"让位"、松手后归位都走这条动画
            for (int i = 0; i < disp.Length; i++)
            {
                float d = tgt[i] - disp[i];
                if (Math.Abs(d) <= 0.4f) disp[i] = tgt[i];
                else disp[i] += d * 0.34f;
            }
            // 进场错峰：一列行按 26ms 依次滑到位，读起来有先后，不像一次性刷出来
            if (enterRun)
            {
                enterClock += 0.016f;
                bool all = true;
                for (int i = 0; i < enter.Length; i++)
                {
                    float tt = (enterClock - i * 0.026f) / 0.26f;
                    if (tt < 1f) all = false;
                    enter[i] = U.Ease(tt);
                }
                if (all) enterRun = false;
            }

            int first = Math.Max(0, scroll / RowHeight);
            int last = Math.Min(Rows.Count - 1, (scroll + Height) / RowHeight);

            // 圆角裁剪：行底色/悬停/选中一律不出圆角边界
            using (GraphicsPath clip = U.Round(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Radius))
            {
                g.SetClip(clip, CombineMode.Replace);
                for (int i = first; i <= last; i++)
                {
                    if (i == dragIndex) continue;
                    int dy = (int)Math.Round((1f - (i < enter.Length ? enter[i] : 1f)) * 10f);
                    PaintRow(g, i, i * RowHeight - scroll + (int)Math.Round(disp[i]) + dy, false);
                }

                if (dragIndex >= 0 && dragIndex < Rows.Count)
                {
                    // 抬起来的行：淡蓝底（不再压深）+ 同色焦散彩影，一眼能看出"正在搬这行"
                    int top = dragY - grabDy;
                    Rectangle rr = new Rectangle(10, top + 2, Width - 20, RowHeight - 4);
                    U.Caustic(g, new Rectangle(rr.X + 2, rr.Y + 2, rr.Width - 4, rr.Height - 4), 12, T.CausticBlue, 4);
                    U.Shadow(g, rr, 12, 2);
                    U.Fill(g, rr, 12, Color.FromArgb(206, 225, 250));
                    using (GraphicsPath gp = U.Round(rr, 12))
                    {
                        using (LinearGradientBrush lb = new LinearGradientBrush(
                            new Rectangle(rr.X, rr.Y, rr.Width, Math.Max(4, rr.Height)),
                            Color.FromArgb(86, 255, 255, 255), Color.FromArgb(0, 255, 255, 255),
                            LinearGradientMode.Vertical))
                            g.FillPath(lb, gp);
                    }
                    using (GraphicsPath gp2 = U.Round(new Rectangle(rr.X + 1, rr.Y + 1, rr.Width - 2, rr.Height - 2), 11))
                    using (Pen p = new Pen(Color.FromArgb(190, 255, 255, 255), 1.4f))
                        g.DrawPath(p, gp2);

                    // 文字位置完全不动（不再居中放大），只把右侧状态胶囊换成"＝"抓手
                    PaintRow(g, dragIndex, top, true);
                }
                g.ResetClip();
            }

            if (ContentHeight > Height)
            {
                // 底部不再压那层奶白薄雾（看着像列表底下多了一条白边），只留滚动条；
                // 半行被切就让它干净地被圆角裁掉
                int trackH = Height - 10;
                int thumbH = Math.Max(36, (int)(trackH * (Height / (float)ContentHeight)));
                int max = ContentHeight - Height;
                int y = 5 + (int)((trackH - thumbH) * (scroll / (float)max));
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(150, 208, 219, 233)))
                    g.FillRectangle(sb, new Rectangle(Width - 8, y, 4, thumbH));
            }
        }

        // 单行绘制：top 由调用方给（普通行用 row*RowHeight-scroll，拖动行用指针位置）
        void PaintRow(Graphics g, int i, int top, bool lifted)
        {
            GuardRow row = Rows[i];
            Color dimInk = U.Mix(T.Card, T.Ink, 0.44f);
            Color dimSub = U.Mix(T.Card, T.Sub, 0.44f);
            int xText = row.Icon != null ? 102 : 56;

            Rectangle rr = new Rectangle(10, top + 4, Width - 20, RowHeight - 8);
            bool sel = i == SelectedIndex;
            bool hotRow = !lifted && i == hover;

            if (!lifted)
            {
                if (row.Picked)
                {
                    U.Fill(g, rr, 12, Color.FromArgb(255, 246, 244));
                }
                else if (sel || hotRow)
                {
                    // 悬停/选中：一层薄玻璃贴片 + 同色焦散影。选中态刻意压得比悬停更淡，
                    // 不再"鼠标不指也一直亮着一块"，选中靠左侧竖条和勾选圈交代
                    U.Caustic(g, rr, 12, T.CausticBlue, hotRow ? 4 : 2);
                    U.GlassSurface(g, rr, 12, sel && hotRow ? 0.95f : (hotRow ? 0.80f : 0.40f));
                }
                // 选中态只在左侧画一条细竖条：不再整行常亮，鼠标移开就恢复干净
                if (sel && !row.Picked)
                    U.Fill(g, new Rectangle(rr.X + 5, rr.Y + 16, 3, rr.Height - 32), 2,
                           row.Dim ? U.Mix(T.CardList, T.Accent, 0.45f) : T.Accent);
            }

            // 程序图标：真实 exe 图标（取不到时用首字母色块），圆角裁切；停用行整体变淡
            if (row.Icon != null)
            {
                int isz = 32;
                U.DrawIcon(g, row.Icon, new Rectangle(52, top + (RowHeight - isz) / 2, isz, isz),
                           row.Dim ? 0.42f : 1f);
            }

            Rectangle cb = new Rectangle(24, top + RowHeight / 2 - 10, 20, 20);
            Rectangle circle = new Rectangle(cb.X + 1, cb.Y + 1, 18, 18);
            bool active = PlusMode ? row.Picked : (ShowCheck ? row.Checked : false);
            if (active)
            {
                Color fill = PlusMode ? T.Danger : T.Accent;
                if (!row.Dim || PlusMode)
                {
                    // 勾选圈：外圈同色焦散 + 渐变填充 + 顶部 1px 高光，和整窗玻璃语言一致
                    U.Caustic(g, circle, 9, fill, 3);
                    using (GraphicsPath cp = U.Round(circle, 9))
                    {
                        using (LinearGradientBrush lb = new LinearGradientBrush(
                            new Rectangle(circle.X, circle.Y, circle.Width, Math.Max(2, circle.Height)),
                            U.Mix(fill, Color.White, 0.34f), U.Mix(fill, Color.Black, 0.16f), LinearGradientMode.Vertical))
                            g.FillPath(lb, cp);
                        using (Pen hp = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                            g.DrawPath(hp, cp);
                    }
                    using (Pen p = new Pen(Color.White, 1.9f))
                    {
                        p.StartCap = LineCap.Round;
                        p.EndCap = LineCap.Round;
                        if (PlusMode)
                        {
                            g.DrawLine(p, circle.X + 5, circle.Y + 9, circle.X + 13, circle.Y + 9);
                        }
                        else
                        {
                            g.DrawLines(p, new Point[] {
                                new Point(circle.X + 5, circle.Y + 9),
                                new Point(circle.X + 8, circle.Y + 12),
                                new Point(circle.X + 13, circle.Y + 6) });
                        }
                    }
                }
                else
                {
                    U.Fill(g, circle, 9, Color.FromArgb(196, 205, 218));
                    using (Pen p = new Pen(Color.White, 1.8f))
                    {
                        p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                        g.DrawLines(p, new Point[] {
                            new Point(circle.X + 5, circle.Y + 9),
                            new Point(circle.X + 8, circle.Y + 12),
                            new Point(circle.X + 13, circle.Y + 6) });
                    }
                }
            }
            else
            {
                // 未勾选的圈必须"看得见"：之前 0.55 的淡化配上浅底几乎消失，
                // 现在停用行也保持 1.7px 实描边，对比拉到能一眼认出这是一个可点的圈
                using (SolidBrush ib = new SolidBrush(Color.FromArgb(row.Dim ? 120 : 168, 255, 255, 255)))
                    g.FillEllipse(ib, circle);
                using (Pen p = new Pen(row.Dim ? Color.FromArgb(170, 183, 200) : Color.FromArgb(146, 164, 188), 1.7f))
                    g.DrawEllipse(p, circle);
            }

            int statusW = 0;
            if (!string.IsNullOrEmpty(row.Badge))
            {
                Font bf0 = T.F(8.8f, false);
                statusW = TextRenderer.MeasureText(row.Badge, bf0).Width + 24;
            }
            int textW = Math.Max(80, Width - xText - statusW - 24);
            Color titleC = row.Dim ? dimInk : T.Ink;
            Color subC = row.Dim ? dimSub : T.Sub;
            if (lifted)
            {
                // 淡蓝底上把字压深一点点，位置和字号跟普通行完全一致（拖动时文字不跳动）
                titleC = Color.FromArgb(14, 34, 62);
                subC = Color.FromArgb(62, 92, 128);
            }
            U.TextMid(g, row.Title, T.F(10f, false), titleC, new Rectangle(xText, top + 9, textW, 20));
            if (!string.IsNullOrEmpty(row.Sub))
                U.TextMid(g, row.Sub, T.F(8.8f, false), subC, new Rectangle(xText, top + 31, textW, 18));

            if (lifted)
            {
                // 抓手：右端两段半透明横杠，替代原来的状态胶囊
                int right = Width - 26;
                int bw = 46, bh = 7, gap = 6;
                int by = top + RowHeight / 2 - (bh * 2 + gap) / 2;
                Color bar = Color.FromArgb(215, 255, 255, 255);
                U.Fill(g, new Rectangle(right - bw, by, bw, bh), 3, bar);
                U.Fill(g, new Rectangle(right - bw, by + bh + gap, bw, bh), 3, bar);
            }
            else if (!string.IsNullOrEmpty(row.Badge))
            {
                // 状态做成小胶囊：底色 + 同色系文字，比"圆点 + 文字"更整齐
                Font bf = T.F(8.8f, false);
                int bw = TextRenderer.MeasureText(row.Badge, bf).Width;
                int chipW = bw + 18;
                int right = Width - 22;
                Color fcol = row.Dim ? dimSub : row.BadgeFg;
                Color bcol = row.Dim ? Color.FromArgb(238, 242, 247) : row.BadgeBg;
                Rectangle chip = new Rectangle(right - chipW, top + RowHeight / 2 - 10, chipW, 20);
                U.Fill(g, chip, 10, bcol);
                using (System.Drawing.StringFormat sf = new System.Drawing.StringFormat())
                {
                    sf.Alignment = System.Drawing.StringAlignment.Center;
                    sf.LineAlignment = System.Drawing.StringAlignment.Center;
                    using (SolidBrush sb = new SolidBrush(fcol))
                        g.DrawString(row.Badge, bf, sb, new RectangleF(chip.X, chip.Y, chip.Width, chip.Height), sf);
                }
            }
            // 不再画行分隔线：一整排横线正是"廉价灰白表格感"的来源，靠行高与留白分句即可
        }
    }

    // ==================== 右键菜单 ====================
    public class MiniColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(240, 246, 255); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(240, 246, 255); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(240, 246, 255); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(232, 238, 248); } }
        public override Color MenuBorder { get { return Color.FromArgb(226, 233, 244); } }
        public override Color ToolStripDropDownBackground { get { return Color.White; } }
        public override Color ImageMarginGradientBegin { get { return Color.White; } }
        public override Color ImageMarginGradientMiddle { get { return Color.White; } }
        public override Color ImageMarginGradientEnd { get { return Color.White; } }
        public override Color SeparatorDark { get { return Color.FromArgb(234, 238, 246); } }
        public override Color SeparatorLight { get { return Color.White; } }
    }

    // 自绘右键菜单：白的底、圆角高亮、左侧蓝色细指示，和主界面列表选中态同一套语言
    // ==================== 完成提示（星花 + 时间戳，不划横线） ====================
    public class ToastPill : Control, IAnim
    {
        string msg = "";
        string stamp = "";
        string undoLabel = "";
        Action undoAct;
        bool undoHot;
        float a, target, spark;
        Timer life;
        Timer fade;              // 退场自己走，不再依赖全局 Anim（窗口在托盘/最小化时 Anim 是停的，靠它就会卡着不消失）
        readonly Font fMsg = T.F(9.5f, false);
        readonly Font fStamp = T.F(8.6f, false);
        readonly Font fStar = T.F(9f, true);

        public ToastPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Visible = false;
            Anim.Add(this);
        }

        protected override void Dispose(bool d)
        {
            Anim.Remove(this);
            if (life != null) { life.Stop(); life.Dispose(); life = null; }
            if (fade != null) { fade.Stop(); fade.Dispose(); fade = null; }
            base.Dispose(d);
        }

        public bool Busy { get { return Math.Abs(a - target) > 0.01f || spark > 0f; } }

        public void ShowToast(string text)
        {
            ShowToast(text, null, null);
        }

        // 能撤销的就别先弹确认：直接做掉，给一条带「撤销」的回执，6 秒内反悔都来得及
        public void ShowToast(string text, string undo, Action onUndo)
        {
            msg = text;
            undoLabel = undo == null ? "" : undo;
            undoAct = onUndo;
            if (fade != null) fade.Stop();     // 上一条还在淡出就被新的接上，别让淡出计时把新气泡收掉
            stamp = "完成于 " + DateTime.Now.ToString("HH:mm");
            spark = 1f;
            a = 0f; target = 1f;
            Width = MeasureW();
            Height = 38;
            Reposition();
            Visible = true;
            BringToFront();
            if (life == null)
            {
                life = new Timer();
                life.Tick += delegate
                {
                    life.Stop();
                    target = 0f;
                    StartFade();
                };
            }
            life.Stop();
            life.Interval = undoLabel.Length > 0 ? 6400 : 2600;
            life.Start();
            Invalidate();
        }

        // 淡出 + 隐藏全在自己身上跑（30ms 一拍），哪怕全局 Anim 被暂停也能准时消失
        void StartFade()
        {
            if (fade == null)
            {
                fade = new Timer();
                fade.Interval = 30;
                fade.Tick += delegate
                {
                    a = U.Approach(a, 0f, 0.26f);
                    if (a <= 0.02f)
                    {
                        a = 0f;
                        fade.Stop();
                        Visible = false;
                        return;
                    }
                    Invalidate();
                };
            }
            fade.Stop();
            fade.Start();
            Invalidate();
        }

        int MeasureW()
        {
            int w = 12 + 22 + 10 + TextRenderer.MeasureText(msg, fMsg).Width + 12;
            w += TextRenderer.MeasureText(stamp, fStamp).Width + 20 + 12;
            if (undoLabel.Length > 0) w += TextRenderer.MeasureText(undoLabel, fStamp).Width + 32;
            return w;
        }

        // 「撤销」贴着右端，点它就把上一步撤回来
        Rectangle UndoRect()
        {
            if (undoLabel.Length == 0) return Rectangle.Empty;
            int w = TextRenderer.MeasureText(undoLabel, fStamp).Width + 22;
            Rectangle chip = new Rectangle(Width - 12 - (TextRenderer.MeasureText(stamp, fStamp).Width + 20) - 12 - w,
                (Height - 22) / 2, w, 22);
            return chip;
        }

        public void Reposition()
        {
            if (Parent == null) return;
            Left = Math.Max(20, (Parent.ClientSize.Width - Width) / 2);
            Top = Parent.ClientSize.Height - 86;   // 压在状态栏之上，别盖住"监听运行中"那行
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            a = U.Approach(a, target, 0.24f);
            if (a <= 0.01f && target <= 0f) { Visible = false; return; }
            if (spark > 0f) spark = Math.Max(0f, spark - 0.06f);

            // 进场从下往上弹一下：Ease Out Back，过冲一点点就落位，不拖沓
            float pop = T.ReduceMotion ? 1f : U.EaseBack(Math.Min(1f, a * 1.7f), 1.7f);
            int lift = T.ReduceMotion ? 0 : (int)((1f - pop) * 9f);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            U.BackFromParent(g, this, T.FieldBase);
            int h = Height;
            Rectangle pill = new Rectangle(0, 1 + lift, Width - 1, Math.Max(10, h - 3 - lift));
            int rad = h / 2;

            if (T.Pixel) PaintPixel(g, pill);
            else PaintSoft(g, pill, rad);

            // 图标块 + 星花：8 颗小星按扇形扩散淡出
            int d = 22;
            Rectangle ic = new Rectangle(9, pill.Top + (pill.Height - d) / 2, d, d);
            Color gcol = Color.FromArgb((int)(255 * a), T.Green);
            if (T.Pixel) U.Fill(g, ic, 0, gcol);
            else U.Fill(g, ic, d / 2, gcol);
            if (spark > 0f)
            {
                float cxp = ic.X + d / 2f, cyp = ic.Y + d / 2f;
                for (int i = 0; i < 8; i++)
                {
                    double ang = Math.PI * 2 * i / 8.0 - Math.PI / 2;
                    float dist = 7f + (1f - spark) * (12f + (i % 2) * 6f);
                    float px = cxp + (float)Math.Cos(ang) * dist;
                    float py = cyp + (float)Math.Sin(ang) * dist;
                    float len = 2.4f * spark + 1f;
                    using (Pen sp = new Pen(Color.FromArgb((int)(210 * spark * a), 16, 178, 126), 1.5f))
                    {
                        sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                        g.DrawLine(sp, px - len, py, px + len, py);
                        g.DrawLine(sp, px, py - len, px, py + len);
                    }
                }
            }
            if (T.Pixel)
            {
                // 点阵字里 ✦ 会糊成一小坨，像素风直接画一颗 8-bit 菱形星（2px 方块拼，5 行 3/5/7/5/3 块）
                int mx = ic.X + ic.Width / 2, my = ic.Y + ic.Height / 2;
                Color star = Color.FromArgb((int)(255 * a), 255, 255, 255);
                int[] hb = { 1, 2, 3, 2, 1 };
                for (int i = 0; i < hb.Length; i++)
                    U.Fill(g, new Rectangle(mx - (hb[i] * 2 + 1), my - 5 + i * 2, (hb[i] * 2 + 1) * 2, 2), 0, star);
            }
            else
            {
                U.TextBoxCenter(g, "✦", fStar, Color.FromArgb((int)(250 * a), 255, 255, 255), ic);
            }

            int textX = ic.Right + 10;
            int stampW = TextRenderer.MeasureText(stamp, fStamp).Width + 18;
            Rectangle undo = UndoRect();
            if (!undo.IsEmpty) undo.Offset(0, lift);

            Rectangle chip = new Rectangle(Width - stampW - 10, pill.Top + (pill.Height - 20) / 2, stampW, 20);
            int textRight = (undo.IsEmpty ? chip.Left : undo.Left) - 8;
            // 文字按实测字形高度居中：点阵宋体的行高比字身高一截，直接 VerticalCenter 会沉底
            Size msgBox = U.MeasureText(g, msg, fMsg);
            int msgTop = pill.Top + (pill.Height - msgBox.Height) / 2;
            U.TextMid(g, msg, fMsg, Color.FromArgb((int)(255 * a), T.Ink),
                new Rectangle(textX, msgTop, Math.Max(10, textRight - textX), msgBox.Height));

            if (!undo.IsEmpty)
            {
                // 撤销：一颗小胶囊，鼠标移上去才亮，点了就把上一步收回来
                Color ubg = undoHot ? Color.FromArgb((int)(240 * a), 255, 240, 244) : Color.FromArgb((int)(200 * a), 255, 250, 252);
                if (T.Pixel)
                {
                    U.Fill(g, undo, 0, Color.FromArgb((int)(255 * a), undoHot ? T.Danger : T.PxCard));
                    using (Pen ep = new Pen(Color.FromArgb((int)(255 * a), T.PxEdge), 2f))
                        g.DrawRectangle(ep, undo.X + 1, undo.Y + 1, undo.Width - 2, undo.Height - 2);
                    U.TextBoxCenter(g, undoLabel, fStamp, Color.FromArgb((int)(255 * a), undoHot ? Color.White : T.Danger), undo);
                }
                else
                {
                    U.Fill(g, undo, 11, ubg);
                    using (GraphicsPath up = U.Round(undo, 11))
                    using (Pen pen = new Pen(Color.FromArgb((int)(210 * a), 244, 198, 208), 1f))
                        g.DrawPath(pen, up);
                    U.TextBoxCenter(g, undoLabel, fStamp, Color.FromArgb((int)(255 * a), T.Danger), undo);
                }
            }

            if (T.Pixel)
            {
                U.Fill(g, chip, 0, Color.FromArgb((int)(255 * a), T.PxWell));
                using (Pen ep = new Pen(Color.FromArgb((int)(255 * a), T.PxEdgeSoft), 1f))
                    g.DrawRectangle(ep, chip.X, chip.Y, chip.Width - 1, chip.Height - 1);
                U.TextBoxCenter(g, stamp, fStamp, Color.FromArgb((int)(255 * a), T.GreenDeep), chip);
            }
            else
            {
                U.Fill(g, chip, 10, Color.FromArgb((int)(210 * a), 226, 247, 239));
                U.TextBoxCenter(g, stamp, fStamp, Color.FromArgb((int)(255 * a), 4, 120, 87), chip);
            }
        }

        // 雾玻璃 / 平面：两种"浅底托片"，区别在有没有焦散彩影和描边厚度
        void PaintSoft(Graphics g, Rectangle pill, int rad)
        {
            if (Appearance.Flat)
            {
                U.Fill(g, pill, Math.Min(12, rad), Color.FromArgb((int)(250 * a), 252, 253, 255));
                using (GraphicsPath p = U.Round(pill, Math.Min(12, rad)))
                using (Pen pen = new Pen(Color.FromArgb((int)(190 * a), 220, 228, 238), 1f))
                    g.DrawPath(pen, p);
                return;
            }
            // 不再挂 CausticEmerald 那圈绿影：胶囊四角在浅背景上会露出绿边，和背景对不上。
            // 底子还是自己的白玻璃（不透明），只是没有彩色余晖。
            using (GraphicsPath p = U.Round(pill, rad))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(pill.X, pill.Y, Math.Max(1, pill.Width), Math.Max(1, pill.Height)),
                    Color.FromArgb((int)(254 * a), 255, 255, 255),
                    Color.FromArgb((int)(246 * a), 246, 250, 255), LinearGradientMode.Vertical))
                    g.FillPath(lb, p);
                using (Pen pen = new Pen(Color.FromArgb((int)(120 * a), 190, 214, 240), 1f))
                    g.DrawPath(pen, p);
            }
        }

        // 像素风：直角硬边 + 2px 描边 + 右下实心影 + 顶部抖动格，一点模糊都不用
        void PaintPixel(Graphics g, Rectangle pill)
        {
            using (SolidBrush sh = new SolidBrush(Color.FromArgb((int)(60 * a), 26, 28, 44)))
                g.FillRectangle(sh, new Rectangle(pill.X + 3, pill.Y + 3, pill.Width, pill.Height));
            U.Fill(g, pill, 0, Color.FromArgb((int)(255 * a), T.PxCard));
            using (Pen ep = new Pen(Color.FromArgb((int)(255 * a), T.PxEdge), 2f))
                g.DrawRectangle(ep, pill.X + 1, pill.Y + 1, pill.Width - 2, pill.Height - 2);
            Rectangle band = new Rectangle(pill.X + 2, pill.Y + 2, pill.Width - 4, 6);
            U.PixelDither(g, band, new SolidBrush(Color.FromArgb((int)(36 * a), 255, 255, 255)), 4);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Rectangle u = UndoRect();
            if (!u.IsEmpty) u.Offset(0, (int)((1f - (T.ReduceMotion ? 1f : U.EaseBack(Math.Min(1f, a * 1.7f), 1.7f))) * 9f));
            bool hot = !u.IsEmpty && u.Contains(e.Location);
            Cursor = hot ? Cursors.Hand : Cursors.Default;
            if (hot != undoHot) { undoHot = hot; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Rectangle u = UndoRect();
            if (!u.IsEmpty) u.Offset(0, (int)((1f - (T.ReduceMotion ? 1f : U.EaseBack(Math.Min(1f, a * 1.7f), 1.7f))) * 9f));
            if (u.IsEmpty || !u.Contains(e.Location)) return;
            Action cb = undoAct;
            undoAct = null;
            undoLabel = "";
            target = 0f;
            if (cb != null) cb();
        }
    }

    // ==================== 飞行液珠（跨区操作 = 看得见的一颗水珠飞过去） ====================
    // 临时顶层窗口（飞行液珠 / 开屏聚光）统一登记：主窗一最小化/进托盘就全部关掉，
    // 免得它们无父窗口地留在桌面上变成一个"悬浮小窗"
    internal static class Transient
    {
        static readonly List<Form> open = new List<Form>();

        public static void Track(Form f)
        {
            if (f == null) return;
            lock (open) { if (!open.Contains(f)) open.Add(f); }
            f.FormClosed += delegate { lock (open) { open.Remove(f); } };
        }

        public static void CloseAll()
        {
            Form[] arr;
            lock (open) { arr = open.ToArray(); open.Clear(); }
            foreach (Form f in arr)
            {
                try { if (f != null && !f.IsDisposed) f.Close(); } catch { }
            }
        }
    }

    public class FlyLayer : Form
    {
        readonly Timer tm;
        readonly PointF p0, p1, cp;
        readonly Action done;
        float t;
        const int Dur = 420;
        static readonly Size Sz = new Size(34, 34);

        public static void Launch(Point from, Point to, Action onArrive)
        {
            try
            {
                FlyLayer f = new FlyLayer(from, to, onArrive);
                f.Show();
            }
            catch { if (onArrive != null) onArrive(); }
        }

        FlyLayer(Point a, Point b, Action onArrive)
        {
            done = onArrive;
            Transient.Track(this);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.Fuchsia;
            TransparencyKey = Color.Fuchsia;
            Size = Sz;
            Location = new Point(a.X - Sz.Width / 2, a.Y - Sz.Height / 2);
            p0 = new PointF(a.X, a.Y);
            p1 = new PointF(b.X, b.Y);
            cp = new PointF((a.X + b.X) / 2f - 36f, Math.Min(a.Y, b.Y) - 110f);

            tm = new Timer();
            tm.Interval = 15;
            tm.Tick += delegate
            {
                t += 15f / Dur;
                if (t >= 1f)
                {
                    tm.Stop();
                    Close();
                    if (done != null) done();
                    return;
                }
                float u = 1f - (float)Math.Pow(1 - t, 3);
                float x = (1 - u) * (1 - u) * p0.X + 2 * (1 - u) * u * cp.X + u * u * p1.X;
                float y = (1 - u) * (1 - u) * p0.Y + 2 * (1 - u) * u * cp.Y + u * u * p1.Y;
                Location = new Point((int)(x - Sz.Width / 2f), (int)(y - Sz.Height / 2f));
                Invalidate();
            };
            tm.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp0 = base.CreateParams;
                cp0.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE：飞过去但不抢焦点
                return cp0;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Fuchsia);
            float cx = Sz.Width / 2f, cy = Sz.Height / 2f;
            float stretch = 1f + (float)Math.Sin(Math.PI * t) * 0.55f;
            float w = 12f * stretch, h = 12f / (float)Math.Sqrt(stretch);

            // 外发光
            U.Blob(g, new Rectangle((int)(cx - 16), (int)(cy - 16), 32, 32), Color.FromArgb(150, 16, 185, 129));
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(cx - w / 2f, cy - h / 2f, w, h);
                using (PathGradientBrush pb = new PathGradientBrush(p))
                {
                    pb.CenterColor = Color.FromArgb(255, 167, 243, 208);
                    pb.SurroundColors = new Color[] { Color.FromArgb(255, 4, 120, 87) };
                    pb.FocusScales = new PointF(0.30f, 0.30f);
                    g.FillPath(pb, p);
                }
            }
        }

        protected override void Dispose(bool d)
        {
            if (tm != null) { tm.Stop(); tm.Dispose(); }
            base.Dispose(d);
        }
    }

    // ==================== 开屏棱镜聚光（0.85s 内完成，别拖成 2 秒动画） ====================
    public class SplashPane : Form
    {
        readonly Bitmap logo;
        readonly string ver;
        readonly Timer tm;
        float t;
        const int Dur = 850;

        public static void Play(Rectangle bounds, Bitmap logo, string ver)
        {
            try
            {
                SplashPane s = new SplashPane(bounds, logo, ver);
                s.Show();
            }
            catch { }
        }

        SplashPane(Rectangle bounds, Bitmap logo, string ver)
        {
            this.logo = logo;
            this.ver = ver;
            Transient.Track(this);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            TopMost = true;
            BackColor = T.FieldBase;

            tm = new Timer();
            tm.Interval = 15;
            tm.Tick += delegate
            {
                t += 15f / Dur;
                if (t >= 1f) { tm.Stop(); Close(); return; }
                double fade = t < 0.72 ? 1.0 : 1.0 - (t - 0.72) / 0.28;
                Opacity = Math.Max(0.0, Math.Min(1.0, fade));
                Invalidate();
            };
            tm.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = ClientSize.Width, H = ClientSize.Height;

            // 底：中心亮、四周微沉的柔光面（不是一整块死白）
            using (GraphicsPath bp = new GraphicsPath())
            {
                bp.AddRectangle(new Rectangle(0, 0, W, H));
                using (PathGradientBrush pb = new PathGradientBrush(bp))
                {
                    pb.CenterColor = Color.FromArgb(252, 254, 255);
                    pb.SurroundColors = new Color[] { Color.FromArgb(221, 234, 249) };
                    pb.CenterPoint = new PointF(W / 2f, H * 0.42f);
                    g.FillPath(pb, bp);
                }
            }

            // 棱镜聚光：一圈白光由小到大展开（不再画大弧，弧线在大窗口里会显得随意）
            float e1 = U.Ease((float)Math.Min(1f, t / 0.6f));
            float cxp = W / 2f, cyp = H / 2f - 26f;
            int rr = (int)(96 + 90 * e1);
            U.Blob(g, new Rectangle((int)(cxp - rr), (int)(cyp - rr), rr * 2, rr * 2), Color.FromArgb(190, 255, 255, 255));
            using (Pen ring = new Pen(Color.FromArgb((int)(60 * (1 - e1) + 18), 150, 196, 246), 1.4f))
                g.DrawEllipse(ring, cxp - rr * 0.62f, cyp - rr * 0.62f, rr * 1.24f, rr * 1.24f);

            float k = U.Ease((float)Math.Max(0, Math.Min(1, t / 0.34f)));
            if (logo != null)
            {
                int sz = 84;
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ColorMatrix cm = new ColorMatrix();
                    cm.Matrix33 = k;
                    ia.SetColorMatrix(cm);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(logo, new Rectangle(W / 2 - sz / 2, (int)cyp - sz / 2, sz, sz),
                        0, 0, logo.Width, logo.Height, GraphicsUnit.Pixel, ia);
                }
            }
            U.TextCenter(g, "CloseGuard", T.F(20f, true), U.Mix(Color.FromArgb(250, 253, 255), T.Ink, k),
                new Rectangle(0, H / 2 + 34, W, 36));
            U.TextCenter(g, "点 X 就真正退出", T.F(9.5f, false), U.Mix(Color.FromArgb(248, 252, 255), T.Muted, k),
                new Rectangle(0, H / 2 + 72, W, 22));
            U.TextCenter(g, "v" + ver, T.F(8.5f, false), U.Mix(Color.FromArgb(248, 252, 255), T.Muted, k * 0.85f),
                new Rectangle(0, H / 2 + 96, W, 20));
        }

        protected override void Dispose(bool d)
        {
            if (tm != null) { tm.Stop(); tm.Dispose(); }
            base.Dispose(d);
        }
    }

    public class MiniRenderer : ToolStripProfessionalRenderer
    {
        public MiniRenderer() : base(new MiniColors()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width, e.ToolStrip.Height);
            // 像素风：纸卡片 + 点阵抖动，直角不铺渐变
            if (T.Pixel)
            {
                g.SmoothingMode = SmoothingMode.None;
                using (SolidBrush b = new SolidBrush(T.PxCard))
                    g.FillRectangle(b, r);
                using (SolidBrush d = new SolidBrush(Color.FromArgb(20, T.PxEdge)))
                    U.PixelDither(g, r, d, 4);
                return;
            }
            // 平面主题：一块实色纸面，不要渐变与底雾
            if (Appearance.Flat)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(252, 253, 255)))
                    g.FillRectangle(b, r);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // 不再用纯白块：一层极浅的冷色玻璃，顶部微亮、底部带一点蓝雾，贴在玻璃窗上不刺眼
            using (LinearGradientBrush lb = new LinearGradientBrush(
                new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                Color.FromArgb(253, 254, 255), Color.FromArgb(233, 241, 252), LinearGradientMode.Vertical))
                g.FillRectangle(lb, r);
            using (LinearGradientBrush bt = new LinearGradientBrush(
                new Rectangle(0, Math.Max(0, r.Height - 16), Math.Max(1, r.Width), 16),
                Color.FromArgb(0, 206, 225, 248), Color.FromArgb(70, 206, 225, 248), LinearGradientMode.Vertical))
                g.FillRectangle(bt, new Rectangle(0, Math.Max(0, r.Height - 16), r.Width, 16));
            // 顶部 1px 镜面亮棱，菜单也带玻璃边
            using (Pen p = new Pen(Color.FromArgb(210, 255, 255, 255), 1f))
                g.DrawLine(p, 10, 2, r.Width - 10, 2);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle rr = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            if (T.Pixel)
            {
                e.Graphics.SmoothingMode = SmoothingMode.None;
                using (Pen pen = new Pen(T.PxEdge, 1f))
                    e.Graphics.DrawRectangle(pen, rr);
                using (Pen pen2 = new Pen(Color.FromArgb(210, T.PxHighlight), 1f))
                    e.Graphics.DrawLine(pen2, 2, 2, rr.Width - 3, 2);
                return;
            }
            if (Appearance.Flat)
            {
                using (Pen pen = new Pen(Color.FromArgb(214, 225, 239), 1f))
                    e.Graphics.DrawRectangle(pen, rr);
                return;
            }
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = U.Round(rr, 12))
            using (Pen pen = new Pen(Color.FromArgb(206, 219, 236), 1f))
                e.Graphics.DrawPath(pen, p);
            using (GraphicsPath p2 = U.Round(new Rectangle(1, 1, Math.Max(1, rr.Width - 2), Math.Max(1, rr.Height - 2)), 11))
            using (Pen pen2 = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                e.Graphics.DrawPath(pen2, p2);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 3);
            bool del = e.Item.ForeColor == Color.FromArgb(203, 72, 52) || e.Item.ForeColor == T.Danger;
            if (T.Pixel)
            {
                // 像素风：每项左侧一颗彩色索引块（整列读起来是 8-bit 菜单），悬停时铺实色 + 4px 抖动
                g.SmoothingMode = SmoothingMode.None;
                int idx = e.Item.Owner != null ? e.Item.Owner.Items.IndexOf(e.Item) : 0;
                using (SolidBrush ib = new SolidBrush(T.PxC(idx)))
                    g.FillRectangle(ib, new Rectangle(r.X + 2, r.Y + r.Height / 2 - 3, 4, 6));
                if (!e.Item.Selected || !e.Item.Enabled) return;
                Color key = del ? T.Danger : T.Accent;
                using (SolidBrush b = new SolidBrush(U.Mix(T.PxCard, key, 0.26f)))
                    g.FillRectangle(b, r);
                using (SolidBrush d = new SolidBrush(Color.FromArgb(26, key)))
                    U.PixelDither(g, r, d, 4);
                using (SolidBrush lb = new SolidBrush(key))
                    g.FillRectangle(lb, new Rectangle(r.X, r.Y, 3, r.Height));
                return;
            }
            if (!e.Item.Selected || !e.Item.Enabled) return;
            if (Appearance.Flat)
            {
                using (SolidBrush b = new SolidBrush(del ? Color.FromArgb(253, 236, 234) : Color.FromArgb(237, 243, 251)))
                    g.FillRectangle(b, r);
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = U.Round(r, 8))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    del ? Color.FromArgb(254, 241, 239) : Color.FromArgb(240, 246, 255),
                    del ? Color.FromArgb(252, 231, 228) : Color.FromArgb(226, 238, 255), LinearGradientMode.Vertical))
                    g.FillPath(lb, p);
                using (Pen pen = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
                    g.DrawPath(pen, p);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            if (T.Pixel)
            {
                // 像素风分隔：6px 一段的实线段，比一条细横线更有 8-bit 味
                using (SolidBrush b = new SolidBrush(T.PxEdgeSoft))
                    for (int x = 14; x < e.Item.Width - 14; x += 10)
                        e.Graphics.FillRectangle(b, x, y, 6, 1);
                return;
            }
            using (Pen p = new Pen(Color.FromArgb(238, 243, 249), 1f))
                e.Graphics.DrawLine(p, 18, y, e.Item.Width - 18, y);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        // 文字左内缩自己画，避免贴着圆角
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = e.Item.Enabled ? e.Item.ForeColor : Color.FromArgb(172, 184, 200);
            if (T.Pixel && e.Item.Enabled && c == Color.FromArgb(203, 72, 52)) c = T.Danger;
            Rectangle r = new Rectangle(T.Pixel ? 26 : 14, 0, Math.Max(1, e.Item.Width - (T.Pixel ? 26 : 14) - 18), e.Item.Height);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, r, c,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e) { }
    }

    public class MiniMenu : ContextMenuStrip
    {
        public MiniMenu()
        {
            Renderer = new MiniRenderer();
            T.Bind(this, 9f, false);
            BackColor = T.Pixel ? T.PxCard : (Appearance.Flat ? Color.FromArgb(252, 253, 255) : Color.White);
            ForeColor = T.Ink;
            ShowImageMargin = false;
            ShowCheckMargin = false;
            Padding = new Padding(5, 6, 5, 6);
            DropShadowEnabled = false;   // 矩形阴影配圆角 Region 会在四角留黑，关掉换自绘薄边
        }

        protected override void OnItemAdded(ToolStripItemEventArgs e)
        {
            base.OnItemAdded(e);
            if (e.Item is ToolStripSeparator)
            {
                e.Item.Padding = new Padding(0, 3, 0, 3);
                return;
            }
            e.Item.Padding = new Padding(18, 10, 24, 10);
            e.Item.Font = T.F(9f, false);
            if (e.Item.ForeColor == SystemColors.ControlText) e.Item.ForeColor = T.Ink;
        }

        // 右键菜单也是玻璃面：窗口 Region 直接切成 12px 圆角，白框四个直角才会消失
        void RoundCorners()
        {
            if (Width <= 0 || Height <= 0) return;
            if (T.Pixel)
            {
                // 像素风不切圆角，直角才是像素风该有的边
                Region = new Region(new Rectangle(0, 0, Width, Height));
                Invalidate();
                return;
            }
            using (GraphicsPath p = U.Round(new Rectangle(0, 0, Width, Height), Appearance.Flat ? 10 : 12))
                Region = new Region(p);
            Invalidate();
        }

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            // 菜单项的字型也跟着主题走：像素风换点阵宋体
            foreach (ToolStripItem it in Items) if (!(it is ToolStripSeparator)) it.Font = T.F(9f, false);
            DropShadowEnabled = false;
            RoundCorners();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (IsHandleCreated && Visible) RoundCorners();
        }
    }

    // ==================== 弹层：气泡确认 / 悬停小字 ====================
    // 按「打扰程度」从轻到重分层，不再把弹出来的东西统称"弹窗"：
    //   Tip     ：鼠标停住才出现，移开就没，不打断任何操作
    //   Toast   ：一闪而过的回执（完成删除 / 已保存），能撤销的带一颗"撤销"
    //   Alert   ：挂在列表顶上的一条，重要但不拦人（监听已暂停时出现）
    //   Confirm ：就地气泡问一句，破坏性操作在按钮旁边确认，不遮整页
    // 项目里刻意没有 Modal（遮罩整页、不选不让走）：桌面小工具没有必须拦死的流程
    internal static class Pop
    {
        static PopCard live;

        public static void Close()
        {
            if (live != null && !live.IsDisposed) live.Dismiss();
            live = null;
        }

        public static void Confirm(Control anchor, string title, string desc, string okText, bool danger, Action onOk)
        {
            Close();
            try
            {
                live = PopCard.Make(anchor, PopCard.Kind.Confirm, title, desc, okText, danger, onOk);
                live.Show();
            }
            catch { if (onOk != null) onOk(); }
        }

        // 悬停小字：给工具条按钮一句话说明它到底做什么（关键信息不放这里，只做提示）
        public static void Tip(Control anchor, string text)
        {
            if (anchor == null || !anchor.IsHandleCreated) return;
            Close();
            try
            {
                live = PopCard.Make(anchor, PopCard.Kind.Tip, "", text, "", false, null);
                live.Show();
            }
            catch { }
        }

        public static void AttachTip(Control c, string text)
        {
            if (c == null) return;
            TipBinder b = new TipBinder(c, text);
            c.Disposed += delegate { b.Dispose(); };
        }
    }

    // 悬停 0.55s 才亮：鼠标只是路过时不会满屏蹦小纸条
    internal class TipBinder : IDisposable
    {
        readonly Control owner;
        readonly string text;
        Timer wait;
        bool shown;

        public TipBinder(Control c, string text)
        {
            owner = c;
            this.text = text;
            c.MouseEnter += delegate
            {
                if (T.ReduceMotion) { Pop.Tip(c, text); shown = true; return; }
                if (wait == null)
                {
                    wait = new Timer();
                    wait.Interval = 550;
                    wait.Tick += delegate { wait.Stop(); if (owner.IsHandleCreated) { Pop.Tip(owner, text); shown = true; } };
                }
                wait.Stop();
                wait.Start();
            };
            c.MouseLeave += delegate { Hide(); };
            c.MouseDown += delegate { Hide(); };
        }

        void Hide()
        {
            if (wait != null) wait.Stop();
            if (shown) { Pop.Close(); shown = false; }
        }

        public void Dispose()
        {
            Hide();
            if (wait != null) { wait.Dispose(); wait = null; }
        }
    }

    public class PopCard : Form
    {
        public enum Kind { Confirm, Tip }

        Kind kind;
        string title = "", desc = "", okText = "确定";
        bool danger;
        Action onOk;
        Control anchor;
        bool tipMode;

        float t;              // 进场进度
        bool closing;
        Timer tm;
        Rectangle okR, cancelR;
        int arrowX = 22;
        int anchorCx;
        bool hoverOk, hoverCancel;
        int bodyTop = 10;

        public static PopCard Make(Control anchor, Kind kind, string title, string desc,
            string okText, bool danger, Action onOk)
        {
            PopCard p = new PopCard();
            p.kind = kind;
            p.tipMode = kind == Kind.Tip;
            p.anchor = anchor;
            p.title = title == null ? "" : title;
            p.desc = desc == null ? "" : desc;
            if (!string.IsNullOrEmpty(okText)) p.okText = okText;
            p.danger = danger;
            p.onOk = onOk;
            p.Build();
            return p;
        }

        public PopCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint, true);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = T.Pixel ? T.PxCard : Color.White;
            KeyPreview = true;
            T.Bind(this, 9f, false);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;   // WS_EX_NOACTIVATE：只出现，不抢焦点
                cp.ExStyle |= 0x00000080;   // WS_EX_TOOLWINDOW：不占 Alt+Tab
                return cp;
            }
        }

        void Build()
        {
            Font ft = T.F(9.6f, true), fd = T.F(8.8f, false);
            int sw = Screen.PrimaryScreen.WorkingArea.Width;
            int w;
            if (tipMode)
            {
                // 小字条：宽度刚好兜住这一句话，不做无意义的换行，盒子也不留空肚子
                int tw = TextRenderer.MeasureText(desc, fd).Width;
                w = Math.Min(360, Math.Max(96, tw + 44));
            }
            else
            {
                int tw = TextRenderer.MeasureText(title, ft).Width + 40;
                w = Math.Min(320, Math.Max(252, tw));
            }

            int descH = 0;
            if (desc.Length > 0)
            {
                Size sz = TextRenderer.MeasureText(desc, fd, new Size(w - 32, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                descH = sz.Height;
            }

            bodyTop = 10;                                   // 上面 10px 是尖角
            // 提示条和确认气泡走同一套骨架：一样的留白、一样的高度算法，只是没有标题和按钮
            int h = bodyTop + 14;
            if (title.Length > 0) h += 22;
            if (descH > 0) h += descH + (title.Length > 0 ? 6 : 0);
            if (!tipMode) h += 40;
            h += 14;

            Size = new Size(w, h);
            okR = new Rectangle(w - 14 - 92, h - 14 - 30, 92, 30);
            cancelR = new Rectangle(okR.Left - 8 - 72, okR.Top, 72, 30);

            Rectangle a = anchor == null ? new Rectangle(Cursor.Position.X, Cursor.Position.Y, 1, 1)
                : new Rectangle(anchor.PointToScreen(Point.Empty), anchor.Size);
            int cx = a.X + a.Width / 2;
            int x = cx - w / 2;
            x = Math.Max(8, Math.Min(sw - w - 8, x));
            int y = a.Bottom + 8;
            if (y + h > Screen.FromControl(anchor == null ? (Control)this : anchor).WorkingArea.Bottom - 8)
                y = a.Top - h - 8;
            if (y < 8) y = a.Bottom + 8;
            Location = new Point(x, Math.Max(4, y));

            anchorCx = cx;
            arrowX = Math.Min(w - 24, Math.Max(22, cx - Location.X));
            // 提示小字条不要进场动画：跟着鼠标停一下就要立刻看清，缩放那几帧只会让人以为没画全
            if (T.ReduceMotion || tipMode) t = 1f;
            ApplyRegion();
            UpdateArrowX();
            tm = new Timer();
            tm.Interval = 16;
            tm.Tick += delegate { Step(); };
            tm.Start();
        }

        // 窗口被屏幕边挤进来之后，尖角要跟着挪，始终指着那颗按钮
        void UpdateArrowX()
        {
            if (anchor == null) return;
            arrowX = Math.Min(Width - 24, Math.Max(22, anchorCx - Left));
        }

        void ApplyRegion() { ApplyRegion(Scale()); }

        void ApplyRegion(float p)
        {
            if (Width <= 0 || Height <= 0) return;
            int rad = tipMode ? 8 : (Appearance.Flat ? 10 : 12);
            if (T.Pixel) rad = 0;
            // 窗口形状 = 气泡本体 + 顶上那条小舌：四角不留直角，尖角也真的露出来。
            // 进场缩放时窗口形状要跟着缩，否则区域还是最终大小，会先露出一整块底色。
            using (GraphicsPath body = U.Round(new Rectangle(0, bodyTop, Width, Height - bodyTop), rad))
            {
                using (GraphicsPath ap = ArrowPath()) body.AddPath(ap, false);
                if (Math.Abs(p - 1f) > 0.004f)
                {
                    using (Matrix m = new Matrix())
                    {
                        m.Translate(arrowX, bodyTop);
                        m.Scale(p, p);
                        m.Translate(-arrowX, -bodyTop);
                        body.Transform(m);
                    }
                }
                Region = new Region(body);
            }
        }

        void Step()
        {
            if (closing)
            {
                t -= 0.18f;
                if (t <= 0f) { tm.Stop(); Close(); return; }
            }
            else if (t < 1f)
            {
                t += 0.11f;
                if (t > 1f) t = 1f;
            }
            ApplyRegion();
            Invalidate();
        }

        public void Dismiss()
        {
            if (closing) return;
            closing = true;
            if (tipMode || T.ReduceMotion) { t = 0f; Close(); return; }
            if (tm == null || !tm.Enabled) { tm = new Timer(); tm.Interval = 16; tm.Tick += delegate { Step(); }; }
            tm.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 进场：从尖角处轻微放大（0.94 → 1，过冲一点点再落位）
            // 注意：文字走 TextRenderer（GDI），不吃 Graphics 的世界变换。直接 ScaleTransform 的话
            // 面板还在缩、字已经按原尺寸冒出来，看起来就是"文字比面板先出现"。
            // 所以这里把整块内容先画进同尺寸位图，再连字一起缩放，两样永远同步。
            float p = Scale();
            if (Math.Abs(p - 1f) > 0.004f)
            {
                using (Bitmap buf = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
                {
                    using (Graphics bg = Graphics.FromImage(buf))
                    {
                        bg.SmoothingMode = SmoothingMode.AntiAlias;
                        PaintBody(bg);
                    }
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TranslateTransform(arrowX, bodyTop);
                    g.ScaleTransform(p, p);
                    g.TranslateTransform(-arrowX, -bodyTop);
                    g.DrawImage(buf, new Rectangle(0, 0, Width, Height));
                    g.ResetTransform();
                }
                return;
            }
            PaintBody(g);
        }

        float Scale() { return T.ReduceMotion ? 1f : U.EaseBack(t, 1.3f); }

        void PaintBody(Graphics g)
        {
            int W = Width, H = Height;

            Color card = T.Pixel ? T.PxCard : (Appearance.Flat ? Color.FromArgb(252, 253, 255) : Color.White);
            int rad = Appearance.Flat ? 10 : 12;
            if (T.Pixel) rad = 0;
            Rectangle body = new Rectangle(0, bodyTop, W - 1, H - bodyTop - 1);
            // 每帧先把整块底铺实：半透明白一层层叠着刷，上一帧的字会被留在底子里，
            // 越叠越黑、越叠越重（提示气泡盖在文字上时最明显），所以底必须是不透明的。
            using (SolidBrush clear = new SolidBrush(card))
                g.FillRectangle(clear, new Rectangle(0, 0, W, H));

            // 尖角：一条从锚点指向气泡的短舌，三主题各自成形
            using (GraphicsPath ap = ArrowPath())
            using (SolidBrush ab = new SolidBrush(card))
                g.FillPath(ab, ap);

            if (T.Pixel)
            {
                U.Fill(g, body, 0, card);
                // 硬边 + 右下偏移的实心影，不用任何模糊
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(46, 26, 28, 44)))
                    g.FillRectangle(sh, new Rectangle(3, 3, W - 3, H - 3));
                U.Fill(g, body, 0, card);
                using (Pen ep = new Pen(T.PxEdge, 2f)) g.DrawRectangle(ep, body.X + 1, body.Y + 1, body.Width - 2, body.Height - 2);
                using (Pen dp = new Pen(T.PxEdge, 2f))
                {
                    g.DrawLine(dp, arrowX - 7, bodyTop + 1, arrowX, 1);
                    g.DrawLine(dp, arrowX, 1, arrowX + 7, bodyTop + 1);
                }
                U.PixelDither(g, new Rectangle(body.X + 2, body.Y + 2, body.Width - 4, 6),
                    new SolidBrush(Color.FromArgb(30, 255, 255, 255)), 4);
            }
            else
            {
                // 雾玻璃：一层白玻璃 + 冷色描边 + 内侧高光，靠"亮棱"显得是浮起来的一片
                if (!Appearance.Flat)
                {
                    U.Caustic(g, body, rad, danger ? T.CausticAmber : T.CausticBlue, 4);
                    using (GraphicsPath bp = U.Round(body, rad))
                    using (LinearGradientBrush lb = new LinearGradientBrush(
                        new Rectangle(body.X, body.Y, Math.Max(1, body.Width), Math.Max(1, body.Height)),
                        Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 243, 249, 255),
                        LinearGradientMode.Vertical))
                        g.FillPath(lb, bp);
                    using (GraphicsPath bp = U.Round(body, rad))
                    using (Pen pen = new Pen(Color.FromArgb(150, 188, 212, 240), 1f))
                        g.DrawPath(pen, bp);
                    using (GraphicsPath bp = U.Round(new Rectangle(body.X + 1, body.Y + 1, body.Width - 2, body.Height - 2), Math.Max(2, rad - 1)))
                    using (Pen pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
                        g.DrawPath(pen, bp);
                }
                else
                {
                    U.Fill(g, body, rad, card);
                    using (GraphicsPath bp = U.Round(body, rad))
                    using (Pen pen = new Pen(Color.FromArgb(255, 223, 229, 238), 1f))
                        g.DrawPath(pen, bp);
                }
            }

            int padX = 16, ty = bodyTop + 13;
            if (title.Length > 0)
            {
                U.Text(g, title, T.F(9.6f, true), T.Ink, new Rectangle(padX, ty, W - padX * 2, 20),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                ty += 22;
            }
            if (desc.Length > 0)
            {
                if (tipMode)
                {
                    U.Text(g, desc, T.F(8.8f, false), T.Ink, new Rectangle(padX, bodyTop, W - padX * 2, H - bodyTop),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    U.Text(g, desc, T.F(8.8f, false), T.Sub,
                        new Rectangle(padX, ty + (title.Length > 0 ? 6 : 0), W - padX * 2, H - ty - 12),
                        TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                }
            }

            if (!tipMode)
            {
                PaintButton(g, cancelR, "取消", false, hoverCancel);
                PaintButton(g, okR, okText, true, hoverOk);
            }
        }

        GraphicsPath ArrowPath()
        {
            GraphicsPath p = new GraphicsPath();
            if (T.Pixel)
            {
                p.AddPolygon(new Point[] {
                    new Point(arrowX - 7, bodyTop + 1), new Point(arrowX, 1), new Point(arrowX + 7, bodyTop + 1) });
                return p;
            }
            p.AddPolygon(new Point[] {
                new Point(arrowX - 8, bodyTop + 1), new Point(arrowX, 1), new Point(arrowX + 8, bodyTop + 1) });
            return p;
        }

        void PaintButton(Graphics g, Rectangle r, string text, bool primary, bool hot)
        {
            if (T.Pixel)
            {
                Color face = primary ? (danger ? T.Danger : T.Accent) : T.PxWell;
                U.Fill(g, r, 0, face);
                using (Pen ep = new Pen(T.PxEdge, 2f)) g.DrawRectangle(ep, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                if (hot)
                    using (Pen hp = new Pen(Color.FromArgb(120, 255, 255, 255), 2f))
                        g.DrawLine(hp, r.X + 3, r.Bottom - 4, r.Right - 4, r.Bottom - 4);
                U.TextCenter(g, text, T.F(9f, true), primary ? Color.White : T.Ink, r);
                return;
            }

            int rad = Appearance.Flat ? 4 : 8;
            if (primary)
            {
                Color baseCol = danger ? T.Danger : T.Accent;
                Color top = U.Mix(baseCol, Color.White, hot ? 0.24f : 0.12f);
                using (GraphicsPath bp = U.Round(r, rad))
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)),
                    top, baseCol, LinearGradientMode.Vertical))
                    g.FillPath(lb, bp);
                using (GraphicsPath inner = U.Round(new Rectangle(r.X + 1, r.Y + 1, Math.Max(1, r.Width - 2), Math.Max(1, r.Height - 2)), Math.Max(2, rad - 1)))
                using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                    g.DrawPath(pen, inner);
                U.TextCenter(g, text, T.F(9f, true), Color.White, r);
            }
            else
            {
                Color face = hot ? Color.FromArgb(240, 245, 252) : Color.FromArgb(250, 252, 255);
                U.Fill(g, r, rad, face);
                using (GraphicsPath bp = U.Round(r, rad))
                using (Pen pen = new Pen(Color.FromArgb(255, 214, 224, 236), 1f))
                    g.DrawPath(pen, bp);
                U.TextCenter(g, text, T.F(9f, false), T.Sub, r);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (tipMode) return;
            bool o = okR.Contains(e.Location), c = cancelR.Contains(e.Location);
            Cursor = (o || c) ? Cursors.Hand : Cursors.Default;
            if (o != hoverOk || c != hoverCancel) { hoverOk = o; hoverCancel = c; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (tipMode) { Dismiss(); return; }
            if (okR.Contains(e.Location))
            {
                Action cb = onOk;
                onOk = null;
                Hide();
                Close();
                if (cb != null) cb();
            }
            else if (cancelR.Contains(e.Location))
            {
                Dismiss();
            }
        }

        // 点别处就走：NOACTIVATE 窗口不会收到 Deactivate，只能自己盯着鼠标
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Timer watch = new Timer();
            watch.Interval = 120;
            watch.Tick += delegate
            {
                if (IsDisposed) { watch.Stop(); watch.Dispose(); return; }
                Point c = Cursor.Position;
                if (!Bounds.Contains(c) && (Control.MouseButtons != MouseButtons.None))
                {
                    watch.Stop();
                    watch.Dispose();
                    if (tipMode) Hide(); else Dismiss();
                }
            };
            watch.Start();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Dismiss();
        }

        protected override void Dispose(bool d)
        {
            if (tm != null) { tm.Stop(); tm.Dispose(); tm = null; }
            base.Dispose(d);
        }
    }

    // ==================== Alert：挂着的横幅（重要但不拦人） ====================
    public class AlertStrip : Control, IAnim
    {
        public string Msg = "";
        public string ActionText = "继续监听";
        public Action Action;
        float a;
        bool hot;
        public int Radius = T.RInner;

        public AlertStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            T.Bind(this, 8.8f, false);
            Visible = false;
            Anim.Add(this);
        }

        public void Reveal(string text, string actionText, Action act)
        {
            Msg = text;
            if (!string.IsNullOrEmpty(actionText)) ActionText = actionText;
            Action = act;
            Visible = true;
            BringToFront();
            if (T.ReduceMotion) a = 1f;
            Invalidate();
        }

        public bool Busy { get { return Math.Abs(a - (Visible ? 1f : 0f)) > 0.02f; } }

        Rectangle ActionRect()
        {
            Font f = T.F(8.6f, true);
            int w = TextRenderer.MeasureText(ActionText, f).Width + 24;
            return new Rectangle(Width - w - 10, (Height - 24) / 2, w, 24);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            a = U.Approach(a, Visible ? 1f : 0f, 0.16f);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            U.CardUnder(g, this);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            if (T.Pixel)
            {
                U.Fill(g, r, 0, Color.FromArgb((int)(a * 255), 255, 243, 216));
                using (Pen ep = new Pen(Color.FromArgb((int)(a * 255), T.PxEdge), 2f))
                    g.DrawRectangle(ep, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(a * 255), T.Orange)))
                    g.FillRectangle(sb, 4, 4, 6, Height - 8);
            }
            else
            {
                U.Fill(g, r, Radius, Color.FromArgb((int)(a * 240), 255, 247, 232));
                using (GraphicsPath bp = U.Round(r, Radius))
                using (Pen pen = new Pen(Color.FromArgb((int)(a * 200), 244, 206, 148), 1f))
                    g.DrawPath(pen, bp);
                U.Fill(g, new Rectangle(5, 6, 3, Height - 12), 2, Color.FromArgb((int)(a * 255), T.Orange));
            }

            Font f = T.F(8.8f, false);
            int tx = 18, aw = TextRenderer.MeasureText(ActionText, T.F(8.6f, true)).Width + 34;
            U.Text(g, Msg, f, Color.FromArgb((int)(a * 255), T.Ink),
                new Rectangle(tx, 0, Math.Max(10, Width - tx - aw - 16), Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            Rectangle ar = ActionRect();
            if (T.Pixel)
            {
                U.Fill(g, ar, 0, Color.FromArgb((int)(a * 255), hot ? T.Orange : T.PxWell));
                using (Pen ep = new Pen(Color.FromArgb((int)(a * 255), T.PxEdge), 2f))
                    g.DrawRectangle(ep, ar.X + 1, ar.Y + 1, ar.Width - 2, ar.Height - 2);
                U.TextCenter(g, ActionText, T.F(8.6f, true), hot ? Color.White : T.Ink, ar);
            }
            else
            {
                U.Fill(g, ar, 12, Color.FromArgb((int)(a * 255), hot ? T.Orange : Color.FromArgb(255, 250, 240)));
                using (GraphicsPath bp = U.Round(ar, 12))
                using (Pen pen = new Pen(Color.FromArgb((int)(a * 235), hot ? T.Orange : Color.FromArgb(238, 214, 176)), 1f))
                    g.DrawPath(pen, bp);
                U.TextCenter(g, ActionText, T.F(8.6f, true), Color.FromArgb((int)(a * 255), hot ? Color.White : T.Orange), ar);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = ActionRect().Contains(e.Location);
            Cursor = h ? Cursors.Hand : Cursors.Default;
            if (h != hot) { hot = h; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hot) { hot = false; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (ActionRect().Contains(e.Location) && Action != null) Action();
        }

        protected override void Dispose(bool d)
        {
            Anim.Remove(this);
            base.Dispose(d);
        }
    }

    // ==================== 主窗口 ====================
    public class MainForm : GlowForm
    {
        const string AppTitle = "CloseGuard - 点 X 真正退出";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "CloseGuard";

        static string Ver
        {
            get
            {
                try
                {
                    Version v = Assembly.GetExecutingAssembly().GetName().Version;
                    if (v == null) return "1.2.0";
                    return v.Major + "." + v.Minor + "." + v.Build;
                }
                catch { return "1.2.0"; }
            }
        }

        AppConfig cfg = new AppConfig();
        readonly Watcher watcher = new Watcher();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 };
        readonly string selfName = Process.GetCurrentProcess().ProcessName;
        readonly bool startTray;
        bool filling;
        bool syncing;
        bool panelDirty;
        int tickCount;
        // 数字递增（Count Up）：条数变化时从旧值滚到新值，而不是硬跳一个数字
        float statT = 1f;
        int statFromEn, statToEn = -1, statFromAll, statToAll = -1;
        Timer statTimer;

        GuardList list;
        Card listCard, rightCard;
        FlatBtn bScan, bAdd, bDel, bExit, bSave, bDetect, bSet;
        Field fName, fProcs, fExtra;
        Toggle tgProxy, tgChild, tgMin, tgEnabled, tgPause;
        Label lbPause, lbStatus;
        ToastPill toast;
        AlertStrip alert;
        NotifyIcon tray;
        MiniMenu trayMenu;
        Timer timer, trayHitTimer;
        Timer morphTimer;
        float morphT = 1f;
        readonly Icon appIcon;
        bool trayHit;
        bool themeWired;
        int fadeStep;
        SettingsForm settings;

        public MainForm(bool startTray)
        {
            this.startTray = startTray;
            Text = AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 820);
            MinimumSize = new Size(1040, 760);
            TopMost = false;
            ShowInTaskbar = true;
            MaximizeBox = true;
            MinimizeBox = true;
            appIcon = U.LoadAppIcon();
            Icon = appIcon;

            BuildUi();
            BuildTray();

            Load += delegate
            {
                RestoreWinBounds();
                LayoutAll();
                LoadConfig();
                BindList();
                watcher.Config = cfg;
                watcher.OnHit = delegate { BeginInvoke(new Action(FlashTrayHit)); };
                SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
                themeWired = true;
                timer = new Timer();
                timer.Interval = Math.Max(200, cfg.pollMs);
                timer.Tick += delegate { SafeTick(); };
                timer.Start();
                UpdateStatus();
                // 调试/直达：带 --settings 启动时直接把设置窗口打开（也方便故障时排查外观）
                foreach (string a in Environment.GetCommandLineArgs())
                    if (string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase))
                    { BeginInvoke(new Action(OpenSettings)); break; }
                if (startTray) BeginInvoke(new Action(delegate { HideToTray(false); }));
                else
                {
                    BeginFade();
                    // 规则 10：开屏用不到 1 秒的棱镜聚光过渡，不做 2–3 秒的耐心考验
                    BeginInvoke(new Action(delegate
                    {
                        try { SplashPane.Play(RectangleToScreen(ClientRectangle), U.LoadAppBitmap(), Ver); }
                        catch { }
                    }));
                }
            };

            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.WindowsShutDown) { SaveBounds(); return; }
                if (e.CloseReason == CloseReason.ApplicationExitCall) { SaveBounds(); return; }
                SaveBounds();
                e.Cancel = true;
                HideToTray(e.CloseReason == CloseReason.UserClosing);
            };

            // 最小化时不画界面、不留动画，顺手把飞行液珠/开屏这类顶层小窗全部收掉
            Resize += delegate
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    try { Transient.CloseAll(); } catch { }
                    Anim.Pause();
                }
                else
                {
                    Anim.Resume();
                }
            };
        }

        // ---------------- 构建 ----------------
        void BuildUi()
        {
            // 两块浮起来的玻璃板：外留 14px 让底层柔光露出来，圆角 24（同心圆角外圈）
            listCard = new Card();
            listCard.Backing = Color.FromArgb(247, 251, 255);
            listCard.Radius = T.ROuter;
            listCard.CausticTint = T.CausticEmerald;
            rightCard = new Card();
            rightCard.Backing = Color.FromArgb(248, 252, 255);
            rightCard.Radius = T.ROuter;
            rightCard.CausticTint = T.CausticBlue;
            Controls.Add(listCard);
            Controls.Add(rightCard);

            listCard.Content = delegate(Graphics g, Card c) { PaintListHeader(g, c); };
            rightCard.Content = delegate(Graphics g, Card c) { PaintRight(g, c); };

            list = new GuardList();
            list.EmptyTitle = "还没有规则 —— 点上面的「扫描程序」挑几个";
            list.EmptySub = "圆圈勾上就是启用：这些程序被点 X 时，进程会被结束掉";
            list.SelectionChanged += delegate { OnSelectionChanged(); };
            list.CheckChanged += delegate { OnRowChecked(); };
            // 圆圈＝「启用这条规则」的开关，点一下即时生效；批量删除不再借用这个圆圈
            list.PlusMode = false;
            list.RowMenu += delegate(int idx) { ShowRowMenu(idx); };
            // 长按 0.32s 可以拖动调整先后顺序（松手即落盘）
            list.AllowDrag = true;
            list.ReorderRequested += delegate(int from, int to) { ReorderRule(from, to); };
            Controls.Add(list);

            bScan = MakeBtn("扫描程序", false, 116);   // 和旁边的手动添加/删除这条同一档，不再单独做成蓝胶囊
            bAdd = MakeBtn("手动添加", false, 104);
            bDel = MakeBtn("删除这条", false, 104);
            bExit = MakeBtn("退出程序", false, 84);
            bExit.Quiet = true;
            bExit.Danger = true;
            // 顶栏两颗不单独调色：跟着全窗口同一套主题按钮走

            // 设置：主题 / 背景 / 配置导出导入 / 开机启动，一处收口
            bSet = MakeBtn("设置", false, 72);
            bSet.Quiet = false;
            bSet.Danger = false;
            bSet.Click += delegate { OpenSettings(); };

            bScan.Click += delegate { DoScan(); };
            bAdd.Click += delegate { DoAddManual(); };
            bDel.Click += delegate { DoDelete(); };
            bExit.Click += delegate { RealExit(); };

            // 最轻的一层提示：鼠标停住半秒才出现一句话，说明这颗按钮到底做什么
            Pop.AttachTip(bScan, "扫一遍正在运行的程序，勾谁就守谁");
            Pop.AttachTip(bAdd, "自己填进程名加一条，不用等它先运行");
            Pop.AttachTip(bDel, "删掉选中的这条规则，删完还能撤销");
            Pop.AttachTip(bSet, "主题、背景、配置导入导出、开机启动都在这");
            Pop.AttachTip(bExit, "真正退出 CloseGuard，不再驻留托盘");

            fName = new Field(false, 34);
            fName.Placeholder = "给这条规则起个名字";
            fProcs = new Field(true, 58);
            fExtra = new Field(true, 46);

            // 表单类改动只标记「有未保存修改」，不即时写盘
            fName.ValueChanged += delegate { MarkDirty(); };
            fProcs.ValueChanged += delegate { MarkDirty(); };
            fExtra.ValueChanged += delegate { MarkDirty(); };

            tgProxy = new Toggle();
            tgChild = new Toggle();
            tgMin = new Toggle();
            tgEnabled = new Toggle();
            tgPause = new Toggle();

            tgPause.CheckedChanged += delegate
            {
                if (filling) return;
                watcher.Paused = !tgPause.Checked;
                Logger.Write(watcher.Paused ? "监听已暂停" : "监听已恢复");
                RefreshTrayIcon();
                UpdateStatus();
            };

            // 启用是独立开关：点下去立即生效并落盘，不必等「保存」
            tgEnabled.CheckedChanged += delegate
            {
                if (filling || syncing) return;
                SetRuleEnabled(list.SelectedIndex, tgEnabled.Checked);
            };
            tgProxy.CheckedChanged += delegate { MarkDirty(); };
            tgChild.CheckedChanged += delegate { MarkDirty(); };
            tgMin.CheckedChanged += delegate { MarkDirty(); };

            bSave = MakeBtn("保存这条设置", true, 304);
            bSave.Backing = T.CardDetail;
            bSave.Radius = 11;
            bSave.Height = 42;
            // 「已保存」态：淡蓝底，鼠标移上去由 hv 平滑推到更深一档的蓝
            bSave.TintText = T.AccentDeep;
            bSave.Click += delegate { ApplyPanel(); };

            // 额外结束的进程：一键探测目标程序当前在跑的子进程，免得手填 core.exe 这类名字
            bDetect = MakeBtn("自动检测", false, 88);
            bDetect.Backing = T.CardDetail;
            bDetect.Radius = 9;
            T.Bind(bDetect, 9f, false);
            // 比「已保存」更浅一档的蓝，悬停微微加深
            bDetect.Tint = Color.FromArgb(240, 247, 255);
            bDetect.TintHot = Color.FromArgb(222, 237, 255);
            bDetect.TintText = Color.FromArgb(58, 118, 186);
            bDetect.Click += delegate { DetectExtras(); };

            Controls.Add(fName); Controls.Add(fProcs); Controls.Add(fExtra);
            Controls.Add(tgProxy); Controls.Add(tgChild); Controls.Add(tgMin); Controls.Add(tgEnabled);
            Controls.Add(tgPause);

            lbPause = new Label();
            lbPause.AutoSize = true;
            lbPause.BackColor = Color.Transparent;
            T.Bind(lbPause, 9f, false);
            lbPause.Text = "监听中";
            lbPause.Cursor = Cursors.Hand;
            lbPause.Click += delegate { tgPause.Checked = !tgPause.Checked; };

            lbStatus = new Label();
            lbStatus.AutoSize = true;
            lbStatus.BackColor = Color.Transparent;
            lbStatus.ForeColor = T.Muted;
            T.Bind(lbStatus, 9f, false);
            lbStatus.Text = "";

            toast = new ToastPill();

            // Alert 层：挂在列表顶上的横幅，重要但不拦人（暂停监听时出现，可一键恢复）
            alert = new AlertStrip();
            alert.Reveal("监听已暂停：程序点 X 不会被处理", "继续监听", delegate
            {
                if (tgPause.Checked) return;
                tgPause.Checked = true;
                toast.ShowToast("监听已恢复");
            });
            alert.Visible = false;
            listCard.Controls.Add(alert);

            lbPause.Visible = false;
            Controls.Add(lbPause);
            Controls.Add(lbStatus);
            Controls.Add(toast);

            // 保证交互控件压在卡片上面
            list.BringToFront();
            fName.BringToFront(); fProcs.BringToFront(); fExtra.BringToFront();
            tgProxy.BringToFront(); tgChild.BringToFront(); tgMin.BringToFront(); tgEnabled.BringToFront();
            tgPause.BringToFront();
            bScan.BringToFront(); bAdd.BringToFront(); bDel.BringToFront();
            bExit.BringToFront(); bSet.BringToFront(); bSave.BringToFront();
            bDetect.BringToFront();
            lbPause.BringToFront(); lbStatus.BringToFront(); toast.BringToFront();
        }

        FlatBtn MakeBtn(string text, bool primary, int w)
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

        void BuildTray()
        {
            tray = new NotifyIcon();
            tray.Icon = TrayIcons.Get(TrayState.Normal, TrayIcons.UseLightTaskbar());
            tray.Text = "CloseGuard - 点 X 真正退出";
            tray.Visible = true;
            MiniMenu menu = new MiniMenu();
            menu.Items.Add("打开主界面", null, delegate { RestoreFromTray(); });
            menu.Items.Add("暂停 / 继续监听", null, delegate { tgPause.Checked = !tgPause.Checked; });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出 CloseGuard", null, delegate { RealExit(); });
            tray.ContextMenuStrip = menu;
            trayMenu = menu;
            tray.DoubleClick += delegate { RestoreFromTray(); };
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General
                && e.Category != UserPreferenceCategory.VisualStyle) return;
            try
            {
                if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(RefreshTrayIcon));
            }
            catch { }
        }

        // 排障用：--menu 时把托盘菜单摊在指定位置，方便无鼠标环境截屏核对
        internal void ShowTrayMenuForShot(Point p)
        {
            if (trayMenu == null) { Logger.Write("--menu：托盘菜单为空"); return; }
            Logger.Write("--menu：摊开托盘菜单 " + p);
            trayMenu.Show(p);
        }

        void RefreshTrayIcon()
        {
            if (tray == null) return;
            TrayState st = trayHit ? TrayState.Hit
                         : (watcher.Paused ? TrayState.Paused : TrayState.Normal);
            Icon want = TrayIcons.Get(st, TrayIcons.UseLightTaskbar());
            if (tray.Icon != want) tray.Icon = want;
            string tip = "CloseGuard - 点 X 真正退出"
                + (watcher.Paused ? "（监听已暂停）" : "");
            if (tray.Text != tip) tray.Text = tip;
        }

        void FlashTrayHit()
        {
            trayHit = true;
            RefreshTrayIcon();
            if (trayHitTimer == null)
            {
                trayHitTimer = new Timer();
                trayHitTimer.Interval = 1600;
                trayHitTimer.Tick += delegate
                {
                    trayHit = false;
                    trayHitTimer.Stop();
                    RefreshTrayIcon();
                };
            }
            trayHitTimer.Stop();
            trayHitTimer.Start();
        }

        // ---------------- 布局 ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = ClientSize.Width, H = ClientSize.Height;

            // 卡片外一圈同色柔光（不是灰阴影）：玻璃浮在柔光上才有厚度。
            // v1.7.0 换成"缩小→放大"的高斯柔光，四角跟着圆角一起糊开，不再留灰色直角。
            if (listCard != null && listCard.Width > 0 && !Appearance.Flat)
            {
                U.Halo(g, new Rectangle(listCard.Left, listCard.Top + 4, listCard.Width, listCard.Height),
                       T.ROuter, T.CausticEmerald, 28, 46);
                U.Halo(g, new Rectangle(rightCard.Left, rightCard.Top + 4, rightCard.Width, rightCard.Height),
                       T.ROuter, T.CausticViolet, 28, 42);
            }

            // 顶栏：品牌 + 运行态，靠留白分区，不再画横贯整窗的分隔线
            Bitmap logo = U.LoadAppBitmap();
            if (logo != null)
            {
                InterpolationMode oldMode = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(logo, new Rectangle(32, 18, 40, 40), 0, 0, logo.Width, logo.Height, GraphicsUnit.Pixel);
                g.InterpolationMode = oldMode;
            }
            U.Text(g, "CloseGuard", T.F(15.5f, true), T.Ink,
                new Rectangle(84, 14, 360, 30), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, "v" + Ver + " · 点 X 就真正退出 · " + cfg.rules.Count + " 条规则，" + EnabledCount() + " 条生效",
                T.F(9f, false), T.Muted,
                new Rectangle(84, 44, 620, 22), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, lbPause.Text, T.F(9f, false), watcher.Paused ? T.Orange : T.Green,
                new Rectangle(lbPause.Left, 29, lbPause.Width, 24), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            // 底栏：运行态绿点
            U.Fill(g, new Rectangle(22, H - 24, 7, 7), 3, watcher.Paused ? T.Orange : T.Green);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutAll();
        }

        // 视频背景在动的时候，卡片自己缓存的"背景取样"也要跟着重取，否则卡片里是一块静止的画面
        protected override void OnFrameDropped()
        {
            if (!Appearance.IsVideo) return;
            if (listCard != null) listCard.DropBack();
            if (rightCard != null) rightCard.DropBack();
        }

        float FormScale()
        {
            int formH = ClientSize.Height - 40 - 132;
            return Math.Min(1f, (formH - 12) / 614f);
        }

        int FY(int v) { return (int)(v * FormScale()); }

        void LayoutAll()
        {
            if (list == null) return;
            int pad = 32;
            int W = ClientSize.Width, H = ClientSize.Height;
            float s = FormScale();

            lbPause.Text = watcher.Paused ? "已暂停" : "监听中";
            tgPause.SetBounds(W - pad - 44, 26, 44, 26);
            lbPause.Location = new Point(tgPause.Left - 8 - lbPause.Width, 29);

            int y = 90;
            bScan.SetBounds(pad, y, 116, 34);
            bAdd.SetBounds(bScan.Right + 8, y, 104, 34);
            bDel.SetBounds(bAdd.Right + 8, y, 104, 34);
            bExit.SetBounds(W - pad - 72, y, 72, 34);
            bSet.SetBounds(bExit.Left - 8 - 72, y, 72, 34);

            int top = 132;
            int bottom = H - 40;
            // 卡片浮起：外留白 14、两卡间距 12，左右不再"贴边框死"，底层柔光围着卡片转
            int m = 14, gap = 12;
            int areaX = m, areaY = top + 8;
            int areaW = W - m * 2, areaH = bottom - 8 - areaY;
            int rightW = Math.Max(392, (int)(areaW * 0.37));
            int listW = areaW - rightW - gap;
            int rightX = areaX + listW + gap;

            listCard.SetBounds(areaX, areaY, listW, areaH);
            rightCard.SetBounds(rightX, areaY, rightW, areaH);
            int listTop = listCard.Top + 74;
            int listH = listCard.Height - 74 - 42;
            if (alert != null)
            {
                if (alert.Visible)
                {
                    alert.SetBounds(22, 74, listCard.Width - 44, 30);
                    listTop += 36;
                    listH -= 36;
                }
                else alert.SetBounds(22, 74, Math.Max(10, listCard.Width - 44), 30);
            }
            list.SetBounds(listCard.Left + 22, listTop, listCard.Width - 44, Math.Max(40, listH));

            int fx = rightX + 26;
            int fw = Math.Min(600, rightW - 52);
            // 右栏控件以卡片顶为基准，和 PaintRight 里的卡片坐标严格对齐（差 8px 就会字压框）
            int rt = areaY;
            tgEnabled.SetBounds(fx + fw - 44, rt + FY(78), 44, 26);
            fName.SetBounds(fx, rt + FY(158), fw, (int)(36 * s));
            fProcs.SetBounds(fx, rt + FY(224), fw, (int)(56 * s));
            tgMin.SetBounds(fx + fw - 44, rt + FY(340), 44, 26);
            tgProxy.SetBounds(fx + fw - 44, rt + FY(378), 44, 26);
            tgChild.SetBounds(fx + fw - 44, rt + FY(414), 44, 26);
            fExtra.SetBounds(fx, rt + FY(492), fw, (int)(48 * s));
            bDetect.SetBounds(fx + fw - 84, rt + FY(466), 84, 24);
            bSave.SetBounds(fx, rt + FY(560), fw, 42);

            lbStatus.Location = new Point(m + 20, H - 30);
            toast.Reposition();
        }

        void PaintListHeader(Graphics g, Card c)
        {
            int pad = 26;
            U.Text(g, "已守护的程序", T.F(11.5f, true), T.Ink,
                new Rectangle(pad, 20, 240, 26), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            // 汇总做成小胶囊，克制地放在右上角，不用"x 条 · 启用 y"这种统计腔
            string tip = "启用 " + StatEn() + " / " + StatAll();
            Font f = T.F(8.8f, false);
            int tw = TextRenderer.MeasureText(tip, f).Width + 20;
            Rectangle chip = new Rectangle(c.Width - pad - tw, 22, tw, 22);
            U.Fill(g, chip, 11, Color.FromArgb(232, 248, 240));
            // 文字必须真正落在胶囊中间：之前用左对齐，胶囊一变宽就看着偏左、和绿底不齐
            U.TextCenter(g, tip, f, T.GreenDeep, chip);
            U.Text(g, "勾选＝启用：程序点 X 时结束它 · 取消勾选＝只观察不处理（点圆圈即时生效）",
                T.F(8.8f, false), T.Muted,
                new Rectangle(pad, c.Height - 34, c.Width - pad * 2, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        void PaintRight(Graphics g, Card c)
        {
            int pad = 26;
            int w = Math.Min(600, c.Width - pad * 2);
            U.Text(g, "规则设置", T.F(11.5f, true), T.Ink,
                new Rectangle(pad, 20, 240, 26), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, "开关即时生效 · 其它项改完点保存", T.F(9f, false), T.Muted,
                new Rectangle(pad, 46, 360, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            Rule sel = SelectedRule();
            if (sel == null)
            {
                U.Text(g, "还没有可设置的规则", T.F(10f, true), T.Sub,
                    new Rectangle(pad, FY(150), w, 24), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                U.Text(g, "点左上「扫描程序」挑几个，或「手动添加」自己填进程名；有规则后这里会出现设置项",
                    T.F(9f, false), T.Muted, new Rectangle(pad, FY(178), w, 48),
                    TextFormatFlags.Left | TextFormatFlags.WordBreak);
                return;
            }

            ToggleText(g, "启用这条规则", FY(78), w, pad);
            U.Text(g, sel.enabled ? "已启用：这个程序点 X 时会被结束" : "已停用：只观察，不做任何处理",
                T.F(8.8f, false), sel.enabled ? T.Green : T.Muted,
                new Rectangle(pad, FY(104), w - 56, 18), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            LabelTitle(g, "名称", pad, FY(134), w);
            LabelTitle(g, "进程名（每行一个，不用写 .exe）", pad, FY(200), w);
            LabelTitle(g, "触发方式", pad, FY(296), w);
            U.Text(g, "窗口隐藏到托盘时触发；个别程序点 X 是缩到任务栏，打开下面开关一起算关闭",
                T.F(8.6f, false), T.Muted, new Rectangle(pad, FY(314), w, 20),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            ToggleText(g, "缩到任务栏也算关闭（Electron 类程序）", FY(340), w, pad);
            ToggleText(g, "先断开系统代理（加速器 / 代理类需要打开）", FY(378), w, pad);
            ToggleText(g, "先结束它的子进程", FY(414), w, pad);
            LabelTitle(g, "额外结束的进程", pad, FY(470), w - 96);
            // 分组不再靠三条横贯灰线（那是最典型的"廉价灰白"），靠小标题 + 留白分块
        }

        void LabelTitle(Graphics g, string text, int x, int y, int w)
        {
            U.Text(g, text, T.F(9f, false), T.Sub, new Rectangle(x, y, w, 18),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        void ToggleText(Graphics g, string text, int y, int w, int pad)
        {
            U.Text(g, text, T.F(9.5f, false), T.Ink, new Rectangle(pad, y, w - 56, 26),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        int EnabledCount()
        {
            int n = 0;
            foreach (Rule r in cfg.rules) if (r.enabled) n++;
            return n;
        }

        // ---------------- 数据 ----------------
        void LoadConfig()
        {
            filling = true;
            try
            {
                if (File.Exists(AppPaths.ConfigFile))
                {
                    string txt = File.ReadAllText(AppPaths.ConfigFile, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        AppConfig loaded = json.Deserialize<AppConfig>(txt);
                        if (loaded != null) cfg = loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Write("配置读取失败，使用空配置: " + ex.Message);
                cfg = new AppConfig();
            }
            cfg.Normalize();
            ApplyAppearance();

            tgPause.Checked = true;
            filling = false;

            if (!File.Exists(AppPaths.ConfigFile)) SaveConfig(false);
        }

        void SaveConfig(bool logIt)
        {
            try
            {
                File.WriteAllText(AppPaths.ConfigFile, json.Serialize(cfg), Encoding.UTF8);
                if (logIt) Logger.Write("配置已保存，规则 " + cfg.rules.Count + " 条");
            }
            catch (Exception ex) { Logger.Write("配置保存失败: " + ex.Message); }
        }

        void BindList()
        {
            BindList(0);
        }

        int lastRowCount = -1;

        void BindList(int selIndex)
        {
            list.ResetMotion();
            list.Rows.Clear();
            foreach (Rule r in cfg.rules) list.Rows.Add(RowOf(r));
            if (list.Rows.Count == 0) list.SelectedIndex = -1;
            else list.SelectedIndex = Math.Max(0, Math.Min(selIndex, list.Rows.Count - 1));
            list.Invalidate();
            LoadPanel();
            UpdateRunStates();
            // 行数变了才重播错峰进场：单单切选中不该让整列又动一次
            if (list.Rows.Count != lastRowCount) { list.PlayEnter(); lastRowCount = list.Rows.Count; }
            Invalidate();
        }

        // 长按拖动排序：把 from 行整条移到 to 的位置，顺序立刻写盘
        void ReorderRule(int from, int to)
        {
            if (from == to) return;
            if (from < 0 || to < 0 || from >= cfg.rules.Count || to >= cfg.rules.Count) return;
            if (panelDirty)
            {
                Toast("先点「保存修改」再调整顺序，免得编辑内容被丢掉");
                BindList(list.SelectedIndex);
                return;
            }
            Rule moved = cfg.rules[from];
            cfg.rules.RemoveAt(from);
            cfg.rules.Insert(to, moved);
            SaveConfig(false);
            Logger.Write("调整规则顺序：" + moved.name + " → 第 " + (to + 1) + " 位");
            BindList(to);
        }

        GuardRow RowOf(Rule r)
        {
            GuardRow row = new GuardRow();
            row.Title = string.IsNullOrEmpty(r.name) ? "(未命名规则)" : r.name;
            row.Sub = string.Join(", ", r.processes.ToArray())
                + "  ·  仅隐藏到托盘  ·  " + QuitText(r.quitMethod);
            row.Checked = r.enabled;
            row.Dim = !r.enabled;
            row.Badge = "未运行";
            row.Tag = r;

            // 图标：优先用规则里记着的 exe 路径，没记过就在程序运行时反查一次并记住
            string proc0 = r.processes.Count > 0 ? r.processes[0] : "";
            if (string.IsNullOrEmpty(r.exePath) && proc0.Length > 0)
            {
                string found = Rule.ResolveExePath(proc0);
                if (found.Length > 0) r.exePath = found;
            }
            row.Icon = U.AppIcon(r.exePath, proc0, 32);
            return row;
        }

        static string QuitText(string q)
        {
            return "直接结束";
        }

        Rule SelectedRule()
        {
            if (list.SelectedIndex < 0 || list.SelectedIndex >= cfg.rules.Count) return null;
            return cfg.rules[list.SelectedIndex];
        }

        void LoadPanel()
        {
            Rule r = SelectedRule();
            filling = true;
            if (r == null)
            {
                fName.Value = "";
                fProcs.Value = "";
                fExtra.Value = "";
                tgProxy.Checked = false;
                tgChild.Checked = false;
                tgMin.Checked = false;
                tgEnabled.Checked = false;
            }
            else
            {
                fName.Value = r.name;
                fProcs.Value = string.Join(Environment.NewLine, r.processes.ToArray());
                fExtra.Value = string.Join(Environment.NewLine, (r.killExtraProcesses == null ? new List<string>() : r.killExtraProcesses).ToArray());
                tgProxy.Checked = r.resetSystemProxy;
                tgChild.Checked = r.killChildProcesses;
                tgMin.Checked = r.minimizeAsClose;
                tgEnabled.Checked = r.enabled;
            }
            filling = false;

            SetPanelVisible(r != null);
            panelDirty = false;
            RefreshSaveButton();
            Invalidate();
        }

        void SetPanelVisible(bool on)
        {
            fName.Visible = on;
            fProcs.Visible = on;
            fExtra.Visible = on;
            tgProxy.Visible = on;
            tgChild.Visible = on;
            tgMin.Visible = on;
            tgEnabled.Visible = on;
            bSave.Visible = on;
            bDetect.Visible = on;
        }

        void MarkDirty()
        {
            if (filling || syncing) return;
            if (panelDirty || SelectedRule() == null) return;
            panelDirty = true;
            RefreshSaveButton();
        }

        void RefreshSaveButton()
        {
            if (bSave == null) return;
            bool has = SelectedRule() != null;
            string t = !has ? "保存这条设置" : (panelDirty ? "保存修改（未保存）" : "已保存");
            if (bSave.Text != t) { bSave.Text = t; bSave.Invalidate(); }
            bool primary = !has || panelDirty;
            if (bSave.Primary != primary) bSave.Primary = primary;
            bSave.Quiet = has && !panelDirty;
        }

        void OnSelectionChanged()
        {
            if (panelDirty)
            {
                panelDirty = false;
                Toast("已切换规则，未保存的修改被丢弃");
            }
            LoadPanel();
            StartMorph();
        }

        // 规则 6：0.20s 原位缩放，旧内容先消失再浮出新内容，绝不叠影
        void StartMorph()
        {
            if (rightCard == null) return;
            morphT = 0f;
            if (morphTimer == null)
            {
                morphTimer = new Timer();
                morphTimer.Interval = 15;
                morphTimer.Tick += delegate
                {
                    morphT += 15f / 200f;
                    if (morphT >= 1f)
                    {
                        morphT = 1f;
                        morphTimer.Stop();
                    }
                    ApplyMorph();
                };
            }
            ApplyMorph();
            morphTimer.Stop();
            morphTimer.Start();
        }

        void ApplyMorph()
        {
            if (rightCard == null) return;
            // 0–60ms 旧内容淡出到 0；60–100ms 容器微缩；100–200ms 新内容浮出
            float t = morphT;
            float alpha;
            float scale;
            if (t < 0.30f) { alpha = 0f; scale = 0.975f; }
            else
            {
                float k = U.Ease((t - 0.30f) / 0.70f);
                alpha = k;
                scale = 0.975f + 0.025f * k;
            }
            rightCard.ContentAlpha = alpha;
            rightCard.ContentScale = scale;
            rightCard.Invalidate();

            // 输入控件无法单独做透明度，靠"先隐后现"完成无叠影切换：
            // 前 100ms 整体不画，100ms 后与新内容一起浮出
            bool want = SelectedRule() != null;
            if (t < 0.45f)
            {
                if (fName.Visible) SetPanelVisible(false);
            }
            else if (fName.Visible != want)
            {
                SetPanelVisible(want);
            }
        }

        // 启用/停用是唯一「即时生效」的规则属性：写完立刻落盘，并同步左边圆圈与右边开关
        void SetRuleEnabled(int idx, bool on)
        {
            if (idx < 0 || idx >= cfg.rules.Count) return;
            Rule r = cfg.rules[idx];
            if (r.enabled == on) return;

            r.enabled = on;
            if (idx < list.Rows.Count)
            {
                list.Rows[idx].Checked = on;
                list.Rows[idx].Dim = !on;
            }
            syncing = true;
            if (idx == list.SelectedIndex) tgEnabled.Checked = on;
            syncing = false;

            SaveConfig(false);
            Logger.Write((on ? "已启用规则「" : "已停用规则「") + r.name + "」");
            list.Invalidate();
            UpdateRunStates();
            RefreshSaveButton();
            Invalidate();
            Toast((on ? "已启用「" : "已停用「") + r.name + "」");
        }

        static List<string> SplitLines(string text)
        {
            List<string> res = new List<string>();
            if (string.IsNullOrEmpty(text)) return res;
            foreach (string raw in text.Split(new char[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = raw.Trim();
                if (t.Length == 0) continue;
                if (t.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 4);
                if (!res.Contains(t)) res.Add(t);
            }
            return res;
        }

        void ApplyPanel()
        {
            Rule r = SelectedRule();
            if (r == null) { Toast("先选中左边一条规则"); return; }
            List<string> procs = SplitLines(fProcs.Value);
            if (procs.Count == 0) { Toast("进程名不能为空"); return; }

            r.name = fName.Value.Trim().Length == 0 ? procs[0] : fName.Value.Trim();
            r.processes = procs;
            r.killExtraProcesses = SplitLines(fExtra.Value);
            r.trigger = "hidden";
            r.quitMethod = "kill";
            r.resetSystemProxy = tgProxy.Checked;
            r.killChildProcesses = tgChild.Checked;
            r.minimizeAsClose = tgMin.Checked;
            r.enabled = tgEnabled.Checked;

            GuardRow row = list.Rows[list.SelectedIndex];
            GuardRow fresh = RowOf(r);
            row.Title = fresh.Title;
            row.Sub = fresh.Sub;
            row.Checked = fresh.Checked;
            row.Dim = fresh.Dim;

            SaveConfig(true);
            list.Invalidate();
            UpdateRunStates();
            panelDirty = false;
            RefreshSaveButton();
            Invalidate();
            Toast("已保存「" + r.name + "」");
        }

        // 额外结束的进程：探测目标程序当前在跑的子进程，追加进输入框（仍需点保存才落盘）
        void DetectExtras()
        {
            Rule r = SelectedRule();
            if (r == null) { Toast("先选中左边一条规则"); return; }

            List<string> procs = SplitLines(fProcs.Value);
            if (procs.Count == 0) { Toast("先在「进程名」里填好主进程，再检测子进程"); return; }

            List<string> found = Watcher.FindChildNames(procs);
            if (found.Count == 0)
            {
                Toast("没检测到子进程 —— 先把 " + procs[0] + " 运行起来再点一次");
                Logger.Write("自动检测额外进程：" + procs[0] + " 当前无子进程");
                return;
            }

            List<string> cur = SplitLines(fExtra.Value);
            List<string> add = new List<string>();
            foreach (string n in found)
                if (!cur.Contains(n)) { cur.Add(n); add.Add(n); }

            if (add.Count == 0)
            {
                Toast("这 " + found.Count + " 个子进程已经都在列表里了");
                return;
            }

            fExtra.Value = string.Join(Environment.NewLine, cur.ToArray());
            MarkDirty();
            RefreshSaveButton();
            Logger.Write("自动检测额外进程：" + string.Join(", ", add.ToArray()));
            Toast("检测到 " + add.Count + " 个：" + string.Join(", ", add.ToArray()) + "（点保存生效）");
        }

        void OnRowChecked()
        {
            if (filling || syncing) return;
            bool changed = false;
            for (int i = 0; i < list.Rows.Count && i < cfg.rules.Count; i++)
            {
                if (cfg.rules[i].enabled != list.Rows[i].Checked)
                {
                    cfg.rules[i].enabled = list.Rows[i].Checked;
                    changed = true;
                    Logger.Write((list.Rows[i].Checked ? "已启用规则「" : "已停用规则「") + cfg.rules[i].name + "」");
                }
                list.Rows[i].Dim = !list.Rows[i].Checked;
            }
            Rule sel = SelectedRule();
            if (sel != null)
            {
                syncing = true;
                tgEnabled.Checked = sel.enabled;
                syncing = false;
            }
            list.Invalidate();
            if (!changed) return;
            SaveConfig(false);
            UpdateRunStates();
            RefreshSaveButton();
            Invalidate();
            if (sel != null) Toast((sel.enabled ? "已启用「" : "已停用「") + sel.name + "」");
        }

        // ---------------- 操作 ----------------
        void DoScan()
        {
            HashSet<string> existing = new HashSet<string>();
            foreach (Rule r in cfg.rules)
                if (r != null && r.processes != null)
                    foreach (string p in r.processes)
                        if (!string.IsNullOrEmpty(p)) existing.Add(p.Trim().ToLowerInvariant());

            using (ScanForm dlg = new ScanForm(existing, selfName))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                foreach (ScanItem item in dlg.SelectedItems)
                {
                    string proc = item.Proc;
                    Rule r = new Rule();
                    r.name = proc;
                    r.processes.Add(proc);
                    r.exePath = item.Path;
                    r.trigger = "hidden";
                    r.quitMethod = "kill";
                    r.enabled = true;
                    string low = proc.ToLowerInvariant();
                    if (low.Contains("clash") || low.Contains("v2ray") || low.Contains("sakura")
                        || low.Contains("sing") || low.Contains("proxy") || low.Contains("acceler"))
                        r.resetSystemProxy = true;
                    cfg.rules.Add(r);
                }
                SaveConfig(true);
                BindList();
                if (dlg.SelectedItems.Count > 0)
                {
                    Toast("已加入 " + dlg.SelectedItems.Count + " 个程序");
                    // 规则 7：跨区操作留一条飞行轨迹，一眼看出"东西从扫描窗落到列表里"
                    Point from = bScan.PointToScreen(new Point(bScan.Width / 2, bScan.Height / 2));
                    int idx = Math.Max(0, cfg.rules.Count - dlg.SelectedItems.Count);
                    Point to = list.PointToScreen(new Point(list.Width / 2,
                        Math.Min(list.Height - 30, idx * list.RowHeight + list.RowHeight / 2)));
                    FlyLayer.Launch(from, to, null);
                }
            }
        }

        void DoAddManual()
        {
            Rule r = new Rule();
            r.name = "新规则";
            r.enabled = false;
            cfg.rules.Add(r);
            SaveConfig(true);
            BindList();
            list.SelectedIndex = cfg.rules.Count - 1;
            list.Invalidate();
            LoadPanel();
            fName.Box.Focus();
            fName.Box.SelectAll();
            Point p0 = bAdd.PointToScreen(new Point(bAdd.Width / 2, bAdd.Height / 2));
            int li = Math.Max(0, list.Rows.Count - 1);
            Point p1 = list.PointToScreen(new Point(list.Width / 2,
                Math.Min(list.Height - 30, li * list.RowHeight + list.RowHeight / 2)));
            FlyLayer.Launch(p0, p1, null);
        }

        void DoDelete()
        {
            if (list.SelectedIndex < 0) { Toast("先在左边选中一条规则"); return; }
            DeleteRule(list.SelectedIndex);
        }

        void ShowRowMenu(int index)
        {
            if (index < 0 || index >= cfg.rules.Count) return;
            if (list.SelectedIndex != index)
            {
                list.SelectedIndex = index;
                list.Invalidate();
                OnSelectionChanged();
            }

            MiniMenu m = new MiniMenu();
            ToolStripItem itTog = m.Items.Add(cfg.rules[index].enabled
                ? "停用这条（点 X 不再处理）"
                : "启用这条（点 X 后结束进程）");
            itTog.Click += delegate { SetRuleEnabled(index, !cfg.rules[index].enabled); };
            ToolStripItem itDel = m.Items.Add("删除这条");
            itDel.ForeColor = Color.FromArgb(203, 72, 52);
            itDel.Click += delegate { DeleteRule(index); };
            m.Items.Add(new ToolStripSeparator());
            ToolStripItem itAdd = m.Items.Add("手动添加一条");
            itAdd.Click += delegate { DoAddManual(); };
            m.Show(list, list.PointToClient(Cursor.Position));
        }

        void DeleteRule(int idx)
        {
            if (idx < 0 || idx >= cfg.rules.Count) return;
            Rule gone = cfg.rules[idx];
            string nm = gone.name;
            // 能撤销就不弹二次确认：直接删掉，回执上留一颗「撤销」，6 秒内点回来就行
            cfg.rules.RemoveAt(idx);
            SaveConfig(true);
            Logger.Write("已删除规则「" + nm + "」");
            BindList();
            if (list.Rows.Count > 0) list.SelectedIndex = Math.Min(idx, list.Rows.Count - 1);
            list.Invalidate();
            LoadPanel();
            toast.ShowToast("已删除「" + ShortName(nm) + "」", "撤销", delegate
            {
                if (!cfg.rules.Contains(gone))
                {
                    int at = Math.Max(0, Math.Min(idx, cfg.rules.Count));
                    cfg.rules.Insert(at, gone);
                }
                SaveConfig(true);
                BindList(idx);
                Logger.Write("已撤销删除：「" + nm + "」");
                toast.ShowToast("已恢复「" + ShortName(nm) + "」");
            });
        }

        static string ShortName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "这条规则";
            return s.Length > 12 ? s.Substring(0, 12) + "…" : s;
        }

        void OpenLog()
        {
            try
            {
                if (!File.Exists(AppPaths.LogFile)) File.WriteAllText(AppPaths.LogFile, "", Encoding.UTF8);
                Process.Start("notepad.exe", "\"" + AppPaths.LogFile + "\"");
            }
            catch (Exception ex) { MessageBox.Show(this, "打开日志失败: " + ex.Message); }
        }

        // ---------------- 外观与设置 ----------------
        internal void ApplyAppearance()
        {
            Appearance.Apply(cfg);
            Logger.Write("外观：" + Appearance.Describe(cfg));
            T.Reskin(this);   // 像素风用点阵宋体，其它主题回雅黑；控件里存的字号规格不变
            // 像素风底下一片青草，状态小字必须换成深墨绿，不然 9pt 点阵压在草上几乎看不见
            if (lbStatus != null) lbStatus.ForeColor = Appearance.Pixel ? Color.FromArgb(26, 54, 38) : T.Muted;
            if (listCard != null) { listCard.Stripe = Appearance.Pixel ? T.PxC(0) : Color.Empty; listCard.DropBack(); }
            if (rightCard != null) { rightCard.Stripe = Appearance.Pixel ? T.PxC(2) : Color.Empty; rightCard.DropBack(); }
            if (list != null) list.Invalidate();
            if (trayMenu != null)
            {
                trayMenu.BackColor = T.Pixel ? T.PxCard : (Appearance.Flat ? Color.FromArgb(252, 253, 255) : Color.White);
                trayMenu.Refresh();
            }
            DropGlow();
            if (bSet != null) { bSet.Invalidate(); bExit.Invalidate(); }
            Invalidate(true);
        }

        internal AppConfig Cfg { get { return cfg; } }
        internal void SaveAndRefresh()
        {
            SaveConfig(true);
            BindList(list.SelectedIndex);
            ApplyAppearance();
            UpdateStatus();
        }
        internal void SettingsToast(string s) { Toast(s); }
        internal void RewireWatcher() { watcher.Config = cfg; }
        internal void ToastNow(string s) { Toast(s); }

        void OpenSettings()
        {
            if (settings != null && !settings.IsDisposed) { settings.Activate(); return; }
            settings = new SettingsForm(this, cfg,
                delegate { SaveAndRefresh(); },
                delegate { ApplyAppearance(); Logger.Write("外观已更新：" + Appearance.Describe(cfg)); });
            settings.Show(this);
        }

        // ---------------- 状态 ----------------
        void SafeTick()
        {
            try { watcher.Tick(); } catch (Exception ex) { Logger.Write("监听异常: " + ex.Message); }
            tickCount++;
            if (tickCount % 3 != 0) return;
            UpdateRunStates();
            UpdateStatus();
        }

        void UpdateRunStates()
        {
            bool changed = false;
            foreach (GuardRow row in list.Rows)
            {
                Rule r = row.Tag as Rule;
                if (r == null) continue;
                int count = 0;
                foreach (string p in r.processes)
                {
                    string pn = p.Trim();
                    if (pn.Length == 0) continue;
                    if (pn.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) pn = pn.Substring(0, pn.Length - 4);
                    Process[] found = null;
                    try { found = Process.GetProcessesByName(pn); if (found != null) count += found.Length; }
                    catch { }
                    finally { if (found != null) foreach (Process fp in found) if (fp != null) fp.Dispose(); }
                }

                string badge;
                Color fg, bg;
                if (!r.enabled) { badge = "已停用"; fg = T.Muted; bg = T.Chip; }
                else if (count > 0) { badge = "运行中"; fg = T.Green; bg = T.GreenSoft; }
                else { badge = "未运行"; fg = T.Green; bg = T.GreenSoft; }

                if (row.Badge != badge) { row.Badge = badge; row.BadgeFg = fg; row.BadgeBg = bg; changed = true; }
            }
            if (changed) list.Invalidate();
        }

        void UpdateStatus()
        {
            string proxy = "关";
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                    if (k != null && Convert.ToInt32(k.GetValue("ProxyEnable", 0)) == 1) proxy = "开";
            }
            catch { }

            string txt = (watcher.Paused ? "监听已暂停" : "监听运行中")
                + "   ·   规则 " + cfg.rules.Count + " 条，启用 " + EnabledCount()
                + "   ·   系统代理 " + proxy;

            if (lbStatus.Text != txt)
            {
                lbStatus.Text = txt;
                LayoutAll();
            }

            string lp = watcher.Paused ? "已暂停" : "监听中";
            if (lbPause.Text != lp)
            {
                lbPause.Text = lp;
                lbPause.ForeColor = watcher.Paused ? T.Orange : T.Green;
                LayoutAll();
            }

            // Alert 只在真的暂停时挂出来；恢复之后自动收起，不占用列表高度
            if (alert != null && alert.Visible != watcher.Paused)
            {
                if (watcher.Paused) alert.Reveal("监听已暂停：程序点 X 不会被处理", "继续监听", delegate
                {
                    if (!tgPause.Checked) tgPause.Checked = true;
                    toast.ShowToast("监听已恢复");
                });
                else alert.Visible = false;
                LayoutAll();
            }
            BumpStats();
            if (tgPause.Checked == watcher.Paused)
            {
                filling = true;
                tgPause.Checked = !watcher.Paused;
                filling = false;
            }
            RefreshTrayIcon();
        }

        void Toast(string text)
        {
            // 规则 9：完成一条任务用星花 + 时间戳，不划线、不弹窗打断
            toast.ShowToast(text);
        }

        // 排障用：把某一层弹层直接摊出来（--demo=alert|toast|pop|tip），方便截图核对主题
        internal void PlayDemo(string kind)
        {
            switch (kind)
            {
                case "alert":
                    watcher.Paused = true;
                    UpdateStatus();
                    break;
                case "toast":
                    toast.ShowToast("已删除「SakuraCat 加速器」", "撤销", delegate { });
                    break;
                case "pop":
                    Pop.Confirm(bDel, "删除这条规则？",
                        "「SakuraCat 加速器」会从守卫名单里移除，删完 6 秒内还能撤销。", "删除", true, null);
                    break;
                case "tip":
                    Pop.Tip(bScan, "扫一遍正在运行的程序，勾谁就守谁");
                    break;
            }
            Logger.Write("--demo=" + kind);
        }

        // ---------------- 汇总数字递增 ----------------
        int StatEn()
        {
            if (statT >= 1f || T.ReduceMotion) return Math.Max(0, statToEn);
            return Math.Max(0, (int)Math.Round(statFromEn + (statToEn - statFromEn) * U.Ease(statT)));
        }

        int StatAll()
        {
            if (statT >= 1f || T.ReduceMotion) return Math.Max(0, statToAll);
            return Math.Max(0, (int)Math.Round(statFromAll + (statToAll - statFromAll) * U.Ease(statT)));
        }

        void BumpStats()
        {
            int en = EnabledCount(), all = cfg.rules.Count;
            if (statToEn < 0 || statToAll < 0)
            {
                statToEn = en; statToAll = all;
                statFromEn = en; statFromAll = all;
                statT = 1f;
                return;
            }
            if (en == statToEn && all == statToAll) return;
            statFromEn = StatEn(); statFromAll = StatAll();
            statToEn = en; statToAll = all;
            if (T.ReduceMotion) { statT = 1f; Invalidate(); return; }
            statT = 0f;
            if (statTimer == null)
            {
                statTimer = new Timer();
                statTimer.Interval = 16;
                statTimer.Tick += delegate
                {
                    statT += 0.075f;
                    if (statT >= 1f) { statT = 1f; statTimer.Stop(); }
                    if (listCard != null) listCard.Invalidate();   // 汇总胶囊在左卡卡头里，重画它那一层就够
                };
            }
            statTimer.Stop();
            statTimer.Start();
        }

        // ---------------- 自启 ----------------
        static bool IsAutostartOn()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue(RunValue) != null;
            }
            catch { return false; }
        }

        // Run 里登记的那整条命令；没登记就是空串
        static string AutostartCommand()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k == null ? "" : ((k.GetValue(RunValue) as string) ?? "");
            }
            catch { return ""; }
        }

        // 从命令行里抠出 exe 路径（带不带引号都认）
        static string AutostartExe(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return "";
            string s = cmd.Trim();
            if (s.StartsWith("\""))
            {
                int e = s.IndexOf('"', 1);
                return e > 1 ? s.Substring(1, e - 1) : s.Trim('"');
            }
            int sp = s.IndexOf(' ');
            return sp > 0 ? s.Substring(0, sp) : s;
        }

        // 只写注册表，成功返回 true；失败留日志不弹窗（启动时的自动纠偏要用）
        bool WriteAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return false;
                    if (on) k.SetValue(RunValue, "\"" + Application.ExecutablePath + "\" --tray", RegistryValueKind.String);
                    else if (k.GetValue(RunValue) != null) k.DeleteValue(RunValue, false);
                }
                return true;
            }
            catch (Exception ex) { Logger.Write("写开机自启失败：" + ex.Message); return false; }
        }

        // 程序被挪过目录、换过安装位置之后，Run 里还是旧路径 → 开机根本拉不起来，这里自动纠偏
        internal void SyncAutostartPath()
        {
            try
            {
                string cmd = AutostartCommand();
                if (cmd.Length == 0) return;                        // 没开自启就不用管
                string oldExe = AutostartExe(cmd);
                string now = Application.ExecutablePath;
                if (string.Equals(oldExe, now, StringComparison.OrdinalIgnoreCase)) return;
                if (WriteAutostart(true)) Logger.Write("自启路径已修正：" + oldExe + " → " + now);
            }
            catch { }
        }

        internal bool AutostartOn() { return IsAutostartOn(); }

        // 启动页要显示「当前登记的命令」，让状态可核对
        internal string AutostartHint()
        {
            string cmd = AutostartCommand();
            return cmd.Length == 0 ? "还没写入开机自启" : cmd;
        }

        // 返回是否真的写进去了：开关失败要回弹，不能只是变个颜色
        internal bool Autostart(bool on)
        {
            bool ok = WriteAutostart(on);
            Logger.Write(ok ? (on ? "已开启开机自启 → " + Application.ExecutablePath : "已关闭开机自启")
                            : (on ? "开启开机自启失败" : "关闭开机自启失败"));
            if (!ok)
                MessageBox.Show(this, (on ? "开启" : "关闭") + "开机自启失败：没能写进 HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run，详情见日志。", "CloseGuard");
            return ok;
        }
        // ---------------- 窗口状态 ----------------
        string BoundsFile { get { return Path.Combine(AppPaths.Dir, "window.txt"); } }

        void SaveBounds()
        {
            try
            {
                if (WindowState == FormWindowState.Minimized) return;
                File.WriteAllText(BoundsFile, Left + "," + Top + "," + Width + "," + Height, Encoding.UTF8);
            }
            catch { }
        }

        void RestoreWinBounds()
        {
            try
            {
                if (!File.Exists(BoundsFile)) return;
                string[] p = File.ReadAllText(BoundsFile, Encoding.UTF8).Split(',');
                if (p.Length != 4) return;
                int l, t, w, h;
                if (!int.TryParse(p[0], out l) || !int.TryParse(p[1], out t)
                    || !int.TryParse(p[2], out w) || !int.TryParse(p[3], out h)) return;
                if (w < MinimumSize.Width || h < MinimumSize.Height) return;
                Rectangle r = new Rectangle(l, t, w, h);
                bool visible = false;
                foreach (Screen s in Screen.AllScreens)
                    if (s.WorkingArea.IntersectsWith(r)) visible = true;
                if (!visible) return;
                Bounds = r;
            }
            catch { }
        }

        void BeginFade()
        {
            Opacity = 0;
            fadeStep = 0;
            Timer t = new Timer();
            t.Interval = 15;
            t.Tick += delegate
            {
                fadeStep++;
                double v = fadeStep / 18.0;
                if (v >= 1) { Opacity = 1; t.Stop(); t.Dispose(); return; }
                Opacity = U.Ease((float)v);
            };
            t.Start();
        }

        void RestoreFromTray()
        {
            Anim.Resume();
            Show();
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            TopMost = false;
            Activate();
            Opacity = 1;
        }

        void HideToTray(bool notify)
        {
            try { Transient.CloseAll(); } catch { }
            Anim.Pause();
            SaveBounds();
            Hide();
            ShowInTaskbar = false;
            if (notify && tray != null)
            {
                tray.BalloonTipTitle = "CloseGuard 还在运行";
                tray.BalloonTipText = "它得常驻才能帮你「点 X 就退出」。右键托盘图标可以打开或退出。";
                tray.ShowBalloonTip(2500);
            }
        }

        void RealExit()
        {
            SaveBounds();
            Anim.Stop();
            try { if (timer != null) timer.Stop(); } catch { }
            try { if (trayHitTimer != null) trayHitTimer.Stop(); } catch { }
            try { if (morphTimer != null) morphTimer.Stop(); } catch { }
            if (themeWired)
            {
                try { SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged; } catch { }
                themeWired = false;
            }
            try { if (tray != null) { tray.Visible = false; tray.Dispose(); } } catch { }
            TrayIcons.DisposeCache();
            try { if (appIcon != null) appIcon.Dispose(); } catch { }
            Application.Exit();
        }
    }

    // ==================== 扫描窗口 ====================
    // 列出正在跑、且点 X 不真退出的程序：带真实图标、状态胶囊、勾选后添加
    public class ScanForm : GlowForm
    {
        readonly GuardList list;
        readonly HashSet<string> existing;
        readonly string selfName;
        readonly Card card;
        readonly FlatBtn bOk, bAll, bNone, bCancel;
        public List<ScanItem> SelectedItems = new List<ScanItem>();
        int canAdd;

        public ScanForm(HashSet<string> existingProcs, string self)
        {
            existing = existingProcs;
            selfName = self;
            Text = "扫描程序";
            ClientSize = new Size(720, 620);
            MinimumSize = new Size(640, 520);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            TopMost = false;
            Icon = U.LoadAppIcon();

            card = new Card();
            card.Backing = Color.FromArgb(248, 252, 255);
            card.Shadow = false;
            card.Frosted = true;
            card.Radius = T.ROuter;
            card.CausticTint = T.CausticBlue;
            card.Content = delegate(Graphics g, Card c) { PaintHead(g, c); };
            Controls.Add(card);

            list = new GuardList();
            list.RowHeight = 56;
            list.ClickRowToggles = true;
            list.EmptyTitle = "没扫到可以管的程序";
            list.EmptySub = "看起来每个程序点 X 都会乖乖退出";
            list.CheckChanged += delegate { UpdateCount(); };
            Controls.Add(list);

            bOk = new FlatBtn(); bOk.Backing = card.Backing; bOk.Text = "添加所选"; bOk.Primary = true; bOk.Width = 116; bOk.Height = 38; bOk.Radius = 11;
            bOk.Click += delegate { Accept(); };
            // 这两颗和「添加所选」同一档外观、同一套勾选逻辑，只是作用范围不同：全选 / 全不选
            bAll = new FlatBtn(); bAll.Backing = card.Backing; bAll.Text = "全选可添加"; bAll.Width = 116; bAll.Height = 38; bAll.Radius = 11;
            bAll.Click += delegate
            {
                foreach (GuardRow row in list.Rows)
                {
                    ScanItem it = row.Tag as ScanItem;
                    if (it != null && !it.Exists) row.Checked = true;
                }
                list.Invalidate();
                UpdateCount();
            };
            bNone = new FlatBtn(); bNone.Backing = card.Backing; bNone.Text = "取消全选"; bNone.Width = 104; bNone.Height = 38; bNone.Radius = 11;
            bNone.Click += delegate
            {
                foreach (GuardRow row in list.Rows) row.Checked = false;
                list.Invalidate();
                UpdateCount();
            };
            bCancel = new FlatBtn(); bCancel.Backing = card.Backing; bCancel.Text = "取消"; bCancel.Width = 84; bCancel.Height = 38; bCancel.Radius = 11;
            bCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(bOk);
            Controls.Add(bAll);
            Controls.Add(bNone);
            Controls.Add(bCancel);

            list.BringToFront();
            bOk.BringToFront(); bAll.BringToFront(); bNone.BringToFront(); bCancel.BringToFront();

            Load += delegate { LayoutScan(); Refresh_(); };
            Resize += delegate { LayoutScan(); };
        }

        void LayoutScan()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            int pad = 26;
            card.SetBounds(pad, pad, W - pad * 2, H - pad * 2);
            // 列表左/右各留 22，正好落在卡片的同心圆角里，四角不会顶着圆角露直角
            list.SetBounds(card.Left + 22, card.Top + 78, card.Width - 44, card.Height - 78 - 76);
            bOk.SetBounds(card.Right - 24 - 116, card.Bottom - 24 - 38, 116, 38);
            bCancel.SetBounds(bOk.Left - 8 - 84, card.Bottom - 24 - 38, 84, 38);
            bNone.SetBounds(bCancel.Left - 8 - 104, card.Bottom - 24 - 38, 104, 38);
            bAll.SetBounds(bNone.Left - 8 - 116, card.Bottom - 24 - 38, 116, 38);
        }

        // 卡片背后再加一层彩光晕：窗口四周留白里能看见光，卡片边缘的玻璃才有东西可折
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!T.ReduceTransparency && card != null)
            {
                Rectangle c = card.Bounds;
                U.Blob(g, new Rectangle(c.Left - 90, c.Top - 110, 460, 420), Color.FromArgb(74, 56, 152, 255));
                U.Blob(g, new Rectangle(c.Right - 330, c.Top - 80, 420, 380), Color.FromArgb(56, 255, 166, 108));
                U.Blob(g, new Rectangle(c.Left - 30, c.Bottom - 300, 520, 400), Color.FromArgb(58, 36, 200, 150));
            }
            base.OnPaint(e);
        }

        void PaintHead(Graphics g, Card c)
        {
            U.Text(g, "扫描程序", T.F(13.5f, true), T.Ink,
                new Rectangle(26, 20, 300, 28), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            U.Text(g, "系统自带组件已排除；已经在列表里的会灰掉，勾选后点右下角添加",
                T.F(9f, false), T.Muted,
                new Rectangle(26, 52, 560, 20), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            // 右上角一枚汇总胶囊：一眼看到"现在还能加几个"
            string tip = canAdd > 0 ? ("可添加 " + canAdd + " 个") : "没有新程序";
            Font cf = T.F(8.8f, false);
            int tw = TextRenderer.MeasureText(tip, cf).Width + 22;
            Rectangle chip = new Rectangle(c.Width - 26 - tw, 24, tw, 22);
            Color cbg = canAdd > 0 ? Color.FromArgb(232, 248, 240) : T.Chip;
            Color cfgc = canAdd > 0 ? T.GreenDeep : T.Muted;
            U.Fill(g, chip, 11, cbg);
            using (System.Drawing.StringFormat sf = new System.Drawing.StringFormat())
            {
                sf.Alignment = System.Drawing.StringAlignment.Center;
                sf.LineAlignment = System.Drawing.StringAlignment.Center;
                using (SolidBrush sb = new SolidBrush(cfgc))
                    g.DrawString(tip, cf, sb, new RectangleF(chip.X, chip.Y, chip.Width, chip.Height), sf);
            }
        }

        void UpdateCount()
        {
            int picked = 0;
            foreach (GuardRow r in list.Rows) if (r.Checked) picked++;
            Text = "扫描程序 · 已选 " + picked + " 个";
        }

        void Refresh_()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                List<ScanItem> items = AppScanner.Scan(existing, selfName);
                list.Clear();
                canAdd = 0;
                foreach (ScanItem it in items)
                {
                    GuardRow row = new GuardRow();
                    row.Title = it.Proc;
                    row.Sub = it.Exists ? (it.Title + "  ·  已经在列表里了") : it.Title;
                    row.Checked = false;
                    row.Dim = it.Exists;
                    row.Tag = it;
                    row.Icon = U.AppIcon(it.Path, it.Proc, 32);
                    if (it.Exists) { row.Badge = "已在列表"; row.BadgeFg = T.Muted; row.BadgeBg = T.Chip; }
                    else if (it.State == "正常显示") { row.Badge = "正常窗口"; row.BadgeFg = T.Sub; row.BadgeBg = T.Chip; }
                    else if (it.State == "最小化残留") { row.Badge = "最小化残留"; row.BadgeFg = T.Orange; row.BadgeBg = T.OrangeSoft; }
                    else { row.Badge = "藏在托盘"; row.BadgeFg = T.Accent; row.BadgeBg = T.AccentSoft; }
                    if (!it.Exists) canAdd++;
                    list.Rows.Add(row);
                }
                list.Invalidate();
                card.Invalidate();
                UpdateCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "扫描失败: " + ex.Message, "提示");
            }
            Cursor = Cursors.Default;
        }

        void Accept()
        {
            SelectedItems.Clear();
            foreach (GuardRow row in list.Rows)
            {
                ScanItem it = row.Tag as ScanItem;
                if (it == null || it.Exists) continue;
                if (row.Checked) SelectedItems.Add(it);
            }
            if (SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "没有勾选任何程序。", "提示");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

















