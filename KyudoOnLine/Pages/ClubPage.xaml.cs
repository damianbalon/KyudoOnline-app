    using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using ScottPlot.Interactivity;
    using SupabaseAuthApp;

    namespace KyudoOnLine.Pages;

public partial class ClubPage : ContentPage
{
    private readonly SupabaseDbService supabaseDbService;

    public ClubPage()
    {
        InitializeComponent();
        supabaseDbService = new SupabaseDbService();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadMembers();
    }

    private async void OnJoinClubClicked(object sender, EventArgs e)
    {
        var profile = await supabaseDbService.GetCurrentUserProfileAsync();
        if (profile == null)
        {
            await DisplayAlert("Błąd", "Musisz być zalogowany", "OK");
            return;
        }

        string clubName = await DisplayPromptAsync("Dołącz do klubu", "Podaj nazwę klubu:");
        if (string.IsNullOrWhiteSpace(clubName))
            return;

        var success = await supabaseDbService.JoinClubByNameAsync(clubName, profile.Id);

        if (success)
        {
            LoadMembers();
        }
        else
        {
            await DisplayAlert("Błąd", $"Nie znaleziono klubu o nazwie {clubName}", "OK");
        }
    }

    private async void OnGoToClubCalendar(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new TrainingCalendar(true));
    }

    private async void OnGoToClubChat(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new ClubChatPage());
    }

    private async void OnMoreClicked(object sender, EventArgs e)
    {
        string action = await DisplayActionSheet("Opcje klubu", "Anuluj", null, "Opuść klub");

        if (action == "Opuść klub")
        {
            bool confirm = await DisplayAlert(
                "Opuść klub",
                "Czy na pewno chcesz opuścić klub?",
                "Tak", "Anuluj");

            if (!confirm) return;

            var result = await supabaseDbService.LeaveClubAsync();

            switch (result)
            {
                case LeaveClubResult.Left:
                    await DisplayAlert("Sukces", "Opuściłeś klub.", "OK");
                    break;
                case LeaveClubResult.AdminTransferred:
                    await DisplayAlert("Sukces", "Opuściłeś klub. Rola admina została przekazana innemu członkowi.", "OK");
                    break;
                case LeaveClubResult.ClubDeleted:
                    await DisplayAlert("Sukces", "Byłeś jedynym członkiem — klub został usunięty.", "OK");
                    break;
                case LeaveClubResult.Error:
                    await DisplayAlert("Błąd", "Nie udało się opuścić klubu.", "OK");
                    return;
            }

            LoadMembers();
        }
    }

    private async void OnCreateClubClicked(object sender, EventArgs e)
    {
        var profile = await supabaseDbService.GetCurrentUserProfileAsync();
        if (profile == null)
        {
            await DisplayAlert("Błąd", "Musisz być zalogowany", "OK");
            return;
        }

        string clubName = await DisplayPromptAsync("Stwórz klub", "Podaj nazwę nowego klubu:");
        if (string.IsNullOrWhiteSpace(clubName))
            return;

        var createdId = await supabaseDbService.CreateClubAsync(clubName, profile.Id);

        if (!string.IsNullOrEmpty(createdId))
        {
            await DisplayAlert("Sukces", $"Klub \"{clubName}\" został utworzony!", "OK");
            LoadMembers();
        }
        else
        {
            await DisplayAlert("Błąd", $"Nie udało się utworzyć klubu o nazwie {clubName}", "OK");
        }
    }

    private async void LoadMembers()
    {
        try
        {
            var profile = await supabaseDbService.GetCurrentUserProfileAsync();
            if (profile == null)
            {
                await DisplayAlert("Błąd", "Musisz być zalogowany", "OK");
                return;
            }

            if (string.IsNullOrEmpty(profile.Club_id))
            {
                // brak klubu
                ClubLayout.IsVisible = false;
                JoinLayout.IsVisible = true;
                MoreButton.IsEnabled = false;
                return;
            }

            // w klubie
            ClubLayout.IsVisible = true;
            JoinLayout.IsVisible = false;
            MoreButton.IsEnabled = true;

            var clubResult = await MauiProgram.SupabaseClient
                .From<Club>()
                .Where(c => c.Id == profile.Club_id)
                .Get();

            var club = clubResult.Models.FirstOrDefault();
            if (club == null)
            {
                await DisplayAlert("Błąd", "Nie znaleziono klubu", "OK");
                return;
            }

            var members = await supabaseDbService.GetProfilesForClubAsync(profile.Club_id);

            var list = new List<ClubMemberViewModel>();

            foreach (var m in members)
            {
                bool isTrainer = await supabaseDbService.IsTrainerAsync(profile.Club_id, m.Id);

                list.Add(new ClubMemberViewModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    BorderColor = (m.Id == profile.Id) ? Colors.Green : Colors.Transparent,
                    IsAdmin = (m.Id == club.AdminId),
                    IsTrainer = isTrainer,
                    IsMoreOptionsVisible = (club.AdminId == profile.Id && m.Id != profile.Id)
                });
            }

            MembersList.ItemsSource = list;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się pobrać listy członków: {ex.Message}", "OK");
        }
    }

    private async void OnMemberMoreOptionsClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is ClubMemberViewModel member)
        {
            var profile = await supabaseDbService.GetCurrentUserProfileAsync();
            if (profile == null) return;

            var clubResult = await MauiProgram.SupabaseClient
                .From<Club>()
                .Where(c => c.Id == profile.Club_id)
                .Get();

            var club = clubResult.Models.FirstOrDefault();
            if (club == null) return;

            string action = await DisplayActionSheet(
                $"Opcje dla {member.Name}",
                "Anuluj",
                null,
                member.IsTrainer ? "Usuń rolę trenera" : "Nadaj rolę trenera"
            );

            if (action == "Nadaj rolę trenera")
            {
                await supabaseDbService.SetTrainerAsync(club.Id, member.Id);
            }
            else if (action == "Usuń rolę trenera")
            {
                await supabaseDbService.RemoveTrainerAsync(club.Id, member.Id);
            }

            LoadMembers();
        }
    }


    private async void OnItemTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is ClubMemberViewModel member)
        {
            var memberProfile = await supabaseDbService.GetProfileByIdAsync(member.Id);
            if (memberProfile == null) return;

            var currentProfile = await supabaseDbService.GetCurrentUserProfileAsync();
            if (currentProfile == null) return;

            var clubResult = await MauiProgram.SupabaseClient
                .From<Club>()
                .Where(c => c.Id == currentProfile.Club_id)
                .Get();

            var club = clubResult.Models.FirstOrDefault();

            bool isAdmin = club?.AdminId == currentProfile.Id;
            bool isTrainer = await supabaseDbService.IsTrainerAsync(currentProfile.Club_id, currentProfile.Id);
            bool isOwnProfile = member.Id == currentProfile.Id;

            if (!isOwnProfile && (isAdmin || isTrainer))
            {
                // Admin lub trener widzi TabbedPage z profilem i statystykami
                await Navigation.PushAsync(new MemberDetailPage(memberProfile));
            }
            else
            {
                // Zwykły użytkownik albo własny profil - tylko profil
                await Navigation.PushAsync(new ProfilePage(memberProfile, isReadOnly: true));
            }
        }
    }



}
