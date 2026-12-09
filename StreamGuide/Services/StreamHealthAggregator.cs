
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StreamGuide.Entity;
using StreamEntity = StreamGuide.Entity.Stream;

namespace StreamGuide.Services
{
    public class StreamHealthAggregator
    {
        public async Task<List<StreamHealthSummary>> AggregateAsync(
            List<StreamEntity> streams,
            List<ModerationAction> actions,
            List<ChatMessage> messages)
        {
            DateTime currentTime = DateTime.Now;
            DateTime oneMinuteAgo = currentTime.AddMinutes(-1);

            var tasks = streams
                .Where(stream => stream.Status == "Live")
                .Select(stream => Task.Run(() =>
                {
                    var streamMessages = messages
                        .Where(m => m.StreamID == stream.StreamID)
                        .ToList();

                    int messageCount = streamMessages.Count;

                    int hiddenCount = streamMessages
                        .Count(m => m.Status == "Hidden");

                    int recentMessageCount = streamMessages
                        .Count(m => m.PostedAt >= oneMinuteAgo);

                    int actionCount = actions
                        .Join(messages,
                            action => action.MessageID,
                            message => message.MessageID,
                            (action, message) => message)
                        .Count(message =>
                            message.StreamID == stream.StreamID);

                    double hideRate = messageCount == 0
                        ? 0
                        : (double)hiddenCount / messageCount * 100;

                    return new StreamHealthSummary(
                        stream.StreamID,
                        stream.Title,
                        actionCount,
                        messageCount,
                        recentMessageCount,
                        hideRate
                    );
                }));

            StreamHealthSummary[] results =
                await Task.WhenAll(tasks);

            return results.ToList();
        }
    }
}
