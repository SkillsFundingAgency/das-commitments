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

public class InstalmentEmploymentVerificationFailedEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime,
    ILogger<InstalmentEmploymentVerificationFailedEventHandler> logger)
    : IHandleMessages<InstalmentEmploymentVerificationFailed>
{
    public async Task Handle(InstalmentEmploymentVerificationFailed message, IMessageHandlerContext context)
    {
        var status = message.InstalmentNumber switch
        {
            1 => HiringPaymentStatus.FirstInstalmentEmploymentVerificationFailed,
            2 => HiringPaymentStatus.SecondInstalmentEmploymentVerificationFailed,
            _ => throw new DomainException(nameof(message.InstalmentNumber), $"Unsupported instalment number {message.InstalmentNumber} for apprenticeship {message.ApprenticeshipId}.")
        };

        var db = dbContext.Value;

        var apprenticeship = await db.Apprenticeships.FindAsync(message.ApprenticeshipId);
        if (apprenticeship == null)
        {
            throw new DomainException(nameof(apprenticeship), $"Apprenticeship with Id {message.ApprenticeshipId} not found.");
        }

        var hiringPayment = await db.HiringPayments.FindAsync(message.ApprenticeshipId);
        if (hiringPayment == null)
        {
            throw new DomainException(nameof(hiringPayment), $"Hiring payment for apprenticeship {message.ApprenticeshipId} not found.");
        }

        hiringPayment.Status = status;
        hiringPayment.Updated = currentDateTime.UtcNow;

        logger.LogInformation("Instalment {InstalmentNumber} employment verification failed for apprenticeship {ApprenticeshipId}", message.InstalmentNumber, message.ApprenticeshipId);
    }
}
