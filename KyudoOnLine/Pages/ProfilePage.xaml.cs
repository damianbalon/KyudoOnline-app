using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using Supabase.Gotrue.Mfa;
using SupabaseAuthApp;
using System.Xml;

namespace KyudoOnLine.Pages;

public partial class ProfilePage : ContentPage
{
    private readonly SupabaseDbService supabaseDbService;
    private Profile _profile;
    private bool _isEditMode = false;
    private readonly bool _isReadOnly;

    public ProfilePage()
    {
        InitializeComponent();
        supabaseDbService = new SupabaseDbService();
        InitializeRankPicker();
        _isReadOnly = false;
    }

    public ProfilePage(Profile profile, bool isReadOnly = true)
    {
        InitializeComponent();
        supabaseDbService = new SupabaseDbService();
        InitializeRankPicker();

        _profile = profile;
        _isReadOnly = isReadOnly;

        UpdateDisplayFields();
        ApplyReadOnlyMode();
    }

    private void ApplyReadOnlyMode()
    {
        if (_isReadOnly)
        {
            EditButton.IsVisible = false;
            EditButtonsSection.IsVisible = false;
            LogoutButton.IsVisible = false;
            CameraIcon.IsVisible = false;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_profile == null && !_isReadOnly)
        {
            await LoadProfile();
        }
    }

    private void InitializeRankPicker()
    {
        var ranks = new List<RankOption>
        {
            new RankOption { Value = 1, Display = "10 Kyu" },
            new RankOption { Value = 2, Display = "9 Kyu" },
            new RankOption { Value = 3, Display = "8 Kyu" },
            new RankOption { Value = 4, Display = "7 Kyu" },
            new RankOption { Value = 5, Display = "6 Kyu" },
            new RankOption { Value = 6, Display = "5 Kyu" },
            new RankOption { Value = 7, Display = "4 Kyu" },
            new RankOption { Value = 8, Display = "3 Kyu" },
            new RankOption { Value = 9, Display = "2 Kyu" },
            new RankOption { Value = 10, Display = "1 Kyu" },
            new RankOption { Value = 11, Display = "1 Dan" },
            new RankOption { Value = 12, Display = "2 Dan" },
            new RankOption { Value = 13, Display = "3 Dan" },
            new RankOption { Value = 14, Display = "4 Dan" },
            new RankOption { Value = 15, Display = "5 Dan" },
        };

        RankPicker.ItemsSource = ranks;
        RankPicker.ItemDisplayBinding = new Binding("Display");
    }

    private async Task LoadProfile()
    {
        try
        {
            _profile = await supabaseDbService.GetCurrentUserProfileAsync();
            if (_profile == null)
            {
                await DisplayAlert("B³¹d", "Musisz byæ zalogowany", "OK");
                return;
            }

            UpdateDisplayFields();
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d", $"Nie uda³o siê za³adowaæ profilu: {ex.Message}", "OK");
        }
    }

    private void UpdateDisplayFields()
    {
        NameLabel.Text = _profile.Name;

        var rankText = GetRankDisplayText(_profile.Rank);
        RankLabel.Text = rankText;

        DescriptionLabel.Text = string.IsNullOrEmpty(_profile.Description) ? "Brak opisu" : _profile.Description;

        if (!string.IsNullOrEmpty(_profile.AvatarUrl))
        {
            AvatarImage.Source = _profile.AvatarUrl;
            AvatarImage.IsVisible = true;
            DefaultAvatarIcon.IsVisible = false;
        }
        else
        {
            AvatarImage.IsVisible = false;
            DefaultAvatarIcon.IsVisible = true;
        }
    }

    private string GetRankDisplayText(int? rank)
    {
        if (rank == null) return "Brak rangi";

        var ranks = RankPicker.ItemsSource as List<RankOption>;
        var rankOption = ranks?.FirstOrDefault(r => r.Value == rank);
        return rankOption?.Display ?? "Nieznana ranga";
    }

    private async void OnAvatarTapped(object sender, EventArgs e)
    {
        if (_isEditMode)
        {
            await ChangeAvatar();
        }
    }

    private string ExtractFileNameFromUrl(string url)
    {
        if (string.IsNullOrEmpty(url))
            return null;

        try
        {
            System.Diagnostics.Debug.WriteLine($"Wyodrêbnianie nazwy z URL: {url}");

            // URL format: https://[project].supabase.co/storage/v1/object/public/avatars/[filename]
            // Prostsze podejœcie - split po ostatnim "avatars/"
            var parts = url.Split(new[] { "/avatars/" }, StringSplitOptions.None);

            if (parts.Length > 1)
            {
                var fileName = parts[parts.Length - 1];
                System.Diagnostics.Debug.WriteLine($"Wyodrêbniona nazwa pliku: {fileName}");
                return fileName;
            }

            System.Diagnostics.Debug.WriteLine("Nie znaleziono '/avatars/' w URL");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"B³¹d ExtractFileNameFromUrl: {ex.Message}");
            return null;
        }
    }

    private async Task DeleteOldAvatar(string avatarUrl)
    {
        if (string.IsNullOrEmpty(avatarUrl))
            return;

        try
        {
            var fileName = ExtractFileNameFromUrl(avatarUrl);
            if (string.IsNullOrEmpty(fileName))
            {
                System.Diagnostics.Debug.WriteLine("Nie uda³o siê wyodrêbniæ nazwy pliku z URL");
                return;
            }

            System.Diagnostics.Debug.WriteLine($"Próba usuniêcia avatara: {fileName}");

            var result = await MauiProgram.SupabaseClient.Storage
                .From("avatars")
                .Remove(new List<string> { fileName });

            System.Diagnostics.Debug.WriteLine($"Wynik usuwania: {result != null}");

            if (result != null && result.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Stary avatar zosta³ usuniêty: {fileName}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Usuwanie nie zwróci³o wyniku lub lista jest pusta");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"B³¹d podczas usuwania starego avatara: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            // Nie przerywamy procesu - kontynuujemy z nowym avatarem nawet jeœli usuniêcie starego siê nie powiod³o
        }
    }

    private async Task ChangeAvatar()
    {
        try
        {
            var result = await MediaPicker.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Wybierz zdjêcie profilowe"
            });

            if (result != null)
            {
                // Zapisz stary URL avatara przed zmian¹
                var oldAvatarUrl = _profile.AvatarUrl;

                // KROK 1: Usuñ stary avatar PRZED uploadem nowego
                if (!string.IsNullOrEmpty(oldAvatarUrl))
                {
                    var oldFileName = ExtractFileNameFromUrl(oldAvatarUrl);
                    if (!string.IsNullOrEmpty(oldFileName))
                    {
                        System.Diagnostics.Debug.WriteLine($"Usuwanie starego avatara: {oldFileName}");
                        await DeleteOldAvatar(oldAvatarUrl);
                    }
                }

                // KROK 2: Przygotuj i wgraj nowy avatar
                var fileName = $"{_profile.Id}_avatar_{DateTime.UtcNow.Ticks}.jpg";

                // Wczytaj plik do pamiêci
                using var stream = await result.OpenReadAsync();
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                var bytes = memoryStream.ToArray();

                System.Diagnostics.Debug.WriteLine($"Uploadowanie nowego avatara: {fileName}");

                // Upload nowego avatara
                var uploadResult = await MauiProgram.SupabaseClient.Storage
                    .From("avatars")
                    .Upload(bytes, fileName);

                if (uploadResult != null)
                {
                    // KROK 3: Pobierz publiczny URL nowego avatara
                    var publicUrl = MauiProgram.SupabaseClient.Storage
                        .From("avatars")
                        .GetPublicUrl(fileName);

                    // KROK 4: Zaktualizuj profil
                    _profile.AvatarUrl = publicUrl;

                    // KROK 5: Aktualizuj wyœwietlanie avatara
                    AvatarImage.Source = publicUrl;
                    AvatarImage.IsVisible = true;
                    DefaultAvatarIcon.IsVisible = false;

                    // KROK 6: Zapisz URL avatara w profilu
                    await _profile.Update<Profile>();

                    await DisplayAlert("Sukces", "Avatar zosta³ zaktualizowany", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d", $"Nie uda³o siê zmieniæ avatara: {ex.Message}", "OK");
            System.Diagnostics.Debug.WriteLine($"Szczegó³y b³êdu: {ex.StackTrace}");
        }
    }

    private void OnEditClicked(object sender, EventArgs e)
    {
        _isEditMode = true;

        NameEntry.Text = _profile.Name;
        DescriptionEditor.Text = _profile.Description;

        var ranks = RankPicker.ItemsSource as List<RankOption>;
        var selectedRank = ranks?.FirstOrDefault(r => r.Value == _profile.Rank);
        RankPicker.SelectedItem = selectedRank;

        ToggleEditMode(true);
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("B³¹d", "Nazwa nie mo¿e byæ pusta", "OK");
            return;
        }

        try
        {
            _profile.Name = NameEntry.Text;
            _profile.Description = DescriptionEditor.Text ?? "";

            if (RankPicker.SelectedItem is RankOption selectedRank)
            {
                _profile.Rank = selectedRank.Value;
            }

            await _profile.Update<Profile>();

            _isEditMode = false;
            UpdateDisplayFields();
            ToggleEditMode(false);

            await DisplayAlert("Sukces", "Profil zosta³ zaktualizowany", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("B³¹d", $"Nie uda³o siê zapisaæ profilu: {ex.Message}", "OK");
        }
    }

    private void OnCancelClicked(object sender, EventArgs e)
    {
        _isEditMode = false;
        ToggleEditMode(false);
    }

    private void ToggleEditMode(bool isEdit)
    {
        NameDisplaySection.IsVisible = !isEdit;
        NameEditSection.IsVisible = isEdit;

        RankDisplaySection.IsVisible = !isEdit;
        RankEditSection.IsVisible = isEdit;

        DescriptionDisplaySection.IsVisible = !isEdit;
        DescriptionEditSection.IsVisible = isEdit;

        EditButton.IsVisible = !isEdit;
        EditButtonsSection.IsVisible = isEdit;

        CameraIcon.IsVisible = isEdit;
    }

    private async void LogoutButton_Clicked(object sender, EventArgs e)
    {
        await SecureStorage.SetAsync("access_token", "");
        await SecureStorage.SetAsync("refresh_token", "");

        await MauiProgram.SupabaseClient.Auth.SignOut();

        Application.Current.MainPage = new NavigationPage(new LoginPage());
    }
}

public class RankOption
{
    public int Value { get; set; }
    public string Display { get; set; }
}