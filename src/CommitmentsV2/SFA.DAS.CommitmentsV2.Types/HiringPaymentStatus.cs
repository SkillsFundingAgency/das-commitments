namespace SFA.DAS.CommitmentsV2.Types;

public enum HiringPaymentStatus :short
{
    PreEmploymentVerificationInProgress = 1,
    PassedPreEmploymentCheck = 2,
    FailedPreEmploymentCheck = 3,
    EligibleForFirstPayment = 4,
    IneligibleForFirstPayment = 5,
    EligibleForSecondPayment = 6,
    IneligibleForSecondPayment = 7,
    PreEmploymentVerificationFailed = 8,
    FirstInstalmentEmploymentVerificationFailed = 9,
    SecondInstalmentEmploymentVerificationFailed = 10,
    CheckingEligibilityForSecondPayment = 11
}