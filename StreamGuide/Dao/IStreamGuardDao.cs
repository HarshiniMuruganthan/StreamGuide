
using System;

namespace StreamGuide.Dao
{
    public interface IStreamGuardDao
    {
        void BanViewer(
            int viewerId,
            int streamId,
            TimeSpan duration
        );
    }
}
