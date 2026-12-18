using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using SupabaseAuthApp;

namespace KyudoOnLine.Pages;

public partial class HasetsuEvaluationPage : ContentPage
{
    private readonly SupabaseDbService _dbService;
    private readonly TrainingSession _session;
    private string currentProfileId = string.Empty;
    private HasetsuEvaluation? _currentEvaluation;

    private static readonly string[] HasetsuOrder = {
    "Ashibumi", "Dozukuri", "Yugamae", "Uchiokoshi",
    "Hikiwake", "Kai", "Hanare", "Zanshin"};
    public HasetsuEvaluationPage(TrainingSession trainingSession, SupabaseDbService db)
    {
        InitializeComponent();
        _session = trainingSession;
        _dbService = db;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProfileAndEvaluationAsync();
    }

    private async Task LoadProfileAndEvaluationAsync()
    {
        var profile = await _dbService.GetCurrentUserProfileAsync();
        if (profile == null) return;

        currentProfileId = profile.Id;

        // Pobranie istniejącej oceny
        var response = await MauiProgram.SupabaseClient
            .From<HasetsuEvaluation>()
            .Where(h => h.TrainingSessionId == _session.Id && h.ProfileId == currentProfileId)
            .Get();

        _currentEvaluation = response.Models.FirstOrDefault();

        if (_currentEvaluation == null)
        {
            // Jeśli brak oceny -> zainicjuj pustą
            _currentEvaluation = new HasetsuEvaluation
            {
                TrainingSessionId = _session.Id,
                ProfileId = currentProfileId,
                Evaluations = GetDefaultEvaluations()
            };
        }

        EvaluationList.ItemsSource = HasetsuOrder
            .Where(key => _currentEvaluation.Evaluations.ContainsKey(key))
            .Select(key => _currentEvaluation.Evaluations[key])
            .ToList();

        UpdateAllGradeButtons();
    }

    private Dictionary<string, EvaluationItem> GetDefaultEvaluations()
    {
        return HasetsuOrder.ToDictionary(
            s => s,
            s => new EvaluationItem { Name = s, Grade = "C", Note = "" }
        );
    }

    private void OnGradeButtonsLoaded(object sender, EventArgs e)
    {
        if (sender is not HorizontalStackLayout container) return;
        if (container.BindingContext is not EvaluationItem evaluationItem) return;

        // Podświetl aktualnie wybraną ocenę
        UpdateGradeButtons(container, evaluationItem.Grade);
    }

    private void OnGradeButton_Clicked(object sender, EventArgs e)
    {
        if (sender is not Button button) return;
        if (button.CommandParameter is not string grade) return;

        // ZAMIANA: nie szukamy Frame → pobieramy EvaluationItem bezpośrednio
        if (button.BindingContext is not EvaluationItem evaluationItem) return;

        evaluationItem.Grade = grade;

        // szukamy najbliższego HorizontalStackLayout z przyciskami
        var parent = button.Parent;
        HorizontalStackLayout? buttonsContainer = null;

        while (parent != null && buttonsContainer == null)
        {
            if (parent is HorizontalStackLayout hStack &&
                hStack.Children.Any(c => c is Border))
            {
                buttonsContainer = hStack;
                break;
            }

            parent = parent.Parent;
        }

        if (buttonsContainer != null)
            UpdateGradeButtons(buttonsContainer, grade);
    }

    private HorizontalStackLayout? FindButtonsContainer(Frame frame)
    {
        if (frame.Content is VerticalStackLayout verticalStack)
        {
            foreach (var child in verticalStack.Children)
            {
                if (child is HorizontalStackLayout hStack &&
                    hStack.Children.Any(c => c is Border))
                {
                    return hStack;
                }
            }
        }
        return null;
    }

    private void UpdateGradeButtons(HorizontalStackLayout container, string selectedGrade)
    {
        foreach (IView child in container.Children)
        {
            if (child is Border border && border.Content is Button button)
            {
                if (button.CommandParameter?.ToString() == selectedGrade)
                {
                    // Wybrany przycisk
                    border.Stroke = new SolidColorBrush(Colors.Green);
                    border.BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#1B5E20")
                        : Color.FromArgb("#C8E6C9");
                    button.TextColor = Colors.Green;
                    button.FontAttributes = FontAttributes.Bold;
                }
                else
                {
                    // Niewybrany przycisk
                    border.Stroke = new SolidColorBrush(Colors.Transparent);
                    border.BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#2A2A2A")
                        : Color.FromArgb("#F5F5F5");
                    button.TextColor = Application.Current?.RequestedTheme == AppTheme.Dark
                        ? Color.FromArgb("#CCCCCC")
                        : Color.FromArgb("#333333");
                    button.FontAttributes = FontAttributes.Bold;
                }
            }
        }
    }

    private void UpdateAllGradeButtons()
    {
        // Ta metoda nie jest już potrzebna, bo używamy OnGradeButtonsLoaded
        // Można ją usunąć lub zostawić pustą
    }

    private async void SaveEvaluation_Clicked(object sender, EventArgs e)
    {
        try
        {
            if (_currentEvaluation == null) return;

            _currentEvaluation.UpdatedAt = DateTime.UtcNow;

            if (string.IsNullOrEmpty(_currentEvaluation.Id))
            {
                // nowa ocena
                await MauiProgram.SupabaseClient.From<HasetsuEvaluation>().Insert(_currentEvaluation);
            }
            else
            {
                // aktualizacja
                await MauiProgram.SupabaseClient.From<HasetsuEvaluation>().Update(_currentEvaluation);
            }

            await LoadProfileAndEvaluationAsync();
            await DisplayAlert("Sukces", "Ocena została zapisana", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się zapisać: {ex.Message}", "OK");
        }
    }
}