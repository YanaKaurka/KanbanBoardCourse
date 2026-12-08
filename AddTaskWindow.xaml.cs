using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using KanbanBoardCourse.Services;
using System;
using System.Linq;
using System.Windows;
using KanbanBoardCourse.Services;
using Task = KanbanBoardCourse.Models.Task;

namespace KanbanBoardCourse
{
    public partial class AddTaskWindow : Window
    {
        private AppDbContext _db;
        private int _boardId;
        private int? _editTaskId; 
        private TaskService _taskService;

        // Конструктор для СОЗДАНИЯ
        public AddTaskWindow(int boardId)
        {
            InitializeComponent();
            DpDeadline.DisplayDateStart = DateTime.Today;
            _db = new AppDbContext();
            _boardId = boardId;
            _editTaskId = null;
            _taskService = new TaskService(_db);

            LoadColumns();
            LoadAssignees();
        }

        // Конструктор для РЕДАКТИРОВАНИЯ
        public AddTaskWindow(int boardId, int taskId)
        {
            InitializeComponent();
            DpDeadline.DisplayDateStart = DateTime.Today;
            _db = new AppDbContext();
            _boardId = boardId;
            _editTaskId = taskId;
            _taskService = new TaskService(_db);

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

            var selectedColumn = (Column)CmbColumn.SelectedItem;
            var priorityItem = (System.Windows.Controls.ComboBoxItem)CmbPriority.SelectedItem;
            string priority = priorityItem.Content.ToString();

            int? assigneeId = null;
            if (CmbAssignee.SelectedItem is User selectedUser)
                assigneeId = selectedUser.Id;
            // Проверка: дедлайн не может быть в прошлом
            if (DpDeadline.SelectedDate.HasValue && DpDeadline.SelectedDate.Value.Date < DateTime.Today)
            {
                TxtError.Text = "Дедлайн не может быть в прошлом! Выберите сегодняшнюю или будущую дату.";
                return;
            }

            if (_editTaskId == null)
            {
                // === СОЗДАНИЕ ЧЕРЕЗ ФАСАД ===
                var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");
                _taskService.CreateTask(title, description, priority,
                    DpDeadline.SelectedDate ?? DateTime.Now.AddDays(7),
                    selectedColumn.Id, admin.Id, assigneeId);
            }
            else
            {
                // === РЕДАКТИРОВАНИЕ ЧЕРЕЗ ФАСАД ===
                _taskService.UpdateTask(_editTaskId.Value, title, description, priority,
                    DpDeadline.SelectedDate ?? DateTime.Now,
                    selectedColumn.Id, assigneeId);
            }

            MessageBox.Show(_editTaskId == null ? "Задача создана!" : "Задача обновлена!");
            this.DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}