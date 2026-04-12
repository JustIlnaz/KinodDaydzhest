// Сервер: Microsoft.AspNetCore.SignalR (Hub, Groups, Clients)
using BlazorPracticeApp.Api.ContextDatabase;
using BlazorPracticeApp.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BlazorPracticeApp.Api.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ChatHub> _logger;
        private const int AdminRoleId = 1;

        public ChatHub(IServiceScopeFactory scopeFactory, ILogger<ChatHub> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private string? GetToken()
        {
            var http = Context.GetHttpContext();
            var q = http?.Request.Query["access_token"].FirstOrDefault();
            if (!string.IsNullOrEmpty(q))
                return q;
            return http?.Request.Headers["Authorization"].FirstOrDefault();
        }

        private async Task<(int userId, int? roleId, User user)?> ResolveUserAsync()
        {
            var token = GetToken();
            if (string.IsNullOrEmpty(token))
                return null;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var session = await db.Sessions
                .Include(s => s.Users)
                .FirstOrDefaultAsync(s => s.Token == token);
            if (session?.Users == null)
                return null;

            return (session.UserId, session.Users.RoleId, session.Users);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var u = await ResolveUserAsync();
            if (u != null)
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(u.Value.userId));
            await base.OnDisconnectedAsync(exception);
        }

        private static string UserGroup(int userId) => $"user_{userId}";

        private static string ChatGroup(int chatId) => $"chat_{chatId}";

        /// <summary>Подписка на личные уведомления (список чатов).</summary>
        public async Task InitializeConnection()
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(u.Value.userId));
            await Clients.Caller.SendAsync("ConnectionReady");
        }

        public async Task GetUserChats()
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var isAdmin = u.Value.roleId == AdminRoleId;

            List<int> chatIds;
            List<Chat> chats;
            if (isAdmin)
            {
                chats = await db.Chats.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync();
                chatIds = chats.Select(c => c.Id).ToList();
            }
            else
            {
                chatIds = await db.ChatParticipants
                    .Where(p => p.UserId == u.Value.userId)
                    .Select(p => p.ChatId)
                    .ToListAsync();

                chats = await db.Chats
                    .AsNoTracking()
                    .Where(c => chatIds.Contains(c.Id))
                    .OrderByDescending(c => c.CreatedAt)
                    .ToListAsync();
            }

            var participantRows = await db.ChatParticipants
                .AsNoTracking()
                .Where(p => chatIds.Contains(p.ChatId))
                .Join(db.Users.AsNoTracking(), p => p.UserId, user => user.Id, (p, user) => new { p.ChatId, p.UserId, user.Name })
                .ToListAsync();

            var dto = chats.Select(c => new
            {
                c.Id,
                c.Name,
                c.IsPrivate,
                c.MovieId,
                Participants = participantRows
                    .Where(x => x.ChatId == c.Id)
                    .Select(x => new { UserId = x.UserId, UserName = x.Name ?? "Пользователь" })
                    .ToList()
            }).ToList();

            await Clients.Caller.SendAsync("UserChats", dto);
        }

        public async Task JoinChat(int chatId)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var isAdmin = u.Value.roleId == AdminRoleId;
            var isMember = await db.ChatParticipants.AnyAsync(p => p.ChatId == chatId && p.UserId == u.Value.userId);
            if (!isMember && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нет доступа к этому чату");
                return;
            }

            var chatExists = await db.Chats.AnyAsync(c => c.Id == chatId);
            if (!chatExists)
            {
                await Clients.Caller.SendAsync("Error", "Чат не найден");
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, ChatGroup(chatId));
        }

        public async Task LeaveChat(int chatId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatGroup(chatId));
        }

        public async Task GetChatMessages(int chatId)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var isAdmin = u.Value.roleId == AdminRoleId;
            var isMember = await db.ChatParticipants.AnyAsync(p => p.ChatId == chatId && p.UserId == u.Value.userId);
            if (!isMember && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нет доступа к этому чату");
                return;
            }

            var list = await db.ChatMessages
                .AsNoTracking()
                .Where(m => m.ChatId == chatId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    m.Id,
                    m.ChatId,
                    m.UserId,
                    m.UserName,
                    m.Content,
                    m.ImageUrl,
                    m.CreatedAt,
                    m.UpdatedAt
                })
                .ToListAsync();

            await Clients.Caller.SendAsync("ChatMessages", chatId, list);
        }

        public async Task<bool> SendMessage(int chatId, string? content, string? imageUrl)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return false;
            }

            var text = content?.Trim() ?? "";
            var img = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
            if (text.Length == 0 && string.IsNullOrEmpty(img))
            {
                await Clients.Caller.SendAsync("Error", "Пустое сообщение");
                return false;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var isMember = await db.ChatParticipants.AnyAsync(p => p.ChatId == chatId && p.UserId == u.Value.userId);
            if (!isMember)
            {
                await Clients.Caller.SendAsync("Error", "Нет доступа к этому чату");
                return false;
            }

            try
            {
                var msg = new ChatMessage
                {
                    ChatId = chatId,
                    UserId = u.Value.userId,
                    UserName = u.Value.user.Name ?? "Пользователь",
                    Content = text.Length > 0 ? text : null,
                    ImageUrl = img,
                    CreatedAt = DateTime.UtcNow
                };
                db.ChatMessages.Add(msg);
                await db.SaveChangesAsync();

                var payload = new
                {
                    msg.Id,
                    msg.ChatId,
                    msg.UserId,
                    msg.UserName,
                    msg.Content,
                    msg.ImageUrl,
                    msg.CreatedAt,
                    msg.UpdatedAt
                };

                await Clients.Group(ChatGroup(chatId)).SendAsync("ChatMessageAdded", chatId, payload);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendMessage failed for chat {ChatId}", chatId);
                await Clients.Caller.SendAsync("Error", "Не удалось отправить сообщение. Попробуйте уменьшить размер фото.");
                return false;
            }
        }

        public async Task CreateChat(string? name, int? movieId)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            var trimmed = name?.Trim() ?? "";
            if (trimmed.Length == 0)
            {
                await Clients.Caller.SendAsync("Error", "Укажите название чата");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            if (movieId is > 0)
            {
                var movieExists = await db.Movies.AnyAsync(m => m.Id == movieId);
                if (!movieExists)
                {
                    await Clients.Caller.SendAsync("Error", "Фильм не найден");
                    return;
                }
            }
            else
                movieId = null;

            var chat = new Chat
            {
                Name = trimmed,
                IsPrivate = false,
                MovieId = movieId,
                CreatedById = u.Value.userId,
                CreatedAt = DateTime.UtcNow
            };
            db.Chats.Add(chat);
            await db.SaveChangesAsync();

            db.ChatParticipants.Add(new ChatParticipant
            {
                ChatId = chat.Id,
                UserId = u.Value.userId,
                JoinedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            await Clients.Caller.SendAsync("ChatCreated", chat.Id);
            await NotifyParticipantsChatListUpdated(new[] { u.Value.userId });
        }

        public async Task CreatePrivateChat(int otherUserId)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            if (otherUserId <= 0 || otherUserId == u.Value.userId)
            {
                await Clients.Caller.SendAsync("Error", "Некорректный пользователь");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var otherExists = await db.Users.AnyAsync(x => x.Id == otherUserId);
            if (!otherExists)
            {
                await Clients.Caller.SendAsync("Error", "Пользователь не найден");
                return;
            }

            var existingId = await FindPrivateChatIdAsync(db, u.Value.userId, otherUserId);
            if (existingId != null)
            {
                await Clients.Caller.SendAsync("ChatCreated", existingId.Value);
                await NotifyParticipantsChatListUpdated(new[] { u.Value.userId, otherUserId });
                return;
            }

            var me = await db.Users.AsNoTracking().FirstAsync(x => x.Id == u.Value.userId);
            var other = await db.Users.AsNoTracking().FirstAsync(x => x.Id == otherUserId);
            var title = $"Личный: {me.Name ?? "Я"} ↔ {other.Name ?? "Собеседник"}";

            var chat = new Chat
            {
                Name = title,
                IsPrivate = true,
                MovieId = null,
                CreatedById = u.Value.userId,
                CreatedAt = DateTime.UtcNow
            };
            db.Chats.Add(chat);
            await db.SaveChangesAsync();

            var now = DateTime.UtcNow;
            db.ChatParticipants.Add(new ChatParticipant { ChatId = chat.Id, UserId = u.Value.userId, JoinedAt = now });
            db.ChatParticipants.Add(new ChatParticipant { ChatId = chat.Id, UserId = otherUserId, JoinedAt = now });
            await db.SaveChangesAsync();

            await Clients.Caller.SendAsync("ChatCreated", chat.Id);
            await NotifyParticipantsChatListUpdated(new[] { u.Value.userId, otherUserId });
        }

        private static async Task<int?> FindPrivateChatIdAsync(ContextDb db, int a, int b)
        {
            var minId = Math.Min(a, b);
            var maxId = Math.Max(a, b);

            var candidateIds = await db.ChatParticipants
                .Where(p => p.UserId == a)
                .Select(p => p.ChatId)
                .ToListAsync();

            foreach (var chatId in candidateIds)
            {
                var isPrivate = await db.Chats.AsNoTracking()
                    .AnyAsync(c => c.Id == chatId && c.IsPrivate);
                if (!isPrivate)
                    continue;

                var users = await db.ChatParticipants
                    .Where(p => p.ChatId == chatId)
                    .Select(p => p.UserId)
                    .OrderBy(x => x)
                    .ToListAsync();

                if (users.Count == 2 && users[0] == minId && users[1] == maxId)
                    return chatId;
            }

            return null;
        }

        public async Task<bool> UpdateMessage(int messageId, string? content, string? imageUrl)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return false;
            }

            var text = content?.Trim() ?? "";
            var img = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
            if (text.Length == 0 && string.IsNullOrEmpty(img))
            {
                await Clients.Caller.SendAsync("Error", "Сообщение не может быть пустым");
                return false;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var msg = await db.ChatMessages.FirstOrDefaultAsync(m => m.Id == messageId);
            if (msg == null)
            {
                await Clients.Caller.SendAsync("Error", "Сообщение не найдено");
                return false;
            }

            var isAdmin = u.Value.roleId == AdminRoleId;
            if (msg.UserId != u.Value.userId && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нельзя редактировать чужое сообщение");
                return false;
            }

            var isMember = await db.ChatParticipants.AnyAsync(p => p.ChatId == msg.ChatId && p.UserId == u.Value.userId);
            if (!isMember && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нет доступа");
                return false;
            }

            try
            {
                msg.Content = text.Length > 0 ? text : null;
                msg.ImageUrl = img;
                msg.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();

                var payload = new
                {
                    msg.Id,
                    msg.ChatId,
                    msg.UserId,
                    msg.UserName,
                    msg.Content,
                    msg.ImageUrl,
                    msg.CreatedAt,
                    msg.UpdatedAt
                };

                await Clients.Group(ChatGroup(msg.ChatId)).SendAsync("ChatMessageUpdated", msg.ChatId, payload);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UpdateMessage failed for message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", "Не удалось сохранить изменения.");
                return false;
            }
        }

        public async Task DeleteMessage(int messageId)
        {
            var u = await ResolveUserAsync();
            if (u == null)
            {
                await Clients.Caller.SendAsync("Error", "Нужна авторизация");
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ContextDb>();
            var msg = await db.ChatMessages.FirstOrDefaultAsync(m => m.Id == messageId);
            if (msg == null)
            {
                await Clients.Caller.SendAsync("Error", "Сообщение не найдено");
                return;
            }

            var isAdmin = u.Value.roleId == AdminRoleId;
            if (msg.UserId != u.Value.userId && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нельзя удалить чужое сообщение");
                return;
            }

            var isMember = await db.ChatParticipants.AnyAsync(p => p.ChatId == msg.ChatId && p.UserId == u.Value.userId);
            if (!isMember && !isAdmin)
            {
                await Clients.Caller.SendAsync("Error", "Нет доступа");
                return;
            }

            var chatId = msg.ChatId;
            db.ChatMessages.Remove(msg);
            await db.SaveChangesAsync();

            await Clients.Group(ChatGroup(chatId)).SendAsync("ChatMessageDeleted", chatId, messageId);
        }

        private async Task NotifyParticipantsChatListUpdated(int[] userIds)
        {
            foreach (var uid in userIds.Distinct())
                await Clients.Group(UserGroup(uid)).SendAsync("UserChatsUpdated");
        }
    }
}
