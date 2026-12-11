using System;
using NUnit.Framework;
using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Exceptions;
using StreamGuide.Services;
using System.Linq;
using System.Collections.Generic;
using StreamEntity = StreamGuide.Entity.Stream;
using Moq;
using System.Diagnostics;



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


        [Test]
        public void TC07_GetUnhealthiestStreams_ShouldReturnHighestModerationActivity()
        {
            // Arrange: Create streams
            List<StreamEntity> streams = new List<StreamEntity>
    {
        new StreamEntity(1, 1, "CSharp Live", DateTime.Now, null, "Live"),
        new StreamEntity(2, 1, "Java Live", DateTime.Now, null, "Live"),
        new StreamEntity(3, 1, "Python Live", DateTime.Now, null, "Live")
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
        }

        [Test]
        public void BanViewer_ShouldCallDaoOnce()
        {
            // Arrange
            var mockDao = new Mock<IStreamGuardDao>();

            var service = new StreamGuardServiceImpl(mockDao.Object);

            int viewerId = 1;
            int streamId = 1;
            TimeSpan duration = TimeSpan.FromMinutes(10);

            // Act
            service.BanViewer(viewerId, streamId, duration);

            // Assert
            mockDao.Verify(
                dao => dao.BanViewer(viewerId, streamId, duration),
                Times.Once);
        }

        // TC09: Parameterized test for invalid ban durations
        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(-10)]
        public void BanViewer_ShouldRejectInvalidDuration(int minutes)
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            TimeSpan duration = TimeSpan.FromMinutes(minutes);

            // Act and Assert
            Assert.Throws<ArgumentException>(() =>
                service.BanViewer(1, 1, duration));
        }


        // TC10: Performance and latency test
        [Test]
        public void ModerationPipeline_ShouldProcessMessagesWithinOneSecond()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var streams = new List<StreamGuide.Entity.Stream>();

            // Create 50 live streams
            for (int i = 1; i <= 50; i++)
            {
                var stream = service.StartStream(
                    i, $"Performance Test Stream {i}");

                streams.Add(stream);
            }

            double maximumLatency = 0;
            int totalMessages = 0;

            // Act
            foreach (var stream in streams)
            {
                for (int i = 1; i <= 5; i++)
                {
                    Stopwatch stopwatch = Stopwatch.StartNew();

                    service.PostMessage(
                        stream.StreamID,
                        (stream.StreamID * 100) + i,
                        "Hello everyone!");

                    stopwatch.Stop();

                    double latency = stopwatch.Elapsed.TotalMilliseconds;

                    if (latency > maximumLatency)
                    {
                        maximumLatency = latency;
                    }

                    totalMessages++;
                }
            }

            // Assert
            Assert.That(totalMessages, Is.EqualTo(250));

            Assert.That(
                maximumLatency,
                Is.LessThan(1000),
                "Moderation decision exceeded one second.");
        }

        // TC11: EndStream with invalid stream ID
        [Test]
        public void EndStream_ShouldThrowExceptionForInvalidStream()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            var exception = Assert.Throws<StreamNotLiveException>(
                () => service.EndStream(999));

            Assert.That(
                exception.Message,
                Is.EqualTo("Stream not found or already ended."));
        }

        // TC12: Successfully end a live stream
        [Test]
        public void EndStream_ShouldSuccessfullyEndLiveStream()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            // Act
            service.EndStream(stream.StreamID);

            // Assert
            Assert.That(stream.Status, Is.EqualTo("Ended"));
            Assert.That(stream.EndedAt, Is.Not.Null);
        }

        // TC13: Post message to an invalid stream
        [Test]
        public void PostMessage_ShouldThrowExceptionForInvalidStream()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            Assert.Throws<StreamNotLiveException>(() =>
                service.PostMessage(
                    999,
                    1,
                    "Hello everyone!"
                ));
        }

        // TC14: Successfully post a valid message
        [Test]
        public void PostMessage_ShouldAcceptValidMessage()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            // Act
            var message = service.PostMessage(
                stream.StreamID,
                101,
                "Hello everyone!");

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message.Content, Is.EqualTo("Hello everyone!"));
            Assert.That(message.Status, Is.EqualTo("Visible"));
            Assert.That(message.StreamID, Is.EqualTo(stream.StreamID));
            Assert.That(message.ViewerID, Is.EqualTo(101));
        }

        // TC15: Score a message containing a banned keyword
        [Test]
        public void ScoreMessage_ShouldReturnCorrectScore()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            var message = service.PostMessage(
                stream.StreamID,
                101,
                "This contains badword");

            // Act
            int score = service.ScoreMessage(message.MessageID);

            // Assert
            Assert.That(score, Is.EqualTo(50));
        }

        // TC16: Hide a message manually
        [Test]
        public void HideMessage_ShouldChangeStatusToHidden()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            var message = service.PostMessage(
                stream.StreamID,
                101,
                "Hello everyone!");

            // Act
            service.HideMessage(
                message.MessageID,
                "Inappropriate content");

            // Assert
            Assert.That(message.Status, Is.EqualTo("Hidden"));

            var actions = service.GetAllActions();

            Assert.That(actions.Count, Is.EqualTo(1));
            Assert.That(actions[0].ActionType, Is.EqualTo("Hide"));
            Assert.That(
                actions[0].Reason,
                Is.EqualTo("Inappropriate content"));
        }

        // TC17: Escalate message to human moderator
        [Test]
        public void EscalateToHumanMod_ShouldChangeStatusToEscalated()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            var message = service.PostMessage(
                stream.StreamID,
                101,
                "Hello everyone!");

            // Act
            service.EscalateToHumanMod(message.MessageID);

            // Assert
            Assert.That(message.Status, Is.EqualTo("Escalated"));

            var actions = service.GetAllActions();

            Assert.That(actions.Count, Is.EqualTo(1));
            Assert.That(actions[0].ActionType, Is.EqualTo("Escalate"));
            Assert.That(
                actions[0].Reason,
                Is.EqualTo("Requires human moderator review"));
        }


        // TC18: Allow a hidden message
        [Test]
        public void AllowMessage_ShouldChangeStatusToVisible()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            var message = service.PostMessage(
                stream.StreamID,
                101,
                "Hello everyone!");

            service.HideMessage(
                message.MessageID,
                "Initially hidden");

            // Act
            service.AllowMessage(message.MessageID);

            // Assert
            Assert.That(message.Status, Is.EqualTo("Visible"));

            var actions = service.GetAllActions();

            Assert.That(actions.Count, Is.EqualTo(2));
            Assert.That(actions[1].ActionType, Is.EqualTo("Allow"));
            Assert.That(
                actions[1].Reason,
                Is.EqualTo("Approved by human moderator"));
        }


        // TC19: Lift ban and allow viewer to post again
        [Test]
        public void LiftBan_ShouldAllowViewerToPostMessage()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            int viewerId = 101;

            service.BanViewer(
                viewerId,
                stream.StreamID,
                TimeSpan.FromMinutes(10));

            // Act
            service.LiftBan(viewerId, stream.StreamID);

            // Assert
            var message = service.PostMessage(
                stream.StreamID,
                viewerId,
                "I can chat again!");

            Assert.That(message.Status, Is.EqualTo("Visible"));
            Assert.That(message.Content, Is.EqualTo("I can chat again!"));
        }

        // TC20: Score a message with an invalid ID
        [Test]
        public void ScoreMessage_ShouldThrowExceptionForInvalidMessageId()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            var exception = Assert.Throws<KeyNotFoundException>(
                () => service.ScoreMessage(999));

            Assert.That(
                exception.Message,
                Is.EqualTo("Message with ID 999 was not found."));
        }


        // TC21: Hide a message with an invalid ID
        [Test]
        public void HideMessage_ShouldThrowExceptionForInvalidMessageId()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            var exception = Assert.Throws<KeyNotFoundException>(
                () => service.HideMessage(999, "Inappropriate content"));

            Assert.That(
                exception.Message,
                Is.EqualTo("Message with ID 999 was not found."));
        }

        // TC22: Escalate an invalid message ID
        [Test]
        public void EscalateToHumanMod_ShouldThrowExceptionForInvalidMessageId()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            var exception = Assert.Throws<KeyNotFoundException>(
                () => service.EscalateToHumanMod(999));

            Assert.That(
                exception.Message,
                Is.EqualTo("Message with ID 999 was not found."));
        }

        // TC23: Allow an invalid message ID
        [Test]
        public void AllowMessage_ShouldThrowExceptionForInvalidMessageId()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            // Act & Assert
            var exception = Assert.Throws<KeyNotFoundException>(
                () => service.AllowMessage(999));

            Assert.That(
                exception.Message,
                Is.EqualTo("Message with ID 999 was not found."));
        }

        // TC24: Retrieve all messages
        [Test]
        public void GetAllMessages_ShouldReturnAllMessages()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            service.PostMessage(stream.StreamID, 101, "Hello!");
            service.PostMessage(stream.StreamID, 102, "How are you?");
            service.PostMessage(stream.StreamID, 103, "Welcome!");

            // Act
            var messages = service.GetAllMessages();

            // Assert
            Assert.That(messages.Count, Is.EqualTo(3));
            Assert.That(messages[0].Content, Is.EqualTo("Hello!"));
            Assert.That(messages[1].Content, Is.EqualTo("How are you?"));
            Assert.That(messages[2].Content, Is.EqualTo("Welcome!"));
        }


        // TC25: Retrieve all moderation actions
        [Test]
        public void GetAllActions_ShouldReturnAllActions()
        {
            // Arrange
            var service = new StreamGuardServiceImpl();

            var stream = service.StartStream(
                1, "NUnit Test Stream");

            var message1 = service.PostMessage(
                stream.StreamID, 101, "This contains badword");

            var message2 = service.PostMessage(
                stream.StreamID, 102, "Hello everyone!");

            service.HideMessage(
                message2.MessageID, "Manual moderation");

            // Act
            var actions = service.GetAllActions();

            // Assert
            Assert.That(actions.Count, Is.EqualTo(2));
            Assert.That(actions[0].ActionType, Is.EqualTo("Hide"));
            Assert.That(actions[1].ActionType, Is.EqualTo("Hide"));
        }

















    }
}
