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
public class RequestingInstalmentEmploymentVerificationEventHandlerTests
{
    private const long ApprenticeshipId = 2321;
    private static readonly DateTime Now = new(2027, 2, 15, 9, 27, 44, DateTimeKind.Utc);
    private static readonly DateTime Created = Now.AddDays(-2);
    private static readonly DateTime PreviousUpdate = Now.AddDays(-1);

    private ProviderCommitmentsDbContext _db;
    private RequestingInstalmentEmploymentVerificationEventHandler _handler;
    private RequestingInstalmentEmploymentVerification _message;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _handler = new RequestingInstalmentEmploymentVerificationEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            Mock.Of<ILogger<RequestingInstalmentEmploymentVerificationEventHandler>>());
        _message = new RequestingInstalmentEmploymentVerification
        {
            ApprenticeshipId = ApprenticeshipId,
            InstalmentNumber = 2,
            RequestTime = Now
        };
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [Test]
    public async Task Handle_WhenSecondInstalmentRequested_UpdatesStatusAndTimestampFromAnyExistingStatus([Values] HiringPaymentStatus previousStatus)
    {
        await SeedHiringPayment(previousStatus);

        await Handle();
        await SaveChanges();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.ApprenticeshipId.Should().Be(ApprenticeshipId);
        saved.Status.Should().Be(HiringPaymentStatus.CheckingEligibilityForSecondPayment);
        ((short)saved.Status).Should().Be(11);
        saved.Created.Should().Be(Created);
        saved.Updated.Should().Be(Now);
    }

    [Test]
    public async Task Handle_WhenFirstInstalmentRequested_LeavesHiringPaymentUnchanged()
    {
        _message.InstalmentNumber = 1;
        await SeedHiringPayment(HiringPaymentStatus.PassedPreEmploymentCheck);

        await Handle();
        await SaveChanges();

        var saved = await _db.HiringPayments.SingleAsync();
        saved.Status.Should().Be(HiringPaymentStatus.PassedPreEmploymentCheck);
        saved.Created.Should().Be(Created);
        saved.Updated.Should().Be(PreviousUpdate);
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

    private Task Handle() => _handler.Handle(_message, Mock.Of<IMessageHandlerContext>());

    private async Task SeedHiringPayment(HiringPaymentStatus status)
    {
        _db.Apprenticeships.Add(CreateApprenticeship());
        _db.HiringPayments.Add(new HiringPayment
        {
            ApprenticeshipId = ApprenticeshipId,
            Status = status,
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
