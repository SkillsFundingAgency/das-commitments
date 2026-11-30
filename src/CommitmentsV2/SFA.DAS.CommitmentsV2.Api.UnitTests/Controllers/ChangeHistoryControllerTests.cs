using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.CommitmentsV2.Api.Controllers;
using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetAllChangeHistory;
using SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistory;
using SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;
using SFA.DAS.Testing.AutoFixture;

namespace SFA.DAS.CommitmentsV2.Api.UnitTests.Controllers;

public class ChangeHistoryControllerTests
{
    private Mock<IMediator> _mediator;
    private ChangeHistoryController _controller;
    private Mock<ILogger<ChangeHistoryController>> _logger;

    [SetUp]
    public void Init()
    {
        _mediator = new Mock<IMediator>();
        _logger = new Mock<ILogger<ChangeHistoryController>>();
        _controller = new ChangeHistoryController(_mediator.Object, _logger.Object);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistory_Then_ReturnValidResponse(
        GetChangeHistoryQueryResult changeHistoryresult,
        long apprenticeshipId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryQuery>(t => t.ApprenticeshipId == apprenticeshipId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryresult);

        // Act
        var result = await _controller.GetChangeHistory(apprenticeshipId) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        var jsonResult = result as OkObjectResult;
        var getChangeHistoryResponse = jsonResult?.Value as GetChangeHistoryResponse;
        getChangeHistoryResponse.ChangeHistory.Should().HaveCount(changeHistoryresult.ChangeHistory.Count);
        getChangeHistoryResponse.ChangeHistory.Should().BeEquivalentTo(changeHistoryresult.ChangeHistory);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistory_Then_ReturnEmptyResponse(long apprenticeshipId)
    {
        {
            // Arrange
            _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryQuery>(t => t.ApprenticeshipId == apprenticeshipId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetChangeHistoryQueryResult() { ChangeHistory = new List<ChangeHistory>() });

            // Act
            var result = await _controller.GetChangeHistory(apprenticeshipId) as ObjectResult;
            var model = result?.Value as GetChangeHistoryResponse;

            // Assert
            model.Should().NotBeNull();
            model.ChangeHistory.Should().BeEmpty();
        }
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_ReturnValidResponse(
       GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
       long providerId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.Is<GetAllChangeHistoryForProviderQuery>(t => t.ProviderId == providerId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        var result = await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        var jsonResult = result as OkObjectResult;
        var getAllChangeHistoryResponse = jsonResult?.Value as GetAllChangeHistoryForProviderQueryResponse;
        getAllChangeHistoryResponse.ChangeHistory.Should().HaveCount(changeHistoryQueryResult.ChangeHistory.Count);
        getAllChangeHistoryResponse.ChangeHistory.Should().BeEquivalentTo(changeHistoryQueryResult.ChangeHistory);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_ReturnEmptyResponse(long providerId)
    {
        {
            // Arrange
            _mediator.Setup(m => m.Send(It.Is<GetAllChangeHistoryForProviderQuery>(t => t.ProviderId == providerId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetAllChangeHistoryForProviderQueryResult() { ChangeHistory = new List<ChangeHistory>() });

            // Act
            var result = await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId) as ObjectResult;
            var model = result?.Value as GetAllChangeHistoryForProviderQueryResponse;
            // Assert
            model.Should().NotBeNull();
            model.ChangeHistory.Should().BeEmpty();
        }
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForEmployer_Then_ReturnValidResponse(
       GetChangeHistoryForEmployerQueryResult changeHistoryQueryResult,
       long accountId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryForEmployerQuery>(t => t.AccountId == accountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        var result = await _controller.GetChangeHistoryForEmployer(accountId, new GetChangeHistoryForEmployerRequest()) as OkObjectResult;
        // Assert
        result.Should().NotBeNull();
        var jsonResult = result as OkObjectResult;
        var getAllChangeHistoryResponse = jsonResult?.Value as GetChangeHistoryForEmployerResponse;
        getAllChangeHistoryResponse.ChangeHistory.Should().HaveCount(changeHistoryQueryResult.ChangeHistory.Count);
        getAllChangeHistoryResponse.ChangeHistory.Should().BeEquivalentTo(changeHistoryQueryResult.ChangeHistory);
        getAllChangeHistoryResponse.TotalNumberOfRecords.Should().Be(changeHistoryQueryResult.TotalChangeHistoryFound);
        getAllChangeHistoryResponse.TotalChangeHistory.Should().Be(changeHistoryQueryResult.TotalChangeHistory);
        getAllChangeHistoryResponse.PageNumber.Should().Be(changeHistoryQueryResult.PageNumber);
        getAllChangeHistoryResponse.AvailableFrom.Should().Be(changeHistoryQueryResult.AvailableFrom);
        getAllChangeHistoryResponse.ChangeHistoryFiltersValue.ProviderNames.Should().BeEquivalentTo(changeHistoryQueryResult.ProviderNames);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForEmployer_Then_MapsRequestToQuery(
        GetChangeHistoryForEmployerRequest request,
        GetChangeHistoryForEmployerQueryResult changeHistoryQueryResult,
        long accountId)
    {
        // Arrange
        GetChangeHistoryForEmployerQuery capturedQuery = null;
        _mediator.Setup(m => m.Send(It.IsAny<GetChangeHistoryForEmployerQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<GetChangeHistoryForEmployerQueryResult>, CancellationToken>((q, _) => capturedQuery = (GetChangeHistoryForEmployerQuery)q)
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        await _controller.GetChangeHistoryForEmployer(accountId, request);

        // Assert
        capturedQuery.Should().NotBeNull();
        capturedQuery.AccountId.Should().Be(accountId);
        capturedQuery.PageNumber.Should().Be(request.PageNumber);
        capturedQuery.PageItemCount.Should().Be(request.PageItemCount);
        capturedQuery.SortField.Should().Be(request.SortField);
        capturedQuery.ReverseSort.Should().Be(request.ReverseSort);
        capturedQuery.SearchFilters.SearchTerm.Should().Be(request.SearchTerm);
        capturedQuery.SearchFilters.ProviderName.Should().Be(request.SelectedProvider);
        capturedQuery.SearchFilters.Decision.Should().Be(request.SelectedDecision);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForEmployer_WithNullRequest_Then_ReturnsOk(
        GetChangeHistoryForEmployerQueryResult changeHistoryQueryResult,
        long accountId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryForEmployerQuery>(t => t.AccountId == accountId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        var result = await _controller.GetChangeHistoryForEmployer(accountId, null) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForEmployer_Then_ReturnEmptyResponse(long accountId)
    {
        {
            // Arrange
            _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryForEmployerQuery>(t => t.AccountId == accountId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetChangeHistoryForEmployerQueryResult() { ChangeHistory = new List<ChangeHistory>() });

            // Act
            var result = await _controller.GetChangeHistoryForEmployer(accountId, new GetChangeHistoryForEmployerRequest()) as ObjectResult;
            var model = result?.Value as GetChangeHistoryForEmployerResponse;
            // Assert
            model.Should().NotBeNull();
            model.ChangeHistory.Should().BeEmpty();
        }
    }
}