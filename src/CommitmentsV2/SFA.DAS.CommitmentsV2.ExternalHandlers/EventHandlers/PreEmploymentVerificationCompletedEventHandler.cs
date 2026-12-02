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

public class PreEmploymentVerificationCompletedEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDateTime,
    ILogger<PreEmploymentVerificationCompletedEventHandler> logger)
    : IHandleMessages<PreEmploymentVerificationCompleted>
{
    public async Task Handle(PreEmploymentVerificationCompleted message, IMessageHandlerContext context)
    {
        var hiringPayment = await dbContext.Value.HiringPayments.FindAsync(message.ApprenticeshipId);
        if (hiringPayment == null)
        {
            throw new DomainException(nameof(hiringPayment), $"Hiring payment for apprenticeship with Id {message.ApprenticeshipId} not found.");
        }

        hiringPayment.Status = message.NotEmployed
            ? HiringPaymentStatus.PassedPreEmploymentCheck
            : HiringPaymentStatus.FailedPreEmploymentCheck;
        hiringPayment.Updated = currentDateTime.UtcNow;

        logger.LogInformation("Completed pre-employment verification for apprenticeship {ApprenticeshipId} with status {HiringPaymentStatus}",
            message.ApprenticeshipId, hiringPayment.Status);
    }
}
