
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using StreamGuide.Entity;
using StreamGuide.Services;
using StreamEntity = StreamGuide.Entity.Stream;

namespace StreamGuide.NUnitTests
{
    [TestFixture]
    public class AcceptanceTests
    {
        [Test]
        public async Task StreamHealth_ShouldCalculateMetricsConcurrently()
        {
            // Arrange
            DateTime now = DateTime.Now;

            var streams = new List<StreamEntity>
            {
                new StreamEntity(
                    1, 1, "CSharp Live", now, null, "Live")
            };

            var messages = new List<ChatMessage>
            {
                new ChatMessage(
                    1, 1, 101, "badword",
                    now.AddSeconds(-30), "Hidden"),

                new ChatMessage(
                    2, 1, 102, "Hello",
                    now.AddSeconds(-20), "Visible"),

                new ChatMessage(
                    3, 1, 103, "Welcome",
                    now.AddSeconds(-10), "Visible")
            };

            var actions = new List<ModerationAction>
            {
                new ModerationAction(
                    1, 1, "Hide", "Bad word", now)
            };

            StreamHealthAggregator aggregator =
                new StreamHealthAggregator();

            // Act
            List<StreamHealthSummary> results =
                await aggregator.AggregateAsync(
                    streams, actions, messages);

            // Assert
            Assert.That(results.Count, Is.EqualTo(1));

            Assert.That(
                results[0].MessageCount,
                Is.EqualTo(3));

            Assert.That(
                results[0].MessageRatePerMinute,
                Is.EqualTo(3));

            Assert.That(
                results[0].HideRatePercent,
                Is.EqualTo(100.0 / 3).Within(0.01));

            Assert.That(
                results[0].ActionCount,
                Is.EqualTo(1));
        }

        [Test]
        public async Task EscalationFanOut_ShouldNotifyBothDestinations()
        {
            // Arrange
            ChatMessage message = new ChatMessage(
                101,
                1,
                500,
                "Suspicious message",
                DateTime.Now,
                "Escalated");

            EscalationFanOut fanOut =
                new EscalationFanOut();

            // Act
            await fanOut.NotifyAsync(message);

            // Assert
            ChatMessage[] moderatorMessages =
                fanOut.GetModeratorQueue();

            string[] streamerNotifications =
                fanOut.GetStreamerEvents();

            Assert.That(
                moderatorMessages.Length,
                Is.EqualTo(1));

            Assert.That(
                moderatorMessages[0].MessageID,
                Is.EqualTo(101));

            Assert.That(
                streamerNotifications.Length,
                Is.EqualTo(1));

            Assert.That(
                streamerNotifications[0],
                Does.Contain("101"));
        }
    }
}
