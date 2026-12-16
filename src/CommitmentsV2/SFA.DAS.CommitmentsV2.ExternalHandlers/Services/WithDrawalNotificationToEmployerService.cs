using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NServiceBus;
using SFA.DAS.CommitmentsV2.Configuration;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.ExternalHandlers.Services.Interface;
using SFA.DAS.CommitmentsV2.Messages.Commands;
using SFA.DAS.Encoding;

namespace SFA.DAS.CommitmentsV2.ExternalHandlers.Services;

public class WithDrawalNotificationToEmployerService(Lazy<ProviderCommitmentsDbContext> dbContext,
         IEncodingService encodingService,
         CommitmentsV2Configuration commitmentsV2Configuration,
         ILogger<WithDrawalNotificationToEmployerService> logger) : IWithDrawalNotificationToEmployerService
{
    public Task SendWithdrawalNotificationToEmployer(long apprenticeshipId, IMessageHandlerContext context)
        => SendNotificationToEmployer(apprenticeshipId, "LearnerWithdrawalNotificationToEmployer", context);

    public Task SendWithdrawalReversalNotificationToEmployer(long apprenticeshipId, IMessageHandlerContext context)
        => SendNotificationToEmployer(apprenticeshipId, "LearnerWithdrawalReversedNotificationToEmployer", context);

    private async Task SendNotificationToEmployer(long apprenticeshipId, string template, IMessageHandlerContext context)
    {
        var apprenticeshipDetails = await dbContext.Value.
                                       Apprenticeships.AsNoTracking().Where(t => t.Id == apprenticeshipId).
                                       Select(
                                           x => new
                                           {
                                               x.Id,
                                               x.CourseName,
                                               x.FirstName, x.LastName,
                                               Cohort = new
                                               {
                                                   x.Cohort.EmployerAccountId,
                                                   AccountLegalEntity = new
                                                   {
                                                       x.Cohort.AccountLegalEntity.Name
                                                   },
                                                   Provider = new
                                                   {
                                                       x.Cohort.Provider.Name
                                                   }
                                               }
                                           }).SingleOrDefaultAsync();

        if (apprenticeshipDetails is null)
        {
            logger.LogInformation("Apprenticeship details not found for apprenticeship id {apprenticeshipId}", apprenticeshipId);
            return;
        }

        var employerEncodedAccountId = encodingService.Encode(apprenticeshipDetails.Cohort.EmployerAccountId, EncodingType.AccountId);
        var sendEmailToEmployerCommand = new SendEmailToEmployerCommand(apprenticeshipDetails.Cohort.EmployerAccountId,
         template, new Dictionary<string, string>
         {
                {"employer_name", apprenticeshipDetails.Cohort.AccountLegalEntity.Name},
                {"course_name", apprenticeshipDetails.CourseName},
                {"provider_name", apprenticeshipDetails.Cohort.Provider.Name},
                {"learner_name", $"{apprenticeshipDetails.FirstName} {apprenticeshipDetails.LastName}" },
                {"url", $"{commitmentsV2Configuration.EmployerCommitmentsBaseUrl}{employerEncodedAccountId}/apprentices" }
         });

        await context.Send(sendEmailToEmployerCommand);
        logger.LogInformation("Queued employer notification {Template} for apprenticeship {ApprenticeshipId}", template, apprenticeshipId);
    }
}