using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;

public class ChangeHistorySearchFilters
{
    public string SearchTerm { get; set; }
    public string ProviderName { get; set; }
    public LearningChangeType? Decision { get; set; }
}