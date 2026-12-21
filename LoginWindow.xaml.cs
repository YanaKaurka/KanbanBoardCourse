using KanbanBoardCourse.Data;
using KanbanBoardCourse.Models;
using System.Linq;
using System.Windows;

namespace KanbanBoardCourse
{
    /// <summary>
    /// Окно авторизации пользователя в системе
    /// Проверяет логин и пароль, определяет роль и открывает главное окно
    /// </summary>
    public partial class LoginWindow : Window
    {
        private AppDbContext _db;
        /// <summary>
        /// Инициализация окна авторизации и подклчение к бд
        /// </summary>
        public LoginWindow()
        {

            InitializeComponent();
            _db = new AppDbContext();
        }

        /// <summary>
        /// Обработка кнопки входа и валидация пользователя
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = TxtPassword.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                TxtError.Text = "Заполните все поля!";
                return;
            }

            // Поиск пользователя в БД
            var user = _db.Users.FirstOrDefault(u => u.UserName == login && u.Password == password);

            if (user == null)
            {
                TxtError.Text = "Неверный логин или пароль!";
                return;
            }

            //Проверка активностипользователя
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