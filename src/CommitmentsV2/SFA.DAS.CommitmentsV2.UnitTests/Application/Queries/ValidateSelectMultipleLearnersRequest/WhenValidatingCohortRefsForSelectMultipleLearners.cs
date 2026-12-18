using Microsoft.Extensions.Logging;
using SFA.DAS.CommitmentsV2.Api.Types.Requests;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Commands.BulkUploadValidateRequest;
using SFA.DAS.CommitmentsV2.Application.Queries.ValidateSelectMultipleLearnersRequest;
using SFA.DAS.CommitmentsV2.Configuration;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Services;
using SFA.DAS.CommitmentsV2.Domain.Interfaces;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Application.Queries.ValidateSelectMultipleLearnersRequest;

[TestFixture]
public class WhenValidatingCohortRefsForSelectMultipleLearners
{
    private const long ProviderId = 10005760;
    private const string AgreementId = "XEGE5X";
    private const string CohortRef = "ABC123";

    private ProviderCommitmentsDbContext _db;
    private Mock<IValidationService> _validationService;
    private ValidateSelectMultipleLearnersQueryHandler _handler;
    private Account _account;
    private AccountLegalEntity _accountLegalEntity;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        _account = new Account(1, "ACC1", "PACC1", "Employer", DateTime.UtcNow)
        {
            LevyStatus = ApprenticeshipEmployerType.NonLevy
        };
        _accountLegalEntity = new AccountLegalEntity(_account, 2, 3, "LE1", AgreementId, "Employer Ltd", OrganisationType.CompaniesHouse, "Address", DateTime.UtcNow);
        _db.Accounts.Add(_account);
        _db.AccountLegalEntities.Add(_accountLegalEntity);
        _db.SaveChanges();

        var employerAgreementService = new Mock<IEmployerAgreementService>();
        employerAgreementService
            .Setup(x => x.IsAgreementSigned(It.IsAny<long>(), It.IsAny<long>()))
            .ReturnsAsync(true);

        _validationService = new Mock<IValidationService>();
        _validationService.Setup(x => x.ValidateDeclaredStandards(It.IsAny<ProviderStandardResults>())).Returns(() => []);
        _validationService.Setup(x => x.ValidateAgreementIdValidFormat(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(() => []);
        _validationService.Setup(x => x.ValidateAgreementIdIsSigned(It.IsAny<bool?>())).ReturnsAsync(() => []);
        _validationService.Setup(x => x.ValidateCohortRef(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<long>(), It.IsAny<Cohort>(), It.IsAny<string>())).ReturnsAsync(() => []);
        _validationService
            .Setup(x => x.ValidatePermissionToCreateCohort(It.IsAny<long>(), It.IsAny<ICollection<Error>>(), It.IsAny<bool?>(), It.IsAny<EmployerSummary>()))
            .ReturnsAsync(true);

        _handler = new ValidateSelectMultipleLearnersQueryHandler(
            Mock.Of<ILogger<ValidateSelectMultipleLearnersQueryHandler>>(),
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            employerAgreementService.Object,
            Mock.Of<ITrainingProgrammeLookup>(),
            new RplSettingsConfiguration(),
            _validationService.Object,
            new CohortCacheService(new Lazy<ProviderCommitmentsDbContext>(() => _db)));
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Then_an_unknown_cohort_ref_does_not_throw_and_is_passed_to_cohort_ref_validation_as_null()
    {
        var act = () => _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        await act.Should().NotThrowAsync();
        _validationService.Verify(x => x.ValidateCohortRef(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), ProviderId, null, "Employer"), Times.Once);
        _validationService.Verify(x => x.ValidateStartDate(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<Standard>(), null), Times.Once);
    }

    [Test]
    public async Task Then_an_unknown_cohort_ref_for_a_non_levy_employer_still_checks_permission_to_create_a_cohort()
    {
        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        VerifyPermissionChecked(Times.Once());
    }

    [Test]
    public async Task Then_a_transfer_funded_cohort_for_a_non_levy_employer_skips_the_permission_check()
    {
        await AddCohort(transferSenderId: 99);

        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        VerifyPermissionChecked(Times.Never());
    }

    [Test]
    public async Task Then_a_non_transfer_cohort_for_a_non_levy_employer_checks_the_permission()
    {
        await AddCohort(transferSenderId: null);

        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        VerifyPermissionChecked(Times.Once());
    }

    [Test]
    public async Task Then_a_levy_employer_with_a_cohort_ref_skips_the_permission_check()
    {
        _account.LevyStatus = ApprenticeshipEmployerType.Levy;
        await _db.SaveChangesAsync();
        await AddCohort(transferSenderId: null);

        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        VerifyPermissionChecked(Times.Never());
    }

    [Test]
    public async Task Then_a_levy_employer_without_a_cohort_ref_checks_the_permission()
    {
        _account.LevyStatus = ApprenticeshipEmployerType.Levy;
        await _db.SaveChangesAsync();

        await _handler.Handle(CreateQuery(CreateRecord(1, null)), CancellationToken.None);

        VerifyPermissionChecked(Times.Once());
    }

    [Test]
    public async Task Then_the_cohort_is_passed_to_cohort_ref_and_start_date_validation()
    {
        await AddCohort(transferSenderId: 99);

        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef)), CancellationToken.None);

        _validationService.Verify(x => x.ValidateCohortRef(
            It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(),
            ProviderId,
            It.Is<Cohort>(c => c.Reference == CohortRef && c.TransferSenderId == 99 && c.AccountLegalEntity.PublicHashedId == AgreementId),
            "Employer"), Times.Once);
        _validationService.Verify(x => x.ValidateStartDate(
            It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(),
            It.IsAny<Standard>(),
            It.Is<Cohort>(c => c.Reference == CohortRef && c.TransferSenderId == 99)), Times.Once);
    }

    [Test]
    public async Task Then_a_row_without_a_cohort_ref_skips_cohort_ref_validation_and_passes_no_cohort_to_start_date_validation()
    {
        await _handler.Handle(CreateQuery(CreateRecord(1, null)), CancellationToken.None);

        _validationService.Verify(x => x.ValidateCohortRef(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<long>(), It.IsAny<Cohort>(), It.IsAny<string>()), Times.Never);
        _validationService.Verify(x => x.ValidateStartDate(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<Standard>(), null), Times.Once);
    }

    [Test]
    public async Task Then_rows_sharing_a_cohort_ref_use_the_same_cached_cohort()
    {
        await AddCohort(transferSenderId: null);
        var cohortsPassed = new List<Cohort>();
        _validationService
            .Setup(x => x.ValidateCohortRef(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<long>(), It.IsAny<Cohort>(), It.IsAny<string>()))
            .Callback<BulkUploadAddDraftApprenticeshipRequest, long, Cohort, string>((_, _, cohort, _) => cohortsPassed.Add(cohort))
            .ReturnsAsync(() => []);

        await _handler.Handle(CreateQuery(CreateRecord(1, CohortRef), CreateRecord(2, CohortRef)), CancellationToken.None);

        cohortsPassed.Should().HaveCount(2);
        cohortsPassed[0].Should().NotBeNull();
        cohortsPassed[1].Should().BeSameAs(cohortsPassed[0]);
    }

    [Test]
    public async Task Then_cohort_ref_validation_errors_are_returned_against_the_row()
    {
        await AddCohort(transferSenderId: null);
        _validationService
            .Setup(x => x.ValidateCohortRef(It.IsAny<BulkUploadAddDraftApprenticeshipRequest>(), It.IsAny<long>(), It.IsAny<Cohort>(), It.IsAny<string>()))
            .ReturnsAsync(() => [new Error("CohortRef", "Enter a valid <b>Cohort Ref</b>")]);

        var result = await _handler.Handle(CreateQuery(CreateRecord(7, CohortRef)), CancellationToken.None);

        var error = result.ValidationErrors.Should().ContainSingle().Subject;
        error.RowNumber.Should().Be(7);
        error.Errors.Should().ContainSingle().Which.Property.Should().Be("CohortRef");
    }

    private void VerifyPermissionChecked(Times times)
    {
        _validationService.Verify(x => x.ValidatePermissionToCreateCohort(
            ProviderId,
            It.IsAny<ICollection<Error>>(),
            It.IsAny<bool?>(),
            It.IsAny<EmployerSummary>()), times);
    }

    private async Task AddCohort(long? transferSenderId)
    {
        _db.Cohorts.Add(new Cohort
        {
            Id = 100,
            Reference = CohortRef,
            ProviderId = ProviderId,
            EmployerAccountId = _account.Id,
            AccountLegalEntityId = _accountLegalEntity.Id,
            AccountLegalEntity = _accountLegalEntity,
            TransferSenderId = transferSenderId
        });
        await _db.SaveChangesAsync();
    }

    private static BulkUploadAddDraftApprenticeshipRequest CreateRecord(int rowNumber, string cohortRef)
    {
        return new BulkUploadAddDraftApprenticeshipRequest
        {
            RowNumber = rowNumber,
            AgreementId = AgreementId,
            CohortRef = cohortRef,
            StartDateAsString = "2026-10-05",
            Uln = "5056657319",
            FirstName = "Molly",
            LastName = "Parsons"
        };
    }

    private static ValidateSelectMultipleLearnersQuery CreateQuery(params BulkUploadAddDraftApprenticeshipRequest[] records)
    {
        return new ValidateSelectMultipleLearnersQuery
        {
            ProviderId = ProviderId,
            CsvRecords = records.ToList()
        };
    }
}
