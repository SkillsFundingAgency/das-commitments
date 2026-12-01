using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Data;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetAllChangeHistory;

public class GetAllChangeHistoryForProviderQueryHandler(Lazy<ProviderCommitmentsDbContext> dbContext) : IRequestHandler<GetAllChangeHistoryForProviderQuery, GetAllChangeHistoryForProviderQueryResult>
{
    public async Task<GetAllChangeHistoryForProviderQueryResult> Handle(GetAllChangeHistoryForProviderQuery request, CancellationToken cancellationToken)
    {
        var db = dbContext.Value;

        var availableFrom = await db.LearningChangeHistory
            .Where(x => x.UKPRN == request.ProviderId)
            .MinAsync(x => (DateTime?)x.Created, cancellationToken);

        var employersForProvider = await db.LearningChangeHistory
            .Join(
                db.Accounts,
                h => h.AccountId,
                a => a.Id,
                (h, a) => new { h, a })
            .AsNoTracking()
            .Where(x => x.h.UKPRN == request.ProviderId)
            .GroupBy(x => new { x.h.AccountId, x.a.Name })
            .Select(g => new EmployerFilter
            {
                AccountId = g.Key.AccountId,
                EmployerName = g.Key.Name
            })
            .OrderBy(x => x.EmployerName)
            .ToListAsync(cancellationToken);

        var query = db.LearningChangeHistory.Join(db.Apprenticeships, h => h.ApprenticeshipId, a => a.Id, (h, a) => new { h, a}).AsNoTracking()
           .Where(x => x.h.UKPRN == request.ProviderId);

        if(!string.IsNullOrEmpty(request.SearchTerm))
        {
            query = query.Where(x => x.a.Uln == request.SearchTerm);
        }

        if(request.ByAccountId != null)
        {
            query = query.Where(x => x.h.AccountId == request.ByAccountId);
        }

        if (request.ByChangeType != null)
        {
            query = query.Where(x => x.h.ChangeType == request.ByChangeType);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var changeHistories = await query
           .OrderByDescending(x => x.h.Created)
           .Skip((request.PageNumber - 1) * request.PageSize)
           .Take(request.PageSize)
           .Select(x => new ChangeHistory
           {
               ChangeType = x.h.ChangeType,
               Description = x.h.Description,
               ApprenticeshipId = x.h.ApprenticeshipId,
               LearnerName = x.h.LearnerName,
               AppliedDate = x.h.AppliedDate,
               Created = x.h.Created,
               Id = x.h.Id,
               EmployerName = x.h.EmployerName
           })
           .ToListAsync(cancellationToken);

        return new GetAllChangeHistoryForProviderQueryResult
        {
            ChangeHistory = changeHistories,
            TotalCount = totalCount,
            AvailableFrom = availableFrom,
            EmployersToFilterBy = employersForProvider
        };
    }
}