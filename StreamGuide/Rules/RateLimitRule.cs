
using System;

namespace StreamGuide.Rules
{
    public class RateLimitRule : ModerationRule
    {
        private int messageLimit;
        private int score;

        public RateLimitRule()
        {
            messageLimit = 0;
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
                    throw new ArgumentException("Message limit must be greater than zero");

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

        public override int ScoreMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return 0;

            int wordCount = message.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries
            ).Length;

            if (wordCount > MessageLimit)
                return Score;

            return 0;
        }
    }
}
