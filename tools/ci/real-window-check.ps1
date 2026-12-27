# Real window checks of the Avalonia application on a hosted GitHub Windows runner.
#
# The script starts the published application with --demo in the desktop session of the runner. It puts Windows into
# each state (light, dark, four contrast themes), waits until the open window follows the state, takes a real capture
# of the screen (CopyFromScreen), measures the pixels against the system colors and against the contrast rules,
# reads the UI Automation tree, and saves a PNG of each state.
#
# It changes the settings of Windows (theme, contrast theme, display mode), so it runs only on a hosted GitHub runner.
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

function Measure-State([string]$Name, $Proc, $Expect) {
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
    if (-not $script:Signature) { $script:Signature = $signature; $script:SignatureState = $Name }
    else {
        $same = $signature -eq $script:Signature
        $detail = if ($same) { '' } else { 'differs from ' + $script:SignatureState + ': ' + ((Compare-Object ($script:Signature -split "`n") ($signature -split "`n") | ForEach-Object { $_.SideIndicator + $_.InputObject }) -join ' | ') }
        Add-Check $Name 'UI Automation tree equals the tree of the first state' "$($controls.Count) controls" 'same names and types' $(if ($same) { 'pass' } else { 'fail' }) $detail
    }
    $img.Bmp.Dispose()
}

# ---------------------------------------------------------------- report
function Write-Report {
    $failed = @($script:Checks | Where-Object Status -eq 'fail')
    $notTestable = @($summary | Where-Object { -not $_.Applied })
    @{ Leg = $Leg; Os = [string][Environment]::OSVersion.Version; Screen = "$($resolution.Width)x$($resolution.Height)"; States = $summary; Checks = $script:Checks } |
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
    # Which scale does each mode allow?
    foreach ($m in @($modes | Select-Object -First 12)) {
        $r = [Disp]::SetMode($m[0], $m[1]); Start-Sleep -Seconds 2
        $now = [Disp]::Current(); $s2 = [Disp]::Scale()
        Write-Host ("Mode {0}x{1}: ChangeDisplaySettings {2}; now {3}x{4}; scale error {5} min {6} cur {7} max {8} recommended {9}" -f $m[0], $m[1], $r, $now[0], $now[1], $s2[0], $s2[1], $s2[2], $s2[3], $s2[4])
    }
    Write-Host '::endgroup::'
}

# ---------------------------------------------------------------- run
$resolution = [System.Windows.Forms.SystemInformation]::VirtualScreen
Write-Host "Runner: OS $([Environment]::OSVersion.Version) arch $([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture) screen $($resolution.Width)x$($resolution.Height) leg $Leg"
Write-Host "Initial palette: $(Format-Palette (Get-Palette)) hc flags $([Win]::GetHcFlags())"

Write-DisplayProbe

$proc = $null; $startedId = $null; $ready = $false
$summary = New-Object System.Collections.ArrayList
$cover = ''
$initialLight = $true

# Restore the default (best effort; the runner is thrown away anyway) and stop the application that this script started
function Restore-Runner {
    try { [void][Win]::SetHc($false, $null); Set-ThemeMode 1 } catch { Write-Host "Restore failed: $($_.Exception.Message)" }
    try { if ($startedId) { Stop-Process -Id $startedId -Force -ErrorAction SilentlyContinue } } catch { }
}

try {
try {
$exe = Join-Path $AppDir 'BCU.Avalonia.exe'
if (-not (Test-Path $exe)) { throw "Not found: $exe" }
$proc = Start-Process -FilePath $exe -ArgumentList '--demo' -PassThru -WorkingDirectory $AppDir
$startedId = $proc.Id

$ready = Wait-Until { (-not $proc.HasExited) -and ($w = Get-AppWindow $proc.Id) -and (Get-Tree $w | Where-Object { $_.Type -eq 'ListItem' }) } 90 1500
if (-not $ready) {
    Add-Check 'Start' 'Window with list rows' 'no' '' 'fail' "exited=$($proc.HasExited)"
}

try { $v = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction Stop).AppsUseLightTheme; if ($v -eq 0) { $initialLight = $false } } catch { }
Write-Host "Runner was light before the first state: $initialLight"
if ($ready) {
    Start-Sleep -Seconds 3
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
        }
        [void]$summary.Add([pscustomobject]$record)
        Write-Host '::endgroup::'
    }
}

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
