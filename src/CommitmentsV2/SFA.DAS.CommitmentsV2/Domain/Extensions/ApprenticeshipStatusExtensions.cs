using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Domain.Extensions;

public static class ApprenticeshipStatusExtensions
{
    public static ApprenticeshipStatus MapApprenticeshipStatus(this Apprenticeship source, ICurrentDateTime currentDateTime)
    {
        return MapApprenticeshipStatus(source.PaymentStatus, source.StartDate, currentDateTime);
    }

    public static ApprenticeshipStatus MapApprenticeshipStatus(PaymentStatus paymentStatus, DateTime? startDate, ICurrentDateTime currentDateTime)
    {
        var now = new DateTime(currentDateTime.UtcNow.Year, currentDateTime.UtcNow.Month, 1);
        var waitingToStart = startDate.HasValue && startDate.Value > now;

        switch (paymentStatus)
        {               
            case PaymentStatus.Active:
                return waitingToStart ? ApprenticeshipStatus.WaitingToStart : ApprenticeshipStatus.Live;
            case PaymentStatus.Paused:
                return ApprenticeshipStatus.Paused;
            case PaymentStatus.Withdrawn:
                return ApprenticeshipStatus.Stopped;
            case PaymentStatus.Completed:
                return ApprenticeshipStatus.Completed;
            default:
                return ApprenticeshipStatus.Unknown;
        }
    }
}