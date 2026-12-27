# Real window checks of the Avalonia application on a hosted GitHub Windows runner.
#
# The script starts the published application with --demo in the desktop session of the runner. It puts Windows into
# each state (light, dark, four contrast themes), waits until the open window follows the state, takes a real capture
# of the screen (CopyFromScreen), measures the pixels against the system colors and against the contrast rules,
# reads the UI Automation tree, and saves a PNG of each state.
#
# Then, for each display scale (100 as the reference, 125, 150 and 200 percent), it sets the screen mode that allows the
# scale and the scale itself (DisplayConfigSetDeviceInfo type -4, no sign-out), starts the application fresh with --demo
# and checks the window: its DPI, the size of the controls, the text rectangles against the glyph pixels, the buttons of
# the command bar and the details pane, the focus ring of the first tab stop, the contrast, and the minimum size.
#
# It changes the settings of Windows (theme, contrast theme, screen mode, display scale), so it runs only on a hosted GitHub runner.
# It stops at once on any other computer. The script is for Windows PowerShell 5.1 (powershell.exe): the .NET Framework
# has the UI Automation client that PowerShell 7 does not have.
param(
    [Parameter(Mandatory = $true)][string]$AppDir,
    [string]$OutDir = 'real-window-results',
    [string]$Leg = 'x64'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

# The guard: never change a setting of a PC that is not a disposable hosted runner.
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or -not $env:GITHUB_RUN_ID -or $env:RUNNER_NAME -notlike 'GitHub Actions*') {
    throw 'This script changes the theme, the contrast theme and the display mode of Windows. It runs only on a GitHub-hosted runner (GITHUB_ACTIONS, RUNNER_ENVIRONMENT=github-hosted, GITHUB_RUN_ID and a runner name that starts with GitHub Actions).'
}

Add-Type -AssemblyName System.Drawing, System.Windows.Forms, WindowsBase, UIAutomationClient, UIAutomationTypes
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public class Stat
{
    public int Count;
    public int Mode;
    public int Far;
    public double Ratio;
}

public class Img
{
    public int W, H;
    public int[] P;
    public Bitmap Bmp;

    public static Img Grab(int x, int y, int w, int h)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
            g.CopyFromScreen(x, y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
        var i = new Img();
        i.W = w; i.H = h; i.Bmp = b; i.P = new int[w * h];
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(d.Scan0, i.P, 0, w * h);
        b.UnlockBits(d);
        return i;
    }

    public void Save(string path) { Bmp.Save(path, ImageFormat.Png); }

    public static Img Load(string path)
    {
        var src = new Bitmap(path);
        var i = Grab(src);
        src.Dispose();
        return i;
    }

    static Img Grab(Bitmap src)
    {
        int w = src.Width, h = src.Height;
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, w, h);
        var i = new Img();
        i.W = w; i.H = h; i.Bmp = b; i.P = new int[w * h];
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(d.Scan0, i.P, 0, w * h);
        b.UnlockBits(d);
        return i;
    }

    static int Dist(int a, int b)
    {
        return Math.Max(Math.Abs(((a >> 16) & 255) - ((b >> 16) & 255)),
                Math.Max(Math.Abs(((a >> 8) & 255) - ((b >> 8) & 255)), Math.Abs((a & 255) - (b & 255))));
    }

    // Glyph pixels: a channel differs by 48 or more from the most common color of the rectangle of a text.
    // A text runs past its box when the glyph pixels go on without a gap from the edge of the rectangle to 3 pixels
    // outside it (a neighbor, an outline or a scroll bar has a gap). Returns "" for a text that stays in its box, or
    // "n/a" when the rectangle is too close to the edge of the capture.
    public string Overflow(int x, int y, int w, int h)
    {
        if (x < 4 || y < 4 || x + w + 4 > W || y + h + 4 > H || w < 3 || h < 3) return "n/a";
        int mode = Region(x, y, w, h).Mode;
        var r = new List<string>();
        if (Run(mode, x + w - 1, y, 1, 0, h, true, 4)) r.Add("right");
        if (Run(mode, x, y, -1, 0, h, true, 4)) r.Add("left");
        if (Run(mode, x, y + h - 1, 0, 1, w, false, 4)) r.Add("below");
        if (Run(mode, x, y, 0, -1, w, false, 4)) r.Add("above");
        return string.Join(",", r.ToArray());
    }

    // True when each of `steps` lines (columns when vertical, rows otherwise) from the first line, in the direction
    // (dx, dy), holds a glyph pixel. The first line is the edge line (x0, y0) of the rectangle, `len` pixels long.
    bool Run(int mode, int x0, int y0, int dx, int dy, int len, bool vertical, int steps)
    {
        for (int s = 0; s < steps; s++)
        {
            bool any = false;
            for (int t = 0; t < len && !any; t++)
            {
                int px = vertical ? x0 + dx * s : x0 + t, py = vertical ? y0 + t : y0 + dy * s;
                if (px < 0 || py < 0 || px >= W || py >= H) continue;
                if (Dist(P[py * W + px] & 0xFFFFFF, mode) >= 48) any = true;
            }
            if (!any) return false;
        }
        return true;
    }

    public static Img FromBitmap(Bitmap src) { return Grab(src); }

    // The vertical run of pixels through (x, y) that differ from the same pixels of the capture `before` (the fill of a hovered button)
    // by 3 or more: top and bottom row (inclusive), or null when the pixel does not differ.
    public int[] ChangedSpan(Img before, int x, int y)
    {
        if (before == null || before.W != W || before.H != H || x < 0 || y < 0 || x >= W || y >= H) return null;
        if (Dist(P[y * W + x] & 0xFFFFFF, before.P[y * W + x] & 0xFFFFFF) < 3) return null;
        int t = y, b = y;
        while (t > 0 && Dist(P[(t - 1) * W + x] & 0xFFFFFF, before.P[(t - 1) * W + x] & 0xFFFFFF) >= 3) t--;
        while (b < H - 1 && Dist(P[(b + 1) * W + x] & 0xFFFFFF, before.P[(b + 1) * W + x] & 0xFFFFFF) >= 3) b++;
        return new int[] { t, b };
    }

    // True when a glyph width is clearly narrower than expected: more than max(2.5 px, 4 %) short, so 3 px or more (the widest difference of the labels at 125, 150 and 200 % was 2 px, of 32 px)
    public static bool LabelShort(int glyphWidth, double expected) { return glyphWidth < expected - Math.Max(2.5, 0.04 * expected); }

    bool Ink(int mode, int px, int py)
    {
        if (px < 0 || py < 0 || px >= W || py >= H) return false;
        return Dist(P[py * W + px] & 0xFFFFFF, mode) >= 48;
    }

    // Rows (y0..y1 exclusive) that hold a glyph pixel in the columns xa..xb
    int InkRows(int mode, int xa, int xb, int y0, int y1)
    {
        int n = 0;
        for (int j = y0; j < y1; j++)
        {
            for (int i = xa; i <= xb; i++) if (Ink(mode, i, j)) { n++; break; }
        }
        return n;
    }

    // Columns (x0..x1 exclusive) that hold a glyph pixel in the rows ya..yb
    int InkCols(int mode, int ya, int yb, int x0, int x1)
    {
        int n = 0;
        for (int i = x0; i < x1; i++)
        {
            for (int j = ya; j <= yb; j++) if (Ink(mode, i, j)) { n++; break; }
        }
        return n;
    }

    // A text that is cut: glyph pixels at the edge of the area that the text may use (the clip: the rectangle of the text cut by
    // the rectangles of its parents), with no glyph pixel just outside that edge. The text rectangle (x, y, w, h) reaches past
    // the clip edge by 3 pixels or more when a parent cuts the text; the sides are then "left", "right", "above", "below".
    // A text that is cut at the edge of its own rectangle cannot be told from a text that ends there: the glyph width against
    // the width at 100 % (LabelShort) finds it. A cut that falls in the gap between two letters is not found by Clipped.
    public string Clipped(int x, int y, int w, int h, int cl, int ct, int cr, int cb)
    {
        if (x < 4 || y < 4 || x + w + 4 > W || y + h + 4 > H || w < 6 || h < 6 || cr - cl < 6 || cb - ct < 6) return "n/a";
        int mode = Region(x, y, w, h).Mode;
        var r = new List<string>();
        int ya = Math.Max(ct, y), yb = Math.Min(cb, y + h), xa = Math.Max(cl, x), xb = Math.Min(cr, x + w);
        if (x + w - cr >= 3)
        {
            if (InkRows(mode, cr - 2, cr - 1, ya, yb) >= 2 && InkRows(mode, cr, cr + 1, ya, yb) == 0) r.Add("right");
        }
       
        if (cl - x >= 3 && InkRows(mode, cl, cl + 1, ya, yb) >= 2 && InkRows(mode, cl - 2, cl - 1, ya, yb) == 0) r.Add("left");
        if (y + h - cb >= 3 && InkCols(mode, cb - 2, cb - 1, xa, xb) >= 2 && InkCols(mode, cb, cb + 1, xa, xb) == 0) r.Add("below");
        if (ct - y >= 3 && InkCols(mode, ct, ct + 1, xa, xb) >= 2 && InkCols(mode, ct - 2, ct - 1, xa, xb) == 0) r.Add("above");
        return string.Join(",", r.ToArray());
    }

    // The proof that Clipped finds a cut: real text drawn by GDI+ in four ways. Returns "" when all four give the expected result.
    public static string SelfTest()
    {
        var errors = new List<string>();
        using (var font = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Point))
        {
            string text = "Uninstall selected programs";
            Size size;
            using (var m = new Bitmap(10, 10)) using (var g = Graphics.FromImage(m)) size = Size.Ceiling(g.MeasureString(text, font, 1000, StringFormat.GenericTypographic));
            int tw = size.Width, th = size.Height;
            string[] names = new string[] { "whole text", "cut by a parent", "cut at its own rectangle", "runs past its box" };
            string[] wants = new string[] { "none", "right", "narrower", "right" };
            int whole = 0;
            for (int c = 0; c < 4; c++)
            {
                int hits = 0, tries = 8;
                string last = "";
                for (int k = 0; k < tries; k++)
                {
                    var b = new Bitmap(tw + 80, th + 40, PixelFormat.Format32bppArgb);
                    int x = 20, y = 15, clipW = tw * 30 / 100 + k * (tw * 5 / 100);
                    using (var g = Graphics.FromImage(b))
                    {
                        g.Clear(Color.White);
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                        if (c == 1 || c == 2) g.SetClip(new Rectangle(x, y - 5, clipW, th + 10));
                        g.DrawString(text, font, Brushes.Black, x, y, StringFormat.GenericTypographic);
                    }
                    var img = FromBitmap(b);
                    string r;
                    if (c == 0)
                    {
                        r = img.Clipped(x, y, tw, th, x, y, x + tw, y + th);
                        var gb0 = img.GlyphBox(x, y, tw, th); whole = gb0[2] - gb0[0] + 1;
                        if (LabelShort(whole, whole)) r = "the whole text is short";
                    }
                    else if (c == 1) r = img.Clipped(x, y, tw, th, x, y - 5, x + clipW, y + th + 5);
                    else if (c == 2) { var gb = img.GlyphBox(x, y, tw, th); r = LabelShort(gb[2] - gb[0] + 1, whole) ? "narrower" : ""; }
                    else r = img.Overflow(x, y, clipW, th);
                    last = r;
                    if (c == 0 ? r == "" : r.Contains(wants[c])) hits++;
                    b.Dispose();
                }
                // a cut that falls in the gap between two letters cannot be found by the clip edge: 6 of 8 widths must give the expected result, the whole text always
                int need = c == 0 ? tries : (c == 2 ? tries : 6);
                if (hits < need) errors.Add(string.Format("{0}: expected '{1}' in {2} of {3} cases, found in {4} (last result '{5}')", names[c], wants[c], need, tries, hits, last));
            }
        }
        return string.Join("; ", errors.ToArray());
    }

    // The box of the glyph pixels inside the rectangle: left, top, right, bottom (inclusive), or null for no glyph.
    public int[] GlyphBox(int x, int y, int w, int h)
    {
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
        if (x1 <= x0 || y1 <= y0) return null;
        int mode = Region(x, y, w, h).Mode;
        int l = int.MaxValue, t = int.MaxValue, rr = -1, b = -1;
        for (int j = y0; j < y1; j++)
            for (int i = x0; i < x1; i++)
                if (Dist(P[j * W + i] & 0xFFFFFF, mode) >= 48)
                { if (i < l) l = i; if (i > rr) rr = i; if (j < t) t = j; if (j > b) b = j; }
        return rr < 0 ? null : new int[] { l, t, rr, b };
    }

    public class Ring { public int Sides; public double Ratio; public string Detail; }

    // The focus ring of a control: pixels that changed between the capture before the focus and this one, in a band of
    // 6 pixels across each edge of the rectangle (3 outside, 3 inside). A side counts when 60 % of its positions
    // changed to a color with 3:1 or more against the color there before; Ratio is the lowest of the middle values
    // of the sides that count.
    public Ring FocusRing(Img before, int x, int y, int w, int h)
    {
        var res = new Ring(); var detail = new List<string>(); var mids = new List<double>();
        for (int side = 0; side < 4; side++)
        {
            bool horizontal = side < 2;
            int len = horizontal ? w : h;
            var best = new List<double>(); int hit = 0;
            for (int t = 0; t < len; t++)
            {
                double top = 1;
                for (int d = -3; d < 3; d++)
                {
                    int px, py;
                    if (side == 0) { px = x + t; py = y + d; }
                    else if (side == 1) { px = x + t; py = y + h - 1 - d; }
                    else if (side == 2) { px = x + d; py = y + t; }
                    else { px = x + w - 1 - d; py = y + t; }
                    if (px < 0 || py < 0 || px >= W || py >= H) continue;
                    int a = P[py * W + px] & 0xFFFFFF, b = before.P[py * W + px] & 0xFFFFFF;
                    if (Dist(a, b) < 24) continue;
                    double q = Ratio(a, b);
                    if (q > top) top = q;
                }
                if (top >= 3) hit++;
                best.Add(top);
            }
            double share = len == 0 ? 0 : (double)hit / len;
            best.Sort();
            double mid = best.Count == 0 ? 1 : best[best.Count / 2];
            detail.Add(new string[] { "top", "bottom", "left", "right" }[side] + " " + Math.Round(share * 100) + "% median " + Math.Round(mid, 2));
            if (share >= 0.6) { res.Sides++; mids.Add(mid); }
        }
        res.Ratio = 0;
        if (mids.Count > 0) { res.Ratio = mids[0]; foreach (double m in mids) if (m < res.Ratio) res.Ratio = m; }
        res.Detail = string.Join(", ", detail.ToArray());
        return res;
    }

    public static double Lum(int c)
    {
        return 0.2126 * Chan((c >> 16) & 255) + 0.7152 * Chan((c >> 8) & 255) + 0.0722 * Chan(c & 255);
    }

    static double Chan(int v)
    {
        double s = v / 255.0;
        return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }

    public static double Ratio(int a, int b)
    {
        double la = Lum(a), lb = Lum(b);
        double hi = Math.Max(la, lb), lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    // The most common color of a rectangle and the color with the most contrast against it.
    public Stat Region(int x, int y, int w, int h)
    {
        var s = new Stat();
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
        if (x1 <= x0 || y1 <= y0) return s;
        var counts = new Dictionary<int, int>();
        for (int j = y0; j < y1; j++)
            for (int i = x0; i < x1; i++)
            {
                int c = P[j * W + i] & 0xFFFFFF, n;
                counts.TryGetValue(c, out n);
                counts[c] = n + 1;
            }
        int best = -1, mode = 0;
        foreach (var kv in counts) if (kv.Value > best) { best = kv.Value; mode = kv.Key; }
        double far = 1; int farColor = mode;
        foreach (var kv in counts)
        {
            double r = Ratio(kv.Key, mode);
            if (r > far) { far = r; farColor = kv.Key; }
        }
        s.Count = (x1 - x0) * (y1 - y0); s.Mode = mode; s.Far = farColor; s.Ratio = far;
        return s;
    }

    // The smallest distance (largest difference of one channel) between a pixel of the rectangle and a color.
    public int Nearest(int x, int y, int w, int h, int rgb)
    {
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
        int best = 999;
        for (int j = y0; j < y1; j++)
            for (int i = x0; i < x1; i++)
            {
                int c = P[j * W + i] & 0xFFFFFF;
                int d = Math.Max(Math.Abs(((c >> 16) & 255) - ((rgb >> 16) & 255)),
                        Math.Max(Math.Abs(((c >> 8) & 255) - ((rgb >> 8) & 255)), Math.Abs((c & 255) - (rgb & 255))));
                if (d < best) best = d;
            }
        return best;
    }

    // The outline of a control: the surface is the most common color of a band of 3 pixels outside the rectangle,
    // the outline is the color with the most contrast against it in a band of 3 pixels along the edge, inside.
    public Stat Outline(int x, int y, int w, int h)
    {
        var outside = new Dictionary<int, int>();
        var inside = new List<int>();
        for (int j = y - 4; j < y + h + 4; j++)
            for (int i = x - 4; i < x + w + 4; i++)
            {
                if (i < 0 || j < 0 || i >= W || j >= H) continue;
                bool inRect = i >= x && i < x + w && j >= y && j < y + h;
                int c = P[j * W + i] & 0xFFFFFF;
                if (!inRect && (i < x - 1 || i >= x + w + 1 || j < y - 1 || j >= y + h + 1))
                {
                    int n; outside.TryGetValue(c, out n); outside[c] = n + 1;
                }
                else if (inRect && (i < x + 3 || i >= x + w - 3 || j < y + 3 || j >= y + h - 3))
                {
                    inside.Add(c);
                }
            }
        var s = new Stat();
        if (outside.Count == 0 || inside.Count == 0) return s;
        int best = -1, mode = 0;
        foreach (var kv in outside) if (kv.Value > best) { best = kv.Value; mode = kv.Key; }
        double far = 1; int farColor = mode;
        foreach (var c in inside)
        {
            double r = Ratio(c, mode);
            if (r > far) { far = r; farColor = c; }
        }
        s.Count = inside.Count; s.Mode = mode; s.Far = farColor; s.Ratio = far;
        return s;
    }
}

public static class Win
{
    [StructLayout(LayoutKind.Sequential)]
    public struct HIGHCONTRAST { public uint cbSize; public uint dwFlags; public IntPtr lpszDefaultScheme; }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    static extern bool SPI(uint action, uint param, ref HIGHCONTRAST hc, uint winIni);
    [DllImport("user32.dll")] public static extern int GetSysColor(int index);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    // HWND_TOPMOST, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, uint data, IntPtr extra);
    public static void Click(int x, int y) { SetCursorPos(x, y); mouse_event(2, 0, 0, 0, IntPtr.Zero); mouse_event(4, 0, 0, 0, IntPtr.Zero); }
    public static void SetTopmost(IntPtr h) { SetWindowPos(h, (IntPtr)(-1), 0, 0, 0, 0, 0x43); }
    // SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE, and SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE
    public static void MoveTo(IntPtr h, int x, int y) { SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x15); }
    public static void ResizeTo(IntPtr h, int cx, int cy) { SetWindowPos(h, IntPtr.Zero, 0, 0, cx, cy, 0x16); }
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
    public static void PressTab() { keybd_event(9, 0, 0, IntPtr.Zero); keybd_event(9, 0, 2, IntPtr.Zero); }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
    // The client area on the screen: x, y, width, height in pixels
    public static int[] ClientRect(IntPtr h)
    {
        RECT r; var p = new PT();
        if (!GetClientRect(h, out r)) return new int[] { 0, 0, 0, 0 };
        ClientToScreen(h, ref p);
        return new int[] { p.X, p.Y, r.R - r.L, r.B - r.T };
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);

    public static uint GetHcFlags()
    {
        var hc = new HIGHCONTRAST();
        hc.cbSize = (uint)Marshal.SizeOf(typeof(HIGHCONTRAST));
        SPI(0x42, hc.cbSize, ref hc, 0);
        return hc.dwFlags;
    }

    public static string SetHc(bool on, string scheme)
    {
        var hc = new HIGHCONTRAST();
        hc.cbSize = (uint)Marshal.SizeOf(typeof(HIGHCONTRAST));
        hc.dwFlags = on ? 3u : 2u;
        hc.lpszDefaultScheme = (on && scheme != null) ? Marshal.StringToHGlobalUni(scheme) : IntPtr.Zero;
        bool ok = SPI(0x43, hc.cbSize, ref hc, 3);
        int err = Marshal.GetLastWin32Error();
        return ok ? "ok" : "error " + err;
    }

    public static void Broadcast(string what)
    {
        IntPtr res;
        SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, what, 2, 5000, out res);
    }

    // 0xRRGGBB of a system color
    public static int Sys(int index)
    {
        int c = GetSysColor(index);
        return ((c & 255) << 16) | (c & 0xFF00) | ((c >> 16) & 255);
    }
}

// The display: resolution modes and the DPI scale of the screen (the undocumented DISPLAYCONFIG_DEVICE_INFO_GET_DPI_SCALE -3
// and SET_DPI_SCALE -4 that the SetDPI tools use). The scale values of Windows are a fixed list; the packet holds the
// distance from the recommended value.
public static class Disp
{
    [StructLayout(LayoutKind.Sequential)] public struct Hdr { public int Type; public uint Size; public uint AdLow; public int AdHigh; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] public struct DpiGet { public Hdr H; public int Min, Cur, Max; }
    [StructLayout(LayoutKind.Sequential)] public struct DpiSet { public Hdr H; public int Rel; }
    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")] static extern int DcGet(ref DpiGet p);
    [DllImport("user32.dll", EntryPoint = "DisplayConfigSetDeviceInfo")] static extern int DcSet(ref DpiSet p);
    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint paths, IntPtr pathArray, ref uint modes, IntPtr modeArray, IntPtr topology);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr lp);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    static readonly int[] Values = new int[] { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };

    // Per-monitor aware (v2): every coordinate that this process reads is a physical pixel, after a change of the scale too.
    public static string Aware()
    {
        if (SetProcessDpiAwarenessContext((IntPtr)(-4))) return "per-monitor v2";
        if (SetProcessDPIAware()) return "system";
        return "none";
    }

    // The first active path: the adapter and the source of the screen. Returns 0 or an error code.
    static int Source(out Hdr h)
    {
        h = new Hdr();
        uint np, nm;
        int r = GetDisplayConfigBufferSizes(2, out np, out nm);
        if (r != 0) return r;
        IntPtr paths = Marshal.AllocHGlobal((int)np * 72), modes = Marshal.AllocHGlobal((int)nm * 64);
        try
        {
            r = QueryDisplayConfig(2, ref np, paths, ref nm, modes, IntPtr.Zero);
            if (r != 0) return r;
            if (np == 0) return -1;
            h.AdLow = (uint)Marshal.ReadInt32(paths, 0); h.AdHigh = Marshal.ReadInt32(paths, 4); h.Id = (uint)Marshal.ReadInt32(paths, 8);
            return 0;
        }
        finally { Marshal.FreeHGlobal(paths); Marshal.FreeHGlobal(modes); }
    }

    // {error, minimum, current, maximum, recommended} of the scale in percent
    public static int[] Scale()
    {
        Hdr h; int r = Source(out h);
        if (r != 0) return new int[] { r, 0, 0, 0, 0 };
        var g = new DpiGet(); g.H = h; g.H.Type = -3; g.H.Size = (uint)Marshal.SizeOf(typeof(DpiGet));
        r = DcGet(ref g);
        if (r != 0) return new int[] { r, 0, 0, 0, 0 };
        int rec = Math.Abs(g.Min);
        Func<int, int> at = delegate(int rel) { int i = rec + rel; return (i >= 0 && i < Values.Length) ? Values[i] : 0; };
        return new int[] { 0, at(g.Min), at(Math.Max(g.Min, Math.Min(g.Max, g.Cur))), at(g.Max), at(0) };
    }

    // 0 when the scale was set
    public static int SetScale(int percent)
    {
        Hdr h; int r = Source(out h);
        if (r != 0) return r;
        var g = new DpiGet(); g.H = h; g.H.Type = -3; g.H.Size = (uint)Marshal.SizeOf(typeof(DpiGet));
        r = DcGet(ref g);
        if (r != 0) return r;
        int idx = Array.IndexOf(Values, percent);
        if (idx < 0) return -2;
        int rel = idx - Math.Abs(g.Min);
        if (rel < g.Min || rel > g.Max) return -3;
        var s = new DpiSet(); s.H = h; s.H.Type = -4; s.H.Size = (uint)Marshal.SizeOf(typeof(DpiSet)); s.Rel = rel;
        return DcSet(ref s);
    }

    static DEVMODE NewMode() { var d = new DEVMODE(); d.dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE)); return d; }

    // {width, height, frequency}
    public static int[] Current()
    {
        var d = NewMode();
        if (!EnumDisplaySettings(null, -1, ref d)) return new int[] { 0, 0, 0 };
        return new int[] { (int)d.dmPelsWidth, (int)d.dmPelsHeight, (int)d.dmDisplayFrequency };
    }

    // All modes with 32 bits, the width x height of each once, the largest area first
    public static List<int[]> Modes()
    {
        var seen = new Dictionary<string, int[]>();
        var d = NewMode();
        for (int i = 0; EnumDisplaySettings(null, i, ref d); i++)
        {
            if (d.dmBitsPerPel != 32) continue;
            string k = d.dmPelsWidth + "x" + d.dmPelsHeight;
            if (!seen.ContainsKey(k) || seen[k][2] < d.dmDisplayFrequency) seen[k] = new int[] { (int)d.dmPelsWidth, (int)d.dmPelsHeight, (int)d.dmDisplayFrequency };
        }
        var list = new List<int[]>(seen.Values);
        list.Sort(delegate(int[] a, int[] b) { return (b[0] * b[1]).CompareTo(a[0] * a[1]); });
        return list;
    }

    // 0 (DISP_CHANGE_SUCCESSFUL) when the mode was set for this session (CDS_FULLSCREEN is not used: no registry write)
    public static int SetMode(int w, int h)
    {
        var d = NewMode();
        if (!EnumDisplaySettings(null, -1, ref d)) return -100;
        d.dmPelsWidth = (uint)w; d.dmPelsHeight = (uint)h;
        d.dmFields = 0x80000 | 0x100000;
        return ChangeDisplaySettingsEx(null, ref d, IntPtr.Zero, 0, IntPtr.Zero);
    }
}
'@

# The Mica material: the system backdrop type of the window (DWM), the desktop wallpaper that Mica samples, and the pixels of the
# empty band at the edge of the client area (the 8 px padding of the window, which holds no control).
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

public static class Mica
{
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled(out bool enabled);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SpiSet(uint action, uint param, string value, uint winIni);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SpiGet(uint action, uint param, StringBuilder value, uint winIni);

    // The result code and the value of a DWM window attribute: 38 DWMWA_SYSTEMBACKDROP_TYPE (0 auto, 1 none, 2 Mica, 3 acrylic,
    // 4 tabbed), 1029 DWMWA_MICA_EFFECT (the undocumented value of Windows 11 build 22000), 20 DWMWA_USE_IMMERSIVE_DARK_MODE, 14 DWMWA_CLOAKED.
    public static int[] Attr(IntPtr h, int attr)
    {
        int v; int hr = DwmGetWindowAttribute(h, attr, out v, 4);
        return new int[] { hr, v };
    }

    public static bool Composition() { bool b; DwmIsCompositionEnabled(out b); return b; }
    public static long Foreground() { return GetForegroundWindow().ToInt64(); }

    // SPI_GETDESKWALLPAPER and SPI_SETDESKWALLPAPER (update the user profile, send the change)
    public static string GetWallpaper() { var sb = new StringBuilder(520); SpiGet(0x73, 520, sb, 0); return sb.ToString(); }
    public static string SetWallpaper(string path)
    {
        bool ok = SpiSet(0x14, 0, path, 3);
        return ok ? "ok" : "error " + Marshal.GetLastWin32Error();
    }

    // A bitmap of one color for the wallpaper
    public static void SolidBitmap(string path, int w, int h, int r, int g, int b)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
        {
            using (var gr = Graphics.FromImage(bmp)) gr.Clear(Color.FromArgb(r, g, b));
            bmp.Save(path, ImageFormat.Bmp);
        }
    }

    // The colors (0xRRGGBB) of the empty band inside the client area: the padding of 8 px around the regions. Three columns at the left
    // edge and three at the right edge, each at 10 heights, and three rows at the bottom edge at 10 widths. A point outside the capture
    // (the part of the window that is off the screen) is left out. p, w, h: the pixels of the capture; offX and offY: its place in the client area.
    public static int[] Band(int[] p, int w, int h, int offX, int offY, int cw, int ch)
    {
        var l = new List<int>();
        int[] xs = new int[] { 2, 4, 6, cw - 3, cw - 5, cw - 7 };
        for (int k = 0; k < 10; k++)
        {
            int y = (int)(ch * (0.12 + 0.76 * k / 9.0));
            foreach (int x in xs) Add(l, p, w, h, x - offX, y - offY);
        }
        int[] ys = new int[] { ch - 3, ch - 5, ch - 7 };
        for (int k = 0; k < 10; k++)
        {
            int x = (int)(cw * (0.10 + 0.80 * k / 9.0));
            foreach (int y in ys) Add(l, p, w, h, x - offX, y - offY);
        }
        return l.ToArray();
    }

    static void Add(List<int> l, int[] p, int w, int h, int x, int y)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return;
        l.Add(p[y * w + x] & 0xFFFFFF);
    }
}
'@

$script:Awareness = [Disp]::Aware()
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path

$script:Checks = New-Object System.Collections.ArrayList
$script:States = New-Object System.Collections.ArrayList
$script:Palettes = @{}
$script:Signature = $null
$script:SignatureState = ''

function Hex([int]$c) { return ('#{0:X6}' -f $c) }

function Add-Check([string]$State, [string]$Name, $Value, [string]$Limit, [string]$Status, [string]$Detail) {
    [void]$script:Checks.Add([pscustomobject]@{ State = $State; Check = $Name; Value = "$Value"; Limit = $Limit; Status = $Status; Detail = $Detail })
    $line = '[{0}] {1} | {2}: {3} {4} {5}' -f $Status.ToUpper(), $State, $Name, $Value, $Limit, $Detail
    Write-Host $line
}

function Get-Palette {
    return [ordered]@{
        Window = [Win]::Sys(5); WindowText = [Win]::Sys(8); ButtonFace = [Win]::Sys(15); ButtonText = [Win]::Sys(18)
        Highlight = [Win]::Sys(13); HighlightText = [Win]::Sys(14); Hotlight = [Win]::Sys(26); GrayText = [Win]::Sys(17)
    }
}

function Format-Palette($p) { return (($p.Keys | ForEach-Object { '{0}={1}' -f $_, (Hex $p[$_]) }) -join ' ') }

function Get-ColorDistance([int]$a, [int]$b) {
    return [Math]::Max([Math]::Abs((($a -shr 16) -band 255) - (($b -shr 16) -band 255)), [Math]::Max([Math]::Abs((($a -shr 8) -band 255) - (($b -shr 8) -band 255)), [Math]::Abs(($a -band 255) - ($b -band 255))))
}

function Wait-Until([scriptblock]$Condition, [int]$Seconds, [int]$PollMs = 500) {
    $end = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $end) {
        if (& $Condition) { return $true }
        Start-Sleep -Milliseconds $PollMs
    }
    return [bool](& $Condition)
}

# ---------------------------------------------------------------- UI Automation
$AE = [System.Windows.Automation.AutomationElement]
function Get-AppWindow([int]$ProcessId) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::ProcessIdProperty, $ProcessId)
    $best = $null; $area = 0
    foreach ($w in $AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond)) {
        $r = $w.Current.BoundingRectangle
        if ($r.IsEmpty) { continue }
        if (($r.Width * $r.Height) -gt $area) { $best = $w; $area = $r.Width * $r.Height }
    }
    return $best
}

function Get-Tree($Window) {
    $items = New-Object System.Collections.ArrayList
    foreach ($e in $Window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
        try {
            $c = $e.Current
            [void]$items.Add([pscustomobject]@{
                El = $e; Type = ($c.ControlType.ProgrammaticName -replace '^ControlType\.', ''); Name = $c.Name; Id = $c.AutomationId
                Rect = $c.BoundingRectangle; Enabled = $c.IsEnabled; Off = $c.IsOffscreen; Class = $c.ClassName })
        } catch { }
    }
    return $items
}

# True when the element is the one that the screen shows at the middle of its rectangle (not clipped, not covered):
# the element or its parent is what UI Automation finds at that point.
function Get-Rid($e) { return ($e.GetRuntimeId() -join ',') }
function Test-Shown($i, $Limit) {
    if (-not (Test-Visible $i)) { return $false }
    $cx = $i.Rect.X + $i.Rect.Width / 2; $cy = $i.Rect.Y + $i.Rect.Height / 2
    if ($cx -lt $Limit.Left -or $cx -gt $Limit.Right -or $cy -lt $Limit.Top -or $cy -gt $Limit.Bottom) { return $false }
    try {
        $mine = Get-Rid $i.El
        $parent = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($i.El)
        $theirs = if ($parent) { Get-Rid $parent } else { '' }
        $h = $AE::FromPoint((New-Object System.Windows.Point($cx, $cy)))
        for ($n = 0; $n -lt 8 -and $h; $n++) {
            $r = Get-Rid $h
            if ($r -eq $mine -or $r -eq $theirs) { return $true }
            $h = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($h)
        }
    } catch { }
    return $false
}

function Test-Visible($i) { return (-not $i.Off) -and (-not $i.Rect.IsEmpty) -and $i.Rect.Width -ge 4 -and $i.Rect.Height -ge 4 }

# ---------------------------------------------------------------- states
function Set-ThemeMode([int]$Light) {
    $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
    Set-ItemProperty -Path $key -Name AppsUseLightTheme -Value $Light -Type DWord
    Set-ItemProperty -Path $key -Name SystemUsesLightTheme -Value $Light -Type DWord
    [Win]::Broadcast('ImmersiveColorSet')
}

function Close-SettingsWindow {
    foreach ($w in $AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        try {
            if ($w.Current.ClassName -eq 'ApplicationFrameWindow' -and $w.Current.Name -match 'Settings|Personalization|Themes') {
                $w.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
            }
        } catch { }
    }
}

# The result of Set-HighContrast: a record of what was tried and what worked.
function Set-HighContrast($State) {
    $log = New-Object System.Collections.ArrayList
    $known = $script:Palettes.Values | ForEach-Object { Format-Palette $_ }

    function Test-Applied {
        $flags = [Win]::GetHcFlags()
        if (($flags -band 1) -eq 0) { return $false }
        $p = Get-Palette
        if ($known -contains (Format-Palette $p)) { return $false }
        return $true
    }

    # Route 1: SystemParametersInfo, as the task asks
    $r = [Win]::SetHc($true, $State.Scheme)
    [void]$log.Add("SPI_SETHIGHCONTRAST scheme '$($State.Scheme)': $r")
    if (Wait-Until { Test-Applied } 8) { return [pscustomobject]@{ Applied = $true; Method = 'SPI_SETHIGHCONTRAST'; Log = ($log -join '; ') } }
    [void]$log.Add("after SPI: flags=$([Win]::GetHcFlags()) palette: $(Format-Palette (Get-Palette))")

    # Route 2: the theme file of Windows
    $dir = Join-Path $env:SystemRoot 'Resources\Ease of Access Themes'
    $file = Join-Path $dir $State.File
    if (-not (Test-Path $file)) {
        [void]$log.Add("theme file missing: $file; folder: $(if (Test-Path $dir) { (Get-ChildItem $dir | ForEach-Object Name) -join ',' } else { 'not found' })")
    } else {
        try {
            Start-Process -FilePath $file
            [void]$log.Add("Start-Process '$($State.File)'")
            $ok = Wait-Until { Test-Applied } 40
            Start-Sleep -Seconds 2
            Close-SettingsWindow
            if ($ok) { return [pscustomobject]@{ Applied = $true; Method = "theme file $($State.File)"; Log = ($log -join '; ') } }
            [void]$log.Add("after theme file: flags=$([Win]::GetHcFlags()) palette: $(Format-Palette (Get-Palette))")
        } catch { [void]$log.Add("theme file error: $($_.Exception.Message)") }
    }
    return [pscustomobject]@{ Applied = $false; Method = 'none'; Log = ($log -join '; ') }
}

# ---------------------------------------------------------------- cover
# Another window can cover the application (the ARM64 runner shows a first-run screen). The top-level windows of the
# desktop come in Z order, top first. The cover is the first window of another process that fills the screen.
function Get-CoverElement($Proc) {
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $appFirst = $false
    foreach ($w in $AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        try {
            $c = $w.Current
            if ($c.IsOffscreen) { continue }
            $r = $c.BoundingRectangle
            if ($r.IsEmpty -or ($r.Width * $r.Height) -lt (0.9 * $screen.Width * $screen.Height)) { continue }
            if ($c.ClassName -eq 'Shell_OOBEProxy') { return $w }   # the first-run screen is drawn above every window, whatever the Z order says
            if ($c.ProcessId -eq $Proc.Id) { $appFirst = $true; continue }
            if ($c.ClassName -in 'Progman', 'WorkerW', 'Shell_TrayWnd') { continue }
            if (-not $appFirst) { return $w }
        } catch { }
    }
    return $null
}

function Format-Element($e) {
    if ($null -eq $e) { return '' }
    $c = $e.Current
    $pn = try { (Get-Process -Id $c.ProcessId).ProcessName } catch { '?' }
    return "process '$pn' class '$($c.ClassName)' name '$($c.Name)'"
}

function Write-TopLevelWindows {
    $n = 0
    foreach ($w in $AE::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)) {
        try { Write-Host ('  top-level #{0}: {1} rect {2} offscreen {3}' -f $n, (Format-Element $w), $w.Current.BoundingRectangle, $w.Current.IsOffscreen) } catch { }
        if (++$n -ge 30) { break }
    }
}

function Resolve-Cover($Proc) {
    $win = Get-AppWindow $Proc.Id
    [Win]::SetTopmost([IntPtr]$win.Current.NativeWindowHandle)
    Start-Sleep -Seconds 1
    $cover = Get-CoverElement $Proc
    Write-Host 'Top-level windows:'; Write-TopLevelWindows
    $steps = 0
    while ($cover -and $steps -lt 2) {
        $steps++
        Write-Host "Application is covered by $(Format-Element $cover); attempt $steps to move on"
        # a first-run screen: press the forward button of the covering window
        $pressed = $false
        $k = 0
        foreach ($d in $cover.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            try { Write-Host ('    {0} | {1} | {2}' -f $d.Current.ControlType.ProgrammaticName, $d.Current.Name, $d.Current.AutomationId) } catch { }
            if (++$k -ge 40) { break }
        }
        $nameCond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Next')
        foreach ($label in 'Accept', 'Next', 'Continue', 'Skip', 'Not now') {
            $nameCond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $label)
            $b = $cover.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $nameCond)
            if ($b) {
                Write-Host "Press '$label' ($($b.Current.ControlType.ProgrammaticName))"
                try { $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); $pressed = $true }
                catch {
                    $r = $b.Current.BoundingRectangle
                    [Win]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)); $pressed = $true
                }
                break
            }
        }
        if (-not $pressed) { Write-Host 'No forward button found in the covering window' }
        Start-Sleep -Seconds 6
        [Win]::SetTopmost([IntPtr]$win.Current.NativeWindowHandle)
        $cover = Get-CoverElement $Proc
    }
    return (Format-Element $cover)
}

# ---------------------------------------------------------------- measurement
function Get-WindowShot($Proc) {
    [void][Win]::SetCursorPos(2, 2)
    $win = Get-AppWindow $Proc.Id
    if ($null -eq $win) { return $null }
    try { $win.SetFocus() } catch { }
    [Win]::SetTopmost([IntPtr]$win.Current.NativeWindowHandle)
    [void][Win]::SetForegroundWindow([IntPtr]$win.Current.NativeWindowHandle)
    Start-Sleep -Milliseconds 700
    $r = $win.Current.BoundingRectangle
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $x = [int][Math]::Max($r.X, $screen.X); $y = [int][Math]::Max($r.Y, $screen.Y)
    $w = [int]([Math]::Min($r.X + $r.Width, $screen.Right) - $x); $h = [int]([Math]::Min($r.Y + $r.Height, $screen.Bottom) - $y)
    $img = [Img]::Grab($x, $y, $w, $h)
    return [pscustomobject]@{ Win = $win; Img = $img; X = $x; Y = $y; Rect = $r }
}

function Convert-Rect($Shot, $r) {
    return @([int][Math]::Round($r.X - $Shot.X), [int][Math]::Round($r.Y - $Shot.Y), [int][Math]::Round($r.Width), [int][Math]::Round($r.Height))
}

function Measure-State([string]$Name, $Proc, $Expect, [bool]$Signature = $true) {
    $shot = Get-WindowShot $Proc
    if ($null -eq $shot) { Add-Check $Name 'Window found' 'no' '' 'fail' 'No window of the application'; return }
    $img = $shot.Img
    $safe = ($Name -replace '[^A-Za-z0-9]+', '-').Trim('-')
    $img.Save((Join-Path $OutDir "$safe.png"))
    $tree = Get-Tree $shot.Win
    Write-Host ('Window rect {0},{1} {2}x{3}; capture origin {4},{5} size {6}x{7}' -f $shot.Rect.X, $shot.Rect.Y, $shot.Rect.Width, $shot.Rect.Height, $shot.X, $shot.Y, $img.W, $img.H)
    if ($true) {
        ($tree | ForEach-Object { '{0}|{1}|{2}|{3}|en={4}|off={5}|{6}' -f $_.Type, $_.Name, $_.Id, $_.Rect, $_.Enabled, $_.Off, $_.Class }) | Set-Content (Join-Path $OutDir "uia-tree-$safe.txt")
    }
    $sys = Get-Palette

    # 1. The background of the window
    $all = $img.Region(0, 0, $img.W, $img.H)
    if ($Expect.Kind -eq 'hc') {
        $diff = [Math]::Max([Math]::Abs((($all.Mode -shr 16) -band 255) - (($sys.Window -shr 16) -band 255)), [Math]::Max([Math]::Abs((($all.Mode -shr 8) -band 255) - (($sys.Window -shr 8) -band 255)), [Math]::Abs(($all.Mode -band 255) - ($sys.Window -band 255))))
        Add-Check $Name 'Window background is COLOR_WINDOW' (Hex $all.Mode) "expected $(Hex $sys.Window)" $(if ($diff -le 2) { 'pass' } else { 'fail' }) "difference $diff"
    } else {
        $lum = [Img]::Lum($all.Mode)
        $okBg = if ($Expect.Light) { $lum -gt 0.6 } else { $lum -lt 0.1 }
        Add-Check $Name 'Window background follows the theme' (Hex $all.Mode) $(if ($Expect.Light) { 'luminance > 0.6' } else { 'luminance < 0.1' }) $(if ($okBg) { 'pass' } else { 'fail' }) ('luminance {0:N3}' -f $lum)
    }

    # 2. The texts: contrast against the color behind, and in a contrast theme a system text color
    $limit = [System.Windows.Rect]::new($shot.X, $shot.Y, $img.W, $img.H)
    $texts = @($tree | Where-Object { $_.Type -eq 'Text' -and $_.Enabled -and (Test-Shown $_ $limit) })
    Write-Host "Texts shown: $($texts.Count) of $(@($tree | Where-Object Type -eq 'Text').Count)"
    $measured = 0; $minRatio = 999; $worst = ''; $lowList = New-Object System.Collections.ArrayList; $offColor = New-Object System.Collections.ArrayList
    $onHighlight = New-Object System.Collections.ArrayList; $onHighlightBad = New-Object System.Collections.ArrayList
    foreach ($t in $texts) {
        $rc = Convert-Rect $shot $t.Rect
        if ($rc[0] -lt 0 -or $rc[1] -lt 0 -or ($rc[0] + $rc[2]) -gt $img.W -or ($rc[1] + $rc[3]) -gt $img.H) { continue }
        $s = $img.Region($rc[0], $rc[1], $rc[2], $rc[3])
        if ($s.Count -eq 0) { continue }
        $measured++
        if ($s.Ratio -le 1.05) {
            # A text with a name that shows no glyph pixel is invisible: it fails (a text with an empty name is not a text)
            if ([string]::IsNullOrWhiteSpace($t.Name)) { $measured--; continue }
            $minRatio = 1.0; $worst = "'$($t.Name)' invisible on $(Hex $s.Mode)"
            [void]$lowList.Add(("'{0}' 1.00 invisible on {1}" -f $t.Name, (Hex $s.Mode)))
            continue
        }
        if ($s.Ratio -lt $minRatio) { $minRatio = $s.Ratio; $worst = "'$($t.Name)' $(Hex $s.Far) on $(Hex $s.Mode)" }
        if ($s.Ratio -lt 4.5) { [void]$lowList.Add(("'{0}' {1:N2} {2} on {3}" -f $t.Name, $s.Ratio, (Hex $s.Far), (Hex $s.Mode))) }
        if ($Expect.Kind -eq 'hc' -and $t.Name.Length -ne 1) {   # a one-letter text is the letter on an app tile: the tile colors are design tokens
            if ((Get-ColorDistance $s.Mode $sys.Highlight) -le 2) {
                # on the highlight color: HIGHLIGHTTEXT only
                [void]$onHighlight.Add($t.Name)
                if ((Get-ColorDistance $s.Far $sys.HighlightText) -gt 24) { [void]$onHighlightBad.Add(("'{0}' glyph {1}" -f $t.Name, (Hex $s.Far))) }
            } else {
                $d = ($sys.WindowText, $sys.ButtonText, $sys.GrayText, $sys.Hotlight | ForEach-Object { Get-ColorDistance $s.Far $_ } | Measure-Object -Minimum).Minimum
                if ($d -gt 24) { [void]$offColor.Add(("'{0}' glyph {1} on {2}" -f $t.Name, (Hex $s.Far), (Hex $s.Mode))) }
            }
        }
    }
    if ($measured -eq 0) {
        Add-Check $Name 'Text contrast' 0 'at least 1 text measured' 'fail' 'No text element could be measured'
    } else {
        Add-Check $Name "Text contrast ($measured texts)" ('{0:N2}' -f $minRatio) '>= 4.5' $(if ($lowList.Count -eq 0) { 'pass' } else { 'fail' }) "lowest: $worst; below 4.5: $($lowList -join ' | ')"
    }
    if ($Expect.Kind -eq 'hc') {
        Add-Check $Name 'Text glyph color is WINDOWTEXT, BUTTONTEXT, GRAYTEXT or HOTLIGHT' $offColor.Count '0 texts off (tolerance 24)' $(if ($offColor.Count -eq 0) { 'pass' } else { 'fail' }) ($offColor -join ' | ')
        Add-Check $Name 'Text on COLOR_HIGHLIGHT has the glyph color HIGHLIGHTTEXT' "$($onHighlight.Count) texts, $($onHighlightBad.Count) off" 'at least 1 text, 0 off (tolerance 24)' $(if ($onHighlight.Count -ge 1 -and $onHighlightBad.Count -eq 0) { 'pass' } else { 'fail' }) ($onHighlightBad -join ' | ')
    }

    # 3. The first row of the list: background and text; the selected row: highlight colors
    $rows = @($tree | Where-Object { $_.Type -eq 'ListItem' -and (Test-Visible $_) })
    $selected = @(); $plain = @()
    foreach ($row in $rows) {
        $isSel = $false
        try { $isSel = [bool]$row.El.GetCurrentPropertyValue([System.Windows.Automation.SelectionItemPattern]::IsSelectedProperty) } catch { }
        if ($isSel) { $selected += $row } else { $plain += $row }
    }
    if ($plain.Count -gt 0) {
        $rc = Convert-Rect $shot $plain[0].Rect
        $s = $img.Region($rc[0], $rc[1], $rc[2], $rc[3])
        if ($Expect.Kind -eq 'hc') {
            Add-Check $Name 'List row background (most common color) is COLOR_WINDOW' (Hex $s.Mode) "expected $(Hex $sys.Window), difference <= 2" $(if ((Get-ColorDistance $s.Mode $sys.Window) -le 2) { 'pass' } else { 'fail' }) "row '$($plain[0].Name)'"
        } else {
            Add-Check $Name 'List row sampled' (Hex $s.Mode) '' 'info' "row '$($plain[0].Name)', text pixel $(Hex $s.Far)"
        }
    } else {
        Add-Check $Name 'List row' 0 'at least 1 unselected row' 'skip' 'No unselected row in the UI Automation tree'
    }
    if ($selected.Count -gt 0) {
        $rc = Convert-Rect $shot $selected[0].Rect
        $s = $img.Region($rc[0], $rc[1], $rc[2], $rc[3])
        if ($Expect.Kind -eq 'hc') {
            Add-Check $Name 'Selected row background (most common color) is COLOR_HIGHLIGHT' (Hex $s.Mode) "expected $(Hex $sys.Highlight), difference <= 2" $(if ((Get-ColorDistance $s.Mode $sys.Highlight) -le 2) { 'pass' } else { 'fail' }) "row '$($selected[0].Name)'"
            $ratio = [Img]::Ratio($sys.Highlight, $sys.HighlightText)
            Add-Check $Name 'HIGHLIGHTTEXT on HIGHLIGHT (system colors)' ('{0:N2}' -f $ratio) '>= 4.5' $(if ($ratio -ge 4.5) { 'pass' } else { 'fail' }) ''
        } else {
            Add-Check $Name 'Selected row sampled' (Hex $s.Mode) '' 'info' "text pixel $(Hex $s.Far), ratio $('{0:N2}' -f $s.Ratio)"
        }
    } else {
        Add-Check $Name 'Selected row' 0 'a selected row' 'skip' 'No selected row in the UI Automation tree'
    }

    # 4. The outline of a check box in a row against the row
    $box = $tree | Where-Object { $_.Type -eq 'CheckBox' -and $_.Enabled -and (Test-Shown $_ $limit) } | Select-Object -First 1
    if ($box) {
        $rc = Convert-Rect $shot $box.Rect
        $o = $img.Outline($rc[0], $rc[1], [Math]::Min($rc[2], 22), $rc[3])
        if ($o.Count -gt 0) {
            Add-Check $Name 'Check box outline against its ground' ('{0:N2}' -f $o.Ratio) '>= 3' $(if ($o.Ratio -ge 3) { 'pass' } else { 'fail' }) "$(Hex $o.Far) on $(Hex $o.Mode), '$($box.Name)'"
        } else { Add-Check $Name 'Check box outline' 0 '' 'skip' 'Not measurable' }
    } else { Add-Check $Name 'Check box outline' 0 '' 'skip' 'No visible check box' }

    # 5. A button: outline against the ground
    # 'Copy details' is a button with an outline; the buttons of the command bar have none
    $btn = $tree | Where-Object { $_.Type -eq 'Button' -and $_.Enabled -and $_.Name -eq 'Copy details' -and (Test-Shown $_ $limit) } | Select-Object -First 1
    if ($btn) {
        $rc = Convert-Rect $shot $btn.Rect
        $o = $img.Outline($rc[0], $rc[1], $rc[2], $rc[3])
        if ($Expect.Kind -eq 'hc') {
            Add-Check $Name 'Button outline against its ground' ('{0:N2}' -f $o.Ratio) '>= 3' $(if ($o.Ratio -ge 3) { 'pass' } else { 'fail' }) "$(Hex $o.Far) on $(Hex $o.Mode), '$($btn.Name)'"
        } else {
            Add-Check $Name 'Button outline against its ground' ('{0:N2}' -f $o.Ratio) 'recorded (the stock Fluent 2 outline is below 3:1)' 'info' "$(Hex $o.Far) on $(Hex $o.Mode), '$($btn.Name)'"
        }
    } else { Add-Check $Name 'Button outline' 0 '' 'skip' 'No visible enabled button' }

    # 6. Disabled control (gray text) and link (hotlight) in a contrast theme
    if ($Expect.Kind -eq 'hc') {
        $dis = $tree | Where-Object { $_.Type -in 'Button', 'CheckBox', 'ComboBox', 'Edit' -and -not $_.Enabled -and (Test-Shown $_ $limit) } | Select-Object -First 1
        if ($dis) {
            $rc = Convert-Rect $shot $dis.Rect
            $near = $img.Nearest($rc[0], $rc[1], $rc[2], $rc[3], $sys.GrayText)
            Add-Check $Name 'Disabled control uses COLOR_GRAYTEXT' $near 'distance <= 24' $(if ($near -le 24) { 'pass' } else { 'fail' }) "'$($dis.Name)' expected $(Hex $sys.GrayText)"
        } else { Add-Check $Name 'Disabled control' 0 '' 'skip' 'No disabled control is visible in the main window' }
        $link = $tree | Where-Object { $_.Type -eq 'Hyperlink' -and (Test-Visible $_) } | Select-Object -First 1
        if ($link) {
            $rc = Convert-Rect $shot $link.Rect
            $near = $img.Nearest($rc[0], $rc[1], $rc[2], $rc[3], $sys.Hotlight)
            Add-Check $Name 'Link uses COLOR_HOTLIGHT' $near 'distance <= 24' $(if ($near -le 24) { 'pass' } else { 'fail' }) "'$($link.Name)' expected $(Hex $sys.Hotlight)"
        } else { Add-Check $Name 'Link' 0 '' 'skip' 'No link is visible in the main window' }
    }

    # 7. The UI Automation tree: names on the main controls
    $named = @('Button', 'CheckBox', 'ComboBox', 'Edit', 'ListItem', 'TabItem', 'RadioButton', 'Slider', 'MenuItem' )
    $controls = @($tree | Where-Object { $_.Type -in $named -and (Test-Visible $_) })
    $unnamed = @($controls | Where-Object { [string]::IsNullOrWhiteSpace($_.Name) })
    Add-Check $Name 'UI Automation names on the main controls' "$($controls.Count - $unnamed.Count) of $($controls.Count)" 'all named' $(if ($unnamed.Count -eq 0) { 'pass' } else { 'fail' }) (($unnamed | ForEach-Object { '{0} id={1} class={2}' -f $_.Type, $_.Id, $_.Class }) -join ' | ')
    $signature = (($controls | Where-Object { $_.Type -ne 'ListItem' } | ForEach-Object { '{0}:{1}' -f $_.Type, $_.Name }) | Sort-Object) -join "`n"
    if (-not $Signature) { }
    elseif (-not $script:Signature) { $script:Signature = $signature; $script:SignatureState = $Name }
    else {
        $same = $signature -eq $script:Signature
        $detail = if ($same) { '' } else { 'differs from ' + $script:SignatureState + ': ' + ((Compare-Object ($script:Signature -split "`n") ($signature -split "`n") | ForEach-Object { $_.SideIndicator + $_.InputObject }) -join ' | ') }
        Add-Check $Name 'UI Automation tree equals the tree of the first state' "$($controls.Count) controls" 'same names and types' $(if ($same) { 'pass' } else { 'fail' }) $detail
    }
    $img.Bmp.Dispose()
}

# ---------------------------------------------------------------- display scale
# The matrix of the screen modes: the largest scale that Windows offers in each mode.
$script:ModeTable = @()
# Glyph widths of the control labels at 100 %, to compare with the other scales
$script:RefGlyph = @{}
$script:ScaleLegs = New-Object System.Collections.ArrayList
$script:Covered = $false
$script:OrigMode = $null
$script:MinOuter = $null
$script:CoverName = ''

function Get-ModeTable {
    $table = New-Object System.Collections.ArrayList
    foreach ($m in [Disp]::Modes()) {
        $r = [Disp]::SetMode($m[0], $m[1]); Start-Sleep -Milliseconds 1500
        $now = [Disp]::Current(); $s = [Disp]::Scale()
        $row = [pscustomobject]@{ W = $m[0]; H = $m[1]; Change = $r; Now = "$($now[0])x$($now[1])"; Error = $s[0]; Min = $s[1]; Max = $s[3]; Recommended = $s[4] }
        [void]$table.Add($row)
        Write-Host ('Mode {0}x{1}: ChangeDisplaySettings {2}, screen {3}; scale error {4}, minimum {5}, maximum {6}, recommended {7}' -f $row.W, $row.H, $row.Change, $row.Now, $row.Error, $row.Min, $row.Max, $row.Recommended)
    }
    if ($script:OrigMode) { [void][Disp]::SetMode($script:OrigMode[0], $script:OrigMode[1]); Start-Sleep -Seconds 2 }
    return @($table)
}

# The largest mode that offers at least this scale
function Select-Mode([int]$Percent) {
    return $script:ModeTable | Where-Object { $_.Error -eq 0 -and $_.Change -eq 0 -and $_.Now -eq "$($_.W)x$($_.H)" -and $_.Max -ge $Percent } | Sort-Object { $_.W * $_.H } -Descending | Select-Object -First 1
}

# Sets the mode and the scale. Method 1: DisplayConfigSetDeviceInfo with the type -4 (SET_DPI_SCALE) that the SetDPI tools use.
# Method 2 (only when method 1 fails): the per-user registry values of the scale; the window of the application then shows if it counts.
function Set-DisplayScale([int]$Percent, $Row) {
    $log = New-Object System.Collections.ArrayList
    $cur = [Disp]::Current()
    if ($cur[0] -ne $Row.W -or $cur[1] -ne $Row.H) {
        $r = [Disp]::SetMode($Row.W, $Row.H); [void]$log.Add("mode $($Row.W)x$($Row.H): ChangeDisplaySettings $r"); Start-Sleep -Seconds 3
    }
    $r = [Disp]::SetScale($Percent); [void]$log.Add("DisplayConfigSetDeviceInfo type -4, $Percent %: result $r")
    $ok = Wait-Until { ([Disp]::Scale())[2] -eq $Percent } 10
    $s = [Disp]::Scale()
    [void]$log.Add("after: DisplayConfigGetDeviceInfo type -3: error $($s[0]) current $($s[2]) maximum $($s[3])")
    Start-Sleep -Seconds 3
    if ($ok) { return [pscustomobject]@{ Applied = $true; Method = 'DisplayConfigSetDeviceInfo type -4'; Log = ($log -join '; '); ApiError = $r } }
    try {
        $dpi = [int][Math]::Round(96 * $Percent / 100)
        Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name LogPixels -Value $dpi -Type DWord
        Set-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name Win8DpiScaling -Value 1 -Type DWord
        $wm = 'HKCU:\Control Panel\Desktop\WindowMetrics'
        if (-not (Test-Path $wm)) { New-Item -Path $wm -Force | Out-Null }
        Set-ItemProperty -Path $wm -Name AppliedDPI -Value $dpi -Type DWord
        [Win]::Broadcast('WindowMetrics')
        [void]$log.Add("registry LogPixels/Win8DpiScaling/AppliedDPI = $dpi, WM_SETTINGCHANGE")
        # the values are read back: only what the registry holds counts as set (the check of the window DPI then shows if it counts)
        $back = @((Get-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name LogPixels -ErrorAction Stop).LogPixels, (Get-ItemProperty -Path $wm -Name AppliedDPI -ErrorAction Stop).AppliedDPI)
        [void]$log.Add("registry read back: LogPixels $($back[0]), AppliedDPI $($back[1])")
        if ($back[0] -eq $dpi -and $back[1] -eq $dpi) {
            return [pscustomobject]@{ Applied = $true; Method = 'registry LogPixels/AppliedDPI + restart of the app (read back from the registry; the window DPI check decides if it counts)'; Log = ($log -join '; '); ApiError = $r }
        }
    } catch { [void]$log.Add("registry error: $($_.Exception.Message)") }
    return [pscustomobject]@{ Applied = $false; Method = 'none'; Log = ($log -join '; '); ApiError = $r; Reason = "DisplayConfigSetDeviceInfo result $r, scale read back $($s[2]) %, error of DisplayConfigGetDeviceInfo $($s[0]), registry method not confirmed" }
}

function Restore-Display {
    $out = New-Object System.Collections.ArrayList
    try { $r = [Disp]::SetScale(100); [void]$out.Add("SetScale(100) result $r") } catch { [void]$out.Add("SetScale(100) error: $($_.Exception.Message)") }
    try {
        foreach ($n in 'LogPixels', 'Win8DpiScaling') { Remove-ItemProperty -Path 'HKCU:\Control Panel\Desktop' -Name $n -ErrorAction SilentlyContinue }
        Remove-ItemProperty -Path 'HKCU:\Control Panel\Desktop\WindowMetrics' -Name AppliedDPI -ErrorAction SilentlyContinue
        [void]$out.Add('registry values of the scale removed')
    } catch { [void]$out.Add("registry error: $($_.Exception.Message)") }
    try {
        if ($script:OrigMode -and $script:OrigMode[0] -gt 0) { $r = [Disp]::SetMode($script:OrigMode[0], $script:OrigMode[1]); [void]$out.Add("SetMode($($script:OrigMode[0])x$($script:OrigMode[1])) result $r") }
    } catch { [void]$out.Add("SetMode error: $($_.Exception.Message)") }
    try { Start-Sleep -Seconds 2; $c = [Disp]::Current(); $sc = [Disp]::Scale(); [void]$out.Add("now: screen $($c[0])x$($c[1]), scale $($sc[2]) % (error $($sc[0]))") } catch { }
    Write-Host ('Restore-Display: ' + ($out -join '; '))
    return ($out -join '; ')
}

# A fresh instance of the application with the demo data and no saved window size, so that it opens at its default size
function Start-FreshApp {
    $settings = Join-Path $env:LOCALAPPDATA 'BCU-Avalonia\settings.json'
    if (Test-Path $settings) { Remove-Item $settings -Force -ErrorAction SilentlyContinue }
    $p = Start-Process -FilePath $exe -ArgumentList '--demo' -PassThru -WorkingDirectory $AppDir
    $script:startedId = $p.Id
    $up = Wait-Until { (-not $p.HasExited) -and ($w = Get-AppWindow $p.Id) -and (Get-Tree $w | Where-Object { $_.Type -eq 'ListItem' }) } 90 1500
    if ($up) { Start-Sleep -Seconds 3 }
    return [pscustomobject]@{ Proc = $p; Up = $up }
}

function Stop-OwnApp($Proc) {
    try { if ($Proc -and -not $Proc.HasExited) { Stop-Process -Id $Proc.Id -Force -ErrorAction SilentlyContinue; [void]$Proc.WaitForExit(5000) } } catch { }
}

$script:ControlKinds = @('Button', 'CheckBox', 'ComboBox', 'Edit', 'ListItem', 'Slider', 'RadioButton', 'TabItem', 'MenuItem', 'Hyperlink')
# The buttons of the command bar and of the details pane that must be whole inside the window
$script:KeyButtons = @(
    [pscustomobject]@{ Key = 'Reload'; Id = 'ReloadButton'; Name = '' },
    [pscustomobject]@{ Key = 'Select all'; Id = ''; Name = 'Select all' },
    [pscustomobject]@{ Key = 'Select none'; Id = ''; Name = 'Select none' },
    [pscustomobject]@{ Key = 'Invert selection'; Id = ''; Name = 'Invert selection' },
    [pscustomobject]@{ Key = 'Export'; Id = 'ExportButton'; Name = '' },
    [pscustomobject]@{ Key = 'More commands'; Id = 'MoreButton'; Name = '' },
    [pscustomobject]@{ Key = 'Uninstall quietly'; Id = 'UninstallQuietlyButton'; Name = '' },
    [pscustomobject]@{ Key = 'Uninstall'; Id = 'UninstallButton'; Name = '' },
    [pscustomobject]@{ Key = 'Copy details'; Id = 'CopyDetailsButton'; Name = '' },
    [pscustomobject]@{ Key = 'Open install folder'; Id = 'OpenFolderButton'; Name = '' },
    [pscustomobject]@{ Key = 'Open registry key'; Id = 'OpenRegistryKeyButton'; Name = '' },
    [pscustomobject]@{ Key = 'Open web page'; Id = 'OpenWebsiteButton'; Name = '' }
)

function Test-Inside($inner, $outer, [double]$Tol) {
    return ($inner.Left -ge $outer.Left - $Tol) -and ($inner.Top -ge $outer.Top - $Tol) -and ($inner.Right -le $outer.Right + $Tol) -and ($inner.Bottom -le $outer.Bottom + $Tol)
}

# Geometry and pixel checks of one capture of the window at a display scale: (b) of the scale legs.
# $Found collects the key buttons over the positions of the window (a window that is wider than the screen is measured at two places).
function Measure-Scale([string]$Name, $Proc, [double]$Factor, [bool]$Pixels, [bool]$Reference, $Found) {
    $win = $null; $shot = $null; $limit = $null
    if ($Pixels) {
        $shot = Get-WindowShot $Proc
        if ($null -eq $shot) { Add-Check $Name 'Window found' 'no' '' 'fail' 'No window of the application'; return }
        $win = $shot.Win; $img = $shot.Img
        $limit = [System.Windows.Rect]::new($shot.X, $shot.Y, $img.W, $img.H)
    } else { $win = Get-AppWindow $Proc.Id }
    if ($null -eq $win) { Add-Check $Name 'Window found' 'no' '' 'fail' 'No window of the application'; return }
    $tree = Get-Tree $win
    $hwnd = [IntPtr]$win.Current.NativeWindowHandle
    # The window has an invisible frame of 8 DIP at the left, the right and the bottom: the content lies inside it
    $wr0 = $win.Current.BoundingRectangle
    $fr = [Math]::Round(8 * $Factor) - 2
    $client = [System.Windows.Rect]::new($wr0.X + $fr, $wr0.Y, $wr0.Width - 2 * $fr, $wr0.Height - $fr)
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $screenRect = [System.Windows.Rect]::new($screen.X, $screen.Y, $screen.Width, $screen.Height)
    $listRect = $null
    $pl = $tree | Where-Object { $_.Id -eq 'ProgramList' } | Select-Object -First 1
    if ($pl) { $listRect = $pl.Rect }

    # 1. No control below 24 x 24 DIP (1 pixel for the cut off of UI Automation)
    # UI Automation gives the rectangle of an element in whole pixels cut off from DIP values: the size of an element can be 1 pixel short
    # (the header buttons read 35 px at 150 % while they are drawn 36 px, see Measure-HeaderDrawn). The drawn size is checked exactly there.
    $min = 24 * $Factor - 1
    $scrollParts = 'Line up', 'Line down', 'Page up', 'Page down', 'Line left', 'Line right'
    $controls = @($tree | Where-Object { $_.Type -in $script:ControlKinds -and $_.Name -notin $scrollParts -and -not $_.Off -and -not $_.Rect.IsEmpty -and (Test-Inside $_.Rect $screenRect 0.5) })
    $subs = New-Object System.Collections.ArrayList
    $small = New-Object System.Collections.ArrayList; $counted = 0; $smallest = 99999.0; $smallestName = ''
    foreach ($c in $controls) {
        # a row that the list shows in part (scrolled) is not a control that is too small
        if ($c.Type -eq 'ListItem' -and $listRect -and -not (Test-Inside $c.Rect $listRect 1.5)) { continue }
        $counted++
        $m = [Math]::Min($c.Rect.Width, $c.Rect.Height) / $Factor
        if ($m -lt 32) { [void]$subs.Add(('{0} ''{1}'' id ''{2}'' {3}x{4} px = {5:N2}x{6:N2} DIP' -f $c.Type, $c.Name, $c.Id, $c.Rect.Width, $c.Rect.Height, ($c.Rect.Width / $Factor), ($c.Rect.Height / $Factor))) }
        if ($m -lt $smallest) { $smallest = $m; $smallestName = "$($c.Type) '$($c.Name)' $($c.Rect.Width)x$($c.Rect.Height) px" }
        if ($c.Rect.Width -lt $min -or $c.Rect.Height -lt $min) { [void]$small.Add(('{0} ''{1}'' {2}x{3} px = {4:N1}x{5:N1} DIP' -f $c.Type, $c.Name, $c.Rect.Width, $c.Rect.Height, ($c.Rect.Width / $Factor), ($c.Rect.Height / $Factor))) }
    }
    # every control with a design size below 32 DIP, with its pixels at this scale (the evidence of the size rule)
    Write-Host "Controls below 32 DIP at $Name (x$Factor), $($subs.Count):"
    foreach ($l in ($subs | Sort-Object)) { Write-Host "  $l" }
    Add-Check $Name 'No control below 24 x 24 DIP' ('{0} controls, smallest {1:N1} DIP' -f $counted, $smallest) '>= 24 DIP (1 px for UI Automation)' $(if ($small.Count -eq 0 -and $counted -gt 0) { 'pass' } else { 'fail' }) "smallest: $smallestName; too small: $($small -join ' | ')"

    # 2. Texts: inside the parent, no glyph pixel past the box, the label as wide as at 100 % times the scale
    $texts = @($tree | Where-Object { $_.Type -eq 'Text' -and -not $_.Off -and -not $_.Rect.IsEmpty -and $_.Rect.Width -ge 3 })
    $outside = New-Object System.Collections.ArrayList; $pt = 0
    $past = New-Object System.Collections.ArrayList; $pm = 0
    $short = New-Object System.Collections.ArrayList; $sm = 0
    $cut = New-Object System.Collections.ArrayList; $cm = 0; $widths = New-Object System.Collections.ArrayList
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    foreach ($t in $texts) {
        $shown = if ($Pixels) { Test-Shown $t $limit } else { Test-Visible $t }
        if (-not $shown) { continue }
        $parent = $null; $prect = $null; $ptype = ''; $pid2 = ''; $pname = ''
        # the area that the text may use: its rectangle cut by the rectangles of all its parents (the cells of the list too); a text that a
        # scrolling list or pane shows in part is not checked (the scroll position cuts it, not the layout)
        $clip = $t.Rect; $scrolled = $false
        try {
            $parent = $walker.GetParent($t.El)
            if ($parent) { $pc = $parent.Current; $prect = $pc.BoundingRectangle; $ptype = ($pc.ControlType.ProgrammaticName -replace '^ControlType\.', ''); $pid2 = $pc.AutomationId; $pname = $pc.Name }
            $anc = $parent; $depth = 0
            while ($anc -and $depth -lt 14) {
                $ac = $anc.Current; $aty = ($ac.ControlType.ProgrammaticName -replace '^ControlType\.', '')
                if ($aty -eq 'Window') { break }
                $ar = $ac.BoundingRectangle
                if ($aty -eq 'List' -or $ac.ClassName -match 'ScrollViewer|ScrollContentPresenter|ListBox$') {
                    if (-not $ar.IsEmpty -and -not (Test-Inside $t.Rect $ar 1.5)) { $scrolled = $true; break }
                } elseif (-not $ar.IsEmpty -and $ar.Width -ge 4 -and $ar.Height -ge 4) {
                    $clip = [System.Windows.Rect]::Intersect($clip, $ar)
                }
                $anc = $walker.GetParent($anc); $depth++
            }
        } catch { }
        # a text that a scrolling list or pane shows in part is placed by the scroll position: it is not checked against its parent
        if ($prect -and -not $prect.IsEmpty -and $prect.Width -ge 4 -and -not $scrolled -and $ptype -ne 'List') {
            $pt++
            if (-not (Test-Inside $t.Rect $prect 1.5)) { [void]$outside.Add(("'{0}' {1} not inside {2} '{3}' {4}" -f $t.Name, $t.Rect, $ptype, $pname, $prect)) }
        }
        if ($Pixels) {
            $rc = Convert-Rect $shot $t.Rect
            if ($rc[0] -lt 0 -or $rc[1] -lt 0 -or ($rc[0] + $rc[2]) -gt $img.W -or ($rc[1] + $rc[3]) -gt $img.H) { continue }
            $o = $img.Overflow($rc[0], $rc[1], $rc[2], $rc[3])
            if ($o -ne 'n/a') {
                $pm++
                if ($o -ne '') { [void]$past.Add(("'{0}' {1}: glyph pixels run past the box ({2})" -f $t.Name, $t.Rect, $o)) }
            }
            # glyph pixels at the edge of the area that the text may use, with the text reaching past that edge: the text is cut
            if (-not $scrolled -and -not $clip.IsEmpty) {
                $cc2 = Convert-Rect $shot $clip
                $cu = $img.Clipped($rc[0], $rc[1], $rc[2], $rc[3], $cc2[0], $cc2[1], ($cc2[0] + $cc2[2]), ($cc2[1] + $cc2[3]))
                if ($cu -ne 'n/a') {
                    $cm++
                    if ($cu -ne '') { [void]$cut.Add(("'{0}' {1} in {2} ({3}): glyph pixels at the clip edge ({4})" -f $t.Name, $t.Rect, $ptype, $pname, $cu)) }
                }
            }
            if ($ptype -notin 'ListItem', 'List' -and -not [string]::IsNullOrWhiteSpace($t.Name) -and $t.Name.Length -ge 3) {
                $gb = $img.GlyphBox($rc[0], $rc[1], $rc[2], $rc[3])
                if ($gb) {
                    $gw = $gb[2] - $gb[0] + 1
                    $key = "$($t.Name)|$pid2|$pname"
                    if ($Reference) { $script:RefGlyph[$key] = $gw }
                    elseif ($script:RefGlyph.ContainsKey($key) -and $script:RefGlyph[$key] -ge 12) {
                        $sm++
                        $expect = $script:RefGlyph[$key] * $Factor
                        [void]$widths.Add(('{0:N1}%  {1} px of {2:N0}  ''{3}''' -f (100.0 * ($gw - $expect) / $expect), $gw, $expect, $t.Name))
                        if ([Img]::LabelShort($gw, $expect)) { [void]$short.Add(("'{0}' glyph width {1} px, {2:N0} px expected from 100 %" -f $t.Name, $gw, $expect)) }
                    }
                }
            }
        }
    }
    Add-Check $Name 'Text rectangles inside their parent' "$pt texts" 'all inside (1.5 px)' $(if ($outside.Count -eq 0 -and $pt -gt 0) { 'pass' } else { 'fail' }) ($outside -join ' | ')
    if ($Pixels) {
        Add-Check $Name 'No text runs past its box (glyph pixels against the UI Automation text rectangle)' "$pm texts" '0 past the box' $(if ($past.Count -eq 0 -and $pm -gt 0) { 'pass' } else { 'fail' }) ($past -join ' | ')
        Add-Check $Name 'No text is cut at the edge of its parents (glyph pixels at the clip edge)' "$cm texts" '0 cut' $(if ($cut.Count -eq 0 -and $cm -gt 0) { 'pass' } else { 'fail' }) ($cut -join ' | ')
        if (-not $Reference) {
            Write-Host "Label widths against 100 % x scale at $Name (difference, glyph width, expected):"
            foreach ($l in ($widths | Sort-Object)) { Write-Host "  $l" }
            Add-Check $Name 'Control labels as wide as at 100 % times the scale (not trimmed, not cut)' "$sm labels" 'not shorter than 100 % x scale - max(2.5 px, 4 %)' $(if ($short.Count -eq 0 -and $sm -gt 0) { 'pass' } else { 'fail' }) ($short -join ' | ')
        }
    }

    # 3. The buttons of the command bar and of the details pane whole inside the window
    foreach ($k in $script:KeyButtons) {
        $el = $tree | Where-Object { $_.Type -eq 'Button' -and -not $_.Off -and -not $_.Rect.IsEmpty -and ((($k.Id -ne '') -and $_.Id -eq $k.Id) -or (($k.Id -eq '') -and $_.Name -eq $k.Name)) } | Select-Object -First 1
        if (-not $el) { continue }
        $inside = Test-Inside $el.Rect $client 1.5
        $detail = "{0} in client {1}" -f $el.Rect, $client
        $hit = $true
        if ($Pixels -and (Test-Inside $el.Rect $limit 0.5)) { $hit = Test-Shown $el $limit; if (-not $hit) { $detail += ' (another element covers its middle)' } }
        $ok = $inside -and $hit
        if (-not $Found.ContainsKey($k.Key) -or ($ok -and -not $Found[$k.Key].Ok)) { $Found[$k.Key] = [pscustomobject]@{ Ok = $ok; Detail = "$Name : $detail" } }
    }
    if ($Pixels) { $img.Bmp.Dispose() }
}

# The drawn height of the column header buttons: the fill of a button under the pointer, in pixels, against 24 DIP at this scale.
# UI Automation gives the rectangle of an element in whole pixels cut off from DIP values, so it can be 1 pixel short (35 for 36 at 150 %);
# the fill is what the screen shows.
function Measure-HeaderDrawn([string]$Name, $Proc, [double]$Factor) {
    $shot = Get-WindowShot $Proc
    if ($null -eq $shot) { return }
    try {
        $tree = Get-Tree $shot.Win
        $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $report = New-Object System.Collections.ArrayList; $worst = 0.0; $n = 0
        foreach ($id in 'NameHeader', 'PublisherHeader', 'VersionHeader', 'InstalledHeader', 'CertificateHeader', 'SizeHeader') {
            $b = $tree | Where-Object { $_.Id -eq $id -and -not $_.Off -and -not $_.Rect.IsEmpty } | Select-Object -First 1
            if (-not $b) { continue }
            if (-not (Test-Inside $b.Rect ([System.Windows.Rect]::new($shot.X, $shot.Y, $shot.Img.W, $shot.Img.H)) 0.5)) { continue }
            $cx = [int]($b.Rect.X + $b.Rect.Width / 2); $cy = [int]($b.Rect.Y + $b.Rect.Height / 2)
            [void][Win]::SetCursorPos($cx, $cy); Start-Sleep -Milliseconds 700
            $after = [Img]::Grab($shot.X, $shot.Y, $shot.Img.W, $shot.Img.H)
            $rc = Convert-Rect $shot $b.Rect
            $best = 0; $bestSpan = ''
            # columns inside the right padding of the button, where no letter is: the fill runs over the whole height there
            foreach ($d in 4.5, 5, 5.5, 6, 3.5) {
                $col = [int]($rc[0] + $rc[2] - [Math]::Round($d * $Factor))
                $sp = $after.ChangedSpan($shot.Img, $col, [int]($rc[1] + $rc[3] / 2))
                if ($sp) { $hh = $sp[1] - $sp[0] + 1; if ($hh -gt $best) { $best = $hh; $bestSpan = "$($sp[0])..$($sp[1])" } }
            }
            $after.Bmp.Dispose()
            if ($best -gt 0) { $n++; $drawn = $best / $Factor; [void]$report.Add(("{0} drawn {1} px = {2:N2} DIP (UI Automation {3} px)" -f $id, $best, $drawn, $b.Rect.Height)); if ([Math]::Abs($best - [Math]::Round(24 * $Factor)) -gt $worst) { $worst = [Math]::Abs($best - [Math]::Round(24 * $Factor)) } }
            else { [void]$report.Add("$id : no hover fill found (UI Automation $($b.Rect.Height) px)") }
        }
        Write-Host "Header buttons drawn at $Name :"; foreach ($l in $report) { Write-Host "  $l" }
        Add-Check $Name 'Column header buttons drawn 24 DIP high (hover fill, pixels)' "$n buttons, largest difference $worst px" "= round(24 x scale) = $([Math]::Round(24 * $Factor)) px (1 px for the edge)" $(if ($n -ge 1 -and $worst -le 1) { 'pass' } else { 'fail' }) ($report -join ' | ')
    } finally { [void][Win]::SetCursorPos(2, 2); $shot.Img.Bmp.Dispose() }
}

# The focus ring of the element that the first Tab reaches: Tab on a window that has no ring, then the pixels that changed
# around the element. $Xs are the places of the window (a window wider than the screen is shown at the left and at the
# right edge): a capture before the Tab at each place, and the ring is measured at the place where the element is whole.
function Measure-Focus([string]$Name, $Proc, [double]$Factor, $Xs) {
    $win = Get-AppWindow $Proc.Id
    $hwnd = [IntPtr]$win.Current.NativeWindowHandle
    $befores = New-Object System.Collections.ArrayList
    foreach ($x in $Xs) {
        if ($null -ne $x) { [Win]::MoveTo($hwnd, [int]$x, 0); Start-Sleep -Milliseconds 700 }
        $b = Get-WindowShot $Proc
        if ($null -eq $b) { Add-Check $Name 'Window found' 'no' '' 'fail' 'No window of the application'; return }
        [void]$befores.Add($b)
    }
    $was = ''
    try { $f0 = $AE::FocusedElement; $was = "$($f0.Current.ControlType.ProgrammaticName -replace '^ControlType\.', '') '$($f0.Current.Name)' id '$($f0.Current.AutomationId)'" } catch { }
    # Tab 8 times from where the focus is (the list) and log the element of each Tab; the focus ring is measured at the first
    # element that is not a caption button of the window (the caption buttons are not Tab stops in stock Windows)
    $order = New-Object System.Collections.ArrayList
    $target = $null; $captionStop = $false
    for ($t = 1; $t -le 8; $t++) {
        [Win]::PressTab()
        Start-Sleep -Milliseconds 900
        $f = $null
        try { $f = $AE::FocusedElement } catch { }
        if ($null -eq $f -or $f.Current.ProcessId -ne $Proc.Id) { [void]$order.Add("Tab ${t}: no element of the application"); continue }
        $cc = $f.Current
        $typ = ($cc.ControlType.ProgrammaticName -replace '^ControlType\.', '')
        $isCaption = ($typ -eq 'Button' -and ($cc.AutomationId -match '^PART_(Minimize|Maximize|Restore|FullScreen|Close)Button$' -or $cc.Name -in 'Minimize', 'Maximize', 'Restore', 'Close', 'Restore Down'))
        if ($isCaption) { $captionStop = $true }
        [void]$order.Add(("Tab {0}: {1} '{2}' id '{3}' rect {4}{5}" -f $t, $typ, $cc.Name, $cc.AutomationId, $cc.BoundingRectangle, $(if ($isCaption) { ' (CAPTION BUTTON)' } else { '' })))
        if ($null -eq $target -and -not $isCaption) { $target = $f; $targetTab = $t; Measure-FocusRing $Name $Proc $Factor $Xs $befores $f $t $was }
    }
    Write-Host "Tab order from the list ($was):"
    foreach ($l in $order) { Write-Host "  $l" }
    Add-Check $Name 'No caption button of the window is a Tab stop' $(if ($captionStop) { 'a caption button takes the focus' } else { 'none' }) 'no caption button in the first 8 Tab stops' $(if ($captionStop) { 'fail' } else { 'pass' }) "focus before Tab: $was; $($order -join ' | ')"
    if ($null -eq $target) { Add-Check $Name 'Focus ring of the element that a Tab reaches' 'none' '' 'fail' "no application element that is not a caption button had the focus in 8 Tabs" }
    foreach ($b in $befores) { $b.Img.Bmp.Dispose() }
}

# The focus ring of one element: the pixels of its rectangle against the capture before the first Tab, at the place of the window where it is whole
function Measure-FocusRing([string]$Name, $Proc, [double]$Factor, $Xs, $befores, $f, [int]$Tab, [string]$was) {
    $win = Get-AppWindow $Proc.Id
    $hwnd = [IntPtr]$win.Current.NativeWindowHandle
    $cc = $f.Current
    $fn = "Tab $Tab : $($cc.ControlType.ProgrammaticName -replace '^ControlType\.', '') '$($cc.Name)' id '$($cc.AutomationId)'"
    $done = $false
    for ($k = $Xs.Count - 1; $k -ge 0 -and -not $done; $k--) {
        if ($null -ne $Xs[$k]) { [Win]::MoveTo($hwnd, [int]$Xs[$k], 0); Start-Sleep -Milliseconds 700 }
        $after = Get-WindowShot $Proc
        if ($null -eq $after) { continue }
        $rc = Convert-Rect $after $cc.BoundingRectangle
        $visW = [Math]::Min($rc[0] + $rc[2], $after.Img.W) - [Math]::Max($rc[0], 0)
        $visH = [Math]::Min($rc[1] + $rc[3], $after.Img.H) - [Math]::Max($rc[1], 0)
        if ($visW -ge 0.75 * $rc[2] -and $visH -ge 0.75 * $rc[3]) {
            $ring = $after.Img.FocusRing($befores[$k].Img, $rc[0], $rc[1], $rc[2], $rc[3])
            $after.Img.Save((Join-Path $OutDir ('{0}-focus.png' -f ($Name -replace '[^A-Za-z0-9]+', '-').Trim('-'))))
            Add-Check $Name 'Focus ring of the element that a Tab reaches' ('{0:N2}' -f $ring.Ratio) '>= 3 on at least 1 side' $(if ($ring.Sides -ge 1 -and $ring.Ratio -ge 3) { 'pass' } else { 'fail' }) "$fn; focus before Tab: $was; sides with a ring: $($ring.Sides); $($ring.Detail)"
            $done = $true
        }
        $after.Img.Bmp.Dispose()
    }
    if (-not $done) { Add-Check $Name 'Focus ring of the element that a Tab reaches' $fn '' 'skip' 'the element is not whole on the screen at any place of the window' }
}

# The theme of the window while it runs (light or dark), the same wait as in the states above
function Set-AndFollow([bool]$Light, $Proc) {
    Set-ThemeMode ([int]$Light)
    return (Wait-Until {
        $s = Get-WindowShot $Proc
        if ($null -eq $s) { return $false }
        $m = $s.Img.Region(0, 0, $s.Img.W, $s.Img.H).Mode; $s.Img.Bmp.Dispose()
        $l = [Img]::Lum($m)
        if ($Light) { return $l -gt 0.6 } else { return $l -lt 0.1 }
    } 25 1000)
}

# One display scale: apply it, start the application fresh, check the window DPI, then the window at each place and size.
function Invoke-ScaleLeg($Leg) {
    $pct = $Leg.Scale; $factor = $pct / 100.0
    $row = Select-Mode $pct
    $rec = [ordered]@{ Scale = $pct; Mode = ''; Applied = $false; Method = ''; Detail = ''; WindowDpi = ''; ExpectedDpi = [int][Math]::Round(96 * $pct / 100); Reference = [bool]$Leg.Reference; Reason = ''; ApiError = $null }
    $State = "Scale $pct %"
    if (-not $row) {
        $rec.Detail = "no mode offers $pct % (largest scale of each mode: $(($script:ModeTable | ForEach-Object { '{0}x{1}={2}' -f $_.W, $_.H, $_.Max }) -join ' '))"
        $rec.Reason = 'no screen mode offers this scale'
        Add-Check $State 'Scale applied' 'no' '' 'fail' $rec.Detail
        [void]$script:ScaleLegs.Add([pscustomobject]$rec); return
    }
    $rec.Mode = "$($row.W)x$($row.H)"
    $res = Set-DisplayScale $pct $row
    $rec.Applied = $res.Applied; $rec.Method = $res.Method; $rec.Detail = $res.Log
    if ($res.PSObject.Properties['Reason']) { $rec.Reason = $res.Reason }
    if ($res.PSObject.Properties['ApiError']) { $rec.ApiError = $res.ApiError }
    if (-not $res.Applied) {
        Add-Check $State 'Scale applied' 'no' '' 'fail' "NOT TESTABLE: $($res.Log)"
        [void]$script:ScaleLegs.Add([pscustomobject]$rec); return
    }
    $cur = [Disp]::Current(); $sc = [Disp]::Scale()
    Write-Host "Applied: screen $($cur[0])x$($cur[1]), scale of the screen now $($sc[2]) % (maximum $($sc[3]) %), method $($res.Method)"
    Set-ThemeMode 1
    $app = Start-FreshApp
    $proc2 = $app.Proc
    try {
        if (-not $app.Up) { Add-Check $State 'Application started' 'no' '' 'fail' "exited=$($proc2.HasExited)"; return }
        $win = Get-AppWindow $proc2.Id
        $hwnd = [IntPtr]$win.Current.NativeWindowHandle
        # (a) the DPI of the window of the application
        $dpi = [Disp]::GetDpiForWindow($hwnd)
        $rec.WindowDpi = "$dpi"
        Add-Check $State 'Window DPI (GetDpiForWindow) equals the scale' "$dpi dpi" "$($rec.ExpectedDpi) dpi ($pct %)" $(if ($dpi -eq $rec.ExpectedDpi) { 'pass' } else { 'fail' }) "screen $($cur[0])x$($cur[1]), scale of the screen $($sc[2]) %, method $($res.Method)"
        $pixels = -not $script:Covered
        if ($pixels) {
            $c = Resolve-Cover $proc2
            if ($c -ne '') { $pixels = $false; $script:Covered = $true; $script:CoverName = $c; Write-Host "Covered by $c" }
        }
        # the element of the first Tab, before anything else takes the focus
        if ($pixels) {
            $w0 = (Get-AppWindow $proc2.Id).Current.BoundingRectangle
            $sw0 = [System.Windows.Forms.SystemInformation]::VirtualScreen.Width
            $fx = @(, $null)
            if ($w0.Width -gt $sw0 + 1) { $fx = @(0, [int]($sw0 - $w0.Width)) }
            try { Measure-Focus "$State light default size" $proc2 $factor $fx } catch { Add-Check $State 'Focus ring of the element that a Tab reaches' 'error' '' 'fail' $_.Exception.Message }
        }
        try {
            $rows0 = @((Get-Tree (Get-AppWindow $proc2.Id)) | Where-Object { $_.Type -eq 'ListItem' -and (Test-Visible $_) })
            if ($rows0.Count -ge 2) { $rows0[1].El.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() }
        } catch { Write-Host "Select failed: $($_.Exception.Message)" }
        Start-Sleep -Seconds 1
        $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $wr = (Get-AppWindow $proc2.Id).Current.BoundingRectangle
        $cr = [Win]::ClientRect($hwnd)
        $dipW = $cr[2] / $factor; $dipH = $cr[3] / $factor
        Add-Check $State 'Window at its default size' ('client {0:N0} x {1:N0} DIP' -f $dipW, $dipH) '' 'info' "outer $([int]$wr.Width) x $([int]$wr.Height) px on a screen of $($screen.Width) x $($screen.Height) px = $([Math]::Round($screen.Width / $factor)) x $([Math]::Round($screen.Height / $factor)) DIP"
        if (-not $pixels) { Add-Check $State 'Pixel checks (text contrast, text pixels, focus ring)' 'no' '' 'skip' "NOT TESTABLE on this runner: the application is covered by $($script:CoverName); the checks of the window DPI and of the UI Automation geometry ran" }
        $found = @{}
        # the places of the window: one, or two when it is larger than the screen
        $xs = @(, $null); $ys = @(, $null)
        if ($wr.Width -gt $screen.Width + 1) { $xs = @(0, [int]($screen.Width - $wr.Width)) }
        if ($wr.Height -gt $screen.Height + 1) { $ys = @(0, [int]($screen.Height - $wr.Height)) }
        $places = New-Object System.Collections.ArrayList
        foreach ($yy in $ys) { foreach ($xx in $xs) { [void]$places.Add(@($xx, $yy)) } }
        if ($places.Count -gt 1) { Add-Check $State 'Window is larger than the screen' "$([int]$wr.Width) x $([int]$wr.Height) px" "screen $($screen.Width) x $($screen.Height) px" 'info' "measured at $($places.Count) places of the window; a control counts when it is whole on the screen at one of them" }
        $n = 0
        foreach ($pl in $places) {
            $n++
            $tag = if ($places.Count -gt 1) { " place $n of $($places.Count)" } else { '' }
            if ($null -ne $pl[0] -or $null -ne $pl[1]) {
                $r0 = (Get-AppWindow $proc2.Id).Current.BoundingRectangle
                $nx = if ($null -ne $pl[0]) { [int]$pl[0] } else { [int]$r0.X }; $ny = if ($null -ne $pl[1]) { [int]$pl[1] } else { [int]$r0.Y }
                [Win]::MoveTo($hwnd, $nx, $ny); Start-Sleep -Milliseconds 800
            }
            $nameL = "$State light default size$tag"
            if ($pixels) {
                try { Measure-State $nameL $proc2 @{ Kind = 'theme'; Light = $true } $false } catch { Add-Check $nameL 'Measurement' 'error' '' 'fail' $_.Exception.Message }
            }
            Measure-Scale $nameL $proc2 $factor $pixels ([bool]$Leg.Reference) $found
            if ($pixels -and $n -eq 1) { try { Measure-HeaderDrawn $nameL $proc2 $factor } catch { Add-Check $nameL 'Column header buttons drawn 24 DIP high (hover fill, pixels)' 'error' '' 'fail' $_.Exception.Message } }
        }
        # dark: the same checks of the contrast and of the text at this scale
        if ($pixels) {
            $follow = Set-AndFollow $false $proc2
            Add-Check "$State dark" 'Window follows the dark theme' "$follow" 'true' $(if ($follow) { 'pass' } else { 'fail' }) ''
            $n = 0
            foreach ($pl in $places) {
                $n++
                if ($places.Count -gt 1) { $r0 = (Get-AppWindow $proc2.Id).Current.BoundingRectangle; [Win]::MoveTo($hwnd, $(if ($null -ne $pl[0]) { [int]$pl[0] } else { [int]$r0.X }), $(if ($null -ne $pl[1]) { [int]$pl[1] } else { [int]$r0.Y })); Start-Sleep -Milliseconds 800 }
                $nameD = "$State dark default size$(if ($places.Count -gt 1) { " place $n of $($places.Count)" })"
                try { Measure-State $nameD $proc2 @{ Kind = 'theme'; Light = $false } $false } catch { Add-Check $nameD 'Measurement' 'error' '' 'fail' $_.Exception.Message }
            }
            [void](Set-AndFollow $true $proc2)
        }
        # the minimum size 1040 x 560 DIP: asked for a size of 100 x 100 px, the window stops at its minimum
        $nameM = "$State light minimum size"
        [Win]::ResizeTo($hwnd, 100, 100); Start-Sleep -Seconds 2
        $wm = (Get-AppWindow $proc2.Id).Current.BoundingRectangle
        $fits = ($wm.Width -le $screen.Width + 2 -and $wm.Height -le $screen.Height + 2)
        if ($Leg.Reference) {
            $script:MinOuter = @($wm.Width, $wm.Height)
            $okMin = ($wm.Width -ge 1040 -and $wm.Width -le 1072 -and $wm.Height -ge 560 -and $wm.Height -le 600)
            $lim = '1040 x 560 DIP plus the frame (at most 1072 x 600)'
        } elseif ($script:MinOuter) {
            # the window frame in pixels does not scale in a straight line (16, 18, 22 and 26 px wide at 100, 125, 150 and 200 %)
            $ew = $script:MinOuter[0] * $factor; $eh = $script:MinOuter[1] * $factor
            $okMin = ([Math]::Abs($wm.Width - $ew) -le 8 -and [Math]::Abs($wm.Height - $eh) -le 8)
            $lim = ('{0:N0} x {1:N0} px = the size at 100 % times {2} (8 px)' -f $ew, $eh, $factor)
        } else { $okMin = $true; $lim = 'no reference' }
        Add-Check $nameM 'Window at the minimum size' ('outer {0:N0} x {1:N0} px = {2:N1} x {3:N1} DIP' -f $wm.Width, $wm.Height, ($wm.Width / $factor), ($wm.Height / $factor)) $lim $(if ($okMin) { 'pass' } else { 'fail' }) "screen $($screen.Width) x $($screen.Height) px; whole on the screen: $fits"
        if ($fits) {
            [Win]::MoveTo($hwnd, [int][Math]::Max(0, ($screen.Width - $wm.Width) / 2), 0); Start-Sleep -Milliseconds 800
            if ($pixels) { try { Measure-State $nameM $proc2 @{ Kind = 'theme'; Light = $true } $false } catch { Add-Check $nameM 'Measurement' 'error' '' 'fail' $_.Exception.Message } }
            Measure-Scale $nameM $proc2 $factor $pixels $false $found
        } else {
            Add-Check $nameM 'Minimum size on the screen' "$([int]$wm.Width) x $([int]$wm.Height) px" "screen $($screen.Width) x $($screen.Height) px" 'info' "NOT TESTABLE as a whole: the minimum size does not fit the screen of $($rec.Mode); the default-size checks above ran at the minimum size, at $($places.Count) places of the window"
        }
        # the buttons of the command bar and of the details pane, over all places
        $bad = @(); $miss = @()
        foreach ($k in $script:KeyButtons) {
            if (-not $found.ContainsKey($k.Key)) { $miss += $k.Key } elseif (-not $found[$k.Key].Ok) { $bad += "$($k.Key): $($found[$k.Key].Detail)" }
        }
        Add-Check $State 'Command bar and details pane buttons whole inside the window' "$($script:KeyButtons.Count - $miss.Count - $bad.Count) of $($script:KeyButtons.Count)" 'all whole and not covered' $(if ($miss.Count -eq 0 -and $bad.Count -eq 0) { 'pass' } else { 'fail' }) "missing or not visible: $($miss -join ', '); clipped: $($bad -join ' | ')"
    } finally {
        Stop-OwnApp $proc2
        [void]$script:ScaleLegs.Add([pscustomobject]$rec)
    }
}

function Invoke-ScaleLegs {
    $script:Covered = ($cover -ne '')
    $script:CoverName = $cover
    Write-Host '::group::Display modes and the scale of each'
    Stop-OwnApp $proc
    Set-ThemeMode 1
    $script:OrigMode = [Disp]::Current()
    $script:ModeTable = Get-ModeTable
    Write-Host '::endgroup::'
    try {
        foreach ($pct in 100, 125, 150, 200) {
            Write-Host "::group::Display scale $pct %"
            try { Invoke-ScaleLeg ([pscustomobject]@{ Scale = $pct; Reference = ($pct -eq 100) }) }
            catch { Add-Check "Scale $pct %" 'Scale leg' 'error' '' 'fail' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
            Write-Host '::endgroup::'
        }
    } finally { Restore-Display }
}

# A scale that cannot be applied. On the ARM64 leg the step is "not testable", with the exact error. On x64 the job fails when
# the mode table is empty, when no scale was measured, or when a scale fails; the only exemption is: all three scales fail with the
# same non-zero result of the same Windows call (a tooling error that is recorded with its number). "No mode offers the scale"
# is never an exemption: it is a result of the table, not of the tool.
function Resolve-ScaleStatus {
    $legs = @($script:ScaleLegs | Where-Object { -not $_.Reference })
    $bad = @($legs | Where-Object { -not $_.Applied })
    $measured = @($legs | Where-Object { $_.Applied }).Count
    $same = ($bad.Count -eq 3 -and @($bad | Where-Object { $null -ne $_.ApiError -and $_.ApiError -ne 0 -and $_.Reason -ne '' }).Count -eq 3 -and @($bad | ForEach-Object { "$($_.ApiError)|$($_.Reason)" } | Select-Object -Unique).Count -eq 1)
    foreach ($c in $script:Checks) {
        if ($c.Check -ne 'Scale applied' -or $c.Status -ne 'fail') { continue }
        if ($Leg -eq 'arm64') { $c.Status = 'skip'; $c.Detail = "NOT TESTABLE on the arm64 leg (the scale step): $($c.Detail)" }
        elseif ($same) { $c.Status = 'info'; $c.Detail = "INFORMATIONAL: all three scales failed with the same error of the same Windows call ($($bad[0].Reason)); $($c.Detail)" }
    }
    if ($Leg -ne 'arm64') {
        if ($script:ModeTable.Count -eq 0) { Add-Check 'Scale legs' 'Screen modes listed' '0' '>= 1' 'fail' 'the table of screen modes is empty: no scale can be applied or measured' }
        elseif ($measured -eq 0 -and -not $same) { Add-Check 'Scale legs' 'At least one scale above 100 % measured' '0 of 3' '>= 1' 'fail' 'no scale of 125, 150 or 200 % was applied and measured' }
        elseif ($measured -eq 0) { Add-Check 'Scale legs' 'At least one scale above 100 % measured' '0 of 3' '' 'info' "INFORMATIONAL: $($bad[0].Reason)" }
    }
}

# ---------------------------------------------------------------- Mica
# The question: does the window get the Mica backdrop, and does it show the solid color (SolidBackgroundFillColorBase) where the
# design says so: in a contrast theme and with transparency effects off? Mica draws the blurred desktop wallpaper under the window,
# so the empty band at the edge of the window (the padding between the regions) is measured on two desktop wallpapers of very
# different colors. The same pixels on both wallpapers, equal to the solid color of the state, is the solid background. Pixels that
# follow the wallpaper are Mica. The runner may not draw Mica; the DWM attribute 38 (system backdrop type) is read next to the pixels.
$script:MicaInit = $false
$script:MicaOriginalWallpaper = $null
$script:MicaWallpapers = @{}
$script:MicaVerdicts = @{}
$script:MicaTransparencyTouched = $false

function Set-Transparency([int]$On) {
    $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
    Set-ItemProperty -Path $key -Name EnableTransparency -Value $On -Type DWord
    $script:MicaTransparencyTouched = $true
    [Win]::Broadcast('ImmersiveColorSet')
}

function Restore-Wallpaper {
    if ($null -ne $script:MicaOriginalWallpaper) {
        try { [void][Mica]::SetWallpaper($script:MicaOriginalWallpaper) } catch { Write-Host "Wallpaper restore failed: $($_.Exception.Message)" }
        $script:MicaOriginalWallpaper = $null
    }
}

function Initialize-Mica {
    if ($script:MicaInit) { return }
    $script:MicaInit = $true
    $dir = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }
    $script:MicaOriginalWallpaper = [Mica]::GetWallpaper()
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    # a pure red and a pure blue: Mica takes the color of the wallpaper under the window, so the two must give two different backgrounds
    foreach ($w in @(@('red', 220, 20, 20), @('blue', 20, 60, 220))) {
        $f = Join-Path $dir "mica-wallpaper-$($w[0]).bmp"
        [Mica]::SolidBitmap($f, [Math]::Max($screen.Width, 1920), [Math]::Max($screen.Height, 1200), $w[1], $w[2], $w[3])
        $script:MicaWallpapers[$w[0]] = [pscustomobject]@{ Name = $w[0]; File = $f; Rgb = ($w[1] -shl 16) -bor ($w[2] -shl 8) -bor $w[3] }
    }
    Write-Host "Original wallpaper: '$($script:MicaOriginalWallpaper)'; test wallpapers: $(($script:MicaWallpapers.Values | ForEach-Object { '{0} {1}' -f $_.Name, (Hex $_.Rgb) }) -join ', ')"
}

# Facts of the runner image that decide whether Mica can be drawn
function Write-MicaFacts($Proc) {
    $v = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
    $os = "$($v.ProductName) | edition $($v.EditionID) | installation type $($v.InstallationType) | build $($v.CurrentBuild).$($v.UBR) | version $($v.DisplayVersion)"
    $gpu = try { (Get-CimInstance Win32_VideoController | ForEach-Object { "$($_.Name) (driver $($_.DriverVersion), $($_.CurrentHorizontalResolution)x$($_.CurrentVerticalResolution))" }) -join '; ' } catch { "error: $($_.Exception.Message)" }
    $tr = try { (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction Stop).EnableTransparency } catch { 'not set' }
    $dwm = @(Get-Process -Name dwm -ErrorAction SilentlyContinue).Count
    Add-Check 'Mica' 'Runner image' $v.CurrentBuild 'Mica needs build 22621 or later (system backdrop type) and a compositor' 'info' "$os | video: $gpu | dwm.exe processes: $dwm | composition enabled: $([Mica]::Composition()) | EnableTransparency before the run: $tr"
    $win = Get-AppWindow $Proc.Id
    if ($win) {
        $h = [IntPtr]$win.Current.NativeWindowHandle
        $a = [Mica]::Attr($h, 38); $b = [Mica]::Attr($h, 1029)
        Add-Check 'Mica' 'DWM attribute 38 (system backdrop type) of the window at start' $a[1] '2 = Mica' 'info' "result code $($a[0]); attribute 1029 (Mica effect) $($b[1]) result code $($b[0]); window handle $($h.ToInt64())"
    }
}

# The empty band of the window: the most common color, its share and the largest distance from it. The window is put in front first
# (Mica draws its fallback color while the window is not the active window).
function Get-MicaSample($Proc) {
    $shot = Get-WindowShot $Proc
    if ($null -eq $shot) { return $null }
    $shot.Img.Bmp.Dispose()
    $h = [IntPtr]$shot.Win.Current.NativeWindowHandle
    $c = [Win]::ClientRect($h)
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $x0 = [int][Math]::Max($c[0], $screen.X); $y0 = [int][Math]::Max($c[1], $screen.Y)
    $x1 = [int][Math]::Min($c[0] + $c[2], $screen.Right); $y1 = [int][Math]::Min($c[1] + $c[3], $screen.Bottom)
    $img = [Img]::Grab($x0, $y0, ($x1 - $x0), ($y1 - $y0))
    $px = [Mica]::Band($img.P, $img.W, $img.H, ($x0 - $c[0]), ($y0 - $c[1]), $c[2], $c[3])
    $groups = @($px | Group-Object | Sort-Object Count -Descending)
    $mode = [int]$groups[0].Name
    $far = 0; foreach ($p in $px) { $d = Get-ColorDistance $p $mode; if ($d -gt $far) { $far = $d } }
    return [pscustomobject]@{
        Mode = $mode; Count = $px.Count; Share = [Math]::Round($groups[0].Count / $px.Count, 2); Far = $far
        Foreground = ([Mica]::Foreground() -eq $h.ToInt64()); Client = ('{0},{1} {2}x{3}' -f $c[0], $c[1], $c[2], $c[3]); Img = $img; Handle = $h
    }
}

# The color of the desktop itself: the application is minimized for a moment and five points of the screen are read
function Get-DesktopColors($Proc) {
    $win = Get-AppWindow $Proc.Id
    $wp = $win.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
    $wp.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
    Start-Sleep -Seconds 2
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $out = @()
    foreach ($f in @(@(0.5, 0.5), @(0.8, 0.3), @(0.3, 0.7), @(0.6, 0.15), @(0.9, 0.6))) {
        $i = [Img]::Grab([int]($screen.X + $screen.Width * $f[0]), [int]($screen.Y + $screen.Height * $f[1]), 1, 1)
        $out += (Hex ($i.P[0] -band 0xFFFFFF)); $i.Bmp.Dispose()
    }
    $wp.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Normal)
    Start-Sleep -Seconds 2
    return ($out -join ' ')
}

# solid: both wallpapers give the expected color; wallpaper: the pixels follow the wallpaper; other: neither
function Get-MicaVerdict([int]$A, [int]$B, [int]$Expected) {
    if ((Get-ColorDistance $A $Expected) -le 2 -and (Get-ColorDistance $B $Expected) -le 2) { return 'solid' }
    if ((Get-ColorDistance $A $B) -ge 6) { return 'wallpaper' }
    return 'other'
}

# $Kind: 'normal' (Mica is possible), 'hc' (a contrast theme: the doc says solid, the color COLOR_WINDOW), 'off' (transparency effects off: the doc says solid)
# $Baseline: the key of the verdict of an earlier state that this state must equal (Mica comes back), or ''
function Measure-Mica([string]$Name, $Proc, [string]$Kind, [bool]$Light, [string]$Key = '', [string]$Baseline = '', [bool]$Desktop = $false) {
    Initialize-Mica
    $win = Get-AppWindow $Proc.Id
    if ($null -eq $win) { Add-Check $Name 'Mica: window found' 'no' '' 'fail' 'No window of the application'; return }
    $h = [IntPtr]$win.Current.NativeWindowHandle
    $expected = if ($Kind -eq 'hc') { (Get-Palette).Window } elseif ($Light) { 0xF3F3F3 } else { 0x202020 }
    $safe = ($Name -replace '[^A-Za-z0-9]+', '-').Trim('-')
    $res = @{}
    try {
        foreach ($wp in @($script:MicaWallpapers['red'], $script:MicaWallpapers['blue'])) {
            $r = [Mica]::SetWallpaper($wp.File)
            Start-Sleep -Seconds 3
            $desk = if ($Desktop) { Get-DesktopColors $Proc } else { '' }
            $s1 = Get-MicaSample $Proc
            Start-Sleep -Milliseconds 1500
            $s2 = Get-MicaSample $Proc
            if ($null -eq $s1 -or $null -eq $s2) { Add-Check $Name 'Mica: band sampled' 'no' '' 'fail' 'No window of the application'; return }
            $s2.Img.Save((Join-Path $OutDir "mica-$safe-$($wp.Name).png")); $s1.Img.Bmp.Dispose(); $s2.Img.Bmp.Dispose()
            $res[$wp.Name] = [pscustomobject]@{ Set = $r; Wallpaper = (Hex $wp.Rgb); First = $s1.Mode; S = $s2; Desktop = $desk; Stable = ($s1.Mode -eq $s2.Mode) }
        }
    } finally {
        [void][Mica]::SetWallpaper($script:MicaOriginalWallpaper)
    }
    $red = $res['red']; $blue = $res['blue']
    $a38 = [Mica]::Attr($h, 38); $a1029 = [Mica]::Attr($h, 1029); $dark = [Mica]::Attr($h, 20)
    Add-Check $Name 'Mica: DWM system backdrop type (attribute 38)' $a38[1] '0 auto, 1 none, 2 Mica, 3 acrylic, 4 tabbed' 'info' "result code $($a38[0]); attribute 1029 $($a1029[1]) (code $($a1029[0])); immersive dark mode $($dark[1]); foreground window is the application: red $($red.S.Foreground), blue $($blue.S.Foreground); client $($red.S.Client)"
    $detail = "wallpaper red $($red.Wallpaper): band $(Hex $red.S.Mode) (first read $(Hex $red.First), share $($red.S.Share) of $($red.S.Count) points, largest distance $($red.S.Far)); wallpaper blue $($blue.Wallpaper): band $(Hex $blue.S.Mode) (first read $(Hex $blue.First), share $($blue.S.Share) of $($blue.S.Count) points, largest distance $($blue.S.Far)); expected solid color $(Hex $expected)"
    if ($Desktop) { $detail += "; desktop pixels with the window minimized: red [$($red.Desktop)], blue [$($blue.Desktop)]" }
    $reliable = ($red.S.Count -ge 20 -and $blue.S.Count -ge 20 -and $red.S.Share -ge 0.6 -and $blue.S.Share -ge 0.6 -and $red.S.Foreground -and $blue.S.Foreground -and $red.Stable -and $blue.Stable)
    if (-not $reliable) {
        Add-Check $Name 'Mica: pixels of the empty band' "$(Hex $red.S.Mode) / $(Hex $blue.S.Mode)" 'a stable band of one color, window in front' 'fail' "the measurement is not reliable. $detail"
        return
    }
    $verdict = Get-MicaVerdict $red.S.Mode $blue.S.Mode $expected
    $script:MicaLast = $blue.S.Mode
    if ($Key -ne '') { $script:MicaVerdicts[$Key] = $verdict }
    $value = "red $(Hex $red.S.Mode), blue $(Hex $blue.S.Mode): $verdict"
    if ($Kind -eq 'hc') {
        Add-Check $Name 'Mica: a contrast theme shows the solid window color' $value "both wallpapers give COLOR_WINDOW $(Hex $expected)" $(if ($verdict -eq 'solid') { 'pass' } else { 'fail' }) $detail
    } elseif ($Kind -eq 'off') {
        Add-Check $Name 'Mica: transparency effects off show the solid color' $value "both wallpapers give $(Hex $expected)" $(if ($verdict -eq 'solid') { 'pass' } else { 'fail' }) $detail
    } elseif ($Baseline -ne '') {
        $was = $script:MicaVerdicts[$Baseline]
        if ($was -eq 'wallpaper') { Add-Check $Name 'Mica: the material is back' $value "same as $Baseline (wallpaper)" $(if ($verdict -eq 'wallpaper') { 'pass' } else { 'fail' }) $detail }
        else { Add-Check $Name 'Mica: the material is back' $value "same as $Baseline ($was)" $(if ($verdict -eq $was) { 'pass' } else { 'info' }) "NOT TESTABLE as Mica: the state $Baseline did not show Mica. $detail" }
    } else {
        $status = switch ($verdict) { 'wallpaper' { 'pass' } 'solid' { 'skip' } default { 'info' } }
        $note = if ($verdict -eq 'solid') { "NOT TESTABLE: this runner shows the solid color $(Hex $expected) on both wallpapers, so no Mica is drawn (attribute 38 is $($a38[1])). " } else { '' }
        Add-Check $Name 'Mica: the window background is the Mica material' $value 'the pixels follow the wallpaper' $status "$note$detail"
    }
}

# Mica samples the wallpaper only, not the windows behind the window: a full-screen red form under the application must not change the band
function Measure-MicaWindowsBehind($Proc, [bool]$Light) {
    Initialize-Mica
    [void][Mica]::SetWallpaper($script:MicaWallpapers['blue'].File)
    $form = New-Object System.Windows.Forms.Form
    try {
        $form.FormBorderStyle = 'None'; $form.ShowInTaskbar = $false; $form.StartPosition = 'Manual'
        $form.Bounds = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $form.BackColor = [System.Drawing.Color]::FromArgb(220, 20, 20)
        $form.Show()
        for ($i = 0; $i -lt 10; $i++) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 300 }
        $withForm = Get-MicaSample $Proc
        $withForm.Img.Bmp.Dispose()
    } finally {
        $form.Close(); $form.Dispose()
        [void][Mica]::SetWallpaper($script:MicaOriginalWallpaper)
    }
    $without = $script:MicaLast
    $same = ((Get-ColorDistance $withForm.Mode $without) -le 2)
    Add-Check 'Light' 'Mica: windows behind the window do not change the band' "form red: $(Hex $withForm.Mode), without the form (wallpaper blue): $(Hex $without)" 'equal within 2' $(if ($same) { 'pass' } else { 'fail' }) "a red full-screen form of this script was behind the application; the wallpaper was blue. Mica samples the wallpaper only. If the background is solid this check cannot tell the two apart"
}

# The switch "Mica background" of the settings of the window. Off gives the solid window color by the application's own request
# (TransparencyLevelHint None, no class mica, the brush SolidBackgroundFillColorBase). Returns the state that was read back.
function Set-MicaSwitch($Proc, [bool]$On) {
    $win = Get-AppWindow $Proc.Id
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::AutomationIdProperty, 'MicaSwitch')
    $e = $win.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if ($null -eq $e) { return 'MicaSwitch not found' }
    $tp = $e.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    $want = if ($On) { [System.Windows.Automation.ToggleState]::On } else { [System.Windows.Automation.ToggleState]::Off }
    if ($tp.Current.ToggleState -ne $want) { $tp.Toggle() }
    Start-Sleep -Seconds 3
    return "ToggleState $($tp.Current.ToggleState)"
}

# Transparency effects off (HKCU ...\Themes\Personalize EnableTransparency = 0 and the broadcast of ImmersiveColorSet), in light and in dark:
# first while the window runs, then a fresh start of the application with the setting already off, then the setting back on
function Invoke-MicaTransparencyOff {
    foreach ($light in $true, $false) {
        $n = if ($light) { 'Light' } else { 'Dark' }
        Write-Host "::group::Mica, transparency effects off, $n"
        try {
            Set-ThemeMode ([int]$light)
            Start-Sleep -Seconds 3
            # The application's own switch: off must give the exact solid color, on gives what the state Light or Dark gave. A difference
            # between the two colors shows that the window takes the Mica path (class mica, transparent brush) when the switch is on.
            $sw = Set-MicaSwitch $script:proc $false
            Write-Host "Mica switch off: $sw"
            Measure-Mica "$n, Mica switch off" $script:proc 'off' $light
            $sw = Set-MicaSwitch $script:proc $true
            Write-Host "Mica switch on: $sw"
            Measure-Mica "$n, Mica switch on again" $script:proc 'normal' $light '' $n
            Set-Transparency 0
            Start-Sleep -Seconds 4
            Measure-Mica "$n, transparency off (live)" $script:proc 'off' $light
            Stop-OwnApp $script:proc
            $f = Start-FreshApp
            $script:proc = $f.Proc
            if (-not $f.Up) { Add-Check "$n, transparency off (fresh start)" 'Window with list rows' 'no' '' 'fail' 'The application did not come up'; continue }
            Measure-Mica "$n, transparency off (fresh start)" $script:proc 'off' $light
            Set-Transparency 1
            Start-Sleep -Seconds 4
            Measure-Mica "$n, transparency back on" $script:proc 'normal' $light '' $n
        } catch { Add-Check "$n, transparency off" 'Mica measurement' 'error' '' 'fail' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
        Write-Host '::endgroup::'
    }
}

# ---------------------------------------------------------------- report
function Write-Report {
    Resolve-ScaleStatus
    $failed = @($script:Checks | Where-Object Status -eq 'fail')
    $notTestable = @($summary | Where-Object { -not $_.Applied })
    @{ Leg = $Leg; Os = [string][Environment]::OSVersion.Version; Screen = "$($resolution.Width)x$($resolution.Height)"; States = $summary; ScaleLegs = $script:ScaleLegs; ModeTable = $script:ModeTable; Checks = $script:Checks } |
        ConvertTo-Json -Depth 6 | Set-Content (Join-Path $OutDir "results-$Leg.json")
    
    $md = New-Object System.Text.StringBuilder
    [void]$md.AppendLine("## Real window checks ($Leg)")
    [void]$md.AppendLine('')
    [void]$md.AppendLine("Runner OS $([Environment]::OSVersion.Version), screen $($resolution.Width)x$($resolution.Height). Demo data only.")
    [void]$md.AppendLine('')
    [void]$md.AppendLine('| State | Applied | Method | Follow time | System colors |')
    [void]$md.AppendLine('|---|---|---|---|---|')
    foreach ($s in $summary) {
        $applied = if ($s.Applied) { 'yes' } else { 'NOT TESTABLE' }
        [void]$md.AppendLine("| $($s.State) | $applied | $($s.Method) | $($s.FollowSeconds) | $($s.Palette) |")
    }
    foreach ($s in $notTestable) { [void]$md.AppendLine(''); [void]$md.AppendLine("Not testable: **$($s.State)**: $($s.Detail)") }
    if ($script:ScaleLegs.Count -gt 0) {
        [void]$md.AppendLine('')
        [void]$md.AppendLine('| Display scale | Screen mode | Applied | Method | Window DPI (expected) | Detail |')
        [void]$md.AppendLine('|---|---|---|---|---|---|')
        foreach ($l in $script:ScaleLegs) {
            $d = ($l.Detail -replace '\|', '/'); if ($d.Length -gt 400) { $d = $d.Substring(0, 400) + '...' }
            [void]$md.AppendLine("| $($l.Scale) % | $($l.Mode) | $(if ($l.Applied) { 'yes' } else { 'NO' }) | $($l.Method) | $($l.WindowDpi) ($($l.ExpectedDpi)) | $d |")
        }
    }
    [void]$md.AppendLine('')
    [void]$md.AppendLine('| State | Check | Value | Limit | Result | Detail |')
    [void]$md.AppendLine('|---|---|---|---|---|---|')
    foreach ($c in $script:Checks) {
        $detail = ($c.Detail -replace '\|', '/') ; if ($detail.Length -gt 300) { $detail = $detail.Substring(0, 300) + '...' }
        [void]$md.AppendLine("| $($c.State) | $($c.Check) | $($c.Value) | $($c.Limit) | $($c.Status) | $detail |")
    }
    [void]$md.AppendLine('')
    [void]$md.AppendLine("Failed checks: $($failed.Count). States not testable: $($notTestable.Count).")
    $md.ToString() | Set-Content (Join-Path $OutDir "results-$Leg.md")
    if ($env:GITHUB_STEP_SUMMARY) { $md.ToString() | Add-Content $env:GITHUB_STEP_SUMMARY }
}


# ---------------------------------------------------------------- display probe
function Write-DisplayProbe {
    Write-Host '::group::Display probe'
    Write-Host "DPI awareness of the script: $script:Awareness; system DPI $([Disp]::GetDpiForSystem())"
    $cur = [Disp]::Current()
    Write-Host "Current mode: $($cur[0])x$($cur[1]) at $($cur[2]) Hz"
    $modes = [Disp]::Modes()
    Write-Host ("Modes (32 bit, largest first): " + (($modes | ForEach-Object { '{0}x{1}@{2}' -f $_[0], $_[1], $_[2] }) -join ' '))
    $sc = [Disp]::Scale()
    Write-Host "Scale info: error $($sc[0]) minimum $($sc[1]) current $($sc[2]) maximum $($sc[3]) recommended $($sc[4])"
    foreach ($k in 'HKCU:\Control Panel\Desktop', 'HKCU:\Control Panel\Desktop\WindowMetrics') {
        try { $v = Get-ItemProperty $k -ErrorAction Stop; Write-Host "$k : LogPixels=$($v.LogPixels) Win8DpiScaling=$($v.Win8DpiScaling) AppliedDPI=$($v.AppliedDPI) DpiScalingVer=$($v.DpiScalingVer)" } catch { Write-Host "$k : $($_.Exception.Message)" }
    }
    try { Get-ChildItem 'HKCU:\Control Panel\Desktop\PerMonitorSettings' -ErrorAction Stop | ForEach-Object { Write-Host "PerMonitorSettings $($_.PSChildName): $((Get-ItemProperty $_.PSPath | Select-Object DpiValue | Out-String).Trim())" } } catch { Write-Host "PerMonitorSettings: none" }
    Write-Host '::endgroup::'
}

# ---------------------------------------------------------------- run
$resolution = [System.Windows.Forms.SystemInformation]::VirtualScreen
Write-Host "Runner: OS $([Environment]::OSVersion.Version) arch $([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture) screen $($resolution.Width)x$($resolution.Height) leg $Leg"
Write-Host "Initial palette: $(Format-Palette (Get-Palette)) hc flags $([Win]::GetHcFlags())"

Write-DisplayProbe

$proc = $null; $startedId = $null; $ready = $false; $appUp = $false
$summary = New-Object System.Collections.ArrayList
$cover = ''
$initialLight = $true

# Restore the default (best effort; the runner is thrown away anyway) and stop the application that this script started
function Restore-Runner {
    try { [void][Win]::SetHc($false, $null); Set-ThemeMode 1 } catch { Write-Host "Restore failed: $($_.Exception.Message)" }
    try { if ($script:MicaTransparencyTouched) { Set-Transparency 1 } } catch { Write-Host "Restore of the transparency effects failed: $($_.Exception.Message)" }
    try { Restore-Wallpaper } catch { }
    try { if ($startedId) { Stop-Process -Id $startedId -Force -ErrorAction SilentlyContinue } } catch { }
    Restore-Display
}

try {
try {
$exe = Join-Path $AppDir 'BCU.Avalonia.exe'
if (-not (Test-Path $exe)) { throw "Not found: $exe" }
$proc = Start-Process -FilePath $exe -ArgumentList '--demo' -PassThru -WorkingDirectory $AppDir
$startedId = $proc.Id

$ready = Wait-Until { (-not $proc.HasExited) -and ($w = Get-AppWindow $proc.Id) -and (Get-Tree $w | Where-Object { $_.Type -eq 'ListItem' }) } 90 1500
$appUp = $ready
if (-not $ready) {
    Add-Check 'Start' 'Window with list rows' 'no' '' 'fail' "exited=$($proc.HasExited)"
}

try { $v = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction Stop).AppsUseLightTheme; if ($v -eq 0) { $initialLight = $false } } catch { }
Write-Host "Runner was light before the first state: $initialLight"
if ($ready) {
    Start-Sleep -Seconds 3
    try { Write-MicaFacts $proc } catch { Add-Check 'Mica' 'Runner image' 'error' '' 'fail' $_.Exception.Message }
    $cover = Resolve-Cover $proc
    Write-Host "Cover after the attempts: '$cover'"
    if ($cover -ne '') {
        Add-Check 'Start' 'Application is the window on top' 'no' '' 'skip' "NOT TESTABLE on this runner: the application is covered by $cover"
        [void][Win]::SetCursorPos(2, 2)
        $shot = Get-WindowShot $proc
        if ($shot) { $shot.Img.Save((Join-Path $OutDir 'covered-screen.png')) }
        $ready = $false
    }
}
if ($ready) {
    # Select the second row once (the selection stays across the states)
    try {
        $tree0 = Get-Tree (Get-AppWindow $proc.Id)
        $rows0 = @($tree0 | Where-Object { $_.Type -eq 'ListItem' -and (Test-Visible $_) })
        if ($rows0.Count -ge 2) { $rows0[1].El.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() }
        Write-Host "List rows: $($rows0.Count); selected the second row"
    } catch { Write-Host "Select failed: $($_.Exception.Message)" }

    $states = @(
        @{ Name = 'Light'; Kind = 'theme'; Light = $true },
        @{ Name = 'Dark'; Kind = 'theme'; Light = $false },
        @{ Name = 'High Contrast Black'; Kind = 'hc'; Scheme = 'High Contrast Black'; File = 'hcblack.theme'; Window = 0x000000; Text = 0xFFFFFF },
        @{ Name = 'High Contrast White'; Kind = 'hc'; Scheme = 'High Contrast White'; File = 'hcwhite.theme'; Window = 0xFFFFFF; Text = 0x000000 },
        @{ Name = 'High Contrast 1'; Kind = 'hc'; Scheme = 'High Contrast #1'; File = 'hc1.theme'; Window = $null; Text = $null },
        @{ Name = 'High Contrast 2'; Kind = 'hc'; Scheme = 'High Contrast #2'; File = 'hc2.theme'; Window = $null; Text = $null },
        @{ Name = 'Light after contrast theme'; Kind = 'theme'; Light = $true; Restore = $true }
    )

    foreach ($st in $states) {
        $name = $st.Name
        Write-Host "::group::$name"
        $record = [ordered]@{ State = $name; Applied = $false; Method = ''; Detail = ''; Palette = ''; FollowSeconds = $null }
        try {
            if ($st.Kind -eq 'theme') {
                if ($st.ContainsKey('Restore')) {
                    [void][Win]::SetHc($false, $null)
                    $aero = Join-Path $env:SystemRoot 'Resources\Themes\aero.theme'
                    if (-not (Wait-Until { ([Win]::GetHcFlags() -band 1) -eq 0 } 5)) { if (Test-Path $aero) { Start-Process $aero; Start-Sleep 6; Close-SettingsWindow } }
                }
                Set-ThemeMode ([int]$st.Light)
                $record.Applied = $true; $record.Method = 'registry AppsUseLightTheme/SystemUsesLightTheme + WM_SETTINGCHANGE ImmersiveColorSet'
                if ($st.ContainsKey('Restore') -and (([Win]::GetHcFlags() -band 1) -ne 0)) { $record.Applied = $false; $record.Detail = 'the contrast theme could not be turned off' }
            } else {
                $res = Set-HighContrast $st
                $record.Applied = $res.Applied; $record.Method = $res.Method; $record.Detail = $res.Log
            }
        } catch { $record.Detail = "error: $($_.Exception.Message)" }
        $pal = Get-Palette
        $record.Palette = Format-Palette $pal
        $script:Palettes[$name] = $pal

        if (-not $record.Applied) {
            Add-Check $name 'State applied' 'no' '' 'skip' "NOT TESTABLE on this runner: $($record.Detail)"
        } else {
            # The window must follow the state while it runs (no restart): wait for the background
            $t0 = Get-Date
            $followed = Wait-Until {
                $s = Get-WindowShot $proc
                if ($null -eq $s) { return $false }
                $m = $s.Img.Region(0, 0, $s.Img.W, $s.Img.H).Mode; $s.Img.Bmp.Dispose()
                if ($st.Kind -eq 'hc') { return $m -eq (Get-Palette).Window }
                $l = [Img]::Lum($m)
                if ($st.Light) { return $l -gt 0.6 } else { return $l -lt 0.1 }
            } 25 1000
            $record.FollowSeconds = [Math]::Round(((Get-Date) - $t0).TotalSeconds, 1)
            $liveOk = $followed -and -not $proc.HasExited -and $proc.Id -eq $startedId
            $liveStatus = if (-not $liveOk) { 'fail' } elseif ($name -eq 'Light' -and $initialLight) { 'info' } else { 'pass' }
            $liveNote = if ($liveStatus -eq 'info') { 'the runner was already light, so this state does not prove a live change; the change is proven by the Dark state' } else { '' }
            Add-Check $name 'Window follows the state live' "$($record.FollowSeconds) s" 'within 25 s, same process' $liveStatus "process $($proc.Id), exited=$($proc.HasExited) $liveNote"
            Start-Sleep -Seconds 2
            try { Measure-State $name $proc $st } catch { Add-Check $name 'Measurement' 'error' '' 'fail' $_.Exception.Message }
            # The Mica material, or the solid color, in this state
            try {
                $mKind = if ($st.Kind -eq 'hc') { 'hc' } else { 'normal' }
                $mLight = ($st.ContainsKey('Light') -and [bool]$st.Light)
                $mKey = if ($st.Kind -eq 'theme' -and -not $st.ContainsKey('Restore')) { $name } else { '' }
                $mBase = if ($st.ContainsKey('Restore')) { 'Light' } else { '' }
                Measure-Mica $name $proc $mKind $mLight $mKey $mBase ($name -eq 'Light')
                if ($name -eq 'Light') { Measure-MicaWindowsBehind $proc $true }
            } catch { Add-Check $name 'Mica measurement' 'error' '' 'fail' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
        }
        [void]$summary.Add([pscustomobject]$record)
        Write-Host '::endgroup::'
    }

    # Transparency effects off, in light and in dark (the application is started fresh in this part; $script:proc is the new process)
    try { Invoke-MicaTransparencyOff } catch { Add-Check 'Mica' 'Transparency effects off' 'error' '' 'fail' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
    try { Set-Transparency 1; Set-ThemeMode 1 } catch { }
}

# The proof that the check of cut texts finds a cut: real text, drawn whole and drawn cut in three ways
$selfErr = [Img]::SelfTest()
Add-Check 'Self-test' 'Check of cut texts finds a deliberately cut text' $(if ($selfErr -eq '') { 'found' } else { 'missed' }) 'whole text not flagged; cut by a parent, cut at its own rectangle and run past its box flagged' $(if ($selfErr -eq '') { 'pass' } else { 'fail' }) $selfErr
if ($appUp) { Invoke-ScaleLegs }

} catch {
    Add-Check 'Run' 'Script error' 'error' 'none' 'fail' "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)"
} finally {
    Restore-Runner
}
} finally {
    Write-Report
}

# Exit code. A state that cannot be applied, or a covered application, never passes by default: only the ARM64 leg may
# report "not testable", and only when a covering window is named.
    $failed = @($script:Checks | Where-Object Status -eq 'fail')
$notTestable = @($summary | Where-Object { -not $_.Applied })
if ($failed.Count -gt 0) { Write-Host "FAILED: $($failed.Count) checks"; exit 1 }
$coveredArm = ($Leg -eq 'arm64' -and $cover -ne '')
if (-not $coveredArm -and ($notTestable.Count -gt 0 -or $cover -ne '')) { Write-Host "FAILED: not testable states ($($notTestable.Count)) or a covered window ('$cover') on the $Leg leg"; exit 1 }
if (-not $ready -and -not $coveredArm) { exit 1 }
if ($coveredArm) { Write-Host "ARM64: not testable, the application is covered by $cover"; exit 0 }
Write-Host 'All states passed.'
exit 0
