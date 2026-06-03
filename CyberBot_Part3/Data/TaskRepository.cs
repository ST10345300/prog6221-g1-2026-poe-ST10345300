using System;
using System.Collections.Generic;
using System.Linq;
using CyberBot.Models;
using MySqlConnector;

namespace CyberBot.Data
{
    /// <summary>
    /// Handles all persistence for cybersecurity tasks.
    ///
    /// Primary store is a MySQL database (as required by the POE). On startup the
    /// repository auto-creates the database and the "tasks" table if they do not
    /// exist, so the marker only needs a running MySQL server.
    ///
    /// If MySQL cannot be reached, the repository degrades gracefully to an
    /// in-memory list so the rest of the application keeps working and never
    /// crashes. <see cref="IsDatabaseConnected"/> reports which mode is active.
    /// </summary>
    public class TaskRepository
    {
        // ─── Connection configuration ────────────────────────────────────────────
        // Adjust these to match your local MySQL install (see README).
        private const string Host = "localhost";
        private const string Port = "3306";
        private const string User = "root";
        private const string Password = "";          // set your MySQL root password here
        private const string DatabaseName = "cyberbot";

        private readonly string _serverConnString;    // no database (used to CREATE DATABASE)
        private readonly string _dbConnString;         // includes the database

        // In-memory fallback store
        private readonly List<CyberTask> _fallback = new List<CyberTask>();
        private int _fallbackNextId = 1;

        public bool IsDatabaseConnected { get; private set; }
        public string StatusMessage { get; private set; } = "";

        public TaskRepository()
        {
            _serverConnString = $"Server={Host};Port={Port};User ID={User};Password={Password};";
            _dbConnString = $"Server={Host};Port={Port};User ID={User};Password={Password};Database={DatabaseName};";
            Initialise();
        }

        // ─── Schema setup ────────────────────────────────────────────────────────
        private void Initialise()
        {
            try
            {
                using (var conn = new MySqlConnection(_serverConnString))
                {
                    conn.Open();
                    using var createDb = conn.CreateCommand();
                    createDb.CommandText = $"CREATE DATABASE IF NOT EXISTS `{DatabaseName}`;";
                    createDb.ExecuteNonQuery();
                }

                using (var conn = new MySqlConnection(_dbConnString))
                {
                    conn.Open();
                    using var createTable = conn.CreateCommand();
                    createTable.CommandText = @"
                        CREATE TABLE IF NOT EXISTS tasks (
                            Id           INT AUTO_INCREMENT PRIMARY KEY,
                            Title        VARCHAR(255) NOT NULL,
                            Description  TEXT,
                            ReminderDate DATETIME NULL,
                            IsCompleted  TINYINT(1) NOT NULL DEFAULT 0,
                            CreatedAt    DATETIME NOT NULL
                        );";
                    createTable.ExecuteNonQuery();
                }

                IsDatabaseConnected = true;
                StatusMessage = "Connected to MySQL database 'cyberbot'.";
            }
            catch (Exception ex)
            {
                IsDatabaseConnected = false;
                StatusMessage = "MySQL unavailable — using in-memory storage for this session. " +
                                "(" + ex.Message + ")";
            }
        }

        // ─── CRUD: Create ──────────────────────────────────────────────────────────
        public CyberTask AddTask(string title, string description, DateTime? reminder)
        {
            var task = new CyberTask
            {
                Title = title,
                Description = description,
                ReminderDate = reminder,
                IsCompleted = false,
                CreatedAt = DateTime.Now
            };

            if (!IsDatabaseConnected)
            {
                task.Id = _fallbackNextId++;
                _fallback.Add(task);
                return task;
            }

            try
            {
                using var conn = new MySqlConnection(_dbConnString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"INSERT INTO tasks (Title, Description, ReminderDate, IsCompleted, CreatedAt)
                                    VALUES (@title, @desc, @reminder, 0, @created);
                                    SELECT LAST_INSERT_ID();";
                cmd.Parameters.AddWithValue("@title", title);
                cmd.Parameters.AddWithValue("@desc", description);
                cmd.Parameters.AddWithValue("@reminder", (object?)reminder ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@created", task.CreatedAt);
                task.Id = Convert.ToInt32(cmd.ExecuteScalar());
            }
            catch (Exception ex)
            {
                StatusMessage = "Write failed, using memory: " + ex.Message;
                task.Id = _fallbackNextId++;
                _fallback.Add(task);
            }
            return task;
        }

        // ─── CRUD: Read ──────────────────────────────────────────────────────────
        public List<CyberTask> GetAllTasks()
        {
            if (!IsDatabaseConnected)
                return _fallback.OrderBy(t => t.IsCompleted).ThenBy(t => t.Id).ToList();

            var list = new List<CyberTask>();
            try
            {
                using var conn = new MySqlConnection(_dbConnString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id, Title, Description, ReminderDate, IsCompleted, CreatedAt " +
                                  "FROM tasks ORDER BY IsCompleted ASC, Id ASC;";
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new CyberTask
                    {
                        Id = reader.GetInt32("Id"),
                        Title = reader.GetString("Title"),
                        Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                                        ? "" : reader.GetString("Description"),
                        ReminderDate = reader.IsDBNull(reader.GetOrdinal("ReminderDate"))
                                        ? null : reader.GetDateTime("ReminderDate"),
                        IsCompleted = reader.GetBoolean("IsCompleted"),
                        CreatedAt = reader.GetDateTime("CreatedAt")
                    });
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "Read failed: " + ex.Message;
            }
            return list;
        }

        // ─── CRUD: Update (mark complete) ──────────────────────────────────────────
        public void MarkComplete(int id)
        {
            if (!IsDatabaseConnected)
            {
                var t = _fallback.FirstOrDefault(x => x.Id == id);
                if (t != null) t.IsCompleted = true;
                return;
            }

            try
            {
                using var conn = new MySqlConnection(_dbConnString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE tasks SET IsCompleted = 1 WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { StatusMessage = "Update failed: " + ex.Message; }
        }

        // ─── CRUD: Update (reminder) ───────────────────────────────────────────────
        public void UpdateReminder(int id, DateTime reminder)
        {
            if (!IsDatabaseConnected)
            {
                var t = _fallback.FirstOrDefault(x => x.Id == id);
                if (t != null) t.ReminderDate = reminder;
                return;
            }

            try
            {
                using var conn = new MySqlConnection(_dbConnString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE tasks SET ReminderDate = @reminder WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@reminder", reminder);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { StatusMessage = "Update failed: " + ex.Message; }
        }

        // ─── CRUD: Delete ──────────────────────────────────────────────────────────
        public void DeleteTask(int id)
        {
            if (!IsDatabaseConnected)
            {
                _fallback.RemoveAll(x => x.Id == id);
                return;
            }

            try
            {
                using var conn = new MySqlConnection(_dbConnString);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM tasks WHERE Id = @id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { StatusMessage = "Delete failed: " + ex.Message; }
        }
    }
}
