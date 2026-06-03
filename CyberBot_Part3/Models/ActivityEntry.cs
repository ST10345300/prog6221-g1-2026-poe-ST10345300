using System;

namespace CyberBot.Models
{
    /// <summary>
    /// One recorded action taken by the chatbot (task added, reminder set,
    /// quiz started, NLP command recognised, etc.) with a timestamp.
    /// </summary>
    public class ActivityEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Description { get; set; } = "";

        public ActivityEntry() { }

        public ActivityEntry(string description)
        {
            Timestamp = DateTime.Now;
            Description = description;
        }

        public override string ToString() => $"[{Timestamp:HH:mm:ss}] {Description}";
    }
}
