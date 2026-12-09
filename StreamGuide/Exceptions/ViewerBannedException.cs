
using System;

namespace StreamGuide.Exceptions
{
    public class ViewerBannedException : Exception
    {
        public ViewerBannedException()
            : base("This viewer is currently banned.")
        {
        }

        public ViewerBannedException(string message)
            : base(message)
        {
        }
    }
}
