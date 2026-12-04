using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.QueueDto;

namespace SystemQMS.Services.Interface
{
    // OPR-09 / OPR-12 / OPR-13 / OPR-14: điều phối hàng chờ tại quầy
    public interface IQueueSvc
    {

        public CounterStateResponse GetStatesCounter(int counterId, int unitId);

        public PageResultDto<QueueTicketDto> GetCounterTickets(FilterQueueDto filter, int unitId, int counterId);

        public List<HistoryItemResponse> GetCounterHistory(int counterId, int unitId);

        public QueueTicketDto CallTicket(int counterId, string sttId, int unitId);
        public List<QueueTicketDto> CallNext(int counterId, int count, int unitId);
    }
}