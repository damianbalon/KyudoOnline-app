using KyudoOnLine.Model;

namespace KyudoOnLine.Pages;

public partial class MemberDetailPage : TabbedPage
{
    public MemberDetailPage(Profile memberProfile)
    {
        InitializeComponent();
        Title = memberProfile.Name;

        var profilePage = new ProfilePage(memberProfile, isReadOnly: true);
        profilePage.Title = "Profil";
        profilePage.IconImageSource = "person.png";

        var statsPage = new StatisticsPage(memberProfile.Id);
        statsPage.Title = "Statystyki";
        statsPage.IconImageSource = "chart.png";

        Children.Add(profilePage);
        Children.Add(statsPage);
    }
}