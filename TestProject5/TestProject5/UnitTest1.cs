using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;
using Moq;

using BudgetPlanner.Core.Models;
using BudgetPlanner.Core.Services;
using BudgetPlanner.Core.Interfaces;
using BudgetPlanner.UI.ViewModels;

namespace BudgetPlanner.Tests
{
    public class BudgetLogicTests
    {
      

        [Fact]
        public void CalculateRemaining_WhenNoExpenses_ReturnsFullLimit()
        {
            var service = new BudgetCalculatorService();
            decimal limit = 10000;
            var expenses = new List<Purchase>();

            var result = service.CalculateRemaining(limit, expenses);
            result.Should().Be(10000);
        }

        [Fact]
        public void CalculateRemaining_WithExpenses_ReturnsCorrectDifference()
        {
            var service = new BudgetCalculatorService();
            decimal limit = 5000;
            var expenses = new List<Purchase>
            {
                new Purchase { Amount = 1500, Type = RecordType.Actual },
                new Purchase { Amount = 2000, Type = RecordType.Actual }
            };

            var result = service.CalculateRemaining(limit, expenses);
            result.Should().Be(1500);
        }

        [Theory]
        [InlineData(1000, 900, 0.9, true)]
        [InlineData(1000, 890, 0.9, false)]
        [InlineData(1000, 1000, 0.9, true)]
        public void IsApproachingLimit_ChecksThresholdCorrectly(decimal limit, decimal spent, double threshold, bool expected)
        {
            var service = new BudgetCalculatorService();
            var expenses = new List<Purchase> { new Purchase { Amount = spent } };
            var result = service.IsApproachingLimit(limit, expenses, threshold);
            result.Should().Be(expected);
        }

        [Fact]
        public void CanTransitionStatus_BasicRules_WorkCorrectly()
        {
            var service = new BudgetCalculatorService();

            bool canBuyFromPlan = false;
            try { canBuyFromPlan = service.CanTransitionStatus(Status.Planned, Status.Bought); } catch { }
            canBuyFromPlan.Should().BeTrue("Из запланированного можно купить");

            bool canDeferFromPlan = false;
            try { canDeferFromPlan = service.CanTransitionStatus(Status.Planned, Status.Deferred); } catch { }
            canDeferFromPlan.Should().BeTrue("Из запланированного можно отложить");

            bool cannotChangeBought = true;
            try
            {
                bool result = service.CanTransitionStatus(Status.Bought, Status.Planned);
                cannotChangeBought = !result; 
            }
            catch
            {
                cannotChangeBought = true;
            }
            cannotChangeBought.Should().BeTrue("Купленный товар нельзя изменить");
        }

        [Fact]
        public void ValidateDates_ExecutionBeforePlan_ReturnsFalse()
        {
            var service = new BudgetCalculatorService();
            var planDate = new DateTime(2023, 12, 10);
            var execDate = new DateTime(2023, 12, 05);

            var result = service.ValidateDates(planDate, execDate);
            result.Should().BeFalse();
        }

        [Fact]
        public void ValidateDates_NullExecutionDate_ReturnsTrue()
        {
            var service = new BudgetCalculatorService();
            var planDate = new DateTime(2023, 12, 10);
            DateTime? execDate = null;

            var result = service.ValidateDates(planDate, execDate);
            result.Should().BeTrue();
        }

       
        [Fact]
        public async Task MarkAsBoughtCommand_InvalidStatus_DoesNotCallRepository()
        {
            var mockRepo = new Mock<IPurchaseRepository>();
            var calculator = new BudgetCalculatorService();
            var viewModel = new MainViewModel(mockRepo.Object, calculator);

            var alreadyBoughtItem = new Purchase
            {
                Id = 99,
                Name = "Уже купленный товар",
                Status = Status.Bought
            };
            viewModel.PlannedPurchases.Add(alreadyBoughtItem);

            if (viewModel.MarkAsBoughtCommand is AsyncRelayCommand<int> asyncCmd)
            {
                await asyncCmd.ExecuteAsync(99);
            }
            else
            {
                viewModel.MarkAsBoughtCommand.Execute(99);
                await Task.Delay(100);
            }

            mockRepo.Verify(r => r.UpdateStatusAsync(It.IsAny<int>(), It.IsAny<Status>()), Times.Never);
        }

        [Fact]
        public async Task LoadDataCommand_CallsRepositoryAndUpdatesCollection()
        {
            var mockRepo = new Mock<IPurchaseRepository>();
            var calculator = new BudgetCalculatorService();
            var viewModel = new MainViewModel(mockRepo.Object, calculator);

            var fakeData = new List<Purchase>
            {
                new Purchase { Id = 1, Name = "Test Item 1", Status = Status.Planned, Amount = 100 },
                new Purchase { Id = 2, Name = "Test Item 2", Status = Status.Planned, Amount = 200 }
            };

            mockRepo.Setup(r => r.GetPlannedPurchasesAsync()).ReturnsAsync(fakeData);
            mockRepo.Setup(r => r.GetBudgetLimitAsync(It.IsAny<Category>())).ReturnsAsync(new BudgetLimit { MonthlyLimit = 10000 });
            mockRepo.Setup(r => r.GetActualPurchasesAsync()).ReturnsAsync(new List<Purchase>());

            if (viewModel.LoadDataCommand is AsyncRelayCommand cmd)
            {
                await cmd.ExecuteAsync(null);
            }
            else
            {
                viewModel.LoadDataCommand.Execute(null);
                await Task.Delay(100);
            }

            mockRepo.Verify(r => r.GetPlannedPurchasesAsync(), Times.Once);
            viewModel.PlannedPurchases.Count.Should().Be(2);
            viewModel.PlannedPurchases.First().Name.Should().Be("Test Item 1");
            viewModel.TotalPlannedAmount.Should().Be(300);
        }

        [Fact]
        public void ViewModel_InitializesWithEmptyCollection()
        {
            var mockRepo = new Mock<IPurchaseRepository>();
            var calculator = new BudgetCalculatorService();

            var viewModel = new MainViewModel(mockRepo.Object, calculator);

            viewModel.PlannedPurchases.Should().NotBeNull();
            viewModel.PlannedPurchases.Should().BeEmpty();
            viewModel.StatusMessage.Should().Contain("Готов к работе");
        }
    }
}