using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using KanbanBoardCourse.Services;
using System;
using System.Linq;
using System.Windows;
using Task = KanbanBoardCourse.Models.Task;

namespace KanbanBoardCourse
{
    /// <summary>
    /// Окно создания и редактирования задачи.
    /// Позволяет указать название, описание, колонку, ответственного, дедлайн и приоритет.
    /// </summary>
    public partial class AddTaskWindow : Window
    {
        private AppDbContext _db;
        private int _boardId;
        private int? _editTaskId;
        private TaskService _taskService;

        /// <summary>
        /// Конструктор для создания новой задачи.
        /// </summary>
        /// <param name="boardId">ID доски, на которую добавляется задача.</param>
        public AddTaskWindow(int boardId)
        {
            InitializeComponent();
            // Запрещаем выбирать дату в прошлом
            DpDeadline.DisplayDateStart = DateTime.Today;
            _db = new AppDbContext();
            _boardId = boardId;
            _editTaskId = null;
            _taskService = new TaskService(_db);

            LoadColumns();
            LoadAssignees();
        }

        /// <summary>
        /// Конструктор для редактирования существующей задачи.
        /// </summary>
        /// <param name="boardId">ID доски, к которой относится задача.</param>
        /// <param name="taskId">ID редактируемой задачи.</param>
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

            // Меняем заголовок и текст кнопки для режима редактирования
            TxtWindowTitle.Text = "Редактирование задачи";
            BtnSave.Content = "Сохранить";

            // Загружаем данные задачи в поля
            LoadTaskData(taskId);
        }

        /// <summary>
        /// Загружает список колонок доски в выпадающий список.
        /// </summary>
        private void LoadColumns()
        {
            var columns = _db.Columns.Where(c => c.BoardId == _boardId)
                                     .OrderBy(c => c.Position)
                                     .ToList();
            CmbColumn.ItemsSource = columns;
            CmbColumn.DisplayMemberPath = "Title";
        }

        /// <summary>
        /// Загружает список активных пользователей в выпадающий список ответственных.
        /// </summary>
        private void LoadAssignees()
        {
            var users = _db.Users.Where(u => u.IsActive).ToList();
            CmbAssignee.ItemsSource = users;
            CmbAssignee.DisplayMemberPath = "UserName";
        }

        /// <summary>
        /// Заполняет поля формы данными существующей задачи (для режима редактирования).
        /// </summary>
        /// <param name="taskId">ID редактируемой задачи.</param>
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

        /// <summary>
        /// Обрабатывает нажатие кнопки сохранения. Выполняет валидацию и вызывает
        /// сервис для создания или обновления задачи.
        /// </summary>
        /// <param name="sender">Источник события (кнопка).</param>
        /// <param name="e">Аргументы события.</param>
        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            string title = TxtTitle.Text.Trim();
            string description = TxtDescription.Text.Trim();

            // Валидация: название не должно быть пустым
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

            // Валидация: дедлайн не может быть в прошлом
            if (DpDeadline.SelectedDate.HasValue && DpDeadline.SelectedDate.Value.Date < DateTime.Today)
            {
                TxtError.Text = "Дедлайн не может быть в прошлом! Выберите сегодняшнюю или будущую дату.";
                return;
            }

            if (_editTaskId == null)
            {
                // Создание через Фасад
                var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");
                _taskService.CreateTask(title, description, priority,
                    DpDeadline.SelectedDate ?? DateTime.Now.AddDays(7),
                    selectedColumn.Id, admin.Id, assigneeId);
            }
            else
            {
                // Редактирование через Фасад
                _taskService.UpdateTask(_editTaskId.Value, title, description, priority,
                    DpDeadline.SelectedDate ?? DateTime.Now,
                    selectedColumn.Id, assigneeId);
            }

            MessageBox.Show(_editTaskId == null ? "Задача создана!" : "Задача обновлена!");
            this.DialogResult = true;
        }

        /// <summary>
        /// Закрывает окно без сохранения изменений.
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}