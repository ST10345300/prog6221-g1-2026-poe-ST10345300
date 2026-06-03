using System;

namespace CyberBot.Models
{
    /// <summary>
    /// Represents a single cybersecurity task created by the user.
    /// Mirrors one row in the MySQL "tasks" table.
    /// </summary>
    public class CyberTask
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";

        /// <summary>Optional reminder date. Null means no reminder was set.</summary>
        public DateTime? ReminderDate { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>Human-friendly reminder text for display in the GUI / chat.</summary>
        public string ReminderText
        {
            get
            {
                if (ReminderDate == null) return "No reminder";
                var days = (ReminderDate.Value.Date - DateTime.Now.Date).Days;
                string when = days switch
                {
                    < 0 => "overdue",
                    0 => "today",
                    1 => "tomorrow",
                    _ => $"in {days} days"
                };
                return $"Reminder {when} ({ReminderDate.Value:dd MMM yyyy})";
            }
        }

        public string StatusText => IsCompleted ? "✔ Completed" : "● Pending";

        public override string ToString()
        {
            string title = IsCompleted ? $"[DONE] {Title}" : Title;
            return $"{title} — {Description}  |  {ReminderText}";
        }
    }
}
