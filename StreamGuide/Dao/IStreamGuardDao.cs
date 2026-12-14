
using System;
using StreamGuide.Entity;
using Stream = StreamGuide.Entity.Stream;

namespace StreamGuide.Dao
{
    public interface IStreamGuardDao
    {
        Stream StartStream(int streamerId, string title);

        void EndStream(int streamId);

        ChatMessage PostMessage(
            int streamId,
            int viewerId,
            string content);

        int ScoreMessage(int messageId);

        void HideMessage(int messageId, string reason);

        void EscalateToHumanMod(int messageId);

        void BanViewer(
            int viewerId,
            int streamId,
            TimeSpan duration);

        bool IsViewerBanned(int viewerId, int streamId);

        void LiftBan(int viewerId, int streamId);
    }
}
