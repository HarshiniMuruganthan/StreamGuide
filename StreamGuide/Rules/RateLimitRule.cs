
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
            score = 0;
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
                    throw new ArgumentException("Score cannot be negative");

                score = value;
            }
        }

        public override int ScoreMessage(
            ChatMessage message,
            List<ChatMessage> recentMessages)
        {
            if (message == null || recentMessages == null)
                return 0;

            DateTime oneMinuteAgo = message.PostedAt.AddMinutes(-1);

            int messageCount = recentMessages.Count(m =>
                m.ViewerID == message.ViewerID &&
                m.StreamID == message.StreamID &&
                m.PostedAt >= oneMinuteAgo &&
                m.PostedAt <= message.PostedAt
            );

            if (messageCount > MessageLimit)
                return Score;

            return 0;
        }
    }
}
