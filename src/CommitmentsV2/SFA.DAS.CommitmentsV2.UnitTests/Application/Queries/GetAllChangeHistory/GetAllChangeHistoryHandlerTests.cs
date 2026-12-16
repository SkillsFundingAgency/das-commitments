using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetAllChangeHistory;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;

namespace SFA.DAS.CommitmentsV2.UnitTests.Application.Queries.GetAllChangeHistory;

public class GetAllChangeHistoryHandlerTests
{
    [Test]
    public async Task Handle_WithProviderId_ShouldReturnAllChangeHistory()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery() { ProviderId = fixtures.ProviderId });

        response.ChangeHistory.Should().NotBeNull();
        response.ChangeHistory.Count.Should().Be(fixtures.SeedChangeHistory.Count);
        response.ChangeHistory.Should().BeEquivalentTo(fixtures.SeedChangeHistory.Select(x => new ChangeHistory
        {
            Id = x.Id,
            ApprenticeshipId = x.ApprenticeshipId,
            ChangeType = x.ChangeType,
            AppliedDate = x.AppliedDate,
            LearnerName = x.LearnerName,
            Description = x.Description,
            Created = x.Created,
            EmployerName = x.EmployerName,
        }));
    }

    [Test]
    public async Task Handle_WithNoMatchingProviderId_ShouldReturnEmptyChangeHistory()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().GenerateChangeHistoryWithProviderId(0);

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery() { ProviderId = fixtures.ProviderId });
        response.ChangeHistory.Should().BeEmpty();
    }

    [Test]
    public async Task Handle_WithPaging_ShouldReturnRequestedPageNewestFirst()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().SetSequentialCreatedDates();

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, PageNumber = 2, PageSize = 2 });

        response.ChangeHistory.Should().HaveCount(1);
        response.ChangeHistory.Single().Id.Should().Be(fixtures.SeedChangeHistory[0].Id);
        response.TotalCount.Should().Be(3);
    }

    [Test]
    public async Task Handle_WithPageBeyondLastPage_ShouldReturnEmptyPageWithTotalCount()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().SetSequentialCreatedDates();

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, PageNumber = 5, PageSize = 2 });

        response.ChangeHistory.Should().BeEmpty();
        response.TotalCount.Should().Be(3);
    }

    [Test]
    public async Task Handle_WithPaging_ShouldReturnAvailableFromAsEarliestChangeAcrossAllPages()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().SetSequentialCreatedDates();

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, PageNumber = 1, PageSize = 1 });

        response.ChangeHistory.Should().HaveCount(1);
        response.AvailableFrom.Should().Be(fixtures.SeedChangeHistory.Min(x => x.Created));
    }

    [Test]
    public async Task Handle_WithNoMatchingProviderId_ShouldReturnZeroTotalCountAndNullAvailableFrom()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().GenerateChangeHistoryWithProviderId(0);

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.TotalCount.Should().Be(0);
        response.AvailableFrom.Should().BeNull();
    }

    [Test]
    public async Task Handle_WithProviderId_ShouldReturnOneEmployerFilterPerAccount()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[1].AccountId = 1;
        fixtures.SeedChangeHistory[2].AccountId = 2;
        fixtures.SetAccountName(1, "Alpha");
        fixtures.SetAccountName(2, "Beta");
        fixtures.SeedChangeHistory.ForEach(x => x.UKPRN = fixtures.ProviderId);

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.EmployersToFilterBy.Should().BeEquivalentTo(new List<EmployerFilter>
        {
            new() { AccountId = 1, EmployerName = "Alpha" },
            new() { AccountId = 2, EmployerName = "Beta" }
        });
    }

    [Test]
    public async Task Handle_WithAccountName_ShouldUseAccountNameForEmployerFilter()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[0].EmployerName = "Acme";
        fixtures.SeedChangeHistory[1].AccountId = 1;
        fixtures.SeedChangeHistory[1].EmployerName = "Zeta";
        fixtures.SeedChangeHistory[2].AccountId = 1;
        fixtures.SeedChangeHistory[2].EmployerName = "Beta";
        fixtures.SetAccountName(1, "Zeta Ltd");

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.EmployersToFilterBy.Should().ContainSingle()
            .Which.EmployerName.Should().Be("Zeta Ltd");
    }

    [Test]
    public async Task Handle_WithProviderId_ShouldOrderEmployersToFilterByEmployerName()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[1].AccountId = 2;
        fixtures.SeedChangeHistory[2].AccountId = 3;
        fixtures.SetAccountName(1, "Zulu");
        fixtures.SetAccountName(2, "Alpha");
        fixtures.SetAccountName(3, "Mike");

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.EmployersToFilterBy.Select(x => x.EmployerName).Should().Equal("Alpha", "Mike", "Zulu");
    }

    [Test]
    public async Task Handle_WithProviderId_ShouldExcludeEmployersOfOtherProviders()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[0].EmployerName = "Alpha";
        fixtures.SeedChangeHistory[1].AccountId = 1;
        fixtures.SeedChangeHistory[1].EmployerName = "Alpha";
        fixtures.SeedChangeHistory[2].AccountId = 2;
        fixtures.SeedChangeHistory[2].EmployerName = "Beta";
        fixtures.SeedChangeHistory[2].UKPRN = fixtures.ProviderId + 1;

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.EmployersToFilterBy.Should().ContainSingle()
            .Which.AccountId.Should().Be(1);
    }

    [Test]
    public async Task Handle_WithPaging_ShouldReturnAllEmployersToFilterByRegardlessOfPage()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[1].AccountId = 2;
        fixtures.SeedChangeHistory[2].AccountId = 3;

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, PageNumber = 2, PageSize = 1 });

        response.ChangeHistory.Should().HaveCount(1);
        response.EmployersToFilterBy.Should().HaveCount(3);
    }

    [Test]
    public async Task Handle_WithNoMatchingProviderId_ShouldReturnEmptyEmployersToFilterBy()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture().GenerateChangeHistoryWithProviderId(0);

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId });

        response.EmployersToFilterBy.Should().BeEmpty();
    }

    [Test]
    public async Task Handle_WithByAccountId_ShouldReturnOnlyChangeHistoryForThatAccount()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[1].AccountId = 1;
        fixtures.SeedChangeHistory[2].AccountId = 2;

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, ByAccountId = 1 });

        response.ChangeHistory.Select(x => x.Id).Should().BeEquivalentTo(new[] { fixtures.SeedChangeHistory[0].Id, fixtures.SeedChangeHistory[1].Id });
        response.TotalCount.Should().Be(2);
    }

    [Test]
    public async Task Handle_WithByChangeType_ShouldReturnOnlyChangeHistoryOfThatType()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].ChangeType = 1;
        fixtures.SeedChangeHistory[1].ChangeType = 1;
        fixtures.SeedChangeHistory[2].ChangeType = 2;

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, ByChangeType = 2 });

        response.ChangeHistory.Should().ContainSingle()
            .Which.Id.Should().Be(fixtures.SeedChangeHistory[2].Id);
        response.TotalCount.Should().Be(1);
    }

    [Test]
    public async Task Handle_WithSearchTermUln_ShouldReturnOnlyChangeHistoryForMatchingApprenticeship()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].ApprenticeshipId = 1;
        fixtures.SeedChangeHistory[1].ApprenticeshipId = 2;
        fixtures.SeedChangeHistory[2].ApprenticeshipId = 3;
        fixtures.SetUln(1, "1111111111");
        fixtures.SetUln(2, "2222222222");
        fixtures.SetUln(3, "3333333333");

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, SearchTerm = "2222222222" });

        response.ChangeHistory.Should().ContainSingle()
            .Which.ApprenticeshipId.Should().Be(2);
        response.TotalCount.Should().Be(1);
    }

    [Test]
    public async Task Handle_WithNonMatchingSearchTerm_ShouldReturnNoChangeHistory()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SetUln(fixtures.SeedChangeHistory[0].ApprenticeshipId, "1111111111");

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, SearchTerm = "not-a-uln" });

        response.ChangeHistory.Should().BeEmpty();
        response.TotalCount.Should().Be(0);
    }

    [Test]
    public async Task Handle_WithEmptySearchTerm_ShouldNotFilterByUln()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery { ProviderId = fixtures.ProviderId, SearchTerm = string.Empty });

        response.TotalCount.Should().Be(fixtures.SeedChangeHistory.Count);
    }

    [Test]
    public async Task Handle_WithAllFilters_ShouldApplyAllFiltersTogether()
    {
        var fixtures = new GetAllChangeHistoryForProviderQueryHandlerTestFixture();
        fixtures.SeedChangeHistory[0].AccountId = 1;
        fixtures.SeedChangeHistory[0].ChangeType = 1;
        fixtures.SeedChangeHistory[0].ApprenticeshipId = 1;
        fixtures.SeedChangeHistory[1].AccountId = 1;
        fixtures.SeedChangeHistory[1].ChangeType = 2;
        fixtures.SeedChangeHistory[1].ApprenticeshipId = 2;
        fixtures.SeedChangeHistory[2].AccountId = 2;
        fixtures.SeedChangeHistory[2].ChangeType = 2;
        fixtures.SeedChangeHistory[2].ApprenticeshipId = 3;
        fixtures.SetUln(1, "1111111111");
        fixtures.SetUln(2, "2222222222");
        fixtures.SetUln(3, "2222222222");

        var response = await fixtures.GetResponse(new GetAllChangeHistoryForProviderQuery
        {
            ProviderId = fixtures.ProviderId,
            ByAccountId = 1,
            ByChangeType = 2,
            SearchTerm = "2222222222"
        });

        response.ChangeHistory.Should().ContainSingle()
            .Which.Id.Should().Be(fixtures.SeedChangeHistory[1].Id);
        response.TotalCount.Should().Be(1);
    }

    public class GetAllChangeHistoryForProviderQueryHandlerTestFixture
    {
        private readonly Fixture _autoFixture;
        private readonly Dictionary<long, string> _ulns = new();
        private readonly Dictionary<long, string> _accountNames = new();
        public long ProviderId { get; set; }

        public GetAllChangeHistoryForProviderQueryHandlerTestFixture()
        {
            _autoFixture = new Fixture();
            SeedChangeHistory = _autoFixture.Create<List<LearningChangeHistory>>();
            ProviderId = _autoFixture.Create<long>();

            SeedChangeHistory.ForEach(x => x.UKPRN = ProviderId);
        }

        public List<LearningChangeHistory> SeedChangeHistory { get; }

        public Task<GetAllChangeHistoryForProviderQueryResult> GetResponse(GetAllChangeHistoryForProviderQuery query)
        {
            return RunWithDbContext(dbContext =>
            {
                var lazy = new Lazy<ProviderCommitmentsDbContext>(dbContext);
                var handler = new GetAllChangeHistoryForProviderQueryHandler(lazy);

                return handler.Handle(query, CancellationToken.None);
            });
        }

        private Task<T> RunWithDbContext<T>(Func<ProviderCommitmentsDbContext, Task<T>> action)
        {
            var options = new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
                .Options;

            using var dbContext = new ProviderCommitmentsDbContext(options);
            dbContext.Database.EnsureCreated();
            SeedData(dbContext);
            return action(dbContext);
        }

        public GetAllChangeHistoryForProviderQueryHandlerTestFixture GenerateChangeHistoryWithProviderId(long providerId)
        {
            SeedChangeHistory.ForEach(x => x.UKPRN = providerId);
            return this;
        }

        public GetAllChangeHistoryForProviderQueryHandlerTestFixture SetUln(long apprenticeshipId, string uln)
        {
            _ulns[apprenticeshipId] = uln;
            return this;
        }

        public GetAllChangeHistoryForProviderQueryHandlerTestFixture SetAccountName(long accountId, string name)
        {
            _accountNames[accountId] = name;
            return this;
        }

        public GetAllChangeHistoryForProviderQueryHandlerTestFixture SetSequentialCreatedDates()
        {
            var startDate = new DateTime(2026, 1, 1);
            for (var i = 0; i < SeedChangeHistory.Count; i++)
            {
                SeedChangeHistory[i].Created = startDate.AddDays(i);
            }

            return this;
        }

        private void SeedData(ProviderCommitmentsDbContext dbContext)
        {
            dbContext.LearningChangeHistory.AddRange(SeedChangeHistory);

            var apprenticeships = SeedChangeHistory
                .Select(x => x.ApprenticeshipId)
                .Distinct()
                .Select(id => new Apprenticeship { Id = id, Uln = _ulns.TryGetValue(id, out var uln) ? uln : _autoFixture.Create<string>() });

            dbContext.Apprenticeships.AddRange(apprenticeships);

            var accounts = SeedChangeHistory
                .Select(x => x.AccountId)
                .Distinct()
                .Select(id => new Account(id, _autoFixture.Create<string>(), _autoFixture.Create<string>(), _accountNames.TryGetValue(id, out var name) ? name : _autoFixture.Create<string>(), DateTime.UtcNow));

            dbContext.Accounts.AddRange(accounts);

            dbContext.SaveChanges(true);
        }
    }
}