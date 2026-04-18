using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

namespace Messenger.Services
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public bool IsOnline { get; set; }
    }

    public class MessageDto
    {
        public int Id { get; set; }
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string Content { get; set; } = "";
        public DateTime SentAt { get; set; }
        public bool IsRead { get; set; }
        public string SenderName { get; set; } = "";
    }

    public class FriendRequestDto
    {
        public int Id { get; set; }
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public string SenderName { get; set; } = "";
    }

    public class AuthResponseDto
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = "";
        public int UserId { get; set; }
        public string Token { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Username { get; set; } = "";
    }

    public class ApiResponseDto
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = "";
    }

    public static class ApiClient
    {
        // ── CHANGE THIS to your server IP when running on different PCs ──
        public static string ServerUrl = "https://messenger-server-production-361c.up.railway.app";
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private static HubConnection? _hub;

        public static event Action<MessageDto>? OnMessageReceived;
        public static event Action<int>? OnFriendRequest;

        // ── SignalR ───────────────────────────────────────────────────
        public static async Task ConnectSignalRAsync(int userId, string token)
        {
            try
            {
                _hub = new HubConnectionBuilder()
                    .WithUrl($"{ServerUrl}/chathub")
                    .WithAutomaticReconnect()
                    .Build();

                _hub.On<JsonElement>("ReceiveMessage", data =>
                {
                    try
                    {
                        var msg = new MessageDto
                        {
                            SenderId = data.GetProperty("senderId").GetInt32(),
                            SenderName = data.GetProperty("senderName").GetString() ?? "",
                            Content = data.GetProperty("content").GetString() ?? "",
                            SentAt = data.GetProperty("sentAt").GetDateTime()
                        };
                        OnMessageReceived?.Invoke(msg);
                    }
                    catch { }
                });

                _hub.On<JsonElement>("FriendRequest", data =>
                {
                    try
                    {
                        var fromId = data.GetProperty("fromId").GetInt32();
                        OnFriendRequest?.Invoke(fromId);
                    }
                    catch { }
                });

                await _hub.StartAsync();
                await _hub.InvokeAsync("Register", userId, token);
            }
            catch { /* server offline — polling fallback still works */ }
        }

        public static async Task DisconnectAsync()
        {
            if (_hub != null)
                await _hub.StopAsync();
        }

        // ── AUTH ──────────────────────────────────────────────────────
        public static async Task<AuthResponseDto> RegisterAsync(string username, string displayName, string password)
        {
            try
            {
                var r = await _http.PostAsJsonAsync($"{ServerUrl}/auth/register",
                    new { username, displayName, password });
                return await r.Content.ReadFromJsonAsync<AuthResponseDto>()
                       ?? new AuthResponseDto { Message = "Нет ответа" };
            }
            catch (Exception ex) { return new AuthResponseDto { Message = $"Ошибка подключения: {ex.Message}" }; }
        }

        public static async Task<AuthResponseDto> LoginAsync(string username, string password)
        {
            try
            {
                var r = await _http.PostAsJsonAsync($"{ServerUrl}/auth/login",
                    new { username, password });
                return await r.Content.ReadFromJsonAsync<AuthResponseDto>()
                       ?? new AuthResponseDto { Message = "Нет ответа" };
            }
            catch (Exception ex) { return new AuthResponseDto { Message = $"Ошибка подключения: {ex.Message}" }; }
        }

        public static async Task LogoutAsync(int userId, string token)
        {
            try { await _http.PostAsJsonAsync($"{ServerUrl}/auth/logout", new { userId, token, online = false }); }
            catch { }
        }

        // ── MESSAGES ──────────────────────────────────────────────────
        public static async Task<List<MessageDto>> GetMessagesAsync(int userId, int friendId, string token)
        {
            try
            {
                var r = await _http.GetFromJsonAsync<List<MessageDto>>(
                    $"{ServerUrl}/messages?userId={userId}&friendId={friendId}&token={Uri.EscapeDataString(token)}");
                return r ?? new List<MessageDto>();
            }
            catch { return new List<MessageDto>(); }
        }

        public static async Task<bool> SendMessageAsync(int senderId, string token, int receiverId, string content)
        {
            try
            {
                var r = await _http.PostAsJsonAsync($"{ServerUrl}/messages/send",
                    new { senderId, token, receiverId, content });
                var resp = await r.Content.ReadFromJsonAsync<ApiResponseDto>();
                return resp?.Ok ?? false;
            }
            catch { return false; }
        }

        public static async Task<int> GetUnreadCountAsync(int userId, int friendId, string token)
        {
            try
            {
                return await _http.GetFromJsonAsync<int>(
                    $"{ServerUrl}/messages/unread?userId={userId}&friendId={friendId}&token={Uri.EscapeDataString(token)}");
            }
            catch { return 0; }
        }

        // ── FRIENDS ───────────────────────────────────────────────────
        public static async Task<List<UserDto>> GetFriendsAsync(int userId, string token)
        {
            try
            {
                var r = await _http.GetFromJsonAsync<List<UserDto>>(
                    $"{ServerUrl}/friends?userId={userId}&token={Uri.EscapeDataString(token)}");
                return r ?? new List<UserDto>();
            }
            catch { return new List<UserDto>(); }
        }

        public static async Task<List<UserDto>> SearchUsersAsync(string query, int currentUserId)
        {
            try
            {
                var r = await _http.GetFromJsonAsync<List<UserDto>>(
                    $"{ServerUrl}/users/search?query={Uri.EscapeDataString(query)}&currentUserId={currentUserId}");
                return r ?? new List<UserDto>();
            }
            catch { return new List<UserDto>(); }
        }

        public static async Task<ApiResponseDto> SendFriendRequestAsync(int senderId, string token, int receiverId)
        {
            try
            {
                var r = await _http.PostAsJsonAsync($"{ServerUrl}/friends/request",
                    new { senderId, token, receiverId });
                return await r.Content.ReadFromJsonAsync<ApiResponseDto>()
                       ?? new ApiResponseDto { Message = "Ошибка" };
            }
            catch (Exception ex) { return new ApiResponseDto { Message = ex.Message }; }
        }

        public static async Task<List<FriendRequestDto>> GetFriendRequestsAsync(int userId, string token)
        {
            try
            {
                var r = await _http.GetFromJsonAsync<List<FriendRequestDto>>(
                    $"{ServerUrl}/friends/requests?userId={userId}&token={Uri.EscapeDataString(token)}");
                return r ?? new List<FriendRequestDto>();
            }
            catch { return new List<FriendRequestDto>(); }
        }

        public static async Task<bool> RespondFriendRequestAsync(int userId, string token, int requestId, bool accept)
        {
            try
            {
                var r = await _http.PostAsJsonAsync($"{ServerUrl}/friends/respond",
                    new { userId, token, requestId, accept });
                var resp = await r.Content.ReadFromJsonAsync<ApiResponseDto>();
                return resp?.Ok ?? false;
            }
            catch { return false; }
        }

        public static async Task<bool> AreFriendsAsync(int userId, int friendId)
        {
            try
            {
                return await _http.GetFromJsonAsync<bool>(
                    $"{ServerUrl}/friends/areFriends?userId={userId}&friendId={friendId}");
            }
            catch { return false; }
        }
    }
}
