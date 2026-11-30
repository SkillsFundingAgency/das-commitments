using Microsoft.AspNetCore.Authorization;
using SFA.DAS.CommitmentsV2.Api.Extensions;
using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetAllChangeHistory;
using SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistory;
using SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;

namespace SFA.DAS.CommitmentsV2.Api.Controllers;

[Authorize]
[Route("api/change-history")]
[ApiController]
public class ChangeHistoryController(IMediator mediator, ILogger<ChangeHistoryController> logger) : ControllerBase
{
    [Authorize]
    [HttpGet]
    [Route("{ApprenticeshipId:long}")]
    public async Task<IActionResult> GetChangeHistory(long apprenticeshipId)
    {
        logger.LogInformation("Received request to get change history for apprenticeship with id {ApprenticeshipId}", apprenticeshipId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState.CreateErrorResponse());
        }

        var result = await mediator.Send(new GetChangeHistoryQuery
        {
            ApprenticeshipId = apprenticeshipId
        });

        logger.LogInformation("Successfully retrieved change history for apprenticeship with id {ApprenticeshipId}", apprenticeshipId);

        return Ok(new GetChangeHistoryResponse { ChangeHistory = result.ChangeHistory });
    }

    [Authorize]
    [HttpGet]
    [Route("{providerId:long}/Get-all-change-history")]
    public async Task<IActionResult> GetChangeHistoryForAllLearnersOfProvider(long providerId, int pageNumber = 1, int pageSize = 50)
    {
        logger.LogInformation("Received request to get change history for all learners of provider with id {ProviderId}", providerId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState.CreateErrorResponse());
        }

        var result = await mediator.Send(new GetAllChangeHistoryForProviderQuery
        {
            ProviderId = providerId,
            PageNumber = pageNumber,
            PageSize = pageSize
        });

        logger.LogInformation("Successfully retrieved change history for all learners of provider with id {ProviderId}", providerId);

        return Ok(new GetAllChangeHistoryForProviderQueryResponse { ChangeHistory = result.ChangeHistory, TotalCount = result.TotalCount, AvailableFrom = result.AvailableFrom });
    }

    [Authorize]
    [HttpGet]
    [Route("employer/{accountId:long}/change-history")]
    public async Task<IActionResult> GetChangeHistoryForEmployer(long accountId, [FromQuery] GetChangeHistoryForEmployerRequest request)
    {
        logger.LogInformation("Received request to get change history for all learners of employer with id {accountId}", accountId);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState.CreateErrorResponse());
        }

        request ??= new GetChangeHistoryForEmployerRequest();

        var filterValues = new ChangeHistorySearchFilters
        {
            SearchTerm = request.SearchTerm,
            ProviderName = request.SelectedProvider,
            Decision = request.SelectedDecision
        };

        var result = await mediator.Send(new GetChangeHistoryForEmployerQuery
        {
            AccountId = accountId,
            PageNumber = request.PageNumber,
            PageItemCount = request.PageItemCount,
            SortField = request.SortField,
            ReverseSort = request.ReverseSort,
            SearchFilters = filterValues
        });

        logger.LogInformation("Successfully retrieved change history for all learners of employer with id {AccountId}", accountId);

        return Ok(new GetChangeHistoryForEmployerResponse
        {
            ChangeHistory = result.ChangeHistory,
            TotalNumberOfRecords = result.TotalChangeHistoryFound,
            TotalChangeHistory = result.TotalChangeHistory,
            PageNumber = result.PageNumber,
            AvailableFrom = result.AvailableFrom,
            ChangeHistoryFiltersValue = new ChangeHistoryFiltersValue { ProviderNames = result.ProviderNames }
        });
    }
}