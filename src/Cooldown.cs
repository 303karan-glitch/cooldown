// Cooldown - keeps a Windows laptop from overheating.
// A tray icon shows the temperature; click it for a bar with four stops
// (Off, Normal, Cool, Max cool) that sets the highest the CPU may run.
// When the laptop stays hot it warns you; it never moves the bar by itself.
//
// Copyright (c) 2026 Karan Solanki. Free to use and share; see LICENSE.txt.
// Build with build.ps1 (uses the C# compiler that comes with Windows).

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Cooldown")]
[assembly: AssemblyProduct("Cooldown")]
[assembly: AssemblyDescription("Keeps your laptop cool")]
[assembly: AssemblyCompany("Karan Solanki")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Karan Solanki")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace Cooldown
{
    static class Program
    {
        public const string App = "Cooldown";
        public const string Version = "1.1";
        public const string SupportUrl = "https://buymeacoffee.com/allthingssola";   // same as Spotless
        public const string ShowEventName = "Local\\CooldownShow";

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

        // pictures of the card for the README and for checking the design
        // pictures for the README, drawn at 2x so they stay sharp on high-DPI screens
        static void Preview(string dir)
        {
            Directory.CreateDirectory(dir);
            Save(new Popup(new TrayApp(2, 72.4, 80, 88)) { PictureScale = 2f }.Snapshot(false), Path.Combine(dir, "card.png"));
            Save(new Popup(new TrayApp(1, 91.2, 99, 88)) { PictureScale = 2f }.Snapshot(true), Path.Combine(dir, "card-warning.png"));
            using (Bitmap b = Art.AppIcon(512)) b.Save(Path.Combine(dir, "icon.png"), ImageFormat.Png);
        }
        static void Save(Bitmap b, string path) { using (b) b.Save(path, ImageFormat.Png); }

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            if (args.Length == 2 && args[0] == "--make-icon") { Art.SaveIco(args[1]); return; }
            if (args.Length == 2 && args[0] == "--preview") { Fonts.LoadFonts(); Preview(args[1]); return; }

            bool created;
            using (Mutex m = new Mutex(true, "Local\\CooldownTrayApp", out created))
            {
                if (!created)
                {
                    // already running: ask it to open its card (this is how the Spotless dock,
                    // the Start menu and double-clicking the .exe reach it when the tray is hidden)
                    try { AllowSetForegroundWindow(-1); } catch { }
                    try { using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName)) ev.Set(); } catch { }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Fonts.LoadFonts();
                Application.Run(new TrayApp());
            }
        }
    }

    // ---------- type: Fira Sans, built into the .exe ----------
    static class Fonts
    {
        static PrivateFontCollection pfc = new PrivateFontCollection();
        [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr pb, uint cb, IntPtr pdv, ref uint count);

        public static void LoadFonts()
        {
            foreach (string name in new string[] { "FiraSans-Light.ttf", "FiraSans-Regular.ttf", "FiraSans-Medium.ttf" })
            {
                try
                {
                    using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                    {
                        if (st == null) continue;
                        byte[] data = new byte[st.Length];
                        st.Read(data, 0, data.Length);
                        IntPtr mem = Marshal.AllocCoTaskMem(data.Length);   // kept for the life of the app
                        Marshal.Copy(data, 0, mem, data.Length);
                        pfc.AddMemoryFont(mem, data.Length);
                        uint n = 0;
                        AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, ref n);   // so menus can use it too
                    }
                }
                catch { }
            }
        }

        static FontFamily Find(string family)
        {
            foreach (FontFamily f in pfc.Families) if (f.Name == family) return f;
            return null;
        }

        // weight: "Light", "Regular" or "Medium"
        public static Font Fira(float pt, string weight)
        {
            FontFamily f = weight == "Regular" ? Find("Fira Sans") : (Find("Fira Sans " + weight) ?? Find("Fira Sans"));
            if (f != null) { try { return new Font(f, pt, FontStyle.Regular); } catch { } }
            return new Font("Segoe UI", pt, weight == "Medium" ? FontStyle.Bold : FontStyle.Regular);
        }
    }

    // ---------- colours and shapes shared with Spotless ----------
    static class Look
    {
        public static readonly Color Card   = Color.FromArgb(236, 26, 26, 30);
        public static readonly Color Edge   = Color.FromArgb(22, 255, 255, 255);
        public static readonly Color Text   = Color.FromArgb(235, 255, 255, 255);
        public static readonly Color Muted  = Color.FromArgb(140, 255, 255, 255);
        public static readonly Color Faint  = Color.FromArgb(38, 255, 255, 255);
        public static readonly Color Hot    = Color.FromArgb(255, 229, 72, 77);
        public static readonly Color MenuBg = Color.FromArgb(31, 31, 35);
        public static readonly Color MenuEdge = Color.FromArgb(58, 58, 64);
        public static readonly Color MenuSel  = Color.FromArgb(52, 52, 59);
        public static readonly Color MenuText = Color.FromArgb(238, 238, 238);

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Spotless-style small wide capitals
        public static void Caps(Graphics g, string text, Font f, Color c, float x, float y, float spacing, bool alignRight)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = StringFormat.GenericTypographic)
            {
                float[] w = new float[text.Length];
                float total = 0;
                for (int i = 0; i < text.Length; i++)
                {
                    w[i] = text[i] == ' ' ? g.MeasureString("n", f, 1000, sf).Width * 0.7f   // typographic measure gives a space no width
                                          : g.MeasureString(text[i].ToString(), f, 1000, sf).Width;
                    total += w[i] + (i < text.Length - 1 ? spacing : 0);
                }
                float cx = alignRight ? x - total : x;
                for (int i = 0; i < text.Length; i++) { g.DrawString(text[i].ToString(), f, b, cx, y, sf); cx += w[i] + spacing; }
            }
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        public static void RoundWindow(IntPtr hwnd)
        {
            try { int round = 2; DwmSetWindowAttribute(hwnd, 33, ref round, 4); } catch { }
        }
    }

    // ---------- the app icon: black rounded square with a white slider ----------
    static class Art
    {
        public static Bitmap AppIcon(int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float u = size / 256f;
                RectangleF sq = new RectangleF(8 * u, 8 * u, 240 * u, 240 * u);
                using (GraphicsPath p = Look.Round(sq, 56 * u))
                {
                    g.FillPath(Brushes.Black, p);
                    using (Pen edge = new Pen(Color.FromArgb(70, 70, 70), Math.Max(1f, 3 * u))) g.DrawPath(edge, p);
                }
                // a horizon line edge to edge (as in the Spotless icon) that is also a slider:
                // bright up to the knob, dim after it
                PointF p0 = new PointF(0, 162 * u), q = new PointF(128 * u, 112 * u), p2 = new PointF(256 * u, 162 * u);
                PointF c1 = new PointF(p0.X + (q.X - p0.X) * 2 / 3, p0.Y + (q.Y - p0.Y) * 2 / 3);
                PointF c2 = new PointF(p2.X + (q.X - p2.X) * 2 / 3, p2.Y + (q.Y - p2.Y) * 2 / 3);
                float t = 0.64f, mt = 1 - t;
                float kx = mt * mt * p0.X + 2 * mt * t * q.X + t * t * p2.X;
                float ky = mt * mt * p0.Y + 2 * mt * t * q.Y + t * t * p2.Y;
                using (GraphicsPath clip = Look.Round(sq, 56 * u))
                {
                    g.SetClip(clip);
                    using (Pen dim = new Pen(Color.FromArgb(105, 255, 255, 255), 12 * u)) g.DrawBezier(dim, p0, c1, c2, p2);
                    g.SetClip(new RectangleF(0, 0, kx, size), CombineMode.Intersect);
                    using (Pen on = new Pen(Color.White, 12 * u)) g.DrawBezier(on, p0, c1, c2, p2);
                    g.ResetClip();
                }
                g.FillEllipse(Brushes.White, kx - 30 * u, ky - 30 * u, 60 * u, 60 * u);
                g.FillEllipse(Brushes.Black, kx - 11 * u, ky - 11 * u, 22 * u, 22 * u);
            }
            return bmp;
        }

        // write a multi-size .ico (PNG entries) for the .exe
        public static void SaveIco(string path)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 256 };
            byte[][] pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
                using (Bitmap b = AppIcon(sizes[i])) using (MemoryStream ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); pngs[i] = ms.ToArray(); }
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (byte[] p in pngs) w.Write(p);
            }
        }
    }

    // ---------- Windows "Maximum processor state" ----------
    static class Power
    {
        static Guid SUB  = new Guid("54533251-82be-4824-96c1-47b60b740d00");
        static Guid MAXS = new Guid("bc5038f7-23e0-4960-96da-33abaf5935ec");

        [DllImport("powrprof.dll")] static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
        [DllImport("powrprof.dll")] static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
        [DllImport("powrprof.dll")] static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
        [DllImport("powrprof.dll")] static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
        [DllImport("powrprof.dll")] static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
        [DllImport("powrprof.dll")] static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
        [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr h);

        static Guid Active()
        {
            IntPtr p;
            PowerGetActiveScheme(IntPtr.Zero, out p);
            Guid g = (Guid)Marshal.PtrToStructure(p, typeof(Guid));
            LocalFree(p);
            return g;
        }

        // the limit in force now (plugged in or on battery), or -1
        public static int GetCap()
        {
            try
            {
                Guid s = Active(); uint v;
                bool onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline;
                uint r = onBattery ? PowerReadDCValueIndex(IntPtr.Zero, ref s, ref SUB, ref MAXS, out v)
                                   : PowerReadACValueIndex(IntPtr.Zero, ref s, ref SUB, ref MAXS, out v);
                if (r == 0) return (int)v;
            }
            catch { }
            return -1;
        }

        public static void SetCap(int pct)
        {
            bool ok = false;
            try
            {
                Guid s = Active();
                ok = PowerWriteACValueIndex(IntPtr.Zero, ref s, ref SUB, ref MAXS, (uint)pct) == 0
                   & PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref SUB, ref MAXS, (uint)pct) == 0;
                PowerSetActiveScheme(IntPtr.Zero, ref s);
            }
            catch { }
            if (!ok)
            {
                Run("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX " + pct);
                Run("powercfg", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX " + pct);
                Run("powercfg", "/setactive SCHEME_CURRENT");
            }
        }

        static void Run(string exe, string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.CreateNoWindow = true; psi.UseShellExecute = false;
                using (Process p = Process.Start(psi)) p.WaitForExit(5000);
            }
            catch { }
        }
    }

    // ---------- temperature and CPU load ----------
    class Sensors
    {
        PerformanceCounter[] zones = new PerformanceCounter[0];
        PerformanceCounter cpu;

        public Sensors()
        {
            try
            {
                string[] inst = new PerformanceCounterCategory("Thermal Zone Information").GetInstanceNames();
                zones = new PerformanceCounter[inst.Length];
                for (int i = 0; i < inst.Length; i++)
                    zones[i] = new PerformanceCounter("Thermal Zone Information", "Temperature", inst[i], true);
            }
            catch { zones = new PerformanceCounter[0]; }
            try { cpu = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total", true); cpu.NextValue(); }
            catch
            {
                try { cpu = new PerformanceCounter("Processor", "% Processor Time", "_Total", true); cpu.NextValue(); }
                catch { cpu = null; }
            }
        }

        // hottest thermal zone in degrees C, or NaN
        public double TempC()
        {
            double max = double.NaN;
            foreach (PerformanceCounter z in zones)
            {
                try
                {
                    double c = z.NextValue() - 273.15;
                    if (c > -50 && c < 150 && (double.IsNaN(max) || c > max)) max = c;
                }
                catch { }
            }
            return max;
        }

        public double Load()
        {
            if (cpu == null) return double.NaN;
            try { return Math.Max(0, Math.Min(100, cpu.NextValue())); } catch { return double.NaN; }
        }
    }

    class Stop
    {
        public string Name; public int Cap; public string Desc;
        public Stop(string n, int c, string d) { Name = n; Cap = c; Desc = d; }
    }

    // ---------- the app: tray icon, timer, warning ----------
    class TrayApp : ApplicationContext
    {
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public static readonly Stop[] Stops = {
            new Stop("Off",      100, "Full speed with turbo boost. Runs hottest."),
            new Stop("Normal",    99, "Turbo off. Nearly full speed, much cooler."),
            new Stop("Cool",      80, "CPU held at 80%. Cooler and quieter."),
            new Stop("Max cool",  60, "CPU held at 60%. Coolest, slowest.")
        };

        public static readonly string Dir = Path.GetDirectoryName(Application.ExecutablePath);
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public int StopIndex = 1;
        public int WarnC = 88;
        public double Temp = double.NaN, Load = double.NaN;
        public int Cap = 100;
        bool autostart = true, autostartKnown;

        NotifyIcon tray;
        ContextMenuStrip menu;
        EventWaitHandle showEvent;
        Popup popup;
        Sensors sensors;
        System.Windows.Forms.Timer timer;
        IntPtr iconHandle = IntPtr.Zero;
        int hotTicks, tick;
        DateTime lastWarn = DateTime.MinValue;
        double lastWarnTemp;

        const int SampleMs = 3000;        // read the sensors every 3 s
        const int HotTicksToWarn = 10;    // warn after 30 s at or above the warning level
        const int RewarnMinutes = 10;     // then at most every 10 min (sooner if 4 degrees hotter)

        // preview only: a state to draw, no tray icon, no changes to Windows
        public TrayApp(int stop, double temp, int cap, int warn) { StopIndex = stop; Temp = temp; Cap = cap; WarnC = warn; }

        public TrayApp()
        {
            LoadSettings();
            if (!autostartKnown) SetAutostart(true);   // first run: start with Windows
            sensors = new Sensors();
            popup = new Popup(this);

            tray = new NotifyIcon();
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) popup.Toggle(); };
            menu = BuildMenu();
            tray.ContextMenuStrip = menu;

            // opening Cooldown again opens the card
            showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName);
            Thread listen = new Thread(delegate()
            {
                while (true)
                {
                    showEvent.WaitOne();
                    try { popup.BeginInvoke(new MethodInvoker(popup.ShowFromLaunch)); } catch { }
                }
            });
            listen.IsBackground = true;
            listen.Start();

            ApplyStop(StopIndex, "start");
            tray.Visible = true;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = SampleMs;
            timer.Tick += delegate { Sample(); };
            timer.Start();
            Sample();
        }

        ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new MenuLook();
            menu.Font = Fonts.Fira(9.5f, "Regular");
            menu.ShowImageMargin = false;
            menu.Padding = new Padding(6);

            ToolStripMenuItem warn = new ToolStripMenuItem("Warn me at");
            warn.DropDown.BackColor = Look.MenuBg;
            ((ToolStripDropDownMenu)warn.DropDown).ShowImageMargin = false;
            ((ToolStripDropDownMenu)warn.DropDown).ShowCheckMargin = true;
            warn.DropDown.Padding = new Padding(6);
            warn.DropDown.Opened += delegate { Look.RoundWindow(warn.DropDown.Handle); };
            foreach (int t in new int[] { 80, 85, 88, 90, 92 })
            {
                ToolStripMenuItem it = new ToolStripMenuItem(t + " \u00B0C");
                it.Tag = t;
                it.Padding = new Padding(4, 3, 14, 3);
                it.Click += delegate(object s, EventArgs e) { WarnC = (int)((ToolStripMenuItem)s).Tag; hotTicks = 0; SaveSettings(); UpdateIcon(); popup.Redraw(); };
                warn.DropDownItems.Add(it);
            }
            ToolStripMenuItem start = new ToolStripMenuItem("Start with Windows");
            start.Click += delegate { SetAutostart(!autostart); };
            ToolStripMenuItem folder = new ToolStripMenuItem("Open log folder");
            folder.Click += delegate { try { Process.Start("explorer.exe", "\"" + Dir + "\""); } catch { } };
            ToolStripMenuItem coffee = new ToolStripMenuItem("Buy me a coffee");
            coffee.Click += delegate { try { Process.Start(Program.SupportUrl); } catch { } };
            ToolStripMenuItem exit = new ToolStripMenuItem("Exit (CPU back to full speed)");
            exit.Click += delegate { ExitApp(); };

            menu.Items.Add(warn);
            menu.Items.Add(start);
            menu.Items.Add(folder);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(coffee);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exit);
            menu.Opened += delegate { MenuOpen = true; };
            menu.Closed += delegate { MenuOpen = false; };
            foreach (ToolStripItem i in menu.Items) if (i is ToolStripMenuItem) i.Padding = new Padding(4, 3, 14, 3);

            menu.Opening += delegate
            {
                foreach (ToolStripMenuItem it in warn.DropDownItems) it.Checked = (int)it.Tag == WarnC;
                start.Text = (autostart ? "\u2713  " : "     ") + "Start with Windows";
            };
            menu.Opened += delegate { Look.RoundWindow(menu.Handle); };
            return menu;
        }

        public string StopName { get { return Stops[StopIndex].Name; } }
        public bool AtMaxCool { get { return StopIndex == Stops.Length - 1; } }

        // where you last dragged the card (window top-left, screen pixels)
        public int PosX = int.MinValue, PosY = int.MinValue;
        public bool HasPos { get { return PosX != int.MinValue; } }
        public void SavePos(int x, int y) { PosX = x; PosY = y; SaveSettings(); }

        // the same menu as the tray icon, from the card (the tray is hidden under the Spotless dock)
        public bool MenuOpen;
        public void ShowMenu(Point screen) { if (menu != null) menu.Show(screen); }

        public void ApplyStop(int i, string why)
        {
            StopIndex = Math.Max(0, Math.Min(Stops.Length - 1, i));
            Power.SetCap(Stops[StopIndex].Cap);
            int c = Power.GetCap(); Cap = c < 0 ? Stops[StopIndex].Cap : c;
            hotTicks = 0;
            SaveSettings();
            UpdateIcon();
            popup.Redraw();
            Log(why);
        }

        void Sample()
        {
            Temp = sensors.TempC();
            Load = sensors.Load();
            int c = Power.GetCap();
            int want = Stops[StopIndex].Cap;
            if (c >= 0 && c != want) { Power.SetCap(want); c = Power.GetCap(); }   // something reset it: keep your level
            if (c >= 0) Cap = c;

            if (!double.IsNaN(Temp) && Temp >= WarnC) hotTicks++; else hotTicks = 0;
            if (hotTicks >= HotTicksToWarn)
            {
                bool due = (DateTime.Now - lastWarn).TotalMinutes >= RewarnMinutes || Temp >= lastWarnTemp + 4;
                if (due)
                {
                    lastWarn = DateTime.Now; lastWarnTemp = Temp;
                    popup.ShowWarning();
                    try { SystemSounds.Exclamation.Play(); } catch { }
                    Log("warning");
                }
            }
            if (popup.Warning && !double.IsNaN(Temp) && Temp < WarnC - 3) popup.ClearWarning();

            UpdateIcon();
            popup.Redraw();
            tick++;
            if (tick % (60000 / SampleMs) == 0) Log("");
        }

        // tray: black square with the temperature; white when close to the warning level; red at it
        void UpdateIcon()
        {
            int size = SystemInformation.SmallIconSize.Width;
            bool hot = !double.IsNaN(Temp) && Temp >= WarnC;
            bool near = !double.IsNaN(Temp) && Temp >= WarnC - 8 && !hot;
            Color bg = hot ? Look.Hot : near ? Color.White : Color.Black;
            Color fg = near ? Color.Black : Color.White;
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (GraphicsPath p = Look.Round(new RectangleF(0.5f, 0.5f, size - 1, size - 1), size * 0.24f))
                {
                    using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                    using (Pen edge = new Pen(Color.FromArgb(90, 128, 128, 128))) g.DrawPath(edge, p);
                }
                string s = double.IsNaN(Temp) ? "--" : Math.Min(99, (int)Math.Round(Temp)).ToString();
                using (Font f = Fonts.Fira(size * 0.56f * 72f / 96f, "Medium"))
                using (Font fp = new Font(f.FontFamily, size * 0.56f, f.Style, GraphicsUnit.Pixel))
                using (SolidBrush b = new SolidBrush(fg))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(s, fp, b, new RectangleF(-size * 0.2f, size * 0.03f, size * 1.4f, size), sf);
                }
                IntPtr h = bmp.GetHicon();
                tray.Icon = Icon.FromHandle(h);
                if (iconHandle != IntPtr.Zero) DestroyIcon(iconHandle);
                iconHandle = h;
            }
            string tip = string.Format("{0}: {1}\n{2} \u00B0C, CPU limit {3}%", Program.App, StopName,
                double.IsNaN(Temp) ? "--" : Math.Round(Temp).ToString(), Cap);
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        }

        void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue(Program.App, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(Program.App, false);
                }
                autostart = on;
            }
            catch { }
            autostartKnown = true;
            SaveSettings();
        }

        void LoadSettings()
        {
            try
            {
                foreach (string line in File.ReadAllLines(Path.Combine(Dir, "settings.txt")))
                {
                    string[] kv = line.Split('=');
                    if (kv.Length != 2) continue;
                    int v;
                    if (!int.TryParse(kv[1].Trim(), out v)) continue;
                    string k = kv[0].Trim();
                    if (k == "stop") StopIndex = Math.Max(0, Math.Min(Stops.Length - 1, v));
                    if (k == "warn") WarnC = Math.Max(60, Math.Min(99, v));
                    if (k == "autostart") { autostart = v != 0; autostartKnown = true; }
                    if (k == "x") PosX = v;
                    if (k == "y") PosY = v;
                }
            }
            catch { }
            if (PosX == int.MinValue || PosY == int.MinValue) { PosX = PosY = int.MinValue; }
        }

        void SaveSettings()
        {
            try
            {
                File.WriteAllText(Path.Combine(Dir, "settings.txt"),
                    "stop=" + StopIndex + "\r\nwarn=" + WarnC + "\r\nautostart=" + (autostart ? 1 : 0) + "\r\n" +
                    (HasPos ? "x=" + PosX + "\r\ny=" + PosY + "\r\n" : ""));
            }
            catch { }
        }

        void Log(string action)
        {
            try
            {
                string f = Path.Combine(Dir, "thermal-log.csv");
                if (!File.Exists(f)) File.WriteAllText(f, "time,tempC,cpuLoadPct,capPct,mode,action\r\n");
                System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
                File.AppendAllText(f, string.Format("{0},{1},{2},{3},{4},{5}\r\n",
                    DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", inv),
                    double.IsNaN(Temp) ? "" : Math.Round(Temp, 1).ToString(inv),
                    double.IsNaN(Load) ? "" : Math.Round(Load).ToString(inv),
                    Cap, StopName.ToLower(), action));
            }
            catch { }
        }

        void ExitApp()
        {
            timer.Stop();
            Power.SetCap(100);
            Cap = 100;
            Log("exit");
            tray.Visible = false;
            tray.Dispose();
            popup.Close();
            if (iconHandle != IntPtr.Zero) DestroyIcon(iconHandle);
            ExitThread();
        }
    }

    // ---------- Spotless-style dark menu ----------
    class MenuLook : ToolStripProfessionalRenderer
    {
        public MenuLook() : base(new MenuColours()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Look.MenuBg)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Look.MenuEdge)) e.Graphics.DrawRectangle(p, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Look.MenuBg)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Look.Round(new RectangleF(2, 1, e.Item.Width - 4, e.Item.Height - 2), 6))
            using (SolidBrush b = new SolidBrush(Look.MenuSel))
                e.Graphics.FillPath(b, p);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Look.MenuText;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen p = new Pen(Look.MenuEdge)) e.Graphics.DrawLine(p, 8, y, e.Item.Width - 8, y);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Look.MenuText;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Look.MenuText, 1.6f))
                e.Graphics.DrawLines(p, new PointF[] {
                    new PointF(r.Left + r.Width * 0.22f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.72f),
                    new PointF(r.Left + r.Width * 0.80f, r.Top + r.Height * 0.30f) });
        }
    }

    class MenuColours : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Look.MenuEdge; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color ToolStripDropDownBackground { get { return Look.MenuBg; } }
        public override Color ImageMarginGradientBegin { get { return Look.MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return Look.MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return Look.MenuBg; } }
        public override Color CheckBackground { get { return Color.Transparent; } }
        public override Color CheckSelectedBackground { get { return Color.Transparent; } }
        public override Color CheckPressedBackground { get { return Color.Transparent; } }
    }

    // ---------- the pop-up card with the bar (per-pixel alpha, like Spotless) ----------
    class Popup : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alpha, format; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT srcPos, int key, ref BLEND blend, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

        TrayApp app;
        float s = 1f;
        public bool Warning;
        bool dragging;               // moving the slider
        float dragX;
        bool moving;                 // moving the card
        Point moveStart, winStart;
        DateTime hiddenAt = DateTime.MinValue;
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);

        // sizes in 96-dpi pixels
        const int M = 18;            // room for the shadow (Spotless card margin)
        const int CW = 328;          // card width
        const int BaseH = 222;       // card height without the warning
        const int BannerH = 54;      // extra height with the warning

        Font fCaps, fBig, fBody, fLabel, fLabelSel, fGlyph;

        public Popup(TrayApp a)
        {
            app = a;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Text = Program.App;
            using (Graphics g = CreateGraphics()) s = g.DpiX / 96f;
            fCaps = Fonts.Fira(7.5f, "Medium");
            fBig = Fonts.Fira(28f, "Light");
            fBody = Fonts.Fira(9.5f, "Regular");
            fLabel = Fonts.Fira(9.5f, "Regular");
            fLabelSel = Fonts.Fira(9.5f, "Medium");
            fGlyph = new Font("Segoe Fluent Icons", 9f);
            if (fGlyph.Name != "Segoe Fluent Icons") { fGlyph.Dispose(); fGlyph = new Font("Segoe MDL2 Assets", 9f); }
        }

        protected override bool ShowWithoutActivation { get { return true; } }   // a warning must not take your typing

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000 /* layered */ | 0x80 /* tool window: not in Alt+Tab */;
                return cp;
            }
        }

        int CardH { get { return BaseH + (Warning ? BannerH : 0); } }
        float Top0 { get { return (M + (Warning ? BannerH : 0)) * s; } }   // top of the main content
        float X0 { get { return (M + 38) * s; } }
        float X1 { get { return (M + CW - 38) * s; } }
        float StopX(int i) { return X0 + (X1 - X0) * i / (TrayApp.Stops.Length - 1); }
        float TrackY { get { return Top0 + 166 * s; } }
        RectangleF CloseRect { get { return new RectangleF((M + CW - 44) * s, (M + 15) * s, 28 * s, 28 * s); } }
        RectangleF MoreRect { get { return new RectangleF((M + CW - 52) * s, Top0 + 8 * s, 36 * s, 26 * s); } }

        // where you last dragged it, kept on screen; otherwise bottom right, above the taskbar or dock
        void Place()
        {
            int w = (int)((CW + 2 * M) * s), h = (int)((CardH + 2 * M) * s), m = (int)(M * s);
            if (app.HasPos)
            {
                Rectangle wa = Screen.FromPoint(new Point(app.PosX + w / 2, app.PosY + m + 10)).WorkingArea;
                int x = Math.Max(wa.Left - m, Math.Min(app.PosX, wa.Right - w + m));
                int y = Math.Max(wa.Top - m, Math.Min(app.PosY, wa.Bottom - h + m));
                Bounds = new Rectangle(x, y, w, h);
            }
            else
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Bounds = new Rectangle(wa.Right - w + (int)(6 * s), wa.Bottom - h + (int)(6 * s), w, h);
            }
        }

        // Cooldown was opened again (dock, Start menu, .exe): show the card and give it the keyboard
        public void ShowFromLaunch()
        {
            Place();
            if (!Visible) Show();
            Redraw();
            Activate();
            try { SetForegroundWindow(Handle); } catch { }
        }

        public void Toggle()
        {
            if (Visible) { Hide(); return; }
            if ((DateTime.Now - hiddenAt).TotalMilliseconds < 300) return;   // the click that just closed it
            Place();
            Show();
            Redraw();
            Activate();
        }

        public void ShowWarning()
        {
            Warning = true;
            Place();
            if (!Visible) Show();
            Redraw();
        }

        public void ClearWarning()
        {
            Warning = false;
            if (Visible && !ContainsFocus) Hide();
            else { Place(); Redraw(); }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (app.MenuOpen || moving) return;   // its own menu, or being moved: stay
            Warning = false;
            Hide();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) { hiddenAt = DateTime.Now; dragging = false; moving = false; }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) app.ApplyStop(app.StopIndex - 1, "set");
            if (e.KeyCode == Keys.Right) { app.ApplyStop(app.StopIndex + 1, "set"); DropWarning(); }
            if (e.KeyCode == Keys.Escape) Hide();
        }

        void DropWarning()
        {
            if (!Warning) return;
            Warning = false;
            Place();
            Redraw();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) return;   // menu on release
            if (Warning && CloseRect.Contains(e.Location)) { Warning = false; Hide(); return; }
            if (MoreRect.Contains(e.Location))
            {
                app.ShowMenu(PointToScreen(new Point((int)MoreRect.Left, (int)MoreRect.Bottom)));
                return;
            }
            if (e.Y > TrackY - 28 * s && e.Y < TrackY + 42 * s)
            {
                dragging = true;
                dragX = Math.Max(X0, Math.Min(X1, e.X));
                Capture = true;
                Redraw();
                return;
            }
            // anywhere else on the card: drag it around
            moving = true;
            moveStart = Cursor.Position;
            winStart = Location;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) { dragX = Math.Max(X0, Math.Min(X1, e.X)); Redraw(); }
            if (moving)
            {
                Point c = Cursor.Position;
                Location = new Point(winStart.X + c.X - moveStart.X, winStart.Y + c.Y - moveStart.Y);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { app.ShowMenu(Cursor.Position); return; }
            if (moving)
            {
                moving = false;
                Capture = false;
                app.SavePos(Left, Top);
                Place();      // pull it back if it was dropped half off the screen
                Redraw();
                return;
            }
            if (!dragging) return;
            dragging = false;
            Capture = false;
            int best = 0;
            for (int i = 1; i < TrayApp.Stops.Length; i++)
                if (Math.Abs(StopX(i) - dragX) < Math.Abs(StopX(best) - dragX)) best = i;
            bool cooler = best > app.StopIndex;
            if (best != app.StopIndex) app.ApplyStop(best, "set");
            if (cooler) DropWarning();
            Redraw();
        }

        public void Redraw()
        {
            if (!Visible || !IsHandleCreated) return;
            using (Bitmap bmp = Render())
                Present(bmp);
        }

        // for screenshots and checks: the card as an image
        public float PictureScale { set { s = value; } }   // for the README pictures

        public Bitmap Snapshot(bool warning)
        {
            bool w = Warning; Warning = warning;
            Bitmap b = Render();
            Warning = w;
            return b;
        }

        Bitmap Render()
        {
            int w = (int)((CW + 2 * M) * s), h = (int)((CardH + 2 * M) * s);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            bmp.SetResolution(96 * s, 96 * s);   // so point sizes scale with the screen
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                RectangleF card = new RectangleF(M * s, M * s, CW * s, CardH * s);
                float rad = 18 * s;

                // soft shadow: blur 38, offset 8, black at 120 (as in Spotless)
                int layers = (int)(19 * s);
                for (int k = layers; k >= 1; k--)
                {
                    RectangleF r = card; r.Offset(0, 8 * s); r.Inflate(k, k);
                    using (GraphicsPath p = Look.Round(r, rad + k))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(1, 110 / layers), 0, 0, 0)))
                        g.FillPath(b, p);
                }
                using (GraphicsPath p = Look.Round(card, rad))
                {
                    using (SolidBrush b = new SolidBrush(Look.Card)) g.FillPath(b, p);
                    using (Pen edge = new Pen(Look.Edge, 1f)) g.DrawPath(edge, p);
                }

                float left = (M + 24) * s, right = (M + CW - 24) * s;

                // warning
                if (Warning)
                {
                    RectangleF band = new RectangleF((M + 12) * s, (M + 12) * s, (CW - 24) * s, 36 * s);
                    using (GraphicsPath p = Look.Round(band, 12 * s))
                    {
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(52, 229, 72, 77))) g.FillPath(b, p);
                        using (Pen pe = new Pen(Color.FromArgb(90, 229, 72, 77))) g.DrawPath(pe, p);
                    }
                    using (SolidBrush dot = new SolidBrush(Look.Hot))
                        g.FillEllipse(dot, band.X + 14 * s, band.Y + band.Height / 2 - 4 * s, 8 * s, 8 * s);
                    string msg = app.AtMaxCool ? "Still hot on Max cool. Save your work." : "Running hot. Slide right to cool down.";
                    using (SolidBrush b = new SolidBrush(Look.Text))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(msg, fBody, b, new RectangleF(band.X + 30 * s, band.Y, band.Width - 64 * s, band.Height), sf);
                    }
                    using (SolidBrush b = new SolidBrush(Look.Muted))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("\uE711", fGlyph, b, CloseRect, sf);
                    }
                }

                // header: the name, and ••• for the menu (as on the Spotless launcher)
                Look.Caps(g, "COOLDOWN", fCaps, Color.FromArgb(200, 255, 255, 255), left, Top0 + 16 * s, 2.2f * s, false);
                RectangleF more = MoreRect;
                using (SolidBrush b = new SolidBrush(Look.Muted))
                    for (int i = -1; i <= 1; i++)
                        g.FillEllipse(b, more.X + more.Width / 2 + i * 6 * s - 1.7f * s, more.Y + more.Height / 2 - 1.7f * s, 3.4f * s, 3.4f * s);
                using (Pen line = new Pen(Color.FromArgb(18, 255, 255, 255)))
                    g.DrawLine(line, left, Top0 + 40 * s, right, Top0 + 40 * s);

                float top = Top0 + 26 * s;

                // labels and the two numbers
                Look.Caps(g, "TEMPERATURE", fCaps, Look.Muted, left, top + 22 * s, 1.6f * s, false);
                Look.Caps(g, "CPU LIMIT", fCaps, Look.Muted, right, top + 22 * s, 1.6f * s, true);
                bool hot = !double.IsNaN(app.Temp) && app.Temp >= app.WarnC;
                string t = double.IsNaN(app.Temp) ? "--" : Math.Round(app.Temp).ToString();
                using (SolidBrush b = new SolidBrush(hot ? Color.FromArgb(255, 255, 120, 124) : Look.Text))
                    g.DrawString(t + "\u00B0", fBig, b, left - 4 * s, top + 34 * s);
                using (SolidBrush b = new SolidBrush(Look.Text))
                using (StringFormat far = new StringFormat())
                {
                    far.Alignment = StringAlignment.Far;
                    g.DrawString(app.Cap + "%", fBig, b, new RectangleF(left, top + 34 * s, right - left + 4 * s, 60 * s), far);
                }

                // what this stop does
                using (SolidBrush b = new SolidBrush(Look.Muted))
                    g.DrawString(TrayApp.Stops[app.StopIndex].Desc, fBody, b, left - 1 * s, top + 92 * s);

                // the bar
                float y = TrackY;
                float thumb = dragging ? dragX : StopX(app.StopIndex);
                using (Pen track = new Pen(Look.Faint, 4 * s)) { track.StartCap = track.EndCap = LineCap.Round; g.DrawLine(track, X0, y, X1, y); }
                if (thumb > X0 + 1)
                    using (Pen fill = new Pen(Look.Text, 4 * s)) { fill.StartCap = fill.EndCap = LineCap.Round; g.DrawLine(fill, X0, y, thumb, y); }
                for (int i = 0; i < TrayApp.Stops.Length; i++)
                {
                    float x = StopX(i);
                    using (SolidBrush b = new SolidBrush(x <= thumb + 1 ? Look.Text : Color.FromArgb(80, 255, 255, 255)))
                        g.FillEllipse(b, x - 3.5f * s, y - 3.5f * s, 7 * s, 7 * s);
                }
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(90, 0, 0, 0)))
                    g.FillEllipse(sh, thumb - 11 * s, y - 9 * s, 22 * s, 22 * s);
                g.FillEllipse(Brushes.White, thumb - 11 * s, y - 11 * s, 22 * s, 22 * s);
                using (SolidBrush inner = new SolidBrush(Color.FromArgb(26, 26, 30)))
                    g.FillEllipse(inner, thumb - 4 * s, y - 4 * s, 8 * s, 8 * s);

                // stop names
                using (StringFormat c = new StringFormat())
                {
                    c.Alignment = StringAlignment.Center;
                    for (int i = 0; i < TrayApp.Stops.Length; i++)
                    {
                        bool sel = i == app.StopIndex && !dragging;
                        using (SolidBrush b = new SolidBrush(sel ? Look.Text : Look.Muted))
                            g.DrawString(TrayApp.Stops[i].Name, sel ? fLabelSel : fLabel, b,
                                new RectangleF(StopX(i) - 46 * s, y + 18 * s, 92 * s, 24 * s), c);
                    }
                }
            }
            return bmp;
        }

        void Present(Bitmap bmp)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr mem = CreateCompatibleDC(screen);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = SelectObject(mem, hb);
            try
            {
                SZ size; size.cx = bmp.Width; size.cy = bmp.Height;
                PT src; src.x = 0; src.y = 0;
                PT pos; pos.x = Left; pos.y = Top;
                BLEND bl; bl.op = 0; bl.flags = 0; bl.alpha = 255; bl.format = 1;
                UpdateLayeredWindow(Handle, screen, ref pos, ref size, mem, ref src, 0, ref bl, 2);
            }
            finally
            {
                SelectObject(mem, old);
                DeleteObject(hb);
                DeleteDC(mem);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }
}
