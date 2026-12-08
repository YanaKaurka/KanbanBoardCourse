using System.Linq; // Обязательно для .Any() и .FirstOrDefault()
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using KanbanBoardCourse.Strategies;

namespace KanbanBoardCourse
{
    public partial class MainWindow : Window
    {
        private AppDbContext _db;
        private int? _selectedBoardId = null;

        // НОВОЕ: Текущий пользователь и стратегия
        public User CurrentUser { get; private set; }
        public ITaskViewStrategy ViewStrategy { get; private set; }

        // Конструктор теперь принимает пользователя
        public MainWindow(User user)
        {
            InitializeComponent();
            CurrentUser = user;
            _db = new AppDbContext();

            _db.Database.EnsureCreated();
            InitializeData();

            // ВЫБИРАЕМ СТРАТЕГИЮ В ЗАВИСИМОСТИ ОТ РОЛИ
            if (CurrentUser.Role == "Руководитель")
                ViewStrategy = new AllTasksStrategy();
            else
                ViewStrategy = new MyTasksStrategy();

            LoadBoards();
        }

        // НОВЫЙ МЕТОД: Заполнение базы при первом запуске
        private void InitializeData()
        {
            // Проверяем, есть ли уже пользователи
            if (!_db.Users.Any())
            {
                var admin = new User
                {
                    UserName = "admin",
                    Password = "123",
                    Role = "Руководитель",
                    IsActive = true
                };

                var employee = new User
                {
                    UserName = "user",
                    Password = "123",
                    Role = "Сотрудник",
                    IsActive = true
                };

                _db.Users.AddRange(admin, employee);
                _db.SaveChanges();
            }

            // Проверяем, есть ли доски (если нет — создаем стартовую)
            if (!_db.Boards.Any())
            {
                var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");
                if (admin != null)
                {
                    var board = new Board
                    {
                        Title = "Моя первая доска",
                        Description = "Стартовая доска для работы",
                        CreatorId = admin.Id
                    };
                    _db.Boards.Add(board);
                    _db.SaveChanges();

                    // Создаем 3 колонки для этой доски
                    var col1 = new Column { Title = "Надо начать", Position = 0, BoardId = board.Id };
                    var col2 = new Column { Title = "В работе", Position = 1, BoardId = board.Id };
                    var col3 = new Column { Title = "Готово", Position = 2, BoardId = board.Id };

                    _db.Columns.AddRange(col1, col2, col3);
                    _db.SaveChanges();
                }
            }
        }

        // загрузка досок
        private void LoadBoards()
        {
            BoardsPanel.Children.Clear();
            _selectedBoardId = null;

            var boards = _db.Boards.ToList();

            foreach (var board in boards)
            {
                // Создаем контейнер
                Border card = new Border
                {
                    Width = 200,
                    Height = 200,
                    Background = new SolidColorBrush(Color.FromRgb(160, 160, 160)),
                    Margin = new Thickness(10),
                    CornerRadius = new CornerRadius(5),
                    Cursor = Cursors.Hand,
                    BorderBrush = Brushes.Transparent,
                    BorderThickness = new Thickness(3)
                };

                // Сохраняем ID доски в свойство 
                card.Tag = board.Id;

                card.MouseLeftButtonDown += Card_MouseLeftButtonDown;

                StackPanel stack = new StackPanel { Margin = new Thickness(15) };

                TextBlock title = new TextBlock
                {
                    Text = board.Title,
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                TextBlock desc = new TextBlock
                {
                    Text = board.Description,
                    FontSize = 14,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = new SolidColorBrush(Color.FromRgb(50, 50, 50))
                };

                stack.Children.Add(title);
                stack.Children.Add(desc);
                card.Child = stack;

                BoardsPanel.Children.Add(card);
            }
        }

        // обработка клика по картточке и получение ID
        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Border clickedCard = sender as Border;
            if (clickedCard != null)
            {
                // Снимаем выделение со всех карточек
                foreach (var child in BoardsPanel.Children)
                {
                    if (child is Border b)
                    {
                        b.BorderBrush = Brushes.Transparent;
                    }
                }

                // Выделяем текущую карточку (синяя рамка)
                clickedCard.BorderBrush = Brushes.DodgerBlue;

                // Запоминаем ID выбранной доски
                _selectedBoardId = (int)clickedCard.Tag;
            }
        }

        // кнопка добавления 
        private void BtnAddBoard_Click(object sender, RoutedEventArgs e)
        {
            AddBoardWindow addWindow = new AddBoardWindow();
            addWindow.Owner = this;

            if (addWindow.ShowDialog() == true)
            {
                LoadBoards();
            }
        }

        private void BtnDeleteBoard_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBoardId == null)
            {
                MessageBox.Show("Выберите доску для удаления (кликните по ней).");
                return;
            }

            var result = MessageBox.Show("Удалить выбранную доску? Все задачи и колонки будут потеряны.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                var board = _db.Boards.FirstOrDefault(b => b.Id == _selectedBoardId);
                if (board != null)
                {
                    _db.Boards.Remove(board);
                    _db.SaveChanges();
                }
                _selectedBoardId = null;
                LoadBoards();
            }
        }

        private void BtnOpenBoard_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBoardId == null)
            {
                MessageBox.Show("Сначала выберите доску.");
                return;
            }

            // Передаем ID доски, текущего пользователя и стратегию
            BoardWindow boardWindow = new BoardWindow(_selectedBoardId.Value, CurrentUser, ViewStrategy);
            boardWindow.Owner = this;
            boardWindow.ShowDialog();

            LoadBoards();
        }
        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void MenuAbout_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow aboutWindow = new AboutWindow();
            aboutWindow.Owner = this;
            aboutWindow.ShowDialog();
        }
    }
}