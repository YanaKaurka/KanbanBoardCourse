using KanbanBoardCourse.Models;
using Task = KanbanBoardCourse.Models.Task;
using System.Collections.Generic;
using System.Linq;

namespace KanbanBoardCourse.Strategies
{
    /// <summary>
    /// Стратегия для Сотрудника: показывает только задачи, назначенные на него.
    /// </summary>
    public class MyTasksStrategy : ITaskViewStrategy
    {
        public string StrategyName => "Только мои задачи (Сотрудник)";

        public List<Task> GetVisibleTasks(List<Task> allTasks, int currentUserId)
        {
            return allTasks.Where(t => t.AssigneeId == currentUserId).ToList();
        }
    }
}