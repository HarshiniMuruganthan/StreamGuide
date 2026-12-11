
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
using StreamGuide.Util;
using StreamGuide.Main;

class Program
{
    static async Task Main(string[] args)
    {
        try
        {
            using var connection = DBConnection.GetConnection();
            connection.Open();

            Console.WriteLine("SQL Server Connected Successfully!");
            Console.WriteLine("Database: " + connection.Database);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Database Connection Failed!");
            Console.WriteLine(ex.Message);
        }

        StreamGuardServiceImpl service =
            new StreamGuardServiceImpl();

        ConcurrentBag<double> latencies =
            new ConcurrentBag<double>();

        const int streamCount = 50;
        const int workerCount = 10;
        const int testDurationSeconds = 5;

        Console.WriteLine(
            "========== FULL PIPELINE PERFORMANCE TEST ==========\n");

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

        // Create producers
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

        channel.Writer.TryComplete();

        // Process remaining messages
        await Task.WhenAll(consumerTasks);

        totalTimer.Stop();

        // Calculate performance results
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
        Console.WriteLine(
            "\n========== REPEAT OFFENDER SWEEP TEST ==========");

        Viewer viewer = new Viewer(
            200, "TestViewer", "test@gmail.com");

        service.AddViewer(viewer);

        service.PostMessage(
            streams[0].StreamID,
            viewer.ViewerID,
            "This contains badword");

        service.PostMessage(
            streams[0].StreamID,
            viewer.ViewerID,
            "This contains badword again");

        RepeatOffenderSweep sweep =
            new RepeatOffenderSweep(service);

        using CancellationTokenSource sweepCts =
            new CancellationTokenSource();

        Task sweepTask = sweep.RunAsync(
            1,
            sweepCts.Token,
            TimeSpan.FromSeconds(2)
        );

        await Task.Delay(3000);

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

        // ESCALATION FAN-OUT TEST
        Console.WriteLine(
            "\n========== ESCALATION FAN-OUT TEST ==========");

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

        // DATABASE TEST
        StreamGuide.Tests.DatabaseServiceTest.Run();

        // SPRINT 4 MAIN MENU
        while (true)
        {
            Console.WriteLine(
                "\n========== STREAMGUARD MAIN MENU ==========");

            Console.WriteLine("1. View Live Dashboard");
            Console.WriteLine("2. Resolve Escalated Message");
            Console.WriteLine("3. Verify Viewer Ban");
            Console.WriteLine("4. Exit");
            Console.WriteLine(" 5.Lift Viewer Ban");
            Console.Write("Enter choice: ");

            string? choice = Console.ReadLine();


            switch (choice)
            {
                case "1":
                    MainModule.ShowDashboard(service);
                    break;

                case "2":
                    MainModule.ResolveEscalatedMessage(service);
                    break;

                case "3":
                    {
                        StreamGuardDatabaseService verifyService =
                            new StreamGuardDatabaseService();

                        Console.Write("Enter database Stream ID: ");
                        int verifyStreamId =
                            Convert.ToInt32(Console.ReadLine());

                        Console.Write("Enter database Viewer ID: ");
                        int verifyViewerId =
                            Convert.ToInt32(Console.ReadLine());

                        bool isBanned = verifyService.IsViewerBanned(
                            verifyViewerId, verifyStreamId);

                        if (isBanned)
                        {
                            Console.WriteLine(
                                "TEST PASSED: Viewer is currently banned.");
                        }
                        else
                        {
                            Console.WriteLine(
                                "Viewer is not currently banned.");
                        }

                        break;
                    }

                case "4":
                    Console.WriteLine("StreamGuard application closed.");
                    return;

                case "5":
                    {
                        StreamGuardDatabaseService liftBanService =
                            new StreamGuardDatabaseService();

                        Console.Write("Enter database Viewer ID: ");
                        int liftViewerId =
                            Convert.ToInt32(Console.ReadLine());

                        Console.Write("Enter database Stream ID: ");
                        int liftStreamId =
                            Convert.ToInt32(Console.ReadLine());

                        liftBanService.LiftBan(
                            liftViewerId, liftStreamId);

                        Console.WriteLine(
                            "Viewer ban lifted successfully.");

                        break;
                    }

                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }

        }
    }
}
