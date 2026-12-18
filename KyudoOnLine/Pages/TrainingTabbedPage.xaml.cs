using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;

namespace KyudoOnLine.Pages;

public partial class TrainingTabbedPage : TabbedPage
{
	public TrainingTabbedPage(TrainingSession trainingSession, SupabaseDbService db)
	{
		InitializeComponent();

        var shotspage = new TrainingDetails(trainingSession, db);
        shotspage.Title = "Strza³y";
        shotspage.IconImageSource = "arrow.png";

        var hasetsupage = new HasetsuEvaluationPage(trainingSession, db);
        hasetsupage.Title = "Hasetsu";
        hasetsupage.IconImageSource = "bow.png";


        Children.Add(shotspage);
        Children.Add(hasetsupage);
    }
}