using KanbanBoardCourse.Data;    
using KanbanBoardCourse.Models;  
using System.Linq;         
using System.Windows;
using KanbanBoardCourse.Services;


namespace KanbanBoardCourse
{

    public partial class AddBoardWindow : Window
    {
        private AppDbContext _db;
        private BoardService _boardService; // НОВОЕ

        public AddBoardWindow()
        {
            InitializeComponent();
            _db = new AppDbContext();
            _boardService = new BoardService(_db); // Инициализируем фасад
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            string title = TxtTitle.Text.Trim();
            string description = TxtDescription.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                TxtError.Text = "Введите название доски!";
                return;
            }

            // ВЫЗОВ ФАСАДА (одна строка вместо десяти)
            _boardService.CreateBoardWithColumns(title, description);

            MessageBox.Show("Доска успешно создана!");
            this.DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}