using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Domain.Interfaces;
using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.Services;

public class CohortCacheService(
    Lazy<ProviderCommitmentsDbContext> dbContext)
    : ICohortCacheService
{
    private readonly Dictionary<string, Cohort> _cachedCohortDetails = new();

    public async Task<Cohort> GetCohortDetails(string cohortRef, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cohortRef))
        {
            return null;
        }

        if (_cachedCohortDetails.TryGetValue(cohortRef, out var cachedCohort))
        {
            return cachedCohort;
        }

        var cohort = await dbContext.Value.Cohorts
            .Include(x => x.AccountLegalEntity)
            .Include(x => x.Apprenticeships)
            .FirstOrDefaultAsync(x => x.Reference == cohortRef, cancellationToken);

        _cachedCohortDetails[cohortRef] = cohort;

        return cohort;
    }

    public async Task<bool> IsFundedByTransfer(string cohortRef, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cohortRef))
        {
            return false;
        }

        var cohortDetails = await GetCohortDetails(cohortRef, cancellationToken);

        return cohortDetails?.TransferSenderId.HasValue ?? false;
    }
}