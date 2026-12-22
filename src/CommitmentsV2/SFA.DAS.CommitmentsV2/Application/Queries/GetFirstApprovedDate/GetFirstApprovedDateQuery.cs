namespace SFA.DAS.CommitmentsV2.Application.Queries.GetFirstApprovedDate;

public record GetFirstApprovedDateQuery(long AccountId, long ProviderId) : IRequest<GetFirstApprovedDateQueryResult>;
