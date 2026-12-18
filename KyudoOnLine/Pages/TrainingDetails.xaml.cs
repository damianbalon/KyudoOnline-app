using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using KyudoOnLine.Services;
using ScottPlot.Maui;
using SupabaseAuthApp;
using Syncfusion.Maui.Sliders;

namespace KyudoOnLine.Pages;

public partial class TrainingDetails : ContentPage
{
    private readonly SupabaseDbService _dbService;
    private readonly RoboflowService _roboflowService;
    private readonly List<PointF> _tempShotPoints = new();
    private readonly TrainingSession _session;
    private List<PointF> _savedShotPoints = new();
    private bool _isAddingMode = true;
    private float _matoOpacity = 0.3f;
    private const int HEATMAP_RESOLUTION = 100;
    private const double SIGMA = 10;
    private string currentProfileId = string.Empty;
    private bool _isProcessingImage = false;

    public TrainingDetails(TrainingSession trainingSession, SupabaseDbService db)
    {
        InitializeComponent();
        _session = trainingSession;
        _dbService = db;
        _roboflowService = new RoboflowService();

        TargetView.Drawable = new TargetDrawable(_tempShotPoints);
        UpdateModeLabel();

        RemoveShotButton.IsVisible = false;
        SaveShotsButton.IsVisible = false;
        MauiPlot1.IsVisible = false;
        OpacitySlider.IsVisible = false;
        OpacityLabel.IsVisible = false;
        CapturePhotoButton.IsVisible = true;
        PickPhotoButton.IsVisible = true; // Nowy przycisk
        ProcessingIndicator.IsVisible = false;

        MauiPlot1.Plot.Title("Rozkład strzałów");
        MauiPlot1.Plot.Axes.SetLimits(0, HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION);
        MauiPlot1.Plot.HideGrid();

        OpacitySlider.Value = _matoOpacity;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadCurrentProfileAsync();
        await LoadSavedShots();
    }

    private async void CapturePhoto(object sender, EventArgs e)
    {
        if (_isProcessingImage) return;

        try
        {
            if (MediaPicker.Default.IsCaptureSupported)
            {
                var photo = await MediaPicker.Default.CapturePhotoAsync();

                if (photo != null)
                {
                    _isProcessingImage = true;
                    ProcessingIndicator.IsVisible = true;
                    CapturePhotoButton.IsEnabled = false;
                    PickPhotoButton.IsEnabled = false;

                    await ProcessPhotoAsync(photo);
                }
            }
            else
            {
                await DisplayAlert("Błąd", "Aparat nie jest dostępny na tym urządzeniu", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się zrobić zdjęcia: {ex.Message}", "OK");
        }
        finally
        {
            _isProcessingImage = false;
            ProcessingIndicator.IsVisible = false;
            CapturePhotoButton.IsEnabled = true;
            PickPhotoButton.IsEnabled = true;
        }
    }

    // NOWA METODA: Wybierz zdjęcie z galerii
    private async void PickPhotoFromGallery(object sender, EventArgs e)
    {
        if (_isProcessingImage) return;

        try
        {
            if (MediaPicker.Default.IsCaptureSupported)
            {
                var photo = await MediaPicker.Default.PickPhotoAsync();

                if (photo != null)
                {
                    _isProcessingImage = true;
                    ProcessingIndicator.IsVisible = true;
                    CapturePhotoButton.IsEnabled = false;
                    PickPhotoButton.IsEnabled = false;

                    await ProcessPhotoAsync(photo);
                }
            }
            else
            {
                await DisplayAlert("Błąd", "Galeria nie jest dostępna na tym urządzeniu", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Błąd", $"Nie udało się wybrać zdjęcia: {ex.Message}", "OK");
        }
        finally
        {
            _isProcessingImage = false;
            ProcessingIndicator.IsVisible = false;
            CapturePhotoButton.IsEnabled = true;
            PickPhotoButton.IsEnabled = true;
        }
    }

    private async Task ProcessPhotoAsync(FileResult photo)
    {
        System.Diagnostics.Debug.WriteLine("=== ProcessPhotoAsync START ===");

        try
        {
            System.Diagnostics.Debug.WriteLine("Step 1: Checking _roboflowService...");
            if (_roboflowService == null)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: _roboflowService is NULL");
                await DisplayAlert("Błąd", "Serwis Roboflow nie jest dostępny", "OK");
                return;
            }
            System.Diagnostics.Debug.WriteLine("✓ _roboflowService OK");

            System.Diagnostics.Debug.WriteLine("Step 2: Checking photo...");
            if (photo == null)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: photo is NULL");
                await DisplayAlert("Błąd", "Nie udało się zrobić zdjęcia", "OK");
                return;
            }
            System.Diagnostics.Debug.WriteLine($"✓ Photo OK: {photo.FileName}");

            System.Diagnostics.Debug.WriteLine("Step 3: Opening stream...");
            using var stream = await photo.OpenReadAsync();

            if (stream == null || stream.Length == 0)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR: stream is null or empty. Length: {stream?.Length ?? -1}");
                await DisplayAlert("Błąd", "Nie udało się odczytać zdjęcia", "OK");
                return;
            }
            System.Diagnostics.Debug.WriteLine($"✓ Stream OK: {stream.Length} bytes");

            System.Diagnostics.Debug.WriteLine("Step 4: Compressing image...");
            byte[] compressedBytes;
            try
            {
                compressedBytes = await PlatformImageHelper.CompressImageTo640Async(stream);
                System.Diagnostics.Debug.WriteLine($"✓ Compression OK: {compressedBytes?.Length ?? 0} bytes");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR: Compression failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                await DisplayAlert("Błąd", $"Nie udało się skompresować zdjęcia: {ex.Message}", "OK");
                return;
            }

            if (compressedBytes == null || compressedBytes.Length == 0)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: compressedBytes is null or empty");
                await DisplayAlert("Błąd", "Skompresowany obraz jest pusty", "OK");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Step 5: Sending to Roboflow...");
            RoboflowResponse? response;
            try
            {
                response = await _roboflowService.DetectShotsAsync(compressedBytes);
                System.Diagnostics.Debug.WriteLine($"✓ Roboflow response received: {response != null}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR: Roboflow API failed: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                await DisplayAlert("Błąd", $"Błąd API Roboflow: {ex.Message}", "OK");
                return;
            }

            if (response == null)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: response is NULL");
                await DisplayAlert("Błąd", "Brak odpowiedzi z Roboflow", "OK");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Step 6: Checking response structure...");
            System.Diagnostics.Debug.WriteLine($"- Model1Predictions: {response.Model1Predictions != null}");
            System.Diagnostics.Debug.WriteLine($"- Predictions: {response.Predictions != null}");

            if (response.Model1Predictions?.Predictions != null)
            {
                System.Diagnostics.Debug.WriteLine($"- Arrow detections: {response.Model1Predictions.Predictions.Count}");
                foreach (var det in response.Model1Predictions.Predictions)
                {
                    System.Diagnostics.Debug.WriteLine($"  - {det.Class}: ({det.X}, {det.Y})");
                }
            }

            if (response.Predictions?.Predictions != null)
            {
                System.Diagnostics.Debug.WriteLine($"- Mato detections: {response.Predictions.Predictions.Count}");
                foreach (var det in response.Predictions.Predictions)
                {
                    System.Diagnostics.Debug.WriteLine($"  - {det.Class}: ({det.X}, {det.Y})");
                }
            }

            System.Diagnostics.Debug.WriteLine("Step 7: Getting target dimensions...");
            var targetWidth = (float)TargetView.Width;
            var targetHeight = (float)TargetView.Height;
            System.Diagnostics.Debug.WriteLine($"Target size: {targetWidth} x {targetHeight}");

            if (targetWidth <= 0 || targetHeight <= 0)
            {
                System.Diagnostics.Debug.WriteLine("ERROR: Invalid target dimensions");
                await DisplayAlert("Błąd", "Rozmiar widoku tarczy jest nieprawidłowy", "OK");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Step 8: Mapping detections...");
            var mappedPoints = ImageProcessor.MapDetectionsToTargetPrecise(
                response,
                targetWidth,
                targetHeight);

            System.Diagnostics.Debug.WriteLine($"✓ Mapped points: {mappedPoints.Count}");

            if (!mappedPoints.Any())
            {
                System.Diagnostics.Debug.WriteLine("WARNING: No points mapped");
                await DisplayAlert("Info", "Nie wykryto żadnych strzałów na zdjęciu", "OK");
                return;
            }

            System.Diagnostics.Debug.WriteLine("Step 9: Validating and adding points to view...");

            // FILTROWANIE PUNKTÓW - tylko te w obrębie widocznego obszaru
            var validPoints = mappedPoints.Where(point =>
                point.X >= 0 && point.X <= targetWidth &&
                point.Y >= 0 && point.Y <= targetHeight).ToList();

            System.Diagnostics.Debug.WriteLine($"Points after validation: {validPoints.Count} (from {mappedPoints.Count})");

            if (!validPoints.Any())
            {
                System.Diagnostics.Debug.WriteLine("WARNING: No valid points after validation");
                await DisplayAlert("Info", "Wykryte strzały znajdują się poza obszarem tarczy", "OK");
                return;
            }

            // Dodajemy tylko poprawne punkty
            _tempShotPoints.AddRange(validPoints);
            TargetView.Invalidate();

            RemoveShotButton.IsVisible = true;
            SaveShotsButton.IsVisible = true;

            System.Diagnostics.Debug.WriteLine($"✓✓✓ SUCCESS: Added {validPoints.Count} valid shots");
            await DisplayAlert("Sukces", $"Dodano {validPoints.Count} strzałów ({mappedPoints.Count - validPoints.Count} poza obszarem)", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"=== FATAL ERROR in ProcessPhotoAsync ===");
            System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                System.Diagnostics.Debug.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }
            await DisplayAlert("Błąd", $"Błąd przetwarzania: {ex.Message}", "OK");
        }
        finally
        {
            System.Diagnostics.Debug.WriteLine("=== ProcessPhotoAsync END ===");
        }
    }


    private async Task LoadSavedShots()
    {
        try
        {
            var shotsResponse = await MauiProgram.SupabaseClient
                .From<Shot>()
                .Where(s => s.TrainingSessionId == _session.Id && s.ProfileId == currentProfileId)
                .Get();

            var shots = shotsResponse.Models;

            _savedShotPoints = shots
                .Select(s => new PointF(s.XAxis, s.YAxis))
                .ToList();

            if (!_isAddingMode)
                GenerateHeatmap();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to load shots: {ex.Message}", "OK");
        }
    }

    private void OnTargetTapped(object sender, TappedEventArgs e)
    {
        if (!_isAddingMode) return;

        var point = e.GetPosition(TargetView);
        if (point.HasValue)
        {
            _tempShotPoints.Add(new PointF((float)point.Value.X, (float)point.Value.Y));
            TargetView.Invalidate();

            RemoveShotButton.IsVisible = _tempShotPoints.Any();
            SaveShotsButton.IsVisible = _tempShotPoints.Any();
        }
    }

    private async void SaveShots(object sender, EventArgs e)
    {
        if (!_tempShotPoints.Any()) return;

        try
        {
            foreach (var point in _tempShotPoints)
            {
                var shot = new Shot
                {
                    TrainingSessionId = _session.Id,
                    ProfileId = currentProfileId,
                    XAxis = (int)point.X,
                    YAxis = (int)point.Y
                };

                await MauiProgram.SupabaseClient
                    .From<Shot>()
                    .Insert(shot);
            }

            _savedShotPoints.AddRange(_tempShotPoints);
            _tempShotPoints.Clear();
            RemoveShotButton.IsVisible = false;
            SaveShotsButton.IsVisible = false;

            TargetView.Invalidate();
            await DisplayAlert("Sukces", "Strzały zostały zapisane.", "OK");

            if (!_isAddingMode)
                GenerateHeatmap();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to save shots: {ex.Message}", "OK");
        }
    }

    private void RemoveShot(object sender, EventArgs e)
    {
        if (_isAddingMode && _tempShotPoints.Any())
        {
            _tempShotPoints.RemoveAt(_tempShotPoints.Count - 1);
            TargetView.Invalidate();

            RemoveShotButton.IsVisible = _tempShotPoints.Any();
            SaveShotsButton.IsVisible = _tempShotPoints.Any();
        }
        else if (_isAddingMode)
        {
            DisplayAlert("Brak strzałów", "Nie ma żadnych nowych strzałów do cofnięcia.", "OK");
        }
    }

    private void ToggleMode(object sender, EventArgs e)
    {
        _isAddingMode = !_isAddingMode;

        if (!_isAddingMode)
        {
            MauiPlot1.IsVisible = true;
            TargetView.InputTransparent = true;
            RemoveShotButton.IsVisible = false;
            SaveShotsButton.IsVisible = false;
            CapturePhotoButton.IsVisible = false;
            PickPhotoButton.IsVisible = false; // Ukryj przycisk galerii w trybie podglądu
            OpacitySlider.IsVisible = true;
            OpacityLabel.IsVisible = true;

            TargetViewFrame.BackgroundColor = Microsoft.Maui.Graphics.Colors.Transparent;
            TargetView.Drawable = new TargetOnlyDrawable(_matoOpacity);

            GenerateHeatmap();
        }
        else
        {
            MauiPlot1.IsVisible = false;
            TargetView.InputTransparent = false;
            CapturePhotoButton.IsVisible = true;
            PickPhotoButton.IsVisible = true; // Pokaż przycisk galerii w trybie dodawania
            OpacitySlider.IsVisible = false;
            OpacityLabel.IsVisible = false;

            RemoveShotButton.IsVisible = _tempShotPoints.Any();
            SaveShotsButton.IsVisible = _tempShotPoints.Any();

            TargetViewFrame.BackgroundColor = Microsoft.Maui.Graphics.Color.FromRgb(211, 211, 211);
            TargetView.Drawable = new TargetDrawable(_tempShotPoints);
        }

        TargetView.Invalidate();
        UpdateModeLabel();
    }

    private void GenerateHeatmap()
    {
        MauiPlot1.Plot.Clear();

        if (_savedShotPoints.Count == 0)
        {
            MauiPlot1.Refresh();
            return;
        }

        var targetWidth = TargetView.Width;
        var targetHeight = TargetView.Height;

        if (targetWidth <= 0 || targetHeight <= 0)
        {
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), GenerateHeatmap);
            return;
        }

        double[,] intensities = new double[HEATMAP_RESOLUTION, HEATMAP_RESOLUTION];
        float width = (float)targetWidth;
        float height = (float)targetHeight;

        foreach (var point in _savedShotPoints)
        {
            int x = (int)Math.Clamp(point.X / width * HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION - 1);
            int y = (int)Math.Clamp((point.Y) / height * HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION - 1);
            ApplyGaussianIntensity(intensities, x, y);
        }

        var heatmap = MauiPlot1.Plot.Add.Heatmap(intensities);
        heatmap.Smooth = true;

        MauiPlot1.Plot.Layout.Frameless();
        MauiPlot1.Plot.Axes.Margins(0, 0);
        MauiPlot1.Plot.Axes.SetLimits(0, HEATMAP_RESOLUTION, 0, HEATMAP_RESOLUTION);

        MauiPlot1.Refresh();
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
        {
            for (int x = minX; x <= maxX; x++)
            {
                double distanceSq = Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2);
                double intensity = Math.Exp(-distanceSq / sigmaSq);
                intensities[y, x] += intensity;
            }
        }
    }

    private void UpdateModeLabel()
    {
        ModeToggleButton.Text = _isAddingMode ? "Przełącz na podgląd" : "Przełącz na dodawanie";
    }

    private void OpacitySlider_ValueChanged(object sender, SliderValueChangedEventArgs e)
    {
        _matoOpacity = (float)e.NewValue;

        if (!_isAddingMode && TargetView.Drawable is TargetOnlyDrawable)
        {
            TargetView.Drawable = new TargetOnlyDrawable(_matoOpacity);
            TargetView.Invalidate();
        }
    }

    private async Task LoadCurrentProfileAsync()
    {
        var user = MauiProgram.SupabaseClient?.Auth?.CurrentUser;
        if (user == null)
        {
            await DisplayAlert("Błąd", "Brak zalogowanego użytkownika", "OK");
            return;
        }

        var response = await MauiProgram.SupabaseClient
            .From<Profile>()
            .Where(p => p.Id == user.Id)
            .Get();

        var profile = response?.Models?.FirstOrDefault();
        if (profile != null)
        {
            currentProfileId = profile.Id;
        }
        else
        {
            await DisplayAlert("Błąd", "Nie znaleziono profilu", "OK");
        }
    }
}

// Klasa do rysowania tylko mato z regulowaną przezroczystością (tryb podglądu)
public class TargetOnlyDrawable : IDrawable
{
    private readonly float _opacity;

    public TargetOnlyDrawable(float opacity)
    {
        _opacity = Math.Clamp(opacity, 0.0f, 1.0f);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        DrawMato(canvas, dirtyRect);
    }

    private void DrawMato(ICanvas canvas, RectF dirtyRect)
    {
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;

        float nakashiroRadius = 12.5f / 1.5f;
        float ichiNoKuroRadius = nakashiroRadius + 12.5f / 1.5f;
        float niNoShiroRadius = ichiNoKuroRadius + 30f / 1.5f;
        float niNoKuroRadius = niNoShiroRadius + 15f / 1.5f;
        float sanNoShiroRadius = niNoKuroRadius + 30f / 1.5f;
        float sotoKuroRadius = 125f / 1.5f;

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(0, 0, 0, _opacity);
        canvas.FillEllipse(centerX - sotoKuroRadius, centerY - sotoKuroRadius, sotoKuroRadius * 2, sotoKuroRadius * 2);

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(1, 1, 1, _opacity);
        canvas.FillEllipse(centerX - sanNoShiroRadius, centerY - sanNoShiroRadius, sanNoShiroRadius * 2, sanNoShiroRadius * 2);

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(0, 0, 0, _opacity);
        canvas.FillEllipse(centerX - niNoKuroRadius, centerY - niNoKuroRadius, niNoKuroRadius * 2, niNoKuroRadius * 2);

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(1, 1, 1, _opacity);
        canvas.FillEllipse(centerX - niNoShiroRadius, centerY - niNoShiroRadius, niNoShiroRadius * 2, niNoShiroRadius * 2);

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(0, 0, 0, _opacity);
        canvas.FillEllipse(centerX - ichiNoKuroRadius, centerY - ichiNoKuroRadius, ichiNoKuroRadius * 2, ichiNoKuroRadius * 2);

        canvas.FillColor = new Microsoft.Maui.Graphics.Color(1, 1, 1, _opacity);
        canvas.FillEllipse(centerX - nakashiroRadius, centerY - nakashiroRadius, nakashiroRadius * 2, nakashiroRadius * 2);
    }
}

// Klasa do rysowania mato ze strzałami (tryb dodawania)
public class TargetDrawable : IDrawable
{
    private readonly List<PointF> _shotPoints;
    private const float FixedSotoKuroRadius = 125f / 1.5f;

    public TargetDrawable(List<PointF> points)
    {
        _shotPoints = points;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        DrawMato(canvas, dirtyRect);

        foreach (var point in _shotPoints)
        {
            bool isInsideTarget = IsPointInsideMato(point, dirtyRect);

            if (isInsideTarget)
            {
                canvas.FillColor = Microsoft.Maui.Graphics.Colors.Red;
                canvas.FillCircle(point.X, point.Y, 5);
            }
            else
            {
                canvas.FillColor = Microsoft.Maui.Graphics.Colors.Blue;
                canvas.FillRectangle(point.X - 5, point.Y - 5, 10, 10);
            }
        }
    }

    private bool IsPointInsideMato(PointF point, RectF dirtyRect)
    {
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;
        float distance = (float)Math.Sqrt(Math.Pow(point.X - centerX, 2) + Math.Pow(point.Y - centerY, 2));
        return distance <= FixedSotoKuroRadius;
    }

    private void DrawMato(ICanvas canvas, RectF dirtyRect)
    {
        float centerX = dirtyRect.Width / 2;
        float centerY = dirtyRect.Height / 2;

        float nakashiroRadius = 12.5f / 1.5f;
        float ichiNoKuroRadius = nakashiroRadius + 12.5f / 1.5f;
        float niNoShiroRadius = ichiNoKuroRadius + 30f / 1.5f;
        float niNoKuroRadius = niNoShiroRadius + 15f / 1.5f;
        float sanNoShiroRadius = niNoKuroRadius + 30f / 1.5f;
        float sotoKuroRadius = 125f / 1.5f;

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.Black;
        canvas.FillEllipse(centerX - sotoKuroRadius, centerY - sotoKuroRadius, sotoKuroRadius * 2, sotoKuroRadius * 2);

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.White;
        canvas.FillEllipse(centerX - sanNoShiroRadius, centerY - sanNoShiroRadius, sanNoShiroRadius * 2, sanNoShiroRadius * 2);

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.Black;
        canvas.FillEllipse(centerX - niNoKuroRadius, centerY - niNoKuroRadius, niNoKuroRadius * 2, niNoKuroRadius * 2);

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.White;
        canvas.FillEllipse(centerX - niNoShiroRadius, centerY - niNoShiroRadius, niNoShiroRadius * 2, niNoShiroRadius * 2);

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.Black;
        canvas.FillEllipse(centerX - ichiNoKuroRadius, centerY - ichiNoKuroRadius, ichiNoKuroRadius * 2, ichiNoKuroRadius * 2);

        canvas.FillColor = Microsoft.Maui.Graphics.Colors.White;
        canvas.FillEllipse(centerX - nakashiroRadius, centerY - nakashiroRadius, nakashiroRadius * 2, nakashiroRadius * 2);
    }
}