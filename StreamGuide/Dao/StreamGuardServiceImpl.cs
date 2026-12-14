
using System;
using System.Collections.Generic;
using StreamGuide.Entity;
using StreamGuide.Exceptions;
using StreamGuide.Rules;
using StreamGuide.Services;

namespace StreamGuide.Dao
{
    public class StreamGuardServiceImpl : IStreamGuardService
    {
        private readonly List<StreamGuide.Entity.Stream> streams = new();
        private readonly List<ChatMessage> messages = new();
        private readonly List<ModerationAction> actions = new();
        private readonly List<ModerationRule> rules = new();
        private readonly List<Viewer> viewers = new();

        private readonly Dictionary<string, DateTime> bannedViewers = new();

        private readonly object serviceLock = new object();

        // DAO dependency
        private readonly IStreamGuardDao? streamGuardDao;

        // Escalation notification service
        private readonly EscalationFanOut escalationFanOut =
            new EscalationFanOut();

        // Default constructor
        public StreamGuardServiceImpl()
            : this(null)
        {
        }

        // Constructor with DAO dependency injection
        public StreamGuardServiceImpl(IStreamGuardDao? streamGuardDao)
        {
            this.streamGuardDao = streamGuardDao;

            rules.Add(new KeywordRule("badword", 50));
            rules.Add(new RateLimitRule(5, 20));
        }

        // Find Message
        private ChatMessage FindMessage(int messageId)
        {
            ChatMessage? message = messages.Find(
                m => m.MessageID == messageId);

            if (message == null)
            {
                throw new KeyNotFoundException(
                    $"Message with ID {messageId} was not found.");
            }

            return message;
        }

        // Validate whether a stream exists and is live
        private void ValidateLiveStream(int streamId)
        {
            var stream = streams.Find(
                s => s.StreamID == streamId);

            if (stream == null || stream.Status != "Live")
            {
                throw new StreamNotLiveException(
                    "Stream not found or already ended.");
            }
        }

        // Add Viewer
        public void AddViewer(Viewer viewer)
        {
            lock (serviceLock)
            {
                viewers.Add(viewer);
            }
        }

        // Get All Viewers
        public List<Viewer> GetAllViewers()
        {
            lock (serviceLock)
            {
                return new List<Viewer>(viewers);
            }
        }

        // Start Stream
        public StreamGuide.Entity.Stream StartStream(
            int streamerId,
            string title)
        {
            lock (serviceLock)
            {
                StreamGuide.Entity.Stream stream;

                if (streamGuardDao != null)
                {
                    // Save stream in SQL Server
                    stream = streamGuardDao.StartStream(
                        streamerId,
                        title);
                }
                else
                {
                    // In-memory fallback
                    stream = new StreamGuide.Entity.Stream
                    {
                        StreamID = streams.Count + 1,
                        StreamerID = streamerId,
                        Title = title,
                        StartedAt = DateTime.Now,
                        Status = "Live"
                    };
                }

                streams.Add(stream);

                return stream;
            }
        }

        // End Stream
        public void EndStream(int streamId)
        {
            lock (serviceLock)
            {
                var stream = streams.Find(
                    s => s.StreamID == streamId);

                if (stream == null || stream.Status != "Live")
                {
                    throw new StreamNotLiveException(
                        "Stream not found or already ended.");
                }

                // Update SQL Server
                streamGuardDao?.EndStream(streamId);

                // Update in-memory data
                stream.EndedAt = DateTime.Now;
                stream.Status = "Ended";
            }
        }

        // Post Message
        public ChatMessage PostMessage(
            int streamId,
            int viewerId,
            string content)
        {
            ChatMessage message;
            int score;
            bool shouldNotify = false;

            lock (serviceLock)
            {
                // Validate stream
                ValidateLiveStream(streamId);

                // Check in-memory ban
                string banKey = $"{viewerId}_{streamId}";

                if (bannedViewers.ContainsKey(banKey))
                {
                    if (bannedViewers[banKey] > DateTime.Now)
                    {
                        throw new ViewerBannedException();
                    }

                    bannedViewers.Remove(banKey);
                }

                // Save message through DAO when available
                if (streamGuardDao != null)
                {
                    message = streamGuardDao.PostMessage(
                        streamId,
                        viewerId,
                        content);
                }
                else
                {
                    // In-memory fallback
                    message = new ChatMessage
                    {
                        MessageID = messages.Count + 1,
                        StreamID = streamId,
                        ViewerID = viewerId,
                        Content = content,
                        PostedAt = DateTime.Now,
                        Status = "Pending"
                    };
                }

                // Store message in memory for dashboard and rules
                messages.Add(message);

                // Calculate moderation score
                score = 0;

                foreach (ModerationRule rule in rules)
                {
                    score += rule.ScoreMessage(
                        message,
                        messages);
                }

                // Automatic moderation
                if (score >= 50)
                {
                    message.Status = "Hidden";

                    actions.Add(new ModerationAction(
                        actions.Count + 1,
                        message.MessageID,
                        "Hide",
                        "High moderation score",
                        DateTime.Now
                    ));

                    // Persist moderation result
                    streamGuardDao?.HideMessage(
                        message.MessageID,
                        "High moderation score");
                }
                else if (score >= 20)
                {
                    message.Status = "Escalated";

                    actions.Add(new ModerationAction(
                        actions.Count + 1,
                        message.MessageID,
                        "Escalate",
                        "Requires human moderator review",
                        DateTime.Now
                    ));

                    // Persist escalation
                    streamGuardDao?.EscalateToHumanMod(
                        message.MessageID);

                    shouldNotify = true;
                }
                else
                {
                    message.Status = "Visible";
                }
            }

            // Send notifications outside the lock
            if (shouldNotify)
            {
                escalationFanOut.NotifyAsync(message)
                    .GetAwaiter()
                    .GetResult();
            }

            return message;
        }

        // Score Message
        public int ScoreMessage(int messageId)
        {
            lock (serviceLock)
            {
                ChatMessage message = FindMessage(messageId);

                ValidateLiveStream(message.StreamID);

                int totalScore = 0;

                foreach (ModerationRule rule in rules)
                {
                    totalScore += rule.ScoreMessage(
                        message,
                        messages);
                }

                return totalScore;
            }
        }

        // Hide Message
        public void HideMessage(int messageId, string reason)
        {
            lock (serviceLock)
            {
                ChatMessage message = FindMessage(messageId);

                // Persist in SQL Server
                streamGuardDao?.HideMessage(
                    messageId,
                    reason);

                // Update in-memory data
                message.Status = "Hidden";

                actions.Add(new ModerationAction(
                    actions.Count + 1,
                    messageId,
                    "Hide",
                    reason,
                    DateTime.Now
                ));
            }
        }

        // Escalate to Human Moderator
        public void EscalateToHumanMod(int messageId)
        {
            ChatMessage message;

            lock (serviceLock)
            {
                message = FindMessage(messageId);

                // Persist in SQL Server
                streamGuardDao?.EscalateToHumanMod(
                    messageId);

                // Update in-memory data
                message.Status = "Escalated";

                actions.Add(new ModerationAction(
                    actions.Count + 1,
                    messageId,
                    "Escalate",
                    "Requires human moderator review",
                    DateTime.Now
                ));
            }

            // Notify outside the lock
            escalationFanOut.NotifyAsync(message)
                .GetAwaiter()
                .GetResult();
        }

        // Allow Message
        public void AllowMessage(int messageId)
        {
            lock (serviceLock)
            {
                ChatMessage message = FindMessage(messageId);

                ValidateLiveStream(message.StreamID);

                message.Status = "Visible";

                actions.Add(new ModerationAction(
                    actions.Count + 1,
                    messageId,
                    "Allow",
                    "Approved by human moderator",
                    DateTime.Now
                ));
            }
        }

        // Ban Viewer
        public void BanViewer(
            int viewerId,
            int streamId,
            TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "Ban duration must be greater than zero.");
            }

            lock (serviceLock)
            {
                ValidateLiveStream(streamId);

                // Save ban in SQL Server
                streamGuardDao?.BanViewer(
                    viewerId,
                    streamId,
                    duration);

                // Maintain in-memory ban
                string banKey = $"{viewerId}_{streamId}";

                bannedViewers[banKey] =
                    DateTime.Now.Add(duration);
            }
        }

        // Lift Ban
        public void LiftBan(int viewerId, int streamId)
        {
            lock (serviceLock)
            {
                ValidateLiveStream(streamId);

                // Remove ban from SQL Server
                streamGuardDao?.LiftBan(
                    viewerId,
                    streamId);

                // Remove in-memory ban
                string banKey = $"{viewerId}_{streamId}";

                bannedViewers.Remove(banKey);
            }
        }

        // Get All Messages
        public List<ChatMessage> GetAllMessages()
        {
            lock (serviceLock)
            {
                return new List<ChatMessage>(messages);
            }
        }

        // Get All Actions
        public List<ModerationAction> GetAllActions()
        {
            lock (serviceLock)
            {
                return new List<ModerationAction>(actions);
            }
        }

        // Get All Streams
        public List<StreamGuide.Entity.Stream> GetAllStreams()
        {
            lock (serviceLock)
            {
                return new List<StreamGuide.Entity.Stream>(streams);
            }
        }

        // Get Escalation Notifications
        public EscalationFanOut GetEscalationFanOut()
        {
            return escalationFanOut;
        }
    }
}
