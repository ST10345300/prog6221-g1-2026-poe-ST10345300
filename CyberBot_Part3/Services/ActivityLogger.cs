using System.Collections.Generic;
using System.Linq;
using System.Text;
using CyberBot.Models;

namespace CyberBot.Services
{
    /// <summary>
    /// Records a log of every significant action the chatbot takes
    /// (tasks added/completed/deleted, reminders set, quiz activity, and
    /// NLP-recognised commands). Used by the Activity Log feature.
    /// </summary>
    public class ActivityLogger
    {
        private readonly List<ActivityEntry> _entries = new List<ActivityEntry>();

        /// <summary>Records a new action with the current timestamp.</summary>
        public void Log(string description)
        {
            _entries.Add(new ActivityEntry(description));
        }

        public int Count => _entries.Count;

        /// <summary>Returns the most recent entries (newest first), capped at <paramref name="count"/>.</summary>
        public List<ActivityEntry> GetRecent(int count = 10)
        {
            return _entries.AsEnumerable().Reverse().Take(count).ToList();
        }

        /// <summary>Returns the full history, newest first.</summary>
        public List<ActivityEntry> GetAll()
        {
            return _entries.AsEnumerable().Reverse().ToList();
        }

        /// <summary>
        /// Builds a chat-friendly summary of the last <paramref name="count"/> actions,
        /// as required by the "Show activity log" / "What have you done for me?" command.
        /// </summary>
        public string BuildSummary(int count = 10)
        {
            if (_entries.Count == 0)
                return "I haven't recorded any actions yet. Try adding a task or starting the quiz!";

            var recent = GetRecent(count);
            var sb = new StringBuilder();
            sb.AppendLine("Here's a summary of recent actions:");
            int i = 1;
            foreach (var e in recent)
                sb.AppendLine($"  {i++}. [{e.Timestamp:HH:mm:ss}] {e.Description}");

            if (_entries.Count > count)
                sb.AppendLine($"...and {_entries.Count - count} more. Open the Activity Log tab and click 'Show more' for the full history.");

            return sb.ToString().TrimEnd();
        }
    }
}
