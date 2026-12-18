using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KyudoOnLine.Model
{
    public static class TokenStorage
    {
        private const string ACCESS_TOKEN_KEY = "access_token";
        private const string REFRESH_TOKEN_KEY = "refresh_token";

        public static async Task SaveTokensAsync(string accessToken, string refreshToken)
        {
            try
            {
                // Try SecureStorage first
                await SecureStorage.SetAsync(ACCESS_TOKEN_KEY, accessToken);
                await SecureStorage.SetAsync(REFRESH_TOKEN_KEY, refreshToken);

                // Backup to Preferences
                Preferences.Set(ACCESS_TOKEN_KEY, accessToken);
                Preferences.Set(REFRESH_TOKEN_KEY, refreshToken);

                System.Diagnostics.Debug.WriteLine("Tokens saved to both storages");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving tokens: {ex.Message}");
            }
        }

        public static async Task<(string accessToken, string refreshToken)> GetTokensAsync()
        {
            try
            {
                // Try SecureStorage first
                var accessToken = await SecureStorage.GetAsync(ACCESS_TOKEN_KEY);
                var refreshToken = await SecureStorage.GetAsync(REFRESH_TOKEN_KEY);

                // If empty, fallback to Preferences
                if (string.IsNullOrEmpty(refreshToken))
                {
                    System.Diagnostics.Debug.WriteLine("SecureStorage empty, trying Preferences");
                    accessToken = Preferences.Get(ACCESS_TOKEN_KEY, string.Empty);
                    refreshToken = Preferences.Get(REFRESH_TOKEN_KEY, string.Empty);
                }

                System.Diagnostics.Debug.WriteLine($"Retrieved tokens - access: {!string.IsNullOrEmpty(accessToken)}, refresh: {!string.IsNullOrEmpty(refreshToken)}");

                return (accessToken, refreshToken);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting tokens: {ex.Message}");
                return (string.Empty, string.Empty);
            }
        }

        public static void ClearTokens()
        {
            try
            {
                SecureStorage.Remove(ACCESS_TOKEN_KEY);
                SecureStorage.Remove(REFRESH_TOKEN_KEY);
                Preferences.Remove(ACCESS_TOKEN_KEY);
                Preferences.Remove(REFRESH_TOKEN_KEY);

                System.Diagnostics.Debug.WriteLine("Tokens cleared from both storages");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error clearing tokens: {ex.Message}");
            }
        }
    }

}
