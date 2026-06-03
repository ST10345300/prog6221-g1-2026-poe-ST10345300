using System.Collections.Generic;

namespace CyberBot.Models
{
    /// <summary>
    /// A single quiz question. Supports both multiple-choice and true/false
    /// formats — a true/false question simply has two options ("True"/"False").
    /// </summary>
    public class QuizQuestion
    {
        public string Question { get; set; } = "";
        public List<string> Options { get; set; } = new List<string>();

        /// <summary>Zero-based index of the correct option in <see cref="Options"/>.</summary>
        public int CorrectIndex { get; set; }

        /// <summary>Shown after the user answers, to reinforce the concept.</summary>
        public string Explanation { get; set; } = "";

        public bool IsTrueFalse => Options.Count == 2;

        public bool IsCorrect(int selectedIndex) => selectedIndex == CorrectIndex;
    }
}
