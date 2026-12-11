using System;
using NUnit.Framework;
using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Exceptions;
using StreamGuide.Services;
using System.Linq;
using System.Collections.Generic;


namespace StreamGuide.NUnitTests
{
    public class StreamGuardTests
    {
        private StreamGuardDatabaseService databaseService;

        [SetUp]
        public void Setup()
        {
            string testConnectionString =
                "Server=localhost;Database=StreamGuardTestDB;Integrated Security=True;TrustServerCertificate=True;";

            databaseService =
                new StreamGuardDatabaseService(testConnectionString);
        }

        [Test]
        public void StartStream_ShouldCreateNewStream()
        {
            var stream = databaseService.StartStream(
                1,
                "NUnit Test Stream"
            );

            Assert.That(stream, Is.Not.Null);
            Assert.That(stream.StreamID, Is.GreaterThan(0));
        }
        [Test]
        public void EndStream_ShouldEndExistingStream()
        {
            var stream = databaseService.StartStream(
                1,
                "NUnit End Test Stream"
            );

            databaseService.EndStream(stream.StreamID);

            Assert.That(stream.StreamID, Is.GreaterThan(0));
        }

        [Test]
        public void TC01_PostCleanMessage_ShouldRemainVisible()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Clean Message Test"
            );

            // Act
            var message = service.PostMessage(
                stream.StreamID,
                1,
                "Hello everyone!"
            );

            // Assert
            Assert.That(message.Status, Is.EqualTo("Visible"));
            Assert.That(service.GetAllActions(), Is.Empty);
        }

        [Test]
        public void TC02_PostMessageWithBannedTerm_ShouldBeHidden()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Banned Word Test"
            );

            // Act
            var message = service.PostMessage(
                stream.StreamID,
                1,
                "This message contains badword"
            );

            // Assert
            Assert.That(message.Status, Is.EqualTo("Hidden"));
            Assert.That(service.GetAllActions().Count, Is.EqualTo(1));
        }


        [Test]
        public void TC03_BorderlineMessage_ShouldBeEscalated()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Escalation Test"
            );

            ChatMessage message = null;

            // Act: Send messages to trigger rate limiting
            for (int i = 1; i <= 6; i++)
            {
                message = service.PostMessage(
                    stream.StreamID,
                    1,
                    "Hello everyone!"
                );
            }

            // Assert
            Assert.That(message.Status, Is.EqualTo("Escalated"));

            Assert.That(
                service.GetAllActions().Any(a => a.ActionType == "Escalate"),
                Is.True
            );
        }

        [Test]
        public void TC04_BannedViewer_ShouldThrowViewerBannedException()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Viewer Ban Test"
            );

            service.BanViewer(
                1,
                stream.StreamID,
                TimeSpan.FromMinutes(5)
            );

            // Act and Assert
            Assert.Throws<ViewerBannedException>(() =>
                service.PostMessage(
                    stream.StreamID,
                    1,
                    "Hello everyone!"
                )
            );
        }


        [Test]
        public void TC05_PostMessageToEndedStream_ShouldThrowException()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Ended Stream Test"
            );

            service.EndStream(stream.StreamID);

            // Act and Assert
            Assert.Throws<StreamNotLiveException>(() =>
                service.PostMessage(
                    stream.StreamID,
                    1,
                    "Hello everyone!"
                )
            );
        }

        [Test]
        public void TC06_ModerationRules_ShouldSupportPolymorphism()
        {
            // Arrange
            StreamGuardServiceImpl service =
                new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1,
                "Polymorphism Test"
            );

            // Act
            var normalMessage = service.PostMessage(
                stream.StreamID,
                1,
                "Hello everyone!"
            );

            var bannedMessage = service.PostMessage(
                stream.StreamID,
                2,
                "This contains badword"
            );

            // Assert
            Assert.That(normalMessage.Status, Is.EqualTo("Visible"));
            Assert.That(bannedMessage.Status, Is.EqualTo("Hidden"));
        }


        [Test]
        public void TC07_GetActionCountByType_ShouldReturnCorrectCounts()
        {
            // Arrange
            List<ModerationAction> actions = new List<ModerationAction>
    {
        new ModerationAction(1, 2, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(2, 3, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(3, 4, "Escalate", "Suspicious message", DateTime.Now)
    };

            // Act
            var result = StreamAnalytics.GetActionCountByType(actions);

            // Assert
            Assert.That(result["Hide"], Is.EqualTo(2));
            Assert.That(result["Escalate"], Is.EqualTo(1));
        }


        [Test]
        public void TC07_GetRepeatOffenders_ShouldIdentifyRepeatedViewers()
        {
            // Arrange: Create viewers
            List<Viewer> viewers = new List<Viewer>
    {
        new Viewer(1, "Harshini", "harshini@test.com"),
        new Viewer(2, "Arun", "arun@test.com")
    };

            // Arrange: Create chat messages
            List<ChatMessage> messages = new List<ChatMessage>
    {
        new ChatMessage(1, 1, 1, "badword", DateTime.Now, "Hidden"),
        new ChatMessage(2, 1, 1, "badword", DateTime.Now, "Hidden"),
        new ChatMessage(3, 1, 2, "badword", DateTime.Now, "Hidden")
    };

            // Arrange: Create moderation actions
            List<ModerationAction> actions = new List<ModerationAction>
    {
        new ModerationAction(1, 1, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(2, 2, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(3, 3, "Hide", "Bad word", DateTime.Now)
    };

            // Act: Minimum actions required = 1
            List<Viewer> result = StreamAnalytics.GetRepeatOffenders(
                viewers,
                actions,
                messages,
                1
            );

            // Assert
            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].ViewerID, Is.EqualTo(1));
            Assert.That(result[0].Username, Is.EqualTo("Harshini"));
        }



       /* [Test]
        public void TC07_GetUnhealthiestStreams_ShouldReturnHighestModerationActivity()
        {
            // Arrange: Create streams
            List<Stream> streams = new List<Stream>
    {
        new Stream(1, 1, "CSharp Live"),
        new Stream(2, 1, "Java Live"),
        new Stream(3, 1, "Python Live")
    };

            // Arrange: Create chat messages
            List<ChatMessage> messages = new List<ChatMessage>
    {
        new ChatMessage(1, 1, 1, "badword", DateTime.Now, "Hidden"),
        new ChatMessage(2, 1, 1, "badword", DateTime.Now, "Hidden"),
        new ChatMessage(3, 2, 1, "badword", DateTime.Now, "Hidden"),
        new ChatMessage(4, 3, 1, "badword", DateTime.Now, "Hidden")
    };

            // Arrange: Create moderation actions
            List<ModerationAction> actions = new List<ModerationAction>
    {
        new ModerationAction(1, 1, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(2, 2, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(3, 3, "Hide", "Bad word", DateTime.Now),
        new ModerationAction(4, 4, "Hide", "Bad word", DateTime.Now)
    };

            // Act
            List<StreamHealthSummary> result =
                StreamAnalytics.GetUnhealthiestStreams(
                    streams,
                    actions,
                    messages,
                    2
                );

            // Assert
            Assert.That(result.Count, Is.EqualTo(2));

            Assert.That(result[0].StreamID, Is.EqualTo(1));
            Assert.That(result[0].ActionCount, Is.EqualTo(2));

            Assert.That(result[1].StreamID, Is.EqualTo(2));
            Assert.That(result[1].ActionCount, Is.EqualTo(1));
        }*/















    }
}
