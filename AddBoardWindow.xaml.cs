using KanbanBoardCourse.Data;    
using KanbanBoardCourse.Models;  
using System.Linq;         
using System.Windows;

namespace KanbanBoardCourse
{


    public partial class AddBoardWindow : Window
    {
        private AppDbContext _db;

        public AddBoardWindow()
        {
            InitializeComponent();
            _db = new AppDbContext();
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            string title = TxtTitle.Text.Trim();
            string description = TxtDescription.Text.Trim();

            // проверка пустоты названия
            if (string.IsNullOrWhiteSpace(title))
            {
                TxtError.Text = "Введите название доски!";
                return;
            }

            // первого пользователя с ролью Руководитель записываем в создатели
            var admin = _db.Users.FirstOrDefault(u => u.Role == "Руководитель");

            if (admin == null)
            {
                TxtError.Text = "Ошибка: в системе нет Руководителя!";
                return;
            }

            // Создаем доску
            var newBoard = new Board
            {
                Title = title,
                Description = description,
                CreatorId = admin.Id,
                CreatedAt = System.DateTime.Now
            };

            _db.Boards.Add(newBoard);
            _db.SaveChanges();

            // Автоматически создаем стандартные колонки для новой доски и записываем в бд
            var col1 = new Column { Title = "Сделать", Position = 0, BoardId = newBoard.Id };
            var col2 = new Column { Title = "В процессе", Position = 1, BoardId = newBoard.Id };
            var col3 = new Column { Title = "Готово", Position = 2, BoardId = newBoard.Id };

            _db.Columns.AddRange(col1, col2, col3);
            _db.SaveChanges();

            MessageBox.Show("Доска успешно создана!");

            // Закрываем окно и обновляем главное окно
            this.DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

    }
}