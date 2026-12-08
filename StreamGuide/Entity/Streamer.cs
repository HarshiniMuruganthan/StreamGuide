
using System;

namespace StreamGuide.Entity
{
    public class Streamer
    {
        // Private fields
        private int streamerID;
        private string channelName = string.Empty;
        private string email = string.Empty;

        // Default constructor
        public Streamer()
        {
        }

        // Parameterized constructor
        public Streamer(int streamerID, string channelName, string email)
        {
            StreamerID = streamerID;
            ChannelName = channelName;
            Email = email;
        }

        // StreamerID property
        public int StreamerID
        {
            get
            {
                return streamerID;
            }
            set
            {
                if (value <= 0)
                    throw new ArgumentException("Streamer ID must be greater than zero");

                streamerID = value;
            }
        }

        // ChannelName property
        public string ChannelName
        {
            get
            {
                return channelName;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Channel name cannot be empty");

                channelName = value;
            }
        }

        // Email property
        public string Email
        {
            get
            {
                return email;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value) || !value.Contains("@"))
                    throw new ArgumentException("Invalid email address");

                email = value;
            }
        }
    }
}
