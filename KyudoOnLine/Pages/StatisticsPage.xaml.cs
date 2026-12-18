using KyudoOnLine.Model;
using ScottPlot;
using SupabaseAuthApp;
using Microsoft.Maui.Graphics;
using KyudoOnLine.Model.Service;

namespace KyudoOnLine.Pages
{
    public partial class StatisticsPage : ContentPage
    {
        private SupabaseDbService _dbService;
        private List<Shot> _shots = new();
        private List<HasetsuEvaluation> _evaluations = new();
        private float _matoOpacity = 0.3f;
        private const int HEATMAP_RESOLUTION = 100;
        private const double SIGMA = 10;
        private string _targetProfileId = null;

        public StatisticsPage()
        {
            InitializeComponent();
            Init();
        }

        public StatisticsPage(string profileId)
        {
            InitializeComponent();
            _targetProfileId = profileId;
            Init();
        }

        private void Init()
        {
            _dbService = new SupabaseDbService();
            TargetView.SizeChanged += (_, __) => GenerateHeatmap();

            EndDatePicker.Date = DateTime.Now;
            StartDatePicker.Date = DateTime.Now.AddDays(-30);

            TargetView.Drawable = new TargetOnlyDrawable(_matoOpacity);

            HeatmapPlot.Plot.Title("Rozkład strzałów");
            HeatmapPlot.Plot.Axes.SetLimits(0, HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION);
            HeatmapPlot.Plot.HideGrid();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadData();
        }

        private async void LoadDataClicked(object sender, EventArgs e)
        {
            await LoadData();
        }

        private async void OnDateSelected(object sender, EventArgs e)
        {
            UpdateDateConstraints();
            await LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                string profileId;

                if (_targetProfileId != null)
                {
                    profileId = _targetProfileId;
                }
                else
                {
                    var profile = await _dbService.GetCurrentUserProfileAsync();
                    if (profile == null) return;
                    profileId = profile.Id;
                }

                var start = StartDatePicker.Date.ToString("yyyy-MM-dd");
                var end = EndDatePicker.Date.ToString("yyyy-MM-dd");

                var trainingsResponse = await MauiProgram.SupabaseClient
                    .From<TrainingSession>()
                    .Filter("profile_id", Supabase.Postgrest.Constants.Operator.Equals, profileId)
                    .Filter("date", Supabase.Postgrest.Constants.Operator.GreaterThanOrEqual, start)
                    .Filter("date", Supabase.Postgrest.Constants.Operator.LessThanOrEqual, end)
                    .Get();

                var trainings = trainingsResponse.Models?.ToList() ?? new List<TrainingSession>();
                var trainingIds = trainings.Select(t => t.Id).ToList();

                if (!trainingIds.Any())
                {
                    _shots = new List<Shot>();
                    _evaluations = new List<HasetsuEvaluation>();
                    GenerateHeatmap();
                    UpdateShotStatistics();
                    UpdateAverageGrades();
                    return;
                }

                var shotsResponse = await MauiProgram.SupabaseClient
                    .From<Shot>()
                    .Filter("profile_id", Supabase.Postgrest.Constants.Operator.Equals, profileId)
                    .Filter("training_session_id", Supabase.Postgrest.Constants.Operator.In,
                        trainingIds.Select(id => id.ToString()).ToArray())
                    .Get();

                _shots = shotsResponse.Models?.ToList() ?? new List<Shot>();

                var evaluationsResponse = await MauiProgram.SupabaseClient
                    .From<HasetsuEvaluation>()
                    .Filter("profile_id", Supabase.Postgrest.Constants.Operator.Equals, profileId)
                    .Filter("training_session_id", Supabase.Postgrest.Constants.Operator.In,
                        trainingIds.Select(id => id.ToString()).ToArray())
                    .Get();

                _evaluations = evaluationsResponse.Models?.ToList() ?? new List<HasetsuEvaluation>();

                GenerateHeatmap();
                UpdateShotStatistics();
                UpdateAverageGrades();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Błąd", $"Nie udało się wczytać danych: {ex.Message}", "OK");
            }
        }

        private void GenerateHeatmap()
        {
            HeatmapPlot.Plot.Clear();

            float w = (float)TargetView.Width;
            float h = (float)TargetView.Height;
            if (w <= 0 || h <= 0)
            {
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), GenerateHeatmap);
                return;
            }

            if (_shots.Count == 0)
            {
                HeatmapPlot.Refresh();
                return;
            }

            double[,] intensities = new double[HEATMAP_RESOLUTION, HEATMAP_RESOLUTION];

            foreach (var s in _shots)
            {
                int x = (int)Math.Clamp(s.XAxis / w * HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION - 1);
                int y = (int)Math.Clamp(s.YAxis / h * HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION - 1);
                ApplyGaussianIntensity(intensities, x, y);
            }

            var heatmap = HeatmapPlot.Plot.Add.Heatmap(intensities);
            heatmap.Smooth = true;
            heatmap.Colormap = new ScottPlot.Colormaps.Viridis();

            HeatmapPlot.Plot.Layout.Frameless();
            HeatmapPlot.Plot.Axes.Margins(0, 0);
            HeatmapPlot.Plot.Axes.SetLimits(0, HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION);
            HeatmapPlot.Refresh();
        }

        private void ApplyGaussianIntensity(double[,] intensities, int centerX, int centerY)
        {
            int radius = (int)(3 * SIGMA);
            int minX = Math.Max(0, centerX - radius);
            int maxX = Math.Min(HEATMAP_RESOLUTION - 1, centerX + radius);
            int minY = Math.Max(0, centerY - radius);
            int maxY = Math.Min(HEATMAP_RESOLUTION - 1, centerY + radius);

            double sigmaSq = 2 * SIGMA * SIGMA;

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    double distanceSq = Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2);
                    intensities[y, x] += Math.Exp(-distanceSq / sigmaSq);
                }
        }

        private void UpdateShotStatistics()
        {
            if (!_shots.Any())
            {
                TotalShotsLabel.Text = "Łącznie strzałów: 0";
                HitPercentageLabel.Text = "Trafienia: 0%";
                return;
            }

            TotalShotsLabel.Text = $"Łącznie strzałów: {_shots.Count}";

            int hits = _shots.Count(s => IsHit(s.XAxis, s.YAxis));
            double hitPercentage = (double)hits / _shots.Count * 100;
            HitPercentageLabel.Text = $"Trafienia: {hitPercentage:F1}%";
        }

        private void UpdateAverageGrades()
        {
            if (!_evaluations.Any())
            {
                AverageGradesLabel.Text = "Brak danych ocen";
                return;
            }

            var gradeValues = new Dictionary<string, int>
            {
                { "A", 5 }, { "B", 4 }, { "C", 3 }, { "D", 2 }, { "E", 1 }
            };

            var stepAverages = new Dictionary<string, double>();
            var stepCounts = new Dictionary<string, int>();

            foreach (var eval in _evaluations)
            {
                foreach (var step in eval.Evaluations)
                {
                    if (!stepAverages.ContainsKey(step.Key))
                    {
                        stepAverages[step.Key] = 0;
                        stepCounts[step.Key] = 0;
                    }

                    stepAverages[step.Key] += gradeValues[step.Value.Grade];
                    stepCounts[step.Key]++;
                }
            }

            foreach (var step in stepAverages.Keys.ToList())
                stepAverages[step] /= stepCounts[step];

            AverageGradesLabel.Text =
                string.Join("\n", stepAverages.Select(s => $"{s.Key}: {s.Value:F2}"));
        }

        private bool IsHit(int x, int y)
        {
            float centerX = (float)TargetView.Width / 2f;
            float centerY = (float)TargetView.Height / 2f;
            if (centerX <= 0 || centerY <= 0) return false;

            const float sotoKuroRadius = 125f / 1.5f;
            double d = Math.Sqrt(Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2));
            return d <= sotoKuroRadius;
        }

        private void UpdateDateConstraints()
        {
            EndDatePicker.MinimumDate = StartDatePicker.Date;
            StartDatePicker.MaximumDate = EndDatePicker.Date;
        }

        private void OpacitySlider_ValueChanged(object sender, Syncfusion.Maui.Sliders.SliderValueChangedEventArgs e)
        {
            _matoOpacity = (float)e.NewValue;
            TargetView.Drawable = new TargetOnlyDrawable(_matoOpacity);
            TargetView.Invalidate();
        }
    }
}