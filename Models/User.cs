using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace KanbanBoardCourse.Models
{
    /// <summary>
    /// Представляет пользователя системы (Руководитель или Сотрудник)
    /// </summary>
    public class User
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        /// <summary>
        /// Роль пользователя, определяет права и стратегию доступа
        /// </summary>
        public string Role { get; set; } = "Сотрудник";
        /// <summary>
        /// Активность(если false, то пользователь не сможет войти)
        /// </summary>
        public bool IsActive { get; set; } = true;

        public List<Board> Boards { get; set; } = new();
        public List<Task> CreatedTasks { get; set; } = new();
        public List<Task> AssignedTasks { get; set; } = new();

    }
}
