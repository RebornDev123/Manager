using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
namespace RebornAppManager.Models
{
    public class InstalledApp : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public string Publisher { get; set; }
        public string UninstallString { get; set; }
        public string QuietUninstallString { get; set; }
        public string InstallLocation { get; set; }
        public string DisplayIcon { get; set; }
        public string RegistryKey { get; set; }
        public string EstimatedSizeText { get; set; }
        public long EstimatedSizeKb { get; set; }
        public bool IsRebornComponent { get; set; }
        public ImageSource Icon { get; set; }
        public string SizeText { get { return EstimatedSizeKb > 0 ? (EstimatedSizeKb / 1024.0).ToString("0.#") + " МБ" : "—"; } }
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string p = null) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p)); }
    }
}
