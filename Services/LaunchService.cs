using RebornAppManager.Models;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Forms;
namespace RebornAppManager.Services
{
    public static class LaunchService
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CommandLineToArgvW(string cmdline, out int argc);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr hMem);
        public static void Open(InstalledApp app)
        {
            string shortcut = FindShortcut(app.Name);
            if (!String.IsNullOrEmpty(shortcut)) { Process.Start(shortcut); return; }
            string iconExe = ExtractExecutable(app.DisplayIcon);
            if (!String.IsNullOrEmpty(iconExe) && File.Exists(iconExe)) { Process.Start(iconExe); return; }
            if (!String.IsNullOrWhiteSpace(app.InstallLocation) && Directory.Exists(app.InstallLocation))
            { Process.Start("explorer.exe", "\"" + app.InstallLocation + "\""); return; }
            MessageBox.Show("Не удалось найти ярлык или исполняемый файл этой программы. Попробуйте открыть её через меню «Пуск».",
                "Reborn App Manager", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        public static void Uninstall(InstalledApp app)
        {
            string command = app.UninstallString;
            if (String.IsNullOrWhiteSpace(command))
            {
                MessageBox.Show("Для этой программы Windows не предоставила команду удаления.", "Удаление",
                    MessageBoxButton.OK, MessageBoxImage.Warning); return;
            }
            if (app.IsRebornComponent)
            {
                var protectedChoice = MessageBox.Show("Это компонент Windows 7 Reborn. Удаление может повлиять на работу системы.\n\nВсё равно запустить штатный деинсталлятор?",
                    "Защита компонентов Reborn", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (protectedChoice != MessageBoxResult.Yes) return;
            }
            var choice = MessageBox.Show("Будет запущен штатный деинсталлятор программы:\n\n" + app.Name +
                "\n\nПродолжить?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (choice != MessageBoxResult.Yes) return;
            try
            {
                string exe, args;
                SplitCommand(command, out exe, out args);
                if (String.IsNullOrWhiteSpace(exe)) throw new InvalidOperationException("Не удалось разобрать команду удаления.");
                if (Path.GetFileName(exe).Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase))
                    args = System.Text.RegularExpressions.Regex.Replace(args, @"(?i)(^|\s)/I(?=\s*\{)", "$1/X");
                Process.Start(new ProcessStartInfo { FileName = exe, Arguments = args, UseShellExecute = true, Verb = "runas" });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить деинсталлятор:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private static void SplitCommand(string command, out string exe, out string args)
        {
            command = Environment.ExpandEnvironmentVariables(command.Trim());
            if (command.StartsWith("\""))
            {
                int end = command.IndexOf('"', 1);
                if (end < 0) { exe = command.Trim('"'); args = ""; return; }
                exe = command.Substring(1, end - 1); args = command.Substring(end + 1).Trim();
            }
            else
            {
                int end = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (end >= 0) { end += 4; exe = command.Substring(0, end).Trim(); args = command.Substring(end).Trim(); }
                else { exe = command; args = ""; }
            }
        }
        private static string ExtractExecutable(string displayIcon)
        {
            if (String.IsNullOrWhiteSpace(displayIcon)) return null;
            var p = Environment.ExpandEnvironmentVariables(displayIcon.Trim().Trim('"'));
            int comma = p.LastIndexOf(',');
            if (comma > 0) p = p.Substring(0, comma);
            return p;
        }
        private static string FindShortcut(string appName)
        {
            string[] dirs = {
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };
            foreach (var dir in dirs.Where(Directory.Exists))
            {
                try {
                    var match = Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories)
                        .FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).Equals(appName, StringComparison.OrdinalIgnoreCase));
                    if (match != null) return match;
                } catch { }
            }
            return null;
        }
    }
}
