using KanbanBoardCourse.Data;
using KanbanBoardCourse.Services;
using System.Windows;

namespace KanbanBoardCourse
{
    /// <summary>
    /// Окно создания новой доски.
    /// Позволяет ввести название и описание, после чего вызывает сервис для создания доски с колонками.
    /// </summary>
    public partial class AddBoardWindow : Window
    {
        private AppDbContext _db;
        private BoardService _boardService;

        /// <summary>
        /// Инициализирует окно создания доски и создает сервис для работы с досками.
        /// </summary>
        public AddBoardWindow()
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardService = new BoardService(_db);
        }

        /// <summary>
        /// Обрабатывает нажатие кнопки "Создать". Выполняет валидацию названия
        /// и вызывает сервис для создания доски с тремя стандартными колонками.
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
                TxtError.Text = "Введите название доски!";
                return;
            }

            // Вызов Фасада для создания доски и колонок
            _boardService.CreateBoardWithColumns(title, description);

            MessageBox.Show("Доска успешно создана!");
            this.DialogResult = true;
        }

        /// <summary>
        /// Закрывает окно без создания доски.
        /// </summary>
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}