using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.CommitmentsV2.Configuration;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Data.Extensions;
using SFA.DAS.CommitmentsV2.Domain.Exceptions;
using SFA.DAS.CommitmentsV2.Domain.Extensions;
using SFA.DAS.CommitmentsV2.Domain.Interfaces;
using SFA.DAS.CommitmentsV2.ExternalHandlers.Services.Interface;
using SFA.DAS.CommitmentsV2.Messages.Commands;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Extensions;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Learning.Types;

namespace SFA.DAS.CommitmentsV2.ExternalHandlers.EventHandlers;

public class LearningWithdrawalRevertedEventHandler(
    Lazy<ProviderCommitmentsDbContext> dbContext,
    ICurrentDateTime currentDate,
    IOverlapCheckService overlapCheckService,
    CommitmentsV2Configuration configuration,
    ILogger<LearningWithdrawalRevertedEventHandler> logger,
    IWithDrawalNotificationToEmployerService notificationService)
    : IHandleMessages<LearningWithdrawalRevertedEvent>
{
    public async Task Handle(LearningWithdrawalRevertedEvent message, IMessageHandlerContext context)
    {
        var apprenticeshipId = message.ApprovalsApprenticeshipId;
        if (!configuration.LearningWithdrawalsIsActive)
        {
            logger.LogInformation("ILR withdrawals are disabled. Ignoring withdrawal reversal for apprenticeship {ApprenticeshipId}", apprenticeshipId);
            return;
        }

        var db = dbContext.Value;
        var apprenticeship = await db.GetApprenticeshipAggregate(apprenticeshipId, default);
        var previousStatus = apprenticeship.MapApprenticeshipStatus(currentDate);

        if (!apprenticeship.StopDate.HasValue)
        {
            logger.LogInformation("Apprenticeship {ApprenticeshipId} has no stop date. Current status is {Status}", apprenticeshipId, previousStatus);
            return;
        }

        if (!apprenticeship.WithdrawnReasonCode.HasValue)
        {
            logger.LogInformation("Apprenticeship {ApprenticeshipId} was stopped outside the ILR. Ignoring withdrawal reversal", apprenticeshipId);
            return;
        }

        if (await db.Set<ApprenticeshipBase>().AnyAsync(record => record.ContinuationOfId == apprenticeshipId))
        {
            logger.LogInformation("Apprenticeship {ApprenticeshipId} has a continuation. Ignoring withdrawal reversal", apprenticeshipId);
            return;
        }

        var appliedDate = currentDate.UtcNow;
        if (await HasOverlap(apprenticeship))
        {
            await StoreHistory(context, message, appliedDate, LearningChangeType.Rejected,
                "ILR withdrawal reversal was not applied because of a ULN overlap");
            return;
        }

        apprenticeship.RevertIlrWithdrawal();
        var restoredStatus = apprenticeship.MapApprenticeshipStatus(currentDate);
        var description = previousStatus == restoredStatus
            ? $"ILR withdrawal reversed, status remains {restoredStatus.GetDescription()}"
            : $"Status change from {previousStatus.GetDescription()} to {restoredStatus.GetDescription()}";

        await StoreHistory(context, message, appliedDate, LearningChangeType.AutoApproved, description);
        await notificationService.SendWithdrawalReversalNotificationToEmployer(apprenticeshipId, context);
    }

    private async Task<bool> HasOverlap(Apprenticeship apprenticeship)
    {
        if (string.IsNullOrWhiteSpace(apprenticeship.Uln))
        {
            return false;
        }

        if (apprenticeship.StartDate is not { } startDate || apprenticeship.EndDate is not { } endDate)
        {
            throw new DomainException(nameof(apprenticeship.EndDate), $"Apprenticeship {apprenticeship.Id} must have planned training dates to reverse an ILR withdrawal.");
        }

        if (apprenticeship.CompletionDate is { } completionDate && completionDate < endDate)
        {
            endDate = completionDate;
        }

        var result = await overlapCheckService.CheckForOverlaps(apprenticeship.Uln, startDate.To(endDate), apprenticeship.Id, default);
        return result.HasOverlaps;
    }

    private static Task StoreHistory(IMessageHandlerContext context, LearningWithdrawalRevertedEvent message, DateTime appliedDate,
        LearningChangeType changeType, string description)
    {
        return context.Send(new StoreLearningHistoryCommand
        {
            ApprenticeshipId = message.ApprovalsApprenticeshipId,
            LearningKey = message.LearningKey,
            Source = LearningSourceType.ILRStatusChange,
            ChangeType = changeType,
            AppliedDate = appliedDate,
            Description = description
        });
    }
}
