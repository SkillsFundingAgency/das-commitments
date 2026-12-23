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

public class PreEmploymentVerificationFailedEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime,
    ILogger<PreEmploymentVerificationFailedEventHandler> logger)
    : IHandleMessages<PreEmploymentVerificationFailed>
{
    public async Task Handle(PreEmploymentVerificationFailed message, IMessageHandlerContext context)
    {
        var hiringPayment = await dbContext.Value.HiringPayments.FindAsync(message.ApprenticeshipId);

        if (hiringPayment == null)
        {
            throw new DomainException(nameof(hiringPayment), $"HiringPayment for apprenticeship Id {message.ApprenticeshipId} not found.");
        }

        hiringPayment.Status = HiringPaymentStatus.PreEmploymentVerificationFailed;
        hiringPayment.Updated = currentDateTime.UtcNow;

        logger.LogInformation("Pre-employment verification failed for apprenticeship {ApprenticeshipId}", message.ApprenticeshipId);
    }
}