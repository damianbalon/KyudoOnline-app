using SupabaseAuthApp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KyudoOnLine.Model.Service
{
    public class SupabaseDbService
    {
        private Supabase.Client Client => MauiProgram.SupabaseClient;

        // 1. Pobranie wszystkich treningów
        public async Task<List<TrainingSession>> GetAllTrainingsAsync()
        {
            try
            {
                var result = await Client.From<TrainingSession>().Select("*").Get();
                return result.Models;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetAllTrainingsAsync: {ex.Message}");
                return new List<TrainingSession>();
            }
        }

        // 2. Pobranie wszystkich strzałów
        public async Task<List<Shot>> GetAllShotsAsync()
        {
            try
            {
                var result = await Client.From<Shot>().Get();
                return result.Models ?? new List<Shot>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetAllShotsAsync: {ex.Message}");
                return new List<Shot>();
            }
        }

        // 3. Strzały dla danego treningu
        public async Task<List<Shot>> GetShotsForTrainingAsync(string trainingId)
        {
            try
            {
                if (string.IsNullOrEmpty(trainingId))
                    return new List<Shot>();

                var result = await Client
                    .From<Shot>()
                    .Where(s => s.TrainingSessionId == trainingId)
                    .Get();

                return result.Models ?? new List<Shot>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetShotsForTrainingAsync: {ex.Message}");
                return new List<Shot>();
            }
        }

        // 4. Treningi w danym dniu
        public async Task<List<TrainingSession>> GetTrainingByDateAsync(DateTime date)
        {
            try
            {
                var result = await Client
                    .From<TrainingSession>()
                    .Where(t => t.Date == date.Date)
                    .Get();

                var trainings = result.Models ?? new List<TrainingSession>();

                foreach (var training in trainings)
                {
                    try
                    {
                        training.Shots = await GetShotsForTrainingAsync(training.Id);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Błąd pobierania strzałów dla treningu {training.Id}: {ex.Message}");
                        training.Shots = new List<Shot>();
                    }
                }

                return trainings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetTrainingByDateAsync: {ex.Message}");
                return new List<TrainingSession>();
            }
        }

        // 5. Dodawanie treningu + strzałów
        public async Task<string> AddTrainingAsync(TrainingSession training)
        {
            try
            {
                if (training == null)
                    return string.Empty;

                var postModel = MapToPostModel(training);
                var insertResult = await Client.From<TrainingSessionPost>().Insert(postModel);

                var created = insertResult.Models?.FirstOrDefault();

                if (created != null && training.Shots != null && training.Shots.Any())
                {
                    foreach (var shot in training.Shots)
                    {
                        shot.TrainingSessionId = created.Id;
                        await AddShotAsync(shot);
                    }
                }

                return created?.Id ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd AddTrainingAsync: {ex.Message}");
                return ex.Message;
            }
        }


        // 6. Dodawanie strzału
        public async Task<string> AddShotAsync(Shot shot)
        {
            try
            {
                if (shot == null)
                    return string.Empty;

                var result = await Client.From<Shot>().Insert(shot);
                return result.Models?.FirstOrDefault()?.Id ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd AddShotAsync: {ex.Message}");
                return string.Empty;
            }
        }

        // 7. Usuwanie treningu (wraz ze strzałami przez CASCADE)
        public async Task DeleteTrainingAsync(string trainingId)
        {
            try
            {
                if (string.IsNullOrEmpty(trainingId))
                    return;

                await Client.From<TrainingSession>()
                    .Where(t => t.Id == trainingId)
                    .Delete();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd DeleteTrainingAsync: {ex.Message}");
            }
        }

        // 8. Usuwanie pojedynczego strzału
        public async Task DeleteShotAsync(string shotId)
        {
            try
            {
                if (string.IsNullOrEmpty(shotId))
                    return;

                await Client.From<Shot>()
                    .Where(s => s.Id == shotId)
                    .Delete();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd DeleteShotAsync: {ex.Message}");
            }
        }

        // 9. Aktualizacja treningu
        public async Task UpdateTrainingAsync(TrainingSession training)
        {
            try
            {
                if (training == null)
                    return;

                await Client.From<TrainingSession>().Update(training);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd UpdateTrainingAsync: {ex.Message}");
            }
        }

        // 10. Aktualizacja strzału
        public async Task UpdateShotAsync(Shot shot)
        {
            try
            {
                if (shot == null)
                    return;

                await Client.From<Shot>().Update(shot);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd UpdateShotAsync: {ex.Message}");
            }
        }

        private TrainingSessionPost MapToPostModel(TrainingSession training)
        {
            return new TrainingSessionPost
            {
                Id = training.Id,
                ProfileId = training.ProfileId,
                ClubId = training.ClubId,
                Where = training.Where,
                StartTime = training.StartTime,
                EndTime = training.EndTime,
                Rating = training.Rating,
                Date = training.Date,
                CreatedAt = training.CreatedAt
                // Shots pomijamy, bo nie wstawiamy ich razem z treningiem
            };
        }


        // 11. Pobranie treningu po ID - POPRAWIONA METODA
        public async Task<TrainingSession?> GetTrainingSessionAsync(string trainingSessionId)
        {
            try
            {
                if (string.IsNullOrEmpty(trainingSessionId))
                    return null;

                var result = await Client
                    .From<TrainingSession>()
                    .Where(ts => ts.Id == trainingSessionId)
                    .Get(); // Używamy Get() zamiast Single()

                return result.Models?.FirstOrDefault(); // Bezpieczne pobranie pierwszego elementu
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetTrainingSessionAsync: {ex.Message}");
                return null;
            }
        }

        // 12. Pobranie wszystkich treningów dla profilu
        public async Task<List<TrainingSession>> GetTrainingsForProfileAsync(string profileId)
        {
            try
            {
                if (string.IsNullOrEmpty(profileId))
                    return new List<TrainingSession>();

                System.Diagnostics.Debug.WriteLine($"Pobieranie treningów dla profilu: {profileId}");

                var result = await Client
                    .From<TrainingSession>()
                    .Where(t => t.ProfileId == profileId)
                    .Get();

                var trainings = result.Models ?? new List<TrainingSession>();
                System.Diagnostics.Debug.WriteLine($"Znaleziono {trainings.Count} treningów dla profilu");

                foreach (var training in trainings)
                {
                    try
                    {
                        training.Shots = await GetShotsForTrainingAsync(training.Id);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Błąd pobierania strzałów dla treningu {training.Id}: {ex.Message}");
                        training.Shots = new List<Shot>();
                    }
                }

                return trainings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetTrainingsForProfileAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return new List<TrainingSession>();
            }
        }

        // 13. Pobranie wszystkich treningów dla klubu
        public async Task<List<TrainingSession>> GetTrainingsForClubAsync(string clubId)
        {
            try
            {
                if (string.IsNullOrEmpty(clubId))
                    return new List<TrainingSession>();

                System.Diagnostics.Debug.WriteLine($"Pobieranie treningów dla klubu: {clubId}");

                var result = await Client
                    .From<TrainingSession>()
                    .Where(t => t.ClubId == clubId)
                    .Get();

                var trainings = result.Models ?? new List<TrainingSession>();
                System.Diagnostics.Debug.WriteLine($"Znaleziono {trainings.Count} treningów dla klubu");

                foreach (var training in trainings)
                {
                    try
                    {
                        training.Shots = await GetShotsForTrainingAsync(training.Id);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Błąd pobierania strzałów dla treningu {training.Id}: {ex.Message}");
                        training.Shots = new List<Shot>();
                    }
                }

                return trainings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetTrainingsForClubAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return new List<TrainingSession>();
            }
        }

        // 14. Pobranie strzałów dla profilu
        public async Task<List<Shot>> GetShotsForProfileAsync(string profileId)
        {
            try
            {
                if (string.IsNullOrEmpty(profileId))
                    return new List<Shot>();

                var result = await Client
                    .From<Shot>()
                    .Where(s => s.ProfileId == profileId)
                    .Get();

                return result.Models ?? new List<Shot>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetShotsForProfileAsync: {ex.Message}");
                return new List<Shot>();
            }
        }

        // 15. Pobranie strzałów dla profilu w danym treningu
        public async Task<List<Shot>> GetShotsForTrainingAndProfileAsync(string trainingId, string profileId)
        {
            try
            {
                if (string.IsNullOrEmpty(trainingId) || string.IsNullOrEmpty(profileId))
                    return new List<Shot>();

                var result = await Client
                    .From<Shot>()
                    .Where(s => s.TrainingSessionId == trainingId && s.ProfileId == profileId)
                    .Get();

                return result.Models ?? new List<Shot>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetShotsForTrainingAndProfileAsync: {ex.Message}");
                return new List<Shot>();
            }
        }
        public async Task<List<TrainingSession>> GetTrainingsForProfileByDateAsync(string profileId, DateTime date)
        {
            try
            {
                if (string.IsNullOrEmpty(profileId))
                    return new List<TrainingSession>();

                // obcinamy czas i bierzemy tylko dzień
                var day = date.Date;

                var result = await Client
                    .From<TrainingSession>()
                    .Where(t => t.ProfileId == profileId)
                    .Where(t => t.Date == day)
                    .Order(t => t.StartTime, Supabase.Postgrest.Constants.Ordering.Ascending)
                    .Get();

                var trainings = result.Models ?? new List<TrainingSession>();

                foreach (var training in trainings)
                {
                    try
                    {
                        training.Shots = await GetShotsForTrainingAsync(training.Id);
                    }
                    catch
                    {
                        training.Shots = new List<Shot>();
                    }
                }

                return trainings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetTrainingsForProfileByDateAsync: {ex.Message}");
                return new List<TrainingSession>();
            }
        }


        public async Task<string> CreateClubAsync(string name, string authorId)
        {
            try
            {
                var club = new Club
                {
                    Name = name,
                    AdminId = authorId,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await Client.From<Club>().Insert(club);
                var created = result.Models?.FirstOrDefault();

                if (created != null)
                {


                    await Client
                    .From<Profile>()
                    .Where(p => p.Id == authorId)
                    .Set(p => p.Club_id, created.Id.ToString())
                    .Update();

                    return created.Id.ToString();
                }

                return string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd CreateClubAsync: {ex.Message}");
                return string.Empty;
            }
        }


        public async Task<List<Profile>> GetProfilesForClubAsync(string clubId)
        {
            try
            {
                if (string.IsNullOrEmpty(clubId))
                    return new List<Profile>();

                var result = await Client
                    .From<Profile>()
                    .Where(p => p.Club_id == clubId)
                    .Get();

                var profiles = result.Models ?? new List<Profile>();
                return profiles.OrderBy(p => p.Name).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetProfilesForClubAsync: {ex.Message}");
                return new List<Profile>();
            }
        }

        public async Task<bool> JoinClubByNameAsync(string clubName, string userId)
        {
            try
            {
                // 1. Szukanie klubu po nazwie
                var clubResponse = await Client
                    .From<Club>()
                    .Where(c => c.Name == clubName)
                    .Get();

                var club = clubResponse.Models.FirstOrDefault();
                if (club == null)
                    return false; // Klub nie istnieje

                // 2. Aktualizacja tylko pola club_id w profilu (bez nadpisywania name)
                await Client
                    .From<Profile>()
                    .Where(p => p.Id == userId)
                    .Set(p => p.Club_id, club.Id.ToString())
                    .Update();

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd JoinClubByNameAsync: {ex.Message}");
                return false;
            }
        }


        public async Task<TrainingSession?> GetNextTrainingAsync()
        {
            var today = DateTime.Now.Date;

            var profile = await GetCurrentUserProfileAsync();
            if (profile == null)
                return null;

            var query = MauiProgram.SupabaseClient
                .From<TrainingSession>()
                .Where(t => t.Date >= today);

            if (profile.Club_id != null)
            {
                query = query.Where(t => t.ProfileId == profile.Id || t.ClubId == profile.Club_id);
            }
            else
            {
                query = query.Where(t => t.ProfileId == profile.Id);
            }

            var response = await query
                .Order(t => t.Date, Supabase.Postgrest.Constants.Ordering.Ascending)
                .Limit(1)
                .Get();

            return response.Models.FirstOrDefault();
        }


        public async Task<Profile?> GetCurrentUserProfileAsync()
        {
            try
            {
                var user = MauiProgram.SupabaseClient.Auth.CurrentUser;
                if (user == null)
                    return null;

                var result = await Client
                    .From<Profile>()
                    .Where(p => p.Id == user.Id)
                    .Get();

                return result.Models.FirstOrDefault();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd GetCurrentUserProfileAsync: {ex.Message}");
                return null;
            }
        }

        public async Task<LeaveClubResult> LeaveClubAsync()
        {
            try
            {
                var profile = await GetCurrentUserProfileAsync();
                if (profile == null)
                    return LeaveClubResult.Error;

                var clubResult = await Client
                    .From<Club>()
                    .Where(c => c.Id == profile.Club_id)
                    .Get();

                var club = clubResult.Models.FirstOrDefault();
                if (club == null)
                    return LeaveClubResult.Error;

                bool isAdmin = club.AdminId == profile.Id;

                if (isAdmin)
                {
                    var members = await GetProfilesForClubAsync(profile.Club_id);
                    var otherMembers = members.Where(m => m.Id != profile.Id).ToList();

                    if (!otherMembers.Any())
                    {
                        await Client
                            .From<Profile>()
                            .Where(p => p.Club_id == profile.Club_id)
                            .Set(p => p.Club_id, null)
                            .Update();

                        await Client
                            .From<Club>()
                            .Where(c => c.Id == club.Id)
                            .Delete();

                        return LeaveClubResult.ClubDeleted;
                    }

                    string newAdminId = null;
                    foreach (var member in otherMembers)
                    {
                        bool isTrainer = await IsTrainerAsync(club.Id, member.Id);
                        if (isTrainer)
                        {
                            newAdminId = member.Id;
                            break;
                        }
                    }

                    if (newAdminId == null)
                        newAdminId = otherMembers.First().Id;

                    await Client
                        .From<Club>()
                        .Where(c => c.Id == club.Id)
                        .Set(c => c.AdminId, newAdminId)
                        .Update();
                }

                await Client
                    .From<Profile>()
                    .Where(p => p.Id == profile.Id)
                    .Set(p => p.Club_id, null)
                    .Update();

                return isAdmin ? LeaveClubResult.AdminTransferred : LeaveClubResult.Left;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd LeaveClubAsync: {ex.Message}");
                return LeaveClubResult.Error;
            }
        }


        public async Task<bool> IsTrainerAsync(string clubId, string profileId)
        {
            try
            {
                var result = await Client
                    .From<ClubTrainer>()
                    .Where(ct => ct.ClubId == clubId && ct.TrainerId == profileId)
                    .Get();

                return result.Models.Any();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd IsTrainerAsync: {ex.Message}");
                return false;
            }
        }

        public async Task SetTrainerAsync(string clubId, string profileId)
        {
            try
            {
                var entry = new ClubTrainer { ClubId = clubId, TrainerId = profileId };
                await Client.From<ClubTrainer>().Insert(entry);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd SetTrainerAsync: {ex.Message}");
            }
        }

        public async Task RemoveTrainerAsync(string clubId, string profileId)
        {
            try
            {
                await Client
                    .From<ClubTrainer>()
                    .Where(ct => ct.ClubId == clubId && ct.TrainerId == profileId)
                    .Delete();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Błąd RemoveTrainerAsync: {ex.Message}");
            }
        }

        public async Task<Profile> GetProfileByIdAsync(string profileId)
        {
            var result = await MauiProgram.SupabaseClient
                .From<Profile>()
                .Where(p => p.Id == profileId)
                .Get();

            return result.Models.FirstOrDefault();
        }



    }


}