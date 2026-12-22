using SFA.DAS.CommitmentsV2.Application.Queries.GetFirstApprovedDate;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Application.Queries.GetFirstApprovedDate;

[TestFixture]
public class GetFirstApprovedDateQueryHandlerTests
{
    private const long AccountId = 279;
    private const long ProviderId = 10000001;

    private ProviderCommitmentsDbContext _db;
    private GetFirstApprovedDateQueryHandler _handler;
    private long _nextId = 1;

    [SetUp]
    public void SetUp()
    {
        _db = TestHelper.GetInMemoryDatabase();
        _handler = new GetFirstApprovedDateQueryHandler(new Lazy<ProviderCommitmentsDbContext>(() => _db));
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public async Task Then_The_Earliest_AgreedOn_For_The_Account_And_Provider_Is_Returned()
    {
        AddApprenticeship(AccountId, ProviderId, new DateTime(2024, 3, 1));
        AddApprenticeship(AccountId, ProviderId, new DateTime(2023, 6, 1));
        AddApprenticeship(AccountId, ProviderId, null);
        AddApprenticeship(AccountId, ProviderId + 1, new DateTime(2020, 1, 1));
        AddApprenticeship(AccountId + 1, ProviderId, new DateTime(2021, 1, 1));
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFirstApprovedDateQuery(AccountId, ProviderId), CancellationToken.None);

        result.FirstApprovedOn.Should().Be(new DateTime(2023, 6, 1));
    }

    [Test]
    public async Task Then_Null_Is_Returned_When_There_Are_No_Approved_Apprenticeships()
    {
        AddApprenticeship(AccountId, ProviderId, null);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFirstApprovedDateQuery(AccountId, ProviderId), CancellationToken.None);

        result.FirstApprovedOn.Should().BeNull();
    }

    private void AddApprenticeship(long accountId, long providerId, DateTime? agreedOn)
    {
        var cohort = new Cohort { Id = _nextId, EmployerAccountId = accountId, ProviderId = providerId };

        _db.Cohorts.Add(cohort);
        _db.Apprenticeships.Add(new Apprenticeship
        {
            Id = _nextId++,
            CommitmentId = cohort.Id,
            Cohort = cohort,
            PaymentStatus = PaymentStatus.Active,
            AgreedOn = agreedOn
        });
    }
}
