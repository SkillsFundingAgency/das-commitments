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
public class InstalmentEmploymentVerificationCompletedEventHandlerTests
{
    private const long ApprenticeshipId = 2321;
    private static readonly DateTime Now = new(2027, 2, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Created = Now.AddDays(-2);
    private static readonly DateTime PreviousUpdate = Now.AddDays(-1);

    private static readonly (int InstalmentNumber, bool Employed, int Status)[] Outcomes =
    [
        (1, true, 4),
        (1, false, 5),
        (2, true, 6),
        (2, false, 7)
    ];

    private ProviderCommitmentsDbContext _db;
    private InstalmentEmploymentVerificationCompletedEventHandler _handler;
    private InstalmentEmploymentVerificationCompleted _message;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _handler = new InstalmentEmploymentVerificationCompletedEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            Mock.Of<ILogger<InstalmentEmploymentVerificationCompletedEventHandler>>());
        _message = new InstalmentEmploymentVerificationCompleted
        {
            ApprenticeshipId = ApprenticeshipId,
            InstalmentNumber = 1,
            Employed = true,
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
        [ValueSource(nameof(Outcomes))] (int InstalmentNumber, bool Employed, int Status) outcome,
        [Values] HiringPaymentStatus previousStatus)
    {
        _message.InstalmentNumber = outcome.InstalmentNumber;
        _message.Employed = outcome.Employed;
        await SeedHiringPayment(previousStatus);

        await Handle();
        await SaveChanges();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.ApprenticeshipId.Should().Be(ApprenticeshipId);
        ((int)saved.Status).Should().Be(outcome.Status);
        saved.Created.Should().Be(Created);
        saved.Updated.Should().Be(Now);
    }

    [Test]
    public async Task Handle_WhenHiringPaymentDoesNotExist_FailsWithoutCreatingOne()
    {
        _db.Apprenticeships.Add(CreateApprenticeship());
        await SaveChanges();

        Assert.ThrowsAsync<DomainException>(Handle);
        _db.HiringPayments.Should().BeEmpty();
    }

    [Test]
    public void Handle_WhenApprenticeshipDoesNotExist_FailsWithoutCreatingHiringPayment()
    {
        Assert.ThrowsAsync<DomainException>(Handle);
        _db.HiringPayments.Should().BeEmpty();
    }

    [TestCase(0)]
    [TestCase(3)]
    public async Task Handle_WhenInstalmentNumberIsInvalid_FailsWithoutUpdatingHiringPayment(int instalmentNumber)
    {
        await SeedHiringPayment(HiringPaymentStatus.PreEmploymentVerificationInProgress);
        _message.InstalmentNumber = instalmentNumber;

        Assert.ThrowsAsync<DomainException>(Handle);

        var existing = await _db.HiringPayments.SingleAsync();
        existing.Status.Should().Be(HiringPaymentStatus.PreEmploymentVerificationInProgress);
        existing.Updated.Should().Be(PreviousUpdate);
    }

    private Task Handle() => _handler.Handle(_message, Mock.Of<IMessageHandlerContext>());

    private async Task SeedHiringPayment(HiringPaymentStatus previousStatus)
    {
        _db.Apprenticeships.Add(CreateApprenticeship());
        _db.HiringPayments.Add(new HiringPayment
        {
            ApprenticeshipId = ApprenticeshipId,
            Status = previousStatus,
            Created = Created,
            Updated = PreviousUpdate
        });
        await SaveChanges();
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
