
using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using StreamGuide.Entity;

namespace StreamGuide.Services
{
    public class ChatMessageProducer
    {
        private readonly ChannelWriter<ChatMessage> writer;
        private static int messageCounter = 0;

        public ChatMessageProducer(ChannelWriter<ChatMessage> writer)
        {
            this.writer = writer;
        }

        public async Task ProduceAsync(
            int streamId,
            int viewerId,
            CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                // Select a random viewer from a pool of 20
                int randomViewerId =
                    viewerId + Random.Shared.Next(0, 20);

                // Generate normal or inappropriate messages
                string content;

                if (Random.Shared.Next(1, 10) == 1)
                {
                    content = "This message contains badword";
                }
                else
                {
                    content = "Hello from stream " + streamId;
                }

                // Generate a message
                await CreateMessage(
                    streamId,
                    randomViewerId,
                    content,
                    cancellationToken
                );

                // Occasionally generate a spam burst
                if (Random.Shared.Next(1, 11) == 1)
                {
                    int burstCount = Random.Shared.Next(3, 6);

                    for (int i = 0; i < burstCount; i++)
                    {
                        await CreateMessage(
                            streamId,
                            randomViewerId,
                            "SPAM! Repeated promotional message",
                            cancellationToken
                        );
                    }
                }

                // Random delay between normal messages
                await Task.Delay(
                    Random.Shared.Next(100, 201),
                    cancellationToken
                );
            }
        }

        private async Task CreateMessage(
            int streamId,
            int viewerId,
            string content,
            CancellationToken cancellationToken)
        {
            int messageId =
                Interlocked.Increment(ref messageCounter);

            ChatMessage message = new ChatMessage(
                messageId,
                streamId,
                viewerId,
                content,
                DateTime.Now,
                "Visible"
            );

            await writer.WriteAsync(
                message,
                cancellationToken
            );
        }
    }
}
