using static SystemQMS.ViewModels.DashboardDto.DashboardDto;

namespace SystemQMS.Services.Interface
{
    public interface IDashboardSvc
    {
        public  Task<List<TicketSummaryDto>> GetTicketIssuedAsync(int unitId, StatisticsFilter filter, DateOnly? fromDate, DateOnly? toDate);                       // DSH-01
        public Task<TicketStatusDonutDto> GetTicketStatusAsync(int unitId); // DSH-02
        
        public Task<CounterServiceSummaryDto> GetCounterServiceSummaryAsync(int unitId); // DSH-04

        Task<List<ServiceBarPointDto>> GetTicketsByServiceAsync(int unitId, StatisticsFilter filter, DateTime fromDate); // DSH-06

        public Task<TrendPointDto> GetTicketTrendAsync(int unitId);        // DSH-03

        Task<DashboardServiceStatisticsDto> GetServiceStatisticsAsync(int unitId);


    }
}
