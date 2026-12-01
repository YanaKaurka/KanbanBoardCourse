using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KanbanBoardCourse.Services
{
    /// <summary>
    /// Фасад для работы с досками. Скрывает сложную логику создания доски и колонок.
    /// </summary>
    public class BoardService
    {
        private AppDbContext _db;

        public BoardService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Создает новую доску и автоматически добавляет к ней 3 стандартные колонки.
        /// </summary>
        /// <param name="title">Название доски.</param>
        /// <param name="description">Описание доски.</param>
        /// <returns>Созданная доска.</returns>
        public Board CreateBoardWithColumns(string title, string description)
        {
            var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");
            if (admin == null) throw new Exception("В системе нет пользователя с ролью 'Руководитель'!");

            // 1. Создаем доску
            var board = new Board
            {
                Title = title,
                Description = description,
                CreatorId = admin.Id,
                CreatedAt = DateTime.Now
            };
            _db.Boards.Add(board);
            _db.SaveChanges(); // Сохраняем, чтобы получить Id

            // 2. Создаем 3 колонки для неё
            var columns = new[]
            {
                new Column { Title = "Надо начать", Position = 0, BoardId = board.Id },
                new Column { Title = "В работе", Position = 1, BoardId = board.Id },
                new Column { Title = "Готово", Position = 2, BoardId = board.Id }
            };

            _db.Columns.AddRange(columns);
            _db.SaveChanges();

            return board;
        }
    }
}
