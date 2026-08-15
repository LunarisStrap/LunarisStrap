using System.Windows;
using System.Windows.Controls;
using Bloxstrap.Models.Persistable;
using Bloxstrap.UI.Elements.Dialogs;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class AccountsPage
    {
        public AccountsPage()
        {
            InitializeComponent();
            RefreshAccountsList();
        }

        private void RefreshAccountsList()
        {
            AccountsList.ItemsSource = null;
            AccountsList.ItemsSource = AccountsManager.Accounts;
        }

        private async void AddAccount_Click(object sender, RoutedEventArgs e)
        {
            string cookie = CookieInput.Password.Trim();
            if (string.IsNullOrEmpty(cookie))
            {
                Frontend.ShowMessageBox("Пожалуйста, введите куки-файл.", MessageBoxImage.Error);
                return;
            }

            var btn = sender as Wpf.Ui.Controls.Button;
            if (btn != null) btn.IsEnabled = false;

            var account = await AccountsManager.VerifyAndGetAccount(cookie);
            if (account != null)
            {
                AccountsManager.AddAccount(account);
                AccountsManager.ActiveAccountId = account.Id;
                AccountsManager.Save();
                RefreshAccountsList();
                CookieInput.Password = "";
                Frontend.ShowMessageBox($"Успешно добавлен аккаунт: {account.DisplayName} (@{account.Name})", MessageBoxImage.Information);
            }
            else
            {
                Frontend.ShowMessageBox("Неверный куки-файл или ошибка соединения.", MessageBoxImage.Error);
            }

            if (btn != null) btn.IsEnabled = true;
        }

        private void AccountCard_Click(object sender, RoutedEventArgs e)
        {
            var card = sender as Wpf.Ui.Controls.CardAction;
            if (card?.Tag is long id)
            {
                AccountsManager.ActiveAccountId = id;
                AccountsManager.Save();
                Frontend.ShowMessageBox("Аккаунт выбран как активный!", MessageBoxImage.Information);
                RefreshAccountsList(); // Update UI if we add visual active state
            }
        }

        private void DeleteAccount_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true; // Prevent triggering the card click
            var btn = sender as Wpf.Ui.Controls.Button;
            if (btn?.Tag is long id)
            {
                var result = Frontend.ShowMessageBox("Удалить этот аккаунт?", MessageBoxImage.Warning, MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    AccountsManager.RemoveAccount(id);
                    RefreshAccountsList();
                }
            }
        }
    }
}
