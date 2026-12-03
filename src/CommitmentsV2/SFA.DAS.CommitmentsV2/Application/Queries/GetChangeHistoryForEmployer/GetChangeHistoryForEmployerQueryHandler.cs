using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;

public class GetChangeHistoryForEmployerQueryHandler(Lazy<ProviderCommitmentsDbContext> dbContext) : IRequestHandler<GetChangeHistoryForEmployerQuery, GetChangeHistoryForEmployerQueryResult>
{
    public async Task<GetChangeHistoryForEmployerQueryResult> Handle(GetChangeHistoryForEmployerQuery request, CancellationToken cancellationToken)
    {
        var accountQuery = dbContext.Value.LearningChangeHistory.AsNoTracking()
            .Where(x => x.AccountId == request.AccountId);

        var totalChangeHistory = await accountQuery.CountAsync(cancellationToken);

        var providers = await accountQuery
            .Where(x => x.ProviderName != null && x.ProviderName != "")
            .GroupBy(x => x.UKPRN)
            .Select(g => new ChangeHistoryProvider
            {
                Ukprn = g.Key,
                Name = g.OrderByDescending(x => x.Created).Select(x => x.ProviderName).First()
            })
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var filteredQuery = ApplyFilters(accountQuery, dbContext.Value.Apprenticeships, request.SearchFilters);

        var totalChangeHistoryFound = await filteredQuery.CountAsync(cancellationToken);

        var availableFrom = await accountQuery.MinAsync(x => (DateTime?)x.Created, cancellationToken);

        var orderedQuery = ApplySort(filteredQuery, request.SortField, request.ReverseSort);

        var selectedPageNumber = request.PageNumber;

        if (request.PageNumber > 0 && request.PageItemCount > 0)
        {
            var maxPageNumber = (int)Math.Ceiling((double)totalChangeHistoryFound / request.PageItemCount);
            selectedPageNumber = request.PageNumber > maxPageNumber ? Math.Max(maxPageNumber, 1) : request.PageNumber;

            orderedQuery = orderedQuery
                .Skip((selectedPageNumber - 1) * request.PageItemCount)
                .Take(request.PageItemCount);
        }

        var changeHistories = await orderedQuery
           .Select(x => new ChangeHistory
           {
               ChangeType = x.ChangeType,
               Description = x.Description,
               ApprenticeshipId = x.ApprenticeshipId,
               LearnerName = x.LearnerName,
               AppliedDate = x.AppliedDate,
               Created = x.Created,
               Id = x.Id,
               ProviderName = x.ProviderName
           })
           .ToListAsync(cancellationToken);

        return new GetChangeHistoryForEmployerQueryResult
        {
            ChangeHistory = changeHistories,
            TotalChangeHistoryFound = totalChangeHistoryFound,
            TotalChangeHistory = totalChangeHistory,
            PageNumber = selectedPageNumber,
            AvailableFrom = availableFrom,
            Providers = providers
        };
    }

    private IQueryable<LearningChangeHistory> ApplyFilters(IQueryable<LearningChangeHistory> query, IQueryable<Apprenticeship> apprenticeships, ChangeHistorySearchFilters filters)
    {
        if (filters == null)
        {
            return query;
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            var searchTerm = filters.SearchTerm.Trim();
            query = query.Where(x => x.LearnerName.Contains(searchTerm)
                || apprenticeships.Any(a => a.Id == x.ApprenticeshipId && a.Uln == searchTerm));
        }

        if (filters.Ukprn.HasValue)
        {
            var ukprn = filters.Ukprn.Value;
            query = query.Where(x => x.UKPRN == ukprn);
        }

        if (filters.Decision.HasValue)
        {
            var decision = (byte)filters.Decision.Value;
            query = query.Where(x => x.ChangeType == decision);
        }

        return query;
    }

    private IQueryable<LearningChangeHistory> ApplySort(IQueryable<LearningChangeHistory> query, string sortField, bool reverseSort)
    {
        return sortField?.ToLowerInvariant() switch
        {
            "learnername" => reverseSort ? query.OrderByDescending(x => x.LearnerName).ThenByDescending(x => x.Created) : query.OrderBy(x => x.LearnerName).ThenByDescending(x => x.Created),
            "providername" => reverseSort ? query.OrderByDescending(x => x.ProviderName).ThenByDescending(x => x.Created) : query.OrderBy(x => x.ProviderName).ThenByDescending(x => x.Created),
            "changetype" => reverseSort ? query.OrderByDescending(x => x.ChangeType).ThenByDescending(x => x.Created) : query.OrderBy(x => x.ChangeType).ThenByDescending(x => x.Created),
            "applieddate" => reverseSort ? query.OrderByDescending(x => x.AppliedDate).ThenByDescending(x => x.Created) : query.OrderBy(x => x.AppliedDate).ThenByDescending(x => x.Created),
            _ => reverseSort ? query.OrderBy(x => x.Created) : query.OrderByDescending(x => x.Created)
        };
    }
}