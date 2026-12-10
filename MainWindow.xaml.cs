using RebornAppManager.Models;
using RebornAppManager.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
namespace RebornAppManager
{
    public partial class MainWindow : Window
    {
        private List<InstalledApp> allApps = new List<InstalledApp>();
        public MainWindow() { InitializeComponent(); Loaded += (s, e) => RefreshApps(); }
        private void RefreshApps()
        {
            StatusText.Text = "Сканирование реестра…";
            try { allApps = AppScanner.Scan(); ApplyFilter(); StatusText.Text = "Список обновлён"; }
            catch (Exception ex) { StatusText.Text = "Ошибка"; MessageBox.Show(ex.Message, "Сканирование"); }
        }
        private void ApplyFilter()
        {
            string q = SearchBox.Text ?? "";
            var filtered = allApps.Where(a => a.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (a.Publisher ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(a => a.Name).ToList();
            AppsList.ItemsSource = filtered;
            CountText.Text = filtered.Count + " / " + allApps.Count;
            if (filtered.Count == 0) ClearDetails();
        }
        private void ClearDetails()
        {
            DetailName.Text = "Ничего не найдено"; DetailPublisher.Text = "";
            DetailVersion.Text = DetailSize.Text = DetailLocation.Text = "—";
            DetailIcon.Source = null; OpenButton.IsEnabled = UninstallButton.IsEnabled = false;
        }
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { ApplyFilter(); }
        private void Refresh_Click(object sender, RoutedEventArgs e) { RefreshApps(); }
        private void AppsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var app = AppsList.SelectedItem as InstalledApp;
            if (app == null) { ClearDetails(); return; }
            DetailName.Text = app.Name; DetailPublisher.Text = String.IsNullOrWhiteSpace(app.Publisher) ? "Издатель не указан" : app.Publisher;
            DetailVersion.Text = String.IsNullOrWhiteSpace(app.Version) ? "Не указана" : app.Version;
            DetailSize.Text = app.SizeText; DetailLocation.Text = String.IsNullOrWhiteSpace(app.InstallLocation) ? "Не указано" : app.InstallLocation;
            DetailIcon.Source = app.Icon; OpenButton.IsEnabled = true; UninstallButton.IsEnabled = !String.IsNullOrWhiteSpace(app.UninstallString);
            StatusText.Text = app.IsRebornComponent ? "Компонент Reborn — дополнительное подтверждение" : "Выбрано: " + app.Name;
        }
        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var app = AppsList.SelectedItem as InstalledApp; if (app == null) return;
            try { LaunchService.Open(app); } catch (Exception ex) { MessageBox.Show("Не удалось открыть приложение:\n" + ex.Message, "Ошибка"); }
        }
        private void Uninstall_Click(object sender, RoutedEventArgs e)
        {
            var app = AppsList.SelectedItem as InstalledApp; if (app == null) return;
            LaunchService.Uninstall(app);
            StatusText.Text = "Деинсталлятор запущен (если подтверждено)";
        }
    }
}
