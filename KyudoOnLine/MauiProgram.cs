using CommunityToolkit.Maui;
using KyudoOnLine;
using KyudoOnLine.Model.Service;
using KyudoOnLine.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using Plugin.Maui.Audio;
using ScottPlot.Maui;
using Supabase;
using Syncfusion.Maui.Core.Hosting;
using System.Reflection;

namespace SupabaseAuthApp
{
    public static class MauiProgram
    {
        public static Client SupabaseClient { get; private set; }
        public static IConfiguration Configuration { get; private set; }
        private static TaskCompletionSource<bool> _initializationComplete = new TaskCompletionSource<bool>();

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionCore()
                .UseScottPlot();

            builder.AddAppSettings();
            Configuration = builder.Configuration;


            var options = new Supabase.SupabaseOptions
            {
                AutoRefreshToken = true,
                AutoConnectRealtime = true
            };

            

            SupabaseClient = new Client(
                builder.Configuration.GetValue<string>("Supabase:Url"),
                builder.Configuration.GetValue<string>("Supabase:AnonKey"),
                options
            );

            // Initialize in background
            _ = InitializeSupabaseAsync();

            builder.Services.AddSingleton<SupabaseDbService>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<TrainingCalendar>();
            builder.Services.AddSingleton(AudioManager.Current);
            builder.Services.AddTransient<MetronomPage>();
            builder.Services.AddTransient<ClubPage>();
            builder.Services.AddTransient<ClubChatPage>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<StatisticsPage>();

            string licenseKey = builder.Configuration.GetValue<string>("Syncfusion:LicenseKey");
            if (!string.IsNullOrEmpty(licenseKey))
            {
                Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(licenseKey);
            }

            return builder.Build();
        }

        private static async Task InitializeSupabaseAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Initializing Supabase");
                await SupabaseClient.InitializeAsync();
                System.Diagnostics.Debug.WriteLine("Supabase initialized");
                _initializationComplete.SetResult(true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Supabase init error: {ex.Message}");
                _initializationComplete.SetException(ex);
            }
        }


        private static void AddAppSettings(this MauiAppBuilder builder)
        {
            using Stream stream = Assembly
                .GetExecutingAssembly()
                .GetManifestResourceStream("KyudoOnLine.appsettings.json");

            if (stream != null)
            {
                IConfigurationRoot config = new ConfigurationBuilder()
                    .AddJsonStream(stream)
                    .Build();

                builder.Configuration.AddConfiguration(config);
            }
        }

        public static async Task EnsureSupabaseInitialized()
        {
            await _initializationComplete.Task;
        }
    }
}