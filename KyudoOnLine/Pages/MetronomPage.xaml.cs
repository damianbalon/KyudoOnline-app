using Microsoft.Maui.Controls;
using Plugin.Maui.Audio;
using System;
using System.Diagnostics;

namespace KyudoOnLine.Pages;

public partial class MetronomPage : ContentPage
{
    private readonly IAudioManager audioManager;
    private IDispatcherTimer timer;
    private bool isRunning;
    private double bpm = 120;
    private IAudioPlayer player;
    private bool isAudioInitialized = false;

    public MetronomPage(IAudioManager audioManager)
    {
        InitializeComponent();
        this.audioManager = audioManager;
        timer = Dispatcher.CreateTimer();
        timer.Tick += OnTimerTick;
        bpmSlider.Value = bpm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!isAudioInitialized)    
        {
            await InitializeAudioPlayerAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (isRunning)
        {
            timer.Stop();
            isRunning = false;
            startButton.Text = "Start";
        }

        // Zwolnienie zasobów audio
        player?.Dispose();
        player = null;
        isAudioInitialized = false;
    }

    private async Task InitializeAudioPlayerAsync()
    {
        try
        {
            // Asynchroniczna inicjalizacja odtwarzacza dŸwiêku
            var stream = await FileSystem.OpenAppPackageFileAsync("click.wav");
            player = audioManager.CreatePlayer(stream);
            isAudioInitialized = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"B³¹d inicjalizacji odtwarzacza audio: {ex.Message}");
            await DisplayAlert("B³¹d", $"Nie uda³o siê zainicjowaæ odtwarzacza dŸwiêku: {ex.Message}", "OK");
        }
    }

    private void OnBpmChanged(object sender, ValueChangedEventArgs e)
    {
        bpm = e.NewValue;
        if (isRunning)
        {
            timer.Interval = CalculateInterval();
        }
    }

    private async void OnStartStopClicked(object sender, EventArgs e)
    {
        if (!isAudioInitialized && !isRunning)
        {
            await InitializeAudioPlayerAsync();
            if (!isAudioInitialized)
            {
                return;
            }
        }

        isRunning = !isRunning;
        startButton.Text = isRunning ? "Stop" : "Start";

        if (isRunning)
        {
            timer.Interval = CalculateInterval();
            timer.Start();
        }
        else
        {
            timer.Stop();
            indicator.Scale = 1;
        }
    }

    private TimeSpan CalculateInterval() => TimeSpan.FromMilliseconds(60000 / bpm);

    private void OnTimerTick(object sender, EventArgs e)
    {
        try
        {
            // Wywo³anie na g³ównym w¹tku
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Odtwarzanie dŸwiêku
                if (player != null)
                {
                    if (player.IsPlaying)
                    {
                        player.Stop();
                    }
                    player.Play();

                    // Animacja wskaŸnika
                    indicator.ScaleTo(1.3, 100, Easing.SinInOut).ContinueWith(_ =>
                    {
                        indicator.ScaleTo(1, 200, Easing.SinInOut);
                    }, TaskScheduler.FromCurrentSynchronizationContext());
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"B³¹d odtwarzania dŸwiêku: {ex.Message}");
            timer.Stop();
            isRunning = false;

            MainThread.BeginInvokeOnMainThread(async () =>
            {
                startButton.Text = "Start";
                await DisplayAlert("B³¹d", $"Nie uda³o siê odtworzyæ dŸwiêku: {ex.Message}", "OK");
            });
        }
    }
}