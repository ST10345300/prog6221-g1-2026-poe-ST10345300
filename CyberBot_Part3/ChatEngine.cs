using System;
using System.Collections.Generic;
using System.Linq;
using CyberBot.Data;
using CyberBot.Models;
using CyberBot.Services;

namespace CyberBot
{
    /// <summary>Signals the GUI to perform a follow-up action after a reply.</summary>
    public enum ChatAction
    {
        None,
        RefreshTasks,     // a task changed — reload the Tasks tab
        StartQuiz,        // open and start the quiz
        ShowActivityLog   // switch to the Activity Log tab
    }

    /// <summary>A chatbot reply: the text to show plus an optional GUI action.</summary>
    public class BotReply
    {
        public string Text { get; set; } = "";
        public ChatAction Action { get; set; } = ChatAction.None;

        public BotReply(string text, ChatAction action = ChatAction.None)
        {
            Text = text;
            Action = action;
        }
    }

    /// <summary>
    /// Central chatbot logic. Carries over every Part 2 feature
    /// (keyword recognition, random responses, conversation flow, memory/recall,
    /// sentiment detection, error handling) and adds Part 3 features:
    /// NLP intent routing, the Task Assistant, the quiz launcher, and the
    /// activity log — all wired together through one entry point, GetResponse().
    /// </summary>
    public class ChatEngine
    {
        // ─── Public State ────────────────────────────────────────────────────────
        public string UserName { get; private set; } = "User";
        public string CurrentMoodEmoji { get; private set; } = "😐 Neutral";

        // ─── Part 3 collaborators ──────────────────────────────────────────────────
        private readonly TaskRepository _tasks;
        private readonly ActivityLogger _log;
        private readonly NlpProcessor _nlp = new NlpProcessor();

        // ─── Private State ───────────────────────────────────────────────────────
        private readonly Random _random = new Random();
        private string _lastTopic = "";
        private string _userInterest = "";
        private string _detectedSentiment = "neutral";

        // Multi-turn reminder flow: the task we just added and are offering a reminder for.
        private int _pendingReminderTaskId = -1;

        private readonly Dictionary<string, string> _memory = new Dictionary<string, string>();

        public ChatEngine(TaskRepository tasks, ActivityLogger log)
        {
            _tasks = tasks;
            _log = log;
        }

        // ─── Keyword → Multi-Response dictionary (Part 2) ────────────────────────
        private readonly Dictionary<string, List<string>> _keywordResponses =
            new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["password"] = new List<string>
            {
                "🔐 Use strong, unique passwords for every account. A good password is at least 12 characters and mixes letters, numbers, and symbols.",
                "🔐 Never reuse passwords across sites. If one site is breached, attackers try those credentials everywhere — known as 'credential stuffing'.",
                "🔐 Consider using a reputable password manager like Bitwarden or KeePass to generate and store strong passwords securely.",
                "🔐 Enable two-factor authentication (2FA) in addition to a strong password. It adds a critical second layer of protection."
            },
            ["phishing"] = new List<string>
            {
                "🎣 Be cautious of emails or messages asking for personal information. Legitimate organisations never ask for passwords via email.",
                "🎣 Check the sender's email address carefully. Phishing emails often use addresses that look similar to real ones (e.g. support@paypa1.com).",
                "🎣 Hover over links before clicking to see the real URL. If it doesn't match the claimed site, don't click it.",
                "🎣 Watch for urgency tactics — 'Your account will be suspended in 24 hours!' These are designed to panic you into acting without thinking."
            },
            ["privacy"] = new List<string>
            {
                "🛡️ Review the privacy settings on all your social media accounts. Limit what strangers can see about you.",
                "🛡️ Be careful what personal information you share online. Your full name, address, phone number, and ID details can be used for identity theft.",
                "🛡️ Use a VPN on public Wi-Fi to encrypt your internet traffic and protect your privacy.",
                "🛡️ Regularly check which apps have permission to access your camera, microphone, and location. Revoke permissions you don't need."
            },
            ["browsing"] = new List<string>
            {
                "🌐 Always check for HTTPS (the padlock icon) before entering any sensitive information on a website.",
                "🌐 Keep your browser and plugins updated. Outdated software is one of the most common ways attackers compromise systems.",
                "🌐 Avoid downloading files from untrusted websites. Even PDFs can contain malicious code.",
                "🌐 Use a reputable ad-blocker — some malicious ads (malvertising) can infect your device just by being displayed."
            },
            ["malware"] = new List<string>
            {
                "🦠 Install reputable antivirus software and keep it updated. Run regular scans on your system.",
                "🦠 Never open email attachments from unknown senders — even Word documents can execute malicious macros.",
                "🦠 Ransomware is a growing threat in South Africa. Back up your important files regularly to an offline or cloud location.",
                "🦠 Keep your operating system and all software up to date. Most malware exploits known vulnerabilities that patches have already fixed."
            },
            ["vpn"] = new List<string>
            {
                "📶 A VPN (Virtual Private Network) encrypts your internet connection, making it much harder for attackers or ISPs to spy on your traffic.",
                "📶 Always use a VPN on public Wi-Fi networks — coffee shops, airports, and hotels are prime spots for man-in-the-middle attacks.",
                "📶 Choose a VPN with a no-logs policy. Free VPNs often sell your data to third parties, defeating the purpose.",
                "📶 A VPN hides your IP address, adding a layer of anonymity online. However, it does not make you completely anonymous."
            },
            ["scam"] = new List<string>
            {
                "⚠️ Common South African scams include 'advance fee' fraud, fake job offers, and SIM-swap attacks. Always verify unexpected contacts.",
                "⚠️ If an offer sounds too good to be true — lottery wins, unexpected inheritances — it almost certainly is a scam.",
                "⚠️ SIM-swap fraud is a major threat in SA. Contact your mobile provider to add a PIN to your account to prevent unauthorised SIM swaps."
            },
            ["2fa"] = new List<string>
            {
                "🔑 Two-Factor Authentication (2FA) requires a second proof of identity beyond your password — like a code sent to your phone.",
                "🔑 Use an authenticator app (e.g. Google Authenticator, Microsoft Authenticator) rather than SMS 2FA when possible — SMS can be intercepted.",
                "🔑 Enable 2FA on your email first — it's usually the 'master key' that can reset all your other accounts."
            }
        };

        private readonly Dictionary<string, string> _directResponses =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["how are you"] = "I'm running at full capacity and ready to help you stay safe online! 💻",
            ["what is your purpose"] = "I'm a Cybersecurity Awareness Assistant. My goal is to educate South African citizens about online threats and how to protect themselves.",
            ["what can i ask you about"] = "You can ask me about: passwords, phishing, privacy, safe browsing, malware, VPNs, scams, and 2FA. I can also manage cybersecurity tasks, run a quiz, and show an activity log!",
            ["help"] = "Here's what I can do:\n  • Cyber topics: password, phishing, privacy, browsing, malware, vpn, scam, 2fa\n  • Tasks: \"add a task to enable 2FA\", \"remind me to update my password tomorrow\"\n  • View tasks: \"show my tasks\"\n  • Quiz: \"start the quiz\" or \"test my knowledge\"\n  • Activity log: \"show activity log\" or \"what have you done for me?\"\nYou can also say 'give me a tip', 'tell me more', or 'explain more'.",
            ["hello"] = "Hello! 👋 How can I help you with cybersecurity today?",
            ["hi"] = "Hi there! Ask me anything about staying safe online. 🛡️",
            ["bye"] = "Stay safe online! Goodbye! 👋",
            ["goodbye"] = "Take care and stay vigilant online! Goodbye! 👋",
            ["thank you"] = "You're welcome! Cybersecurity awareness is everyone's responsibility. 🛡️",
            ["thanks"] = "Happy to help! Stay safe out there. 🛡️"
        };

        // Sentiment keyword lists (Part 2)
        private readonly List<string> _worryKeywords = new List<string>
            { "worried", "scared", "afraid", "nervous", "anxious", "frightened", "concerned", "stressed" };
        private readonly List<string> _frustratedKeywords = new List<string>
            { "frustrated", "angry", "annoyed", "confused", "lost", "overwhelmed", "don't understand", "not sure" };
        private readonly List<string> _curiousKeywords = new List<string>
            { "curious", "interesting", "wonder", "want to know", "tell me more", "explain", "more details", "how does" };
        private readonly List<string> _positiveKeywords = new List<string>
            { "great", "awesome", "thanks", "helpful", "good", "excellent", "perfect", "love", "nice" };

        // ─── Public API ────────────────────────────────────────────────────────────
        public void SetUserName(string name)
        {
            UserName = string.IsNullOrWhiteSpace(name) ? "User" : name.Trim();
            _memory["name"] = UserName;
        }

        /// <summary>
        /// Single entry point for all user input. Runs sentiment detection, then
        /// tries NLP intents (Part 3), then falls back to Part 2 topic logic.
        /// </summary>
        public BotReply GetResponse(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new BotReply("I didn't catch that. Could you try typing something?");

            string lower = input.ToLower().Trim();

            // 1. Sentiment (affects tone of every reply).
            DetectSentiment(lower);

            // 2. Are we mid-way through offering a reminder? Handle the yes/no follow-up.
            if (_pendingReminderTaskId != -1)
            {
                var pendingReply = HandlePendingReminder(lower);
                if (pendingReply != null) return pendingReply;
            }

            // 3. Memory cues ("I'm interested in privacy").
            CheckForMemoryCues(lower);

            // 4. NLP intent routing (Part 3).
            var intent = _nlp.Parse(input);
            switch (intent.Type)
            {
                case IntentType.AddTask:
                case IntentType.SetReminder:
                    return HandleAddTask(intent);
                case IntentType.ShowTasks:
                    return HandleShowTasks();
                case IntentType.CompleteTask:
                    return HandleCompleteTask(intent);
                case IntentType.DeleteTask:
                    return HandleDeleteTask(intent);
                case IntentType.StartQuiz:
                    _log.Log("Quiz started from chat command.");
                    return new BotReply(
                        ApplySentimentWrapper("Let's test your cybersecurity knowledge! 🎮 Opening the quiz now..."),
                        ChatAction.StartQuiz);
                case IntentType.ShowActivityLog:
                    _log.Log("Displayed activity log.");
                    return new BotReply(_log.BuildSummary(10), ChatAction.ShowActivityLog);
            }

            // 5. Conversation flow follow-ups ("tell me more").
            if (IsFollowUp(lower))
                return new BotReply(HandleFollowUp());

            // 6. Keyword recognition with random responses. Checked before the
            //    generic greetings so a topic word always wins (e.g. "phishing"
            //    must not be mistaken for the greeting "hi" hidden inside it).
            foreach (var pair in _keywordResponses)
            {
                if (lower.Contains(pair.Key))
                {
                    _lastTopic = pair.Key;
                    return new BotReply(ApplySentimentWrapper(GetRandomResponse(pair.Value)));
                }
            }

            // 7. Direct responses (greetings, help). Whole-word match so short
            //    keys like "hi" don't trigger on substrings of other words.
            foreach (var pair in _directResponses)
                if (System.Text.RegularExpressions.Regex.IsMatch(
                        lower, $@"\b{System.Text.RegularExpressions.Regex.Escape(pair.Key)}\b"))
                    return new BotReply(ApplySentimentWrapper(pair.Value));

            // 8. Default / error handling — kept rare, per the NLP brief.
            return new BotReply($"I'm not sure I understood that, {UserName}. Could you rephrase? " +
                                "Type 'help' to see everything I can do.");
        }

        public string GetMemorySummary()
        {
            if (_memory.Count == 0) return "";
            return string.Join("\n", _memory.Select(kv => $"• {kv.Key}: {kv.Value}"));
        }

        // ─── Task Assistant handlers (Part 3) ──────────────────────────────────────
        private BotReply HandleAddTask(Intent intent)
        {
            string title = intent.TaskTitle;
            string description = BuildDescription(title);

            DateTime? reminder = intent.HasReminder
                ? DateTime.Now.AddDays(intent.ReminderInDays!.Value)
                : (DateTime?)null;

            var task = _tasks.AddTask(title, description, reminder);
            _log.Log($"Task added: '{task.Title}'" +
                     (reminder != null ? $" (reminder {task.ReminderText})." : " (no reminder set)."));

            if (reminder != null)
            {
                string when = intent.ReminderInDays == 0 ? "today"
                            : intent.ReminderInDays == 1 ? "tomorrow"
                            : $"in {intent.ReminderInDays} days";
                return new BotReply(
                    ApplySentimentWrapper($"✅ Task added: \"{task.Title}\". Got it! I'll remind you {when} " +
                                          $"({reminder:dd MMM yyyy})."),
                    ChatAction.RefreshTasks);
            }

            // No reminder yet — offer one (multi-turn flow).
            _pendingReminderTaskId = task.Id;
            return new BotReply(
                ApplySentimentWrapper($"✅ Task added: \"{task.Title}\" — {description} " +
                                      "Would you like a reminder? (e.g. \"yes, in 3 days\" or \"no\")"),
                ChatAction.RefreshTasks);
        }

        private BotReply? HandlePendingReminder(string lower)
        {
            // User declines.
            if (lower.StartsWith("no") || lower.Contains("no thanks") || lower == "n")
            {
                _pendingReminderTaskId = -1;
                return new BotReply("No problem — no reminder set. You can add one any time from the Tasks tab.");
            }

            // User accepts (with or without a timeframe).
            bool affirmative = lower.StartsWith("yes") || lower.StartsWith("yeah") ||
                               lower.StartsWith("sure") || lower.StartsWith("ok") || lower.Contains("remind");
            int? days = ExtractDaysFromText(lower);

            if (affirmative || days.HasValue)
            {
                if (!days.HasValue)
                    return new BotReply("Sure! In how many days should I remind you? (e.g. \"in 3 days\" or \"tomorrow\")");

                var reminder = DateTime.Now.AddDays(days.Value);
                _tasks.UpdateReminder(_pendingReminderTaskId, reminder);
                _log.Log($"Reminder set for task #{_pendingReminderTaskId} on {reminder:dd MMM yyyy}.");
                _pendingReminderTaskId = -1;

                string when = days == 0 ? "today" : days == 1 ? "tomorrow" : $"in {days} days";
                return new BotReply($"Got it! I'll remind you {when} ({reminder:dd MMM yyyy}). 🔔",
                                    ChatAction.RefreshTasks);
            }

            // Not a yes/no answer — abandon the pending flow and let normal logic run.
            _pendingReminderTaskId = -1;
            return null;
        }

        private BotReply HandleShowTasks()
        {
            var tasks = _tasks.GetAllTasks();
            _log.Log("Viewed task list.");
            if (tasks.Count == 0)
                return new BotReply("You have no tasks yet. Try: \"add a task to enable two-factor authentication\".",
                                    ChatAction.RefreshTasks);

            var lines = tasks.Select(t =>
                $"  #{t.Id} {t.StatusText} — {t.Title} ({t.ReminderText})");
            return new BotReply("Here are your cybersecurity tasks:\n" + string.Join("\n", lines),
                                ChatAction.RefreshTasks);
        }

        private BotReply HandleCompleteTask(Intent intent)
        {
            if (!int.TryParse(intent.TaskTitle, out int id))
                return new BotReply("Which task number should I mark complete? Try \"complete task 1\" " +
                                    "(or use the ✔ button on the Tasks tab).");
            _tasks.MarkComplete(id);
            _log.Log($"Task #{id} marked as completed.");
            return new BotReply($"✔ Task #{id} marked as completed. Great progress, {UserName}!",
                                ChatAction.RefreshTasks);
        }

        private BotReply HandleDeleteTask(Intent intent)
        {
            if (!int.TryParse(intent.TaskTitle, out int id))
                return new BotReply("Which task number should I delete? Try \"delete task 2\".");
            _tasks.DeleteTask(id);
            _log.Log($"Task #{id} deleted.");
            return new BotReply($"🗑️ Task #{id} deleted.", ChatAction.RefreshTasks);
        }

        /// <summary>Gives a sensible default description based on keywords in the title.</summary>
        private string BuildDescription(string title)
        {
            string t = title.ToLowerInvariant();
            if (t.Contains("2fa") || t.Contains("two-factor") || t.Contains("two factor") || t.Contains("authentication"))
                return "Enable two-factor authentication for stronger account protection.";
            if (t.Contains("password"))
                return "Update to a strong, unique password and store it in a password manager.";
            if (t.Contains("privacy"))
                return "Review account privacy settings to ensure your data is protected.";
            if (t.Contains("backup") || t.Contains("back up"))
                return "Back up important files to an offline or cloud location.";
            if (t.Contains("update"))
                return "Install the latest security updates to patch known vulnerabilities.";
            return "Cybersecurity task to help keep you safe online.";
        }

        // ─── Part 2 helpers ────────────────────────────────────────────────────────
        private string GetRandomResponse(List<string> responses) => responses[_random.Next(responses.Count)];

        private bool IsFollowUp(string lower)
        {
            var phrases = new[]
            {
                "tell me more", "explain more", "give me another tip", "give me a tip",
                "more info", "continue", "go on", "what else", "another tip",
                "more details", "expand on that"
            };
            return phrases.Any(p => lower.Contains(p));
        }

        private string HandleFollowUp()
        {
            if (!string.IsNullOrEmpty(_lastTopic) && _keywordResponses.ContainsKey(_lastTopic))
                return ApplySentimentWrapper($"Here's more on {_lastTopic}:\n{GetRandomResponse(_keywordResponses[_lastTopic])}");
            return $"Could you tell me which topic you'd like more on, {UserName}? " +
                   "Try a keyword like 'password', 'phishing', or 'privacy'.";
        }

        private void DetectSentiment(string lower)
        {
            if (_worryKeywords.Any(k => lower.Contains(k))) { _detectedSentiment = "worried"; CurrentMoodEmoji = "😟 Worried"; }
            else if (_frustratedKeywords.Any(k => lower.Contains(k))) { _detectedSentiment = "frustrated"; CurrentMoodEmoji = "😤 Frustrated"; }
            else if (_curiousKeywords.Any(k => lower.Contains(k))) { _detectedSentiment = "curious"; CurrentMoodEmoji = "🤔 Curious"; }
            else if (_positiveKeywords.Any(k => lower.Contains(k))) { _detectedSentiment = "positive"; CurrentMoodEmoji = "😊 Positive"; }
            else { _detectedSentiment = "neutral"; CurrentMoodEmoji = "😐 Neutral"; }
        }

        private string ApplySentimentWrapper(string baseResponse)
        {
            switch (_detectedSentiment)
            {
                case "worried":
                    return $"It's completely understandable to feel worried about this, {UserName}. " +
                           $"You're taking the right step by learning about it! 💪\n\n{baseResponse}";
                case "frustrated":
                    return $"I hear you, {UserName}. Cybersecurity can be overwhelming. " +
                           $"Let me break it down simply:\n\n{baseResponse}";
                case "curious":
                    return $"Great question, {UserName}! I love the curiosity. 🔍\n\n{baseResponse}";
                case "positive":
                    return $"Glad you're enthusiastic about this, {UserName}! 🎉\n\n{baseResponse}";
                default:
                    return baseResponse;
            }
        }

        private void CheckForMemoryCues(string lower)
        {
            var interestPhrases = new[] { "interested in", "care about", "want to learn about", "focus on" };
            foreach (var phrase in interestPhrases)
            {
                int idx = lower.IndexOf(phrase, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string after = lower.Substring(idx + phrase.Length).Trim();
                    foreach (var key in _keywordResponses.Keys)
                    {
                        if (after.Contains(key))
                        {
                            _userInterest = key;
                            _memory["interest"] = key;
                            return;
                        }
                    }
                    if (!string.IsNullOrEmpty(after))
                    {
                        _userInterest = after.Split(' ')[0];
                        _memory["interest"] = _userInterest;
                    }
                }
            }

            var jobPhrases = new[] { "i work as", "my job is", "i am a ", "i'm a " };
            foreach (var phrase in jobPhrases)
            {
                int idx = lower.IndexOf(phrase, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string after = lower.Substring(idx + phrase.Length).Trim();
                    if (!string.IsNullOrEmpty(after))
                        _memory["job"] = after.Split('.', ',')[0].Trim();
                }
            }
        }

        /// <summary>Reads "in N days/weeks", "tomorrow", "today" from a free-text answer.</summary>
        private int? ExtractDaysFromText(string lower)
        {
            if (lower.Contains("tomorrow")) return 1;
            if (lower.Contains("today")) return 0;
            if (lower.Contains("next week")) return 7;
            var m = System.Text.RegularExpressions.Regex.Match(lower, @"(\d+)\s*(day|days|week|weeks)");
            if (m.Success)
            {
                int n = int.Parse(m.Groups[1].Value);
                return m.Groups[2].Value.StartsWith("week") ? n * 7 : n;
            }
            // A bare number like "3" also works as a day count.
            var bare = System.Text.RegularExpressions.Regex.Match(lower, @"^\D*(\d+)\D*$");
            if (bare.Success) return int.Parse(bare.Groups[1].Value);
            return null;
        }
    }
}
