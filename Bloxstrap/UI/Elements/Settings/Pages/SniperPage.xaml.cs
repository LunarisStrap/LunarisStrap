using System;
using System.Windows;
using System.Windows.Threading;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class SniperPage
    {
        private bool _isSniping = false;

        public SniperPage()
        {
            InitializeComponent();
        }

        private void ToggleSniper_Click(object sender, RoutedEventArgs e)
        {
            if (_isSniping)
            {
                ServerSniper.StopSniping();
                _isSniping = false;
                ToggleSniperBtn.Content = "Начать снайпинг";
                ToggleSniperBtn.Appearance = Wpf.Ui.Common.ControlAppearance.Primary;
                SniperStatus.Visibility = Visibility.Collapsed;
            }
            else
            {
                string placeId = PlaceIdInput.Text.Trim();
                string jobId = JobIdInput.Text.Trim();

                if (string.IsNullOrEmpty(placeId) || string.IsNullOrEmpty(jobId))
                {
                    UI.Frontend.ShowMessageBox("Пожалуйста, введите PlaceId и JobId.", MessageBoxImage.Error);
                    return;
                }

                _isSniping = true;
                ToggleSniperBtn.Content = "Остановить снайпинг";
                ToggleSniperBtn.Appearance = Wpf.Ui.Common.ControlAppearance.Danger;
                
                SniperStatus.Title = "Снайпинг запущен...";
                SniperStatus.Message = $"Ожидание места на сервере {jobId} (Place: {placeId})...";
                SniperStatus.Severity = Wpf.Ui.Controls.InfoBarSeverity.Informational;
                SniperStatus.Visibility = Visibility.Visible;

                ServerSniper.StartSniping(long.Parse(placeId), jobId, 
                    onUpdate: (msg) => 
                    {
                        Dispatcher.Invoke(() => SniperStatus.Message = msg);
                    },
                    onFinished: () => 
                    {
                        _isSniping = false;
                        ToggleSniperBtn.Content = "Начать снайпинг";
                        ToggleSniperBtn.Appearance = Wpf.Ui.Common.ControlAppearance.Primary;
                        SniperStatus.Title = "Снайпинг завершен";
                        SniperStatus.Severity = Wpf.Ui.Controls.InfoBarSeverity.Success;
                    });
            }
        }
    }
}
