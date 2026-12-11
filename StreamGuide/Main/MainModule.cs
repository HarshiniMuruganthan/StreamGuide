
using System;
using System.Linq;
using StreamGuide.Dao;
using StreamGuide.Entity;

namespace StreamGuide.Main
{
    public class MainModule
    {
        public static void ShowDashboard(StreamGuardServiceImpl service)
        {
            Console.Clear();

            Console.WriteLine("==========================================");
            Console.WriteLine("       STREAMGUARD LIVE DASHBOARD");
            Console.WriteLine("==========================================");

            var streams = service.GetAllStreams();
            var messages = service.GetAllMessages();
            var actions = service.GetAllActions();

            DateTime now = DateTime.Now;

            foreach (var stream in streams.Where(s => s.Status == "Live"))
            {
                var recentMessages = messages
                    .Where(m => m.StreamID == stream.StreamID &&
                                m.PostedAt >= now.AddSeconds(-10))
                    .ToList();

                int messageCount = recentMessages.Count;

                int hiddenCount = recentMessages
                    .Count(m => m.Status == "Hidden");

                Console.WriteLine("\nStream: " + stream.Title);
                Console.WriteLine("Messages in last 10 seconds: " + messageCount);
                Console.WriteLine("Message rate: " +
                    (messageCount / 10.0).ToString("F2") + " messages/sec");
                Console.WriteLine("Hide rate: " +
                    (hiddenCount / 10.0).ToString("F2") + " hides/sec");
            }

            int scoredLastSecond = messages.Count(
                m => m.PostedAt >= now.AddSeconds(-1));

            Console.WriteLine("\n------------------------------------------");
            Console.WriteLine("Messages scored in last second: " + scoredLastSecond);

            Console.WriteLine("\n========== LATEST ESCALATIONS ==========");

            var escalations = messages
                .Where(m => m.Status == "Escalated")
                .OrderByDescending(m => m.PostedAt)
                .Take(5)
                .ToList();

            if (escalations.Count == 0)
            {
                Console.WriteLine("No pending escalations.");
            }
            else
            {
                foreach (var message in escalations)
                {
                    Console.WriteLine(
                        "Message ID: " + message.MessageID +
                        " | Viewer: " + message.ViewerID +
                        " | Stream: " + message.StreamID +
                        " | Content: " + message.Content
                    );
                }
            }

            Console.WriteLine("\nTotal moderation actions: " + actions.Count);
            Console.WriteLine("==========================================");
        }

        public static void ResolveEscalatedMessage(
            StreamGuardServiceImpl service)
        {
            Console.WriteLine("\n========== MODERATOR MENU ==========");

            var escalatedMessages = service.GetAllMessages()
                .Where(m => m.Status == "Escalated")
                .ToList();

            if (escalatedMessages.Count == 0)
            {
                Console.WriteLine("No pending escalated messages.");
                return;
            }

            Console.WriteLine("Available Escalated Messages:");

            foreach (var item in escalatedMessages)
            {
                Console.WriteLine(
                    "Message ID: " + item.MessageID +
                    " | Viewer: " + item.ViewerID +
                    " | Content: " + item.Content);
            }

            Console.Write("\nEnter escalated Message ID: ");

            if (!int.TryParse(Console.ReadLine(), out int messageId))
            {
                Console.WriteLine("Invalid Message ID.");
                return;
            }

            var message = escalatedMessages
                .FirstOrDefault(m => m.MessageID == messageId);

            if (message == null)
            {
                Console.WriteLine("Message ID not found in pending escalations.");
                return;
            }

            Console.WriteLine("\n1. Allow Message");
            Console.WriteLine("2. Hide Message");
            Console.WriteLine("3. Ban Viewer");

            Console.Write("Choose action: ");
            string? choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    service.AllowMessage(messageId);
                    Console.WriteLine("Message allowed.");
                    break;

                case "2":
                    service.HideMessage(messageId, "Hidden by human moderator");
                    Console.WriteLine("Message hidden.");
                    break;

                case "3":
                    StreamGuardDatabaseService databaseService =
                        new StreamGuardDatabaseService();

                    Console.Write("Enter database Viewer ID: ");
                    int viewerId = Convert.ToInt32(Console.ReadLine());

                    Console.Write("Enter database Stream ID: ");
                    int streamId = Convert.ToInt32(Console.ReadLine());

                    databaseService.BanViewer(
                        viewerId,
                        streamId,
                        TimeSpan.FromMinutes(5));

                    Console.WriteLine("Viewer banned successfully in SQL Server.");
                    break;

                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }


    }
}

