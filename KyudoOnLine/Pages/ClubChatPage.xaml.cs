using KyudoOnLine.Model;
using KyudoOnLine.Model.Service;
using Supabase.Realtime;
using Supabase.Realtime.PostgresChanges;
using SupabaseAuthApp;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using static Supabase.Postgrest.Constants;
using static Supabase.Realtime.PostgresChanges.PostgresChangesOptions;

namespace KyudoOnLine.Pages
{
    public partial class ClubChatPage : ContentPage
    {
        private readonly SupabaseDbService _dbService = new SupabaseDbService();
        private string? _clubId;
        private string? _currentUserId;

        // realtime channel
        private RealtimeChannel? _messagesChannel;

        // cache: userId -> (Name, AvatarUrl)
        private readonly ConcurrentDictionary<string, (string Name, string? AvatarUrl)> _authorCache = new();

        public ObservableCollection<ClubMessageGroup> GroupedMessages { get; set; } = new();

        public ClubChatPage()
        {
            InitializeComponent();
            MessagesList.ItemsSource = GroupedMessages;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            var profile = await _dbService.GetCurrentUserProfileAsync();
            if (profile == null)
            {
                await DisplayAlert("B³¹d", "Musisz byæ zalogowany", "OK");
                return;
            }

            _currentUserId = profile.Id;
            _clubId = profile.Club_id;

            if (string.IsNullOrEmpty(_clubId))
            {
                await DisplayAlert("Informacja", "Nie nale¿ysz do ¿adnego klubu", "OK");
                return;
            }

            await LoadMessagesAsync();
            await PrefetchAuthorsAsync();
            await SubscribeRealtimeAsync();
        }

        protected override async void OnDisappearing()
        {
            base.OnDisappearing();

            if (_messagesChannel != null)
            {
                try { _messagesChannel.Unsubscribe(); } catch { /* ignore */ }
                _messagesChannel = null;
            }
        }

        private async Task LoadMessagesAsync()
        {
            try
            {
                if (_clubId == null)
                    return;

                var messages = await MauiProgram.SupabaseClient
                    .From<ClubMessage>()
                    .Where(m => m.ClubId == _clubId)
                    .Order(m => m.CreatedAt, Ordering.Ascending)
                    .Get();

                GroupedMessages.Clear();

                foreach (var msg in messages.Models)
                {
                    var (authorName, avatarUrl) = await ResolveAuthorAsync(msg.AuthorId);
                    AddMessageGrouped(msg, authorName, avatarUrl);
                }

                ScrollToBottom();
            }
            catch (Exception ex)
            {
                await DisplayAlert("B³¹d", $"Nie uda³o siê pobraæ wiadomoœci: {ex.Message}", "OK");
            }
        }

        private async Task PrefetchAuthorsAsync()
        {
            try
            {
                if (_clubId == null) return;

                var profiles = await MauiProgram.SupabaseClient
                    .From<Profile>()
                    .Where(p => p.Club_id == _clubId)
                    .Get();

                foreach (var p in profiles.Models)
                {
                    var name = string.IsNullOrWhiteSpace(p.Name) ? "Nieznany" : p.Name;
                    _authorCache.TryAdd(p.Id, (name, p.AvatarUrl));
                }
            }
            catch
            {
                // jeœli nie uda siê, nazwy/avatary bêd¹ dogrywane on-demand
            }
        }

        private async Task<(string Name, string? AvatarUrl)> ResolveAuthorAsync(string authorId)
        {
            if (_authorCache.TryGetValue(authorId, out var cached))
                return cached;

            try
            {
                var resp = await MauiProgram.SupabaseClient
                    .From<Profile>()
                    .Where(p => p.Id == authorId)
                    .Limit(1)
                    .Get();

                var profile = resp.Models.FirstOrDefault();
                var name = profile?.Name ?? "Nieznany";
                var avatar = profile?.AvatarUrl;

                _authorCache.TryAdd(authorId, (name, avatar));
                return (name, avatar);
            }
            catch { return ("Nieznany", null); }
        }

        private async Task SubscribeRealtimeAsync()
        {
            if (_clubId == null) return;

            if (_messagesChannel != null)
            {
                try { _messagesChannel.Unsubscribe(); } catch { }
                _messagesChannel = null;
            }

            _messagesChannel = MauiProgram.SupabaseClient.Realtime.Channel($"public-clubmessages-{_clubId}");

            _messagesChannel.Register(new PostgresChangesOptions(
                schema: "public",
                table: "clubmessages",
                filter: $"club_id=eq.{_clubId}"));

            // INSERT
            _messagesChannel.AddPostgresChangeHandler(ListenType.Inserts, async (_, change) =>
            {
                try
                {
                    var msg = change.Model<ClubMessage>();
                    if (msg == null || msg.ClubId != _clubId) return;

                    var (authorName, avatarUrl) = await ResolveAuthorAsync(msg.AuthorId);

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (!GroupedMessages.SelectMany(g => g.Messages).Any(m => m.Id == msg.Id))
                        {
                            AddMessageGrouped(msg, authorName, avatarUrl);
                            ScrollToBottom();
                        }
                    });
                }
                catch { }
            });

            // UPDATE
            _messagesChannel.AddPostgresChangeHandler(ListenType.Updates, async (_, change) =>
            {
                var msg = change.Model<ClubMessage>();
                if (msg == null || msg.ClubId != _clubId) return;

                var (authorName, avatarUrl) = await ResolveAuthorAsync(msg.AuthorId);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    foreach (var group in GroupedMessages)
                    {
                        var existing = group.Messages.FirstOrDefault(m => m.Id == msg.Id);
                        if (existing != null)
                        {
                            existing.Message = msg.Message;
                            existing.CreatedAt = msg.CreatedAt;
                            group.AuthorName = authorName;
                            group.AuthorAvatarUrl = avatarUrl;
                            return;
                        }
                    }
                });
            });

            // DELETE
            _messagesChannel.AddPostgresChangeHandler(ListenType.Deletes, (_, change) =>
            {
                var oldMsg = change.OldModel<ClubMessage>();
                if (oldMsg == null || oldMsg.ClubId != _clubId) return;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    foreach (var group in GroupedMessages.ToList())
                    {
                        var existing = group.Messages.FirstOrDefault(m => m.Id == oldMsg.Id);
                        if (existing != null)
                        {
                            group.Messages.Remove(existing);
                            if (!group.Messages.Any())
                                GroupedMessages.Remove(group);
                            return;
                        }
                    }
                });
            });

            await _messagesChannel.Subscribe();
        }

        private async void OnSendMessage(object sender, EventArgs e)
        {
            var text = MessageEntry.Text?.Trim();
            if (string.IsNullOrEmpty(text) || _clubId == null || _currentUserId == null)
                return;

            try
            {
                var newMessage = new ClubMessage
                {
                    ClubId = _clubId,
                    AuthorId = _currentUserId,
                    Message = text,
                    CreatedAt = DateTime.UtcNow
                };

                await MauiProgram.SupabaseClient.From<ClubMessage>().Insert(newMessage);
                MessageEntry.Text = string.Empty;
            }
            catch (Exception ex)
            {
                await DisplayAlert("B³¹d", $"Nie uda³o siê wys³aæ wiadomoœci: {ex.Message}", "OK");
            }
        }

        private void AddMessageGrouped(ClubMessage msg, string authorName, string? avatarUrl)
        {
            if (GroupedMessages.Any())
            {
                var lastGroup = GroupedMessages.Last();
                var lastMessage = lastGroup.Messages.Last();

                if (lastGroup.AuthorId == msg.AuthorId &&
                    (msg.CreatedAt - lastMessage.CreatedAt).TotalMinutes < 2)
                {
                    lastGroup.Messages.Add(msg);
                    return;
                }
            }

            var group = new ClubMessageGroup
            {
                AuthorId = msg.AuthorId,
                AuthorName = authorName,
                AuthorAvatarUrl = avatarUrl,
                FirstMessageTime = msg.CreatedAt
            };
            group.Messages.Add(msg);

            GroupedMessages.Add(group);
        }

        private void ScrollToBottom()
        {
            if (GroupedMessages.Any())
            {
                var last = GroupedMessages.Last();
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MessagesList.ScrollTo(last, position: ScrollToPosition.End, animate: true);
                });
            }
        }
    }

    public class ClubMessageGroup
    {
        public string AuthorId { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }   // <-- nowa w³aœciwoœæ
        public DateTime FirstMessageTime { get; set; }

        public ObservableCollection<ClubMessage> Messages { get; set; } = new();
    }
}
