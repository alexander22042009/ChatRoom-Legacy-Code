using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int messagesCountBefore = await this.dbContext.Messages.CountAsync();
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUserTwo.Id;
            MessageFormModel model = new MessageFormModel
            {
                NewMessage = "Hello from the tests!",
            };

            // Act
            await this.messageService.SaveMessageAsync(roomId, ownerId, model);

            // Assert
            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            Message savedMessage = await freshContext.Messages.SingleAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(await freshContext.Messages.CountAsync(), Is.EqualTo(messagesCountBefore + 1));
                Assert.That(savedMessage.Content, Is.EqualTo(model.NewMessage));
                Assert.That(savedMessage.ChatRoomId, Is.EqualTo(roomId));
                Assert.That(savedMessage.OwnerId, Is.EqualTo(ownerId));
            }
        }
    }
}
