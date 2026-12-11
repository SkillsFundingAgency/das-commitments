using System;

namespace SFA.DAS.Payments.External.Messages.Events.HiringGrant;

// Replace with SFA.DAS.Payments.External.Messages.Events when the package is published.
public class InstalmentEmploymentVerificationFailed
{
    public Guid EventId { get; set; }
    public long? UKPRN { get; set; }
    public long? ULN { get; set; }
    public long? EmployerAccountIdentifier { get; set; }
    public long ApprenticeshipId { get; set; }
    public int FailureId { get; set; }
    public DateTime FailureTime { get; set; }
    public Guid EVSCorrelationId { get; set; }
    public int InstalmentNumber { get; set; }
}