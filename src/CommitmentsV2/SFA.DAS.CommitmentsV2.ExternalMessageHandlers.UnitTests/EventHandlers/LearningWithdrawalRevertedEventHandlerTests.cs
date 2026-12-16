using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NServiceBus;
using NUnit.Framework;
using SFA.DAS.CommitmentsV2.Configuration;
using SFA.DAS.CommitmentsV2.Data;
using SFA.DAS.CommitmentsV2.Domain.Entities;
using SFA.DAS.CommitmentsV2.Domain.Interfaces;
using SFA.DAS.CommitmentsV2.Exceptions;
using SFA.DAS.CommitmentsV2.ExternalHandlers.EventHandlers;
using SFA.DAS.CommitmentsV2.ExternalHandlers.Services.Interface;
using SFA.DAS.CommitmentsV2.Messages.Commands;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Shared.Interfaces;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Learning.Types;

namespace SFA.DAS.CommitmentsV2.ExternalHandlers.UnitTests.EventHandlers;

public class LearningWithdrawalRevertedEventHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StopDate = new(2026, 10, 1);
    private const long ApprenticeshipId = 123;
    private const string Uln = "1234567890";

    private ProviderCommitmentsDbContext _db;
    private LearningWithdrawalRevertedEventHandler _handler;
    private LearningWithdrawalRevertedEvent _message;
    private CommitmentsV2Configuration _configuration;
    private Mock<IOverlapCheckService> _overlap;
    private Mock<IWithDrawalNotificationToEmployerService> _notification;
    private Mock<IMessageHandlerContext> _context;

    [SetUp]
    public void SetUp()
    {
        _db = new ProviderCommitmentsDbContext(new DbContextOptionsBuilder<ProviderCommitmentsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), options => options.EnableNullChecks(false))
            .Options);
        _message = new LearningWithdrawalRevertedEvent
        {
            ApprovalsApprenticeshipId = ApprenticeshipId,
            LearningKey = Guid.NewGuid()
        };
        _configuration = new CommitmentsV2Configuration { LearningWithdrawalsIsActive = true };
        _overlap = new Mock<IOverlapCheckService>();
        _overlap.Setup(service => service.CheckForOverlaps(Uln, It.IsAny<CourseDateRange>(), ApprenticeshipId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OverlapCheckResult(false, false));
        _notification = new Mock<IWithDrawalNotificationToEmployerService>();
        _context = new Mock<IMessageHandlerContext>();
        _handler = new LearningWithdrawalRevertedEventHandler(
            new Lazy<ProviderCommitmentsDbContext>(() => _db),
            Mock.Of<ICurrentDateTime>(clock => clock.UtcNow == Now),
            _overlap.Object,
            _configuration,
            Mock.Of<ILogger<LearningWithdrawalRevertedEventHandler>>(),
            _notification.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
    }

    [TestCase(ApprenticeshipStatus.Live, PaymentStatus.Active, "Status change from Stopped to Live")]
    [TestCase(ApprenticeshipStatus.WaitingToStart, PaymentStatus.Active, "Status change from Stopped to Waiting to start")]
    [TestCase(ApprenticeshipStatus.Paused, PaymentStatus.Paused, "Status change from Stopped to Paused")]
    [TestCase(ApprenticeshipStatus.Completed, PaymentStatus.Completed, "ILR withdrawal reversed, status remains Completed")]
    public async Task WhenTheStopIsRemoved_TheStatusIsRestoredAndEmployerIsNotified(
        ApprenticeshipStatus expectedStatus, PaymentStatus expectedPaymentStatus, string expectedHistory)
    {
        var apprenticeship = await SeedApprenticeship();
        apprenticeship.PaymentFreezeDate = StopDate;
        apprenticeship.MadeRedundant = true;
        if (expectedStatus == ApprenticeshipStatus.WaitingToStart)
        {
            apprenticeship.StartDate = Now.AddMonths(1).Date;
            apprenticeship.StopDate = apprenticeship.StartDate;
        }
        if (expectedStatus == ApprenticeshipStatus.Paused)
        {
            apprenticeship.PauseDate = StopDate.AddMonths(-1);
        }
        if (expectedStatus == ApprenticeshipStatus.Completed)
        {
            apprenticeship.PaymentStatus = PaymentStatus.Completed;
            apprenticeship.CompletionDate = StopDate.AddMonths(1);
            apprenticeship.PauseDate = StopDate.AddMonths(-1);
        }
        await _db.SaveChangesAsync();

        await Handle();
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        var saved = await _db.Apprenticeships.SingleAsync();

        saved.StopDate.Should().BeNull();
        saved.WithdrawnReasonCode.Should().BeNull();
        saved.MadeRedundant.Should().BeNull();
        saved.PaymentFreezeDate.Should().Be(StopDate);
        saved.PaymentStatus.Should().Be(expectedPaymentStatus);
        saved.GetApprenticeshipStatus(Now).Should().Be(expectedStatus);
        saved.IlrWithdrawalReverted.Should().BeTrue();

        var expectedEnd = apprenticeship.CompletionDate ?? apprenticeship.EndDate;
        _overlap.Verify(service => service.CheckForOverlaps(Uln,
            It.Is<CourseDateRange>(range => range.From == apprenticeship.StartDate && range.To == expectedEnd && !range.HasWithdrawn),
            ApprenticeshipId, It.IsAny<CancellationToken>()), Times.Once);
        VerifyHistory(LearningChangeType.AutoApproved, expectedHistory);
        _notification.Verify(service => service.SendWithdrawalReversalNotificationToEmployer(ApprenticeshipId, _context.Object), Times.Once);
    }

    [Test]
    public async Task WhenTheRestoredDatesOverlap_TheStopRemainsAndRejectionIsRecorded()
    {
        var apprenticeship = await SeedApprenticeship();
        apprenticeship.CompletionDate = apprenticeship.EndDate.Value.AddMonths(1);
        _overlap.Setup(service => service.CheckForOverlaps(Uln,
            It.Is<CourseDateRange>(range => range.From == apprenticeship.StartDate && range.To == apprenticeship.EndDate),
            ApprenticeshipId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OverlapCheckResult(true, true));

        await Handle();

        apprenticeship.StopDate.Should().Be(StopDate);
        apprenticeship.PaymentStatus.Should().Be(PaymentStatus.Withdrawn);
        apprenticeship.WithdrawnReasonCode.Should().Be(12);
        apprenticeship.IlrWithdrawalReverted.Should().BeFalse();
        VerifyHistory(LearningChangeType.Rejected, "ILR withdrawal reversal was not applied because of a ULN overlap");
        _notification.VerifyNoOtherCalls();
        _context.Verify(context => context.Publish(It.IsAny<object>(), It.IsAny<PublishOptions>()), Times.Never);
    }

    [Test]
    public async Task WhenTheReversalIsReplayed_TheEmployerIsOnlyNotifiedOnce()
    {
        await SeedApprenticeship();

        await Handle();
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        await Handle();

        VerifyHistory(LearningChangeType.AutoApproved, "Status change from Stopped to Live");
        _notification.Verify(service => service.SendWithdrawalReversalNotificationToEmployer(ApprenticeshipId, _context.Object), Times.Once);
    }

    [Test]
    public async Task WhenTheRecordHasNoStopDate_TheEventHasNoSideEffects()
    {
        var apprenticeship = await SeedApprenticeship();
        apprenticeship.StopDate = null;

        await Handle();

        apprenticeship.StopDate.Should().BeNull();
        VerifyNoSideEffects();
    }

    [Test]
    public async Task WhenTheEmployerStoppedTheRecord_TheStopRemains()
    {
        var apprenticeship = await SeedApprenticeship();
        apprenticeship.WithdrawnReasonCode = null;

        await Handle();

        apprenticeship.StopDate.Should().Be(StopDate);
        VerifyNoSideEffects();
    }

    [Test]
    public async Task WhenAContinuationAlreadyExists_TheStopRemains()
    {
        var apprenticeship = await SeedApprenticeship();
        _db.DraftApprenticeships.Add(new DraftApprenticeship
        {
            ContinuationOfId = apprenticeship.Id,
            Cohort = new Cohort { EmployerAccountId = 11 }
        });
        await _db.SaveChangesAsync();

        await Handle();

        apprenticeship.StopDate.Should().Be(StopDate);
        VerifyNoSideEffects();
    }

    [Test]
    public async Task WhenTheFeatureIsDisabled_TheEventIsIgnored()
    {
        _configuration.LearningWithdrawalsIsActive = false;

        await Handle();

        VerifyNoSideEffects();
    }

    [Test]
    public void WhenTheRecordDoesNotExist_AnExceptionIsRaised()
    {
        Assert.ThrowsAsync<BadRequestException>(Handle);
        VerifyNoSideEffects();
    }

    private Task Handle() => _handler.Handle(_message, _context.Object);

    private async Task<Apprenticeship> SeedApprenticeship()
    {
        var apprenticeship = new Apprenticeship
        {
            Id = ApprenticeshipId,
            Cohort = new Cohort { EmployerAccountId = 10, AccountLegalEntity = new AccountLegalEntity() },
            Uln = Uln,
            StartDate = StopDate.AddMonths(-2),
            EndDate = StopDate.AddMonths(8)
        };
        apprenticeship.SetIlrWithdrawn(StopDate, 12);
        _db.Apprenticeships.Add(apprenticeship);
        await _db.SaveChangesAsync();
        return apprenticeship;
    }

    private void VerifyHistory(LearningChangeType changeType, string description)
    {
        _context.Verify(context => context.Send(It.Is<StoreLearningHistoryCommand>(command =>
            command.ApprenticeshipId == ApprenticeshipId &&
            command.LearningKey == _message.LearningKey &&
            command.Source == LearningSourceType.ILRStatusChange &&
            command.ChangeType == changeType &&
            command.AppliedDate == Now &&
            command.Description == description), It.IsAny<SendOptions>()), Times.Once);
    }

    private void VerifyNoSideEffects()
    {
        _overlap.VerifyNoOtherCalls();
        _notification.VerifyNoOtherCalls();
        _context.Verify(context => context.Send(It.IsAny<object>(), It.IsAny<SendOptions>()), Times.Never);
    }
}
