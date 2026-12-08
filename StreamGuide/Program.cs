
using System;
using System.Collections.Generic;
using StreamGuide.Entity;
using StreamGuide.Rules;

class Program
{
    static void Main(string[] args)
    {
        Streamer streamer = new Streamer(1, "TechWorld", "tech@gmail.com");
        Viewer viewer = new Viewer(1, "Harshini", "harshini@gmail.com");
        StreamGuide.Entity.Stream stream = new StreamGuide.Entity.Stream(
      1, 1, "CSharp Live",
      DateTime.Now, null, "Live"
  );
        ChatMessage message = new ChatMessage(
            1, 1, 1, "This is a badword message",
            DateTime.Now, "Active"
        );
       ModerationAction action = new ModerationAction(
            1, 1, "Hide", "Inappropriate content", DateTime.Now
        );
        BannedTerm term = new BannedTerm(1, "badword", "High");
        Console.WriteLine("Streamer: " + streamer.ChannelName);
        Console.WriteLine("Viewer: " + viewer.Username);
        Console.WriteLine("Stream: " + stream.Title);
        Console.WriteLine("Message: " + message.Content);
        Console.WriteLine("Action: " + action.ActionType);
        Console.WriteLine("Banned Term: " + term.Term);


        List<ModerationRule> rules = new List<ModerationRule>();

        rules.Add(new KeywordRule("badword", 50));
        rules.Add(new RateLimitRule(5, 20));

        // Create recent messages for testing rate limit
        List<ChatMessage> recentMessages = new List<ChatMessage>();

        recentMessages.Add(message);

        for (int i = 1; i <= 5; i++)
        {
            recentMessages.Add(new ChatMessage(
                i + 1,
                1,
                1,
                "Test message",
                message.PostedAt.AddSeconds(-i * 5),
                "Active"
            ));
        }

        Console.WriteLine("\nModeration Results:");

        foreach (ModerationRule rule in rules)
        {
            int score = rule.ScoreMessage(message, recentMessages);
            Console.WriteLine("Score: " + score);
        }




        Console.WriteLine("\nValidation Testing:");

        try
        {
            Streamer invalidStreamer = new Streamer(0, "TechWorld", "tech@gmail.com");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Streamer Validation: " + ex.Message);
        }

        try
        {
            Viewer invalidViewer = new Viewer(2, "", "viewer@gmail.com");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Viewer Validation: " + ex.Message);
        }

        try
        {
            BannedTerm invalidTerm = new BannedTerm(3, "", "High");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("BannedTerm Validation: " + ex.Message);
        }

        try
        {
            ChatMessage invalidMessage = new ChatMessage(
                4, 1, 1, "", DateTime.Now, "Active"
            );
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("ChatMessage Validation: " + ex.Message);
        }

    }
}
