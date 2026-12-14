
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StreamGuide.Dao;
using StreamGuide.Entity;
using StreamGuide.Exceptions;
using StreamGuide.Services;

namespace StreamGuide.Main
{
    public class MainModule
    {
        // Display dashboard once
        public static void ShowDashboard(StreamGuardServiceImpl service)
        {
            DisplayDashboardAsync(
                service,
                0,
                CancellationToken.None
            ).GetAwaiter().GetResult();
        }

        // Automatically refresh dashboard every 3 seconds
        public static async Task RunLiveDashboardAsync(
            StreamGuardServiceImpl service,
            CancellationToken cancellationToken)
        {
            int previousMessageCount =
                service.GetAllMessages().Count;

            DateTime previousTime = DateTime.Now;

            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(3),
                    cancellationToken
                );

                DateTime currentTime = DateTime.Now;

                var currentMessages = service.GetAllMessages();

                int currentMessageCount = currentMessages.Count;

                double elapsedSeconds =
                    (currentTime - previousTime).TotalSeconds;

                int scoredMessages =
                    currentMessageCount - previousMessageCount;

                double throughput = elapsedSeconds > 0
                    ? scoredMessages / elapsedSeconds
                    : 0;

                await DisplayDashboardAsync(
                    service,
                    throughput,
                    cancellationToken
                );

                previousMessageCount = currentMessageCount;
                previousTime = currentTime;
            }
        }

        // Generate dashboard information
        private static async Task DisplayDashboardAsync(
            StreamGuardServiceImpl service,
            double throughput,
            CancellationToken cancellationToken)
        {
            Console.Clear();

            var streams = service.GetAllStreams()
                .Where(s => s.Status == "Live")
                .ToList();

            var messages = service.GetAllMessages();
            var actions = service.GetAllActions();

            var aggregator = new StreamHealthAggregator();

            // Calculate each stream's health concurrently
            var healthResults = await aggregator.AggregateAsync(
                streams,
                actions,
                messages
            );

            cancellationToken.ThrowIfCancellationRequested();

            DateTime now = DateTime.Now;

            var recentMessages = messages
                .Where(m => m.PostedAt >= now.AddSeconds(-10))
                .ToList();

            int hiddenMessages = recentMessages
                .Count(m => m.Status == "Hidden");

            int pendingEscalations = messages
                .Count(m => m.Status == "Escalated");

            var escalations = messages
                .Where(m => m.Status == "Escalated")
                .OrderByDescending(m => m.PostedAt)
                .Take(5)
                .ToList();

            PrintHeader("STREAMGUARD LIVE DASHBOARD");

            Console.WriteLine();
            Console.WriteLine("SYSTEM OVERVIEW");
            PrintDivider();

            Console.WriteLine(
                $"{"Active Streams",-35}: {streams.Count}");

            Console.WriteLine(
                $"{"Messages (Last 10 Seconds)",-35}: {recentMessages.Count}");

            Console.WriteLine(
                $"{"Messages Scored Per Second",-35}: {throughput:F2}");

            Console.WriteLine(
                $"{"Overall Hide Rate (Last 10 Sec)",-35}: " +
                $"{(recentMessages.Count == 0 ? 0 :
                    (double)hiddenMessages / recentMessages.Count * 100):F2}%");

            Console.WriteLine(
                $"{"Pending Escalations",-35}: {pendingEscalations}");

            Console.WriteLine(
                $"{"Total Moderation Actions",-35}: {actions.Count}");

            Console.WriteLine();
            Console.WriteLine("LIVE STREAM HEALTH");
            PrintDivider();

            Console.WriteLine(
                $"{"Stream ID",-12} {"Title",-22} " +
                $"{"Messages",-12} {"Rate/min",-12} {"Hide Rate",-12}");

            foreach (var result in healthResults)
            {
                Console.WriteLine(
                    $"{result.StreamID,-12} " +
                    $"{result.Title,-22} " +
                    $"{result.MessageCount,-12} " +
                    $"{result.MessageRatePerMinute,-12:F2} " +
                    $"{result.HideRatePercent,-12:F2}%"
                );
            }

            Console.WriteLine();
            Console.WriteLine("FIVE MOST RECENT ESCALATIONS");
            PrintDivider();

            if (escalations.Count == 0)
            {
                Console.WriteLine("No pending escalations.");
            }
            else
            {
                foreach (var message in escalations)
                {
                    Console.WriteLine(
                        $"ID: {message.MessageID,-6} | " +
                        $"Viewer: {message.ViewerID,-6} | " +
                        $"Stream: {message.StreamID,-6} | " +
                        $"Content: {message.Content}");
                }
            }

            PrintFooter();

            Console.WriteLine();
            Console.WriteLine("Dashboard refreshes every 3 seconds.");
            Console.WriteLine("Press a key to stop the dashboard.");
        }

        // Resolve messages escalated for human moderation
        public static void ResolveEscalatedMessage(
            StreamGuardServiceImpl service)
        {
            Console.Clear();

            PrintHeader("HUMAN MODERATION");

            var escalatedMessages = service.GetAllMessages()
                .Where(m => m.Status == "Escalated")
                .OrderByDescending(m => m.PostedAt)
                .ToList();

            if (escalatedMessages.Count == 0)
            {
                Console.WriteLine("\nNo pending escalated messages.");
                PrintFooter();
                return;
            }

            Console.WriteLine("\nPENDING ESCALATIONS");
            PrintDivider();

            foreach (var message in escalatedMessages)
            {
                Console.WriteLine(
                    $"Message ID: {message.MessageID}");

                Console.WriteLine(
                    $"Viewer ID  : {message.ViewerID}");

                Console.WriteLine(
                    $"Stream ID  : {message.StreamID}");

                Console.WriteLine(
                    $"Content    : {message.Content}");

                Console.WriteLine(
                    $"Status     : {message.Status}");

                PrintDivider();
            }

            Console.Write("\nEnter Message ID to review: ");

            if (!int.TryParse(Console.ReadLine(), out int messageId))
            {
                Console.WriteLine("Invalid message ID.");
                PrintFooter();
                return;
            }

            var selectedMessage = escalatedMessages
                .FirstOrDefault(m => m.MessageID == messageId);

            if (selectedMessage == null)
            {
                Console.WriteLine(
                    "Message not found in pending escalations.");

                PrintFooter();
                return;
            }

            Console.WriteLine("\nMODERATION ACTIONS");
            PrintDivider();

            Console.WriteLine("1. Allow Message");
            Console.WriteLine("2. Hide Message");
            Console.WriteLine("3. Ban Viewer");

            Console.Write("\nSelect action: ");

            string? choice = Console.ReadLine();

            try
            {
                switch (choice)
                {
                    case "1":

                        service.AllowMessage(messageId);

                        Console.WriteLine(
                            "\nSUCCESS: Message has been allowed.");

                        break;

                    case "2":

                        service.HideMessage(
                            messageId,
                            "Hidden by human moderator");

                        Console.WriteLine(
                            "\nSUCCESS: Message has been hidden.");

                        break;

                    case "3":

                        BanViewerThroughDatabase(
                            service,
                            selectedMessage.ViewerID,
                            selectedMessage.StreamID);

                        break;

                    default:

                        Console.WriteLine(
                            "\nInvalid moderation action.");

                        break;
                }
            }
            catch (StreamNotLiveException ex)
            {
                Console.WriteLine(
                    "\nSTREAM ACTION REJECTED: " + ex.Message);
            }
            catch (ViewerBannedException ex)
            {
                Console.WriteLine(
                    "\nVIEWER ACTION REJECTED: " + ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "\nMODERATION FAILED: " + ex.Message);
            }

            PrintFooter();
        }

        // Ban the selected message's viewer in SQL Server
        private static void BanViewerThroughDatabase(
            StreamGuardServiceImpl service,
            int viewerId,
            int streamId)
        {
            TimeSpan duration = TimeSpan.FromMinutes(5);

            StreamGuardDatabaseService databaseService =
                new StreamGuardDatabaseService();

            // Persist the ban in SQL Server
            databaseService.BanViewer(
                viewerId,
                streamId,
                duration);

            // Also update the in-memory moderation service
            service.BanViewer(
                viewerId,
                streamId,
                duration);

            Console.WriteLine(
                "\nSUCCESS: Viewer " + viewerId +
                " banned from stream " + streamId +
                " for 5 minutes.");
        }

        // Common header formatting
        private static void PrintHeader(string title)
        {
            Console.WriteLine();
            Console.WriteLine(
                "============================================================");

            Console.WriteLine(
                $"                 {title}");

            Console.WriteLine(
                "============================================================");
        }

        // Common divider formatting
        private static void PrintDivider()
        {
            Console.WriteLine(
                "------------------------------------------------------------");
        }

        // Common footer formatting
        private static void PrintFooter()
        {
            Console.WriteLine();
            Console.WriteLine(
                "============================================================");
        }
    }
}
