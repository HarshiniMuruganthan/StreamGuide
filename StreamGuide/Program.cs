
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
    private static readonly object consoleLock = new object();

    static async Task Main(string[] args)
    {
        Console.Title = "StreamGuard - Real-Time Moderation System";

        PrintBanner();

        // STEP 1: DATABASE CONNECTION
        PrintSection("DATABASE CONNECTION");

        bool databaseConnected = false;

        try
        {
            using var connection = DBConnection.GetConnection();

            connection.Open();

            databaseConnected = true;

            PrintStatus(
                "SUCCESS",
                "SQL Server connection established.");

            PrintInfo("Database", connection.Database);
        }
        catch (Exception ex)
        {
            PrintStatus(
                "WARNING",
                "Database connection could not be established.");

            PrintInfo("Reason", ex.Message);
            PrintInfo("Action", "Check appsettings.json and SQL Server.");
        }

        // STEP 2: INITIALIZE MODERATION SERVICE
        StreamGuardServiceImpl service =
            new StreamGuardServiceImpl();

        PrintSection("PIPELINE CONFIGURATION");

        const int streamCount = 50;
        const int workerCount = 10;
        const int testDurationSeconds = 5;

        PrintInfo("Simulated live streams", streamCount.ToString());
        PrintInfo("Consumer workers", workerCount.ToString());
        PrintInfo("Bounded channel capacity", "1000");
        PrintInfo("Simulation duration", testDurationSeconds + " seconds");

        // STEP 3: CREATE LIVE STREAMS
        PrintSection("STREAM INITIALIZATION");

        var streams = Enumerable.Range(1, streamCount)
            .Select(i => service.StartStream(i, "Stream " + i))
            .ToList();

        PrintStatus(
            "SUCCESS",
            streams.Count + " live streams initialized.");

        // STEP 4: CREATE BOUNDED CHANNEL
        Channel<ChatMessage> channel =
            Channel.CreateBounded<ChatMessage>(
                new BoundedChannelOptions(1000)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = false,
                    SingleWriter = false
                });

        using CancellationTokenSource cts =
            new CancellationTokenSource();

        ConcurrentBag<double> latencies =
            new ConcurrentBag<double>();

        int processedMessages = 0;
        int rejectedMessages = 0;

        // STEP 5: START PRODUCERS
        PrintSection("SIMULATED CHAT PRODUCERS");

        var producerTasks = streams.Select(stream =>
        {
            ChatMessageProducer producer =
                new ChatMessageProducer(channel.Writer);

            return producer.ProduceAsync(
                stream.StreamID,
                10000 + (stream.StreamID * 100),
                cts.Token
            );
        }).ToList();

        PrintStatus(
            "RUNNING",
            producerTasks.Count + " chat producers started.");

        // STEP 6: START CONSUMER WORKERS
        PrintSection("MODERATION WORKER POOL");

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

                        Interlocked.Increment(
                            ref processedMessages);
                    }
                    catch (ViewerBannedException)
                    {
                        Interlocked.Increment(
                            ref rejectedMessages);
                    }
                    catch (StreamNotLiveException)
                    {
                        Interlocked.Increment(
                            ref rejectedMessages);
                    }
                    catch (Exception)
                    {
                        Interlocked.Increment(
                            ref rejectedMessages);
                    }
                }
            }).ToList();

        PrintStatus(
            "RUNNING",
            workerCount + " moderation consumers started.");

        // STEP 7: PERFORMANCE SIMULATION
        PrintSection("PERFORMANCE TEST");

        Console.WriteLine(
            "Processing simulated chat messages...");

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
            // Expected producer cancellation
        }

        // Complete channel and process remaining messages
        channel.Writer.TryComplete();

        await Task.WhenAll(consumerTasks);

        totalTimer.Stop();

        // STEP 8: PERFORMANCE RESULTS
        double averageLatency =
            latencies.Count > 0
                ? latencies.Average()
                : 0;

        double maximumLatency =
            latencies.Count > 0
                ? latencies.Max()
                : 0;

        double messagesPerSecond =
            totalTimer.Elapsed.TotalSeconds > 0
                ? latencies.Count / totalTimer.Elapsed.TotalSeconds
                : 0;

        int belowOneSecond =
            latencies.Count(x => x < 1000);

        int aboveOneSecond =
            latencies.Count(x => x >= 1000);

        bool latencyPassed =
            latencies.Count > 0 && aboveOneSecond == 0;

        PrintSection("PERFORMANCE TEST RESULTS");

        PrintInfo("Total live streams", streamCount.ToString());
        PrintInfo("Consumer workers", workerCount.ToString());
        PrintInfo("Successfully moderated", processedMessages.ToString());
        PrintInfo("Rejected messages", rejectedMessages.ToString());
        PrintInfo("Total moderation decisions", latencies.Count.ToString());

        PrintDivider();

        PrintInfo(
            "Throughput",
            messagesPerSecond.ToString("F2") + " messages/second");

        PrintInfo(
            "Average latency",
            averageLatency.ToString("F2") + " ms");

        PrintInfo(
            "Maximum latency",
            maximumLatency.ToString("F2") + " ms");

        PrintInfo(
            "Decisions below 1 second",
            belowOneSecond.ToString());

        PrintInfo(
            "Decisions at or above 1 second",
            aboveOneSecond.ToString());

        PrintDivider();

        if (latencyPassed)
        {
            PrintStatus(
                "PASSED",
                "All measured moderation decisions were below 1 second.");
        }
        else
        {
            PrintStatus(
                "FAILED",
                "The latency acceptance criterion was not satisfied.");
        }

        // STEP 9: REPEAT OFFENDER SWEEP TEST
        PrintSection("REPEAT-OFFENDER SWEEP TEST");

        try
        {
            Viewer viewer = new Viewer(
                200,
                "TestViewer",
                "test@gmail.com");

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
                TimeSpan.FromSeconds(2));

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

            PrintStatus(
                "SUCCESS",
                "Repeat-offender sweep test completed.");
        }
        catch (Exception ex)
        {
            PrintStatus("ERROR", ex.Message);
        }

        // STEP 10: ESCALATION FAN-OUT TEST
        // STEP 10: ESCALATION FAN-OUT
        PrintSection("ESCALATION FAN-OUT");

        try
        {
            // Get the fan-out instance used by the moderation service
            EscalationFanOut fanOut =
                service.GetEscalationFanOut();

            Console.WriteLine();
            Console.WriteLine("MODERATOR REVIEW QUEUE");
            PrintDivider();

            fanOut.DisplayModeratorQueue();

            Console.WriteLine();
            Console.WriteLine("STREAMER NOTIFICATIONS");
            PrintDivider();

            fanOut.DisplayStreamerEvents();

            PrintStatus(
                "SUCCESS",
                "Escalation fan-out results displayed.");
        }
        catch (Exception ex)
        {
            PrintStatus("ERROR", ex.Message);
        }

        // STEP 11: DATABASE TEST
        PrintSection("DATABASE SERVICE TEST");

        if (databaseConnected)
        {
            try
            {
                StreamGuide.Tests.DatabaseServiceTest.Run();

                PrintStatus(
                    "SUCCESS",
                    "Database service test executed.");
            }
            catch (Exception ex)
            {
                PrintStatus(
                    "ERROR",
                    "Database test failed: " + ex.Message);
            }
        }
        else
        {
            PrintStatus(
                "SKIPPED",
                "Database service test skipped because connection failed.");
        }

        // STEP 12: MAIN APPLICATION MENU
        await RunMainMenuAsync(service);
    }

    // MAIN MENU
    private static async Task RunMainMenuAsync(
        StreamGuardServiceImpl service)
    {
        while (true)
        {
            PrintBanner();

            PrintSection("MAIN MENU");

            Console.WriteLine("  [1]  Live Moderation Dashboard");
            Console.WriteLine("  [2]  Resolve Escalated Messages");
            Console.WriteLine("  [3]  Verify Viewer Ban");
            Console.WriteLine("  [4]  Lift Viewer Ban");
            Console.WriteLine("  [5]  Exit Application");

            PrintDivider();

            Console.Write("  Select an option: ");

            string? choice = Console.ReadLine();

            try
            {
                switch (choice)
                {
                    case "1":

                        using (CancellationTokenSource dashboardCts =
                            new CancellationTokenSource())
                        {
                            Task dashboardTask =
                                MainModule.RunLiveDashboardAsync(
                                    service,
                                    dashboardCts.Token);

                            Console.WriteLine(
                                "Press any key to stop the dashboard.");

                            Console.ReadKey(true);

                            dashboardCts.Cancel();

                            try
                            {
                                await dashboardTask;
                            }
                            catch (OperationCanceledException)
                            {
                                PrintStatus(
                                    "STOPPED",
                                    "Live dashboard closed.");
                            }
                        }

                        break;

                    case "2":

                        MainModule.ResolveEscalatedMessage(service);

                        Pause();

                        break;

                    case "3":

                        VerifyViewerBan();

                        Pause();

                        break;

                    case "4":

                        LiftViewerBan();

                        Pause();

                        break;

                    case "5":

                        PrintStatus(
                            "CLOSED",
                            "StreamGuard application terminated.");

                        return;

                    default:

                        PrintStatus(
                            "INVALID",
                            "Please select a valid menu option.");

                        Pause();

                        break;
                }
            }
            catch (StreamNotLiveException ex)
            {
                PrintStatus(
                    "STREAM ERROR",
                    ex.Message);

                Pause();
            }
            catch (ViewerBannedException ex)
            {
                PrintStatus(
                    "VIEWER ERROR",
                    ex.Message);

                Pause();
            }
            catch (Exception ex)
            {
                PrintStatus(
                    "APPLICATION ERROR",
                    ex.Message);

                Pause();
            }
        }
    }

    // VERIFY VIEWER BAN
    private static void VerifyViewerBan()
    {
        PrintSection("VIEWER BAN VERIFICATION");

        Console.Write("Enter Viewer ID: ");

        if (!int.TryParse(Console.ReadLine(), out int viewerId) ||
            viewerId <= 0)
        {
            PrintStatus("INVALID", "Invalid Viewer ID.");
            return;
        }

        Console.Write("Enter Stream ID: ");

        if (!int.TryParse(Console.ReadLine(), out int streamId) ||
            streamId <= 0)
        {
            PrintStatus("INVALID", "Invalid Stream ID.");
            return;
        }

        StreamGuardDatabaseService databaseService =
            new StreamGuardDatabaseService();

        bool isBanned =
            databaseService.IsViewerBanned(viewerId, streamId);

        if (isBanned)
        {
            PrintStatus(
                "BANNED",
                "Viewer is currently banned from this stream.");
        }
        else
        {
            PrintStatus(
                "CLEAR",
                "Viewer is not currently banned.");
        }
    }

    // LIFT VIEWER BAN
    private static void LiftViewerBan()
    {
        PrintSection("LIFT VIEWER BAN");

        Console.Write("Enter Viewer ID: ");

        if (!int.TryParse(Console.ReadLine(), out int viewerId) ||
            viewerId <= 0)
        {
            PrintStatus("INVALID", "Invalid Viewer ID.");
            return;
        }

        Console.Write("Enter Stream ID: ");

        if (!int.TryParse(Console.ReadLine(), out int streamId) ||
            streamId <= 0)
        {
            PrintStatus("INVALID", "Invalid Stream ID.");
            return;
        }

        StreamGuardDatabaseService databaseService =
            new StreamGuardDatabaseService();

        databaseService.LiftBan(viewerId, streamId);

        PrintStatus(
            "SUCCESS",
            "Viewer ban lifted successfully in SQL Server.");
    }

    // PROFESSIONAL APPLICATION BANNER
    private static void PrintBanner()
    {
        Console.Clear();

        Console.ForegroundColor = ConsoleColor.Cyan;

        Console.WriteLine();
        Console.WriteLine(
            "==============================================================");

        Console.WriteLine(
            "                 STREAMGUARD");

        Console.WriteLine(
            "          REAL-TIME CHAT MODERATION SYSTEM");

        Console.WriteLine(
            "==============================================================");

        Console.ResetColor();

        Console.WriteLine(
            "  Intelligent Moderation | Live Monitoring | Stream Analytics");

        Console.WriteLine();
    }

    // SECTION HEADER
    private static void PrintSection(string title)
    {
        Console.WriteLine();

        Console.ForegroundColor = ConsoleColor.Cyan;

        Console.WriteLine(
            "--------------------------------------------------------------");

        Console.WriteLine("  " + title.ToUpper());

        Console.WriteLine(
            "--------------------------------------------------------------");

        Console.ResetColor();
    }

    // STATUS MESSAGE
    private static void PrintStatus(
        string status,
        string message)
    {
        Console.Write("  [");

        Console.ForegroundColor =
            status == "SUCCESS" || status == "PASSED" ||
            status == "RUNNING" || status == "CLEAR"
                ? ConsoleColor.Green
                : status == "WARNING" || status == "SKIPPED"
                    ? ConsoleColor.Yellow
                    : ConsoleColor.Red;

        Console.Write(status);

        Console.ResetColor();

        Console.WriteLine("] " + message);
    }

    // ALIGNED INFORMATION
    private static void PrintInfo(
        string label,
        string value)
    {
        Console.WriteLine(
            $"  {label,-38}: {value}");
    }

    // DIVIDER
    private static void PrintDivider()
    {
        Console.WriteLine(
            "  ----------------------------------------------------------");
    }

    // PAUSE BEFORE RETURNING TO MENU
    private static void Pause()
    {
        Console.WriteLine();
        Console.Write("Press Enter to return to the main menu...");
        Console.ReadLine();
    }
}
