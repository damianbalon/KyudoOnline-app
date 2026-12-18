namespace KyudoOnLine
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();



            // Zarejestruj niestandardowe trasy nawigacji, jeśli są potrzebne
            // Routing.RegisterRoute(nameof(DetailsPage), typeof(DetailsPage));

            // Dodaj obsługę zdarzeń dla dostosowanej animacji fusumy
            this.Appearing += OnShellAppearing;
        }

        private void OnShellAppearing(object sender, EventArgs e)
        {
            // Ustaw zachowanie Flyout
            Microsoft.Maui.Controls.Shell.SetFlyoutBehavior(this, FlyoutBehavior.Flyout);

            // Zamiast używać bezpośrednio FlyoutTransition, użyjemy innych metod do customizacji
            // Opóźniona inicjalizacja Flyoutu dla lepszego efektu fusumy
            Microsoft.Maui.Controls.Application.Current.Dispatcher.DispatchAsync(async () =>
            {
                // Krótkie opóźnienie dla lepszego efektu
                await System.Threading.Tasks.Task.Delay(100);

                // Ustawienie stylu Flyout jest obsługiwane przez XAML
            });
        }

        // Nadpisz metodę OnNavigating, aby dodać własne zachowanie podczas nawigacji
        protected override void OnNavigating(ShellNavigatingEventArgs args)
        {
            base.OnNavigating(args);

            // Sprawdź, czy animacja dotyczy Flyout
            if (args.Source == ShellNavigationSource.ShellSectionChanged ||
                args.Source == ShellNavigationSource.Pop ||
                args.Source == ShellNavigationSource.Push)
            {
                // Tutaj możesz dodać dodatkową logikę dla animacji
                // Na ten moment używamy wbudowanych animacji MAUI z ustawieniami z XAML
            }
        }

        // Obsługa otwierania Flyout z niestandardową animacją
        // Możesz dodać publiczną metodę do wywoływania przez przyciski
        public void OpenFlyoutWithFusumaEffect()
        {
            FlyoutIsPresented = true;
        }

        // Obsługa zamykania Flyout z niestandardową animacją
        public void CloseFlyoutWithFusumaEffect()
        {
            FlyoutIsPresented = false;
        }
    
}
}
