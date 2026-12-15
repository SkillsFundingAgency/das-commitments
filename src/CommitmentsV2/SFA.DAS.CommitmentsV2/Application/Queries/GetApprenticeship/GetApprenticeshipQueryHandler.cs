using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Data.QueryExtensions;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Application.Queries.GetApprenticeship;

public class GetApprenticeshipQueryHandler(Lazy<ProviderCommitmentsDbContext> dbContext) : IRequestHandler<GetApprenticeshipQuery, GetApprenticeshipQueryResult>
{
    public async Task<GetApprenticeshipQueryResult> Handle(GetApprenticeshipQuery request, CancellationToken cancellationToken)
    {
        var db = dbContext.Value;
        var result = await db.Apprenticeships
            .Include(x => x.FlexibleEmployment)
            .Include(x => x.PriorLearning)
            .Include(x => x.EmployerVerificationRequest)
            .GetById(request.ApprenticeshipId, apprenticeship =>
                    new GetApprenticeshipQueryResult
                    {
                        Id = apprenticeship.Id,
                        CohortId = apprenticeship.CommitmentId,
                        CourseCode = apprenticeship.CourseCode,
                        StandardUId = apprenticeship.StandardUId,
                        Version = apprenticeship.TrainingCourseVersion,
                        Option = apprenticeship.TrainingCourseOption,
                        CourseName = apprenticeship.CourseName,
                        DeliveryModel = apprenticeship.DeliveryModel,
                        EmployerAccountId = apprenticeship.Cohort.EmployerAccountId,
                        AccountLegalEntityId = apprenticeship.Cohort.AccountLegalEntityId,
                        EmployerName = apprenticeship.Cohort.AccountLegalEntity.Name,
                        ProviderId = apprenticeship.Cohort.ProviderId,
                        ProviderName = apprenticeship.Cohort.Provider.Name,
                        DateOfBirth = apprenticeship.DateOfBirth.Value,
                        FirstName = apprenticeship.FirstName,
                        LastName = apprenticeship.LastName,
                        Email = apprenticeship.Email,
                        Uln = apprenticeship.Uln,
                        StartDate = apprenticeship.StartDate,
                        ActualStartDate = apprenticeship.ActualStartDate,
                        EndDate = apprenticeship.EndDate.Value,
                        EndpointAssessorName = apprenticeship.EpaOrg.Name,
                        EmployerReference = apprenticeship.EmployerRef,
                        ProviderReference = apprenticeship.ProviderRef,
                        Status = apprenticeship.GetApprenticeshipStatus(null),
                        StopDate = apprenticeship.StopDate,
                        WithdrawnReasonCode = apprenticeship.WithdrawnReasonCode,
                        PauseDate = apprenticeship.PauseDate,
                        FreezeStatus = apprenticeship.PaymentFreezeDate.HasValue,
                        FreezePaymentsReason = apprenticeship.FreezePaymentsReason,
                        PaymentFreezeDate = apprenticeship.PaymentFreezeDate,
                        HasHadDataLockSuccess = apprenticeship.HasHadDataLockSuccess,
                        CompletionDate = apprenticeship.CompletionDate,
                        ContinuationOfId = apprenticeship.ContinuationOfId,
                        ContinuedById = apprenticeship.Continuation != null ? apprenticeship.Continuation.Id : default(long?),
                        PreviousProviderId = apprenticeship.IsContinuation
                            ? apprenticeship.PreviousApprenticeship.Cohort.ProviderId
                            : default(long?),
                        PreviousEmployerAccountId = apprenticeship.IsContinuation
                            ? apprenticeship.PreviousApprenticeship.Cohort.EmployerAccountId
                            : default(long?),
                        OriginalStartDate = apprenticeship.OriginalStartDate,
                        ApprenticeshipEmployerTypeOnApproval = apprenticeship.Cohort.ApprenticeshipEmployerTypeOnApproval,
                        MadeRedundant = apprenticeship.MadeRedundant,
                        EmailAddressConfirmedByApprentice = apprenticeship.EmailAddressConfirmed == true,
                        EmailShouldBePresent = apprenticeship.Cohort.EmployerAndProviderApprovedOn >= new DateTime(2021, 9, 10) && apprenticeship.ContinuationOfId == null,
                        ConfirmationStatus = Models.Apprenticeship.DisplayConfirmationStatus(
                            apprenticeship.Email,
                            apprenticeship.ApprenticeshipConfirmationStatus != null ? apprenticeship.ApprenticeshipConfirmationStatus.ApprenticeshipConfirmedOn : null,
                            apprenticeship.ApprenticeshipConfirmationStatus != null ? apprenticeship.ApprenticeshipConfirmationStatus.ConfirmationOverdueOn : null),
                        PledgeApplicationId = apprenticeship.Cohort.PledgeApplicationId,
                        FlexibleEmployment = apprenticeship.FlexibleEmployment,
                        RecognisePriorLearning = apprenticeship.RecognisePriorLearning,
                        ApprenticeshipPriorLearning = apprenticeship.PriorLearning,
                        TransferSenderId = apprenticeship.Cohort.TransferSenderId,
                        TrainingTotalHours = apprenticeship.TrainingTotalHours,
                        EmployerHasEditedCost = apprenticeship.EmployerHasEditedCost,
                        EmployerVerificationStatus = apprenticeship.EmployerVerificationRequest == null ? null : apprenticeship.EmployerVerificationRequest.Status,
                        EmployerVerificationNotes = apprenticeship.EmployerVerificationRequest == null ? null : apprenticeship.EmployerVerificationRequest.Notes,
                        HiringPaymentStatus = db.HiringPayments
                            .Where(hiringPayment => hiringPayment.ApprenticeshipId == apprenticeship.Id)
                            .Select(hiringPayment => (int?)hiringPayment.Status)
                            .FirstOrDefault()
                    },
                cancellationToken);

        if (result == null)
        {
            return null;
        }

        LearningType? learningType = null;
        if (!string.IsNullOrEmpty(result.CourseCode))
        {
            var course = await db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.LarsCode == result.CourseCode, cancellationToken);
            learningType = course?.LearningType;
        }

        result.LearningType = learningType ?? LearningType.Apprenticeship;
        result.HasChangeHistory = await db.LearningChangeHistory.AsNoTracking().AnyAsync(t => t.ApprenticeshipId == request.ApprenticeshipId, cancellationToken);

        result.HasUnacknowledgedInvalidIlrChanges = await db.CocApprovalItems.AsNoTracking().AnyAsync(item =>
            item.ApprenticeshipId == request.ApprenticeshipId
            && item.Status == CocApprovalItemStatus.AutoRejected
            && item.ProviderAcknowledgedAt == null, cancellationToken);

        result.HasUnacknowledgedDeclinedChanges = await db.CocApprovalItems.AsNoTracking().AnyAsync(item =>
            item.ApprenticeshipId == request.ApprenticeshipId
            && item.Status == CocApprovalItemStatus.EmployerRejected
            && item.ProviderAcknowledgedAt == null, cancellationToken);

        var pendingItem = await db.CocApprovalItems.AsNoTracking().FirstOrDefaultAsync(item =>
            item.ApprenticeshipId == request.ApprenticeshipId
            && item.Status == CocApprovalItemStatus.Pending, cancellationToken);

        if (pendingItem != null)
        {
            result.PendingApprovalRequestId = pendingItem.Id;
        }

        result.HasAutoApprovedRequests = await db.CocApprovalItems.AsNoTracking().AnyAsync(item =>
            item.ApprenticeshipId == request.ApprenticeshipId
            && item.Status == CocApprovalItemStatus.AutoApproved
            && item.EmployerAcknowledgedAt == null, cancellationToken);
        return result;
    }
}