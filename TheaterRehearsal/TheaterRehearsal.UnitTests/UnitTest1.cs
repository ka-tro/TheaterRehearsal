using Moq;
using System.Timers;
using TheaterRehearsal.Models;
using TheaterRehearsal.Repositories;
using TheaterRehearsal.Services;
using Xunit;

namespace TheaterRehearsal.UnitTests
{
    public class RehearsalSchedulerServiceTests
    {
        private readonly Mock<IRehearsalRepository> _rehearsalRepoMock;
        private readonly Mock<IUnavailabilityRepository> _unavailabilityRepoMock;
        private readonly Mock<IDirectorRepository> _directorRepoMock;
        private readonly Mock<IActorRepository> _actorRepoMock;
        private readonly RehearsalSchedulerService _service;

        private readonly DateTime _baseDate = new DateTime(2026, 12, 15);

        public RehearsalSchedulerServiceTests()
        {
            _rehearsalRepoMock = new Mock<IRehearsalRepository>();
            _unavailabilityRepoMock = new Mock<IUnavailabilityRepository>();
            _directorRepoMock = new Mock<IDirectorRepository>();
            _actorRepoMock = new Mock<IActorRepository>();

            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<UnavailableSlot>());

            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>());

            _service = new RehearsalSchedulerService(
                _rehearsalRepoMock.Object,
                _unavailabilityRepoMock.Object,
                _directorRepoMock.Object,
                _actorRepoMock.Object);
        }

        private Director CreateDirector(int id = 1, string surname = "Ковальчук", string name = "Олександр") =>
            new Director { Id = id, Surname = surname, Name = name, Email = "dir@theater.ua", PhoneNumber = "0670000001" };

        private List<Actor> CreateDefaultActors() => new List<Actor>
        {
            new Actor { Id = 1, Surname = "Бондаренко", Name = "Тарас", Role = "Гамлет", IsActive = true },
            new Actor { Id = 2, Surname = "Савченко", Name = "Олена", Role = "Офелія", IsActive = true },
            new Actor { Id = 3, Surname = "Ткаченко", Name = "Максим", Role = "Клавдій", IsActive = true },
            new Actor { Id = 4, Surname = "Кравчук", Name = "Наталія", Role = "Гертруда", IsActive = true }
        };

        [Fact]
        public async Task ValidateSlotAsync_EndTimeBeforeOrEqualStartTime_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(12);
            DateTime end = _baseDate.AddHours(11);

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.NotNull(result.ErrorMessage);
            Assert.Contains("пізнішим за час початку", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_Duration29Minutes_BelowMinBoundary_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = start.AddMinutes(29);

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Мінімальна тривалість репетиції становить 30 хв", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_DurationExactly30Minutes_OnMinBoundary_ReturnsSuccess()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = start.AddMinutes(30);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Null(result.ErrorMessage);
            Assert.Single(result.AvailableActorIds);
        }

        [Fact]
        public async Task ValidateSlotAsync_DurationExactly240Minutes_OnMaxBoundary_ReturnsSuccess()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = start.AddMinutes(240);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Empty(result.UnavailableActorNames);
        }

        [Fact]
        public async Task ValidateSlotAsync_Duration241Minutes_AboveMaxBoundary_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = start.AddMinutes(241);

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("не може перевищувати 240 хв", result.ErrorMessage);
        }


        [Fact]
        public async Task ValidateSlotAsync_DirectorNotFound_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(999)).ReturnsAsync((Director?)null);

            // Act
            var result = await _service.ValidateSlotAsync(999, start, end, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("режисера не знайдено", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_DirectorHasUnavailableSlot_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { Id = 1, DirectorId = 1, StartTime = start, EndTime = end, Reason = "Худрада театру" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Ковальчук Олександр недоступний", result.ErrorMessage);
            Assert.Contains("Худрада театру", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_DirectorHasOverlappingRehearsal_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(14);
            DateTime end = _baseDate.AddHours(16);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>
                {
                    new Rehearsal { Id = 10, Title = "Лісова пісня", DirectorId = 1, StartTime = start, EndTime = end }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Лісова пісня", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_TargetDirectorFreeWhileOtherDirectorBusy_ReturnsSuccess()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(14);
            DateTime end = _baseDate.AddHours(16);
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector(1));
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { Id = 5, DirectorId = 2, StartTime = start, EndTime = end, Reason = "Відрядження" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.AvailableActorIds.Count);
            Assert.NotEqual(0, result.AvailableActorIds.First());
        }

        [Fact]
        public async Task ValidateSlotAsync_DirectorBreak29Minutes_BelowBoundary_ReturnsFailure()
        {
            // Arrange
            DateTime prevEnd = _baseDate.AddHours(12);
            DateTime newStart = prevEnd.AddMinutes(29);
            DateTime newEnd = newStart.AddHours(2);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>
                {
                    new Rehearsal { Id = 1, Title = "Ранковий прогін", DirectorId = 1, StartTime = _baseDate.AddHours(10), EndTime = prevEnd }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, newStart, newEnd, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("перерва щонайменше 30 хв", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_DirectorBreakExactly30Minutes_OnBoundary_ReturnsSuccess()
        {
            // Arrange
            DateTime prevEnd = _baseDate.AddHours(12);
            DateTime newStart = prevEnd.AddMinutes(30);
            DateTime newEnd = newStart.AddHours(2);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>
                {
                    new Rehearsal { Id = 1, Title = "Ранковий прогін", DirectorId = 1, StartTime = _baseDate.AddHours(10), EndTime = prevEnd }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, newStart, newEnd, new List<int> { 1 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Null(result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_DirectorBreak60Minutes_ReturnsSuccess()
        {
            // Arrange
            DateTime prevEnd = _baseDate.AddHours(12);
            DateTime newStart = prevEnd.AddMinutes(60);
            DateTime newEnd = newStart.AddHours(2);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>
                {
                    new Rehearsal { Id = 1, Title = "Ранковий прогін", DirectorId = 1, StartTime = _baseDate.AddHours(10), EndTime = prevEnd }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, newStart, newEnd, new List<int> { 1, 2 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotEmpty(result.AvailableActorIds);
        }


        [Fact]
        public async Task ValidateSlotAsync_NoActorsInvited_ReturnsFailure()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int>(), SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Оберіть хоча б одного актора", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_InactiveActorInvited_ExcludesInactiveActor()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);
            var actors = new List<Actor>
            {
                new Actor { Id = 1, Surname = "Бондаренко", Name = "Тарас", Role = "Гамлет", IsActive = true },
                new Actor { Id = 2, Surname = "Лисенко", Name = "Марія", Role = "Стажист", IsActive = false }
            };

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(actors);

            // Act (Quorum = 1, щоб репетиція відбулася лише з активним актором)
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Quorum, 1);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Single(result.AvailableActorIds);
            Assert.Contains(1, result.AvailableActorIds);
            Assert.DoesNotContain(2, result.AvailableActorIds);
            Assert.Contains("Лисенко Марія", result.UnavailableActorNames);
        }

        [Fact]
        public async Task ValidateSlotAsync_ActorBusyInParallelRehearsal_ExcludesBusyActor()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(11);
            DateTime end = _baseDate.AddHours(13);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector(1));
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            _rehearsalRepoMock
                .Setup(r => r.GetOverlappingRehearsalsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Rehearsal>
                {
                    new Rehearsal
                    {
                        Id = 5,
                        Title = "Вокальна репетиція",
                        DirectorId = 2,
                        StartTime = start,
                        EndTime = end,
                        RehearsalActors = new List<RehearsalActor> { new RehearsalActor { ActorId = 3 } }
                    }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2, 3 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.AvailableActorIds.Count);
            Assert.DoesNotContain(3, result.AvailableActorIds);
            Assert.Contains("Ткаченко Максим", result.UnavailableActorNames);
        }

        [Fact]
        public async Task ValidateSlotAsync_MajorityMode_Exactly50PercentAvailable_OnBoundary_ReturnsFailure()
        {
            // Arrange: запрошено 4 актори, 2 зайняті -> доступно 2 із 4 (рівно 50%, не > 50%)
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { ActorId = 3, StartTime = start, EndTime = end, Reason = "Лікарняний" },
                    new UnavailableSlot { ActorId = 4, StartTime = start, EndTime = end, Reason = "Інша вистава" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2, 3, 4 }, SchedulingMode.Majority);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("правила більшості (> 50%)", result.ErrorMessage);
            Assert.Contains("2 із 4", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_MajorityMode_3Of4Available_ReturnsSuccess()
        {
            // Arrange: запрошено 4 актори, зайнятий лише 1 -> доступно 3 із 4 (75% > 50%)
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { ActorId = 4, StartTime = start, EndTime = end, Reason = "Інша вистава" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2, 3, 4 }, SchedulingMode.Majority);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(3, result.AvailableActorIds.Count);
        }

        [Fact]
        public async Task ValidateSlotAsync_QuorumMode_AvailableBelowQuorum_ReturnsFailure()
        {
            // Arrange: кворум = 3, доступно лише 2 актори
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { ActorId = 3, StartTime = start, EndTime = end, Reason = "Зйомки" },
                    new UnavailableSlot { ActorId = 4, StartTime = start, EndTime = end, Reason = "Зйомки" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2, 3, 4 }, SchedulingMode.Quorum, minQuorum: 3);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Не зібрано мінімальний кворум (3 акторів)", result.ErrorMessage);
        }

        [Fact]
        public async Task ValidateSlotAsync_QuorumMode_AvailableEqualsQuorum_OnBoundary_ReturnsSuccess()
        {
            // Arrange: кворум = 2, доступно рівно 2 із 4 (недостатньо для більшості, але рівно на межі кворуму)
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { ActorId = 3, StartTime = start, EndTime = end, Reason = "Зйомки" },
                    new UnavailableSlot { ActorId = 4, StartTime = start, EndTime = end, Reason = "Зйомки" }
                });

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2, 3, 4 }, SchedulingMode.Quorum, minQuorum: 2);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.AvailableActorIds.Count);
        }

        [Fact]
        public async Task ValidateSlotAsync_QuorumMode_QuorumGreaterThanInvited_ReturnsFailure()
        {
            // Arrange: запрошено 2 акторів, але кворум вказано 5
            DateTime start = _baseDate.AddHours(10);
            DateTime end = _baseDate.AddHours(12);

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            // Act
            var result = await _service.ValidateSlotAsync(1, start, end, new List<int> { 1, 2 }, SchedulingMode.Quorum, minQuorum: 5);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Некоректне значення кворуму (5)", result.ErrorMessage);
        }

        [Fact]
        public async Task ScheduleRehearsalAsync_ValidRehearsal_SavesOnlyAvailableActorsAndCallsAddOnce()
        {
            // Arrange
            DateTime start = _baseDate.AddHours(15);
            DateTime end = _baseDate.AddHours(17);
            var rehearsal = new Rehearsal
            {
                Title = "Сцена на балконі",
                DirectorId = 1,
                StartTime = start,
                EndTime = end,
                SchedulingMode = SchedulingMode.Majority
            };

            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());
            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(start, end))
                .ReturnsAsync(new List<UnavailableSlot>
                {
                    new UnavailableSlot { ActorId = 3, StartTime = start, EndTime = end, Reason = "Репетиція оркестру" }
                });

            // Act
            var result = await _service.ScheduleRehearsalAsync(rehearsal, new List<int> { 1, 2, 3 });

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(2, rehearsal.RehearsalActors.Count);
            Assert.All(rehearsal.RehearsalActors, ra => Assert.NotEqual(3, ra.ActorId));
            _rehearsalRepoMock.Verify(r => r.AddAsync(rehearsal), Times.Once);
        }

        [Fact]
        public async Task ScheduleRehearsalAsync_InvalidSlot_DoesNotCallRepositoryAddAsync()
        {
            // Arrange
            var rehearsal = new Rehearsal
            {
                Title = "Невдала спроба",
                DirectorId = 1,
                StartTime = _baseDate.AddHours(10),
                EndTime = _baseDate.AddHours(10).AddMinutes(15),
                SchedulingMode = SchedulingMode.Majority
            };

            // Act
            var result = await _service.ScheduleRehearsalAsync(rehearsal, new List<int> { 1, 2 });

            // Assert
            Assert.False(result.IsSuccess);
            _rehearsalRepoMock.Verify(r => r.AddAsync(It.IsAny<Rehearsal>()), Times.Never);
        }

        [Fact]
        public async Task FindOptimalSlotsAsync_RanksFullCastSlotsFirstAndExcludesBusyHours()
        {
            // Arrange:
            _directorRepoMock.Setup(r => r.GetDirectorByIdAsync(1)).ReturnsAsync(CreateDirector());
            _actorRepoMock.Setup(r => r.GetAllActorsAsync()).ReturnsAsync(CreateDefaultActors());

            _unavailabilityRepoMock
                .Setup(r => r.GetOverlappingSlotsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync((DateTime s, DateTime e) =>
                {
                    var slots = new List<UnavailableSlot>();
                    if (s < _baseDate.AddHours(12) && e > _baseDate.AddHours(9))
                    {
                        slots.Add(new UnavailableSlot { DirectorId = 1, StartTime = _baseDate.AddHours(9), EndTime = _baseDate.AddHours(12), Reason = "Збори" });
                    }
                    if (s < _baseDate.AddHours(14) && e > _baseDate.AddHours(12))
                    {
                        slots.Add(new UnavailableSlot { ActorId = 2, StartTime = _baseDate.AddHours(12), EndTime = _baseDate.AddHours(14), Reason = "Лікар" });
                    }
                    return slots;
                });

            // Act
            var suggestions = await _service.FindOptimalSlotsAsync(
                directorId: 1,
                date: _baseDate,
                durationMinutes: 120,
                invitedActorIds: new List<int> { 1, 2, 3 },
                mode: SchedulingMode.Majority);

            // Assert
            Assert.NotEmpty(suggestions);
            Assert.True(suggestions.First().IsFullCast);
            Assert.Equal(3, suggestions.First().AvailableActorsCount);
            Assert.False(suggestions.Last().IsFullCast);
            Assert.Equal(2, suggestions.Last().AvailableActorsCount);
            Assert.All(suggestions, slot => Assert.True(slot.StartTime >= _baseDate.AddHours(12)));
        }

        [Fact]
        public async Task FindOptimalSlotsAsync_InvalidDuration_ReturnsEmptyList()
        {
            // Arrange
            int invalidDuration = 15;

            // Act
            var suggestions = await _service.FindOptimalSlotsAsync(
                directorId: 1,
                date: _baseDate,
                durationMinutes: invalidDuration,
                invitedActorIds: new List<int> { 1, 2 },
                mode: SchedulingMode.Majority);

            // Assert
            Assert.Empty(suggestions);
        }
    }
}