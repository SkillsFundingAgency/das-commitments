using KellermanSoftware.CompareNetObjects;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Application.Queries.GetApprenticeship;
using SFA.DAS.CommitmentsV2.Extensions;
using SFA.DAS.CommitmentsV2.Mapping.ResponseMappers;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Mapping.ResponseMappers
{
    [TestFixture]
    public class GetApprenticeshipResponseMapperTests
    {
        private readonly GetApprenticeshipResponseMapper _mapper;
        private GetApprenticeshipQueryResult _source;
        private GetApprenticeshipResponse _result;

        public GetApprenticeshipResponseMapperTests()
        {
            _mapper = new GetApprenticeshipResponseMapper();
        }

        [SetUp]
        public async Task Arrange()
        {
            var autoFixture = new Fixture();

            _source = autoFixture.Build<GetApprenticeshipQueryResult>()
                .With(e => e.DeliveryModel, DeliveryModel.PortableFlexiJob)
                .With(e => e.ApprenticeshipPriorLearning, autoFixture.Create<ApprenticeshipPriorLearning>())
                .Create();

            _result = await _mapper.Map(TestHelper.Clone(_source));
        }

        [Test]
        public void DeliveryModelIsMappedCorrectly()
        {
            _result.DeliveryModel.Should().Be(_source.DeliveryModel);
        }

        [Test]
        public void EmploymentPriceIsMappedCorrectly()
        {
            _result.EmploymentPrice.Should().Be(_source.FlexibleEmployment.EmploymentPrice);
        }

        [Test]
        public void EmploymentEndDateIsMappedCorrectly()
        {
            _result.EmploymentEndDate.Should().Be(_source.FlexibleEmployment.EmploymentEndDate);
        }

        [Test]
        public void RecognisePriorLearningIsMappedCorrectly()
        {
            _result.RecognisePriorLearning.Should().Be(_source.RecognisePriorLearning);
        }

        [Test]
        public void DurationReducedByIsMappedCorrectly()
        {
            Assert.That(_result.DurationReducedBy, Is.EqualTo(_source.ApprenticeshipPriorLearning.DurationReducedBy));
        }

        [Test]
        public void PriceReducedByIsMappedCorrectly()
        {
            _result.PriceReducedBy.Should().Be(_source.ApprenticeshipPriorLearning.PriceReducedBy);
        }

        [Test]
        public void DurationReducedByHoursIsMappedCorrectly()
        {
            _result.DurationReducedByHours.Should().Be(_source.ApprenticeshipPriorLearning.DurationReducedByHours);
        }

        [Test]
        public void TrainingTotalHoursIsMappedCorrectly()
        {
            _result.TrainingTotalHours.Should().Be(_source.TrainingTotalHours);
        }

        [Test]
        public void IsDurationReducedIsMappedCorrectly()
        {
            _result.IsDurationReducedByRpl.Should().Be(_source.ApprenticeshipPriorLearning.IsDurationReducedByRpl);
        }

        [Test]
        public void StartDateIsMappedCorrectly()
        {
            _result.ActualStartDate.Should().Be(_source.ActualStartDate);
        }

        [Test]
        public void IsDurationReducedByRplIsMappedCorrectly()
        {
            _result.IsDurationReducedByRpl.Should().Be(_source.ApprenticeshipPriorLearning?.IsDurationReducedByRpl);
        }

        [TestCase(LearningType.Apprenticeship)]
        [TestCase(LearningType.FoundationApprenticeship)]
        [TestCase(LearningType.ApprenticeshipUnit)]
        public async Task LearningTypeIsMappedCorrectly(LearningType learningType)
        {
            _source.LearningType = learningType;
            _result = await _mapper.Map(TestHelper.Clone(_source));
            _result.LearningType.Should().Be(learningType);
        }
        
        [Test]
        public async Task EmployerVerificationStatusAndNotesAreMappedCorrectly()
        {
            _source.EmployerVerificationStatus = EmployerVerificationRequestStatus.Passed;
            _source.EmployerVerificationNotes = null;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.EmployerVerificationStatus.Should().Be((int)EmployerVerificationRequestStatus.Passed);
            _result.EmployerVerificationNotes.Should().BeNull();
        }

        [Test]
        public async Task EmployerVerificationStatusAndNotesAreMappedCorrectly_WhenErrorWithNotes()
        {
            _source.EmployerVerificationStatus = EmployerVerificationRequestStatus.Error;
            _source.EmployerVerificationNotes = "PAYENotFound";

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.EmployerVerificationStatus.Should().Be((int)EmployerVerificationRequestStatus.Error);
            _result.EmployerVerificationNotes.Should().Be("PAYENotFound");
        }

        [Test]
        public async Task EmployerVerificationStatusAndNotesAreNullWhenNotSet()
        {
            _source.EmployerVerificationStatus = null;
            _source.EmployerVerificationNotes = null;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.EmployerVerificationStatus.Should().BeNull();
            _result.EmployerVerificationNotes.Should().BeNull();
        }

        [Test]
        public async Task HiringPaymentStatusIsMappedCorrectly()
        {
            _source.HiringPaymentStatus = (int)HiringPaymentStatus.EligibleForFirstPayment;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.HiringPaymentStatus.Should().Be(_source.HiringPaymentStatus);
        }

        [Test]
        public async Task HiringPaymentStatusIsNullWhenNotSet()
        {
            _source.HiringPaymentStatus = null;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.HiringPaymentStatus.Should().BeNull();
        }

        [Test]
        public void WithdrawnReasonCodeIsMappedCorrectly()
        {
            _result.WithdrawnReasonCode.Should().Be(_source.WithdrawnReasonCode);
        }

        [Test]
        public void StopDateIsMappedCorrectly()
        {
            _result.StopDate.Should().Be(_source.StopDate);
        }

        [Test]
        public async Task PaymentFreezeFieldsAreMappedCorrectly()
        {
            _source.PaymentFreezeDate = DateTime.UtcNow.Date;
            _source.FreezePaymentsReason = FreezePaymentsReason.DisagreeWithAutoApprovedChange;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.PaymentFreezeDate.Should().Be(_source.PaymentFreezeDate);
            _result.FreezePaymentsReason.Should().Be(_source.FreezePaymentsReason);
            _result.FreezeStatus.Should().BeTrue();
        }

        [Test]
        public void HasUnacknowledgedDeclinedChangesIsMappedCorrectly()
        {
            _result.HasUnacknowledgedDeclinedChanges.Should().Be(_source.HasUnacknowledgedDeclinedChanges);
        }

        [Test]
        public async Task FreezeStatusIsDerivedFromPaymentFreezeDate()
        {
            _source.PaymentFreezeDate = null;
            _source.FreezePaymentsReason = null;

            _result = await _mapper.Map(TestHelper.Clone(_source));

            _result.FreezeStatus.Should().BeFalse();
            _result.PaymentFreezeDate.Should().BeNull();
        }

        [Test]
        public void PendingApprovalRequestIdIsMappedCorrectly()
        {
            _result.PendingApprovalRequestId.Should().Be(_source.PendingApprovalRequestId);
        }
    }
}