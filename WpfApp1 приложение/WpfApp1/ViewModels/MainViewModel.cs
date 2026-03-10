using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using BudgetPlanner.Core.Interfaces;
using BudgetPlanner.Core.Models;
using BudgetPlanner.Core.Services;

namespace BudgetPlanner.UI.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly IPurchaseRepository _repository;
        private readonly BudgetCalculatorService _calculator;

       
        private ObservableCollection<Purchase> _plannedPurchases = new();
        private ObservableCollection<string> _notifications = new();
        private int _budgetProgress;
        private string _budgetText = "0%";
        private string _budgetDetails = "0 / 0 ₽";
        private decimal _totalPlannedAmount;
        private decimal _totalActualAmount;
        private decimal _savingsAmount;
        private string _statusMessage = "Готов к работе";

        public event PropertyChangedEventHandler PropertyChanged;


        public ObservableCollection<Purchase> PlannedPurchases
        {
            get => _plannedPurchases;
            set { _plannedPurchases = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> Notifications
        {
            get => _notifications;
            set { _notifications = value; OnPropertyChanged(); }
        }

        public int BudgetProgress
        {
            get => _budgetProgress;
            set { _budgetProgress = value; OnPropertyChanged(); }
        }

        public string BudgetText
        {
            get => _budgetText;
            set { _budgetText = value; OnPropertyChanged(); }
        }

        public string BudgetDetails
        {
            get => _budgetDetails;
            set { _budgetDetails = value; OnPropertyChanged(); }
        }

        public decimal TotalPlannedAmount
        {
            get => _totalPlannedAmount;
            set { _totalPlannedAmount = value; OnPropertyChanged(); }
        }

        public decimal TotalActualAmount
        {
            get => _totalActualAmount;
            set { _totalActualAmount = value; OnPropertyChanged(); }
        }

        public decimal SavingsAmount
        {
            get => _savingsAmount;
            set { _savingsAmount = value; OnPropertyChanged(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }


        public ICommand LoadDataCommand { get; }
        public ICommand MarkAsBoughtCommand { get; }
        public ICommand AddPurchaseCommand { get; }

        public MainViewModel(IPurchaseRepository repository, BudgetCalculatorService calculator)
        {
            _repository = repository;
            _calculator = calculator;

            LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
            MarkAsBoughtCommand = new AsyncRelayCommand<int>(MarkAsBoughtAsync);
            AddPurchaseCommand = new RelayCommand(AddPurchaseExecute);

            Notifications.Add("Система запущена.");
        }


        private async Task LoadDataAsync()
        {
            StatusMessage = "Загрузка...";
            try
            {
                var plannedList = await _repository.GetPlannedPurchasesAsync();
                var actualList = await _repository.GetActualPurchasesAsync();

                PlannedPurchases = new ObservableCollection<Purchase>(plannedList);
                OnPropertyChanged(nameof(PlannedPurchases));

                TotalPlannedAmount = plannedList.Sum(p => p.Amount);
                TotalActualAmount = actualList.Sum(p => p.Amount);
                SavingsAmount = TotalPlannedAmount - TotalActualAmount;

                OnPropertyChanged(nameof(TotalPlannedAmount));
                OnPropertyChanged(nameof(TotalActualAmount));
                OnPropertyChanged(nameof(SavingsAmount));

                var limitEntity = await _repository.GetBudgetLimitAsync(Category.Products);
                decimal limit = limitEntity?.MonthlyLimit ?? 5000;
                var spent = actualList.Where(p => p.Category == Category.Products).Sum(p => p.Amount);
                decimal remaining = limit - spent;

                int percent = limit > 0 ? (int)((spent / limit) * 100) : 0;
                BudgetProgress = Math.Min(percent, 100);
                BudgetText = $"{percent}%";
                BudgetDetails = $"{spent:C} / {limit:C}";

                Notifications.Clear();
                if (_calculator.IsApproachingLimit(limit, actualList.Where(p => p.Category == Category.Products)))
                    Notifications.Add("⚠️ Лимит почти исчерпан!");
                if (_calculator.IsBudgetExceeded(limit, actualList.Where(p => p.Category == Category.Products)))
                    Notifications.Add("🚫 Бюджет превышен!");
                if (Notifications.Count == 0) Notifications.Add("✅ Бюджет в норме.");

                StatusMessage = $"Загружено: {plannedList.Count} планов, {actualList.Count} фактов.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
        }

        private async Task MarkAsBoughtAsync(int purchaseId)
        {
            var purchase = PlannedPurchases.FirstOrDefault(p => p.Id == purchaseId);
            if (purchase == null) return;

            if (!_calculator.CanTransitionStatus(purchase.Status, Status.Bought))
            {
                StatusMessage = "Ошибка статуса.";
                return;
            }

            if (!_calculator.ValidateDates(purchase.PlanDate, DateTime.Now))
            {
                StatusMessage = "Ошибка даты.";
                return;
            }

            await _repository.UpdateStatusAsync(purchaseId, Status.Bought);
            PlannedPurchases.Remove(purchase);
            StatusMessage = $"Покупка '{purchase.Name}' куплена.";
            await LoadDataAsync();
        }

        private void AddPurchaseExecute()
        {
            MessageBox.Show("Окно добавления покупки.", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected void OnPropertyChanged([CallerMemberName] string name = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    // --- Классы команд (ИСПРАВЛЕНЫ ДЛЯ ТЕСТОВ) ---

    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool> _canExecute;
        private Task _currentExecution;

        public AsyncRelayCommand(Func<Task> execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;
        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public async void Execute(object parameter)
        {
            if (CanExecute(parameter))
            {
                try
                {
                    _currentExecution = _execute();
                    await _currentExecution;
                }
                finally
                {
                    _currentExecution = null;
                    CanExecuteChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        // Метод для тестов
        public Task ExecuteAsync(object parameter)
        {
            Execute(parameter);
            return _currentExecution ?? Task.CompletedTask;
        }
    }

    public class AsyncRelayCommand<T> : ICommand
    {
        private readonly Func<T, Task> _execute;
        private readonly Func<T, bool> _canExecute;
        private Task _currentExecution;

        public AsyncRelayCommand(Func<T, Task> execute, Func<T, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter)
        {
            if (parameter is T typedParameter)
                return _canExecute?.Invoke(typedParameter) ?? true;
            return false;
        }

        public async void Execute(object parameter)
        {
            if (parameter is T typedParameter && CanExecute(parameter))
            {
                try
                {
                    _currentExecution = _execute(typedParameter);
                    await _currentExecution;
                }
                finally
                {
                    _currentExecution = null;
                    CanExecuteChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        // Метод для тестов
        public Task ExecuteAsync(T parameter)
        {
            Execute(parameter);
            return _currentExecution ?? Task.CompletedTask;
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        public RelayCommand(Action execute) => _execute = execute;
        public event EventHandler CanExecuteChanged;
        public bool CanExecute(object parameter) => true;
        public void Execute(object parameter) => _execute();
    }
}