using SFA.DAS.CommitmentsV2.Application.Queries.GetApprenticeships;
using SFA.DAS.CommitmentsV2.Domain.Extensions;
using SFA.DAS.CommitmentsV2.Extensions;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;

namespace SFA.DAS.CommitmentsV2.Mapping.Apprenticeships;

public class ApprenticeshipToApprenticeshipDetailsMapper(ICurrentDateTime currentDateTime) : IMapper<Apprenticeship,
    GetApprenticeshipsQueryResult.ApprenticeshipDetails>
{
    public Task<GetApprenticeshipsQueryResult.ApprenticeshipDetails> Map(Apprenticeship source)
    {
        if (source.PriceHistory == null || source.PriceHistory.Count == 0)
        {
            throw new NullReferenceException($"There are no price history records for the apprenticeship Id: {source.Id}");
        }

        return Task.FromResult(new GetApprenticeshipsQueryResult.ApprenticeshipDetails
        {
            Id = source.Id,
            FirstName = source.FirstName,
            LastName = source.LastName,
            Email = source.Email,
            CourseName = source.CourseName,
            DeliveryModel = source.DeliveryModel ?? Types.DeliveryModel.Regular,
            EmployerName = source.Cohort.AccountLegalEntity.Name,
            ProviderName = source.Cohort.Provider.Name,
            StartDate = source.StartDate.GetValueOrDefault(),
            EndDate = source.EndDate.GetValueOrDefault(),
            PauseDate = source.PauseDate.GetValueOrDefault(),
            StopDate = source.StopDate,
            AgreedOn = source.AgreedOn ?? source.Cohort.EmployerAndProviderApprovedOn,
            EmployerRef = source.EmployerRef,
            ProviderRef = source.ProviderRef,
            CohortReference = source.Cohort.Reference,
            DateOfBirth = source.DateOfBirth.GetValueOrDefault(),
            PaymentStatus = source.PaymentStatus,
            ApprenticeshipStatus = source.MapApprenticeshipStatus(currentDateTime),
            TotalAgreedPrice = source.PriceHistory.GetPrice(currentDateTime.UtcNow),
            Uln = source.Uln,
            Alerts = source.MapAlerts(),
            IlrWithdrawalReverted = !source.IsProviderSearch && source.IlrWithdrawalReverted,
            PendingApprovalRequestId = source.CocApprovalItems?.FirstOrDefault(item => item.Status == CocApprovalItemStatus.Pending)?.Id,
            AccountLegalEntityId = source.Cohort.AccountLegalEntityId,
            ProviderId = source.Cohort.ProviderId,
            ConfirmationStatus = Apprenticeship.DisplayConfirmationStatus(
                source.Email,
                source.ApprenticeshipConfirmationStatus?.ApprenticeshipConfirmedOn,
                source.ApprenticeshipConfirmationStatus?.ConfirmationOverdueOn),
            TransferSenderId = source.Cohort.TransferSenderId,
            HasHadDataLockSuccess = source.HasHadDataLockSuccess,
            CourseCode = source.CourseCode,
            Cost = source.Cost,
            PledgeApplicationId = source.Cohort.PledgeApplicationId,
            ActualStartDate = source.ActualStartDate,
            EmployerHasEditedCost = source.EmployerHasEditedCost,
            TrainingCourseVersion = source.TrainingCourseVersion,
            EmployerVerificationStatus = source.EmployerVerificationRequest?.Status,
            EmployerVerificationNotes = source.EmployerVerificationRequest?.Notes,
            FreezedDate = source.PaymentFreezeDate
        });
    }
}
