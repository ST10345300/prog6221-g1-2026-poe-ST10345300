using System.Collections.Generic;
using CyberBot.Models;

namespace CyberBot.Services
{
    /// <summary>
    /// Drives the cybersecurity mini-game (quiz). Holds a bank of 12 questions
    /// (a mix of multiple-choice and true/false), serves them one at a time,
    /// tracks the score, and produces final feedback based on the result.
    /// </summary>
    public class QuizService
    {
        private readonly List<QuizQuestion> _questions = new List<QuizQuestion>();

        private int _currentIndex = -1;
        public int Score { get; private set; }
        public bool IsRunning { get; private set; }

        public int TotalQuestions => _questions.Count;
        public int CurrentNumber => _currentIndex + 1;   // 1-based for display

        public QuizService()
        {
            BuildQuestionBank();
        }

        // ─── Game control ──────────────────────────────────────────────────────────
        public void Start()
        {
            Score = 0;
            _currentIndex = -1;
            IsRunning = true;
        }

        /// <summary>Advances to the next question, or null when the quiz is finished.</summary>
        public QuizQuestion? NextQuestion()
        {
            _currentIndex++;
            if (_currentIndex >= _questions.Count)
            {
                IsRunning = false;
                return null;
            }
            return _questions[_currentIndex];
        }

        public QuizQuestion CurrentQuestion => _questions[_currentIndex];

        public bool HasMore => _currentIndex < _questions.Count - 1;

        /// <summary>
        /// Submits an answer for the current question, updates the score and
        /// returns immediate feedback (correct/incorrect + explanation).
        /// </summary>
        public string SubmitAnswer(int selectedIndex)
        {
            var q = _questions[_currentIndex];
            if (q.IsCorrect(selectedIndex))
            {
                Score++;
                return $"✅ Correct!  {q.Explanation}";
            }
            string correct = q.Options[q.CorrectIndex];
            return $"❌ Not quite. The correct answer was \"{correct}\".  {q.Explanation}";
        }

        // ─── Final feedback ──────────────────────────────────────────────────────────
        public string FinalFeedback()
        {
            double pct = TotalQuestions == 0 ? 0 : (double)Score / TotalQuestions * 100;
            string verdict = pct switch
            {
                >= 90 => "🏆 Great job! You're a cybersecurity pro!",
                >= 70 => "👍 Well done! You have solid cybersecurity awareness.",
                >= 50 => "🙂 Not bad — but keep learning to stay safe online!",
                _ => "📚 Keep learning to stay safe online! Review the tips and try again."
            };
            return $"Quiz complete! You scored {Score}/{TotalQuestions} ({pct:0}%).\n{verdict}";
        }

        // ─── Question bank (12 questions) ──────────────────────────────────────────
        private void BuildQuestionBank()
        {
            _questions.Add(new QuizQuestion
            {
                Question = "What should you do if you receive an email asking for your password?",
                Options = new List<string> { "Reply with your password", "Delete the email", "Report the email as phishing", "Forward it to friends" },
                CorrectIndex = 2,
                Explanation = "Reporting phishing emails helps prevent scams. Legitimate organisations never ask for your password by email."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "True or False: Using the same password for every account is safe as long as it is very strong.",
                Options = new List<string> { "True", "False" },
                CorrectIndex = 1,
                Explanation = "Reusing passwords is risky — if one site is breached, attackers try those credentials everywhere (credential stuffing)."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "Which of these makes the strongest password?",
                Options = new List<string> { "Your pet's name", "123456", "A 12+ character mix of letters, numbers & symbols", "Your date of birth" },
                CorrectIndex = 2,
                Explanation = "Long passphrases that mix character types are far harder to crack than personal details or common sequences."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "What does two-factor authentication (2FA) add to your login?",
                Options = new List<string> { "A faster login", "A second proof of identity", "A stronger password automatically", "Free antivirus" },
                CorrectIndex = 1,
                Explanation = "2FA requires a second factor (like a code on your phone), so a stolen password alone is not enough to log in."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "True or False: A padlock / HTTPS in the address bar guarantees a website is run by an honest company.",
                Options = new List<string> { "True", "False" },
                CorrectIndex = 1,
                Explanation = "HTTPS only means the connection is encrypted. Scam sites can also use HTTPS, so always check the domain too."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "You get an SMS: 'You won R50,000! Click this link to claim.' What is it most likely?",
                Options = new List<string> { "A genuine prize", "A phishing / smishing scam", "Your bank being helpful", "A software update" },
                CorrectIndex = 1,
                Explanation = "Unexpected 'you won' messages with urgent links are classic phishing (via SMS, called 'smishing')."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "What is the safest way to use public Wi-Fi (e.g. at a mall)?",
                Options = new List<string> { "Do your online banking quickly", "Connect through a VPN", "Turn off your screen lock", "Share the password widely" },
                CorrectIndex = 1,
                Explanation = "A VPN encrypts your traffic on untrusted networks, protecting you from man-in-the-middle attacks."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "What is 'social engineering' in cybersecurity?",
                Options = new List<string> { "Building social networks", "Manipulating people into giving up information", "A type of antivirus", "Coding a website" },
                CorrectIndex = 1,
                Explanation = "Social engineering tricks people (not computers) into revealing data or granting access — e.g. pretending to be IT support."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "True or False: It's fine to install software updates whenever it's convenient, even months later.",
                Options = new List<string> { "True", "False" },
                CorrectIndex = 1,
                Explanation = "Updates often patch security holes. Delaying them leaves known vulnerabilities open for attackers to exploit."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "A SIM-swap attack is dangerous mainly because it can let attackers...",
                Options = new List<string> { "Charge your airtime", "Intercept your SMS 2FA codes", "Slow your phone down", "Change your ringtone" },
                CorrectIndex = 1,
                Explanation = "By hijacking your number, attackers receive your SMS one-time codes and can take over accounts. Add a SIM-swap PIN with your provider."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "What is ransomware?",
                Options = new List<string> { "Software that speeds up your PC", "Malware that locks your files and demands payment", "A free backup tool", "A type of firewall" },
                CorrectIndex = 1,
                Explanation = "Ransomware encrypts your files and demands a ransom. Regular offline backups are the best defence."
            });

            _questions.Add(new QuizQuestion
            {
                Question = "True or False: You should hover over a link to check the real URL before clicking it.",
                Options = new List<string> { "True", "False" },
                CorrectIndex = 0,
                Explanation = "Correct — hovering reveals the true destination. If it doesn't match the claimed site, don't click."
            });
        }
    }
}
