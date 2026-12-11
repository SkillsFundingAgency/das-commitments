using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.CommitmentsV2.Api.Controllers;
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
        var result = await _controller.GetChangeHistoryForEmployer(accountId) as OkObjectResult;
        // Assert
        result.Should().NotBeNull();
        var jsonResult = result as OkObjectResult;
        var getAllChangeHistoryResponse = jsonResult?.Value as GetChangeHistoryForEmployerResponse;
        getAllChangeHistoryResponse.ChangeHistory.Should().HaveCount(changeHistoryQueryResult.ChangeHistory.Count);
        getAllChangeHistoryResponse.ChangeHistory.Should().BeEquivalentTo(changeHistoryQueryResult.ChangeHistory);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForEmployer_Then_ReturnEmptyResponse(long accountId)
    {
        {
            // Arrange
            _mediator.Setup(m => m.Send(It.Is<GetChangeHistoryForEmployerQuery>(t => t.AccountId == accountId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new GetChangeHistoryForEmployerQueryResult() { ChangeHistory = new List<ChangeHistory>() });

            // Act
            var result = await _controller.GetChangeHistoryForEmployer(accountId) as ObjectResult;
            var model = result?.Value as GetChangeHistoryForEmployerResponse;
            // Assert
            model.Should().NotBeNull();
            model.ChangeHistory.Should().BeEmpty();
        }
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_MapsFiltersToQuery(
        GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
        long providerId,
        int pageNumber,
        int pageSize,
        long byAccountId,
        byte byChangeType,
        string searchTerm)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId, pageNumber, pageSize, byAccountId, byChangeType, searchTerm);

        // Assert
        _mediator.Verify(m => m.Send(It.Is<GetAllChangeHistoryForProviderQuery>(q =>
            q.ProviderId == providerId &&
            q.PageNumber == pageNumber &&
            q.PageSize == pageSize &&
            q.ByAccountId == byAccountId &&
            q.ByChangeType == byChangeType &&
            q.SearchTerm == searchTerm), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_UsesDefaultsWhenNoFiltersProvided(
        GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
        long providerId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId);

        // Assert
        _mediator.Verify(m => m.Send(It.Is<GetAllChangeHistoryForProviderQuery>(q =>
            q.ProviderId == providerId &&
            q.PageNumber == 1 &&
            q.PageSize == 50 &&
            q.ByAccountId == null &&
            q.ByChangeType == null &&
            q.SearchTerm == null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_ReturnsTotalCountAndAvailableFrom(
        GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
        long providerId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        var result = await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId) as OkObjectResult;

        // Assert
        var response = result?.Value as GetAllChangeHistoryForProviderQueryResponse;
        response.Should().NotBeNull();
        response.TotalCount.Should().Be(changeHistoryQueryResult.TotalCount);
        response.AvailableFrom.Should().Be(changeHistoryQueryResult.AvailableFrom);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_ReturnsEmployersToFilterBy(
        GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
        long providerId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        var result = await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId) as OkObjectResult;

        // Assert
        var response = result?.Value as GetAllChangeHistoryForProviderQueryResponse;
        response.Should().NotBeNull();
        response.EmployersToFilterBy.Should().BeEquivalentTo(changeHistoryQueryResult.EmployersToFilterBy);
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_ReturnsEmptyEmployersToFilterByWhenNoneExist(
        long providerId)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetAllChangeHistoryForProviderQueryResult { EmployersToFilterBy = new List<EmployerFilter>() });

        // Act
        var result = await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId) as OkObjectResult;

        // Assert
        var response = result?.Value as GetAllChangeHistoryForProviderQueryResponse;
        response.Should().NotBeNull();
        response.EmployersToFilterBy.Should().BeEmpty();
    }

    [Test, MoqAutoData]
    public async Task GetChangeHistoryForAllLearners_ForGivenProvider_Then_LogsRequestWithFilters(
        GetAllChangeHistoryForProviderQueryResult changeHistoryQueryResult,
        long providerId,
        long byAccountId,
        byte byChangeType)
    {
        // Arrange
        _mediator.Setup(m => m.Send(It.IsAny<GetAllChangeHistoryForProviderQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(changeHistoryQueryResult);

        // Act
        await _controller.GetChangeHistoryForAllLearnersOfProvider(providerId, byAccountId: byAccountId, byChangeType: byChangeType);

        // Assert
        _logger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => v.ToString().Contains("Received request to get change history for learners of provider")),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }
}