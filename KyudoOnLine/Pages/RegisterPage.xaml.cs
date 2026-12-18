using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using SupabaseAuthApp;
using Supabase;
using System.ComponentModel.DataAnnotations;
using KyudoOnLine.Model;

namespace KyudoOnLine;




public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim();
        var password = PasswordEntry.Text;
        var userName = UserNameEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlert("B³¹d", "Wszystkie pola s¹ wymagane.", "OK");
            return;
        }

        if (!IsValidEmail(email))
        {
            await DisplayAlert("B³¹d", "Podaj prawid³owy adres email.", "OK");
            return;
        }

        if (password.Length < 6)
        {
            await DisplayAlert("B³¹d", "Has³o musi mieæ co najmniej 6 znaków.", "OK");
            return;
        }

        if (userName.Length < 2)
        {
            await DisplayAlert("B³¹d", "Nazwa u¿ytkownika musi mieæ co najmniej 2 znaki.", "OK");
            return;
        }

        try
        {
            if (sender is Button registerButton)
            {
                registerButton.IsEnabled = false;
                registerButton.Text = "Rejestrujê...";
            }

            var authResult = await MauiProgram.SupabaseClient.Auth.SignUp(email, password);

            if (authResult?.User == null || string.IsNullOrEmpty(authResult.User.Id))
            {
                await DisplayAlert("B³¹d", "Nie uda³o siê utworzyæ konta. Spróbuj ponownie.", "OK");
                return;
            }



            var profile = new Profile
            {
                Id = authResult.User.Id,
                Name = userName,
                Club_id = null
            };

         
            // Alternatywne podejœcie 1: U¿yj Upsert zamiast Insert
            var profileResult = await MauiProgram.SupabaseClient
                .From<Profile>()
                .Upsert(profile);

            // Lub alternatywne podejœcie 2: Explicit insert z wszystkimi polami
            /*
            var profileResult = await MauiProgram.SupabaseClient
                .From<Profile>()
                .Insert(profile, new QueryOptions { Returning = ReturnType.Minimal });
            */

            if (profileResult?.Models?.Count > 0)
            {
                await DisplayAlert("Sukces",
                    "Konto zosta³o utworzone! SprawdŸ email, aby potwierdziæ konto.",
                    "OK");

                await MauiProgram.SupabaseClient.Auth.SignOut();

                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("B³¹d",
                    "Konto zosta³o utworzone, ale wyst¹pi³ problem z profilem. Skontaktuj siê z administratorem.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d", $"Wyst¹pi³ nieoczekiwany b³¹d: {ex.Message}", "OK");
        }
        finally
        {
            if (sender is Button registerButton)
            {
                registerButton.IsEnabled = true;
                registerButton.Text = "Zarejestruj";
            }
        }
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}