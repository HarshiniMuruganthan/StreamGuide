
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using StreamGuide.Dao;
using StreamGuide.Entity;

namespace StreamGuide.Services
{
    public class ChatSimulation
    {
        public async Task RunAsync(
            StreamGuardServiceImpl service,
            List<StreamGuide.Entity.Stream> streams,
            int durationSeconds)
        {
            using CancellationTokenSource cts =
                new CancellationTokenSource();

            Channel<ChatMessage> channel =
                Channel.CreateBounded<ChatMessage>(100);

            // One producer for each active stream
            List<Task> producerTasks = new List<Task>();

            foreach (StreamGuide.Entity.Stream stream in
                streams.Where(s => s.Status == "Live"))
            {
                ChatMessageProducer producer =
                    new ChatMessageProducer(channel.Writer);

                producerTasks.Add(
                    producer.ProduceAsync(
                        stream.StreamID,
                        100 + stream.StreamID,
                        cts.Token
                    )
                );
            }

            // Three consumers share the same queue
            ChatMessageConsumer consumer =
                new ChatMessageConsumer(service, channel.Reader);

            List<Task> consumerTasks = new List<Task>();

            for (int i = 0; i < 3; i++)
            {
                consumerTasks.Add(
                    consumer.ConsumeAsync(cts.Token)
                );
            }

            Console.WriteLine("Chat simulation started...");

            await Task.Delay(
                TimeSpan.FromSeconds(durationSeconds)
            );

            cts.Cancel();

            try
            {
                await Task.WhenAll(producerTasks);
            }
            catch (OperationCanceledException)
            {
                // Expected cancellation
            }

            channel.Writer.TryComplete();

            try
            {
                await Task.WhenAll(consumerTasks);
            }
            catch (OperationCanceledException)
            {
                // Expected cancellation
            }

            Console.WriteLine("Chat simulation completed.");
        }
    }
}
