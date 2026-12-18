using SupabaseAuthApp;
using KyudoOnLine;
using KyudoOnLine.Model;
using KyudoOnLine.Pages;
using KyudoOnLine.Model.Service;

namespace KyudoOnLine
{
    public partial class MainPage : ContentPage
    {
        private readonly SupabaseDbService supabaseDbService;
        private TrainingSession? currentTraining;

        public MainPage()
        {
            InitializeComponent();
            supabaseDbService = new SupabaseDbService();

        }
        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadMainInfo();
            LoadEvaluationsStatsAsync();
        }

        private async Task LoadEvaluationsStatsAsync()
        {
            try
            {
                var profile = await supabaseDbService.GetCurrentUserProfileAsync();
                if (profile == null) return;

                var today = DateTime.UtcNow.Date;
                var monthAgo = today.AddMonths(-1);
                var twoMonthsAgo = today.AddMonths(-2);

                // Pobieramy oceny z ostatnich 2 miesięcy
                var evaluations = await MauiProgram.SupabaseClient
                    .From<HasetsuEvaluation>()
                    .Where(e => e.ProfileId == profile.Id)
                    .Get();

                var evals = evaluations.Models ?? new List<HasetsuEvaluation>();
                if (!evals.Any())
                {
                    LowestGradeLabel.Text = "Brak danych";
                    HighestGradeLabel.Text = "Brak danych";
                    DropGradeLabel.Text = "Brak danych";
                    return;
                }

                double GradeToNumber(string grade) => grade switch
                {
                    "A" => 5,
                    "B" => 4,
                    "C" => 3,
                    "D" => 2,
                    "E" => 1,
                    _ => 0
                };

                // Pobierz treningi dla tych ocen
                var trainingIds = evals.Select(e => e.TrainingSessionId).Distinct().ToList();
                var trainings = new Dictionary<string, TrainingSession>();
                foreach (var id in trainingIds)
                {
                    var training = await supabaseDbService.GetTrainingSessionAsync(id);
                    if (training != null)
                        trainings[id] = training;
                }

                // Zbierz oceny dla każdego kroku z ostatnich 2 miesięcy
                var stepGrades = new Dictionary<string, List<(DateTime Date, double Grade)>>();

                foreach (var eval in evals)
                {
                    if (!trainings.ContainsKey(eval.TrainingSessionId)) continue;

                    var trainingDate = trainings[eval.TrainingSessionId].Date;

                    foreach (var stepEvaluation in eval.Evaluations)
                    {
                        var stepName = stepEvaluation.Key;
                        var gradeValue = GradeToNumber(stepEvaluation.Value.Grade);

                        if (!stepGrades.ContainsKey(stepName))
                            stepGrades[stepName] = new List<(DateTime, double)>();

                        stepGrades[stepName].Add((trainingDate, gradeValue));
                    }
                }

                // Oblicz średnie dla każdego kroku w ostatnim miesiącu
                var lastMonthAverages = new Dictionary<string, double>();
                foreach (var step in stepGrades)
                {
                    var lastMonthGrades = step.Value
                        .Where(g => g.Date >= monthAgo)
                        .Select(g => g.Grade)
                        .ToList();

                    if (lastMonthGrades.Any())
                        lastMonthAverages[step.Key] = lastMonthGrades.Average();
                }

                if (!lastMonthAverages.Any())
                {
                    LowestGradeLabel.Text = "Brak danych";
                    HighestGradeLabel.Text = "Brak danych";
                    DropGradeLabel.Text = "Brak danych";
                    return;
                }

                // Znajdź najwyższą i najniższą średnią
                var highestStep = lastMonthAverages.OrderByDescending(x => x.Value).First();
                var lowestStep = lastMonthAverages.OrderBy(x => x.Value).First();

                // Oblicz spadki w porównaniu do poprzedniego miesiąca
                var biggestDrop = 0.0;
                string biggestDropStep = null;

                foreach (var step in stepGrades)
                {
                    var previousMonthGrades = step.Value
                        .Where(g => g.Date >= twoMonthsAgo && g.Date < monthAgo)
                        .Select(g => g.Grade)
                        .ToList();

                    var currentMonthGrades = step.Value
                        .Where(g => g.Date >= monthAgo)
                        .Select(g => g.Grade)
                        .ToList();

                    if (previousMonthGrades.Any() && currentMonthGrades.Any())
                    {
                        var previousAvg = previousMonthGrades.Average();
                        var currentAvg = currentMonthGrades.Average();
                        var drop = previousAvg - currentAvg;

                        if (drop > biggestDrop)
                        {
                            biggestDrop = drop;
                            biggestDropStep = step.Key;
                        }
                    }
                }

                // Ustaw wyniki
                HighestGradeLabel.Text = $"{highestStep.Key}: {highestStep.Value:F2}";
                LowestGradeLabel.Text = $"{lowestStep.Key}: {lowestStep.Value:F2}";
                DropGradeLabel.Text = biggestDropStep != null
                    ? $"{biggestDropStep}: spadek o {biggestDrop:F2}"
                    : "Brak danych o spadkach";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd LoadEvaluationsStatsAsync: {ex.Message}");
                LowestGradeLabel.Text = "Błąd";
                HighestGradeLabel.Text = "Błąd";
                DropGradeLabel.Text = "Błąd";
            }
        }

        private async void LoadMainInfo()
        {
            // Dzisiejsza data
            TodayDateLabel.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy");

            // Najbliższy trening
            var nextTraining = await supabaseDbService.GetNextTrainingAsync();
            currentTraining = nextTraining;

            if (nextTraining == null)
            {
                NextTrainingLabel.Text = "Brak";
                TrainingLocationLabel.Text = "";
                GoToTrainingButton.IsVisible = false;
                return;
            }

            var daysDiff = (nextTraining.Date.Date - DateTime.Now.Date).Days;
            if (daysDiff == 0)
                NextTrainingLabel.Text = "Dzisiaj";
            else
                NextTrainingLabel.Text = $"{daysDiff} dni";

            TrainingLocationLabel.Text = nextTraining.Where;

            // pokaż przycisk, skoro trening istnieje
            GoToTrainingButton.IsVisible = true;
        }

        private async void GoToTrainingButton_Clicked(object sender, EventArgs e)
        {
            if (currentTraining != null)
            {
                await Navigation.PushAsync(new TrainingTabbedPage(currentTraining, supabaseDbService));
            }
        }



    }
}
