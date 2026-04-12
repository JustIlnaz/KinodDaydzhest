using System.Text.Json;
using BlazorPracticeApp.ApiRequest.Models;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlazorPracticeApp.ApiRequest
{
    public class ChatSignalRService : IAsyncDisposable
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly HttpClient _http;
        private HubConnection? _hub;
        private int _currentChatId;

        public List<Chat> UserChats { get; } = new();
        public List<ChatMessage> CurrentChatMessages { get; } = new();

        public bool IsConnected => _hub?.State == HubConnectionState.Connected;

        public event Action? OnUserChatsUpdated;
        public event Action? OnMessagesUpdated;
        public event Action<string>? OnError;

        public ChatSignalRService(HttpClient http)
        {
            _http = http;
        }

        public async Task ConnectAsync(string token)
        {
            if (_http.BaseAddress == null)
                throw new InvalidOperationException("HttpClient BaseAddress не задан");

            if (_hub?.State == HubConnectionState.Connected)
            {
                await _hub.InvokeAsync("InitializeConnection");
                return;
            }

            _hub?.DisposeAsync();

            var hubUri = new Uri(_http.BaseAddress, "chathub");
            const int bufferBytes = 10 * 1024 * 1024;
            _hub = new HubConnectionBuilder()
                .WithUrl(hubUri, o =>
                {
                    o.AccessTokenProvider = () => Task.FromResult<string?>(token);
                    o.ApplicationMaxBufferSize = bufferBytes;
                    o.TransportMaxBufferSize = bufferBytes;
                })
                .WithAutomaticReconnect()
                .Build();

            _hub.On<JsonElement>("UserChats", payload =>
            {
                var list = payload.Deserialize<List<Chat>>(JsonOpts) ?? new List<Chat>();
                UserChats.Clear();
                UserChats.AddRange(list);
                OnUserChatsUpdated?.Invoke();
            });

            _hub.On("UserChatsUpdated", async () =>
            {
                await GetUserChatsAsync();
            });

            _hub.On<int>("ChatCreated", async _ =>
            {
                await GetUserChatsAsync();
            });

            _hub.On<int, JsonElement>("ChatMessages", (chatId, payload) =>
            {
                if (chatId != _currentChatId)
                    return;
                var list = payload.Deserialize<List<ChatMessage>>(JsonOpts) ?? new List<ChatMessage>();
                CurrentChatMessages.Clear();
                CurrentChatMessages.AddRange(list);
                OnMessagesUpdated?.Invoke();
            });

            _hub.On<int, JsonElement>("ChatMessageAdded", (chatId, payload) =>
            {
                if (chatId != _currentChatId)
                    return;
                var msg = payload.Deserialize<ChatMessage>(JsonOpts);
                if (msg != null)
                {
                    CurrentChatMessages.Add(msg);
                    OnMessagesUpdated?.Invoke();
                }
            });

            _hub.On<int, JsonElement>("ChatMessageUpdated", (chatId, payload) =>
            {
                if (chatId != _currentChatId)
                    return;
                var msg = payload.Deserialize<ChatMessage>(JsonOpts);
                if (msg == null)
                    return;
                var i = CurrentChatMessages.FindIndex(m => m.Id == msg.Id);
                if (i >= 0)
                    CurrentChatMessages[i] = msg;
                OnMessagesUpdated?.Invoke();
            });

            _hub.On<int, int>("ChatMessageDeleted", (chatId, messageId) =>
            {
                if (chatId != _currentChatId)
                    return;
                CurrentChatMessages.RemoveAll(m => m.Id == messageId);
                OnMessagesUpdated?.Invoke();
            });

            _hub.On<string>("Error", err => OnError?.Invoke(err ?? "Ошибка"));

            _hub.Reconnected += async _ =>
            {
                try
                {
                    await _hub!.InvokeAsync("InitializeConnection");
                    await _hub.InvokeAsync("GetUserChats");
                    if (_currentChatId > 0)
                    {
                        await _hub.InvokeAsync("JoinChat", _currentChatId);
                        await _hub.InvokeAsync("GetChatMessages", _currentChatId);
                    }
                }
                catch { /* ignore */ }
            };

            await _hub.StartAsync();
            await _hub.InvokeAsync("InitializeConnection");
        }

        public async Task GetUserChatsAsync()
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            await _hub.InvokeAsync("GetUserChats");
        }

        public async Task JoinChatAsync(int chatId)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            _currentChatId = chatId;
            await _hub.InvokeAsync("JoinChat", chatId);
            await _hub.InvokeAsync("GetChatMessages", chatId);
        }

        public async Task LeaveChatAsync(int chatId)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            await _hub.InvokeAsync("LeaveChat", chatId);
            if (_currentChatId == chatId)
            {
                _currentChatId = 0;
                CurrentChatMessages.Clear();
            }
        }

        public async Task<bool> SendMessageAsync(int chatId, string? content, string? imageUrl)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return false;
            try
            {
                return await _hub.InvokeAsync<bool>("SendMessage", chatId, content, imageUrl);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex.Message);
                return false;
            }
        }

        public async Task CreateChatAsync(string name, int? movieId)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            await _hub.InvokeAsync("CreateChat", name, movieId);
        }

        public async Task CreatePrivateChatAsync(int otherUserId)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            await _hub.InvokeAsync("CreatePrivateChat", otherUserId);
        }

        public async Task<bool> UpdateMessageAsync(int messageId, string? content, string? imageUrl)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return false;
            try
            {
                return await _hub.InvokeAsync<bool>("UpdateMessage", messageId, content, imageUrl);
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex.Message);
                return false;
            }
        }

        public async Task DeleteMessageAsync(int messageId)
        {
            if (_hub?.State != HubConnectionState.Connected)
                return;
            await _hub.InvokeAsync("DeleteMessage", messageId);
        }

        public async ValueTask DisposeAsync()
        {
            if (_hub != null)
            {
                await _hub.DisposeAsync();
                _hub = null;
            }
        }
    }
}
