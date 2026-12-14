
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
            ChatMessage message = messages.Find(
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
            int streamerId, string title)
        {
            lock (serviceLock)
            {
                var stream = new StreamGuide.Entity.Stream
                {
                    StreamID = streams.Count + 1,
                    StreamerID = streamerId,
                    Title = title,
                    StartedAt = DateTime.Now,
                    Status = "Live"
                };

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

                stream.EndedAt = DateTime.Now;
                stream.Status = "Ended";
            }
        }

        // Post Message
        public ChatMessage PostMessage(
      int streamId, int viewerId, string content)
        {
            ChatMessage message;
            int score;
            bool shouldNotify = false;

            lock (serviceLock)
            {
                var stream = streams.Find(
                    s => s.StreamID == streamId);

                if (stream == null || stream.Status != "Live")
                    throw new StreamNotLiveException();

                string banKey = $"{viewerId}_{streamId}";

                if (bannedViewers.ContainsKey(banKey))
                {
                    if (bannedViewers[banKey] > DateTime.Now)
                        throw new ViewerBannedException();

                    bannedViewers.Remove(banKey);
                }

                message = new ChatMessage
                {
                    MessageID = messages.Count + 1,
                    StreamID = streamId,
                    ViewerID = viewerId,
                    Content = content,
                    PostedAt = DateTime.Now,
                    Status = "Pending"
                };

                messages.Add(message);

                score = 0;

                foreach (ModerationRule rule in rules)
                {
                    score += rule.ScoreMessage(message, messages);
                }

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

                    shouldNotify = true;
                }
                else
                {
                    message.Status = "Visible";
                }
            }

            // Wait until both notifications are completed.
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

                // Check whether the message belongs to a live stream
                ValidateLiveStream(message.StreamID);

                int totalScore = 0;

                foreach (ModerationRule rule in rules)
                {
                    totalScore += rule.ScoreMessage(
                        message, messages);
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

                message.Status = "Escalated";

                actions.Add(new ModerationAction(
                    actions.Count + 1,
                    messageId,
                    "Escalate",
                    "Requires human moderator review",
                    DateTime.Now
                ));
            }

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

                // Validate whether the stream is live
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
            int viewerId, int streamId, TimeSpan duration)
        {
            // Step 1: Validate duration first
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "Ban duration must be greater than zero.");
            }

            lock (serviceLock)
            {
                // Step 2: Validate stream
                ValidateLiveStream(streamId);

                // Step 3: Save ban through DAO if provided
                streamGuardDao?.BanViewer(
                    viewerId, streamId, duration);

                // Step 4: Maintain in-memory ban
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
                // Validate stream before lifting the ban
                ValidateLiveStream(streamId);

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
