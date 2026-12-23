using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Extensions;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetFundingProjectionApprenticeships;

public class GetFundingProjectionApprenticeshipsQueryHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime)
    : IRequestHandler<GetFundingProjectionApprenticeshipsQuery, GetFundingProjectionApprenticeshipsQueryResult>
{
    public async Task<GetFundingProjectionApprenticeshipsQueryResult> Handle(GetFundingProjectionApprenticeshipsQuery query, CancellationToken cancellationToken)
    {
        var apprenticeships = GetApprenticeshipsQuery(query);

        var totalApprenticeshipsFound = await apprenticeships.CountAsync(cancellationToken);

        IQueryable<Apprenticeship> pagedApprenticeships = apprenticeships.OrderBy(apprenticeship => apprenticeship.Id);

        if (query.PageNumber > 0 && query.PageItemCount > 0)
        {
            pagedApprenticeships = pagedApprenticeships
                .Skip((query.PageNumber - 1) * query.PageItemCount)
                .Take(query.PageItemCount);
        }

        var page = await pagedApprenticeships
            .Select(apprenticeship => new
            {
                apprenticeship.Id,
                apprenticeship.Uln,
                apprenticeship.DateOfBirth,
                apprenticeship.StartDate,
                apprenticeship.EndDate,
                apprenticeship.Cohort.ProviderId,
                ApprovedOn = apprenticeship.AgreedOn ?? apprenticeship.Cohort.EmployerAndProviderApprovedOn,
                apprenticeship.PaymentStatus,
                apprenticeship.CourseCode,
                apprenticeship.Cohort.TransferSenderId,
                apprenticeship.Cost,
                apprenticeship.PaymentFreezeDate,
                PriceHistory = apprenticeship.PriceHistory
                    .Select(price => new PriceHistory { Cost = price.Cost, FromDate = price.FromDate, ToDate = price.ToDate })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var courseLearningTypes = await GetCourseLearningTypes(page.Select(apprenticeship => apprenticeship.CourseCode), cancellationToken);

        return new GetFundingProjectionApprenticeshipsQueryResult
        {
            TotalApprenticeshipsFound = totalApprenticeshipsFound,
            PageNumber = query.PageNumber,
            Apprenticeships = page.Select(apprenticeship => new GetFundingProjectionApprenticeshipsQueryResult.ApprenticeshipDetails
            {
                Id = apprenticeship.Id,
                Uln = apprenticeship.Uln,
                DateOfBirth = apprenticeship.DateOfBirth.GetValueOrDefault(),
                StartDate = apprenticeship.StartDate.GetValueOrDefault(),
                EndDate = apprenticeship.EndDate.GetValueOrDefault(),
                ProviderId = apprenticeship.ProviderId,
                ApprovedOn = apprenticeship.ApprovedOn,
                PaymentStatus = apprenticeship.PaymentStatus,
                LearningType = !string.IsNullOrEmpty(apprenticeship.CourseCode)
                    && courseLearningTypes.TryGetValue(apprenticeship.CourseCode, out var learningType)
                    ? learningType ?? LearningType.Apprenticeship
                    : LearningType.Apprenticeship,
                ApprenticeshipStatus = Domain.Extensions.ApprenticeshipStatusExtensions.MapApprenticeshipStatus(apprenticeship.PaymentStatus, apprenticeship.StartDate, currentDateTime),
                TotalAgreedPrice = apprenticeship.PriceHistory.Count == 0 ? null : apprenticeship.PriceHistory.GetPrice(currentDateTime.UtcNow),
                TransferSenderId = apprenticeship.TransferSenderId,
                Cost = apprenticeship.Cost,
                FreezedDate = apprenticeship.PaymentFreezeDate
            }).ToList()
        };
    }

    private IQueryable<Apprenticeship> GetApprenticeshipsQuery(GetFundingProjectionApprenticeshipsQuery query)
    {
        var apprenticeships = dbContext.Value.Apprenticeships.AsNoTracking();

        if (query.EmployerAccountId.HasValue)
        {
            apprenticeships = apprenticeships.Where(apprenticeship => apprenticeship.Cohort.EmployerAccountId == query.EmployerAccountId);
        }

        return apprenticeships.Filter(query.SearchFilters, isProvider: false);
    }

    private async Task<Dictionary<string, LearningType?>> GetCourseLearningTypes(IEnumerable<string> courseCodes, CancellationToken cancellationToken)
    {
        var distinctCourseCodes = courseCodes
            .Where(courseCode => !string.IsNullOrEmpty(courseCode))
            .Distinct()
            .ToList();

        if (distinctCourseCodes.Count == 0)
        {
            return new Dictionary<string, LearningType?>();
        }

        return await dbContext.Value.Courses
            .AsNoTracking()
            .Where(course => distinctCourseCodes.Contains(course.LarsCode))
            .ToDictionaryAsync(course => course.LarsCode, course => course.LearningType, cancellationToken);
    }
}
