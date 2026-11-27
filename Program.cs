using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KeyboardLocker
{
    static class Program
    {
        private const string MutexName = "Global\\Antigravity_KeyboardLocker_SingleInstance_v1";
        public static readonly uint WM_SHOW_MAIN = NativeMethods.RegisterWindowMessage("Antigravity_KeyboardLocker_ShowMain");

        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                NativeMethods.SetProcessDPIAware();
            }
            catch { }

            bool startMinimized = false;
            bool waitMutex = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                    else if (string.Equals(args[i], "--wait-mutex", StringComparison.OrdinalIgnoreCase))
                    {
                        waitMutex = true;
                    }
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    bool acquired = false;
                    if (waitMutex)
                    {
                        try
                        {
                            acquired = mutex.WaitOne(4000, false);
                        }
                        catch (AbandonedMutexException)
                        {
                            acquired = true;
                        }
                    }

                    if (!acquired)
                    {
                        // Bring existing instance to foreground
                        NativeMethods.PostMessage((IntPtr)NativeMethods.HWND_BROADCAST, WM_SHOW_MAIN, IntPtr.Zero, IntPtr.Zero);
                        return;
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(startMinimized));
            }
        }
    }

    static class NativeMethods
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;

        public const int HWND_BROADCAST = 0xFFFF;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;

        public const int SW_SHOWNOACTIVATE = 4;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll")]
        public static extern bool Beep(int freq, int duration);
    }

    class AppSettings
    {
        public bool NeedCtrl;
        public bool NeedAlt;
        public bool NeedShift;
        public int TriggerVk;
        public bool ShowOverlay;
        public bool PlaySound;

        public AppSettings()
        {
            NeedCtrl = true;
            NeedAlt = true;
            NeedShift = false;
            TriggerVk = (int)Keys.L;
            ShowOverlay = true;
            PlaySound = true;
        }

        public string GetHotkeyDisplay()
        {
            List<string> parts = new List<string>();
            if (NeedCtrl) parts.Add("Ctrl");
            if (NeedAlt) parts.Add("Alt");
            if (NeedShift) parts.Add("Shift");
            parts.Add(FormatKeyName((Keys)TriggerVk));
            return string.Join(" + ", parts.ToArray());
        }

        public static string FormatKeyName(Keys key)
        {
            if (key >= Keys.D0 && key <= Keys.D9)
            {
                return ((char)('0' + (key - Keys.D0))).ToString();
            }
            if (key == Keys.Oemtilde) return "`";
            if (key == Keys.OemMinus) return "-";
            if (key == Keys.Oemplus) return "=";
            if (key == Keys.OemOpenBrackets) return "[";
            if (key == Keys.OemCloseBrackets) return "]";
            if (key == Keys.OemSemicolon) return ";";
            if (key == Keys.OemQuotes) return "'";
            if (key == Keys.Oemcomma) return ",";
            if (key == Keys.OemPeriod) return ".";
            if (key == Keys.OemQuestion) return "/";
            if (key == Keys.OemPipe) return "\\";
            if (key == Keys.Space) return "Space";
            if (key == Keys.Return) return "Enter";
            if (key == Keys.Back) return "Backspace";
            return key.ToString();
        }

        private static string GetConfigPath()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                if (!string.IsNullOrEmpty(exeDir))
                {
                    string candidate = Path.Combine(exeDir, "config.ini");
                    // Test writability if file doesn't exist or exists
                    if (File.Exists(candidate)) return candidate;
                    using (FileStream fs = File.Open(candidate, FileMode.OpenOrCreate, FileAccess.Write)) { }
                    return candidate;
                }
            }
            catch { }

            string appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "KeyboardLocker");
            Directory.CreateDirectory(appData);
            return Path.Combine(appData, "config.ini");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = GetConfigPath();
                if (!File.Exists(path)) return s;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    bool bVal;
                    int iVal;
                    if (k == "NeedCtrl" && bool.TryParse(v, out bVal)) s.NeedCtrl = bVal;
                    else if (k == "NeedAlt" && bool.TryParse(v, out bVal)) s.NeedAlt = bVal;
                    else if (k == "NeedShift" && bool.TryParse(v, out bVal)) s.NeedShift = bVal;
                    else if (k == "TriggerVk" && int.TryParse(v, out iVal) && iVal > 0) s.TriggerVk = iVal;
                    else if (k == "ShowOverlay" && bool.TryParse(v, out bVal)) s.ShowOverlay = bVal;
                    else if (k == "PlaySound" && bool.TryParse(v, out bVal)) s.PlaySound = bVal;
                }
                if (!s.NeedCtrl && !s.NeedAlt && !s.NeedShift)
                {
                    s.NeedCtrl = true;
                    s.NeedAlt = true;
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = GetConfigPath();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# KeyboardLocker Configuration");
                sb.AppendLine("NeedCtrl=" + NeedCtrl);
                sb.AppendLine("NeedAlt=" + NeedAlt);
                sb.AppendLine("NeedShift=" + NeedShift);
                sb.AppendLine("TriggerVk=" + TriggerVk);
                sb.AppendLine("ShowOverlay=" + ShowOverlay);
                sb.AppendLine("PlaySound=" + PlaySound);
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }

    class KeyboardHookManager : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private NativeMethods.LowLevelKeyboardProc _proc;
        private readonly HashSet<int> _hookPressedKeys = new HashSet<int>();
        private readonly HashSet<int> _passedDownKeys = new HashSet<int>();
        private readonly HashSet<int> _swallowedDownKeys = new HashSet<int>();

        private bool _isLocked = false;
        private bool _isRecordingHotkey = false;
        private AppSettings _settings;

        public event Action<bool> LockStateChanged;
        public event Action<bool, bool, bool, int> HotkeyRecorded;
        public event Action HotkeyRecordCancelled;

        public bool IsLocked
        {
            get { return _isLocked; }
        }

        public bool IsRecordingHotkey
        {
            get { return _isRecordingHotkey; }
            set
            {
                _isRecordingHotkey = value;
                _hookPressedKeys.Clear();
            }
        }

        public KeyboardHookManager(AppSettings settings)
        {
            _settings = settings;
            _proc = HookCallback;
        }

        public bool Install()
        {
            if (_hookId != IntPtr.Zero) return true;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = curModule != null ? NativeMethods.GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;
                _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc, hMod, 0);
            }
            return _hookId != IntPtr.Zero;
        }

        public void ResetKeyStates()
        {
            _hookPressedKeys.Clear();
            _passedDownKeys.Clear();
            _swallowedDownKeys.Clear();
        }

        public void SetLocked(bool locked)
        {
            if (_isLocked == locked) return;
            _isLocked = locked;
            Action<bool> handler = LockStateChanged;
            if (handler != null)
            {
                handler(_isLocked);
            }
        }

        private bool IsCtrlDown()
        {
            return _hookPressedKeys.Contains((int)Keys.LControlKey)
                || _hookPressedKeys.Contains((int)Keys.RControlKey)
                || _hookPressedKeys.Contains((int)Keys.ControlKey);
        }

        private bool IsAltDown()
        {
            return _hookPressedKeys.Contains((int)Keys.LMenu)
                || _hookPressedKeys.Contains((int)Keys.RMenu)
                || _hookPressedKeys.Contains((int)Keys.Menu);
        }

        private bool IsShiftDown()
        {
            return _hookPressedKeys.Contains((int)Keys.LShiftKey)
                || _hookPressedKeys.Contains((int)Keys.RShiftKey)
                || _hookPressedKeys.Contains((int)Keys.ShiftKey);
        }

        private static bool IsModifierKey(int vk)
        {
            return vk == (int)Keys.LControlKey || vk == (int)Keys.RControlKey || vk == (int)Keys.ControlKey
                || vk == (int)Keys.LMenu || vk == (int)Keys.RMenu || vk == (int)Keys.Menu
                || vk == (int)Keys.LShiftKey || vk == (int)Keys.RShiftKey || vk == (int)Keys.ShiftKey
                || vk == (int)Keys.LWin || vk == (int)Keys.RWin;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                bool isDown = (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN);
                bool isUp = (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP);

                if (isDown || isUp)
                {
                    NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(
                        lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                    int vk = (int)info.vkCode;

                    if (isDown)
                    {
                        bool wasAlreadyDown = _hookPressedKeys.Contains(vk);
                        _hookPressedKeys.Add(vk);

                        if (_isRecordingHotkey)
                        {
                            if (!wasAlreadyDown)
                            {
                                if (vk == (int)Keys.Escape)
                                {
                                    _isRecordingHotkey = false;
                                    _swallowedDownKeys.Add(vk);
                                    Action cancelHandler = HotkeyRecordCancelled;
                                    if (cancelHandler != null) cancelHandler();
                                    return (IntPtr)1;
                                }

                                if (!IsModifierKey(vk))
                                {
                                    bool c = IsCtrlDown();
                                    bool a = IsAltDown();
                                    bool s = IsShiftDown();
                                    if (c || a || s)
                                    {
                                        _isRecordingHotkey = false;
                                        _swallowedDownKeys.Add(vk);
                                        Action<bool, bool, bool, int> recHandler = HotkeyRecorded;
                                        if (recHandler != null) recHandler(c, a, s, vk);
                                        return (IntPtr)1;
                                    }
                                }
                            }
                            _swallowedDownKeys.Add(vk);
                            return (IntPtr)1;
                        }

                        // Check shortcut trigger (only on initial non-repeat press of TriggerVk)
                        if (!wasAlreadyDown && vk == _settings.TriggerVk)
                        {
                            bool ctrlOk = !_settings.NeedCtrl || IsCtrlDown();
                            bool altOk = !_settings.NeedAlt || IsAltDown();
                            bool shiftOk = !_settings.NeedShift || IsShiftDown();

                            if (ctrlOk && altOk && shiftOk)
                            {
                                bool nextLocked = !_isLocked;
                                _isLocked = nextLocked;
                                _swallowedDownKeys.Add(vk);
                                _passedDownKeys.Remove(vk);

                                Action<bool> handler = LockStateChanged;
                                if (handler != null)
                                {
                                    handler(_isLocked);
                                }
                                return (IntPtr)1;
                            }
                        }

                        if (_isLocked)
                        {
                            _swallowedDownKeys.Add(vk);
                            _passedDownKeys.Remove(vk);
                            return (IntPtr)1;
                        }
                        else
                        {
                            _passedDownKeys.Add(vk);
                            _swallowedDownKeys.Remove(vk);
                            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
                        }
                    }
                    else if (isUp)
                    {
                        _hookPressedKeys.Remove(vk);

                        // If its KeyDown was passed to Windows, ALWAYS let its KeyUp pass so modifiers never get stuck!
                        if (_passedDownKeys.Remove(vk))
                        {
                            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
                        }

                        // If its KeyDown was swallowed, swallow its KeyUp as well
                        if (_swallowedDownKeys.Remove(vk))
                        {
                            return (IntPtr)1;
                        }

                        if (_isLocked || _isRecordingHotkey)
                        {
                            return (IntPtr)1;
                        }

                        return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }

    class LockOverlayForm : Form
    {
        private string _hotkeyText = "Ctrl + Alt + L";
        private Rectangle _unlockBtnRect;
        private bool _hoverUnlock = false;
        private bool _dragging = false;
        private Point _dragStartMouse;
        private Point _dragStartForm;
        private bool _hasBeenDragged = false;

        public event Action UnlockClicked;

        public LockOverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(24, 24, 28);
            this.Opacity = 0.92;
            this.Size = new Size(340, 42);
            UpdateRegion();
            PositionAtTopCenter();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
                return cp;
            }
        }

        public void UpdateHotkeyText(string hotkeyText)
        {
            _hotkeyText = hotkeyText;
            using (Graphics g = this.CreateGraphics())
            using (Font f = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular))
            {
                string msg = string.Format("键盘已锁定 · {0} 解锁", _hotkeyText);
                SizeF textSize = g.MeasureString(msg, f);
                int width = Math.Max(290, (int)Math.Ceiling(textSize.Width) + 115);
                this.Size = new Size(width, 42);
            }
            UpdateRegion();
            if (!_hasBeenDragged)
            {
                PositionAtTopCenter();
            }
            this.Invalidate();
        }

        public void ShowNoActivate()
        {
            if (!_hasBeenDragged)
            {
                PositionAtTopCenter();
            }
            if (!this.Visible)
            {
                this.Show();
            }
            NativeMethods.SetWindowPos(
                this.Handle,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE);
            this.Invalidate();
        }

        private void PositionAtTopCenter()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(area.Left + (area.Width - this.Width) / 2, area.Top + 14);
        }

        private void UpdateRegion()
        {
            using (GraphicsPath path = CreateRoundedRect(new Rectangle(0, 0, this.Width, this.Height), 20))
            {
                this.Region = new Region(path);
            }
            _unlockBtnRect = new Rectangle(this.Width - 68, 8, 56, 26);
        }

        private static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Background pill
            using (GraphicsPath bgPath = CreateRoundedRect(new Rectangle(0, 0, this.Width - 1, this.Height - 1), 20))
            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(26, 28, 34)))
            using (Pen borderPen = new Pen(Color.FromArgb(220, 68, 68), 1.5f))
            {
                g.FillPath(bgBrush, bgPath);
                g.DrawPath(borderPen, bgPath);
            }

            // Red status dot + mini padlock
            using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(239, 68, 68)))
            {
                g.FillEllipse(dotBrush, 16, 15, 12, 12);
            }

            // Text
            string msg = string.Format("键盘已锁定 · {0} 解锁", _hotkeyText);
            using (Font f = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(245, 247, 250)))
            {
                g.DrawString(msg, f, textBrush, 36, 11);
            }

            // Unlock button pill
            Color btnColor = _hoverUnlock ? Color.FromArgb(239, 68, 68) : Color.FromArgb(55, 60, 72);
            using (GraphicsPath btnPath = CreateRoundedRect(_unlockBtnRect, 12))
            using (SolidBrush btnBrush = new SolidBrush(btnColor))
            {
                g.FillPath(btnBrush, btnPath);
            }

            using (Font bf = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            using (SolidBrush bText = new SolidBrush(Color.White))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("解锁", bf, bText, _unlockBtnRect, sf);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Point cur = Cursor.Position;
                this.Location = new Point(
                    _dragStartForm.X + (cur.X - _dragStartMouse.X),
                    _dragStartForm.Y + (cur.Y - _dragStartMouse.Y));
                _hasBeenDragged = true;
                return;
            }

            bool overBtn = _unlockBtnRect.Contains(e.Location);
            if (overBtn != _hoverUnlock)
            {
                _hoverUnlock = overBtn;
                this.Cursor = overBtn ? Cursors.Hand : Cursors.SizeAll;
                this.Invalidate();
            }
            else if (!overBtn && this.Cursor != Cursors.SizeAll)
            {
                this.Cursor = Cursors.SizeAll;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverUnlock)
            {
                _hoverUnlock = false;
                this.Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_unlockBtnRect.Contains(e.Location))
            {
                Action handler = UnlockClicked;
                if (handler != null) handler();
            }
            else
            {
                _dragging = true;
                _dragStartMouse = Cursor.Position;
                _dragStartForm = this.Location;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
        }
    }

    class MainForm : Form
    {
        private const string StartupRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValueName = "KeyboardLocker";

        private AppSettings _settings;
        private KeyboardHookManager _hook;
        private LockOverlayForm _overlay;
        private NotifyIcon _trayIcon;
        private Icon _iconUnlocked;
        private Icon _iconLocked;

        private ToolStripMenuItem _menuToggleLock;
        private ToolStripMenuItem _menuAutoStart;
        private ToolStripMenuItem _menuAdmin;

        private Panel _statusPanel;
        private Label _lblStatusTitle;
        private Label _lblStatusSub;
        private Button _btnToggleLock;
        private Label _lblHotkeyValue;
        private Button _btnChangeHotkey;
        private CheckBox _chkOverlay;
        private CheckBox _chkSound;
        private CheckBox _chkAutoStart;
        private Button _btnAdmin;

        private bool _allowExit = false;
        private bool _shownTrayTipOnce = false;
        private bool _startMinimized = false;

        public MainForm(bool startMinimized)
        {
            _startMinimized = startMinimized;
            _settings = AppSettings.Load();
            _iconUnlocked = CreatePadlockIcon(false);
            _iconLocked = CreatePadlockIcon(true);

            InitializeUI();
            InitializeTray();

            _overlay = new LockOverlayForm();
            _overlay.UpdateHotkeyText(_settings.GetHotkeyDisplay());
            _overlay.UnlockClicked += delegate { _hook.SetLocked(false); };

            _hook = new KeyboardHookManager(_settings);
            _hook.LockStateChanged += OnLockStateChanged;
            _hook.HotkeyRecorded += OnHotkeyRecorded;
            _hook.HotkeyRecordCancelled += OnHotkeyRecordCancelled;

            if (!_hook.Install())
            {
                MessageBox.Show(
                    "无法安装全局键盘钩子，请尝试右键以管理员身份运行本程序。",
                    "键盘锁定器",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            SystemEvents.SessionSwitch += OnSessionSwitch;
            UpdateUIState(false);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (_startMinimized)
            {
                _startMinimized = false;
                base.SetVisibleCore(false);
                return;
            }
            base.SetVisibleCore(value);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)Program.WM_SHOW_MAIN)
            {
                RestoreFromTray();
                return;
            }
            base.WndProc(ref m);
        }

        private void InitializeUI()
        {
            this.Text = "键盘锁定器 KeyboardLocker" + (IsAdministrator() ? " (管理员)" : "");
            this.Icon = _iconUnlocked;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.ClientSize = new Size(420, 410);
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);

            // Status card
            _statusPanel = new Panel();
            _statusPanel.Location = new Point(20, 18);
            _statusPanel.Size = new Size(380, 96);
            _statusPanel.BackColor = Color.FromArgb(236, 253, 245);
            _statusPanel.Paint += delegate(object s, PaintEventArgs pe)
            {
                Color border = _hook != null && _hook.IsLocked
                    ? Color.FromArgb(248, 113, 113)
                    : Color.FromArgb(52, 211, 153);
                using (Pen p = new Pen(border, 1.5f))
                {
                    pe.Graphics.DrawRectangle(p, 0, 0, _statusPanel.Width - 1, _statusPanel.Height - 1);
                }
            };

            _lblStatusTitle = new Label();
            _lblStatusTitle.Location = new Point(16, 16);
            _lblStatusTitle.Size = new Size(348, 30);
            _lblStatusTitle.Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
            _lblStatusTitle.ForeColor = Color.FromArgb(6, 95, 70);
            _lblStatusTitle.Text = "键盘正常使用中";

            _lblStatusSub = new Label();
            _lblStatusSub.Location = new Point(18, 52);
            _lblStatusSub.Size = new Size(346, 34);
            _lblStatusSub.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            _lblStatusSub.ForeColor = Color.FromArgb(55, 65, 81);
            _lblStatusSub.Text = "按下快捷键即可一键锁定键盘，放心放置草稿本";

            _statusPanel.Controls.Add(_lblStatusTitle);
            _statusPanel.Controls.Add(_lblStatusSub);
            this.Controls.Add(_statusPanel);

            // Big Toggle Button
            _btnToggleLock = new Button();
            _btnToggleLock.Location = new Point(20, 126);
            _btnToggleLock.Size = new Size(380, 44);
            _btnToggleLock.FlatStyle = FlatStyle.Flat;
            _btnToggleLock.FlatAppearance.BorderSize = 0;
            _btnToggleLock.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _btnToggleLock.Cursor = Cursors.Hand;
            _btnToggleLock.Click += delegate
            {
                if (_hook.IsRecordingHotkey) CancelHotkeyRecording();
                _hook.SetLocked(!_hook.IsLocked);
            };
            this.Controls.Add(_btnToggleLock);

            // Hotkey Row
            Label lblHotkeyTitle = new Label();
            lblHotkeyTitle.Location = new Point(20, 188);
            lblHotkeyTitle.Size = new Size(92, 28);
            lblHotkeyTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblHotkeyTitle.ForeColor = Color.FromArgb(51, 65, 85);
            lblHotkeyTitle.Text = "锁定快捷键：";
            this.Controls.Add(lblHotkeyTitle);

            _lblHotkeyValue = new Label();
            _lblHotkeyValue.Location = new Point(114, 186);
            _lblHotkeyValue.Size = new Size(164, 32);
            _lblHotkeyValue.TextAlign = ContentAlignment.MiddleCenter;
            _lblHotkeyValue.BackColor = Color.White;
            _lblHotkeyValue.BorderStyle = BorderStyle.FixedSingle;
            _lblHotkeyValue.Font = new Font("Consolas", 10.5f, FontStyle.Bold);
            _lblHotkeyValue.ForeColor = Color.FromArgb(15, 23, 42);
            _lblHotkeyValue.Text = _settings.GetHotkeyDisplay();
            this.Controls.Add(_lblHotkeyValue);

            _btnChangeHotkey = new Button();
            _btnChangeHotkey.Location = new Point(288, 186);
            _btnChangeHotkey.Size = new Size(112, 32);
            _btnChangeHotkey.FlatStyle = FlatStyle.Flat;
            _btnChangeHotkey.BackColor = Color.White;
            _btnChangeHotkey.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _btnChangeHotkey.Cursor = Cursors.Hand;
            _btnChangeHotkey.Text = "修改快捷键";
            _btnChangeHotkey.Click += delegate
            {
                if (_hook.IsLocked)
                {
                    MessageBox.Show("请先解锁键盘再修改快捷键。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (_hook.IsRecordingHotkey)
                {
                    CancelHotkeyRecording();
                }
                else
                {
                    StartHotkeyRecording();
                }
            };
            this.Controls.Add(_btnChangeHotkey);

            // Options
            _chkOverlay = new CheckBox();
            _chkOverlay.Location = new Point(22, 236);
            _chkOverlay.Size = new Size(376, 26);
            _chkOverlay.Checked = _settings.ShowOverlay;
            _chkOverlay.Text = "锁定时在屏幕顶部显示悬浮解锁提示条（推荐）";
            _chkOverlay.CheckedChanged += delegate
            {
                _settings.ShowOverlay = _chkOverlay.Checked;
                _settings.Save();
                if (_hook != null && _hook.IsLocked)
                {
                    if (_settings.ShowOverlay) _overlay.ShowNoActivate();
                    else _overlay.Hide();
                }
            };
            this.Controls.Add(_chkOverlay);

            _chkSound = new CheckBox();
            _chkSound.Location = new Point(22, 266);
            _chkSound.Size = new Size(376, 26);
            _chkSound.Checked = _settings.PlaySound;
            _chkSound.Text = "锁定 / 解锁时播放轻提示音";
            _chkSound.CheckedChanged += delegate
            {
                _settings.PlaySound = _chkSound.Checked;
                _settings.Save();
            };
            this.Controls.Add(_chkSound);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Location = new Point(22, 296);
            _chkAutoStart.Size = new Size(376, 26);
            _chkAutoStart.Checked = IsAutoStartEnabled();
            _chkAutoStart.Text = "开机自动启动（后台托盘静默待命）";
            _chkAutoStart.CheckedChanged += delegate
            {
                SetAutoStart(_chkAutoStart.Checked);
                if (_menuAutoStart != null) _menuAutoStart.Checked = _chkAutoStart.Checked;
            };
            this.Controls.Add(_chkAutoStart);

            // Tip note
            Label lblTip = new Label();
            lblTip.Location = new Point(20, 330);
            lblTip.Size = new Size(380, 32);
            lblTip.Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular);
            lblTip.ForeColor = Color.FromArgb(100, 116, 139);
            lblTip.Text = "提示：关闭本窗口会最小化到右下角托盘继续生效；也可随时用鼠标点击顶部悬浮条或托盘图标解锁。";
            this.Controls.Add(lblTip);

            // Bottom action row
            _btnAdmin = new Button();
            _btnAdmin.Location = new Point(20, 368);
            _btnAdmin.Size = new Size(134, 30);
            _btnAdmin.FlatStyle = FlatStyle.Flat;
            _btnAdmin.BackColor = Color.White;
            _btnAdmin.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            _btnAdmin.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
            _btnAdmin.Cursor = Cursors.Hand;
            if (IsAdministrator())
            {
                _btnAdmin.Text = "已获管理员权限";
                _btnAdmin.Enabled = false;
            }
            else
            {
                _btnAdmin.Text = "以管理员身份重启";
                _btnAdmin.Click += delegate { RestartAsAdmin(); };
            }
            this.Controls.Add(_btnAdmin);

            Button btnHide = new Button();
            btnHide.Location = new Point(164, 368);
            btnHide.Size = new Size(124, 30);
            btnHide.FlatStyle = FlatStyle.Flat;
            btnHide.BackColor = Color.White;
            btnHide.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnHide.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
            btnHide.Cursor = Cursors.Hand;
            btnHide.Text = "最小化到托盘";
            btnHide.Click += delegate { MinimizeToTray(); };
            this.Controls.Add(btnHide);

            Button btnExit = new Button();
            btnExit.Location = new Point(298, 368);
            btnExit.Size = new Size(102, 30);
            btnExit.FlatStyle = FlatStyle.Flat;
            btnExit.BackColor = Color.FromArgb(254, 242, 242);
            btnExit.ForeColor = Color.FromArgb(185, 28, 28);
            btnExit.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165);
            btnExit.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
            btnExit.Cursor = Cursors.Hand;
            btnExit.Text = "完全退出";
            btnExit.Click += delegate { ExitApp(); };
            this.Controls.Add(btnExit);
        }

        private void InitializeTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _menuToggleLock = new ToolStripMenuItem("锁定键盘");
            _menuToggleLock.Font = new Font(_menuToggleLock.Font, FontStyle.Bold);
            _menuToggleLock.Click += delegate { _hook.SetLocked(!_hook.IsLocked); };
            menu.Items.Add(_menuToggleLock);

            ToolStripMenuItem menuOpen = new ToolStripMenuItem("打开主界面 / 修改快捷键");
            menuOpen.Click += delegate { RestoreFromTray(); };
            menu.Items.Add(menuOpen);

            menu.Items.Add(new ToolStripSeparator());

            _menuAutoStart = new ToolStripMenuItem("开机自动启动");
            _menuAutoStart.CheckOnClick = true;
            _menuAutoStart.Checked = IsAutoStartEnabled();
            _menuAutoStart.Click += delegate
            {
                SetAutoStart(_menuAutoStart.Checked);
                _chkAutoStart.Checked = _menuAutoStart.Checked;
            };
            menu.Items.Add(_menuAutoStart);

            if (!IsAdministrator())
            {
                _menuAdmin = new ToolStripMenuItem("以管理员身份重启（防高权限窗口漏键）");
                _menuAdmin.Click += delegate { RestartAsAdmin(); };
                menu.Items.Add(_menuAdmin);
            }

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem menuExit = new ToolStripMenuItem("退出程序");
            menuExit.Click += delegate { ExitApp(); };
            menu.Items.Add(menuExit);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _iconUnlocked;
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate
            {
                if (_hook.IsLocked)
                {
                    _hook.SetLocked(false);
                }
                else
                {
                    RestoreFromTray();
                }
            };
        }

        private void StartHotkeyRecording()
        {
            _hook.IsRecordingHotkey = true;
            _lblHotkeyValue.Text = "请按下组合键...";
            _lblHotkeyValue.BackColor = Color.FromArgb(254, 249, 195);
            _lblHotkeyValue.ForeColor = Color.FromArgb(161, 98, 7);
            _btnChangeHotkey.Text = "取消 (Esc)";
        }

        private void CancelHotkeyRecording()
        {
            _hook.IsRecordingHotkey = false;
            _lblHotkeyValue.Text = _settings.GetHotkeyDisplay();
            _lblHotkeyValue.BackColor = Color.White;
            _lblHotkeyValue.ForeColor = Color.FromArgb(15, 23, 42);
            _btnChangeHotkey.Text = "修改快捷键";
        }

        private void OnHotkeyRecorded(bool needCtrl, bool needAlt, bool needShift, int vk)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<bool, bool, bool, int>(OnHotkeyRecorded), needCtrl, needAlt, needShift, vk);
                return;
            }
            _settings.NeedCtrl = needCtrl;
            _settings.NeedAlt = needAlt;
            _settings.NeedShift = needShift;
            _settings.TriggerVk = vk;
            _settings.Save();

            string hk = _settings.GetHotkeyDisplay();
            _lblHotkeyValue.Text = hk;
            _lblHotkeyValue.BackColor = Color.FromArgb(220, 252, 231);
            _lblHotkeyValue.ForeColor = Color.FromArgb(22, 101, 52);
            _btnChangeHotkey.Text = "修改快捷键";
            _overlay.UpdateHotkeyText(hk);
            UpdateUIState(_hook.IsLocked);
        }

        private void OnHotkeyRecordCancelled()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(OnHotkeyRecordCancelled));
                return;
            }
            CancelHotkeyRecording();
        }

        private void OnLockStateChanged(bool locked)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<bool>(OnLockStateChanged), locked);
                return;
            }
            UpdateUIState(locked);
            PlayFeedbackSound(locked);
        }

        private void UpdateUIState(bool locked)
        {
            string hk = _settings.GetHotkeyDisplay();
            if (locked)
            {
                _statusPanel.BackColor = Color.FromArgb(254, 242, 242);
                _lblStatusTitle.ForeColor = Color.FromArgb(185, 28, 28);
                _lblStatusTitle.Text = "键盘已锁定（防误触已开启）";
                _lblStatusSub.Text = string.Format("当前所有按键均已屏蔽，按 {0} 或点鼠标解锁", hk);

                _btnToggleLock.BackColor = Color.FromArgb(22, 163, 74);
                _btnToggleLock.ForeColor = Color.White;
                _btnToggleLock.Text = string.Format("解锁键盘  ({0})", hk);

                _trayIcon.Icon = _iconLocked;
                _trayIcon.Text = TruncateTip(string.Format("键盘已锁定 - 按 {0} 或双击托盘解锁", hk));
                this.Icon = _iconLocked;
                _menuToggleLock.Text = string.Format("解锁键盘 ({0})", hk);

                if (_settings.ShowOverlay)
                {
                    _overlay.UpdateHotkeyText(hk);
                    _overlay.ShowNoActivate();
                }
            }
            else
            {
                _statusPanel.BackColor = Color.FromArgb(236, 253, 245);
                _lblStatusTitle.ForeColor = Color.FromArgb(6, 95, 70);
                _lblStatusTitle.Text = "键盘正常使用中";
                _lblStatusSub.Text = string.Format("随时按 {0} 一键锁定键盘，放心放草稿本写字", hk);

                _btnToggleLock.BackColor = Color.FromArgb(37, 99, 235);
                _btnToggleLock.ForeColor = Color.White;
                _btnToggleLock.Text = string.Format("立即锁定键盘  ({0})", hk);

                _trayIcon.Icon = _iconUnlocked;
                _trayIcon.Text = TruncateTip(string.Format("键盘锁定器 (正常) - 按 {0} 锁定", hk));
                this.Icon = _iconUnlocked;
                _menuToggleLock.Text = string.Format("锁定键盘 ({0})", hk);

                _overlay.Hide();
            }
            _statusPanel.Invalidate();
        }

        private void PlayFeedbackSound(bool locked)
        {
            if (!_settings.PlaySound) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (locked)
                    {
                        // Descending gentle double beep -> locked
                        NativeMethods.Beep(880, 65);
                        NativeMethods.Beep(620, 85);
                    }
                    else
                    {
                        // Ascending gentle double beep -> unlocked
                        NativeMethods.Beep(620, 65);
                        NativeMethods.Beep(920, 85);
                    }
                }
                catch
                {
                    try { SystemSounds.Asterisk.Play(); } catch { }
                }
            });
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (_hook != null)
            {
                _hook.ResetKeyStates();
            }
        }

        private void MinimizeToTray()
        {
            if (_hook != null && _hook.IsRecordingHotkey)
            {
                CancelHotkeyRecording();
            }
            this.Hide();
            if (!_shownTrayTipOnce)
            {
                _shownTrayTipOnce = true;
                _trayIcon.BalloonTipTitle = "键盘锁定器已在后台运行";
                _trayIcon.BalloonTipText = string.Format(
                    "随时按 {0} 锁定/解锁键盘。右键右下角托盘图标可设置或退出。",
                    _settings.GetHotkeyDisplay());
                _trayIcon.ShowBalloonTip(3000);
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            this.Activate();
            this.BringToFront();
        }

        private void ExitApp()
        {
            _allowExit = true;
            if (_hook != null)
            {
                _hook.SetLocked(false);
                _hook.Dispose();
            }
            this.Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }

            SystemEvents.SessionSwitch -= OnSessionSwitch;
            if (_overlay != null)
            {
                _overlay.Close();
                _overlay.Dispose();
            }
            if (_hook != null)
            {
                _hook.Dispose();
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            base.OnFormClosing(e);
        }

        private static string TruncateTip(string text)
        {
            if (text.Length <= 63) return text;
            return text.Substring(0, 60) + "...";
        }

        private static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private void RestartAsAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.Arguments = "--wait-mutex";
                Process.Start(psi);
                ExitApp();
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // User cancelled UAC prompt
            }
            catch (Exception ex)
            {
                MessageBox.Show("重启失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(StartupValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(StartupValueName, string.Format("\"{0}\" --minimized", Application.ExecutablePath));
                    }
                    else
                    {
                        key.DeleteValue(StartupValueName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("设置开机自启失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static Icon CreatePadlockIcon(bool locked)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Color circleColor = locked ? Color.FromArgb(220, 38, 38) : Color.FromArgb(16, 185, 129);
                using (SolidBrush bg = new SolidBrush(circleColor))
                {
                    g.FillEllipse(bg, 1, 1, 30, 30);
                }

                using (Pen shacklePen = new Pen(Color.White, 2.6f))
                {
                    if (locked)
                    {
                        g.DrawArc(shacklePen, 11, 7, 10, 11, 180, 180);
                        g.DrawLine(shacklePen, 11, 12, 11, 15);
                        g.DrawLine(shacklePen, 21, 12, 21, 15);
                    }
                    else
                    {
                        g.DrawArc(shacklePen, 11, 6, 10, 11, 180, 160);
                        g.DrawLine(shacklePen, 11, 11, 11, 15);
                    }
                }

                using (SolidBrush bodyBrush = new SolidBrush(Color.White))
                {
                    g.FillRectangle(bodyBrush, 9, 15, 14, 10);
                }

                using (SolidBrush holeBrush = new SolidBrush(circleColor))
                {
                    g.FillEllipse(holeBrush, 14, 18, 4, 4);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }
    }
}
