using KanbanBoardCourse.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Task = KanbanBoardCourse.Models.Task;
using System.Threading.Tasks;

namespace KanbanBoardCourse.Services
{
    /// <summary>
    /// Фасад для работы с задачами. Скрывает логику создания, редактирования и вычисления позиций
    /// </summary>
    public class TaskService
    {
        private AppDbContext _db;

        public TaskService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Создает новую задачу в указанной колонке
        /// </summary>
        /// <param name="title"></param>
        /// <param name="description"></param>
        /// <param name="priority"></param>
        /// <param name="deadline"></param>
        /// <param name="columnId"></param>
        /// <param name="creatorId"></param>
        /// <param name="assigneeId"></param>
        public void CreateTask(string title, string description, string priority, DateTime deadline,
                               int columnId, int creatorId, int? assigneeId)
        {
            // Вычисляем позицию 
            int maxPosition = 0;
            var existingTasks = _db.Tasks.Where(t => t.ColumnId == columnId).ToList();
            if (existingTasks.Any()) maxPosition = existingTasks.Max(t => t.Position) + 1;

            var newTask = new Task
            {
                Title = title,
                Description = description,
                Priority = priority,
                Deadline = deadline,
                CreatedAt = DateTime.Now,
                Position = maxPosition,
                ColumnId = columnId,
                CreatorId = creatorId,
                AssigneeId = assigneeId
            };

            _db.Tasks.Add(newTask);
            _db.SaveChanges();
        }

        // Обновляем существующую задачу
        public void UpdateTask(int taskId, string title, string description, string priority, DateTime deadline,
                               int columnId, int? assigneeId)
        {
            var task = _db.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task == null) return;

            task.Title = title;
            task.Description = description;
            task.Priority = priority;
            task.Deadline = deadline;
            task.AssigneeId = assigneeId;

            // Если колонка изменилась, то пересчитываем позицию
            if (task.ColumnId != columnId)
            {
                int maxPos = 0;
                var colTasks = _db.Tasks.Where(t => t.ColumnId == columnId && t.Id != task.Id).ToList();
                if (colTasks.Any()) maxPos = colTasks.Max(t => t.Position) + 1;

                task.ColumnId = columnId;
                task.Position = maxPos;
            }

            _db.SaveChanges();
        }

        /// <summary>
        /// Перемещает задачу в другую колонку (для Drag-and-Drop)
        /// </summary>
        /// <param name="taskId"></param>
        /// <param name="newColumnId"></param>
        public void MoveTask(int taskId, int newColumnId)
        {
            var task = _db.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task == null || task.ColumnId == newColumnId) return;

            int maxPos = 0;
            var tasksInNewCol = _db.Tasks.Where(t => t.ColumnId == newColumnId).ToList();
            if (tasksInNewCol.Any()) maxPos = tasksInNewCol.Max(t => t.Position) + 1;

            task.ColumnId = newColumnId;
            task.Position = maxPos;
            _db.SaveChanges();
        }


        /// <summary>
        /// Удаляет задачу
        /// </summary>
        /// <param name="taskId"></param>
        public void DeleteTask(int taskId)
        {
            var task = _db.Tasks.FirstOrDefault(t => t.Id == taskId);
            if (task != null)
            {
                _db.Tasks.Remove(task);
                _db.SaveChanges();
            }
        }
    }
}
