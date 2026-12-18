using CommunityToolkit.Maui;
using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using KyudoOnLine.Pages;
using Microsoft.Maui.Controls;
using SupabaseAuthApp;
using Syncfusion.Maui.Calendar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KyudoOnLine
{
    public partial class TrainingCalendar : ContentPage
    {
        public DateTime CurrentDate { get; set; } = DateTime.Today;
        private SfCalendar calendar;
        private readonly SupabaseDbService supabaseDbService;
        List<TrainingSession> sessions = new();

        private string currentProfileId = string.Empty;
        private string? currentClubId;
        private bool fromClub = false;

        public TrainingCalendar(SupabaseDbService dbService)
        {
            try
            {
                InitializeComponent();
                supabaseDbService = dbService;
                BindingContext = this;
                UpdateDateDisplay();
                SetupCalendar();
            }
            catch (Exception ex)
            {
                Task.Run(async () =>
                {
                    await DisplayAlert("B£¥D KONSTRUKTOR", $"B³¹d w konstruktorze TrainingCalendar: {ex.Message}\n\nStack trace: {ex.StackTrace}", "OK");
                });
                throw; // Re-throw ¿eby aplikacja nie dzia³a³a w niepoprawnym stanie
            }
        }



        public TrainingCalendar() : this(App.Services.GetRequiredService<SupabaseDbService>())
        {
            
        }

        public TrainingCalendar(bool fromClub): this()
        {
            this.fromClub = fromClub;
        }


        private void UpdateDateDisplay()
        {
            try
            {
                if (DateLabel != null)
                {
                    DateLabel.Text = CurrentDate.ToString("dddd, d MMMM");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w UpdateDateDisplay: {ex.Message}");
            }
        }

        private void SetupCalendar()
        {
            try
            {
                calendar = new SfCalendar
                {
                    SelectionMode = CalendarSelectionMode.Single,
                    MinimumDate = DateTime.Today.AddYears(-1),
                    MaximumDate = DateTime.Today.AddYears(1),
                    SelectedDate = CurrentDate,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    BackgroundColor = Color.FromHex("#E8E8E8")
                };

                calendar.SelectionChanged += SfCalendar_DateSelectionChanged;

                if (CalendarPopup != null)
                {
                    CalendarPopup.ContentTemplate = new DataTemplate(() => calendar);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w SetupCalendar: {ex.Message}");
                throw;
            }
        }

        private void DateFrame_Tapped(object sender, EventArgs e)
        {
            try
            {
                var anim = new Animation(v => DateFrame.Scale = v, 1, 1.05, Easing.SpringOut);
                anim.Commit(DateFrame, "PulseAnimation", 16, 200, null, (v, c) => DateFrame.Scale = 1);

                Dispatcher.Dispatch(async () =>
                {
                    await Task.Delay(200);
                    CalendarPopup?.Show();
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w DateFrame_Tapped: {ex.Message}");
            }
        }

        private async void SfCalendar_DateSelectionChanged(object sender, CalendarSelectionChangedEventArgs e)
        {
            try
            {
                if (e.NewValue is DateTime selectedDate)
                {
                    CurrentDate = selectedDate;
                    UpdateDateDisplay();
                    await PopulateTrainingEvents(selectedDate);
                    CalendarPopup?.Dismiss();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w SfCalendar_DateSelectionChanged: {ex.Message}");
            }
        }

        private async void TodayButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                CurrentDate = DateTime.Today;
                if (calendar != null)
                {
                    calendar.SelectedDate = CurrentDate;
                }
                UpdateDateDisplay();
                await PopulateTrainingEvents(CurrentDate);
                CalendarPopup?.Dismiss();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w TodayButton_Clicked: {ex.Message}");
            }
        }

        private async Task LoadCurrentProfileAsync()
        {
            try
            {
                var user = MauiProgram.SupabaseClient?.Auth?.CurrentUser;
                if (user == null)
                {
                    await DisplayAlert("Debug", "Brak zalogowanego u¿ytkownika", "OK");
                    currentProfileId = string.Empty;
                    currentClubId = null;
                    return;
                }
                currentClubId = null;
                // await DisplayAlert("Debug", $"£adowanie profilu dla u¿ytkownika: {user.Id}", "OK");

                var response = await MauiProgram.SupabaseClient
                    .From<Profile>()
                    .Where(p => p.Id == user.Id)
                    .Get();

                var profileResult = response?.Models?.FirstOrDefault();

                if (profileResult != null)
                {
                    currentProfileId = profileResult.Id;
                    currentClubId = profileResult.Club_id;
                   // await DisplayAlert("Debug", $"Za³adowano profil - ID: {currentProfileId}, Club: {currentClubId}", "OK");
                }
                else
                {
                    await DisplayAlert("Debug", "Nie znaleziono profilu w bazie danych", "OK");
                    currentProfileId = string.Empty;
                    currentClubId = null;
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("B£¥D", $"B³¹d pobierania profilu: {ex.Message}\n\nStack: {ex.StackTrace}", "OK");
                currentProfileId = string.Empty;
                currentClubId = null;
            }
        }

        private CancellationTokenSource? _populateCancellationToken;

        private async Task PopulateTrainingEvents(DateTime date)
        {
            try
            {
               
                _populateCancellationToken?.Cancel();
                _populateCancellationToken = new CancellationTokenSource();
                var token = _populateCancellationToken.Token;

                if (TrainingEventsLayout == null || EmptyStateLabel == null)
                {
                    await DisplayAlert("B£¥D", "TrainingEventsLayout lub EmptyStateLabel jest null", "OK");
                    return;
                }

               
                var children = TrainingEventsLayout.Children.ToList();
                foreach (var child in children)
                {
                    if (child != EmptyStateLabel)
                        TrainingEventsLayout.Children.Remove(child);
                }

                bool hasEvents = false;

                if (sessions.Count == 0)
                {

                   


                    if (!string.IsNullOrEmpty(currentProfileId) && fromClub == false)
                    {
                        var byProfile = await supabaseDbService.GetTrainingsForProfileAsync(currentProfileId);
                        token.ThrowIfCancellationRequested();

                        if (byProfile != null && byProfile.Any())
                        {
                            sessions.AddRange(byProfile);
                        }
                    }


                    if (!string.IsNullOrEmpty(currentClubId))
                    {
                        var byClub = await supabaseDbService.GetTrainingsForClubAsync(currentClubId);
                        token.ThrowIfCancellationRequested();

                        if (byClub != null && byClub.Any())
                        {
                            sessions.AddRange(byClub);
                        }
                    }
                }

                List<TrainingSession> sessions_today = new();

                sessions_today = sessions
                    .Where(s => s != null && s.Date.Date == date.Date)
                    .GroupBy(s => s.Id)
                    .Select(g => g.First())
                    .ToList();


                token.ThrowIfCancellationRequested();

                foreach (var session in sessions_today)
                {
                    try
                    {
                        string whereText = !string.IsNullOrWhiteSpace(session.Where) ? session.Where : "Nieznane miejsce";
                        string timeText = FormatTime(session.StartTime);

                        AddTrainingEvent(whereText, timeText, "#3A4D50", session);
                        hasEvents = true;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"B³¹d dodawania wydarzenia treningu: {ex.Message}");
                    }
                }

                EmptyStateLabel.IsVisible = !hasEvents;
            }
            catch (OperationCanceledException)
            {

            }
            catch (Exception ex)
            {
                await DisplayAlert("B£¥D KRYTYCZNY", $"B³¹d w PopulateTrainingEvents: {ex.Message}\n\nStack: {ex.StackTrace}", "OK");

                if (EmptyStateLabel != null)
                    EmptyStateLabel.IsVisible = true;
            }
        }


        private string FormatTime(TimeSpan startTime)
        {
            try
            {
                if (startTime != default(TimeSpan))
                    return startTime.ToString(@"hh\:mm");
                else
                    return "--:--";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d formatowania czasu: {ex.Message}");
                return "--:--";
            }
        }

        private void AddTrainingEvent(string title, string time, string color, TrainingSession session)
        {
            try
            {
                Color GetThemeColor(Color light, Color dark)
                {
                    return Application.Current!.RequestedTheme == AppTheme.Dark ? dark : light;
                }

                var eventFrame = new Frame
                {
                    CornerRadius = 10,
                    Padding = new Thickness(12),
                    HasShadow = true,
                    BindingContext = session,

                    // Kolory dostosowane do motywu
                    BorderColor = GetThemeColor(
                        Color.FromArgb(color).WithAlpha(0.5f),   // jasny motyw
                        Color.FromArgb(color).WithAlpha(0.7f)    // ciemny motyw (trochê mocniejszy dla kontrastu)
                    ),
                    BackgroundColor = GetThemeColor(
                        Color.FromArgb(color).WithAlpha(0.1f),   // jasny motyw
                        Color.FromArgb(color).WithAlpha(0.2f)    // ciemny motyw (¿eby by³o widocznie na czarnym tle)
                    )
                };


                var grid = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                        new ColumnDefinition { Width = GridLength.Auto }
                    }
                };

                var titleLabel = new Label
                {
                    Text = title,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = GetThemeColor(Colors.Black, Colors.White), 
                    VerticalOptions = LayoutOptions.Center
                };

                var timeLabel = new Label
                {
                    Text = time,
                    TextColor = GetThemeColor(Color.FromArgb("#666666"), Colors.White), 
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center
                };

                grid.Add(titleLabel, 0, 0);
                grid.Add(timeLabel, 1, 0);
                eventFrame.Content = grid;

                var tap = new TapGestureRecognizer();
                tap.Tapped += OnTrainingEventTapped;
                eventFrame.GestureRecognizers.Add(tap);

                eventFrame.Opacity = 0;
                eventFrame.TranslationY = 20;

                if (TrainingEventsLayout != null)
                {
                    TrainingEventsLayout.Children.Add(eventFrame);

                    Dispatcher.Dispatch(async () =>
                    {
                        try
                        {
                            await Task.WhenAll(
                                eventFrame.FadeTo(1, 300, Easing.SinInOut),
                                eventFrame.TranslateTo(0, 0, 300, Easing.SinInOut)
                            );
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"B³¹d animacji: {ex.Message}");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w AddTrainingEvent: {ex.Message}");
            }
        }

        private async void PrevDayButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                CurrentDate = CurrentDate.AddDays(-1);
                if (calendar != null)
                    calendar.SelectedDate = CurrentDate;
                UpdateDateDisplay();
                await PopulateTrainingEvents(CurrentDate); 
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w PrevDayButton_Clicked: {ex.Message}");
            }
        }

        private async void NextDayButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                CurrentDate = CurrentDate.AddDays(1);
                if (calendar != null)
                    calendar.SelectedDate = CurrentDate;
                UpdateDateDisplay();
                await PopulateTrainingEvents(CurrentDate);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w NextDayButton_Clicked: {ex.Message}");
            }
        }


        private async void OnTrainingEventTapped(object sender, EventArgs e)
        {
            try
            {
                if (sender is Frame frame && frame.BindingContext is TrainingSession session)
                {
                    await frame.ScaleTo(0.95, 100, Easing.CubicOut);
                    await frame.ScaleTo(1, 100, Easing.CubicIn);
                    try
                    {
                        await Navigation.PushAsync(new TrainingTabbedPage(session, supabaseDbService));
                    }
                    catch (Exception ex)
                    {
                        await DisplayAlert("B³¹d", ex.ToString(), "OK");
                    }

                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w OnTrainingEventTapped: {ex.Message}");
            }
        }

        private async void OnFrameTapped(object sender, EventArgs e)
        {
            try
            {
                if(!fromClub)
                    await Navigation.PushAsync(new TrainingAdd(supabaseDbService, CurrentDate));

                if(fromClub)
                    await Navigation.PushAsync(new TrainingAdd(supabaseDbService, CurrentDate, currentClubId));

            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"B³¹d w OnFrameTapped: {ex.Message}");
            }
        }

        protected override async void OnAppearing()
        {
            try
            {
                base.OnAppearing();

                if (DateFrame != null)
                {
                    DateFrame.Scale = 0.8;
                    DateFrame.Opacity = 0;

                    var anim = new Animation();
                    anim.Add(0, 0.5, new Animation(v => DateFrame.Scale = v, 0.8, 1, Easing.SpringOut));
                    anim.Add(0, 1, new Animation(v => DateFrame.Opacity = v, 0, 1));
                    anim.Commit(DateFrame, "EntryAnimation", 16, 500);
                }
                sessions.Clear();

                await LoadCurrentProfileAsync();
                await PopulateTrainingEvents(CurrentDate); 
            }
            catch (Exception ex)
            {
                await DisplayAlert("B£¥D KRYTYCZNY", $"B³¹d w OnAppearing: {ex.Message}\n\nStack: {ex.StackTrace}", "OK");
            }
        }


    }
}