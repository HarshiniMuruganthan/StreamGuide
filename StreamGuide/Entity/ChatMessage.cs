
using System;

namespace StreamGuide.Entity
{
    public class ChatMessage
    {
        // Private fields
        private int messageID;
        private int streamID;
        private int viewerID;
        private string content = string.Empty;
        private DateTime postedAt;
        private string status = "Active";

        // Default constructor
        public ChatMessage()
        {
        }

        // Parameterized constructor
        public ChatMessage(int messageID, int streamID, int viewerID,
                           string content, DateTime postedAt, string status)
        {
            MessageID = messageID;
            StreamID = streamID;
            ViewerID = viewerID;
            Content = content;
            PostedAt = postedAt;
            Status = status;
        }

        // MessageID property
        public int MessageID
        {
            get { return messageID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Message ID must be greater than zero");

                messageID = value;
            }
        }

        // StreamID property
        public int StreamID
        {
            get { return streamID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Stream ID must be greater than zero");

                streamID = value;
            }
        }

        // ViewerID property
        public int ViewerID
        {
            get { return viewerID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Viewer ID must be greater than zero");

                viewerID = value;
            }
        }

        // Content property
        public string Content
        {
            get { return content; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Message content cannot be empty");

                content = value;
            }
        }

        // PostedAt property
        public DateTime PostedAt
        {
            get { return postedAt; }
            set
            {
                if (value == default)
                    throw new ArgumentException("Posted date is required");

                postedAt = value;
            }
        }

        // Status property
        public string Status
        {
            get { return status; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Status cannot be empty");

                status = value;
            }
        }
    }
}
