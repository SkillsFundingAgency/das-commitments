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
public class PreEmploymentVerificationFailedEventHandlerTests
{
    private static readonly DateTime Now = new(2026, 11, 17, 11, 0, 0, DateTimeKind.Utc);
    private ProviderCommitmentsDbContext _db;
    private PreEmploymentVerificationFailedEventHandler _handler;
    private PreEmploymentVerificationFailed _message;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _handler = new PreEmploymentVerificationFailedEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            Mock.Of<ILogger<PreEmploymentVerificationFailedEventHandler>>());
        _message = new PreEmploymentVerificationFailed
        {
            EventId = Guid.NewGuid(),
            ApprenticeshipId = 2321,
            UKPRN = 10012345,
            ULN = 1234567890,
            EmployerAccountIdentifier = 322131,
            FailureId = 1,
            EVSCorrelationId = Guid.NewGuid()
        };
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Handle_WhenHiringPaymentExists_SetsFailedStatusAndUpdatesTimestamp([Values] HiringPaymentStatus status)
    {
        await SeedApprenticeship();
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

        await HandleAndSave();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.Status.Should().Be(HiringPaymentStatus.PreEmploymentVerificationFailed);
        ((short)saved.Status).Should().Be(8);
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
