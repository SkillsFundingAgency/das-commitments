using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Domain.Exceptions;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Payments.External.Messages.Events.HiringGrant;

namespace SFA.DAS.CommitmentsV2.ExternalHandlers.EventHandlers;

public class InstalmentEmploymentVerificationCompletedEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime,
    ILogger<InstalmentEmploymentVerificationCompletedEventHandler> logger)
    : IHandleMessages<InstalmentEmploymentVerificationCompleted>
{
    public async Task Handle(InstalmentEmploymentVerificationCompleted message, IMessageHandlerContext context)
    {
        var hiringPayment = await dbContext.Value.HiringPayments.FindAsync(message.ApprenticeshipId);
        if (hiringPayment == null)
        {
            throw new DomainException(nameof(hiringPayment), $"Hiring payment for apprenticeship with Id {message.ApprenticeshipId} not found.");
        }

        hiringPayment.Status = (message.InstalmentNumber, message.Employed) switch
        {
            (1, true) => HiringPaymentStatus.EligibleForFirstPayment,
            (1, false) => HiringPaymentStatus.IneligibleForFirstPayment,
            (2, true) => HiringPaymentStatus.EligibleForSecondPayment,
            (2, false) => HiringPaymentStatus.IneligibleForSecondPayment,
            _ => throw new DomainException(nameof(message.InstalmentNumber),
                $"Invalid instalment number {message.InstalmentNumber} for apprenticeship with Id {message.ApprenticeshipId}.")
        };
        hiringPayment.Updated = currentDateTime.UtcNow;

        logger.LogInformation("Completed employment verification for instalment {InstalmentNumber} of apprenticeship {ApprenticeshipId} with status {HiringPaymentStatus}",
            message.InstalmentNumber, message.ApprenticeshipId, hiringPayment.Status);
    }
}
