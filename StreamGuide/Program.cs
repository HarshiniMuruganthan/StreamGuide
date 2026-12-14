
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Exceptions;
using StreamGuide.Services;
using StreamGuide.Util;
using StreamGuide.Main;

class Program
{
    static async Task Main(string[] args)
    {
        Console.Title = "StreamGuard - Real-Time Moderation System";

        PrintBanner();

        // STEP 1: DATABASE CONNECTION
        PrintSection("DATABASE CONNECTION");

        try
        {
            using var connection = DBConnection.GetConnection();

            connection.Open();

            PrintStatus("SUCCESS", "SQL Server connection established.");
            PrintInfo("Database", connection.Database);
        }
        catch (Exception ex)
        {
            PrintStatus("WARNING", "SQL Server connection unavailable.");
            PrintInfo("Reason", ex.Message);
            PrintInfo("Action", "Check appsettings.json and SQL Server.");
            return;
        }

        // STEP 2: INITIALIZE DATABASE DAO
        IStreamGuardDao dao = new StreamGuardDatabaseService();

        // STEP 3: INJECT DAO INTO BUSINESS SERVICE
        StreamGuardServiceImpl service =
            new StreamGuardServiceImpl(dao);

        PrintSection("APPLICATION INITIALIZATION");

        PrintStatus("SUCCESS", "Database DAO initialized.");
        PrintStatus("SUCCESS", "Moderation service initialized.");
        PrintStatus("READY", "Waiting for user operations.");

        await RunMainMenuAsync(service);
    }

    // =========================================================
    // MAIN MENU
    // =========================================================

    private static async Task RunMainMenuAsync(
        StreamGuardServiceImpl service)
    {
        while (true)
        {
            PrintBanner();

            PrintSection("MAIN MENU");

            Console.WriteLine("  [1]  Start New Stream");
            Console.WriteLine("  [2]  Post Chat Message");
            Console.WriteLine("  [3]  Live Moderation Dashboard");
            Console.WriteLine("  [4]  Resolve Escalated Messages");
            Console.WriteLine("  [5]  Verify Viewer Ban");
            Console.WriteLine("  [6]  Lift Viewer Ban");
            Console.WriteLine("  [7]  End Stream");
            Console.WriteLine("  [8]  View All Streams");
            Console.WriteLine("  [9]  View All Chat Messages");
            Console.WriteLine("  [10] Exit Application");

            PrintDivider();

            Console.Write("  Select an option: ");

            string? choice = Console.ReadLine();

            try
            {
                switch (choice)
                {
                    case "1":
                        StartNewStream(service);
                        Pause();
                        break;

                    case "2":
                        PostChatMessage(service);
                        Pause();
                        break;

                    case "3":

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
                                    "Dashboard closed.");
                            }
                        }

                        break;

                    case "4":
                        MainModule.ResolveEscalatedMessage(service);
                        Pause();
                        break;

                    case "5":
                        VerifyViewerBan();
                        Pause();
                        break;

                    case "6":
                        LiftViewerBan(service);
                        Pause();
                        break;

                    case "7":
                        EndStream(service);
                        Pause();
                        break;

                    case "8":
                        ViewAllStreams(service);
                        Pause();
                        break;

                    case "9":
                        ViewAllMessages(service);
                        Pause();
                        break;

                    case "10":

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
                PrintStatus("STREAM ERROR", ex.Message);
                Pause();
            }
            catch (ViewerBannedException ex)
            {
                PrintStatus("VIEWER ERROR", ex.Message);
                Pause();
            }
            catch (Exception ex)
            {
                PrintStatus("APPLICATION ERROR", ex.Message);
                Pause();
            }
        }
    }

    // =========================================================
    // START NEW STREAM
    // =========================================================

    private static void StartNewStream(
        StreamGuardServiceImpl service)
    {
        PrintSection("START NEW STREAM");

        Console.Write("Enter Streamer ID: ");

        if (!int.TryParse(Console.ReadLine(), out int streamerId) ||
            streamerId <= 0)
        {
            PrintStatus("INVALID", "Invalid Streamer ID.");
            return;
        }

        Console.Write("Enter Stream Title: ");

        string? title = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(title))
        {
            PrintStatus("INVALID", "Stream title cannot be empty.");
            return;
        }

        var stream = service.StartStream(
            streamerId,
            title.Trim());

        Console.WriteLine();

        PrintInfo("Stream ID", stream.StreamID.ToString());
        PrintInfo("Streamer ID", stream.StreamerID.ToString());
        PrintInfo("Title", stream.Title);
        PrintInfo("Started At", stream.StartedAt.ToString());
        PrintInfo("Status", stream.Status);

        PrintStatus(
            "SUCCESS",
            "Live stream created successfully.");
    }

    // =========================================================
    // POST CHAT MESSAGE
    // =========================================================

    private static void PostChatMessage(
        StreamGuardServiceImpl service)
    {
        PrintSection("POST CHAT MESSAGE");

        var liveStreams = service.GetAllStreams()
            .Where(s => s.Status == "Live")
            .ToList();

        if (liveStreams.Count == 0)
        {
            PrintStatus(
                "WARNING",
                "No live streams available. Start a stream first.");

            return;
        }

        Console.WriteLine("\nAVAILABLE LIVE STREAMS");

        PrintDivider();

        foreach (var stream in liveStreams)
        {
            Console.WriteLine(
                $"Stream ID: {stream.StreamID,-6} | " +
                $"Title: {stream.Title}");
        }

        PrintDivider();

        Console.Write("\nEnter Stream ID: ");

        if (!int.TryParse(Console.ReadLine(), out int streamId) ||
            streamId <= 0)
        {
            PrintStatus("INVALID", "Invalid Stream ID.");
            return;
        }

        Console.Write("Enter Viewer ID: ");

        if (!int.TryParse(Console.ReadLine(), out int viewerId) ||
            viewerId <= 0)
        {
            PrintStatus("INVALID", "Invalid Viewer ID.");
            return;
        }

        Console.Write("Enter your message: ");

        string? content = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(content))
        {
            PrintStatus("INVALID", "Message cannot be empty.");
            return;
        }

        // Send message to moderation service
        ChatMessage message = service.PostMessage(
            streamId,
            viewerId,
            content.Trim());

        // Calculate moderation score
        int score = service.ScoreMessage(message.MessageID);

        Console.WriteLine();

        PrintSection("MODERATION RESULT");

        PrintInfo("Message ID", message.MessageID.ToString());
        PrintInfo("Stream ID", message.StreamID.ToString());
        PrintInfo("Viewer ID", message.ViewerID.ToString());
        PrintInfo("Content", message.Content);
        PrintInfo("Moderation Score", score.ToString());
        PrintInfo("Final Status", message.Status);

        PrintDivider();

        switch (message.Status)
        {
            case "Visible":

                PrintStatus(
                    "SUCCESS",
                    "Message approved and visible in chat.");

                break;

            case "Hidden":

                PrintStatus(
                    "HIDDEN",
                    "Message automatically hidden by moderation rules.");

                break;

            case "Escalated":

                PrintStatus(
                    "ESCALATED",
                    "Message sent to the human moderator queue.");

                PrintStatus(
                    "NOTIFICATION",
                    "Streamer notification generated.");

                break;
        }
    }

    // =========================================================
    // END STREAM
    // =========================================================

    private static void EndStream(
        StreamGuardServiceImpl service)
    {
        PrintSection("END STREAM");

        var liveStreams = service.GetAllStreams()
            .Where(s => s.Status == "Live")
            .ToList();

        if (liveStreams.Count == 0)
        {
            PrintStatus("WARNING", "No active streams available.");
            return;
        }

        ViewAllStreams(service);

        Console.Write("\nEnter Stream ID to end: ");

        if (!int.TryParse(Console.ReadLine(), out int streamId) ||
            streamId <= 0)
        {
            PrintStatus("INVALID", "Invalid Stream ID.");
            return;
        }

        service.EndStream(streamId);

        PrintStatus(
            "SUCCESS",
            "Stream " + streamId + " ended successfully.");
    }

    // =========================================================
    // VIEW ALL STREAMS
    // =========================================================

    private static void ViewAllStreams(
        StreamGuardServiceImpl service)
    {
        PrintSection("ALL STREAMS");

        var streams = service.GetAllStreams();

        if (streams.Count == 0)
        {
            Console.WriteLine("No streams have been created.");
            return;
        }

        Console.WriteLine(
            $"{"Stream ID",-12} " +
            $"{"Streamer ID",-14} " +
            $"{"Title",-25} " +
            $"{"Status",-10}");

        PrintDivider();

        foreach (var stream in streams)
        {
            Console.WriteLine(
                $"{stream.StreamID,-12} " +
                $"{stream.StreamerID,-14} " +
                $"{stream.Title,-25} " +
                $"{stream.Status,-10}");
        }
    }

    // =========================================================
    // VIEW ALL CHAT MESSAGES
    // =========================================================

    private static void ViewAllMessages(
        StreamGuardServiceImpl service)
    {
        PrintSection("ALL CHAT MESSAGES");

        var messages = service.GetAllMessages();

        if (messages.Count == 0)
        {
            Console.WriteLine("No chat messages available.");
            return;
        }

        foreach (var message in messages)
        {
            Console.WriteLine(
                $"Message ID : {message.MessageID}");

            Console.WriteLine(
                $"Stream ID  : {message.StreamID}");

            Console.WriteLine(
                $"Viewer ID  : {message.ViewerID}");

            Console.WriteLine(
                $"Content    : {message.Content}");

            Console.WriteLine(
                $"Status     : {message.Status}");

            Console.WriteLine(
                $"Posted At  : {message.PostedAt}");

            PrintDivider();
        }

        PrintInfo("Total Messages", messages.Count.ToString());
    }

    // =========================================================
    // VERIFY VIEWER BAN
    // =========================================================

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

    // =========================================================
    // LIFT VIEWER BAN
    // =========================================================

    private static void LiftViewerBan(
        StreamGuardServiceImpl service)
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

        // Update both database and service through DAO injection
        service.LiftBan(viewerId, streamId);

        PrintStatus(
            "SUCCESS",
            "Viewer ban lifted successfully.");
    }

    // =========================================================
    // APPLICATION BANNER
    // =========================================================

    private static void PrintBanner()
    {
        Console.Clear();

        Console.ForegroundColor = ConsoleColor.Cyan;

        Console.WriteLine();

        Console.WriteLine(
            "==============================================================");

        Console.WriteLine(
            "                         STREAMGUARD");

        Console.WriteLine(
            "              REAL-TIME CHAT MODERATION SYSTEM");

        Console.WriteLine(
            "==============================================================");

        Console.ResetColor();

        Console.WriteLine(
            "  Intelligent Moderation | Live Monitoring | Stream Analytics");

        Console.WriteLine();
    }

    // =========================================================
    // SECTION HEADER
    // =========================================================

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

    // =========================================================
    // STATUS MESSAGE
    // =========================================================

    private static void PrintStatus(
        string status,
        string message)
    {
        Console.Write("  [");

        Console.ForegroundColor =
            status == "SUCCESS" ||
            status == "PASSED" ||
            status == "RUNNING" ||
            status == "CLEAR" ||
            status == "READY"
                ? ConsoleColor.Green
                : status == "WARNING" ||
                  status == "SKIPPED" ||
                  status == "ESCALATED"
                    ? ConsoleColor.Yellow
                    : ConsoleColor.Red;

        Console.Write(status);

        Console.ResetColor();

        Console.WriteLine("] " + message);
    }

    // =========================================================
    // INFORMATION DISPLAY
    // =========================================================

    private static void PrintInfo(
        string label,
        string value)
    {
        Console.WriteLine(
            $"  {label,-38}: {value}");
    }

    // =========================================================
    // DIVIDER
    // =========================================================

    private static void PrintDivider()
    {
        Console.WriteLine(
            "  ----------------------------------------------------------");
    }

    // =========================================================
    // PAUSE
    // =========================================================

    private static void Pause()
    {
        Console.WriteLine();
        Console.Write("Press Enter to return to the main menu...");
        Console.ReadLine();
    }
}
