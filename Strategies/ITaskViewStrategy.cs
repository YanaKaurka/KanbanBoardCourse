using KanbanBoardCourse.Models;
using Task = KanbanBoardCourse.Models.Task;
using System.Collections.Generic;

namespace KanbanBoardCourse.Strategies
{
    /// <summary>
    /// Интерфейс стратегии просмотра задач
    /// Определяет, какие задачи видит пользователь в зависимости от его роли
    /// </summary>
    public interface ITaskViewStrategy
    {
        /// <summary>
        /// Фильтрует список задач для отображения по роли
        /// </summary>
        /// <param name="allTasks">Все задачи доски.</param>
        /// <param name="currentUserId">ID текущего пользователя.</param>
        /// <returns>Список задач, видимых пользователю.</returns>
        List<Task> GetVisibleTasks(List<Task> allTasks, int currentUserId);

        string StrategyName { get; }
    }
}