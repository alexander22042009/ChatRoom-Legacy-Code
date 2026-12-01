using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsOwnerAsync(int chatRoomId, string userId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task DeleteChatRoomAsync(int chatRoomId);

        Task EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);
    }
}
