using SFA.DAS.CommitmentsV2.Application.Queries.GetFundingProjectionApprenticeships;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Application.Queries.GetFundingProjectionApprenticeships;

[TestFixture]
public class GetFundingProjectionApprenticeshipsQueryHandlerTests
{
    private const long AccountId = 279;
    private const long OtherAccountId = 280;
    private const long ProviderId = 10000001;
    private const long TransferSenderId = 500;

    private static readonly DateTime Now = new(2026, 12, 14);

    private ProviderCommitmentsDbContext _db;
    private GetFundingProjectionApprenticeshipsQueryHandler _handler;
    private long _nextCohortId = 1;

    [SetUp]
    public void SetUp()
    {
        _db = TestHelper.GetInMemoryDatabase();

        var currentDateTime = new Mock<ICurrentDateTime>();
        currentDateTime.Setup(x => x.UtcNow).Returns(Now);

        _handler = new GetFundingProjectionApprenticeshipsQueryHandler(new Lazy<ProviderCommitmentsDbContext>(() => _db), currentDateTime.Object);
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public async Task Then_Only_The_Accounts_Apprenticeships_Are_Returned_Ordered_By_Id_And_Paged()
    {
        foreach (var id in new long[] { 5, 3, 1, 4, 2 })
        {
            AddApprenticeship(id, AccountId);
        }
        AddApprenticeship(6, OtherAccountId);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFundingProjectionApprenticeshipsQuery
        {
            EmployerAccountId = AccountId,
            PageNumber = 2,
            PageItemCount = 2,
            SearchFilters = new ApprenticeshipSearchFilters()
        }, CancellationToken.None);

        result.TotalApprenticeshipsFound.Should().Be(5);
        result.PageNumber.Should().Be(2);
        result.Apprenticeships.Select(a => a.Id).Should().Equal(3, 4);
    }

    [Test]
    public async Task Then_A_Page_Beyond_The_Last_Is_Empty()
    {
        AddApprenticeship(1, AccountId);
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFundingProjectionApprenticeshipsQuery
        {
            EmployerAccountId = AccountId,
            PageNumber = 3,
            PageItemCount = 100,
            SearchFilters = new ApprenticeshipSearchFilters()
        }, CancellationToken.None);

        result.TotalApprenticeshipsFound.Should().Be(1);
        result.Apprenticeships.Should().BeEmpty();
    }

    [Test]
    public async Task Then_The_Transfer_Sender_Statuses_And_Last_Updated_Filters_Are_Applied()
    {
        AddApprenticeship(1, OtherAccountId, transferSenderId: TransferSenderId, lastUpdated: Now.AddDays(-1));
        AddApprenticeship(2, OtherAccountId, transferSenderId: TransferSenderId, lastUpdated: Now.AddDays(-10));
        AddApprenticeship(3, OtherAccountId, transferSenderId: TransferSenderId, lastUpdated: Now.AddDays(-1), paymentStatus: PaymentStatus.Paused);
        AddApprenticeship(4, OtherAccountId, lastUpdated: Now.AddDays(-1));
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFundingProjectionApprenticeshipsQuery
        {
            PageNumber = 1,
            PageItemCount = 100,
            SearchFilters = new ApprenticeshipSearchFilters
            {
                TransferSenderId = TransferSenderId,
                Statuses = [ApprenticeshipStatus.Live, ApprenticeshipStatus.Completed],
                LastUpdated = Now.AddDays(-2)
            }
        }, CancellationToken.None);

        result.TotalApprenticeshipsFound.Should().Be(1);
        result.Apprenticeships.Single().Id.Should().Be(1);
    }

    [Test]
    public async Task Then_The_Funding_Projection_Fields_Are_Mapped()
    {
        _db.Courses.Add(new Course { LarsCode = "123", LearningType = LearningType.FoundationApprenticeship });
        var apprenticeship = AddApprenticeship(1, AccountId, transferSenderId: TransferSenderId, courseCode: "123");
        apprenticeship.AgreedOn = null;
        apprenticeship.Cohort.EmployerAndProviderApprovedOn = new DateTime(2025, 2, 1);
        apprenticeship.PaymentFreezeDate = new DateTime(2026, 6, 1);
        apprenticeship.PriceHistory =
        [
            new PriceHistory { Id = 1, Cost = 1000, FromDate = new DateTime(2025, 1, 1), ToDate = new DateTime(2025, 12, 31) },
            new PriceHistory { Id = 2, Cost = 1500, FromDate = new DateTime(2026, 1, 1) }
        ];
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFundingProjectionApprenticeshipsQuery
        {
            EmployerAccountId = AccountId,
            PageNumber = 1,
            PageItemCount = 100,
            SearchFilters = new ApprenticeshipSearchFilters()
        }, CancellationToken.None);

        var details = result.Apprenticeships.Single();
        details.Uln.Should().Be(apprenticeship.Uln);
        details.DateOfBirth.Should().Be(apprenticeship.DateOfBirth.Value);
        details.StartDate.Should().Be(apprenticeship.StartDate.Value);
        details.EndDate.Should().Be(apprenticeship.EndDate.Value);
        details.ProviderId.Should().Be(ProviderId);
        details.ApprovedOn.Should().Be(new DateTime(2025, 2, 1));
        details.PaymentStatus.Should().Be(PaymentStatus.Active);
        details.ApprenticeshipStatus.Should().Be(ApprenticeshipStatus.Live);
        details.LearningType.Should().Be(LearningType.FoundationApprenticeship);
        details.TotalAgreedPrice.Should().Be(1500);
        details.TransferSenderId.Should().Be(TransferSenderId);
        details.Cost.Should().Be(apprenticeship.Cost);
        details.FreezedDate.Should().Be(new DateTime(2026, 6, 1));
    }

    [Test]
    public async Task Then_An_Apprenticeship_Without_A_Course_Match_Or_Price_History_Is_Still_Returned()
    {
        AddApprenticeship(1, AccountId, courseCode: "999");
        await _db.SaveChangesAsync();

        var result = await _handler.Handle(new GetFundingProjectionApprenticeshipsQuery
        {
            EmployerAccountId = AccountId,
            PageNumber = 1,
            PageItemCount = 100,
            SearchFilters = new ApprenticeshipSearchFilters()
        }, CancellationToken.None);

        var details = result.Apprenticeships.Single();
        details.LearningType.Should().Be(LearningType.Apprenticeship);
        details.TotalAgreedPrice.Should().BeNull();
    }

    private Apprenticeship AddApprenticeship(
        long id,
        long accountId,
        long? transferSenderId = null,
        DateTime? lastUpdated = null,
        PaymentStatus paymentStatus = PaymentStatus.Active,
        string courseCode = null)
    {
        var cohort = new Cohort
        {
            Id = _nextCohortId++,
            EmployerAccountId = accountId,
            ProviderId = ProviderId,
            TransferSenderId = transferSenderId
        };

        var apprenticeship = new Apprenticeship
        {
            Id = id,
            CommitmentId = cohort.Id,
            Cohort = cohort,
            Uln = $"100000000{id}",
            DateOfBirth = new DateTime(2000, 1, 1),
            StartDate = new DateTime(2025, 1, 1),
            EndDate = new DateTime(2027, 1, 1),
            AgreedOn = new DateTime(2024, 12, 1),
            PaymentStatus = paymentStatus,
            CourseCode = courseCode,
            Cost = 1000 + id,
            LastUpdated = lastUpdated
        };

        _db.Cohorts.Add(cohort);
        _db.Apprenticeships.Add(apprenticeship);

        return apprenticeship;
    }
}
