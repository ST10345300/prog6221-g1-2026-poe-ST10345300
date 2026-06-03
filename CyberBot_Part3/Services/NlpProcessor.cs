using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace CyberBot.Services
{
    /// <summary>The kind of request the user is making.</summary>
    public enum IntentType
    {
        AddTask,
        SetReminder,
        ShowTasks,
        CompleteTask,
        DeleteTask,
        StartQuiz,
        ShowActivityLog,
        Topic,        // a cybersecurity topic question (handled by Part 2 logic)
        Unknown
    }

    /// <summary>The structured result of interpreting a line of user input.</summary>
    public class Intent
    {
        public IntentType Type { get; set; } = IntentType.Unknown;

        /// <summary>Extracted task title (for AddTask / SetReminder).</summary>
        public string TaskTitle { get; set; } = "";

        /// <summary>Number of days until the reminder, if the user gave a timeframe.</summary>
        public int? ReminderInDays { get; set; }

        /// <summary>True if the user mentioned a reminder/time as well as a task.</summary>
        public bool HasReminder => ReminderInDays.HasValue;
    }

    /// <summary>
    /// A lightweight NLP simulation. Uses string.Contains() and regular
    /// expressions to recognise the user's intent even when requests are
    /// phrased differently (e.g. "add a task to enable 2FA",
    /// "remind me to update my password tomorrow", "I want to take the quiz").
    /// </summary>
    public class NlpProcessor
    {
        // Keyword sets for each intent — kept broad so wording can vary.
        private static readonly string[] AddTaskWords =
            { "add task", "add a task", "create task", "create a task", "new task",
              "make a task", "add to-do", "add todo", "set a task" };

        private static readonly string[] ReminderWords =
            { "remind me", "set a reminder", "set reminder", "add a reminder",
              "reminder to", "remind" };

        private static readonly string[] ShowTaskWords =
            { "show tasks", "show my tasks", "view tasks", "list tasks", "my tasks",
              "see my tasks", "what are my tasks", "task list" };

        private static readonly string[] CompleteWords =
            { "complete task", "mark task", "mark complete", "done with task",
              "finished task", "completed task" };

        private static readonly string[] DeleteWords =
            { "delete task", "remove task", "cancel task" };

        private static readonly string[] QuizWords =
            { "quiz", "mini game", "mini-game", "game", "test my knowledge",
              "test me", "play a game", "start the quiz" };

        private static readonly string[] LogWords =
            { "activity log", "show log", "show activity", "what have you done",
              "recent actions", "what did you do", "history", "show more" };

        public Intent Parse(string input)
        {
            string lower = (input ?? "").ToLowerInvariant().Trim();
            var intent = new Intent();

            // Order matters: more specific intents are checked first.

            // Activity log
            if (LogWords.Any(w => lower.Contains(w)))
            {
                intent.Type = IntentType.ShowActivityLog;
                return intent;
            }

            // Quiz
            if (QuizWords.Any(w => lower.Contains(w)))
            {
                intent.Type = IntentType.StartQuiz;
                return intent;
            }

            // Show tasks
            if (ShowTaskWords.Any(w => lower.Contains(w)))
            {
                intent.Type = IntentType.ShowTasks;
                return intent;
            }

            // Complete a task: "mark task 3 as complete", "complete task 2"
            if (CompleteWords.Any(w => lower.Contains(w)))
            {
                intent.Type = IntentType.CompleteTask;
                intent.ReminderInDays = null;
                intent.TaskTitle = ExtractNumber(lower)?.ToString() ?? "";
                return intent;
            }

            // Delete a task: "delete task 4"
            if (DeleteWords.Any(w => lower.Contains(w)))
            {
                intent.Type = IntentType.DeleteTask;
                intent.TaskTitle = ExtractNumber(lower)?.ToString() ?? "";
                return intent;
            }

            // Add task OR set reminder (both create a task; a reminder also has a timeframe)
            bool isAdd = AddTaskWords.Any(w => lower.Contains(w));
            bool isReminder = ReminderWords.Any(w => lower.Contains(w));

            if (isAdd || isReminder)
            {
                intent.Type = isReminder && !isAdd ? IntentType.SetReminder : IntentType.AddTask;
                intent.TaskTitle = ExtractTaskTitle(lower, input ?? "");
                intent.ReminderInDays = ExtractReminderDays(lower);
                return intent;
            }

            // Otherwise leave as Unknown — the ChatEngine will fall back to the
            // Part 2 keyword/topic logic, which handles "password", "phishing", etc.
            intent.Type = IntentType.Unknown;
            return intent;
        }

        // ─── Extraction helpers ────────────────────────────────────────────────────

        /// <summary>
        /// Pulls the task description out of phrases like
        /// "add a task to enable two-factor authentication" or
        /// "remind me to update my password" or "add task - review privacy settings".
        /// </summary>
        private string ExtractTaskTitle(string lower, string original)
        {
            string working = original.Trim();

            // Cut everything up to and including a "to" / "-" / ":" connector.
            var connectors = new[] { " to ", " - ", "- ", ": ", "-", ":" };
            int bestIdx = -1; int connLen = 0;
            foreach (var c in connectors)
            {
                int idx = lower.IndexOf(c, StringComparison.Ordinal);
                if (idx >= 0 && (bestIdx == -1 || idx < bestIdx))
                {
                    bestIdx = idx; connLen = c.Length;
                }
            }
            if (bestIdx >= 0)
                working = original.Substring(bestIdx + connLen);
            else
            {
                // No connector — strip the leading command words.
                foreach (var w in AddTaskWords.Concat(ReminderWords).OrderByDescending(x => x.Length))
                {
                    int idx = lower.IndexOf(w, StringComparison.Ordinal);
                    if (idx >= 0)
                    {
                        working = original.Substring(idx + w.Length);
                        break;
                    }
                }
            }

            // Remove any trailing reminder clause from the title.
            working = Regex.Replace(working,
                @"\b(remind me|reminder|in \d+\s*(day|days|week|weeks)|tomorrow|today|next week)\b.*$",
                "", RegexOptions.IgnoreCase);

            working = working.Trim().Trim('.', ',', '!', '?', '-', ':').Trim();
            if (string.IsNullOrWhiteSpace(working))
                return "Untitled cybersecurity task";

            // Capitalise the first letter for a tidy title.
            return char.ToUpper(working[0]) + working.Substring(1);
        }

        /// <summary>
        /// Reads a timeframe from the text: "in 3 days", "in 2 weeks",
        /// "tomorrow", "today", "next week". Returns days, or null if none found.
        /// </summary>
        private int? ExtractReminderDays(string lower)
        {
            if (lower.Contains("tomorrow")) return 1;
            if (lower.Contains("today")) return 0;
            if (lower.Contains("next week")) return 7;

            var m = Regex.Match(lower, @"in\s+(\d+)\s*(day|days|week|weeks)");
            if (m.Success)
            {
                int n = int.Parse(m.Groups[1].Value);
                bool weeks = m.Groups[2].Value.StartsWith("week");
                return weeks ? n * 7 : n;
            }
            return null;
        }

        /// <summary>Extracts the first integer from text, e.g. "complete task 3" -> 3.</summary>
        private int? ExtractNumber(string lower)
        {
            var m = Regex.Match(lower, @"\d+");
            return m.Success ? int.Parse(m.Value) : (int?)null;
        }
    }
}
