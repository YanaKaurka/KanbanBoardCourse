using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using KanbanBoardCourse.Services;
using KanbanBoardCourse.Strategies;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Task = KanbanBoardCourse.Models.Task;

namespace KanbanBoardCourse
{
    /// <summary>
    /// Окно канбан-доски, которое позволяет перемещать задачи 
    /// </summary>
    public partial class BoardWindow : Window
    {
        private AppDbContext _db;
        private int _boardId;
        private int? _selectedTaskId = null;

        private User _currentUser;
        private ITaskViewStrategy _viewStrategy;

        private Point _startPoint;
        private Task _draggedTask;

        /// <summary>
        /// Инициализация окна доски и применение стратегии отображения задач
        /// </summary>
        /// <param name="boardId"></param>
        /// <param name="currentUser"></param>
        /// <param name="viewStrategy"></param>
        public BoardWindow(int boardId, User currentUser, ITaskViewStrategy viewStrategy)
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardId = boardId;
            _currentUser = currentUser;
            _viewStrategy = viewStrategy;

            if (_currentUser.Role != "Руководитель")
            {
                BtnAddTask.Visibility = Visibility.Collapsed;
                BtnEditTask.Visibility = Visibility.Collapsed;
                BtnDeleteTask.Visibility = Visibility.Collapsed;
            }

            LoadBoardData();
        }
        /// <summary>
        /// Загружаем данные доски и переделываем интерфейс
        /// </summary>
        private void LoadBoardData()
        {
            var board = _db.Boards.FirstOrDefault(b => b.Id == _boardId);
            if (board != null) TxtBoardTitle.Text = board.Title;

            ColumnsContainer.Children.Clear();

            var columns = _db.Columns.Where(c => c.BoardId == _boardId)
                                     .OrderBy(c => c.Position)
                                     .ToList();

            foreach (var column in columns)
            {
                ColumnsContainer.Children.Add(CreateColumnUI(column));
            }
        }


        /// <summary>
        /// Создание визуального элемента для колонки со всеми её задачами
        /// </summary>
        /// <param name="column"></param>
        /// <returns></returns>
        private Border CreateColumnUI(Column column)
        {
            Border columnBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                Margin = new Thickness(8),
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
                BorderThickness = new Thickness(1),
                AllowDrop = true 
            };

            // Сохраняем ID колонки и подписываемся на события Drop
            columnBorder.Tag = column.Id;
            columnBorder.Drop += ColumnBorder_Drop;
            columnBorder.DragEnter += ColumnBorder_DragEnter;
            columnBorder.DragLeave += ColumnBorder_DragLeave;

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Заголовок колонки
            Border headerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(70, 130, 180)),
                CornerRadius = new CornerRadius(8, 8, 0, 0),
                Padding = new Thickness(10)
            };

            string displayTitle = column.Title;
            if (column.Title == "Сделать") displayTitle = "Надо начать";
            else if (column.Title == "В процессе") displayTitle = "В работе";

            TextBlock headerText = new TextBlock
            {
                Text = displayTitle,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            headerBorder.Child = headerText;
            Grid.SetRow(headerBorder, 0);
            mainGrid.Children.Add(headerBorder);

            // Контейнер для задач
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(5)
            };

            StackPanel tasksStack = new StackPanel();

            var allTasksInColumn = _db.Tasks.Where(t => t.ColumnId == column.Id)
                                 .OrderBy(t => t.Position)
                                 .ToList();

            // Применяем стратегию фильтрации
            var filteredTasks = _viewStrategy.GetVisibleTasks(allTasksInColumn, _currentUser.Id);

            // Сортировка: сначала просроченные, потом остальные (внутри группы — по позиции)
            var tasks = filteredTasks
                .OrderByDescending(t => t.Deadline != default && t.Deadline < DateTime.Now) // true (просрочено) идет первым
                .ThenBy(t => t.Position)
                .ToList();

            if (tasks.Count == 0)
            {
                tasksStack.Children.Add(new TextBlock
                {
                    Text = "Нет задач",
                    Foreground = Brushes.Gray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0)
                });
            }
            else
            {
                foreach (var task in tasks)
                {
                    tasksStack.Children.Add(CreateTaskCard(task));
                }
            }

            scroll.Content = tasksStack;
            Grid.SetRow(scroll, 1);
            mainGrid.Children.Add(scroll);

            columnBorder.Child = mainGrid;
            return columnBorder;
        }


        /// <summary>
        ///Создание визуальной карточки для задачи
        ///Подсветка просроченных задач красным цветом
        /// </summary>
        /// <param name="task"></param>
        /// <returns></returns>
        private Border CreateTaskCard(Task task)
        {
            bool isOverdue = task.Deadline != default && task.Deadline.Date < DateTime.Today;

            Border card = new Border
            {
                Background = isOverdue ? new SolidColorBrush(Color.FromRgb(255, 235, 235)) : Brushes.White, // Если просрочено — светло-красный фон
                Margin = new Thickness(0, 5, 0, 5),
                Padding = new Thickness(10),
                CornerRadius = new CornerRadius(3),
                BorderBrush = isOverdue ? Brushes.Red : Brushes.LightGray, // Если просрочено — красная рамка
                BorderThickness = isOverdue ? new Thickness(2) : new Thickness(1),
                Cursor = Cursors.Hand,
                Tag = task.Id
            };

            card.MouseLeftButtonDown += TaskCard_MouseLeftButtonDown;

            // Подписка на события Drag-and-Drop
            card.PreviewMouseLeftButtonDown += TaskCard_PreviewMouseLeftButtonDown;
            card.MouseMove += TaskCard_MouseMove;

            StackPanel stack = new StackPanel();

            //Название задачи
            TextBlock title = new TextBlock
            {
                Text = task.Title,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            };
            stack.Children.Add(title);

            if (task.Deadline != default)
            {
                TextBlock deadline = new TextBlock
                {
                    Text = isOverdue
                    ? $"⚠️ Просрочено: {task.Deadline:dd.MM.yyyy}"
                    : $"До: {task.Deadline:dd.MM.yyyy}",

                    FontSize = 12,
                    Foreground = isOverdue ? Brushes.Red : Brushes.Gray,
                    FontWeight = isOverdue ? FontWeights.Bold : FontWeights.Normal,
                    Margin = new Thickness(0, 5, 0, 0)
                };
                stack.Children.Add(deadline);
            }

            //Описание задачи
            if (!string.IsNullOrWhiteSpace(task.Description))
            {
                TextBlock desc = new TextBlock
                {
                    Text = task.Description,
                    FontSize = 12,
                    Foreground = Brushes.DarkSlateGray,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                };
                stack.Children.Add(desc);
            }


            //Ответственный
            if (task.AssigneeId != null)
            {
                var assignee = _db.Users.FirstOrDefault(u => u.Id == task.AssigneeId);
                if (assignee != null)
                {
                    TextBlock assigneeText = new TextBlock
                    {
                        Text = "👤 " + assignee.UserName,
                        FontSize = 12,
                        Foreground = Brushes.DarkBlue,
                        Margin = new Thickness(0, 5, 0, 0)
                    };
                    stack.Children.Add(assigneeText);
                }
            }

            card.Child = stack;
            return card;
        }

        
        /// <summary>
        /// Обработка клика по карточке задачи
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void TaskCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Border clickedCard = sender as Border;
            if (clickedCard != null)
            {
                ResetAllTaskBorders();

                clickedCard.BorderBrush = Brushes.DodgerBlue;
                clickedCard.BorderThickness = new Thickness(2);
                _selectedTaskId = (int)clickedCard.Tag;
            }
        }

        /// <summary>
        /// Сброс выделения у всех карточек на доске
        /// </summary>
        private void ResetAllTaskBorders()
        {
            foreach (var colChild in ColumnsContainer.Children)
            {
                if (colChild is Border colBorder && colBorder.Child is Grid mainGrid)
                {
                    if (mainGrid.Children.Count > 1 && mainGrid.Children[1] is ScrollViewer scroll)
                    {
                        if (scroll.Content is StackPanel tasksStack)
                        {
                            foreach (var taskChild in tasksStack.Children)
                            {
                                if (taskChild is Border card)
                                {
                                    card.BorderBrush = Brushes.LightGray;
                                    card.BorderThickness = new Thickness(1);
                                }
                            }
                        }
                    }
                }
            }
        }

        // ЛОГИКА DRAG-AND-DROP 

        /// <summary>
        /// Запоминаем точку нажатия и задачу, которую тащим
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void TaskCard_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(null);
            Border card = sender as Border;
            if (card != null)
            {
                int taskId = (int)card.Tag;
                _draggedTask = _db.Tasks.FirstOrDefault(t => t.Id == taskId);
            }
        }

        /// <summary>
        /// Начинаем перетаскивание при движении мыши
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void TaskCard_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _draggedTask != null)
            {
                Point currentPoint = e.GetPosition(null);

                // Проверяем, сдвинули ли мышь достаточно далеко
                if (Math.Abs(currentPoint.X - _startPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(currentPoint.Y - _startPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    DragDrop.DoDragDrop((DependencyObject)sender, _draggedTask, DragDropEffects.Move);
                }
            }
        }

        /// <summary>
        /// Подсветка колонки при наведении, когда тащат задачу
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ColumnBorder_DragEnter(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col != null && e.Data.GetDataPresent(typeof(Task)))
            {
                col.BorderBrush = Brushes.DodgerBlue;
                col.BorderThickness = new Thickness(2);
            }
        }

        /// <summary>
        /// Убираем подсветку, если увели мышь
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ColumnBorder_DragLeave(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col != null)
            {
                col.BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
                col.BorderThickness = new Thickness(1);
            }
        }

        /// <summary>
        /// Обработка броска задачи в колонку. Изменяет положение в бд (название колонки)
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ColumnBorder_Drop(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col == null) return;

            col.BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
            col.BorderThickness = new Thickness(1);

            if (e.Data.GetDataPresent(typeof(Task)))
            {
                var task = (Task)e.Data.GetData(typeof(Task));
                int newColumnId = (int)col.Tag;

                if (task.ColumnId == newColumnId) return;

                // Вызов фасада для перемещения
                var taskService = new TaskService(_db);
                taskService.MoveTask(task.Id, newColumnId);

                LoadBoardData();
            }
        }

        //ОБРАБОТЧИКИ КНОПОК


        /// <summary>
        /// Открывает окно добавления новой задачи и обновление доски
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnAddTask_Click(object sender, RoutedEventArgs e)
        {
            AddTaskWindow addTaskWindow = new AddTaskWindow(_boardId);
            addTaskWindow.Owner = this;

            if (addTaskWindow.ShowDialog() == true)
            {
                LoadBoardData();
            }
        }


        /// <summary>
        /// Открывает окно редактирования задачи
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnEditTask_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTaskId == null)
            {
                MessageBox.Show("Выберите задачу для редактирования (кликните по ней).");
                return;
            }

            AddTaskWindow editWindow = new AddTaskWindow(_boardId, _selectedTaskId.Value);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadBoardData();
            }
        }


        /// <summary>
        /// Удаление задачи после подтверждения
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnDeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTaskId == null)
            {
                MessageBox.Show("Выберите задачу для удаления.");
                return;
            }

            var result = MessageBox.Show("Удалить задачу?", "Подтверждение",
                                         MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var taskService = new TaskService(_db);
                taskService.DeleteTask(_selectedTaskId.Value);

                _selectedTaskId = null;
                LoadBoardData();
            }
        }
    }
}