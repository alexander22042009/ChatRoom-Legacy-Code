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
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            Data.ChatRoom room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.Add(new Message
            {
                Content = "First message",
                ChatRoomId = room.Id,
                OwnerId = this.testDb.GuestUserTwo.Id,
            });
            this.dbContext.Messages.Add(new Message
            {
                Content = "Second message",
                ChatRoomId = room.Id,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel result = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(room.Id));
                Assert.That(result.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(result.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(result.Members, Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.UserName,
                    this.testDb.GuestUserTwo.UserName,
                }));
                Assert.That(result.Messages.Select(m => m.Content),
                    Is.EqualTo(new[] { "First message", "Second message" }));
                Assert.That(result.Messages.Select(m => m.Owner),
                    Is.EqualTo(new[] { this.testDb.GuestUserTwo.UserName, this.testDb.GuestUser.UserName }));
            }
        }

        [Test]
        public async Task Test_GetChatDetails_InvalidRoom_ReturnsNull()
        {
            ChatRoomViewModel result = await this.chatService
                .GetChatDetailsAsync(-1, this.testDb.GuestUser.Id);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsCountBefore = await this.dbContext.ChatRooms.CountAsync();
            ChatRoomFormModel model = new ChatRoomFormModel
            {
                Name = "Maria's Room",
            };
            string ownerId = this.testDb.UserMaria.Id;

            // Act
            int newRoomId = await this.chatService.SaveChatRoomAsync(model, ownerId);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            Data.ChatRoom savedRoom = await freshContext.ChatRooms.FindAsync(newRoomId);
            Assert.That(savedRoom, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await freshContext.ChatRooms.CountAsync(), Is.EqualTo(roomsCountBefore + 1));
                Assert.That(savedRoom.Name, Is.EqualTo(model.Name));
                Assert.That(savedRoom.OwnerId, Is.EqualTo(ownerId));
                Assert.That(
                    await freshContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == newRoomId && cu.ChatUserId == ownerId),
                    Is.True,
                    "The owner should become a member of the new room.");
            }
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomsCountBefore = await this.dbContext.ChatRooms.CountAsync();
            int roomId = this.testDb.LondonChatRoom.Id;

            // Act
            await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await freshContext.ChatRooms.CountAsync(), Is.EqualTo(roomsCountBefore - 1));
                Assert.That(await freshContext.ChatRooms.FindAsync(roomId), Is.Null);
                Assert.That(await freshContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id), Is.Not.Null);
            }
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            ChatRoomFormModel model = new ChatRoomFormModel
            {
                Name = "Our Journey to Paris",
            };

            // Act
            await this.chatService.EditChatRoomAsync(roomId, model);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            Data.ChatRoom editedRoom = await freshContext.ChatRooms.FindAsync(roomId);
            Data.ChatRoom otherRoom = await freshContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(editedRoom.Name, Is.EqualTo(model.Name));
                Assert.That(editedRoom.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(otherRoom.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            }
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsCorrectInfo()
        {
            ChatRoomModel result = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(result, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
                Assert.That(result.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
                Assert.That(result.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
                Assert.That(await this.chatService.GetChatRoomAsync(-1), Is.Null);
            }
        }

        [Test]
        public async Task Test_ExistsIsOwnerIsMember_ReturnCorrectValues()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await this.chatService.ExistsAsync(roomId), Is.True);
                Assert.That(await this.chatService.ExistsAsync(-1), Is.False);

                Assert.That(await this.chatService.IsOwnerAsync(roomId, this.testDb.GuestUser.Id), Is.True);
                Assert.That(await this.chatService.IsOwnerAsync(roomId, this.testDb.GuestUserTwo.Id), Is.False);

                Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.True);
                Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
            }
        }
    }
}
