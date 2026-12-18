using KyudoOnLine.Pages;
using KyudoOnLine.Model;
using Microsoft.Extensions.DependencyInjection;
using SupabaseAuthApp;

namespace KyudoOnLine
{
    public partial class App : Application
    {
        public static IServiceProvider Services { get; private set; }

        public App(IServiceProvider serviceProvider)
        {
            InitializeComponent();
            Services = serviceProvider;

            MainPage = new ContentPage
            {
                Content = new ActivityIndicator
                {
                    IsRunning = true,
                    VerticalOptions = LayoutOptions.Center,
                    Scale = 2,
                    HorizontalOptions = LayoutOptions.Center
                }
            };

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                // Wait for Supabase to initialize
                await MauiProgram.EnsureSupabaseInitialized();

                var refreshToken = await SecureStorage.GetAsync("refresh_token");
                var accessToken = await SecureStorage.GetAsync("access_token");

                System.Diagnostics.Debug.WriteLine($"Tokens found: refresh={!string.IsNullOrEmpty(refreshToken)}, access={!string.IsNullOrEmpty(accessToken)}");

                if (!string.IsNullOrEmpty(refreshToken))
                {
                    try
                    {
                        // Set session with both tokens
                        if (!string.IsNullOrEmpty(accessToken))
                        {
                            await MauiProgram.SupabaseClient.Auth.SetSession(accessToken, refreshToken);
                            System.Diagnostics.Debug.WriteLine("Session set from stored tokens");
                        }

                        // Refresh to get new tokens
                        var session = MauiProgram.SupabaseClient.Auth.CurrentSession;

                        if (session?.User != null)
                        {
                            System.Diagnostics.Debug.WriteLine($"Session refreshed for: {session.User.Email}");

                            // Save new tokens
                            await SecureStorage.SetAsync("access_token", session.AccessToken ?? "");
                            await SecureStorage.SetAsync("refresh_token", session.RefreshToken ?? "");

                            MainThread.BeginInvokeOnMainThread(() =>
                                MainPage = new NavigationPage(new TabPage()));
                            return;
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("RefreshSession returned null");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Refresh error: {ex.Message}");

                        // Only clear if token is invalid
                        if (ex.Message.Contains("Invalid") || ex.Message.Contains("expired") || ex.Message.Contains("already used"))
                        {
                            System.Diagnostics.Debug.WriteLine("Clearing invalid tokens");
                            SecureStorage.Remove("access_token");
                            SecureStorage.Remove("refresh_token");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("Network issue - keeping tokens");
                        }
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("No stored tokens");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Critical error in InitializeAsync: {ex.Message}");
            }

            // Show login page
            MainThread.BeginInvokeOnMainThread(() =>
                MainPage = new NavigationPage(new LoginPage()));
        }

        protected override async void OnAppLinkRequestReceived(Uri uri)
        {
            base.OnAppLinkRequestReceived(uri);

            if (uri.Scheme == "kyudo" && uri.Host == "callback")
            {
                try
                {
                    var fragment = uri.Fragment?.TrimStart('#');

                    if (string.IsNullOrEmpty(fragment))
                    {
                        await MainPage.DisplayAlert("Błąd", "Brak danych w callbacku.", "OK");
                        return;
                    }

                    var fragmentParams = System.Web.HttpUtility.ParseQueryString(fragment);
                    var accessToken = fragmentParams.Get("access_token");
                    var refreshToken = fragmentParams.Get("refresh_token");

                    System.Diagnostics.Debug.WriteLine($"OAuth callback - access: {!string.IsNullOrEmpty(accessToken)}, refresh: {!string.IsNullOrEmpty(refreshToken)}");

                    if (string.IsNullOrEmpty(accessToken))
                    {
                        await MainPage.DisplayAlert("Błąd", "Brak access_token w callbacku.", "OK");
                        return;
                    }

                    // Save tokens before setting session
                    await TokenStorage.SaveTokensAsync(accessToken, refreshToken ?? "");

                    // Set session in client
                    await MauiProgram.SupabaseClient.Auth.SetSession(accessToken, refreshToken ?? "");

                    System.Diagnostics.Debug.WriteLine("OAuth session saved");

                    MainThread.BeginInvokeOnMainThread(() =>
                        MainPage = new NavigationPage(new TabPage()));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"OAuth callback error: {ex.Message}");
                    await MainPage.DisplayAlert("Błąd logowania", ex.Message, "OK");
                }
            }
        }

        protected override void OnResume()
        {
            base.OnResume();
            System.Diagnostics.Debug.WriteLine("App resumed");

            _ = ValidateSessionOnResume();
        }

        private async Task ValidateSessionOnResume()
        {
            try
            {
                var user = MauiProgram.SupabaseClient.Auth.CurrentUser;
                if (user != null)
                {
                    System.Diagnostics.Debug.WriteLine($"User still logged in: {user.Email}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("No user after resume");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Session validation error: {ex.Message}");
            }
        }
    }
}