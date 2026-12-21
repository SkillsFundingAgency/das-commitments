namespace SFA.DAS.CommitmentsV2.Domain.Interfaces;

public interface ICocManualApprovalsService
{
    bool IsFieldLockedForLearner(string fieldName, bool? onServicePayments);
}