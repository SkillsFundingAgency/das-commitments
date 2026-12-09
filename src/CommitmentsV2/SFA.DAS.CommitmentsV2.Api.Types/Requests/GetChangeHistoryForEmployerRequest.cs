using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Api.Types.Requests;

public class GetChangeHistoryForEmployerRequest
{
    public int PageNumber { get; set; }
    public int PageItemCount { get; set; }
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }

    public string SearchTerm { get; set; }
    public long? SelectedProviderUkprn { get; set; }
    public LearningChangeType? SelectedDecision { get; set; }
}