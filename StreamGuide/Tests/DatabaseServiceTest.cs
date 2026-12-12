
using StreamGuide.Dao;

namespace StreamGuide.Tests
{
    public class DatabaseServiceTest
    {
        public static void Run()
        {
            Console.WriteLine("\n========== SPRINT 4 DATABASE TEST ==========");

            try
            {
                StreamGuardDatabaseService service =
                    new StreamGuardDatabaseService();

                // Test 1: Start Stream
                var stream = service.StartStream(
                    1,
                    "Database Test"
                );

                Console.WriteLine("TC01 - Start Stream: PASSED");
                Console.WriteLine("Stream ID: " + stream.StreamID);

                // Test 2: Post Message
                var message = service.PostMessage(
                    stream.StreamID,
                    1,
                    "Hello from Sprint 4"
                );

                Console.WriteLine("TC02 - Post Message: PASSED");
                Console.WriteLine("Message ID: " + message.MessageID);

                // Test 3: Score Message
                int score = service.ScoreMessage(message.MessageID);

                Console.WriteLine("TC03 - Score Message: PASSED");
                Console.WriteLine("Score: " + score);

                // Test 4: Hide Message
                service.HideMessage(
                    message.MessageID,
                    "Database test"
                );

                Console.WriteLine("TC04 - Hide Message: PASSED");

                // Test 5: End Stream
                service.EndStream(stream.StreamID);

                Console.WriteLine("TC05 - End Stream: PASSED");
                // Test 6: Start another stream for ban testing
                var banStream = service.StartStream(
                    1,
                    "Viewer Ban Test"
                );

                // Test 7: Ban Viewer
                service.BanViewer(
                    1,
                    banStream.StreamID,
                    TimeSpan.FromMinutes(5)
                );

                Console.WriteLine("TC06 - Ban Viewer: PASSED");

                // Test 8: Verify banned viewer cannot post
                try
                {
                    service.PostMessage(
                        banStream.StreamID,
                        1,
                        "This message should be blocked"
                    );

                    Console.WriteLine("TC07 - Ban Validation: FAILED");
                }
                catch (Exception)
                {
                    Console.WriteLine("TC07 - Ban Validation: PASSED");
                }

                // Test 9: Lift Ban
                service.LiftBan(1, banStream.StreamID);

                Console.WriteLine("TC08 - Lift Ban: PASSED");

                // Test 10: Verify viewer can post again
                var newMessage = service.PostMessage(
                    banStream.StreamID,
                    1,
                    "Viewer can post again"
                );

                Console.WriteLine("TC09 - Post After Lift Ban: PASSED");

                // Test 11: Escalate Message
                service.EscalateToHumanMod(newMessage.MessageID);

                Console.WriteLine("TC10 - Escalate Message: PASSED");
                // Test 12: Verify moderator-created database ban
                // Test 12: Verify moderator-created database ban

                var moderatorStream = service.StartStream(
                    1,
                    "Moderator Ban Test"
                );

                service.BanViewer(
                    3,
                    moderatorStream.StreamID,
                    TimeSpan.FromMinutes(5)
                );

                try
                {
                    service.PostMessage(
                        moderatorStream.StreamID,
                        3,
                        "Testing moderator database ban"
                    );

                    Console.WriteLine("TC11 - Moderator Ban Validation: FAILED");
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("currently banned"))
                    {
                        Console.WriteLine("TC11 - Moderator Ban Validation: PASSED");
                    }
                    else
                    {
                        Console.WriteLine("TC11 - Moderator Ban Validation: FAILED");
                        Console.WriteLine(ex.Message);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("DATABASE TEST FAILED: " + ex.Message);
            }
        }
    }
}
