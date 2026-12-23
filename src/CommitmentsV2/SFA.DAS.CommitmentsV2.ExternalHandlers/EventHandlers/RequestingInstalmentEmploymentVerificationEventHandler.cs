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

public class RequestingInstalmentEmploymentVerificationEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime,
    ILogger<RequestingInstalmentEmploymentVerificationEventHandler> logger)
    : IHandleMessages<RequestingInstalmentEmploymentVerification>
{
    public async Task Handle(RequestingInstalmentEmploymentVerification message, IMessageHandlerContext context)
    {
        var db = dbContext.Value;
        var hiringPayment = await db.HiringPayments.FindAsync(message.ApprenticeshipId);
        if (hiringPayment == null)
        {
            throw new DomainException(nameof(hiringPayment), $"Hiring payment for apprenticeship {message.ApprenticeshipId} not found.");
        }

        switch (message.InstalmentNumber)
        {
            case 1:
                logger.LogInformation("Employment verification requested for first instalment of apprenticeship {ApprenticeshipId}; leaving hiring payment status unchanged", message.ApprenticeshipId);
                return;
            case 2:
                hiringPayment.Status = HiringPaymentStatus.CheckingEligibilityForSecondPayment;
                hiringPayment.Updated = currentDateTime.UtcNow;
                logger.LogInformation("Employment verification requested for second instalment of apprenticeship {ApprenticeshipId}", message.ApprenticeshipId);
                return;
            default:
                throw new DomainException(nameof(message.InstalmentNumber), $"Unsupported instalment number {message.InstalmentNumber} for apprenticeship {message.ApprenticeshipId}.");
        }
    }
}
