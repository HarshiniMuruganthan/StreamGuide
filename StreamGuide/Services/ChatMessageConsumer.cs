
using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Exceptions;

namespace StreamGuide.Services
{
    public class ChatMessageConsumer
    {
        private readonly StreamGuardServiceImpl service;
        private readonly ChannelReader<ChatMessage> reader;

        public ChatMessageConsumer(
            StreamGuardServiceImpl service,
            ChannelReader<ChatMessage> reader)
        {
            this.service = service;
            this.reader = reader;
        }

        public async Task ConsumeAsync(CancellationToken cancellationToken)
        {
            await foreach (ChatMessage message in
                reader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    service.PostMessage(
                        message.StreamID,
                        message.ViewerID,
                        message.Content
                    );
                }
                catch (ViewerBannedException ex)
                {
                    Console.WriteLine(ex.Message);
                }
                catch (StreamNotLiveException ex)
                {
                    Console.WriteLine(ex.Message);
                }
            }
        }
    }
}
