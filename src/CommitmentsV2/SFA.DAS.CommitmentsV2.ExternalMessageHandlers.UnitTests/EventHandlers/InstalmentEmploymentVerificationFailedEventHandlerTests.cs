using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NServiceBus;
using NUnit.Framework;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Domain.Exceptions;
using SFA.DAS.CommitmentsV2.ExternalHandlers.EventHandlers;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Payments.External.Messages.Events.HiringGrant;

namespace SFA.DAS.CommitmentsV2.ExternalMessageHandlers.UnitTests.EventHandlers;

[TestFixture]
public class InstalmentEmploymentVerificationFailedEventHandlerTests
{
    private static readonly DateTime Now = new(2027, 2, 15, 9, 27, 44, DateTimeKind.Utc);
    private ProviderCommitmentsDbContext _db;
    private InstalmentEmploymentVerificationFailedEventHandler _handler;
    private InstalmentEmploymentVerificationFailed _message;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _handler = new InstalmentEmploymentVerificationFailedEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            Mock.Of<ILogger<InstalmentEmploymentVerificationFailedEventHandler>>());
        _message = new InstalmentEmploymentVerificationFailed
        {
            ApprenticeshipId = 2321,
            UKPRN = 10012345,
            ULN = 1234567890,
            EmployerAccountIdentifier = 322131,
            FailureId = 1,
            FailureTime = Now,
            EVSCorrelationId = Guid.NewGuid(),
            InstalmentNumber = 1
        };
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [TestCase(1, HiringPaymentStatus.FirstInstalmentEmploymentVerificationFailed, 9)]
    [TestCase(2, HiringPaymentStatus.SecondInstalmentEmploymentVerificationFailed, 10)]
    public async Task Handle_WhenHiringPaymentExists_UpdatesStatusAndTimestamp(int instalmentNumber, HiringPaymentStatus expectedStatus, short expectedValue)
    {
        _message.InstalmentNumber = instalmentNumber;
        await SeedApprenticeship();
        var existing = await SeedHiringPayment(HiringPaymentStatus.PassedPreEmploymentCheck);

        await HandleAndSave();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.Status.Should().Be(expectedStatus);
        ((short)saved.Status).Should().Be(expectedValue);
        saved.Updated.Should().Be(Now);
        saved.Created.Should().Be(existing.Created);
    }

    [Test]
    public async Task Handle_WhenNoHiringPaymentExists_FailsWithoutAddingHiringPayment()
    {
        await SeedApprenticeship();

        Assert.ThrowsAsync<DomainException>(HandleAndSave);
        _db.HiringPayments.Should().BeEmpty();
    }

    [Test]
    public void Handle_WhenApprenticeshipDoesNotExist_FailsWithoutAddingHiringPayment()
    {
        Assert.ThrowsAsync<DomainException>(HandleAndSave);
        _db.HiringPayments.Should().BeEmpty();
    }

    [Test]
    public async Task Handle_WhenInstalmentNumberIsUnsupported_FailsWithoutUpdatingHiringPayment()
    {
        _message.InstalmentNumber = 3;
        await SeedApprenticeship();
        var existing = await SeedHiringPayment(HiringPaymentStatus.PassedPreEmploymentCheck);

        Assert.ThrowsAsync<DomainException>(HandleAndSave);

        var saved = await _db.HiringPayments.SingleAsync();
        saved.Status.Should().Be(existing.Status);
        saved.Updated.Should().Be(existing.Updated);
    }

    private async Task<HiringPayment> SeedHiringPayment(HiringPaymentStatus status)
    {
        var existing = new HiringPayment
        {
            ApprenticeshipId = _message.ApprenticeshipId,
            Status = status,
            Created = Now.AddDays(-2),
            Updated = Now.AddDays(-1)
        };
        _db.HiringPayments.Add(existing);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return existing;
    }

    private async Task SeedApprenticeship()
    {
        var apprenticeship = new Apprenticeship
        {
            Id = _message.ApprenticeshipId,
            Uln = "9123456789",
            Cohort = new Cohort
            {
                Id = 1,
                ProviderId = 10054321,
                EmployerAccountId = 123456
            }
        };
        _db.Apprenticeships.Add(apprenticeship);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }

    private async Task HandleAndSave()
    {
        await _handler.Handle(_message, Mock.Of<IMessageHandlerContext>());
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }
}