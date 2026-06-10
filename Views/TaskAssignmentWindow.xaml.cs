using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ChocolateFactory.Models;
using ChocolateFactory.Services;

namespace ChocolateFactory.Views;

public partial class TaskAssignmentWindow : Window
{
    private readonly DatabaseService _database = new();

    public TaskAssignmentWindow()
    {
        InitializeComponent();

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        EmployeeBox.ItemsSource = await _database.GetEmployeesAsync();
        TasksGrid.ItemsSource = await _database.GetAllEmployeeTasksAsync();

        if (StatusBox.SelectedIndex < 0)
            StatusBox.SelectedIndex = 0;
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка обновления");
        }
    }

    private async void AddTaskButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (EmployeeBox.SelectedItem is not Employee employee)
            {
                MessageBox.Show("Выберите сотрудника.");
                return;
            }

            await _database.AddEmployeeTaskAsync(
                employee.Id,
                TitleBox.Text,
                DescriptionBox.Text,
                DeadlinePicker.SelectedDate);

            MessageBox.Show("Задача назначена.");

            TitleBox.Clear();
            DescriptionBox.Clear();
            DeadlinePicker.SelectedDate = null;

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка назначения задачи");
        }
    }

    private async void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (TasksGrid.SelectedItem is not EmployeeTask task)
            {
                MessageBox.Show("Выберите задачу.");
                return;
            }

            if (StatusBox.SelectedItem is not ComboBoxItem item)
            {
                MessageBox.Show("Выберите статус.");
                return;
            }

            var status = item.Content?.ToString() ?? "Назначена";

            await _database.UpdateEmployeeTaskStatusAsync(task.Id, status);

            MessageBox.Show("Статус изменен.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка изменения статуса");
        }
    }

    private async void DeleteTaskButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (TasksGrid.SelectedItem is not EmployeeTask task)
            {
                MessageBox.Show("Выберите задачу.");
                return;
            }

            var result = MessageBox.Show(
                "Удалить выбранную задачу?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _database.DeleteEmployeeTaskAsync(task.Id);

            MessageBox.Show("Задача удалена.");

            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка удаления задачи");
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}