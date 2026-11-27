using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using Task = KanbanBoardCourse.Models.Task;
using System;
using System.Linq;
using System.Windows;

namespace KanbanBoardCourse
{
    public partial class AddTaskWindow : Window
    {
        private AppDbContext _db;
        private int _boardId;
        private int? _editTaskId; // null = создание, число = редактирование

        // Конструктор для СОЗДАНИЯ
        public AddTaskWindow(int boardId)
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardId = boardId;
            _editTaskId = null;

            LoadColumns();
            LoadAssignees();
        }

        // Конструктор для РЕДАКТИРОВАНИЯ
        public AddTaskWindow(int boardId, int taskId)
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardId = boardId;
            _editTaskId = taskId;

            LoadColumns();
            LoadAssignees();

            // Меняем заголовок и кнопку
            TxtWindowTitle.Text = "Редактирование задачи";
            BtnSave.Content = "Сохранить";

            // Загружаем данные задачи в поля
            LoadTaskData(taskId);
        }

        private void LoadColumns()
        {
            var columns = _db.Columns.Where(c => c.BoardId == _boardId)
                                     .OrderBy(c => c.Position)
                                     .ToList();
            CmbColumn.ItemsSource = columns;
            CmbColumn.DisplayMemberPath = "Title";
        }

        private void LoadAssignees()
        {
            var users = _db.Users.Where(u => u.IsActive).ToList();
            CmbAssignee.ItemsSource = users;
            CmbAssignee.DisplayMemberPath = "UserName";
        }

        // Заполняем поля данными существующей задачи
        private void LoadTaskData(int taskId)
        {
            var task = _db.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task == null) return;

            TxtTitle.Text = task.Title;
            TxtDescription.Text = task.Description;
            DpDeadline.SelectedDate = task.Deadline;

            // Выбираем колонку
            var column = CmbColumn.Items.Cast<Column>().FirstOrDefault(c => c.Id == task.ColumnId);
            if (column != null) CmbColumn.SelectedItem = column;

            // Выбираем ответственного
            if (task.AssigneeId != null)
            {
                var assignee = CmbAssignee.Items.Cast<User>().FirstOrDefault(u => u.Id == task.AssigneeId);
                if (assignee != null) CmbAssignee.SelectedItem = assignee;
            }

            // Выбираем приоритет
            foreach (System.Windows.Controls.ComboBoxItem item in CmbPriority.Items)
            {
                if (item.Content.ToString() == task.Priority)
                {
                    CmbPriority.SelectedItem = item;
                    break;
                }
            }
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            string title = TxtTitle.Text.Trim();
            string description = TxtDescription.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                TxtError.Text = "Введите название задачи!";
                return;
            }

            if (CmbColumn.SelectedItem == null)
            {
                TxtError.Text = "Выберите колонку!";
                return;
            }

            var selectedColumn = (Column)CmbColumn.SelectedItem;
            var priorityItem = (System.Windows.Controls.ComboBoxItem)CmbPriority.SelectedItem;
            string priority = priorityItem.Content.ToString();

            int? assigneeId = null;
            if (CmbAssignee.SelectedItem is User selectedUser)
                assigneeId = selectedUser.Id;

            if (_editTaskId == null)
            {
                // === РЕЖИМ СОЗДАНИЯ ===
                var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");
                if (admin == null) { TxtError.Text = "Нет руководителя!"; return; }

                int maxPosition = 0;
                var existingTasks = _db.Tasks.Where(t => t.ColumnId == selectedColumn.Id).ToList();
                if (existingTasks.Any()) maxPosition = existingTasks.Max(t => t.Position) + 1;

                var newTask = new Task
                {
                    Title = title,
                    Description = description,
                    Priority = priority,
                    Deadline = DpDeadline.SelectedDate ?? DateTime.Now.AddDays(7),
                    CreatedAt = DateTime.Now,
                    Position = maxPosition,
                    ColumnId = selectedColumn.Id,
                    CreatorId = admin.Id,
                    AssigneeId = assigneeId
                };

                _db.Tasks.Add(newTask);
            }
            else
            {
                // === РЕЖИМ РЕДАКТИРОВАНИЯ ===
                var task = _db.Tasks.FirstOrDefault(t => t.Id == _editTaskId);
                if (task == null) { TxtError.Text = "Задача не найдена!"; return; }

                task.Title = title;
                task.Description = description;
                task.Priority = priority;
                task.Deadline = DpDeadline.SelectedDate ?? task.Deadline;
                task.ColumnId = selectedColumn.Id;
                task.AssigneeId = assigneeId;

                // Если колонка изменилась, пересчитываем позицию
                if (task.ColumnId != selectedColumn.Id)
                {
                    int maxPos = 0;
                    var colTasks = _db.Tasks.Where(t => t.ColumnId == selectedColumn.Id && t.Id != task.Id).ToList();
                    if (colTasks.Any()) maxPos = colTasks.Max(t => t.Position) + 1;
                    task.Position = maxPos;
                }
            }

            _db.SaveChanges();
            MessageBox.Show(_editTaskId == null ? "Задача создана!" : "Задача обновлена!");
            this.DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}