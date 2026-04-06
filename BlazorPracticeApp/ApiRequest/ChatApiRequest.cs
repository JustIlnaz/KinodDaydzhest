using BlazorPracticeApp.ApiRequest.Models;

namespace BlazorPracticeApp.ApiRequest
{
    public class ChatApiRequest
    {
        private readonly ChatSignalRService _signalR;

        public ChatApiRequest(ChatSignalRService signalR)
        {
            _signalR = signalR;
        }

        public void SetToken(string token)
        {
            _signalR.SetToken(token);
        }

        public async Task<List<Chat>?> GetUserChats()
        {
            try
            {
                await _signalR.EnsureConnectedAsync();
                return await _signalR.InvokeAsync<List<Chat>>("GetUserChatsList");
            }
            catch
            {
                return null;
            }
        }

        public async Task<Chat?> GetChat(int chatId)
        {
            try
            {
                await _signalR.EnsureConnectedAsync();
                return await _signalR.InvokeAsync<Chat>("GetChatById", chatId);
            }
            catch
            {
                return null;
            }
        }

        public async Task<List<Chat>?> GetMovieChats(int movieId)
        {
            try
            {
                await _signalR.EnsureConnectedAsync();
                return await _signalR.InvokeAsync<List<Chat>>("GetMovieChatsList", movieId);
            }
            catch
            {
                return null;
            }
        }

        public async Task<Chat?> CreateChat(string name, int? movieId, bool isPrivate, List<int>? participantIds)
        {
            try
            {
                await _signalR.EnsureConnectedAsync();
                var dto = new
                {
                    Name = name,
                    MovieId = movieId,
                    IsPrivate = isPrivate,
                    ParticipantIds = participantIds
                };
                return await _signalR.InvokeAsync<Chat>("CreateChat", dto);
            }
            catch
            {
                return null;
            }
        }

        public async Task<Chat?> CreatePrivateChat(int recipientId)
        {
            try
            {
                await _signalR.EnsureConnectedAsync();
                return await _signalR.InvokeAsync<Chat>("CreatePrivateChat", recipientId);
            }
            catch
            {
                return null;
            }
        }
    }
}
