using KanbanBoardCourse.Models;
using Task = KanbanBoardCourse.Models.Task;
using System.Collections.Generic;

namespace KanbanBoardCourse.Strategies
{
    /// <summary>
    /// Стратегия для Руководителя: показывает все задачи на доске.
    /// </summary>
    public class AllTasksStrategy : ITaskViewStrategy
    {
        public string StrategyName => "Все задачи (Руководитель)";

        public List<Task> GetVisibleTasks(List<Task> allTasks, int currentUserId)
        {
            return allTasks; // Руководитель видит всё
        }
    }
}