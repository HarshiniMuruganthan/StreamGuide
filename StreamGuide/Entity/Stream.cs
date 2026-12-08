
using System;

namespace StreamGuide.Entity
{
    public class Stream
    {
        // Private fields
        private int streamID;
        private int streamerID;
        private string title = string.Empty;
        private DateTime startedAt;
        private DateTime? endedAt;
        private string status = "Live";

        // Default constructor
        public Stream()
        {
        }

        // Parameterized constructor
        public Stream(int streamID, int streamerID, string title,
                      DateTime startedAt, DateTime? endedAt, string status)
        {
            StreamID = streamID;
            StreamerID = streamerID;
            Title = title;
            StartedAt = startedAt;
            EndedAt = endedAt;
            Status = status;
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

        // StreamerID property
        public int StreamerID
        {
            get { return streamerID; }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Streamer ID must be greater than zero");

                streamerID = value;
            }
        }

        // Title property
        public string Title
        {
            get { return title; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Stream title cannot be empty");

                title = value;
            }
        }

        // StartedAt property
        public DateTime StartedAt
        {
            get { return startedAt; }
            set
            {
                if (value == default)
                    throw new ArgumentException("Start date is required");

                startedAt = value;
            }
        }

        // EndedAt property
        public DateTime? EndedAt
        {
            get { return endedAt; }
            set
            {
                if (value.HasValue && value.Value < StartedAt)
                    throw new ArgumentException("End date cannot be before start date");

                endedAt = value;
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

                if (value != "Live" && value != "Ended")
                    throw new ArgumentException("Status must be Live or Ended");

                status = value;
            }
        }
    }
}
