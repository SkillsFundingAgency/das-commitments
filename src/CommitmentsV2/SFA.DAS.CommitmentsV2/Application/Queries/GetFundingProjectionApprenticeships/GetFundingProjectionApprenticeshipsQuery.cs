using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetFundingProjectionApprenticeships;

public class GetFundingProjectionApprenticeshipsQuery : IRequest<GetFundingProjectionApprenticeshipsQueryResult>
{
    public long? EmployerAccountId { get; set; }
    public int PageNumber { get; set; }
    public int PageItemCount { get; set; }

    public ApprenticeshipSearchFilters SearchFilters { get; set; }
}
