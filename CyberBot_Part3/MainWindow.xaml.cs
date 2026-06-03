using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CyberBot.Data;
using CyberBot.Models;
using CyberBot.Services;

namespace CyberBot
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml.
    ///
    /// Part 3 / POE — integrates every feature into one GUI:
    ///   • Chat tab     : Parts 1 & 2 (voice greeting, ASCII art, keyword recognition,
    ///                    random responses, conversation flow, memory, sentiment) + NLP routing.
    ///   • Tasks tab    : Task Assistant backed by a MySQL database (CRUD + reminders).
    ///   • Quiz tab     : 12-question cybersecurity mini-game with scoring and feedback.
    ///   • Activity tab : timestamped log of every action, last 5–10 with "show more".
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ChatEngine _engine;
        private readonly GreetingService _greetingService;
        private readonly TaskRepository _tasks;
        private readonly ActivityLogger _log;
        private readonly QuizService _quiz;

        private bool _userNameSet = false;
        private bool _logShowAll = false;

        public MainWindow()
        {
            InitializeComponent();

            // Shared collaborators — the chat engine, tasks and log are all wired together.
            _log = new ActivityLogger();
            _tasks = new TaskRepository();
            _engine = new ChatEngine(_tasks, _log);
            _greetingService = new GreetingService();
            _quiz = new QuizService();

            Loaded += MainWindow_Loaded;
        }

        // ─── Startup ────────────────────────────────────────────────────────────
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _greetingService.PlayGreeting();
            _log.Log("Application started.");

            // Show database connection status in the sidebar.
            txtDbStatus.Text = _tasks.IsDatabaseConnected ? "DB: MySQL connected ✔" : "DB: in-memory (MySQL offline)";
            txtDbStatus.Foreground = _tasks.IsDatabaseConnected
                ? new SolidColorBrush(Color.FromRgb(0, 255, 136))
                : new SolidColorBrush(Color.FromRgb(255, 170, 68));
            _log.Log(_tasks.StatusMessage);

            AppendBotMessage("╔══════════════════════════════════════════════╗");
            AppendBotMessage("║  CYBERSECURITY AWARENESS BOT  v3.0  (POE)     ║");
            AppendBotMessage("║  Protecting South African Citizens Online      ║");
            AppendBotMessage("╚══════════════════════════════════════════════╝");
            await Task.Delay(500);
            AppendBotMessage("Hello! 👋 Welcome to the Cybersecurity Awareness Assistant.");
            await Task.Delay(350);
            AppendBotMessage("I can chat about cyber topics, manage your security tasks, run a quiz, and keep an activity log.");
            await Task.Delay(350);
            AppendBotMessage("What is your name?");

            RefreshTasks();
            RefreshLog();
        }

        // ════════════════════════ CHAT TAB ════════════════════════
        private void TxtInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) SendMessage();
        }

        private void BtnSend_Click(object sender, RoutedEventArgs e) => SendMessage();

        private async void SendMessage()
        {
            string input = txtInput.Text.Trim();
            if (string.IsNullOrEmpty(input)) return;

            txtInput.Clear();
            AppendUserMessage(input);

            // First message sets the user's name.
            if (!_userNameSet)
            {
                _engine.SetUserName(input);
                _userNameSet = true;
                txtUserLabel.Text = $"User: {_engine.UserName}";
                _log.Log($"User introduced themselves as '{_engine.UserName}'.");
                ShowTyping();
                await Task.Delay(600);
                HideTyping();
                AppendBotMessage($"Nice to meet you, {_engine.UserName}! 🛡️");
                await Task.Delay(250);
                AppendBotMessage("Try things like: \"add a task to enable 2FA\", \"start the quiz\", or \"show activity log\". Type 'help' any time.");
                UpdateSidePanel();
                RefreshLog();
                return;
            }

            ShowTyping();
            await Task.Delay(500);
            HideTyping();

            BotReply reply = _engine.GetResponse(input);
            AppendBotMessage(reply.Text);
            UpdateSidePanel();
            HandleAction(reply.Action);
        }

        private async void QuickTopic_Click(object sender, RoutedEventArgs e)
        {
            if (!_userNameSet) return;
            string tag = (sender as Button)?.Tag?.ToString() ?? "";
            mainTabs.SelectedItem = tabChat;
            AppendUserMessage($"Tell me about {tag}");
            ShowTyping();
            await Task.Delay(500);
            HideTyping();
            BotReply reply = _engine.GetResponse(tag);
            AppendBotMessage(reply.Text);
            UpdateSidePanel();
            HandleAction(reply.Action);
        }

        private void BtnPlayGreeting_Click(object sender, RoutedEventArgs e) => _greetingService.PlayGreeting();

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            chatPanel.Children.Clear();
            AppendBotMessage("Chat cleared. How can I help you, " + (_userNameSet ? _engine.UserName : "there") + "?");
        }

        /// <summary>Reacts to a GUI action requested by the chat engine.</summary>
        private void HandleAction(ChatAction action)
        {
            switch (action)
            {
                case ChatAction.RefreshTasks:
                    RefreshTasks();
                    RefreshLog();
                    break;
                case ChatAction.StartQuiz:
                    mainTabs.SelectedItem = tabQuiz;
                    StartQuiz();
                    break;
                case ChatAction.ShowActivityLog:
                    mainTabs.SelectedItem = tabActivity;
                    RefreshLog();
                    break;
            }
        }

        // ════════════════════════ TASKS TAB ════════════════════════
        private void BtnAddTask_Click(object sender, RoutedEventArgs e)
        {
            string title = txtTaskTitle.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                MessageBox.Show("Please enter a task title.", "Task Assistant",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string desc = string.IsNullOrWhiteSpace(txtTaskDesc.Text)
                ? "Cybersecurity task to help keep you safe online."
                : txtTaskDesc.Text.Trim();
            DateTime? reminder = dpReminder.SelectedDate;

            var task = _tasks.AddTask(title, desc, reminder);
            _log.Log($"Task added via Tasks tab: '{task.Title}'" +
                     (reminder != null ? $" (reminder {task.ReminderText})." : " (no reminder)."));

            txtTaskTitle.Clear();
            txtTaskDesc.Clear();
            dpReminder.SelectedDate = null;
            RefreshTasks();
            RefreshLog();
        }

        private void BtnComplete_Click(object sender, RoutedEventArgs e)
        {
            if (dgTasks.SelectedItem is CyberTask t)
            {
                _tasks.MarkComplete(t.Id);
                _log.Log($"Task #{t.Id} ('{t.Title}') marked as completed.");
                RefreshTasks();
                RefreshLog();
            }
            else MessageBox.Show("Select a task first.", "Task Assistant",
                                 MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgTasks.SelectedItem is CyberTask t)
            {
                _tasks.DeleteTask(t.Id);
                _log.Log($"Task #{t.Id} ('{t.Title}') deleted.");
                RefreshTasks();
                RefreshLog();
            }
            else MessageBox.Show("Select a task first.", "Task Assistant",
                                 MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnRefreshTasks_Click(object sender, RoutedEventArgs e) => RefreshTasks();

        private void RefreshTasks()
        {
            dgTasks.ItemsSource = null;
            dgTasks.ItemsSource = _tasks.GetAllTasks();
        }

        // ════════════════════════ QUIZ TAB ════════════════════════
        private void BtnStartQuiz_Click(object sender, RoutedEventArgs e) => StartQuiz();

        private void StartQuiz()
        {
            _quiz.Start();
            _log.Log("Quiz started.");
            RefreshLog();
            btnStartQuiz.Content = "↻ Restart Quiz";
            quizFeedbackBorder.Visibility = Visibility.Collapsed;
            txtQuizScore.Text = "Score: 0";
            LoadNextQuestion();
        }

        private void LoadNextQuestion()
        {
            var q = _quiz.NextQuestion();
            if (q == null) { FinishQuiz(); return; }

            txtQuizProgress.Text = $"Question {_quiz.CurrentNumber} of {_quiz.TotalQuestions}";
            txtQuestion.Text = $"{q.Question}" + (q.IsTrueFalse ? "  (True / False)" : "");

            quizOptionsPanel.Children.Clear();
            for (int i = 0; i < q.Options.Count; i++)
            {
                var rb = new RadioButton
                {
                    Content = $"{(char)('A' + i)})  {q.Options[i]}",
                    Tag = i,
                    GroupName = "quizOptions",
                    Foreground = new SolidColorBrush(Color.FromRgb(204, 230, 255)),
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 14,
                    Margin = new Thickness(4, 6, 4, 6)
                };
                quizOptionsPanel.Children.Add(rb);
            }

            quizFeedbackBorder.Visibility = Visibility.Collapsed;
            btnSubmitAnswer.IsEnabled = true;
            btnNextQuestion.IsEnabled = false;
        }

        private void BtnSubmitAnswer_Click(object sender, RoutedEventArgs e)
        {
            int? selected = null;
            foreach (var child in quizOptionsPanel.Children)
                if (child is RadioButton rb && rb.IsChecked == true)
                    selected = (int)rb.Tag;

            if (selected == null)
            {
                MessageBox.Show("Please choose an answer first.", "Quiz",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string feedback = _quiz.SubmitAnswer(selected.Value);
            txtQuizFeedback.Text = feedback;
            quizFeedbackBorder.Visibility = Visibility.Visible;
            txtQuizScore.Text = $"Score: {_quiz.Score}";

            btnSubmitAnswer.IsEnabled = false;
            btnNextQuestion.IsEnabled = true;
            btnNextQuestion.Content = _quiz.HasMore ? "Next ➤" : "See Results ➤";

            // disable options so the answer can't be changed after submitting
            foreach (var child in quizOptionsPanel.Children)
                if (child is RadioButton rb) rb.IsEnabled = false;
        }

        private void BtnNextQuestion_Click(object sender, RoutedEventArgs e) => LoadNextQuestion();

        private void FinishQuiz()
        {
            txtQuizProgress.Text = "Finished";
            txtQuestion.Text = _quiz.FinalFeedback();
            quizOptionsPanel.Children.Clear();
            quizFeedbackBorder.Visibility = Visibility.Collapsed;
            btnSubmitAnswer.IsEnabled = false;
            btnNextQuestion.IsEnabled = false;
            btnStartQuiz.Content = "▶ Play Again";
            _log.Log($"Quiz completed — scored {_quiz.Score}/{_quiz.TotalQuestions}.");
            RefreshLog();
        }

        // ════════════════════════ ACTIVITY LOG TAB ════════════════════════
        private void BtnShowMore_Click(object sender, RoutedEventArgs e)
        {
            _logShowAll = !_logShowAll;
            btnShowMore.Content = _logShowAll ? "⬆ Show less (last 10)" : "⬇ Show more (full history)";
            RefreshLog();
        }

        private void BtnRefreshLog_Click(object sender, RoutedEventArgs e) => RefreshLog();

        private void RefreshLog()
        {
            lstActivity.Items.Clear();
            var entries = _logShowAll ? _log.GetAll() : _log.GetRecent(10);
            foreach (var entry in entries)
                lstActivity.Items.Add(entry.ToString());
            txtLogCount.Text = $"Showing {entries.Count} of {_log.Count} total action(s).";
        }

        // ════════════════════════ Shared UI helpers ════════════════════════
        private void AppendBotMessage(string text)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(13, 18, 33)),
                CornerRadius = new CornerRadius(8, 8, 8, 2),
                Margin = new Thickness(0, 4, 60, 4),
                Padding = new Thickness(12, 8, 12, 8)
            };
            border.Child = new TextBlock
            {
                Text = $"🤖  {text}",
                Foreground = new SolidColorBrush(Color.FromRgb(0, 212, 255)),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            };
            chatPanel.Children.Add(border);
            chatScroll.ScrollToBottom();
        }

        private void AppendUserMessage(string text)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0, 60, 90)),
                CornerRadius = new CornerRadius(8, 8, 2, 8),
                Margin = new Thickness(60, 4, 0, 4),
                Padding = new Thickness(12, 8, 12, 8),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            border.Child = new TextBlock
            {
                Text = $"👤  {text}",
                Foreground = Brushes.White,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            };
            chatPanel.Children.Add(border);
            chatScroll.ScrollToBottom();
        }

        private void ShowTyping() => txtTyping.Text = "● typing...";
        private void HideTyping() => txtTyping.Text = "";

        private void UpdateSidePanel()
        {
            txtMood.Text = _engine.CurrentMoodEmoji;
            string mem = _engine.GetMemorySummary();
            txtMemory.Text = string.IsNullOrEmpty(mem) ? "No info stored yet." : mem;
        }
    }
}
