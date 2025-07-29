using Coravel.Invocable;
using Gesprach.Services;

namespace Gesprach.Tasks
{
    public class ClearExpiredDataTask : IInvocable, ICancellableInvocable
    {
        public CancellationToken CancellationToken { get; set; }
        private readonly DataClearService _dataClearService;
        public ClearExpiredDataTask(DataClearService dataClearService)
        {
            _dataClearService = dataClearService;
        }
        public async Task Invoke()
        {
            await _dataClearService.ClearExpiredData();
        }
    }
}
