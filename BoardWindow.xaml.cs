using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using Task = KanbanBoardCourse.Models.Task;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KanbanBoardCourse.Strategies;
using System.Windows.Media;

namespace KanbanBoardCourse
{
    public partial class BoardWindow : Window
    {
        private AppDbContext _db;
        private int _boardId;
        private int? _selectedTaskId = null;

        // НОВОЕ:
        private User _currentUser;
        private ITaskViewStrategy _viewStrategy;

        private Point _startPoint;
        private Task _draggedTask;

        // Конструктор теперь принимает стратегию
        public BoardWindow(int boardId, User currentUser, ITaskViewStrategy viewStrategy)
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardId = boardId;
            _currentUser = currentUser;
            _viewStrategy = viewStrategy;

            LoadBoardData();
        }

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

        private Border CreateColumnUI(Column column)
        {
            Border columnBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245)),
                Margin = new Thickness(8),
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
                BorderThickness = new Thickness(1),
                AllowDrop = true // <-- РАЗРЕШАЕМ БРОСАТЬ В КОЛОНКУ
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

            // ПРИМЕНЯЕМ СТРАТЕГИЮ!
            var tasks = _viewStrategy.GetVisibleTasks(allTasksInColumn, _currentUser.Id);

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

        private Border CreateTaskCard(Task task)
        {
            Border card = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(0, 5, 0, 5),
                Padding = new Thickness(10),
                CornerRadius = new CornerRadius(3),
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Tag = task.Id
            };

            card.MouseLeftButtonDown += TaskCard_MouseLeftButtonDown;

            // --- ПОДПИСКА НА DRAG-AND-DROP ---
            card.PreviewMouseLeftButtonDown += TaskCard_PreviewMouseLeftButtonDown;
            card.MouseMove += TaskCard_MouseMove;

            StackPanel stack = new StackPanel();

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
                    Text = "До: " + task.Deadline.ToString("dd.MM.yyyy HH:mm"),
                    FontSize = 12,
                    Foreground = Brushes.Gray,
                    Margin = new Thickness(0, 5, 0, 0)
                };
                stack.Children.Add(deadline);
            }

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

        // --- ЛОГИКА ВЫДЕЛЕНИЯ ---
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

        // --- ЛОГИКА DRAG-AND-DROP ---

        // 1. Запоминаем точку нажатия и задачу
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

        // 2. Начинаем перетаскивание при движении мыши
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

        // 3. Подсветка колонки при наведении
        private void ColumnBorder_DragEnter(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col != null && e.Data.GetDataPresent(typeof(Task)))
            {
                col.BorderBrush = Brushes.DodgerBlue;
                col.BorderThickness = new Thickness(2);
            }
        }

        // 4. Убираем подсветку, если увели мышь
        private void ColumnBorder_DragLeave(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col != null)
            {
                col.BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
                col.BorderThickness = new Thickness(1);
            }
        }

        // 5. Обработка броска задачи в колонку
        private void ColumnBorder_Drop(object sender, DragEventArgs e)
        {
            Border col = sender as Border;
            if (col == null) return;

            // Снимаем подсветку
            col.BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
            col.BorderThickness = new Thickness(1);

            if (e.Data.GetDataPresent(typeof(Task)))
            {
                var task = (Task)e.Data.GetData(typeof(Task));
                int newColumnId = (int)col.Tag;

                // Если задача уже в этой колонке — ничего не делаем
                if (task.ColumnId == newColumnId) return;

                // Находим максимальную позицию в новой колонке
                int maxPos = 0;
                var tasksInNewCol = _db.Tasks.Where(t => t.ColumnId == newColumnId).ToList();
                if (tasksInNewCol.Any()) maxPos = tasksInNewCol.Max(t => t.Position) + 1;

                // Обновляем задачу в БД
                task.ColumnId = newColumnId;
                task.Position = maxPos;
                _db.SaveChanges();

                // Перерисовываем доску
                LoadBoardData();
            }
        }

        // --- ОБРАБОТЧИКИ КНОПОК ---
        private void BtnAddTask_Click(object sender, RoutedEventArgs e)
        {
            AddTaskWindow addTaskWindow = new AddTaskWindow(_boardId);
            addTaskWindow.Owner = this;

            if (addTaskWindow.ShowDialog() == true)
            {
                LoadBoardData();
            }
        }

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

        private void BtnDeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTaskId == null)
            {
                MessageBox.Show("Выберите задачу для удаления (кликните по ней).");
                return;
            }

            var result = MessageBox.Show("Вы уверены, что хотите удалить эту задачу?",
                                         "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var task = _db.Tasks.FirstOrDefault(t => t.Id == _selectedTaskId);
                if (task != null)
                {
                    _db.Tasks.Remove(task);
                    _db.SaveChanges();
                }

                _selectedTaskId = null;
                LoadBoardData();
            }
        }
    }
}