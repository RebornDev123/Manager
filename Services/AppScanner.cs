using Microsoft.Win32;
using RebornAppManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;
namespace RebornAppManager.Services
{
    public static class AppScanner
    {
        private static readonly string[] UninstallPaths = {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
        };
        public static List<InstalledApp> Scan()
        {
            var result = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
            ScanHive(RegistryHive.LocalMachine, RegistryView.Registry64, result);
            ScanHive(RegistryHive.LocalMachine, RegistryView.Registry32, result);
            ScanHive(RegistryHive.CurrentUser, RegistryView.Default, result);
            return result.Values.OrderBy(x => x.Name).ToList();
        }
        private static void ScanHive(RegistryHive hive, RegistryView view, Dictionary<string, InstalledApp> result)
        {
            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (var root = baseKey.OpenSubKey(UninstallPaths[0]))
                {
                    if (root == null) return;
                    foreach (var subName in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (var key = root.OpenSubKey(subName))
                            {
                                if (key == null) continue;
                                var name = Convert.ToString(key.GetValue("DisplayName"));
                                if (String.IsNullOrWhiteSpace(name) || Convert.ToInt32(key.GetValue("SystemComponent", 0)) == 1) continue;
                                var app = new InstalledApp {
                                    Name = name.Trim(),
                                    Version = Convert.ToString(key.GetValue("DisplayVersion")),
                                    Publisher = Convert.ToString(key.GetValue("Publisher")),
                                    UninstallString = Convert.ToString(key.GetValue("UninstallString")),
                                    QuietUninstallString = Convert.ToString(key.GetValue("QuietUninstallString")),
                                    InstallLocation = Convert.ToString(key.GetValue("InstallLocation")),
                                    DisplayIcon = Convert.ToString(key.GetValue("DisplayIcon")),
                                    RegistryKey = hive + @"\" + subName
                                };
                                long kb;
                                Int64.TryParse(Convert.ToString(key.GetValue("EstimatedSize")), out kb);
                                app.EstimatedSizeKb = kb;
                                app.IsRebornComponent = app.Name.IndexOf("Reborn", StringComparison.OrdinalIgnoreCase) >= 0;
                                app.Icon = LoadIcon(app.DisplayIcon, app.InstallLocation);
                                var identity = app.Name + "|" + app.Publisher;
                                if (!result.ContainsKey(identity)) result.Add(identity, app);
                            }
                        } catch { }
                    }
                }
            } catch { }
        }
        private static BitmapImage LoadIcon(string displayIcon, string installLocation)
        {
            try
            {
                string path = displayIcon;
                if (!String.IsNullOrWhiteSpace(path))
                {
                    path = path.Trim().Trim('"');
                    int comma = path.LastIndexOf(',');
                    if (comma > 0 && Int32.TryParse(path.Substring(comma + 1), out _)) path = path.Substring(0, comma);
                    if (File.Exists(path)) return new BitmapImage(new Uri(path));
                }
                if (!String.IsNullOrWhiteSpace(installLocation) && Directory.Exists(installLocation))
                {
                    var exe = Directory.GetFiles(installLocation, "*.exe", SearchOption.TopDirectoryOnly).FirstOrDefault();
                    if (exe != null) return new BitmapImage(new Uri(exe));
                }
            } catch { }
            return null;
        }
    }
}
