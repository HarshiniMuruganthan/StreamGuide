
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Services;
using StreamGuide.Exceptions;

class Program
{
    static async Task Main(string[] args)
    {
        StreamGuardServiceImpl service =
            new StreamGuardServiceImpl();

        ConcurrentBag<double> latencies =
            new ConcurrentBag<double>();

        const int streamCount = 50;
        const int workerCount = 10;
        const int testDurationSeconds = 5;

        Console.WriteLine("========== FULL PIPELINE PERFORMANCE TEST ==========\n");

        // Create 50 live streams
        var streams = Enumerable.Range(1, streamCount)
            .Select(i => service.StartStream(i, "Stream " + i))
            .ToList();

        Console.WriteLine("Live Streams Created: " + streams.Count);

        // Create bounded channel
        Channel<ChatMessage> channel =
            Channel.CreateBounded<ChatMessage>(1000);

        using CancellationTokenSource cts =
            new CancellationTokenSource();

        // Create one producer for each stream
        var producerTasks = streams.Select(stream =>
        {
            ChatMessageProducer producer =
                new ChatMessageProducer(channel.Writer);

            return producer.ProduceAsync(
                stream.StreamID,
                1000 + stream.StreamID,
                cts.Token
            );
        }).ToList();

        // Create consumer workers
        var consumerTasks = Enumerable.Range(0, workerCount)
            .Select(async worker =>
            {
                await foreach (ChatMessage message in
                    channel.Reader.ReadAllAsync())
                {
                    try
                    {
                        service.PostMessage(
                            message.StreamID,
                            message.ViewerID,
                            message.Content
                        );

                        // Includes queue waiting and moderation time
                        double latency =
                            (DateTime.Now - message.PostedAt)
                            .TotalMilliseconds;

                        latencies.Add(latency);
                    }
                    catch (ViewerBannedException)
                    {
                    }
                    catch (StreamNotLiveException)
                    {
                    }
                }
            }).ToList();

        Console.WriteLine("Consumer Workers: " + workerCount);
        Console.WriteLine("Starting bounded-channel processing...\n");

        Stopwatch totalTimer = Stopwatch.StartNew();

        // Run test for 5 seconds
        await Task.Delay(
            TimeSpan.FromSeconds(testDurationSeconds));

        // Stop producers
        cts.Cancel();

        try
        {
            await Task.WhenAll(producerTasks);
        }
        catch (OperationCanceledException)
        {
            // Expected cancellation
        }

        // Complete channel after producers finish
        channel.Writer.TryComplete();

        // Allow consumers to process remaining messages
        await Task.WhenAll(consumerTasks);

        totalTimer.Stop();

        // Calculate results
        double averageLatency =
            latencies.Count > 0 ? latencies.Average() : 0;

        double maximumLatency =
            latencies.Count > 0 ? latencies.Max() : 0;

        double messagesPerSecond =
            latencies.Count / totalTimer.Elapsed.TotalSeconds;

        Console.WriteLine("\n========== TEST RESULTS ==========");

        Console.WriteLine("Total Streams: " + streamCount);
        Console.WriteLine("Consumer Workers: " + workerCount);
        Console.WriteLine("Total Messages: " + latencies.Count);

        Console.WriteLine(
            "Messages Per Second: " +
            messagesPerSecond.ToString("F2"));

        Console.WriteLine(
            "Average End-to-End Latency: " +
            averageLatency.ToString("F2") + " ms");

        Console.WriteLine(
            "Maximum End-to-End Latency: " +
            maximumLatency.ToString("F2") + " ms");

        Console.WriteLine(
            "Messages Below 1 Second: " +
            latencies.Count(x => x < 1000));

        Console.WriteLine(
            "Messages Above 1 Second: " +
            latencies.Count(x => x >= 1000));

        Console.WriteLine(
            "\n========== FULL PIPELINE TEST COMPLETED ==========");
        // REPEAT OFFENDER SWEEP TEST

        Console.WriteLine("\n========== REPEAT OFFENDER SWEEP TEST ==========");

        // Create a viewer
        Viewer viewer = new Viewer(
            200, "TestViewer", "test@gmail.com");

        service.AddViewer(viewer);

        // Post messages that trigger moderation actions
        service.PostMessage(
            streams[0].StreamID,
            viewer.ViewerID,
            "This contains badword");

        service.PostMessage(
            streams[0].StreamID,
            viewer.ViewerID,
            "This contains badword again");

        // Start the repeat offender sweep
        RepeatOffenderSweep sweep =
            new RepeatOffenderSweep(service);

        using CancellationTokenSource sweepCts =
            new CancellationTokenSource();

        Task sweepTask = sweep.RunAsync(
            1,
            sweepCts.Token,
            TimeSpan.FromSeconds(2)
        );

        // Wait for the scheduled sweep
        await Task.Delay(3000);

        // Stop the sweep
        sweepCts.Cancel();

        try
        {
            await sweepTask;
        }
        catch (OperationCanceledException)
        {
            // Expected cancellation
        }

        Console.WriteLine("Repeat offender sweep test completed.");
        Console.WriteLine("\n========== ESCALATION FAN-OUT TEST ==========");

        ChatMessage testMessage = new ChatMessage
        {
            MessageID = 999,
            StreamID = streams[0].StreamID,
            ViewerID = 500,
            Content = "Test escalation message",
            PostedAt = DateTime.Now,
            Status = "Escalated"
        };

        EscalationFanOut fanOut = new EscalationFanOut();

        await fanOut.NotifyAsync(testMessage);

        Console.WriteLine("\nModerator Queue:");
        fanOut.DisplayModeratorQueue();

        Console.WriteLine("\nStreamer Events:");
        fanOut.DisplayStreamerEvents();

        Console.WriteLine("\nEscalation Fan-Out Test Completed!");
    }
}
