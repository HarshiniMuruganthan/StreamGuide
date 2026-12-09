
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
            Random random = new Random();

            while (!cancellationToken.IsCancellationRequested)
            {
                string content = random.Next(1, 10) == 1
                    ? "This message contains badword"
                    : "Hello from stream " + streamId;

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

                await writer.WriteAsync(message, cancellationToken);

                await Task.Delay(
                    random.Next(100, 201),
                    cancellationToken
                );
            }
        }
    }
}
