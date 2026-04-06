using BlazorPracticeApp.Api.DTOs;

namespace BlazorPracticeApp.Api.Interfaces
{
    public interface IChatService
    {
        Task<ChatDto?> GetChatByIdAsync(int chatId);
        Task<List<ChatDto>> GetUserChatsAsync(int userId);
        Task<List<ChatDto>> GetMovieChatsAsync(int movieId);
        Task<ChatDto> CreateChatAsync(CreateChatDto createChatDto, int userId);
        Task<ChatDto> CreatePrivateChatAsync(int userId, int recipientId);
        Task<ChatMessageDto> SendMessageAsync(int chatId, int userId, SendMessageDto sendMessageDto);
        Task<ChatMessageDto> UpdateMessageAsync(int messageId, int userId, SendMessageDto sendMessageDto);
        Task DeleteMessageAsync(int messageId, int userId);
        Task AddParticipantAsync(int chatId, int userId);
        Task RemoveParticipantAsync(int chatId, int userId);
        Task<List<ChatMessageDto>> GetChatMessagesAsync(int chatId);
    }
}
