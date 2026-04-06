using BlazorPracticeApp.ApiRequest.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlazorPracticeApp.ApiRequest
{
    public class ChatSignalRService : IAsyncDisposable
    {
        private HubConnection? _hubConnection;
        private readonly string _hubUrl;
        private string? _token;

        public ChatSignalRService(HttpClient httpClient)
        {
            var baseUri = httpClient.BaseAddress ?? new Uri("https://localhost:7260");
            _hubUrl = new Uri(baseUri, "chathub").ToString();
        }

        public event Func<ChatMessage, Task>? OnMessageReceived;
        public event Func<int, Task>? OnMessageDeleted;
        public event Func<ChatMessage, Task>? OnMessageUpdated;
        public event Func<int, string, Task>? OnUserJoined;
        public event Func<int, string, Task>? OnUserLeft;
        public event Func<List<ChatMessage>, Task>? OnChatMessagesLoaded;
        public event Func<string, Task>? OnError;
        public event Func<List<Chat>, Task>? OnUserChatsListLoaded;
        public event Func<Chat, Task>? OnChatLoaded;
        public event Func<List<Chat>, Task>? OnMovieChatsListLoaded;
        public event Func<Chat, Task>? OnChatCreated;
        public event Func<Chat, Task>? OnPrivateChatCreated;

        public void SetToken(string token)
        {
            _token = token;
        }

        public async Task EnsureConnectedAsync()
        {
            if (string.IsNullOrWhiteSpace(_token))
            {
                throw new InvalidOperationException("Token not set");
            }

            await ConnectAsync(_token);
        }

        public async Task<T?> InvokeAsync<T>(string methodName, params object?[] args)
        {
            await EnsureConnectedAsync();
            if (_hubConnection?.State != HubConnectionState.Connected)
            {
                return default;
            }

            return await _hubConnection.InvokeAsync<T>(methodName, args);
        }

        public async Task ConnectAsync(string token)
        {
            _token = token;
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                return;
            }

            if (_hubConnection != null)
            {
                await _hubConnection.DisposeAsync();
                _hubConnection = null;
            }

            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_hubUrl, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
                })
                .WithAutomaticReconnect()
                .Build();

            _hubConnection.On<ChatMessage>("MessageReceived", async (message) =>
            {
                if (OnMessageReceived != null)
                {
                    await OnMessageReceived.Invoke(message);
                }
            });

            _hubConnection.On<int>("MessageDeleted", async (messageId) =>
            {
                if (OnMessageDeleted != null)
                {
                    await OnMessageDeleted.Invoke(messageId);
                }
            });

            _hubConnection.On<ChatMessage>("MessageUpdated", async (message) =>
            {
                if (OnMessageUpdated != null)
                {
                    await OnMessageUpdated.Invoke(message);
                }
            });

            _hubConnection.On<int, string>("UserJoined", async (userId, message) =>
            {
                if (OnUserJoined != null)
                {
                    await OnUserJoined.Invoke(userId, message);
                }
            });

            _hubConnection.On<int, string>("UserLeft", async (userId, message) =>
            {
                if (OnUserLeft != null)
                {
                    await OnUserLeft.Invoke(userId, message);
                }
            });

            _hubConnection.On<List<ChatMessage>>("ChatMessagesLoaded", async (messages) =>
            {
                if (OnChatMessagesLoaded != null)
                {
                    await OnChatMessagesLoaded.Invoke(messages);
                }
            });

            _hubConnection.On<string>("Error", async (error) =>
            {
                if (OnError != null)
                {
                    await OnError.Invoke(error);
                }
            });

            _hubConnection.On<List<Chat>>("UserChatsListLoaded", async (chats) =>
            {
                if (OnUserChatsListLoaded != null)
                {
                    await OnUserChatsListLoaded.Invoke(chats);
                }
            });

            _hubConnection.On<Chat>("ChatLoaded", async (chat) =>
            {
                if (OnChatLoaded != null)
                {
                    await OnChatLoaded.Invoke(chat);
                }
            });

            _hubConnection.On<List<Chat>>("MovieChatsListLoaded", async (chats) =>
            {
                if (OnMovieChatsListLoaded != null)
                {
                    await OnMovieChatsListLoaded.Invoke(chats);
                }
            });

            _hubConnection.On<Chat>("ChatCreated", async (chat) =>
            {
                if (OnChatCreated != null)
                {
                    await OnChatCreated.Invoke(chat);
                }
            });

            _hubConnection.On<Chat>("PrivateChatCreated", async (chat) =>
            {
                if (OnPrivateChatCreated != null)
                {
                    await OnPrivateChatCreated.Invoke(chat);
                }
            });

            await _hubConnection.StartAsync();
        }

        public async Task DisconnectAsync()
        {
            if (_hubConnection != null)
            {
                await _hubConnection.StopAsync();
            }
        }

        public async Task JoinChatAsync(int chatId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("JoinChat", chatId);
            }
        }

        public async Task LeaveChatAsync(int chatId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("LeaveChat", chatId);
            }
        }

        public async Task SendMessageAsync(int chatId, string content, string? imageUrl = null)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("SendMessage", chatId, content, imageUrl);
            }
        }

        public async Task UpdateMessageAsync(int messageId, string content, string? imageUrl = null)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("UpdateMessage", messageId, content, imageUrl);
            }
        }

        public async Task DeleteMessageAsync(int messageId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("DeleteMessage", messageId);
            }
        }

        public async Task GetChatMessagesAsync(int chatId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("GetChatMessages", chatId);
            }
        }

        public async Task AddParticipantAsync(int chatId, int participantId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("AddParticipant", chatId, participantId);
            }
        }

        public async Task RemoveParticipantAsync(int chatId, int participantId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("RemoveParticipant", chatId, participantId);
            }
        }

        public async Task GetUserChatsListAsync()
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("GetUserChatsList");
            }
        }

        public async Task GetChatByIdAsync(int chatId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("GetChatById", chatId);
            }
        }

        public async Task GetMovieChatsListAsync(int movieId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("GetMovieChatsList", movieId);
            }
        }

        public async Task CreateChatAsync(object createChatDto)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("CreateChat", createChatDto);
            }
        }

        public async Task CreatePrivateChatAsync(int recipientId)
        {
            if (_hubConnection?.State == HubConnectionState.Connected)
            {
                await _hubConnection.InvokeAsync("CreatePrivateChat", recipientId);
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_hubConnection != null)
            {
                await _hubConnection.DisposeAsync();
            }
        }
    }
}
