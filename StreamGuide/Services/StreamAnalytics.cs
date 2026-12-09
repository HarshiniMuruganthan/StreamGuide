
using System.Collections.Generic;
using System.Linq;
using StreamGuide.Entity;
using StreamEntity = StreamGuide.Entity.Stream;

namespace StreamGuide.Services
{
    public record StreamHealthSummary(
        int StreamID,
        string Title,
        int ActionCount,
         int MessageCount=0,
    double MessageRatePerMinute=0,
    double HideRatePercent = 0
    );

    public class StreamAnalytics
    {
        // 1. Get messages by status
        public static List<ChatMessage> GetMessagesByStatus(
            List<ChatMessage> messages,
            string status)
        {
            return messages
                .Where(m => m.Status == status)
                .ToList();
        }

        // 2. Count moderation actions by type
        public static Dictionary<string, int> GetActionCountByType(
            List<ModerationAction> actions)
        {
            return actions
                .GroupBy(a => a.ActionType)
                .ToDictionary(
                    group => group.Key,
                    group => group.Count()
                );
        }

        // 3. Find repeat offenders across streams
        public static List<Viewer> GetRepeatOffenders(
            List<Viewer> viewers,
            List<ModerationAction> actions,
            List<ChatMessage> messages,
            int minActions)
        {
            var offenderIds = actions
                .Join(messages,
                    action => action.MessageID,
                    message => message.MessageID,
                    (action, message) => message.ViewerID)
                .GroupBy(viewerId => viewerId)
                .Where(group => group.Count() > minActions)
                .Select(group => group.Key)
                .ToList();

            return viewers
                .Where(viewer => offenderIds.Contains(viewer.ViewerID))
                .ToList();
        }

        // 4. Find streams with the most moderation actions
        public static List<StreamHealthSummary> GetUnhealthiestStreams(
            List<StreamEntity> streams,
            List<ModerationAction> actions,
            List<ChatMessage> messages,
            int topN)
        {
            if (topN <= 0)
                return new List<StreamHealthSummary>();

            return actions
                .Join(messages,
                    action => action.MessageID,
                    message => message.MessageID,
                    (action, message) => message.StreamID)
                .GroupBy(streamId => streamId)
                .Select(group => new
                {
                    StreamID = group.Key,
                    ActionCount = group.Count()
                })
                .Join(streams,
                    result => result.StreamID,
                    stream => stream.StreamID,
                    (result, stream) => new StreamHealthSummary(
                        stream.StreamID,
                        stream.Title,
                        result.ActionCount
                    ))
                .OrderByDescending(result => result.ActionCount)
                .Take(topN)
                .ToList();
        }
    }
}
