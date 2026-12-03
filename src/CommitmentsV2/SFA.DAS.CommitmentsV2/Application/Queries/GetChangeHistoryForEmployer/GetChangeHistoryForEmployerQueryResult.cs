using SFA.DAS.CommitmentsV2.Api.Types.Responses;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;

public class GetChangeHistoryForEmployerQueryResult
{
    public List<ChangeHistory> ChangeHistory { get; set; } = [];
    public int TotalChangeHistoryFound { get; set; }
    public int TotalChangeHistory { get; set; }
    public int PageNumber { get; set; }
    public DateTime? AvailableFrom { get; set; }
    public List<ChangeHistoryProvider> Providers { get; set; } = [];
}