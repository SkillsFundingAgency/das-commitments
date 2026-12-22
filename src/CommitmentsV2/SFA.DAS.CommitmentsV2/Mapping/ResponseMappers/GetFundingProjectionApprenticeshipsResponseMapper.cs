using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetFundingProjectionApprenticeships;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using ApprenticeshipDetailsResponse = SFA.DAS.CommitmentsV2.Api.Types.Responses.GetFundingProjectionApprenticeshipsResponse.ApprenticeshipDetailsResponse;

namespace SFA.DAS.CommitmentsV2.Mapping.ResponseMappers;

public class GetFundingProjectionApprenticeshipsResponseMapper : IMapper<GetFundingProjectionApprenticeshipsQueryResult, GetFundingProjectionApprenticeshipsResponse>
{
    public Task<GetFundingProjectionApprenticeshipsResponse> Map(GetFundingProjectionApprenticeshipsQueryResult source)
    {
        return Task.FromResult(new GetFundingProjectionApprenticeshipsResponse
        {
            TotalApprenticeshipsFound = source.TotalApprenticeshipsFound,
            PageNumber = source.PageNumber,
            Apprenticeships = source.Apprenticeships.Select(MapApprenticeship)
        });
    }

    private static ApprenticeshipDetailsResponse MapApprenticeship(GetFundingProjectionApprenticeshipsQueryResult.ApprenticeshipDetails source)
    {
        return new ApprenticeshipDetailsResponse
        {
            Id = source.Id,
            Uln = source.Uln,
            DateOfBirth = source.DateOfBirth,
            StartDate = source.StartDate,
            EndDate = source.EndDate,
            ProviderId = source.ProviderId,
            ApprovedOn = source.ApprovedOn,
            PaymentStatus = source.PaymentStatus,
            LearningType = source.LearningType,
            ApprenticeshipStatus = source.ApprenticeshipStatus,
            TotalAgreedPrice = source.TotalAgreedPrice,
            TransferSenderId = source.TransferSenderId,
            Cost = source.Cost,
            FreezedDate = source.FreezedDate
        };
    }
}
