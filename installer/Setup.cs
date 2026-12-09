using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace ArkeListarySetup
{
    /// <summary>
    /// A single-file installer for the Arke plugin for Listary.
    ///
    /// The plugin files are embedded in this executable, so there is nothing to extract and
    /// nothing for the user to copy by hand. Written for C# 5 (the compiler that ships with
    /// .NET Framework 4.8), so no string interpolation, no null-conditional operator.
    /// </summary>
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        private const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        private static void Main(string[] args)
        {
            // /install and /uninstall run without any dialog, for scripted or batch deployment.
            // With no arguments the window is shown, which is what a double-click does.
            bool silent = false;
            bool uninstall = false;

            foreach (string arg in args)
            {
                string a = arg.TrimStart('-', '/').ToLowerInvariant();
                if (a == "install" || a == "s" || a == "silent")
                {
                    silent = true;
                }
                else if (a == "uninstall" || a == "u")
                {
                    silent = true;
                    uninstall = true;
                }
            }

            if (silent)
            {
                // Built as a Windows application so a double-click never flashes a console
                // window; attach to the caller's console when one exists.
                AttachConsole(ATTACH_PARENT_PROCESS);
                Environment.ExitCode = RunSilent(uninstall, args);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }

        /// <summary>
        /// Installs or uninstalls without showing a window. Returns the process exit code:
        /// 0 on success, 1 on failure, 3 when administrator rights are required.
        /// </summary>
        private static int RunSilent(bool uninstall, string[] args)
        {
            try
            {
                string listaryDir = SetupLogic.FindListary();
                if (listaryDir == null)
                {
                    Console.Error.WriteLine("Listary not found.");
                    return 1;
                }

                // Elevation is not attempted automatically here: in a script an unexpected UAC
                // prompt is worse than a clear failure.
                if (SetupLogic.NeedsElevation(listaryDir))
                {
                    Console.Error.WriteLine(
                        "Administrator rights are required to write to " +
                        Path.Combine(listaryDir, "FileAppPlugins") + ".");
                    Console.Error.WriteLine(
                        "Right-click this executable and choose 'Run as administrator', " +
                        "or run it from an elevated prompt.");
                    return 3;
                }

                if (uninstall)
                {
                    SetupLogic.Uninstall(listaryDir, delegate(string m) { Console.WriteLine(m); });
                }
                else
                {
                    SetupLogic.Install(listaryDir, delegate(string m) { Console.WriteLine(m); });
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Failed: " + ex.Message);
                return 1;
            }
        }
    }

    /// <summary>
    /// The install and uninstall steps, shared by the window and by the silent mode.
    /// </summary>
    internal static class SetupLogic
    {
        internal delegate void Logger(string message);

        internal static readonly string[] PayloadFiles = new string[]
        {
            "Icon.png",
            "Listary.FileAppPlugin.Arke.dll",
            "Listary.FileAppPlugin.Arke.dll.config",
            "Listary.FileAppPlugin.dll",
            "ListaryPluginManifest.json",
            "Microsoft.Extensions.Logging.Abstractions.dll"
        };

        private const string ResourcePrefix = "ArkeListarySetup.payload.";

        internal static string Install(string listaryDir, Logger log)
        {
            log("Listary 位置：" + listaryDir);

            string pluginsDir = Path.Combine(listaryDir, "FileAppPlugins");
            if (!Directory.Exists(pluginsDir))
            {
                throw new InvalidOperationException("Listary 插件目录不存在：" + pluginsDir);
            }

            string target = Path.Combine(pluginsDir, "Arke");

            StopListary();
            log("已停止 Listary。");

            if (Directory.Exists(target))
            {
                Directory.Delete(target, true);
                log("已清除旧版本。");
            }
            Directory.CreateDirectory(target);

            // The manifest is written from bytes that already carry the UTF-8 BOM, so it comes
            // out exactly like the official plugins' manifests.
            foreach (string name in PayloadFiles)
            {
                byte[] data = ReadResource(name);
                if (data == null)
                {
                    throw new InvalidOperationException("安装包缺少文件：" + name);
                }
                File.WriteAllBytes(Path.Combine(target, name), data);
                log("  已写入 " + name + " (" + data.Length + " 字节)");
            }

            StartListary(listaryDir);
            log("已重新启动 Listary。");
            return target;
        }

        internal static bool Uninstall(string listaryDir, Logger log)
        {
            string target = Path.Combine(listaryDir, "FileAppPlugins", "Arke");
            if (!Directory.Exists(target))
            {
                log("插件未安装，无需卸载。");
                return false;
            }

            StopListary();
            Directory.Delete(target, true);
            log("已删除 " + target);
            StartListary(listaryDir);
            log("已重新启动 Listary。");
            return true;
        }

        private static byte[] ReadResource(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream(ResourcePrefix + name))
            {
                if (stream == null)
                {
                    return null;
                }

                using (MemoryStream buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return buffer.ToArray();
                }
            }
        }

        internal static string FindListary()
        {
            string[] candidates = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Listary"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Listary"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "Listary")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(Path.Combine(candidate, "Listary.exe")))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void StopListary()
        {
            string[] names = new string[] { "Listary", "ListaryHookHost32", "ListaryHookHost64" };
            foreach (string name in names)
            {
                try
                {
                    Process[] processes = Process.GetProcessesByName(name);
                    foreach (Process process in processes)
                    {
                        try
                        {
                            process.Kill();
                            process.WaitForExit(5000);
                        }
                        catch (Exception)
                        {
                            // Already gone, or not ours to stop.
                        }
                        finally
                        {
                            process.Dispose();
                        }
                    }
                }
                catch (Exception)
                {
                    // No such process.
                }
            }

            System.Threading.Thread.Sleep(2000);
        }

        private static void StartListary(string listaryDir)
        {
            string exe = Path.Combine(listaryDir, "Listary.exe");
            if (!File.Exists(exe))
            {
                return;
            }

            // Launch through explorer.exe so Listary comes back at the shell's normal integrity
            // level. Started directly from this elevated installer it would inherit administrator
            // rights, and an elevated Listary cannot accept drag-and-drop from ordinary Explorer
            // windows. explorer.exe is the shell, so it is already unelevated.
            try
            {
                ProcessStartInfo viaShell = new ProcessStartInfo("explorer.exe", "\"" + exe + "\"");
                viaShell.UseShellExecute = true;
                Process.Start(viaShell);
                return;
            }
            catch (Exception)
            {
                // No shell available (rare); fall through to a direct start.
            }

            try
            {
                ProcessStartInfo direct = new ProcessStartInfo(exe);
                direct.UseShellExecute = false;
                direct.CreateNoWindow = true;
                Process.Start(direct);
            }
            catch (Exception)
            {
                // The user can start Listary by hand.
            }
        }

        /// <summary>True when this process runs with administrator rights.</summary>
        internal static bool IsAdministrator()
        {
            try
            {
                WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// True when a file can actually be created in the folder. Used instead of assuming that
        /// administrator rights are always needed: a per-user Listary install under
        /// %LOCALAPPDATA% is writable without elevation, and demanding it there would be needless
        /// friction.
        /// </summary>
        internal static bool CanWriteTo(string directory)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return false;
            }

            string probe = Path.Combine(directory,
                ".arke-write-test-" + Guid.NewGuid().ToString("N"));

            try
            {
                using (FileStream stream = new FileStream(
                    probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(0);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(probe))
                    {
                        File.Delete(probe);
                    }
                }
                catch (Exception)
                {
                    // The probe is harmless if it survives; it is cleaned up on the next install.
                }
            }
        }

        /// <summary>
        /// True when the install or uninstall cannot go ahead without elevation: not an
        /// administrator, and the plugin folder is not writable as it stands.
        /// </summary>
        internal static bool NeedsElevation(string listaryDir)
        {
            if (IsAdministrator())
            {
                return false;
            }

            if (string.IsNullOrEmpty(listaryDir))
            {
                return false;
            }

            string pluginsDir = Path.Combine(listaryDir, "FileAppPlugins");

            // The Arke folder itself may not exist yet; test the parent when it does not.
            string target = Path.Combine(pluginsDir, "Arke");
            return !CanWriteTo(Directory.Exists(target) ? target : pluginsDir);
        }

        /// <summary>
        /// Restarts this executable with administrator rights. Returns false when the user
        /// declines the UAC prompt or the restart cannot be started.
        /// </summary>
        internal static bool RelaunchElevated(string[] args)
        {
            try
            {
                string self = Assembly.GetExecutingAssembly().Location;

                ProcessStartInfo startInfo = new ProcessStartInfo(self);
                startInfo.UseShellExecute = true;   // required for the runas verb
                startInfo.Verb = "runas";

                if (args != null && args.Length > 0)
                {
                    startInfo.Arguments = string.Join(" ", args);
                }

                Process.Start(startInfo);
                return true;
            }
            catch (Exception)
            {
                // The user cancelled the prompt, or elevation is not available.
                return false;
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly Label _statusLabel;
        private readonly TextBox _logBox;
        private readonly Button _installButton;
        private readonly Button _uninstallButton;
        private readonly Button _closeButton;

        public SetupForm()
        {
            Text = "Arke 插件安装程序 for Listary";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(560, 400);

            Label title = new Label();
            title.Text = "Arke 插件 for Listary";
            title.Font = new Font("Microsoft YaHei", 14F, FontStyle.Bold);
            title.Location = new Point(20, 18);
            title.Size = new Size(520, 28);
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "让 Listary 识别 Arke 打开的文件夹，在另存为/打开对话框中按 Ctrl+G 快速跳转。";
            subtitle.Location = new Point(20, 50);
            subtitle.Size = new Size(520, 20);
            Controls.Add(subtitle);

            _statusLabel = new Label();
            _statusLabel.Text = "准备就绪。";
            _statusLabel.Location = new Point(20, 78);
            _statusLabel.Size = new Size(520, 20);
            Controls.Add(_statusLabel);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Location = new Point(20, 104);
            _logBox.Size = new Size(520, 216);
            _logBox.Font = new Font("Consolas", 9F);
            Controls.Add(_logBox);

            _installButton = new Button();
            _installButton.Text = "安装";
            _installButton.Location = new Point(20, 336);
            _installButton.Size = new Size(110, 36);
            _installButton.Click += OnInstallClick;
            Controls.Add(_installButton);

            _uninstallButton = new Button();
            _uninstallButton.Text = "卸载";
            _uninstallButton.Location = new Point(140, 336);
            _uninstallButton.Size = new Size(110, 36);
            _uninstallButton.Click += OnUninstallClick;
            Controls.Add(_uninstallButton);

            _closeButton = new Button();
            _closeButton.Text = "关闭";
            _closeButton.Location = new Point(430, 336);
            _closeButton.Size = new Size(110, 36);
            _closeButton.Click += delegate { Close(); };
            Controls.Add(_closeButton);

            AcceptButton = _installButton;

            Log("需要先安装好 Listary 和 Arke。");
            Log("安装后需在 Listary 选项里勾选一次 Arke（见安装完成提示）。");
        }

        /// <summary>
        /// Runs the privilege check once the window is on screen, so the prompt appears on top of
        /// a visible window rather than before it.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            CheckPrivileges();
        }

        /// <summary>
        /// Warns when the plugin folder cannot be written without elevation, and offers to
        /// restart elevated. A per-user Listary install needs no elevation, so the check is
        /// whether the folder is actually writable, not whether the user is an administrator.
        /// </summary>
        private void CheckPrivileges()
        {
            string listaryDir = SetupLogic.FindListary();
            if (listaryDir == null)
            {
                return;
            }

            if (SetupLogic.IsAdministrator())
            {
                Log("已以管理员身份运行。");
                return;
            }

            if (!SetupLogic.NeedsElevation(listaryDir))
            {
                Log("当前权限可以写入插件目录，无需管理员身份。");
                return;
            }

            // The folder needs administrator rights and we do not have them.
            _installButton.Enabled = false;
            _uninstallButton.Enabled = false;
            _statusLabel.Text = "需要管理员权限。";
            _statusLabel.ForeColor = Color.Firebrick;

            Log("插件目录需要管理员权限才能写入：");
            Log("  " + Path.Combine(listaryDir, "FileAppPlugins"));
            Log("请右键本程序 → 以管理员身份运行，或点下面的按钮。");

            DialogResult answer = MessageBox.Show(this,
                "需要管理员权限\n\n" +
                "插件要装到 Listary 的安装目录：\n" +
                Path.Combine(listaryDir, "FileAppPlugins") + "\n\n" +
                "当前不是管理员身份，无法写入该目录。\n\n" +
                "· 点「是」：以管理员身份重新启动本程序（会弹出系统授权窗口）\n" +
                "· 点「否」：关闭本窗口，稍后右键本程序 →「以管理员身份运行」",
                "需要管理员权限",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (answer == DialogResult.Yes)
            {
                if (SetupLogic.RelaunchElevated(null))
                {
                    Close();
                    return;
                }

                MessageBox.Show(this,
                    "没有获得管理员权限。\n\n" +
                    "请右键本程序 →「以管理员身份运行」，再执行安装。",
                    "需要管理员权限",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void Log(string message)
        {
            _logBox.AppendText(message + Environment.NewLine);
        }

        private void SetBusy(bool busy)
        {
            _installButton.Enabled = !busy;
            _uninstallButton.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                Install();
            }
            catch (Exception ex)
            {
                Log("错误：" + ex.Message);
                MessageBox.Show(this, "安装失败：" + ex.Message, "Arke 插件安装程序",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                Uninstall();
            }
            catch (Exception ex)
            {
                Log("错误：" + ex.Message);
                MessageBox.Show(this, "卸载失败：" + ex.Message, "Arke 插件安装程序",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ---- install ---------------------------------------------------------

        private void Install()
        {
            string listaryDir = SetupLogic.FindListary();
            if (listaryDir == null)
            {
                Log("未找到 Listary。");
                MessageBox.Show(this,
                    "没有找到 Listary。\n\n请先安装 Listary，或把它装到默认位置后重试。",
                    "Arke 插件安装程序", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetupLogic.Install(listaryDir, Log);

            _statusLabel.Text = "安装完成。";
            MessageBox.Show(this,
                "安装完成！\n\n" +
                "还需要做一步：\n" +
                "1. 右键 Listary 托盘图标 → 选项 → 第三方集成\n" +
                "2. 勾选 “Arke” → 确定\n" +
                "3. 右键托盘图标 → 退出，再重新启动 Listary\n\n" +
                "验证：用 Arke 打开一个文件夹，然后在任意软件里点「另存为」，\n" +
                "对话框下方应出现该文件夹（显示为 文件夹名 (Arke)），按 Ctrl+G 可直接跳转。\n" +
                "已实测可用：记事本、WPS 文字。",
                "安装完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---- uninstall -------------------------------------------------------

        private void Uninstall()
        {
            string listaryDir = SetupLogic.FindListary();
            if (listaryDir == null)
            {
                MessageBox.Show(this, "没有找到 Listary。", "Arke 插件安装程序",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!SetupLogic.Uninstall(listaryDir, Log))
            {
                _statusLabel.Text = "插件未安装。";
                return;
            }

            _statusLabel.Text = "卸载完成。";
            MessageBox.Show(this,
                "卸载完成。\n\nArke 本身未受影响，Listary 重启后选项里的 Arke 条目会消失。",
                "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
