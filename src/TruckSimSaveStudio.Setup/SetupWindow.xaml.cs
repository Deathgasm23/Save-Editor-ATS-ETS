using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;

namespace TruckSimSaveStudio.Setup
{
    public partial class SetupWindow : Window
    {
        private const string AppExe = "TruckSimSaveStudio.Desktop.exe";
        private static readonly bool Romanian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ro";

        private readonly bool _installed;
        private string _folder;
        private bool _busy;

        public SetupWindow(string? folder)
        {
            InitializeComponent();
            var version = typeof(SetupWindow).Assembly.GetName().Version!.ToString(3);
            var existing = InstalledFolder();
            _installed = existing != null;
            _folder = folder ?? existing ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Program.Metadata("DirName"));

            Subtitle.Text = T("Version ", "Versiunea ") + version;
            FolderLabel.Text = T("Installs to", "Se instalează în");
            FolderText.Text = _folder;
            FolderText.ToolTip = _folder;
            BrowseButton.Content = T("Change", "Schimbă");
            DesktopBox.Content = T("Put a shortcut on the desktop", "Pune o scurtătură pe desktop");
            InstallButton.Content = _installed ? T("Update", "Actualizează") : T("Install", "Instalează");
            BusyText.Text = T("Installing…", "Se instalează…");
            DoneText.Text = T("All done. Close the game before you save changes.", "Gata. Închide jocul înainte să salvezi modificări.");
            OpenButton.Content = T("Open the application", "Deschide aplicația");
            AutomationProperties.SetName(MinimizeButton, T("Minimize", "Minimizează"));
            AutomationProperties.SetName(CloseButton, T("Close", "Închide"));
            AutomationProperties.SetName(Progress, BusyText.Text);
            // An update keeps the choice made earlier.
            DesktopBox.IsChecked = !_installed || File.Exists(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Program.Metadata("AppName") + ".lnk"));
        }

        private static string T(string english, string romanian) => Romanian ? romanian : english;

        private static string? InstalledFolder()
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{" + Program.Metadata("AppId") + "}_is1");
            var folder = (key?.GetValue("InstallLocation") as string)?.TrimEnd('\\');
            return folder != null && File.Exists(Path.Combine(folder, AppExe)) ? folder : null;
        }

        // Replacing a running editor could lose changes that are not saved yet, so the person closes it.
        private bool IsRunning()
        {
            var target = Path.Combine(_folder, AppExe);
            return Process.GetProcessesByName(Path.GetFileNameWithoutExtension(AppExe)).Any(p =>
            {
                try { return string.Equals(p.MainModule!.FileName, target, StringComparison.OrdinalIgnoreCase); }
                catch (Win32Exception) { return false; }
                catch (InvalidOperationException) { return false; }
            });
        }

        private async void Install(object sender, RoutedEventArgs e)
        {
            if (IsRunning())
            {
                Fail(T("TruckSim Save Studio is open. Save your work, close it and try again.",
                    "TruckSim Save Studio este deschis. Salvează ce ai lucrat, închide-l și încearcă din nou."));
                return;
            }
            Busy(true);
            var log = Path.Combine(Path.GetTempPath(), "TruckSimSaveStudio-setup.log");
            try
            {
                using var engine = new Engine();
                var progress = Path.Combine(engine.Folder, "progress.txt");
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
                timer.Tick += (_, __) => Show(progress);
                using var process = engine.Start(SetupLogic.InstallArguments(_folder, DesktopBox.IsChecked == true, progress, log));
                timer.Start();
                await Task.Run(process.WaitForExit);
                timer.Stop();
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(T("The installation did not finish. Details: ",
                        "Instalarea nu s-a terminat. Detalii: ") + log);
                Busy(false);
                ReadyPanel.Visibility = Visibility.Collapsed;
                DonePanel.Visibility = Visibility.Visible;
                OpenButton.IsDefault = true;
                OpenButton.Focus();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                || error is Win32Exception || error is InvalidOperationException)
            {
                Busy(false);
                Fail(error.Message);
            }
        }

        private void Show(string file)
        {
            try
            {
                using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (int.TryParse(new StreamReader(stream).ReadToEnd(), out var percent))
                {
                    Progress.Value = percent;
                    Percent.Text = percent + "%";
                }
            }
            catch (IOException) { } // not written yet, or being written right now
        }

        private void Busy(bool busy)
        {
            _busy = busy;
            CloseButton.IsEnabled = !busy;
            ReadyPanel.Visibility = busy ? Visibility.Collapsed : Visibility.Visible;
            BusyPanel.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            Message.Visibility = Visibility.Collapsed;
        }

        private void Fail(string text)
        {
            Message.Text = text;
            Message.Visibility = Visibility.Visible;
        }

        private void Browse(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = _folder };
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
                return;
            // A folder that already has other things in it gets a subfolder, so uninstalling removes only our files.
            var chosen = dialog.SelectedPath;
            _folder = File.Exists(Path.Combine(chosen, AppExe)) || !Directory.EnumerateFileSystemEntries(chosen).Any()
                ? chosen
                : Path.Combine(chosen, Program.Metadata("DirName"));
            FolderText.Text = _folder;
            FolderText.ToolTip = _folder;
        }

        private void Open(object sender, RoutedEventArgs e)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(_folder, AppExe)) { UseShellExecute = true, WorkingDirectory = _folder });
            Close();
        }

        private void Drag(object sender, MouseButtonEventArgs e) => DragMove();

        private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void CloseWindow(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = _busy; // closing half way would leave a broken installation
            base.OnClosing(e);
        }
    }
}
