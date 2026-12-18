using CommunityToolkit.Maui.Views;

namespace KyudoOnLine.Pages;

public partial class TabPage : TabbedPage
{
    public TabPage()
    {
        InitializeComponent();



        var trainingPage = App.Services.GetRequiredService<TrainingCalendar>();
        trainingPage.Title = "Kalendarz";
        trainingPage.IconImageSource = "calendar.png";

        var profilePage = App.Services.GetRequiredService<ProfilePage>();
        profilePage.Title = "Profil";
        profilePage.IconImageSource = "account.png";

        var clubPage = App.Services.GetRequiredService<ClubPage>();
        clubPage.Title = "Klub";
        clubPage.IconImageSource = "club.png";

        var mainPage = App.Services.GetRequiredService<MainPage>();
        mainPage.Title = "Start";
        mainPage.IconImageSource = "home.png";

        var statpage = App.Services.GetRequiredService<StatisticsPage>();
        statpage.Title = "Statystyki";
        statpage.IconImageSource = "stats.png";


        Children.Add(clubPage);
        Children.Add(statpage);
        Children.Add(mainPage);
        Children.Add(trainingPage);
        Children.Add(profilePage);

        CurrentPage = mainPage;

       


        
    }
}
