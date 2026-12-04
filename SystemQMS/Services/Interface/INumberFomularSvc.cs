using SystemQMS.Models;
using SystemQMS.ViewModels.TicketRuleDto;

namespace SystemQMS.Services.Interface
{
    public interface INumberFomularSvc
    {
        Task<TicketRulesResponseDto> GetRulesAsync(int unitId);

        Task<TicketRulesResponseDto> UpdateRulesAsync(
            int unitId,
            UpdateTicketRulesRequestDto request
        );
    }
}
