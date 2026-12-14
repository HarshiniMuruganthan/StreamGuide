
using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using StreamGuide.Entity;

namespace StreamGuide.Services
{
    public class EscalationFanOut
    {
        private readonly ConcurrentQueue<ChatMessage> moderatorQueue =
            new ConcurrentQueue<ChatMessage>();

        private readonly ConcurrentQueue<string> streamerEvents =
            new ConcurrentQueue<string>();

        public async Task NotifyAsync(ChatMessage message)
        {
            Task moderatorTask = Task.Run(() =>
            {
                moderatorQueue.Enqueue(message);
            });

            Task streamerTask = Task.Run(() =>
            {
                streamerEvents.Enqueue(
                    $"Message {message.MessageID} was escalated for review."
                );
            });

            await Task.WhenAll(moderatorTask, streamerTask);
        }

        public void DisplayModeratorQueue()
        {
            foreach (ChatMessage message in moderatorQueue)
            {
                Console.WriteLine(
                    $"Message ID: {message.MessageID}, Content: {message.Content}"
                );
            }
        }

        public void DisplayStreamerEvents()
        {
            foreach (string eventMessage in streamerEvents)
            {
                Console.WriteLine(eventMessage);
            }
        }
        public ChatMessage[] GetModeratorQueue()
        {
            return moderatorQueue.ToArray();
        }

        public string[] GetStreamerEvents()
        {
            return streamerEvents.ToArray();
        }

    }
}
