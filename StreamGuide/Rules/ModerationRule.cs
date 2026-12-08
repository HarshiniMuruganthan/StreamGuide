
namespace StreamGuide.Rules
{
    public abstract class ModerationRule
    {
        public abstract int ScoreMessage(string message);
    }
}
