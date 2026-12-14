
using System;
using System.Collections.Generic;
using System.Linq;
using StreamGuide.Entity;

namespace StreamGuide.Rules
{
    public class RateLimitRule : ModerationRule
    {
        private int messageLimit;
        private int score;

        public RateLimitRule()
        {
            messageLimit = 5;
            score = 20;
        }

        public RateLimitRule(int messageLimit, int score)
        {
            MessageLimit = messageLimit;
            Score = score;
        }

        public int MessageLimit
        {
            get { return messageLimit; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException(
                        "Message limit must be greater than zero");

                messageLimit = value;
            }
        }

        public int Score
        {
            get { return score; }
            set
            {
                if (value < 0)
                    throw new ArgumentException(
                        "Score cannot be negative");

                score = value;
            }
        }

        public override int ScoreMessage(
            ChatMessage message,
            List<ChatMessage> recentMessages)
        {
            if (message == null || recentMessages == null)
                return 0;

            // Check messages from the same viewer and stream
            var viewerMessages = recentMessages
                .Where(m =>
                    m.ViewerID == message.ViewerID &&
                    m.StreamID == message.StreamID &&
                    m.PostedAt <= message.PostedAt)
                .OrderByDescending(m => m.PostedAt)
                .ToList();

            // 1. Normal rate-limit check
            DateTime oneMinuteAgo =
                message.PostedAt.AddMinutes(-1);

            int messageCount = viewerMessages.Count(m =>
                m.PostedAt >= oneMinuteAgo);

            if (messageCount > MessageLimit)
                return Score;

            // 2. Spam burst check: 3 or more messages in 2 seconds
            DateTime twoSecondsAgo =
                message.PostedAt.AddSeconds(-2);

            int burstCount = viewerMessages.Count(m =>
                m.PostedAt >= twoSecondsAgo);

            if (burstCount >= 3)
                return Score;

            // 3. Repeated identical message check
            int repeatedCount = viewerMessages.Count(m =>
                string.Equals(
                    m.Content,
                    message.Content,
                    StringComparison.OrdinalIgnoreCase));

            if (repeatedCount >= 3)
                return Score;

            return 0;
        }
    }
}
