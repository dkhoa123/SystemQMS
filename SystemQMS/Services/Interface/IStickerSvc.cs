using SystemQMS.Models;
using SystemQMS.ViewModels.PageResultDto;
using SystemQMS.ViewModels.TicketDto;

namespace SystemQMS.Services.Interface
{
    public interface IStickerSvc
    {
        public TicketStatisticsDto GetStatistics(int unitId);
        public PageResultDto<GetTicketDto> GetTickets(FilterTicketDto filter, int unitId);
        Task<List<TicketRuleDto>> GetRulesAsync(
            int unitId
        );

        Task<TicketResponseDto> IssueTicketAsync(
            int unitId,
            int userId,
            IssueTicketRequest request
        );

        Task<bool> UpdateRangeAsync(
            int unitId,
            UpdateTicketRangeDto request
        );
    }
}
