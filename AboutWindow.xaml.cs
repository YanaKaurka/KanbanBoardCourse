using System.Windows;

namespace KanbanBoardCourse
{
    /// <summary>
    /// Окно «О программе». Отображает информацию о курсовом проекте:
    /// тему, исполнителя, руководителя и год.
    /// </summary>
    public partial class AboutWindow : Window
    {
        /// <summary>
        /// Инициализирует окно «О программе».
        /// </summary>
        public AboutWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Закрывает окно «О программе» при нажатии кнопки «Закрыть».
        /// </summary>
        /// <param name="sender">Источник события (кнопка).</param>
        /// <param name="e">Аргументы события.</param>
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}