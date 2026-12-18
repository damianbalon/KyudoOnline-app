using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using SupabaseAuthApp;

namespace KyudoOnLine;

public partial class TrainingAdd : ContentPage
{
    private readonly SupabaseDbService supabaseDbService;
    private DateTime CurrentDate;
    private string currentProfileId = string.Empty;
    private string curentClubId = null;

    public TrainingAdd(SupabaseDbService dbService, DateTime currentDate)
    {
        CurrentDate = currentDate;
        supabaseDbService = dbService;
        InitializeComponent();

        // Obs³uguje zmiany w TimePickerze
        startTimePicker.PropertyChanged += StartTimePicker_PropertyChanged;

        // Za³aduj ID aktualnego profilu przy inicjalizacji
        currentProfileId = MauiProgram.SupabaseClient.Auth.CurrentUser?.Id;
    }

    public TrainingAdd(SupabaseDbService dbServicec, DateTime currentDatec, string curentClubId) : this(dbServicec, currentDatec) 
    {
        this.curentClubId = curentClubId;
    }

    // Sprawdzanie, czy czas zakoñczenia nie jest wczeœniejszy ni¿ czas rozpoczêcia
    private void StartTimePicker_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "SelectedTime")
        {
            if (startTimePicker.SelectedTime > endTimePicker.SelectedTime)
            {
                endTimePicker.SelectedTime = startTimePicker.SelectedTime;
            }
        }
    }

    

    private async void OnAddClicked(object sender, EventArgs e)
    {
        try
        {
            // SprawdŸ czy miejsce jest wype³nione
            string place = placeEntry.Text?.Trim();
            if (string.IsNullOrWhiteSpace(place))
            {
                await DisplayAlert("B³¹d", "Proszê wprowadziæ nazwê miejsca", "OK");
                return;
            }

            // SprawdŸ czy mamy ID profilu
            if (string.IsNullOrEmpty(currentProfileId))
            {
                await DisplayAlert("B³¹d", "Nie mo¿na zidentyfikowaæ u¿ytkownika. Spróbuj siê wylogowaæ i zalogowaæ ponownie.", "OK");
                return;
            }

            // SprawdŸ poprawnoœæ czasu
            var startTime = (TimeSpan)startTimePicker.SelectedTime;
            var endTime = (TimeSpan)endTimePicker.SelectedTime;

            if (startTime >= endTime)
            {
                await DisplayAlert("B³¹d", "Czas zakoñczenia musi byæ póŸniejszy ni¿ czas rozpoczêcia", "OK");
                return;
            }

            // Wy³¹cz przycisk podczas zapisywania
            if (sender is Button button)
            {
                button.IsEnabled = false;
                button.Text = "Zapisywanie...";
            }

            
            var trainingSession = new TrainingSession()
            {
                Date = CurrentDate.Date, // Upewnij siê, ¿e u¿ywamy tylko czêœci z dat¹
                Where = place,
                StartTime = startTime,
                EndTime = endTime,
                ProfileId = currentProfileId,
                ClubId = null, // Na razie tylko treningi osobiste
                Rating = 0, // Domyœlna ocena
                CreatedAt = DateTime.UtcNow
            };

            if (curentClubId != null)
            {
                trainingSession.ProfileId = null;
                trainingSession.ClubId = curentClubId;
            }
            


                //await DisplayAlert("Sukces", $"Dodawanie treningu dla profilu: {currentProfileId}", "OK");
                //await DisplayAlert("Sukces", $"Data: {CurrentDate:yyyy-MM-dd}, Miejsce: {place}", "OK");
                //await DisplayAlert("Sukces", $"Czas: {startTime} - {endTime}", "OK");

                // Zapisz trening do bazy danych
                string trainingId = await supabaseDbService.AddTrainingAsync(trainingSession);

            if (!string.IsNullOrEmpty(trainingId))
            {
                //await DisplayAlert("Sukces", $"Trening dodany pomyœlnie z ID: {trainingId}", "OK");


                // Poka¿ komunikat o sukcesie
                await DisplayAlert("Sukces", "Trening zosta³ dodany pomyœlnie", "OK");

                // Wróæ do poprzedniej strony
                await Navigation.PopAsync();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("B³¹d podczas dodawania treningu - puste ID");
                await DisplayAlert("B³¹d", "Nie uda³o siê dodaæ treningu. Spróbuj ponownie.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"B³¹d w OnAddClicked: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");

            await DisplayAlert("B³¹d", $"Wyst¹pi³ nieoczekiwany b³¹d: {ex.Message}", "OK");
        }
        finally
        {
            // Przywróæ przycisk do normalnego stanu
            if (sender is Button button)
            {
                button.IsEnabled = true;
                button.Text = "Zapisz Trening";
            }
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Upewnij siê, ¿e mamy aktualny profil przy ka¿dym wyœwietleniu strony
        if (string.IsNullOrEmpty(currentProfileId))
        {
            currentProfileId = MauiProgram.SupabaseClient.Auth.CurrentUser?.Id;
        }
    }
}
