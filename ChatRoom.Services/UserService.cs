using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            string roomName = await this.GetRoomNameAsync(chatRoomId);
            if (roomName == null)
            {
                return null;
            }

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = roomName,
                Users = await this.dbContext.Users
                    .Where(u => !u.IsMemberOf.Any(m => m.ChatRoomId == chatRoomId))
                    .OrderBy(u => u.UserName)
                    .Select(u => new UserModel
                    {
                        Id = u.Id,
                        UserName = u.UserName,
                    })
                    .ToListAsync(),
            };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == chatRoomId);
            if (room == null)
            {
                return null;
            }

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = room.Name,
                Users = await this.dbContext.ChatRoomsUsers
                    .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                    .OrderBy(cu => cu.ChatUser.UserName)
                    .Select(cu => new UserModel
                    {
                        Id = cu.ChatUserId,
                        UserName = cu.ChatUser.UserName,
                    })
                    .ToListAsync(),
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (isMember)
            {
                return MembershipResult.AlreadyMember;
            }

            await this.dbContext.ChatRoomsUsers.AddAsync(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            // The owner must stay a member, otherwise they lose access to their own room.
            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        /// <summary>
        /// Checks that the room exists, that the current user owns it and that the selected user exists.
        /// </summary>
        private async Task<MembershipResult> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();
            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (currentUserId == null || ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            bool userExists = userId != null
                && await this.dbContext.Users.AnyAsync(u => u.Id == userId);
            if (!userExists)
            {
                return MembershipResult.UserNotFound;
            }

            return MembershipResult.Success;
        }

        private Task<string> GetRoomNameAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync();
    }
}
