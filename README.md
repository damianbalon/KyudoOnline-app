# KyudoOnLine

Aplikacja mobilna do treningu kyudo (japońskiego łucznictwa), napisana w C# i .NET MAUI.

## Funkcje

**Treningi**
- dodawanie treningu: miejsce, godzina rozpoczęcia i zakończenia, ocena
- kalendarz treningów ze szczegółami każdego dnia

**Analiza strzałów**
- zdjęcie tarczy z aparatu lub z galerii
- automatyczne wykrywanie trafień na zdjęciu (Roboflow)
- ręczne dodawanie i usuwanie strzał dotknięciem tarczy
- mapa cieplna trafień

**Ocena Hasetsu**
- ocena poszczególnych etapów strzału skalą E–A wraz z notatką
- średnie oceny z wybranego okresu

**Statystyki**
- statystyki trafień i mapa cieplna z wybranego zakresu dat
- wykres średnich ocen Hasetsu

**Kluby**
- tworzenie klubu i dołączanie do istniejącego
- lista członków i kalendarz klubu
- czat klubowy w czasie rzeczywistym

**Pozostałe**
- metronom z regulacją tempa (BPM)
- profil: opis, ranga, edycja danych, wylogowanie
- rejestracja i logowanie

## Technologie

- .NET 8 / .NET MAUI
- Supabase (baza danych, logowanie, czat w czasie rzeczywistym)
- Roboflow (wykrywanie strzał)
- Syncfusion i ScottPlot (kontrolki i wykresy)

## Uruchomienie

1. Zainstaluj Visual Studio z obsługą .NET MAUI.
2. Skopiuj `KyudoOnLine/appsettings.example.json` jako `KyudoOnLine/appsettings.json`.
3. Wpisz w nim własne klucze: Supabase, Syncfusion i Roboflow.
4. Uruchom projekt (np. na emulatorze Androida).

Plik `appsettings.json` jest w `.gitignore` i nie trafia do repozytorium.

---

# KyudoOnLine (English)

A mobile app for kyudo (Japanese archery) training, built with C# and .NET MAUI.

## Features

**Training**
- add a training session: place, start and end time, rating
- training calendar with the details of each day

**Shot analysis**
- take a photo of the target with the camera or pick one from the gallery
- automatic hit detection on the photo (Roboflow)
- add and remove shots manually by tapping the target
- hit heatmap

**Hasetsu evaluation**
- rate each stage of the shot on an E–A scale, with a note
- average grades over a chosen period

**Statistics**
- hit statistics and heatmap for a chosen date range
- chart of average Hasetsu grades

**Clubs**
- create a club or join an existing one
- member list and club calendar
- real-time club chat

**Other**
- metronome with adjustable tempo (BPM)
- profile: bio, rank, edit details, log out
- sign up and sign in

## Tech stack

- .NET 8 / .NET MAUI
- Supabase (database, authentication, real-time chat)
- Roboflow (shot detection)
- Syncfusion and ScottPlot (controls and charts)

## Getting started

1. Install Visual Studio with .NET MAUI support.
2. Copy `KyudoOnLine/appsettings.example.json` to `KyudoOnLine/appsettings.json`.
3. Fill in your own keys: Supabase, Syncfusion and Roboflow.
4. Run the project (e.g. on an Android emulator).

`appsettings.json` is listed in `.gitignore` and is not committed to the repository.
