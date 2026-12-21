using System.Linq; 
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
    /// <summary>
    /// Главное окно прложения, отображает список досок и позволяет управлять ими
    /// </summary>
    public partial class MainWindow : Window
    {

        private AppDbContext _db;
        private int? _selectedBoardId = null;
        // Принимаем текущего пользователя 
        public User CurrentUser { get; private set; }
        //Стратегия фильтрации задач в зависимости от роли
        public ITaskViewStrategy ViewStrategy { get; private set; }
        // Инициализация главного окна, также установка пользователя и стратегии
        public MainWindow(User user)
        {
            InitializeComponent();
            CurrentUser = user;
            _db = new AppDbContext();

            _db.Database.EnsureCreated();
            InitializeData();

            if (CurrentUser.Role == "Руководитель")
                ViewStrategy = new AllTasksStrategy();
            else
                ViewStrategy = new MyTasksStrategy();

            LoadBoards();

        }
        /// <summary>
        /// Заполнение базы данных минимальными данными(если база пуста)
        /// </summary>
        private void InitializeData()
        {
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

                    var col1 = new Column { Title = "Надо начать", Position = 0, BoardId = board.Id };
                    var col2 = new Column { Title = "В работе", Position = 1, BoardId = board.Id };
                    var col3 = new Column { Title = "Готово", Position = 2, BoardId = board.Id };

                    _db.Columns.AddRange(col1, col2, col3);
                    _db.SaveChanges();
                }
            }
        }

        /// <summary>
        /// Загрузка спсиска досок из базы данных и отображение его в виде карточек
        /// </summary>
        private void LoadBoards()
        {
            BoardsPanel.Children.Clear();
            _selectedBoardId = null;

            var boards = _db.Boards.ToList();

            foreach (var board in boards)
            {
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

        /// <summary>
        /// Обработка клика по карточке и её выделение для дальнейшей работы
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Border clickedCard = sender as Border;
            if (clickedCard != null)
            {
                foreach (var child in BoardsPanel.Children)
                {
                    if (child is Border b)
                    {
                        b.BorderBrush = Brushes.Transparent;
                    }
                }

                clickedCard.BorderBrush = Brushes.DodgerBlue;

                _selectedBoardId = (int)clickedCard.Tag;
            }
        }


        /// <summary>
        /// Открытие окна добавления новой доски и обновляет список после создания
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnAddBoard_Click(object sender, RoutedEventArgs e)
        {
            AddBoardWindow addWindow = new AddBoardWindow();
            addWindow.Owner = this;

            if (addWindow.ShowDialog() == true)
            {
                LoadBoards();
            }
        }



        /// <summary>
        /// Удаляет выбранную доску после подтверждения пользователя
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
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


        /// <summary>
        /// Открытие окна выбранной доски для просмотра задач
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnOpenBoard_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedBoardId == null)
            {
                MessageBox.Show("Сначала выберите доску.");
                return;
            }

            BoardWindow boardWindow = new BoardWindow(_selectedBoardId.Value, CurrentUser, ViewStrategy);
            boardWindow.Owner = this;
            boardWindow.ShowDialog();

            LoadBoards();
        }

        /// <summary>
        /// Закрытие приложения
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }


        /// <summary>
        /// Открытие окна "О программе"
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MenuAbout_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow aboutWindow = new AboutWindow();
            aboutWindow.Owner = this;
            aboutWindow.ShowDialog();
        }
    }
}