// MyRig XR - installer and uninstaller, one file with everything inside (embedded resources).
// Does the same as install.ps1 / uninstall.ps1, plus a Start menu shortcut and an entry in
// Settings > Apps. Files go to the user's own folder, so administrator permission is asked only
// to list the layer for all users (HKLM), and only when it is not listed yet.
//   MyRigXR-Setup.exe              install or update
//   MyRigXR-Setup.exe /uninstall   remove (settings are kept)
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace XRWindowPanels
{
    // Same rule as the app: English, Portuguese when Windows is set to Portuguese.
    static class L
    {
        static readonly bool Pt = Detect();
        static bool Detect()
        {
            string lang = Environment.GetEnvironmentVariable("XRWP_LANG");
            if (string.IsNullOrEmpty(lang)) lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return lang.StartsWith("pt", StringComparison.OrdinalIgnoreCase);
        }
        public static string T(string en, string pt) { return Pt ? pt : en; }
    }

    // A problem with a message made for the user.
    class SetupException : Exception { public SetupException(string message) : base(message) { } }

    static class Installer
    {
        const string LayersKey = @"SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MyRigXR";
        const string AppExe = "XRWindowPanelsControl.exe", LayerDll = "XRWindowPanels.dll", LayerManifest = "XR_APILAYER_NOVENDOR_window_panels.json";
        const string Uninstaller = "MyRigXR-Uninstall.exe", Shortcut = "MyRig XR.lnk", OldShortcut = "XR Window Panels.lnk";
        static readonly string[] Files = { LayerDll, LayerManifest, AppExe, "Microsoft.Web.WebView2.Core.dll", "WebView2Loader.dll", "capture_test.exe" };

        // Internal names are still the ones from before the app was renamed, so updates happen in place.
        public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XRWindowPanels");
        static readonly string Desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        static readonly string StartMenu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        static string Bin { get { return Path.Combine(Root, "bin"); } }
        static string Manifest { get { return Path.Combine(Bin, LayerManifest); } }
        public static string App { get { return Path.Combine(Bin, AppExe); } }

        // Version installed now, null when none.
        public static string InstalledVersion()
        {
            try { return File.Exists(App) ? new Version(FileVersionInfo.GetVersionInfo(App).FileVersion).ToString(3) : null; }
            catch (Exception) { return "?"; }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetFinalPathNameByHandle(SafeFileHandle file, StringBuilder path, uint size, uint flags);

        // Started by a packaged (MSIX) app, Windows sends our files to a private copy inside
        // AppData\Local\Packages that games can't see. A test file tells where they really go.
        static void CheckNotPackaged()
        {
            var real = new StringBuilder(1024);
            string test = Path.Combine(Path.GetDirectoryName(Root), "MyRigXR-" + Guid.NewGuid().ToString("N") + ".tmp");
            using (var f = new FileStream(test, FileMode.CreateNew, FileAccess.Write, FileShare.None, 16, FileOptions.DeleteOnClose))
                GetFinalPathNameByHandle(f.SafeFileHandle, real, (uint)real.Capacity, 0);
            if (real.ToString().IndexOf(@"\AppData\Local\Packages\", StringComparison.OrdinalIgnoreCase) < 0) return;
            throw new SetupException(L.T("This installer was opened from inside another app, and Windows would keep the files where games can't see them. Open it from File Explorer instead.",
                                         "Este instalador foi aberto por dentro de outro app, e o Windows guardaria os arquivos onde os jogos não enxergam. Abra o instalador pelo Explorador de Arquivos."));
        }

        static void CloseApp()
        {
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(AppExe)))
                using (p)
                {
                    try
                    {
                        if (!string.Equals(p.MainModule.FileName, App, StringComparison.OrdinalIgnoreCase)) continue;
                        p.CloseMainWindow();
                        if (!p.WaitForExit(3000)) { p.Kill(); p.WaitForExit(3000); }  // in the tray it has no window to close
                    }
                    catch (Win32Exception) { }
                    catch (InvalidOperationException) { }  // already gone
                }
        }

        // A running VR game keeps the layer loaded.
        static void CheckNoGame()
        {
            string dll = Path.Combine(Bin, LayerDll);
            if (!File.Exists(dll)) return;
            try { using (File.Open(dll, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } }
            catch (IOException)
            {
                throw new SetupException(L.T("A VR game is using MyRig XR. Close the game (and DesktopXR, if it is open) and try again.",
                                             "Um jogo VR está usando o MyRig XR. Feche o jogo (e o DesktopXR, se estiver aberto) e tente de novo."));
            }
        }

        static bool Registered(bool on)
        {
            using (var k = Registry.LocalMachine.OpenSubKey(LayersKey))
            {
                object v = k != null ? k.GetValue(Manifest) : null;
                return on ? v is int && (int)v == 0 : v != null;
            }
        }

        // The part that needs administrator permission, in a second copy of this program.
        static void Elevate(string verb)
        {
            var psi = new ProcessStartInfo(Application.ExecutablePath, verb + " \"" + Manifest + "\"") { UseShellExecute = true, Verb = "runas" };
            try
            {
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit();
                    if (p.ExitCode == 0) return;
                }
            }
            catch (Win32Exception e)
            {
                if (e.NativeErrorCode != 1223) throw;  // ERROR_CANCELLED: "No" in the Windows prompt
                throw new SetupException(L.T("Windows needs your permission to make the layer available to every game. Nothing was changed. Try again and choose Yes.",
                                             "O Windows precisa da sua permissão para liberar a camada para todos os jogos. Nada foi alterado. Tente de novo e escolha Sim."));
            }
            throw new SetupException(L.T("Windows did not let the installer change the list of OpenXR layers.", "O Windows não deixou o instalador alterar a lista de camadas OpenXR."));
        }

        // Runs elevated. Only touches the entry of our own manifest.
        public static int Elevated(string verb, string manifest)
        {
            if (!string.Equals(Path.GetFileName(manifest), LayerManifest, StringComparison.OrdinalIgnoreCase)) return 2;
            try
            {
                using (var k = Registry.LocalMachine.CreateSubKey(LayersKey))
                    if (verb == "/register") k.SetValue(manifest, 0, RegistryValueKind.DWord);
                    else k.DeleteValue(manifest, false);
                return 0;
            }
            catch (Exception) { return 1; }
        }

        public static void Install(bool desktopShortcut)
        {
            CheckNotPackaged();
            CheckNoGame();
            if (!Registered(true)) Elevate("/register");
            CloseApp();
            Directory.CreateDirectory(Bin);
            foreach (string f in Files) Extract(f, Path.Combine(Bin, f));

            // Listed for the user as well, the layer would load twice.
            using (var k = Registry.CurrentUser.OpenSubKey(LayersKey, true))
                if (k != null) k.DeleteValue(Manifest, false);

            if (desktopShortcut) CreateShortcut(Path.Combine(Desktop, Shortcut));
            File.Delete(Path.Combine(Desktop, OldShortcut));
            CreateShortcut(Path.Combine(StartMenu, Shortcut));

            string un = Path.Combine(Root, Uninstaller);
            if (!string.Equals(un, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) File.Copy(Application.ExecutablePath, un, true);
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", "MyRig XR");
                k.SetValue("DisplayVersion", AppVersion.Text);
                k.SetValue("Publisher", "felipemscarelli-blip");
                k.SetValue("DisplayIcon", App);
                k.SetValue("InstallLocation", Bin);
                k.SetValue("UninstallString", "\"" + un + "\" /uninstall");
                k.SetValue("URLInfoAbout", "https://github.com/felipemscarelli-blip/myrig-xr");
                k.SetValue("EstimatedSize", (int)(new FileInfo(un).Length * 2 / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        public static void Uninstall()
        {
            CheckNotPackaged();
            CheckNoGame();
            if (Registered(false)) Elevate("/unregister");
            CloseApp();
            using (var k = Registry.CurrentUser.OpenSubKey(LayersKey, true))
                if (k != null) k.DeleteValue(Manifest, false);
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null) k.DeleteValue("XRWindowPanels", false);
            foreach (string f in Files) File.Delete(Path.Combine(Bin, f));
            if (Directory.Exists(Bin) && Directory.GetFileSystemEntries(Bin).Length == 0) Directory.Delete(Bin);
            File.Delete(Path.Combine(Desktop, Shortcut));
            File.Delete(Path.Combine(Desktop, OldShortcut));
            File.Delete(Path.Combine(StartMenu, Shortcut));
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        }

        // A program can't delete itself while it runs: cmd does it a moment after we close.
        public static void DeleteSelfLater()
        {
            string un = Path.Combine(Root, Uninstaller);
            if (!string.Equals(un, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(un); } catch (Exception) { } return; }
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + un + "\"")
                          { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }

        // Written next to the target and swapped in, so a failure never leaves half a file.
        static void Extract(string name, string target)
        {
            string tmp = target + ".new";
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new SetupException(L.T("The installer is incomplete. Download it again.", "O instalador está incompleto. Baixe de novo."));
                using (var f = File.Create(tmp)) s.CopyTo(f);
            }
            for (int i = 0; ; i++)
            {
                try { File.Delete(target); break; }
                catch (UnauthorizedAccessException) { if (i == 20) throw; }  // the app we just closed may take a moment to let go
                catch (IOException) { if (i == 20) throw; }
                Thread.Sleep(150);
            }
            File.Move(tmp, target);
        }

        static void CreateShortcut(string path)
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(type);
            object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
            Action<string, object> set = delegate (string n, object v) { link.GetType().InvokeMember(n, BindingFlags.SetProperty, null, link, new[] { v }); };
            set("TargetPath", App);
            set("WorkingDirectory", Bin);
            set("Description", L.T("Windows, web pages and cameras inside VR", "Janelas, páginas web e câmeras dentro do VR"));
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }
    }

    class SetupForm : ThemedForm
    {
        readonly bool _remove;
        readonly HeroCard _card = new HeroCard();
        readonly Label _text;
        readonly Toggle _desktop, _open;
        readonly RoundButton _go, _close;
        bool _busy, _done;

        public SetupForm(bool remove)
        {
            _remove = remove;
            Text = remove ? L.T("Uninstall MyRig XR", "Desinstalar o MyRig XR") : L.T("Install MyRig XR", "Instalar o MyRig XR");
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 330);

            _card.SetBounds(16, 16, 528, 96);
            var logo = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
            using (var big = new Icon(Icon, 64, 64)) logo.Image = big.ToBitmap();
            logo.SetBounds(18, 18, 60, 60);
            var name = new Label { Text = "MyRig XR", Font = new Font(Theme.DisplayFont, 20f, FontStyle.Bold), AutoSize = false };
            name.SetBounds(90, 20, 220, 36);
            var version = new Label { Text = "v" + AppVersion.Text, ForeColor = Theme.Muted, AutoSize = false };
            version.SetBounds(93, 58, 200, 20);
            _card.Controls.AddRange(new Control[] { logo, name, version });

            _text = new Label { AutoSize = false };
            _text.SetBounds(17, 126, 526, 74);
            _desktop = new Toggle { Text = L.T("Shortcut on the desktop", "Atalho na área de trabalho"), Checked = true, Visible = !remove };
            _desktop.SetBounds(18, 208, 400, 24);
            _open = new Toggle { Text = L.T("Open MyRig XR when it finishes", "Abrir o MyRig XR ao terminar"), Checked = true, Visible = !remove };
            _open.SetBounds(18, 238, 400, 24);
            _go = new RoundButton { Style = ButtonStyle.Accent };
            _go.SetBounds(280, 280, 150, 34);
            _go.Click += delegate { if (_done) Close(); else Run(); };
            _close = new RoundButton { Text = L.T("Cancel", "Cancelar") };
            _close.SetBounds(438, 280, 106, 34);
            _close.Click += delegate { Close(); };
            Controls.AddRange(new Control[] { _card, _text, _desktop, _open, _go, _close });
            AcceptButton = _go;
            CancelButton = _close;

            string old = Installer.InstalledVersion();
            if (remove)
            {
                _go.Text = L.T("Uninstall", "Desinstalar");
                _text.Text = L.T("Removes the app, the shortcuts and the OpenXR layer. Your profiles, panels and settings are kept in case you install it again.",
                                 "Remove o app, os atalhos e a camada OpenXR. Seus perfis, painéis e ajustes ficam guardados, caso você instale de novo.");
            }
            else if (old != null)
            {
                _go.Text = old == AppVersion.Text ? L.T("Reinstall", "Reinstalar") : L.T("Update", "Atualizar");
                _text.Text = string.Format(L.T("Version {0} is installed. Your profiles, panels and settings are kept.\nClose the VR game before you continue.",
                                               "A versão {0} está instalada. Seus perfis, painéis e ajustes são mantidos.\nFeche o jogo VR antes de continuar."), old);
            }
            else
            {
                _go.Text = L.T("Install", "Instalar");
                _text.Text = L.T("Shows windows, web pages and cameras inside your VR games.\nWindows will ask for permission once, to make the layer available to every game.",
                                 "Mostra janelas, páginas web e câmeras dentro dos seus jogos VR.\nO Windows vai pedir permissão uma vez, para liberar a camada para todos os jogos.");
            }
        }

        void Run()
        {
            if (_busy) return;
            _busy = true;
            _go.Enabled = _close.Enabled = _desktop.Enabled = _open.Enabled = false;
            _text.ForeColor = Theme.Fg;
            _text.Text = _remove ? L.T("Removing…", "Removendo…") : L.T("Installing…", "Instalando…");
            bool desktop = _desktop.Checked;
            var t = new Thread(delegate ()
            {
                string error = null;
                try { if (_remove) Installer.Uninstall(); else Installer.Install(desktop); }
                catch (SetupException e) { error = e.Message; }
                catch (Exception e) { error = L.T("It didn't work: ", "Não deu certo: ") + e.Message; }
                BeginInvoke((MethodInvoker)delegate { Finish(error); });
            });
            t.SetApartmentState(ApartmentState.STA);  // shortcuts are made through COM
            t.IsBackground = true;
            t.Start();
        }

        void Finish(string error)
        {
            _busy = false;
            _go.Enabled = _close.Enabled = _desktop.Enabled = _open.Enabled = true;
            if (error != null)
            {
                _text.ForeColor = Theme.Danger;
                _text.Text = error;
                _go.Text = L.T("Try again", "Tentar de novo");
                return;
            }
            _done = true;
            _desktop.Visible = _open.Visible = _close.Visible = false;
            _go.Left = _close.Right - _go.Width;
            _go.Text = L.T("Close", "Fechar");
            if (_remove)
            {
                _text.Text = L.T("MyRig XR was removed. Your settings are still in:\n", "O MyRig XR foi removido. Seus ajustes continuam em:\n") + Installer.Root;
                return;
            }
            _card.Live = true;
            _text.ForeColor = Theme.Ok;
            _text.Text = L.T("All set. Open your VR game: the panels show up on their own.", "Tudo pronto. Abra seu jogo VR: os painéis aparecem sozinhos.");
            if (_open.Checked) try { Process.Start(Installer.App); } catch (Exception) { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy) e.Cancel = true;  // never halfway
            base.OnFormClosing(e);
            if (!e.Cancel && _done && _remove) Installer.DeleteSelfLater();
        }
    }

    static class SetupProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && (args[0] == "/register" || args[0] == "/unregister")) return Installer.Elevated(args[0], args[1]);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(args.Length > 0 && args[0] == "/uninstall"));
            return 0;
        }
    }
}
