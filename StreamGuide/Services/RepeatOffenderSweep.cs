
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StreamGuide.Entity;
using StreamGuide.Dao;
using StreamEntity = StreamGuide.Entity.Stream;

namespace StreamGuide.Services
{
    public class RepeatOffenderSweep
    {
        private readonly StreamGuardServiceImpl service;

        public RepeatOffenderSweep(StreamGuardServiceImpl service)
        {
            this.service = service;
        }

        public async Task RunAsync(
            int minActions,
            CancellationToken cancellationToken,
            TimeSpan? interval = null)
        {
            TimeSpan sweepInterval =
                interval ?? TimeSpan.FromMinutes(1);

            using PeriodicTimer timer =
                new PeriodicTimer(sweepInterval);

            Console.WriteLine("Repeat offender sweep started.");

            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                // Fetch the latest data on every sweep
                List<Viewer> viewers = service.GetAllViewers();
                List<ModerationAction> actions = service.GetAllActions();
                List<ChatMessage> messages = service.GetAllMessages();
                List<StreamEntity> streams = service.GetAllStreams();

                List<Viewer> offenders =
                    StreamAnalytics.GetRepeatOffenders(
                        viewers, actions, messages, minActions);

                foreach (Viewer viewer in offenders)
                {
                    foreach (StreamEntity stream in streams)
                    {
                        if (stream.Status == "Live")
                        {
                            service.BanViewer(
                                viewer.ViewerID,
                                stream.StreamID,
                                TimeSpan.FromMinutes(10));

                            Console.WriteLine(
                                $"Viewer {viewer.Username} banned from {stream.Title}");
                        }
                    }
                }

                Console.WriteLine("Repeat offender sweep completed.");
            }
        }
    }
}
