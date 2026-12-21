using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using System.Configuration;
using System.Data;
using System.Windows;

namespace KanbanBoardCourse
{
        /// <summary>
        /// Точка входа приложения. Создаёт базу данных и заполняет её начальными данными.
        /// </summary>
        public partial class App : Application
        {
            protected override void OnStartup(StartupEventArgs e)
            {
                base.OnStartup(e);

                using (var db = new AppDbContext())
                {
                    // 1. Создаём базу и таблицы, если их нет
                    db.Database.EnsureCreated();

                    // 2. Заполняем начальными данными, если пользователей нет
                    if (!db.Users.Any())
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

                        db.Users.AddRange(admin, employee);
                        db.SaveChanges();
                    }

                    // 3. Создаём стартовую доску и колонки, если досок нет
                    if (!db.Boards.Any())
                    {
                        var admin = db.Users.FirstOrDefault(u => u.Role == "Руководитель");
                        if (admin != null)
                        {
                            var board = new Board
                            {
                                Title = "Моя первая доска",
                                Description = "Стартовая доска для работы",
                                CreatorId = admin.Id
                            };
                            db.Boards.Add(board);
                            db.SaveChanges();

                            var col1 = new Column { Title = "Надо начать", Position = 0, BoardId = board.Id };
                            var col2 = new Column { Title = "В работе", Position = 1, BoardId = board.Id };
                            var col3 = new Column { Title = "Готово", Position = 2, BoardId = board.Id };

                            db.Columns.AddRange(col1, col2, col3);
                            db.SaveChanges();
                        }
                    }
                }

                // Открываем окно авторизации
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
            }
        }

}
