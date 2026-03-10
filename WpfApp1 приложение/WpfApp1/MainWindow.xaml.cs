using System;
using System.Windows;
using BudgetPlanner.Core.Models;
using BudgetPlanner.Core.Services;
using BudgetPlanner.Data;
using BudgetPlanner.UI.ViewModels;

namespace BudgetPlanner.UI
{
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;
        private AppDbContext _context;

        public MainWindow()
        {
            InitializeComponent();

            // 1. Инициализация базы данных (SQLite)
            // EF Core автоматически создаст файл budget_planner.db в папке bin/Debug
            _context = new AppDbContext();
            _context.Database.EnsureCreated();

            // 2. Создание зависимостей
            var repository = new PurchaseRepository(_context);
            var calculator = new BudgetCalculatorService();

            // 3. Создание ViewModel с внедрением зависимостей
            _viewModel = new MainViewModel(repository, calculator);

            // 4. Привязка DataContext
            this.DataContext = _viewModel;

            // 5. Автоматическая загрузка данных при старте
            _viewModel.LoadDataCommand.Execute(null);
        }

        /// <summary>
        /// Метод для быстрого заполнения БД тестовыми данными (кнопка в интерфейсе)
        /// </summary>
        private async void BtnFillTestData_Click(object sender, RoutedEventArgs e)
        {
            var repo = new PurchaseRepository(_context);

            // Очистка перед заполнением (опционально)
            // _context.Purchases.RemoveRange(_context.Purchases);
            // await _context.SaveChangesAsync();

            var now = DateTime.Now;
            var testData = new[]
            {
                new Purchase { Name = "Молоко и хлеб", Category = Category.Products, Amount = 150, Priority = Priority.High, Status = Status.Planned, PlanDate = now.AddDays(1), Type = RecordType.Planned },
                new Purchase { Name = "Новые джинсы", Category = Category.Clothes, Amount = 3500, Priority = Priority.Medium, Status = Status.Planned, PlanDate = now.AddDays(5), Type = RecordType.Planned },
                new Purchase { Name = "Билеты в кино", Category = Category.Entertainment, Amount = 800, Priority = Priority.Low, Status = Status.Planned, PlanDate = now.AddDays(2), Type = RecordType.Planned },
                new Purchase { Name = "Лекарства", Category = Category.Health, Amount = 1200, Priority = Priority.High, Status = Status.Planned, PlanDate = now, Type = RecordType.Planned },
                new Purchase { Name = "Такси до работы", Category = Category.Transport, Amount = 450, Priority = Priority.Medium, Status = Status.Planned, PlanDate = now.AddDays(-1), Type = RecordType.Planned },
                
                // Добавим пару фактических расходов для аналитики
                new Purchase { Name = "Овощи на неделю", Category = Category.Products, Amount = 2300, Priority = Priority.High, Status = Status.Bought, PlanDate = now.AddDays(-5), ExecutionDate = now.AddDays(-5), Type = RecordType.Actual },
                new Purchase { Name = "Бытовая химия", Category = Category.Household, Amount = 900, Priority = Priority.Medium, Status = Status.Bought, PlanDate = now.AddDays(-3), ExecutionDate = now.AddDays(-3), Type = RecordType.Actual }
            };

            foreach (var item in testData)
            {
                await repo.AddPurchaseAsync(item);
            }

            MessageBox.Show("Тестовые данные добавлены! Список обновляется...", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            // Перезагружаем данные в ViewModel
            _viewModel.LoadDataCommand.Execute(null);
        }
    }
}