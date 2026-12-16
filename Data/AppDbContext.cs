using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KanbanBoardCourse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace KanbanBoardCourse.Data
{
    /// <summary>
    /// Отвечает за подключение к MSSQL, 
    /// настройку таблиц и связей между ними
    /// </summary>
    public class AppDbContext : DbContext
    {
        public DbSet<User> Users {  get; set; }
        public DbSet<Column> Columns { get; set; }
        public DbSet<Board> Boards { get; set; }   
        public DbSet<Models.Task> Tasks { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            //строка подключения к серверу

            optionsBuilder.UseSqlServer(@"Server=KOMPUTER\SQLEXPRESS;Database=KanbanDBCourse;Trusted_Connection=True;TrustServerCertificate=True;");
            
        }

        /// <summary>
        /// Связи между сущностями 
        /// </summary>
        /// <param name="modelBuilder"></param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Связь: Создатель задачи 
            // При удалении пользователя задачи не удаляются
            modelBuilder.Entity<Models.Task>()
                .HasOne(t => t.Creator)
                .WithMany(u => u.CreatedTasks)
                .HasForeignKey(t => t.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Связь: Ответственный за задачу
            // При удалении пользователя поле AssigneeId становится null
            modelBuilder.Entity<Models.Task>()
                .HasOne(t => t.Assignee)
                .WithMany(u => u.AssignedTasks)
                .HasForeignKey(t => t.AssigneeId)
                .OnDelete(DeleteBehavior.NoAction); 

            base.OnModelCreating(modelBuilder);
        }

    }
}
