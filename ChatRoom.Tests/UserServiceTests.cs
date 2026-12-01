using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
                Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
                Assert.That(result.Users.Select(u => u.UserName), Is.EqualTo(new[] { this.testDb.UserMaria.UserName }));
            }
        }

        [Test]
        public async Task Test_GetUsersToAdd_InvalidRoom_ReturnsNull()
        {
            UserFormModel result = await this.userService.GetUsersToAddAsync(-1);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string userId = this.testDb.UserMaria.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, userId, this.testDb.GuestUser.Id);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            UserFormModel usersToAdd = await this.userService.GetUsersToAddAsync(roomId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(await this.MembersOfAsync(freshContext, roomId), Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.Id,
                    this.testDb.GuestUserTwo.Id,
                    userId,
                }));
                Assert.That(usersToAdd.Users, Is.Empty, "An added user should no longer be a candidate.");
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_ExistingMember_DoesNotDuplicate()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
                Assert.That(await this.MembersOfAsync(freshContext, roomId), Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.Id,
                    this.testDb.GuestUserTwo.Id,
                }));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoom_ReturnsRoomNotFound()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(-1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidUser_ReturnsUserNotFound()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(this.testDb.LondonChatRoom.Id, "non-existing-user-id", this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwner_CannotAdd()
        {
            // Arrange: GuestUserTwo is a member, but not the owner of LondonChatRoom
            int roomId = this.testDb.LondonChatRoom.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(await this.MembersOfAsync(freshContext, roomId), Does.Not.Contain(this.testDb.UserMaria.Id));
            }
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            // Assert: the owner (GuestUser) is not offered for removal
            Assert.That(result, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
                Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
                Assert.That(result.Users.Select(u => u.UserName), Is.EqualTo(new[] { this.testDb.GuestUserTwo.UserName }));
            }
        }

        [Test]
        public async Task Test_GetUsersToRemove_InvalidRoom_ReturnsNull()
        {
            UserFormModel result = await this.userService.GetUsersToRemoveAsync(-1);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string userId = this.testDb.GuestUserTwo.Id;

            // Act
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, userId, this.testDb.GuestUser.Id);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            UserFormModel usersToRemove = await this.userService.GetUsersToRemoveAsync(roomId);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(await this.MembersOfAsync(freshContext, roomId),
                    Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
                Assert.That(await this.MembersOfAsync(freshContext, this.testDb.UniChatRoom.Id), Does.Contain(userId),
                    "Membership in other rooms must not change.");
                Assert.That(usersToRemove.Users, Is.Empty);
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NotMember_ReturnsNotMember()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_Owner_CannotBeRemoved()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
                Assert.That(await this.MembersOfAsync(freshContext, roomId), Does.Contain(this.testDb.GuestUser.Id));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRoomOrUser_ReturnsNotFound()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult invalidRoom = await this.userService
                .RemoveUserFromRoomAsync(-1, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult invalidUser = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, "non-existing-user-id", this.testDb.GuestUser.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(invalidRoom, Is.EqualTo(MembershipResult.RoomNotFound));
                Assert.That(invalidUser, Is.EqualTo(MembershipResult.UserNotFound));
                Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwner_CannotRemove()
        {
            // Arrange: GuestUser is a member, but not the owner of UniChatRoom
            int roomId = this.testDb.UniChatRoom.Id;

            // Act
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(await this.MembersOfAsync(freshContext, roomId), Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.Id,
                    this.testDb.GuestUserTwo.Id,
                }));
            }
        }

        private Task<string[]> MembersOfAsync(ApplicationDbContext context, int chatRoomId)
            => context.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == chatRoomId)
                .Select(cu => cu.ChatUserId)
                .ToArrayAsync();
    }
}
