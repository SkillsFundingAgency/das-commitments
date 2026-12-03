namespace SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;

public class GetChangeHistoryForEmployerQuery : IRequest<GetChangeHistoryForEmployerQueryResult>
{
    public long AccountId { get; set; }
    public int PageNumber { get; set; }
    public int PageItemCount { get; set; }
    public string SortField { get; set; }
    public bool ReverseSort { get; set; }
    public ChangeHistorySearchFilters SearchFilters { get; set; }
}