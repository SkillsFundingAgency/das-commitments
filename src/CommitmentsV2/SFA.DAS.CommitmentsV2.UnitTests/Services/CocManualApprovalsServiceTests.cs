using SFA.DAS.CommitmentsV2.Configuration;
using SFA.DAS.CommitmentsV2.Services;

namespace SFA.DAS.CommitmentsV2.UnitTests.Services;

[TestFixture]
public class CocManualApprovalsServiceTests
{
    private CocApprovalsConfiguration _configuration;
    private CocManualApprovalsService _service;

    [SetUp]
    public void Setup()
    {
        _configuration = new CocApprovalsConfiguration
        {
            LockedManualFields = new List<string> { "StartDate", "Cost" }
        };

        _service = new CocManualApprovalsService(_configuration);
    }

    [Test]
    public void IsFieldLockedForLearner_ShouldReturnFalse_WhenLockedManualFieldsIsNull()
    {
        _configuration.LockedManualFields = null;

        var result = _service.IsFieldLockedForLearner("StartDate", true);

        result.Should().BeFalse();
    }

    [Test]
    public void IsFieldLockedForLearner_ShouldReturnTrue_WhenOnServicePaymentsIsConfigured()
    {
        var result = _service.IsFieldLockedForLearner("StartDate", true);

        result.Should().BeTrue();
    }

    [Test]
    public void IsFieldLockedForProvider_ShouldReturnTrue_WhenFieldMatchDiffersByCase()
    {
        var result = _service.IsFieldLockedForLearner("startdate", true);

        result.Should().BeTrue();
    }

    [Test]
    public void IsFieldLockedForProvider_ShouldReturnFalse_WhenFieldIsNotConfigured()
    {
        var result = _service.IsFieldLockedForLearner("EndDate", true);

        result.Should().BeFalse();
    }
    [TestCase(null, false)]
    [TestCase(false, false)]
    [TestCase(true, true)]
    public void IsFieldLockedForProvider_ShouldReturnExpected_WhenOnServicePaymentsIsSet(bool? onServicePayments, bool expected)
    {
        var result = _service.IsFieldLockedForLearner("StartDate", onServicePayments);

        result.Should().Be(expected);
    }
}