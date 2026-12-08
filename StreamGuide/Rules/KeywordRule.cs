using System;

using System;

namespace StreamGuide.Rules
{
    public class KeywordRule : ModerationRule
    {
        private string keyword;
        private int score;

        public KeywordRule()
        {
            keyword = string.Empty;
            score = 0;
        }

        public KeywordRule(string keyword, int score)
        {
            Keyword = keyword;
            Score = score;
        }

        public string Keyword
        {
            get { return keyword; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Keyword cannot be empty");

                keyword = value;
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

            if (message.Contains(Keyword, StringComparison.OrdinalIgnoreCase))
                return Score;

            return 0;
        }
    }
}
