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

namespace SFA.DAS.CommitmentsV2.ExternalHandlers.UnitTests.EventHandlers;

[TestFixture]
public class PreEmploymentVerificationCompletedEventHandlerTests
{
    private const long ApprenticeshipId = 2321;
    private static readonly DateTime Now = new(2026, 11, 17, 11, 0, 0, DateTimeKind.Utc);
    private ProviderCommitmentsDbContext _db;
    private PreEmploymentVerificationCompletedEventHandler _handler;
    private PreEmploymentVerificationCompleted _message;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _handler = new PreEmploymentVerificationCompletedEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            Mock.Of<ILogger<PreEmploymentVerificationCompletedEventHandler>>());
        _message = new PreEmploymentVerificationCompleted
        {
            ApprenticeshipId = ApprenticeshipId,
            CompletionTime = Now.AddMinutes(-10)
        };
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Handle_WhenHiringPaymentExists_UpdatesStatusAndTimestamp(
        [Values] bool notEmployed, [Values] HiringPaymentStatus previousStatus)
    {
        _message.NotEmployed = notEmployed;
        var created = Now.AddDays(-2);
        _db.Apprenticeships.Add(CreateApprenticeship());
        _db.HiringPayments.Add(new HiringPayment
        {
            ApprenticeshipId = ApprenticeshipId,
            Status = previousStatus,
            Created = created,
            Updated = Now.AddDays(-1)
        });
        await SaveChanges();

        await _handler.Handle(_message, Mock.Of<IMessageHandlerContext>());
        await SaveChanges();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.ApprenticeshipId.Should().Be(ApprenticeshipId);
        ((short)saved.Status).Should().Be(notEmployed ? (short)2 : (short)3);
        saved.Updated.Should().Be(Now);
        saved.Created.Should().Be(created);
    }

    [Test]
    public async Task Handle_WhenHiringPaymentDoesNotExist_FailsWithoutCreatingOne()
    {
        _db.Apprenticeships.Add(CreateApprenticeship());
        await SaveChanges();

        Assert.ThrowsAsync<DomainException>(() => _handler.Handle(_message, Mock.Of<IMessageHandlerContext>()));
        _db.HiringPayments.Should().BeEmpty();
    }

    [Test]
    public void Handle_WhenApprenticeshipDoesNotExist_FailsWithoutCreatingHiringPayment()
    {
        Assert.ThrowsAsync<DomainException>(() => _handler.Handle(_message, Mock.Of<IMessageHandlerContext>()));
        _db.HiringPayments.Should().BeEmpty();
    }

    private static Apprenticeship CreateApprenticeship() => new()
    {
        Id = ApprenticeshipId,
        Uln = "9123456789",
        Cohort = new Cohort
        {
            Id = 1,
            ProviderId = 10054321,
            EmployerAccountId = 123456
        }
    };

    private async Task SaveChanges()
    {
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }
}
