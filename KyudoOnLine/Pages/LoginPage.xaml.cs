using KyudoOnLine.Pages;
using Microsoft.Maui.ApplicationModel;
using Supabase;
using SupabaseAuthApp;

namespace KyudoOnLine;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        var email = EmailEntry.Text;
        var password = PasswordEntry.Text;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("B³¹d", "Wype³nij email i has³o", "OK");
            return;
        }

        try
        {
            System.Diagnostics.Debug.WriteLine($"Login attempt: {email}");

            var session = await MauiProgram.SupabaseClient.Auth.SignIn(email, password);

            if (session?.User != null)
            {
                System.Diagnostics.Debug.WriteLine($"Login success: {session.User.Email}");

                // Save both tokens
                await SecureStorage.SetAsync("access_token", session.AccessToken ?? "");
                await SecureStorage.SetAsync("refresh_token", session.RefreshToken ?? "");

                System.Diagnostics.Debug.WriteLine("Tokens saved");

                await Navigation.PushAsync(new TabPage());
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Session null or no user");
                await DisplayAlert("B³¹d", "B³êdny email lub has³o.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");

            if (ex.Message.Contains("Invalid login credentials"))
                await DisplayAlert("B³¹d", "Nieprawid³owy email lub has³o.", "OK");
            else
                await DisplayAlert("B³¹d logowania", ex.Message, "OK");
        }
    }

    private async void OnLoginWithGoogleClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("Starting Google login");

            var authState = await MauiProgram.SupabaseClient.Auth.SignIn(
                Supabase.Gotrue.Constants.Provider.Google,
                new Supabase.Gotrue.SignInOptions
                {
                    RedirectTo = "kyudo://callback",
                    FlowType = Supabase.Gotrue.Constants.OAuthFlowType.Implicit
                });

            System.Diagnostics.Debug.WriteLine($"Opening URL: {authState.Uri}");

            await Browser.Default.OpenAsync(authState.Uri, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Google OAuth error: {ex.Message}");
            await DisplayAlert("B³¹d", $"Logowanie przez Google nie powiod³o siê: {ex.Message}", "OK");
        }
    }

    private async void OnGoToRegisterClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RegisterPage());
    }
}