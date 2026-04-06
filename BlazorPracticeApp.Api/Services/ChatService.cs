using BlazorPracticeApp.Api.ContextDatabase;
using BlazorPracticeApp.Api.DTOs;
using BlazorPracticeApp.Api.Interfaces;
using BlazorPracticeApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorPracticeApp.Api.Services
{
    public class ChatService : IChatService
    {
        private readonly ContextDb _context;

        public ChatService(ContextDb context)
        {
            _context = context;
        }

        public async Task<ChatDto?> GetChatByIdAsync(int chatId)
        {
            var chat = await _context.Chats.FirstOrDefaultAsync(c => c.Id == chatId);
            if (chat == null) return null;

            var messages = await _context.ChatMessages
                .Where(m => m.ChatId == chatId)
                .ToListAsync();

            var participants = await _context.ChatParticipants
                .Where(p => p.ChatId == chatId)
                .ToListAsync();

            var creator = await _context.Users.FirstOrDefaultAsync(u => u.Id == chat.CreatedById);
            var messageUsers = await _context.Users
                .Where(u => messages.Select(m => m.UserId).Contains(u.Id))
                .ToListAsync();

            var participantUsers = await _context.Users
                .Where(u => participants.Select(p => p.UserId).Contains(u.Id))
                .ToListAsync();

            var messageDtos = messages.Select(m => new ChatMessageDto
            {
                Id = m.Id,
                ChatId = m.ChatId,
                UserId = m.UserId,
                UserName = messageUsers.FirstOrDefault(u => u.Id == m.UserId)?.Name,
                Content = m.Content,
                ImageUrl = m.ImageUrl,
                CreatedAt = m.CreatedAt,
                UpdatedAt = m.UpdatedAt
            }).ToList();

            var participantDtos = participants.Select(p => new ChatParticipantDto
            {
                Id = p.Id,
                UserId = p.UserId,
                UserName = participantUsers.FirstOrDefault(u => u.Id == p.UserId)?.Name,
                JoinedAt = p.JoinedAt
            }).ToList();

            return new ChatDto
            {
                Id = chat.Id,
                Name = chat.Name,
                MovieId = chat.MovieId,
                IsPrivate = chat.IsPrivate,
                CreatedById = chat.CreatedById,
                CreatedByName = creator?.Name,
                CreatedAt = chat.CreatedAt,
                Messages = messageDtos,
                Participants = participantDtos
            };
        }

        public async Task<List<ChatDto>> GetUserChatsAsync(int userId)
        {
            var participantChatIds = await _context.ChatParticipants
                .Where(p => p.UserId == userId)
                .Select(p => p.ChatId)
                .ToListAsync();

            var chats = await _context.Chats
                .Where(c => participantChatIds.Contains(c.Id))
                .ToListAsync();

            var result = new List<ChatDto>();
            foreach (var chat in chats)
            {
                var dto = await GetChatByIdAsync(chat.Id);
                if (dto != null) result.Add(dto);
            }

            return result;
        }

        public async Task<List<ChatDto>> GetMovieChatsAsync(int movieId)
        {
            var chats = await _context.Chats
                .Where(c => c.MovieId == movieId && !c.IsPrivate)
                .ToListAsync();

            var result = new List<ChatDto>();
            foreach (var chat in chats)
            {
                var dto = await GetChatByIdAsync(chat.Id);
                if (dto != null) result.Add(dto);
            }

            return result;
        }

        public async Task<ChatDto> CreateChatAsync(CreateChatDto createChatDto, int userId)
        {
            var chat = new Chat
            {
                Name = createChatDto.Name,
                MovieId = createChatDto.MovieId,
                IsPrivate = createChatDto.IsPrivate,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Chats.Add(chat);
            await _context.SaveChangesAsync();

            var participant = new ChatParticipant
            {
                ChatId = chat.Id,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };
            _context.ChatParticipants.Add(participant);

            if (createChatDto.ParticipantIds != null)
            {
                foreach (var participantId in createChatDto.ParticipantIds.Where(id => id != userId))
                {
                    var newParticipant = new ChatParticipant
                    {
                        ChatId = chat.Id,
                        UserId = participantId,
                        JoinedAt = DateTime.UtcNow
                    };
                    _context.ChatParticipants.Add(newParticipant);
                }
            }

            await _context.SaveChangesAsync();

            return await GetChatByIdAsync(chat.Id) ?? new ChatDto();
        }

        public async Task<ChatDto> CreatePrivateChatAsync(int userId, int recipientId)
        {
            var existingChat = await _context.ChatParticipants
                .Where(p => p.UserId == userId || p.UserId == recipientId)
                .GroupBy(p => p.ChatId)
                .Where(g => g.Count() == 2)
                .Select(g => g.Key)
                .FirstOrDefaultAsync();

            if (existingChat > 0)
            {
                var existingChatData = await _context.Chats.FirstOrDefaultAsync(c => c.Id == existingChat && c.IsPrivate);
                if (existingChatData != null)
                {
                    return await GetChatByIdAsync(existingChat) ?? new ChatDto();
                }
            }

            var recipient = await _context.Users.FindAsync(recipientId);
            if (recipient == null)
                throw new Exception("Recipient not found");

            var createDto = new CreateChatDto
            {
                Name = $"Private: {recipient.Name}",
                IsPrivate = true,
                ParticipantIds = new List<int> { userId, recipientId }
            };

            return await CreateChatAsync(createDto, userId);
        }

        public async Task<ChatMessageDto> SendMessageAsync(int chatId, int userId, SendMessageDto sendMessageDto)
        {
            var chat = await _context.Chats.FindAsync(chatId);
            if (chat == null)
                throw new Exception("Chat not found");

            var participant = await _context.ChatParticipants
                .FirstOrDefaultAsync(p => p.ChatId == chatId && p.UserId == userId);
            if (participant == null)
                throw new Exception("User is not a participant of this chat");

            var message = new ChatMessage
            {
                ChatId = chatId,
                UserId = userId,
                Content = sendMessageDto.Content,
                ImageUrl = sendMessageDto.ImageUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.ChatMessages.Add(message);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(userId);

            return new ChatMessageDto
            {
                Id = message.Id,
                ChatId = message.ChatId,
                UserId = message.UserId,
                UserName = user?.Name,
                Content = message.Content,
                ImageUrl = message.ImageUrl,
                CreatedAt = message.CreatedAt,
                UpdatedAt = message.UpdatedAt
            };
        }

        public async Task<ChatMessageDto> UpdateMessageAsync(int messageId, int userId, SendMessageDto sendMessageDto)
        {
            var message = await _context.ChatMessages.FindAsync(messageId);
            if (message == null)
                throw new Exception("Message not found");

            var chat = await _context.Chats.FindAsync(message.ChatId);
            var user = await _context.Users.FindAsync(userId);
            var isAdmin = user?.RoleId == 1;

            if (message.UserId != userId && !isAdmin)
                throw new Exception("You can only edit your own messages");

            message.Content = sendMessageDto.Content;
            message.ImageUrl = sendMessageDto.ImageUrl;
            message.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ChatMessageDto
            {
                Id = message.Id,
                ChatId = message.ChatId,
                UserId = message.UserId,
                UserName = user?.Name,
                Content = message.Content,
                ImageUrl = message.ImageUrl,
                CreatedAt = message.CreatedAt,
                UpdatedAt = message.UpdatedAt
            };
        }

        public async Task DeleteMessageAsync(int messageId, int userId)
        {
            var message = await _context.ChatMessages.FindAsync(messageId);
            if (message == null)
                throw new Exception("Message not found");

            var user = await _context.Users.FindAsync(userId);
            var isAdmin = user?.RoleId == 1;

            if (message.UserId != userId && !isAdmin)
                throw new Exception("You can only delete your own messages");

            _context.ChatMessages.Remove(message);
            await _context.SaveChangesAsync();
        }

        public async Task AddParticipantAsync(int chatId, int userId)
        {
            var chat = await _context.Chats.FindAsync(chatId);
            if (chat == null)
                throw new Exception("Chat not found");

            var existing = await _context.ChatParticipants
                .FirstOrDefaultAsync(p => p.ChatId == chatId && p.UserId == userId);
            if (existing != null)
                return;

            var participant = new ChatParticipant
            {
                ChatId = chatId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };

            _context.ChatParticipants.Add(participant);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveParticipantAsync(int chatId, int userId)
        {
            var participant = await _context.ChatParticipants
                .FirstOrDefaultAsync(p => p.ChatId == chatId && p.UserId == userId);
            if (participant != null)
            {
                _context.ChatParticipants.Remove(participant);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<ChatMessageDto>> GetChatMessagesAsync(int chatId)
        {
            var messages = await _context.ChatMessages
                .Where(m => m.ChatId == chatId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            var userIds = messages.Select(m => m.UserId).Distinct();
            var users = await _context.Users
                .Where(u => userIds.Contains(u.Id))
                .ToListAsync();

            return messages.Select(m => new ChatMessageDto
            {
                Id = m.Id,
                ChatId = m.ChatId,
                UserId = m.UserId,
                UserName = users.FirstOrDefault(u => u.Id == m.UserId)?.Name,
                Content = m.Content,
                ImageUrl = m.ImageUrl,
                CreatedAt = m.CreatedAt,
                UpdatedAt = m.UpdatedAt
            }).ToList();
        }
    }
}
