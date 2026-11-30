using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetChangeHistoryForEmployer;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Application.Queries.GetChangeHistoryForEmployer;

public class GetChangeHistoryForEmployerTests
{
    [Test]
    public async Task Handle_WithAccountId_ShouldReturnAllChangeHistory()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture();

        var response = await fixtures.GetResponse(new() { AccountId = fixtures.AccountId });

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
            ProviderName = x.ProviderName,
        }));
    }

    [Test]
    public async Task Handle_WithNoMatchingAccountId_ShouldReturnEmptyChangeHistory()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().GenerateChangeHistoryWithAccountId(0);

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery() { AccountId = fixtures.AccountId });
        response.ChangeHistory.Should().BeEmpty();
        response.TotalChangeHistory.Should().Be(0);
        response.TotalChangeHistoryFound.Should().Be(0);
        response.ProviderNames.Should().BeEmpty();
    }

    [Test]
    public async Task Handle_WithNoFilters_ShouldReturnTotalsAndDefaultOrderByCreatedDescending()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery { AccountId = fixtures.AccountId });

        response.TotalChangeHistory.Should().Be(fixtures.SeedChangeHistory.Count);
        response.TotalChangeHistoryFound.Should().Be(fixtures.SeedChangeHistory.Count);
        response.ChangeHistory.Select(x => x.Created).Should().BeInDescendingOrder();
    }

    [Test]
    public async Task Handle_ShouldReturnDistinctOrderedProviderNames_IgnoringFilters()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { ProviderName = "Provider B" }
        });

        response.ProviderNames.Should().Equal("Provider A", "Provider B");
    }

    [Test]
    public async Task Handle_WithSearchTermMatchingLearnerName_ShouldFilterResults()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { SearchTerm = " Smith " }
        });

        response.ChangeHistory.Should().ContainSingle().Which.LearnerName.Should().Be("John Smith");
        response.TotalChangeHistoryFound.Should().Be(1);
        response.TotalChangeHistory.Should().Be(3);
    }

    [Test]
    public async Task Handle_WithSearchTermMatchingUln_ShouldFilterResults()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { SearchTerm = "2222222222" }
        });

        response.ChangeHistory.Should().ContainSingle().Which.ApprenticeshipId.Should().Be(2);
        response.TotalChangeHistoryFound.Should().Be(1);
    }

    [Test]
    public async Task Handle_WithProviderFilter_ShouldFilterResults()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { ProviderName = "Provider A" }
        });

        response.ChangeHistory.Should().HaveCount(2).And.OnlyContain(x => x.ProviderName == "Provider A");
        response.TotalChangeHistoryFound.Should().Be(2);
    }

    [Test]
    public async Task Handle_WithDecisionFilter_ShouldFilterResults()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { Decision = LearningChangeType.EmployerRejected }
        });

        response.ChangeHistory.Should().ContainSingle().Which.ChangeType.Should().Be((byte)LearningChangeType.EmployerRejected);
    }

    [Test]
    public async Task Handle_WithCombinedFilters_ShouldApplyAll()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { ProviderName = "Provider A", Decision = LearningChangeType.AutoApproved }
        });

        response.ChangeHistory.Should().ContainSingle().Which.LearnerName.Should().Be("John Smith");
    }

    [TestCase("LearnerName", false, new[] { "Alice Brown", "Bob Jones", "John Smith" })]
    [TestCase("LearnerName", true, new[] { "John Smith", "Bob Jones", "Alice Brown" })]
    [TestCase(null, false, new[] { "Bob Jones", "Alice Brown", "John Smith" })]
    [TestCase(null, true, new[] { "John Smith", "Alice Brown", "Bob Jones" })]
    public async Task Handle_WithSort_ShouldOrderResults(string sortField, bool reverseSort, string[] expectedOrder)
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SortField = sortField,
            ReverseSort = reverseSort
        });

        response.ChangeHistory.Select(x => x.LearnerName).Should().Equal(expectedOrder);
    }

    [TestCase(1, 2, 2, 1)]
    [TestCase(2, 2, 1, 2)]
    [TestCase(5, 2, 1, 2)]
    [TestCase(0, 2, 3, 0)]
    [TestCase(1, 0, 3, 1)]
    public async Task Handle_WithPaging_ShouldReturnPageAndTotals(int pageNumber, int pageItemCount, int expectedItems, int expectedPageNumber)
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            PageNumber = pageNumber,
            PageItemCount = pageItemCount
        });

        response.ChangeHistory.Should().HaveCount(expectedItems);
        response.PageNumber.Should().Be(expectedPageNumber);
        response.TotalChangeHistoryFound.Should().Be(3);
        response.TotalChangeHistory.Should().Be(3);
    }

    [Test]
    public async Task Handle_WithPagingAndNoResults_ShouldReturnFirstPage()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            PageNumber = 3,
            PageItemCount = 2,
            SearchFilters = new ChangeHistorySearchFilters { SearchTerm = "NoMatch" }
        });

        response.ChangeHistory.Should().BeEmpty();
        response.PageNumber.Should().Be(1);
        response.TotalChangeHistoryFound.Should().Be(0);
    }

    [Test]
    public async Task Handle_WithPaging_ShouldReturnAvailableFromAcrossAllPages()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var page1 = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery { AccountId = fixtures.AccountId, PageNumber = 1, PageItemCount = 2 });
        var page2 = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery { AccountId = fixtures.AccountId, PageNumber = 2, PageItemCount = 2 });

        page1.AvailableFrom.Should().Be(new DateTime(2025, 1, 1));
        page2.AvailableFrom.Should().Be(page1.AvailableFrom);
    }

    [Test]
    public async Task Handle_WithFilters_ShouldReturnAvailableFromForFilteredResults()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { ProviderName = "Provider B" }
        });

        response.AvailableFrom.Should().Be(new DateTime(2025, 1, 3));
    }

    [Test]
    public async Task Handle_WithNoResults_ShouldReturnNullAvailableFrom()
    {
        var fixtures = new GetChangeHistoryForEmployerQueryHandlerTestFixture().WithKnownData();

        var response = await fixtures.GetResponse(new GetChangeHistoryForEmployerQuery
        {
            AccountId = fixtures.AccountId,
            SearchFilters = new ChangeHistorySearchFilters { SearchTerm = "NoMatch" }
        });

        response.AvailableFrom.Should().BeNull();
    }

    public class GetChangeHistoryForEmployerQueryHandlerTestFixture
    {
        private readonly Fixture _autoFixture;
        public long AccountId { get; set; }

        public GetChangeHistoryForEmployerQueryHandlerTestFixture()
        {
            _autoFixture = new Fixture();
            SeedChangeHistory = _autoFixture.Create<List<LearningChangeHistory>>();
            AccountId = _autoFixture.Create<long>();
            SeedChangeHistory.ForEach(x => x.AccountId = AccountId);
        }

        public List<LearningChangeHistory> SeedChangeHistory { get; private set; }
        public List<Apprenticeship> SeedApprenticeships { get; } = [];

        public GetChangeHistoryForEmployerQueryHandlerTestFixture WithKnownData()
        {
            var baseDate = new DateTime(2025, 1, 1);

            SeedApprenticeships.AddRange(
            [
                new Apprenticeship { Id = 1, Uln = "1111111111" },
                new Apprenticeship { Id = 2, Uln = "2222222222" },
                new Apprenticeship { Id = 3, Uln = "3333333333" }
            ]);

            SeedChangeHistory =
            [
                CreateChangeHistory(1, "John Smith", "Provider A", LearningChangeType.AutoApproved, baseDate),
                CreateChangeHistory(2, "Alice Brown", "Provider A", LearningChangeType.EmployerRejected, baseDate.AddDays(1)),
                CreateChangeHistory(3, "Bob Jones", "Provider B", LearningChangeType.EmployerApproved, baseDate.AddDays(2)),
                CreateChangeHistory(4, "Other Account", "Provider C", LearningChangeType.AutoApproved, baseDate, AccountId + 1)
            ];

            return this;
        }

        private LearningChangeHistory CreateChangeHistory(long apprenticeshipId, string learnerName, string providerName, LearningChangeType changeType, DateTime created, long? accountId = null)
        {
            return new LearningChangeHistory
            {
                Id = Guid.NewGuid(),
                AccountId = accountId ?? AccountId,
                ApprenticeshipId = apprenticeshipId,
                LearnerName = learnerName,
                ProviderName = providerName,
                ChangeType = (byte)changeType,
                Created = created,
                AppliedDate = created,
                Description = "Description"
            };
        }

        public Task<GetChangeHistoryForEmployerQueryResult> GetResponse(GetChangeHistoryForEmployerQuery query)
        {
            return RunWithDbContext(dbContext =>
            {
                var lazy = new Lazy<ProviderCommitmentsDbContext>(dbContext);
                var handler = new GetChangeHistoryForEmployerQueryHandler(lazy);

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

        public GetChangeHistoryForEmployerQueryHandlerTestFixture GenerateChangeHistoryWithAccountId(long accountId)
        {
            SeedChangeHistory.ForEach(x => x.AccountId = accountId);
            return this;
        }

        private void SeedData(ProviderCommitmentsDbContext dbContext)
        {
            dbContext.LearningChangeHistory.AddRange(SeedChangeHistory);
            dbContext.Apprenticeships.AddRange(SeedApprenticeships);

            dbContext.SaveChanges(true);
        }
    }
}