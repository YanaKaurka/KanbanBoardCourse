using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using System.Linq;
using System.Windows;

namespace KanbanBoardCourse
{
    public partial class LoginWindow : Window
    {
        private AppDbContext _db;

        public LoginWindow()
        {
            InitializeComponent();
            _db = new AppDbContext();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = TxtPassword.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                TxtError.Text = "Заполните все поля!";
                return;
            }

            // Ищем пользователя в БД
            var user = _db.Users.FirstOrDefault(u => u.UserName == login && u.Password == password);

            if (user == null)
            {
                TxtError.Text = "Неверный логин или пароль!";
                return;
            }

            if (!user.IsActive)
            {
                TxtError.Text = "Пользователь заблокирован!";
                return;
            }

            // Открываем главное окно и передаем туда пользователя
            MainWindow mainWindow = new MainWindow(user);
            mainWindow.Show();

            // Закрываем окно авторизации
            this.Close();
        }
    }
}