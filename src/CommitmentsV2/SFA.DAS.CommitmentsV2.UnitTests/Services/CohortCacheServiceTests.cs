using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Services;

namespace SFA.DAS.CommitmentsV2.UnitTests.Services;

[TestFixture]
public class CohortCacheServiceTests
{
    private const string CohortRef = "ABC123";
    private const string AgreementId = "XEGE5X";

    private ProviderCommitmentsDbContext _db;
    private Account _account;
    private AccountLegalEntity _accountLegalEntity;
    private CohortCacheService _service;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        _account = new Account(1, "ACC1", "PACC1", "Employer", DateTime.UtcNow);
        _accountLegalEntity = new AccountLegalEntity(_account, 2, 3, "LE1", AgreementId, "Employer Ltd", OrganisationType.CompaniesHouse, "Address", DateTime.UtcNow);
        _db.Accounts.Add(_account);
        _db.AccountLegalEntities.Add(_accountLegalEntity);
        _db.SaveChanges();

        _service = new CohortCacheService(new Lazy<ProviderCommitmentsDbContext>(() => _db));
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task GetCohortDetails_WhenCohortExists_ThenReturnsCohortWithAccountLegalEntity()
    {
        await AddCohort(transferSenderId: null);

        var result = await _service.GetCohortDetails(CohortRef);

        result.Should().NotBeNull();
        result.Reference.Should().Be(CohortRef);
        result.AccountLegalEntity.PublicHashedId.Should().Be(AgreementId);
    }

    [Test]
    public async Task GetCohortDetails_WhenCohortDoesNotExist_ThenReturnsNull()
    {
        var result = await _service.GetCohortDetails("UNKNOWN");

        result.Should().BeNull();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task GetCohortDetails_WhenCohortRefIsNullOrWhiteSpace_ThenReturnsNullWithoutThrowing(string cohortRef)
    {
        var act = () => _service.GetCohortDetails(cohortRef);

        var result = await act.Should().NotThrowAsync();
        result.Subject.Should().BeNull();
    }

    [Test]
    public async Task GetCohortDetails_WhenCalledAgain_ThenReturnsCachedCohortWithoutQueryingDatabase()
    {
        await AddCohort(transferSenderId: null);
        var first = await _service.GetCohortDetails(CohortRef);
        _db.Cohorts.Remove(await _db.Cohorts.SingleAsync(x => x.Reference == CohortRef));
        await _db.SaveChangesAsync();

        var second = await _service.GetCohortDetails(CohortRef);

        second.Should().BeSameAs(first);
    }

    [Test]
    public async Task GetCohortDetails_WhenCohortWasNotFound_ThenNullResultIsCached()
    {
        var first = await _service.GetCohortDetails(CohortRef);
        await AddCohort(transferSenderId: null);

        var second = await _service.GetCohortDetails(CohortRef);

        first.Should().BeNull();
        second.Should().BeNull();
    }

    [Test]
    public async Task GetCohortDetails_WhenDifferentCohortRefs_ThenEachIsLookedUpSeparately()
    {
        await AddCohort(transferSenderId: null);
        await AddCohort(transferSenderId: 99, id: 101, reference: "DEF456");

        var first = await _service.GetCohortDetails(CohortRef);
        var second = await _service.GetCohortDetails("DEF456");

        first.Id.Should().Be(100);
        second.Id.Should().Be(101);
    }

    [Test]
    public async Task GetCohortDetails_WhenCancellationRequested_ThenThrowsOperationCanceledException()
    {
        await AddCohort(transferSenderId: null);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => _service.GetCohortDetails(CohortRef, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public async Task IsFundedByTransfer_WhenCohortHasTransferSender_ThenReturnsTrue()
    {
        await AddCohort(transferSenderId: 99);

        var result = await _service.IsFundedByTransfer(CohortRef);

        result.Should().BeTrue();
    }

    [Test]
    public async Task IsFundedByTransfer_WhenCohortHasNoTransferSender_ThenReturnsFalse()
    {
        await AddCohort(transferSenderId: null);

        var result = await _service.IsFundedByTransfer(CohortRef);

        result.Should().BeFalse();
    }

    [Test]
    public async Task IsFundedByTransfer_WhenCohortDoesNotExist_ThenReturnsFalse()
    {
        var result = await _service.IsFundedByTransfer("UNKNOWN");

        result.Should().BeFalse();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task IsFundedByTransfer_WhenCohortRefIsNullOrWhiteSpace_ThenReturnsFalse(string cohortRef)
    {
        var result = await _service.IsFundedByTransfer(cohortRef);

        result.Should().BeFalse();
    }

    private async Task AddCohort(long? transferSenderId, long id = 100, string reference = CohortRef)
    {
        _db.Cohorts.Add(new Cohort
        {
            Id = id,
            Reference = reference,
            ProviderId = 10005760,
            EmployerAccountId = _account.Id,
            AccountLegalEntityId = _accountLegalEntity.Id,
            AccountLegalEntity = _accountLegalEntity,
            TransferSenderId = transferSenderId
        });
        await _db.SaveChangesAsync();
    }
}
