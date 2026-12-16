using SFA.DAS.CommitmentsV2.Application.Queries.GetApprenticeships.Search.Services.Parameters;
using SFA.DAS.CommitmentsV2.Extensions;
using SFA.DAS.CommitmentsV2.Models;
using SFA.DAS.CommitmentsV2.Types;

namespace SFA.DAS.CommitmentsV2.UnitTests.Extensions.QueryableApprenticeshipsExtensions
{
    public class WhenGettingEmployerApprenticeshipsWithOrWithoutAlerts
    {
        private IQueryable<Apprenticeship> _apprenticeships;
        private readonly ApprenticeshipSearchParameters _parameters = new ApprenticeshipSearchParameters { EmployerAccountId = 1 };

        [SetUp]
        public void Arrange()
        {
            _apprenticeships = GetTestData();
        }

        [Test]
        public void ThenWillReturnApprenticeshipsWithAlerts()
        {
            //Act
            var result = _apprenticeships.WithAlerts(true, _parameters).ToList();

            //Assert
            Assert.That(result, Has.Count.EqualTo(3));
            Assert.Multiple(() =>
            {
                Assert.That(result[0].Id, Is.EqualTo(1));
                Assert.That(result[1].Id, Is.EqualTo(3));
                Assert.That(result[2].Id, Is.EqualTo(10));
            });
        }

        [Test]
        public void ThenWillReturnApprenticeshipsWithoutAlerts()
        {
            //Act
            var result = _apprenticeships.WithAlerts(false, _parameters).ToList();

            //Assert
            Assert.That(result, Has.Count.EqualTo(7));

            Assert.Multiple(() =>
            {
                Assert.That(result[0].Id, Is.EqualTo(2));
                Assert.That(result[1].Id, Is.EqualTo(4));
                Assert.That(result[2].Id, Is.EqualTo(5));
                Assert.That(result[3].Id, Is.EqualTo(6));
                Assert.That(result[4].Id, Is.EqualTo(7));
                Assert.That(result[5].Id, Is.EqualTo(9));
                Assert.That(result[6].Id, Is.EqualTo(11));
            });
        }

        [Test]
        public void ThenCountsAnIlrWithdrawalReversalAsAnEmployerAlert()
        {
            var apprenticeship = _apprenticeships.Single(record => record.Id == 2);
            apprenticeship.RevertIlrWithdrawal();

            Assert.That(_apprenticeships.WithAlerts(true, _parameters), Does.Contain(apprenticeship));
            Assert.That(_apprenticeships.WithAlerts(false, _parameters), Does.Not.Contain(apprenticeship));
        }

        private static IQueryable<Apprenticeship> GetTestData()
        {
            var apprenticeships = new List<Apprenticeship>
            {
                new Apprenticeship
                {
                    Id = 1,
                    DataLockStatus = new List<DataLockStatus>
                    {
                        new DataLockStatus
                        {
                            IsResolved = false,
                            Status = Status.Fail,
                            EventStatus = EventStatus.New,
                            TriageStatus = TriageStatus.Change
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.AutoApproved } } }
                    }
                },
                new Apprenticeship {Id = 2, ApprovalRequests = new List<ApprovalRequest>() { new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerApproved } } } }},
                new Apprenticeship
                {
                    Id = 3,
                    ApprenticeshipUpdate = new List<ApprenticeshipUpdate>
                    {
                        new ApprenticeshipUpdate
                        {
                            Status = ApprenticeshipUpdateStatus.Pending,
                            Originator = Originator.Provider
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.AutoApproved } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 4,
                    DataLockStatus = new List<DataLockStatus>
                    {
                        new DataLockStatus
                        {
                            IsResolved = true,
                            Status = Status.Fail,
                            EventStatus = EventStatus.New
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerRejected } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 5,
                    DataLockStatus = new List<DataLockStatus>
                    {
                        new DataLockStatus
                        {
                            IsResolved = false,
                            Status = Status.Pass,
                            EventStatus = EventStatus.New
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerRejected } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 6,
                    DataLockStatus = new List<DataLockStatus>
                    {
                        new DataLockStatus
                        {
                            IsResolved = false,
                            Status = Status.Fail,
                            EventStatus = EventStatus.Removed
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerRejected } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 7,
                    ApprenticeshipUpdate = new List<ApprenticeshipUpdate>
                    {
                        new ApprenticeshipUpdate
                        {
                            Status = ApprenticeshipUpdateStatus.Deleted,
                            Originator = Originator.Provider
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerApproved } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 8,
                    ApprenticeshipUpdate = new List<ApprenticeshipUpdate>
                    {
                        new ApprenticeshipUpdate
                        {
                            Status = ApprenticeshipUpdateStatus.Pending,
                            Originator = Originator.Unknown
                        }
                    },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerApproved } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 9,
                    DataLockStatus = new List<DataLockStatus>
                        {
                            new DataLockStatus
                            {
                                ErrorCode = DataLockErrorCode.Dlock03,
                                TriageStatus = TriageStatus.Unknown,
                                IsResolved = false
                            }
                        },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerApproved } } }
                    }
                },
                new Apprenticeship
                {
                    Id = 10,
                    OverlappingTrainingDateRequests = new List<OverlappingTrainingDateRequest>
                        {
                            new OverlappingTrainingDateRequest
                            {
                                Status = OverlappingTrainingDateRequestStatus.Pending,
                            }
                        },
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.AutoApproved } } }
                    }
                }                ,
                new Apprenticeship
                {
                    Id = 11,
                    ApprovalRequests = new List<ApprovalRequest>()
                    {
                         new ApprovalRequest() { Id = Guid.NewGuid(), Items = { new ApprovalFieldRequest() { Status = CocApprovalItemStatus.EmployerRejected } } }
                    }
                }
            }.AsQueryable();
            return apprenticeships;
        }
    }
}