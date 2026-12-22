using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinterMouse
{
    internal static class Program
    {
        internal const string Version = "1.0.0";
        internal const string SchemeName = "Night Diamond White";
        internal const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WINTERMouse";

        // Windows cursor roles in the same order as the Control Panel scheme string.
        internal static readonly string[] Roles = new string[]
        {
            "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No",
            "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person"
        };

        // Snapshot of the live WINTER cursor setup (2026-12-22): every role mapped to its file.
        internal static readonly string[] RoleFiles = new string[]
        {
            "normal glow 1.ani", // Arrow
            "help.ani",          // Help
            "working in bg.ani", // AppStarting
            "busy.ani",          // Wait
            "crosshair.ani",     // Crosshair
            "normal glow 1.ani", // IBeam
            "crosshair.ani",     // NWPen
            "crosshair.ani",     // No
            "crosshair.ani",     // SizeNS
            "crosshair.ani",     // SizeWE
            "move.ani",          // SizeNWSE
            "move.ani",          // SizeNESW
            "move.ani",          // SizeAll
            "move.ani",          // UpArrow
            "crosshair.ani",     // Hand
            "crosshair.ani",     // Pin
            "crosshair.ani"      // Person
        };

        internal static readonly string[] CursorFiles = new string[]
        {
            "normal glow 1.ani", "crosshair.ani", "busy.ani", "help.ani", "working in bg.ani", "move.ani"
        };

        // Pointer settings from the live WINTER profile.
        private const string MouseSensitivity = "20";
        private const string SmoothMouseXHex = "0000000000000000156e000000000000004001000000000029dc0300000000000000280000000000";
        private const string SmoothMouseYHex = "0000000000000000fd11010000000000002404000000000000fc12000000000000c0bb0100000000";

        private const uint SPI_SETMOUSE = 0x0004;
        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPI_SETMOUSESPEED = 0x0070;
        private const uint SPIF_SENDCHANGE = 0x0002;

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        private static extern bool SystemParametersInfoPtr(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        private static extern bool SystemParametersInfoArray(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);

        internal static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WINTER", "Mouse"); }
        }

        internal static string CursorDir
        {
            get { return Path.Combine(InstallDir, "cursors"); }
        }

        internal static string BackupDir
        {
            get { return Path.Combine(InstallDir, "backup"); }
        }

        internal static string BackupCursorsReg
        {
            get { return Path.Combine(BackupDir, "cursors.reg"); }
        }

        internal static string BackupMouseReg
        {
            get { return Path.Combine(BackupDir, "mouse.reg"); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = HasFlag(args, "/silent") || HasFlag(args, "--silent");
            bool uninstall = HasFlag(args, "/uninstall") || HasFlag(args, "--uninstall");
            bool noPointer = HasFlag(args, "/no-pointer") || HasFlag(args, "--no-pointer");

            if (silent)
            {
                string err = uninstall ? Uninstall() : Install(!noPointer);
                return err == null ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (SetupForm form = new SetupForm(uninstall))
            {
                Application.Run(form);
            }
            return 0;
        }

        private static bool HasFlag(string[] args, string flag)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        internal static string ResourceName(string file)
        {
            StringBuilder sb = new StringBuilder("cursor_");
            foreach (char c in file)
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
                else if (c == '.') sb.Append('.');
                else sb.Append('_');
            }
            return sb.ToString();
        }

        internal static string Install(bool applyPointer)
        {
            try
            {
                Directory.CreateDirectory(CursorDir);
                Directory.CreateDirectory(BackupDir);

                // Keep the pre-install backup from the first install so uninstall always returns
                // the machine to the cursor and pointer settings it had before WINTER Mouse.
                if (!File.Exists(BackupCursorsReg))
                {
                    if (!ExportKey(@"HKCU\Control Panel\Cursors", BackupCursorsReg))
                        return @"Could not back up HKCU\Control Panel\Cursors.";
                }
                if (!File.Exists(BackupMouseReg))
                {
                    if (!ExportKey(@"HKCU\Control Panel\Mouse", BackupMouseReg))
                        return @"Could not back up HKCU\Control Panel\Mouse.";
                }

                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string file in CursorFiles)
                {
                    string res = ResourceName(file);
                    using (Stream input = asm.GetManifestResourceStream(res))
                    {
                        if (input == null) return "Missing embedded cursor resource: " + res;
                        string dest = Path.Combine(CursorDir, file);
                        using (FileStream output = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            input.CopyTo(output);
                        }
                    }
                }

                string[] paths = new string[Roles.Length];
                for (int i = 0; i < Roles.Length; i++)
                {
                    paths[i] = Path.Combine(CursorDir, RoleFiles[i]);
                }

                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (key == null) return @"Cannot open HKCU\Control Panel\Cursors.";
                    for (int i = 0; i < Roles.Length; i++)
                    {
                        key.SetValue(Roles[i], paths[i], RegistryValueKind.String);
                    }
                }

                using (RegistryKey schemes = Registry.CurrentUser.CreateSubKey(@"Control Panel\Cursors\Schemes"))
                {
                    if (schemes == null) return @"Cannot open HKCU\Control Panel\Cursors\Schemes.";
                    schemes.SetValue(SchemeName, string.Join(",", paths), RegistryValueKind.String);
                }

                if (applyPointer) WritePointerSettings();
                ApplyCursors();

                string self = Assembly.GetExecutingAssembly().Location;
                string installedExe = Path.Combine(InstallDir, "WINTER-Mouse-Setup.exe");
                if (!string.Equals(self, installedExe, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(self, installedExe, true);
                }
                WriteUninstallEntry(installedExe);
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        internal static string Uninstall()
        {
            try
            {
                if (File.Exists(BackupCursorsReg))
                {
                    if (!ImportKey(BackupCursorsReg)) return "Could not restore the previous cursor settings.";
                }
                else
                {
                    RemoveOwnCursorSettings();
                }

                if (File.Exists(BackupMouseReg))
                {
                    ImportKey(BackupMouseReg);
                }

                ApplyCursors();
                ApplyPointerFromRegistry();

                Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);

                string self = Assembly.GetExecutingAssembly().Location;
                string installedExe = Path.Combine(InstallDir, "WINTER-Mouse-Setup.exe");
                if (!string.Equals(self, installedExe, StringComparison.OrdinalIgnoreCase))
                {
                    DeleteDirectory(InstallDir);
                }
                else
                {
                    // The running uninstaller is the installed copy; clear the rest now and let
                    // cmd remove the folder once this process exits.
                    DeleteDirectory(CursorDir);
                    DeleteDirectory(BackupDir);
                    ScheduleDirectoryRemoval(InstallDir);
                }
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private static void WritePointerSettings()
        {
            using (RegistryKey mk = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse", true))
            {
                if (mk != null)
                {
                    mk.SetValue("MouseSensitivity", MouseSensitivity, RegistryValueKind.String);
                    mk.SetValue("MouseSpeed", "1", RegistryValueKind.String);
                    mk.SetValue("MouseThreshold1", "6", RegistryValueKind.String);
                    mk.SetValue("MouseThreshold2", "10", RegistryValueKind.String);
                    mk.SetValue("MouseTrails", "0", RegistryValueKind.String);
                    mk.SetValue("SwapMouseButtons", "0", RegistryValueKind.String);
                    mk.SetValue("SmoothMouseXCurve", HexToBytes(SmoothMouseXHex), RegistryValueKind.Binary);
                    mk.SetValue("SmoothMouseYCurve", HexToBytes(SmoothMouseYHex), RegistryValueKind.Binary);
                }
            }
            SystemParametersInfoArray(SPI_SETMOUSE, 0, new int[] { 6, 10, 1 }, SPIF_SENDCHANGE);
            SystemParametersInfoPtr(SPI_SETMOUSESPEED, 0, (IntPtr)ParseInt(MouseSensitivity, 20), SPIF_SENDCHANGE);
        }

        private static void ApplyPointerFromRegistry()
        {
            try
            {
                using (RegistryKey mk = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse"))
                {
                    if (mk == null) return;
                    int speed = ParseInt(Convert.ToString(mk.GetValue("MouseSensitivity", "10")), 10);
                    int accel = ParseInt(Convert.ToString(mk.GetValue("MouseSpeed", "1")), 1);
                    int t1 = ParseInt(Convert.ToString(mk.GetValue("MouseThreshold1", "6")), 6);
                    int t2 = ParseInt(Convert.ToString(mk.GetValue("MouseThreshold2", "10")), 10);
                    if (speed < 1) speed = 1;
                    if (speed > 20) speed = 20;
                    SystemParametersInfoArray(SPI_SETMOUSE, 0, new int[] { t1, t2, accel }, SPIF_SENDCHANGE);
                    SystemParametersInfoPtr(SPI_SETMOUSESPEED, 0, (IntPtr)speed, SPIF_SENDCHANGE);
                }
            }
            catch
            {
            }
        }

        private static bool ApplyCursors()
        {
            return SystemParametersInfoPtr(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_SENDCHANGE);
        }

        private static void RemoveOwnCursorSettings()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
                {
                    if (k != null)
                    {
                        foreach (string role in Roles) k.DeleteValue(role, false);
                    }
                }
                using (RegistryKey s = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors\Schemes", true))
                {
                    if (s != null) s.DeleteValue(SchemeName, false);
                }
            }
            catch
            {
            }
        }

        private static void WriteUninstallEntry(string installedExe)
        {
            using (RegistryKey u = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                if (u == null) return;
                u.SetValue("DisplayName", "WINTER Mouse - " + SchemeName, RegistryValueKind.String);
                u.SetValue("DisplayVersion", Version, RegistryValueKind.String);
                u.SetValue("Publisher", "WINTER", RegistryValueKind.String);
                u.SetValue("InstallLocation", InstallDir, RegistryValueKind.String);
                u.SetValue("DisplayIcon", installedExe + ",0", RegistryValueKind.String);
                u.SetValue("UninstallString", "\"" + installedExe + "\" /uninstall", RegistryValueKind.String);
                u.SetValue("QuietUninstallString", "\"" + installedExe + "\" /uninstall /silent", RegistryValueKind.String);
                u.SetValue("NoModify", 1, RegistryValueKind.DWord);
                u.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                u.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);

                long bytes = 0;
                try
                {
                    foreach (string f in CursorFiles)
                    {
                        FileInfo fi = new FileInfo(Path.Combine(CursorDir, f));
                        if (fi.Exists) bytes += fi.Length;
                    }
                }
                catch
                {
                }
                u.SetValue("EstimatedSize", (int)Math.Max(1, bytes / 1024), RegistryValueKind.DWord);
            }
        }

        private static bool ExportKey(string key, string file)
        {
            return RunProcess("reg.exe", string.Format("export \"{0}\" \"{1}\" /y", key, file));
        }

        private static bool ImportKey(string file)
        {
            return RunProcess("reg.exe", string.Format("import \"{0}\"", file));
        }

        private static bool RunProcess(string exe, string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    if (!p.WaitForExit(20000))
                    {
                        try { p.Kill(); } catch { }
                        return false;
                    }
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void ScheduleDirectoryRemoval(string dir)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    string.Format("/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"{0}\"", dir));
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private static void DeleteDirectory(string dir)
        {
            try
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch
            {
            }
        }

        private static byte[] HexToBytes(string hex)
        {
            byte[] b = new byte[hex.Length / 2];
            for (int i = 0; i < b.Length; i++)
            {
                b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return b;
        }

        private static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, out v) ? v : fallback;
        }
    }

    internal sealed class SetupForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(5, 5, 5);
        private static readonly Color PanelBg = Color.FromArgb(16, 16, 16);
        private static readonly Color Line = Color.FromArgb(44, 44, 44);
        private static readonly Color Ink = Color.FromArgb(245, 245, 245);
        private static readonly Color Soft = Color.FromArgb(194, 194, 194);
        private static readonly Color Muted = Color.FromArgb(141, 141, 141);

        private readonly bool uninstallMode;
        private readonly Label titleLabel;
        private readonly Label subLabel;
        private readonly Label bodyLabel;
        private readonly Label statusLabel;
        private readonly Panel divider;
        private readonly CheckBox pointerCheck;
        private readonly Button primaryButton;
        private readonly Button cancelButton;
        private bool done;

        public SetupForm(bool uninstallMode)
        {
            this.uninstallMode = uninstallMode;
            AutoScaleMode = AutoScaleMode.None;
            Text = "WINTER Mouse Setup";
            ClientSize = new Size(460, 306);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            ForeColor = Ink;
            Font = new Font("Courier New", 9.5f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            titleLabel = new Label();
            titleLabel.Text = "WINTER MOUSE";
            titleLabel.Font = new Font("Courier New", 20f, FontStyle.Bold);
            titleLabel.ForeColor = Ink;
            titleLabel.BackColor = Bg;
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(26, 22);

            subLabel = new Label();
            subLabel.Text = uninstallMode ? "REMOVE CURSOR PACK" : "NIGHT DIAMOND WHITE  /  V" + Program.Version;
            subLabel.Font = new Font("Courier New", 8.5f, FontStyle.Regular);
            subLabel.ForeColor = Muted;
            subLabel.BackColor = Bg;
            subLabel.AutoSize = true;
            subLabel.Location = new Point(29, 68);

            divider = new Panel();
            divider.BackColor = Line;
            divider.Location = new Point(28, 96);
            divider.Size = new Size(404, 1);

            bodyLabel = new Label();
            bodyLabel.Font = new Font("Courier New", 9.5f, FontStyle.Regular);
            bodyLabel.ForeColor = Soft;
            bodyLabel.BackColor = Bg;
            bodyLabel.Location = new Point(28, 110);
            bodyLabel.Size = new Size(404, 56);
            bodyLabel.Text = uninstallMode
                ? "Remove the Night Diamond White cursor pack and restore the cursor and pointer settings that were on this PC before it was installed?"
                : "Installs all 6 animated cursors and 17 Windows cursor roles for your user. Stays applied after every reboot. No admin needed.";

            pointerCheck = new CheckBox();
            pointerCheck.Text = "Also apply my pointer settings (fastest speed, enhance pointer precision)";
            pointerCheck.Font = new Font("Courier New", 8.5f, FontStyle.Regular);
            pointerCheck.ForeColor = Soft;
            pointerCheck.BackColor = Bg;
            pointerCheck.FlatStyle = FlatStyle.Flat;
            pointerCheck.Checked = true;
            pointerCheck.AutoSize = false;
            pointerCheck.Location = new Point(28, 174);
            pointerCheck.Size = new Size(404, 36);
            pointerCheck.Visible = !uninstallMode;

            statusLabel = new Label();
            statusLabel.Font = new Font("Courier New", 8.5f, FontStyle.Regular);
            statusLabel.ForeColor = Muted;
            statusLabel.BackColor = Bg;
            statusLabel.Location = new Point(28, 216);
            statusLabel.Size = new Size(404, 18);
            statusLabel.Text = uninstallMode ? "Your previous settings are restored on uninstall." : "All cursor files are bundled in this setup.";

            primaryButton = MakeButton(uninstallMode ? "UNINSTALL" : "INSTALL", true);
            primaryButton.Location = new Point(278, 250);
            primaryButton.Size = new Size(154, 38);
            primaryButton.Click += OnPrimaryClick;

            cancelButton = MakeButton("CANCEL", false);
            cancelButton.Location = new Point(166, 250);
            cancelButton.Size = new Size(100, 38);
            cancelButton.Click += delegate { Close(); };

            Controls.Add(titleLabel);
            Controls.Add(subLabel);
            Controls.Add(divider);
            Controls.Add(bodyLabel);
            Controls.Add(pointerCheck);
            Controls.Add(statusLabel);
            Controls.Add(primaryButton);
            Controls.Add(cancelButton);

            AcceptButton = primaryButton;
            CancelButton = cancelButton;
        }

        private static Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.Font = new Font("Courier New", 9.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            b.BackColor = primary ? Color.FromArgb(245, 245, 245) : Bg;
            b.ForeColor = primary ? Color.FromArgb(11, 11, 11) : Ink;
            b.FlatAppearance.BorderColor = primary ? Color.FromArgb(245, 245, 245) : Line;
            b.FlatAppearance.MouseOverBackColor = primary ? Color.White : PanelBg;
            b.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(224, 224, 224) : Color.FromArgb(28, 28, 28);
            return b;
        }

        private void OnPrimaryClick(object sender, EventArgs e)
        {
            if (done)
            {
                Close();
                return;
            }

            primaryButton.Enabled = false;
            cancelButton.Enabled = false;
            pointerCheck.Enabled = false;
            statusLabel.Text = uninstallMode ? "Removing..." : "Installing...";
            statusLabel.ForeColor = Soft;
            Refresh();

            string err = uninstallMode ? Program.Uninstall() : Program.Install(pointerCheck.Checked);
            if (err != null)
            {
                statusLabel.Text = "Failed. " + err;
                statusLabel.ForeColor = Ink;
                primaryButton.Enabled = true;
                cancelButton.Enabled = true;
                pointerCheck.Enabled = true;
                return;
            }

            done = true;
            titleLabel.Text = uninstallMode ? "REMOVED" : "INSTALLED";
            bodyLabel.Text = uninstallMode
                ? "The cursor pack was removed and your previous cursor and pointer settings were restored."
                : "Night Diamond White is installed and active. It stays the same after every reboot.";
            pointerCheck.Visible = false;
            statusLabel.Text = "You can close this window and use your mouse.";
            statusLabel.ForeColor = Muted;
            primaryButton.Text = "CLOSE";
            primaryButton.Enabled = true;
            cancelButton.Visible = false;
            CancelButton = primaryButton;
            AcceptButton = primaryButton;
            primaryButton.Focus();
        }
    }
}
