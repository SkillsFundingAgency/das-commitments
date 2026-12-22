using SFA.DAS.CommitmentsV2.Data;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetFirstApprovedDate;

public class GetFirstApprovedDateQueryHandler(Lazy<ProviderCommitmentsDbContext> dbContext)
    : IRequestHandler<GetFirstApprovedDateQuery, GetFirstApprovedDateQueryResult>
{
    public async Task<GetFirstApprovedDateQueryResult> Handle(GetFirstApprovedDateQuery request, CancellationToken cancellationToken)
    {
        var firstApprovedOn = await dbContext.Value.Apprenticeships
            .AsNoTracking()
            .Where(apprenticeship => apprenticeship.Cohort.EmployerAccountId == request.AccountId
                                     && apprenticeship.Cohort.ProviderId == request.ProviderId
                                     && apprenticeship.AgreedOn != null)
            .MinAsync(apprenticeship => apprenticeship.AgreedOn, cancellationToken);

        return new GetFirstApprovedDateQueryResult(firstApprovedOn);
    }
}
