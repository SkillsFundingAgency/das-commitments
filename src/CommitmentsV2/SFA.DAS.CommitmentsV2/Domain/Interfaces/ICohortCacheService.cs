using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.Domain.Interfaces;

public interface ICohortCacheService
{
    Task<Cohort> GetCohortDetails(string cohortRef, CancellationToken cancellationToken = default);
    Task<bool> IsFundedByTransfer(string cohortRef, CancellationToken cancellationToken = default);
}