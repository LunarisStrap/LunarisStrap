using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Bloxstrap.Models.APIs;
using Bloxstrap.Models.Persistable;

namespace Bloxstrap
{
    public static class ServerSniper
    {
        private static CancellationTokenSource? _cancellationTokenSource;

        public static bool IsSniping => _cancellationTokenSource != null;

        public static void StartSniping(long placeId, string jobId, Action<string> onUpdate, Action onFinished)
        {
            if (IsSniping) return;

            _cancellationTokenSource = new CancellationTokenSource();
            CancellationToken token = _cancellationTokenSource.Token;

            Task.Run(async () =>
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        onUpdate?.Invoke($"Опрос сервера {jobId}...");
                        
                        var requestUrl = $"https://games.roblox.com/v1/games/{placeId}/servers/Public?limit=100";
                        var response = await App.HttpClient.GetAsync(requestUrl, token);
                        
                        if (response.IsSuccessStatusCode)
                        {
                            string content = await response.Content.ReadAsStringAsync();
                            var data = JsonSerializer.Deserialize<JsonElement>(content);
                            
                            if (data.TryGetProperty("data", out var serversArray))
                            {
                                bool found = false;
                                foreach (var server in serversArray.EnumerateArray())
                                {
                                    if (server.TryGetProperty("id", out var idProp) && idProp.GetString() == jobId)
                                    {
                                        found = true;
                                        int playing = server.GetProperty("playing").GetInt32();
                                        int maxPlayers = server.GetProperty("maxPlayers").GetInt32();
                                        
                                        onUpdate?.Invoke($"Игроков: {playing}/{maxPlayers}");

                                        if (playing < maxPlayers)
                                        {
                                            // Space available!
                                            onUpdate?.Invoke("Место найдено! Запуск...");
                                            LaunchSnipe(placeId, jobId);
                                            StopSniping();
                                            Application.Current.Dispatcher.Invoke(() => onFinished?.Invoke());
                                            return;
                                        }
                                    }
                                }
                                
                                if (!found)
                                {
                                    onUpdate?.Invoke($"Сервер {jobId} не найден в публичном списке.");
                                }
                            }
                        }

                        // Delay before next poll to avoid rate limits
                        await Task.Delay(3500, token);
                    }
                }
                catch (TaskCanceledException) { }
                catch (Exception ex)
                {
                    App.Logger.WriteException("ServerSniper", ex);
                }
                finally
                {
                    Application.Current.Dispatcher.Invoke(() => onFinished?.Invoke());
                }
            });
        }

        public static void StopSniping()
        {
            if (_cancellationTokenSource != null)
            {
                _cancellationTokenSource.Cancel();
                _cancellationTokenSource.Dispose();
                _cancellationTokenSource = null;
            }
        }

        private static async void LaunchSnipe(long placeId, string jobId)
        {
            string placeLauncherUrl = UrlBuilder.BuildPlacelauncherUrl(placeId, jobId);
            
            // To properly launch, we need to pass a fake command line to LaunchHandler
            string authTicket = "";
            
            var activeAccount = AccountsManager.GetActiveAccount();
            if (activeAccount != null)
            {
                var t = await AccountsManager.GetAuthTicket(activeAccount.Cookie);
                if (t != null) authTicket = t;
            }

            long unixTime = ((DateTimeOffset)DateTime.UtcNow).ToUnixTimeMilliseconds();
            string commandLine = $"roblox-player:1+launchmode:play+gameinfo:{authTicket}+launchtime:{unixTime}+placelauncherurl={System.Web.HttpUtility.UrlEncode(placeLauncherUrl)}+browsertrackerid=0+robloxLocale:en_us+gameLocale:en_us+channel:";
            
            App.LaunchSettings.RobloxLaunchArgs = commandLine;
            App.LaunchSettings.RobloxLaunchArgs = commandLine;
            App.LaunchSettings.RobloxLaunchMode = LaunchMode.Player;
            
            // Re-invoke Bootstrapper
            LaunchHandler.LaunchRoblox(LaunchMode.Player);
        }
    }
}
