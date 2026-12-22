using System;
using System.Collections.Generic;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.Api.Types.Responses;

public class GetFundingProjectionApprenticeshipsResponse
{
    public IEnumerable<ApprenticeshipDetailsResponse> Apprenticeships { get; set; }
    public int TotalApprenticeshipsFound { get; set; }
    public int PageNumber { get; set; }

    public class ApprenticeshipDetailsResponse
    {
        public long Id { get; set; }
        public string Uln { get; set; }
        public DateTime DateOfBirth { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public long ProviderId { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public LearningType LearningType { get; set; }
        public ApprenticeshipStatus ApprenticeshipStatus { get; set; }
        public decimal? TotalAgreedPrice { get; set; }
        public long? TransferSenderId { get; set; }
        public decimal? Cost { get; set; }
        public DateTime? FreezedDate { get; set; }
    }
}
