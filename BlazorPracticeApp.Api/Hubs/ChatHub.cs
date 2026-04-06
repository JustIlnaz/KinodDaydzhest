using BlazorPracticeApp.Api.DTOs;
using BlazorPracticeApp.Api.Interfaces;
using BlazorPracticeApp.Api.ContextDatabase;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace BlazorPracticeApp.Api.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IChatService _chatService;
        private readonly ContextDb _context;

        public ChatHub(IChatService chatService, ContextDb context)
        {
            _chatService = chatService;
            _context = context;
        }

        private async Task<int> GetUserIdAsync()
        {
            var token = Context.GetHttpContext()?.Request.Query["access_token"].ToString();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new UnauthorizedAccessException("User is not authenticated");
            }

            var session = await _context.Sessions.FirstOrDefaultAsync(s => s.Token == token);
            if (session == null)
            {
                throw new UnauthorizedAccessException("User is not authenticated");
            }

            return session.UserId;
        }

        public async Task GetUserChatsList()
        {
            var userId = await GetUserIdAsync();
            var chats = await _chatService.GetUserChatsAsync(userId);
            await Clients.Caller.SendAsync("UserChatsListLoaded", chats);
        }

        public async Task GetChatById(int chatId)
        {
            var chat = await _chatService.GetChatByIdAsync(chatId);
            await Clients.Caller.SendAsync("ChatLoaded", chat);
        }

        public async Task GetMovieChatsList(int movieId)
        {
            var chats = await _chatService.GetMovieChatsAsync(movieId);
            await Clients.Caller.SendAsync("MovieChatsListLoaded", chats);
        }

        public async Task CreateChat(CreateChatDto dto)
        {
            var userId = await GetUserIdAsync();
            var chat = await _chatService.CreateChatAsync(dto, userId);
            await Clients.Caller.SendAsync("ChatCreated", chat);
        }

        public async Task CreatePrivateChat(int recipientId)
        {
            var userId = await GetUserIdAsync();
            var chat = await _chatService.CreatePrivateChatAsync(userId, recipientId);
            await Clients.Caller.SendAsync("PrivateChatCreated", chat);
        }

        public override async Task OnConnectedAsync()
        {
            var userId = await GetUserIdAsync();
            if (userId > 0)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
            }
            await base.OnConnectedAsync();
        }

        public async Task JoinChat(int chatId)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"chat_{chatId}");
            await Clients.Group($"chat_{chatId}").SendAsync("UserJoined", userId, "joined the chat");
        }

        public async Task LeaveChat(int chatId)
        {
            var userId = await GetUserIdAsync();
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"chat_{chatId}");
            await Clients.Group($"chat_{chatId}").SendAsync("UserLeft", userId, "left the chat");
        }

        public async Task SendMessage(int chatId, string content, string? imageUrl = null)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                var sendMessageDto = new SendMessageDto { Content = content, ImageUrl = imageUrl };
                var messageDto = await _chatService.SendMessageAsync(chatId, userId, sendMessageDto);

                var message = new { messageDto.Id, messageDto.ChatId, messageDto.UserId, messageDto.UserName, messageDto.Content, messageDto.ImageUrl, messageDto.CreatedAt, messageDto.UpdatedAt };
                await Clients.Group($"chat_{chatId}").SendAsync("MessageReceived", message);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task UpdateMessage(int messageId, string content, string? imageUrl = null)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                var sendMessageDto = new SendMessageDto { Content = content, ImageUrl = imageUrl };
                var messageDto = await _chatService.UpdateMessageAsync(messageId, userId, sendMessageDto);

                var message = new { messageDto.Id, messageDto.ChatId, messageDto.UserId, messageDto.UserName, messageDto.Content, messageDto.ImageUrl, messageDto.CreatedAt, messageDto.UpdatedAt };
                await Clients.All.SendAsync("MessageUpdated", message);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task DeleteMessage(int messageId)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                await _chatService.DeleteMessageAsync(messageId, userId);
                await Clients.All.SendAsync("MessageDeleted", messageId);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task GetChatMessages(int chatId)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                var messages = await _chatService.GetChatMessagesAsync(chatId);
                var result = messages.Select(m => new { m.Id, m.ChatId, m.UserId, m.UserName, m.Content, m.ImageUrl, m.CreatedAt, m.UpdatedAt }).ToList();
                await Clients.Caller.SendAsync("ChatMessagesLoaded", result);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task AddParticipant(int chatId, int participantId)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                await _chatService.AddParticipantAsync(chatId, participantId);
                await Clients.Group($"chat_{chatId}").SendAsync("ParticipantAdded", participantId);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        public async Task RemoveParticipant(int chatId, int participantId)
        {
            var userId = await GetUserIdAsync();
            if (userId <= 0)
            {
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            try
            {
                await _chatService.RemoveParticipantAsync(chatId, participantId);
                await Clients.Group($"chat_{chatId}").SendAsync("ParticipantRemoved", participantId);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }
    }
}
