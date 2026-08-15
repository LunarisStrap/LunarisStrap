using System;
using System.Windows;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class StatsPage
    {
        public StatsPage()
        {
            DataContext = new StatsViewModel();
            InitializeComponent();
        }

        private void CopyTime_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is StatsViewModel vm)
            {
                Clipboard.SetText($"Общее время: {vm.TotalPlaytimeString}\nВремя за сегодня: {vm.TodayPlaytimeString}");
                Frontend.ShowMessageBox("Время успешно скопировано в буфер обмена!", MessageBoxImage.Information);
            }
        }
    }
}
