using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bloxstrap.Models.Persistable;

namespace Bloxstrap
{
    public static class AccountsManager
    {
        public static List<RobloxAccount> Accounts { get; private set; } = new();
        public static long ActiveAccountId { get; set; } = 0;

        private static string AccountsFilePath => Path.Combine(Paths.Base, "Accounts.json");

        public static void Load()
        {
            if (!File.Exists(AccountsFilePath))
                return;

            try
            {
                var json = File.ReadAllText(AccountsFilePath);
                var data = JsonSerializer.Deserialize<Dictionary<string, object>>(json);

                if (data != null)
                {
                    if (data.ContainsKey("ActiveAccountId") && data["ActiveAccountId"] is JsonElement element && element.TryGetInt64(out long activeId))
                    {
                        ActiveAccountId = activeId;
                    }

                    if (data.ContainsKey("Accounts") && data["Accounts"] is JsonElement accountsElement)
                    {
                        var accounts = JsonSerializer.Deserialize<List<RobloxAccount>>(accountsElement.GetRawText());
                        if (accounts != null)
                        {
                            foreach (var account in accounts)
                            {
                                if (!string.IsNullOrEmpty(account.EncryptedCookie))
                                {
                                    try
                                    {
                                        byte[] encryptedData = Convert.FromBase64String(account.EncryptedCookie);
                                        byte[] unencryptedData = ProtectedData.Unprotect(encryptedData, null, DataProtectionScope.CurrentUser);
                                        account.Cookie = Encoding.UTF8.GetString(unencryptedData);
                                    }
                                    catch (Exception ex)
                                    {
                                        App.Logger.WriteLine("AccountsManager::Load", $"Failed to decrypt cookie for account {account.Name}: {ex.Message}");
                                    }
                                }
                            }
                            Accounts = accounts;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AccountsManager::Load", ex);
            }
        }

        public static void Save()
        {
            try
            {
                foreach (var account in Accounts)
                {
                    if (!string.IsNullOrEmpty(account.Cookie))
                    {
                        byte[] unencryptedData = Encoding.UTF8.GetBytes(account.Cookie);
                        byte[] encryptedData = ProtectedData.Protect(unencryptedData, null, DataProtectionScope.CurrentUser);
                        account.EncryptedCookie = Convert.ToBase64String(encryptedData);
                    }
                }

                var data = new Dictionary<string, object>
                {
                    { "ActiveAccountId", ActiveAccountId },
                    { "Accounts", Accounts }
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(AccountsFilePath, JsonSerializer.Serialize(data, options));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AccountsManager::Save", ex);
            }
        }

        public static RobloxAccount? GetActiveAccount()
        {
            if (ActiveAccountId == 0) return null;
            return Accounts.FirstOrDefault(x => x.Id == ActiveAccountId);
        }

        public static void AddAccount(RobloxAccount account)
        {
            var existing = Accounts.FirstOrDefault(x => x.Id == account.Id);
            if (existing != null)
            {
                existing.Name = account.Name;
                existing.DisplayName = account.DisplayName;
                existing.AvatarUrl = account.AvatarUrl;
                existing.Cookie = account.Cookie;
            }
            else
            {
                Accounts.Add(account);
            }
            Save();
        }

        public static void RemoveAccount(long id)
        {
            var account = Accounts.FirstOrDefault(x => x.Id == id);
            if (account != null)
            {
                Accounts.Remove(account);
                if (ActiveAccountId == id)
                {
                    ActiveAccountId = 0;
                }
                Save();
            }
        }

        public static async System.Threading.Tasks.Task<RobloxAccount?> VerifyAndGetAccount(string cookie)
        {
            try
            {
                if (cookie.Contains(".ROBLOSECURITY="))
                    cookie = cookie.Substring(cookie.IndexOf(".ROBLOSECURITY=") + 15).Trim(';', ' ', '"');
                
                var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated");
                request.Headers.TryAddWithoutValidation("Cookie", $".ROBLOSECURITY={cookie}");
                var response = await App.HttpClient.SendAsync(request);
                
                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    var user = JsonSerializer.Deserialize<Bloxstrap.Models.APIs.Roblox.AuthenticatedUser>(content);
                    if (user != null && user.Id != 0)
                    {
                        string avatarUrl = "";
                        try
                        {
                            var avatarRequest = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, $"https://thumbnails.roblox.com/v1/users/avatar-headshot?userIds={user.Id}&size=150x150&format=Png&isCircular=true");
                            var avatarResponse = await App.HttpClient.SendAsync(avatarRequest);
                            if (avatarResponse.IsSuccessStatusCode)
                            {
                                string avatarContent = await avatarResponse.Content.ReadAsStringAsync();
                                var avatarData = JsonSerializer.Deserialize<Dictionary<string, object>>(avatarContent);
                                if (avatarData != null && avatarData.ContainsKey("data") && avatarData["data"] is JsonElement dataArray && dataArray.GetArrayLength() > 0)
                                {
                                    avatarUrl = dataArray[0].GetProperty("imageUrl").GetString() ?? "";
                                }
                            }
                        }
                        catch { }

                        return new RobloxAccount
                        {
                            Id = user.Id,
                            Name = user.Username,
                            DisplayName = user.Displayname,
                            AvatarUrl = avatarUrl,
                            Cookie = cookie
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AccountsManager::VerifyAndGetAccount", ex);
            }
            return null;
        }

        public static async System.Threading.Tasks.Task<string?> GetAuthTicket(string cookie)
        {
            try
            {
                if (cookie.Contains(".ROBLOSECURITY="))
                    cookie = cookie.Substring(cookie.IndexOf(".ROBLOSECURITY=") + 15).Trim(';', ' ', '"');

                var request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket");
                request.Headers.TryAddWithoutValidation("Cookie", $".ROBLOSECURITY={cookie}");
                request.Headers.Add("Referer", "https://www.roblox.com/");
                var response = await App.HttpClient.SendAsync(request);

                if (response.StatusCode == System.Net.HttpStatusCode.Forbidden && response.Headers.TryGetValues("x-csrf-token", out var csrfTokens))
                {
                    string csrfToken = csrfTokens.FirstOrDefault() ?? "";
                    
                    var secondRequest = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket");
                    secondRequest.Headers.TryAddWithoutValidation("Cookie", $".ROBLOSECURITY={cookie}");
                    secondRequest.Headers.Add("Referer", "https://www.roblox.com/");
                    secondRequest.Headers.Add("x-csrf-token", csrfToken);
                    
                    var secondResponse = await App.HttpClient.SendAsync(secondRequest);
                    
                    if (secondResponse.Headers.TryGetValues("rbx-authentication-ticket", out var tickets))
                    {
                        return tickets.FirstOrDefault();
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("AccountsManager::GetAuthTicket", ex);
            }
            return null;
        }
    }
}
