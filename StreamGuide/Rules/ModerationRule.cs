

using System.Collections.Generic;
using StreamGuide.Entity;

namespace StreamGuide.Rules
{
    public abstract class ModerationRule
    {
        public abstract int ScoreMessage(
            ChatMessage message,
            List<ChatMessage> recentMessages
        );
    }
}
