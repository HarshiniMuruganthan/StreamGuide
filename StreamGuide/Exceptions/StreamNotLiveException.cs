
using System;

namespace StreamGuide.Exceptions
{
    public class StreamNotLiveException : Exception
    {
        public StreamNotLiveException()
            : base("The stream is not currently live.")
        {
        }

        public StreamNotLiveException(string message)
            : base(message)
        {
        }
    }
}

