# Cybersecurity Awareness Chatbot — Part 3 / POE (PROG6221)

**Student number:** ST10345300
**Module:** PROG6221 — Programming 2A
**Platform:** C# / WPF (.NET 6, Windows)

A Windows desktop chatbot that educates South African citizens about cybersecurity.
This final POE build extends the Part 1 (console) and Part 2 (GUI) chatbot with four
advanced features, all integrated into one tabbed WPF application.

---

## ✨ Features

### Carried over from Parts 1 & 2
- 🔊 **Voice greeting** (`greeting.wav`) played on launch
- 🎨 **ASCII art logo** rendered in the GUI sidebar
- 💬 **Keyword recognition** — password, phishing, privacy, browsing, malware, VPN, scam, 2FA
- 🎲 **Random responses** so tips stay varied
- 🔁 **Conversation flow** — "tell me more", "give me another tip", "explain more"
- 🧠 **Memory & recall** — remembers your name, interests and job
- 😊 **Sentiment detection** — adapts tone for worried / frustrated / curious / positive users
- 🛟 **Graceful error handling** — never crashes on unexpected input

### New in Part 3 / POE
1. **✅ Task Assistant with Reminders + MySQL database**
   - Add cybersecurity tasks (title, description, optional reminder date)
   - View all tasks, mark them complete, or delete them
   - Full **CRUD** persisted to a **MySQL** `cyberbot` database
   - Add tasks from the GUI form *or* by chatting ("add a task to enable 2FA")
2. **🎮 Cybersecurity Mini-Game (Quiz)**
   - 12 questions (multiple-choice **and** true/false), shown one at a time
   - Immediate feedback with an explanation after each answer
   - Tracks score and gives a final verdict ("Great job! You're a cybersecurity pro!")
3. **🧩 NLP Simulation**
   - Recognises intent even when worded differently, using `string.Contains()` and regex
   - e.g. *"Remind me to update my password tomorrow"* → adds a task with a reminder
   - Keeps "I didn't quite understand that" responses to a minimum
4. **📜 Activity Log**
   - Timestamped record of every key action (tasks, reminders, quiz, NLP commands)
   - Shows the last 5–10 actions, with a **Show more** button for the full history
   - Viewable from the tab *or* by typing "show activity log" / "what have you done for me?"

---

## 🖥️ How to Run

### Prerequisites
- Windows 10/11
- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) (or newer SDK that can target `net6.0-windows`)
- **MySQL Server** (e.g. MySQL Community Server or XAMPP) for the Task Assistant database

### 1. Set up MySQL (for the Task Assistant)
1. Install and start a local MySQL server.
2. Open `CyberBot_Part3/Data/TaskRepository.cs` and set the connection constants to match your server:
   ```csharp
   private const string Host = "localhost";
   private const string Port = "3306";
   private const string User = "root";
   private const string Password = "";          // ← your MySQL root password
   private const string DatabaseName = "cyberbot";
   ```
3. That's it — the app **automatically creates** the `cyberbot` database and the `tasks`
   table on first run. You do **not** need to create them manually.

> 💡 If MySQL is not running, the app still works: it falls back to in-memory task
> storage for the session and shows `DB: in-memory (MySQL offline)` in the sidebar.
> For full marks (and to demonstrate persistence between runs), use MySQL.

### 2. Build and run
```bash
cd CyberBot_Part3
dotnet build --configuration Release
dotnet run --configuration Release
```
Or open the project in Visual Studio 2022 and press **F5**.

---

## 💬 Things to try
| Type this in the chat… | What happens |
|---|---|
| `add a task to enable two-factor authentication` | Adds a task, offers a reminder |
| `remind me to update my password tomorrow` | Adds a task with a reminder for tomorrow |
| `show my tasks` | Lists your tasks |
| `start the quiz` / `test my knowledge` | Opens the quiz mini-game |
| `show activity log` / `what have you done for me?` | Shows recent actions |
| `I'm worried about phishing` | Empathetic reply + a phishing tip |
| `tell me about passwords` then `tell me more` | Topic tip, then a follow-up tip |

---

## 🗂️ Project Structure
```
CyberBot_Part3/
├── App.xaml / App.xaml.cs          # WPF application entry point
├── MainWindow.xaml / .xaml.cs      # Tabbed GUI: Chat | Tasks | Quiz | Activity Log
├── ChatEngine.cs                   # Core logic: NLP routing + all Part 1/2 behaviour
├── GreetingService.cs              # Voice greeting playback
├── Models/
│   ├── CyberTask.cs                # Task model (maps to the MySQL row)
│   ├── QuizQuestion.cs             # Quiz question model
│   └── ActivityEntry.cs            # Activity log entry
├── Data/
│   └── TaskRepository.cs           # MySQL CRUD + in-memory fallback
├── Services/
│   ├── QuizService.cs              # 12-question quiz engine
│   ├── ActivityLogger.cs           # Activity log
│   └── NlpProcessor.cs             # Intent detection (Contains + regex)
└── Resources/
    └── greeting.wav                # Voice greeting
```

---

## ⚙️ Continuous Integration
GitHub Actions builds the project on every push/PR (`.github/workflows/dotnet.yml`)
on `windows-latest` with .NET 6.

<!-- After your first successful CI run, add a screenshot of the green check mark here: -->
<!-- ![CI passing](docs/ci-green.png) -->

---

## 🎥 Video Presentation
Unlisted YouTube link: **[ADD YOUR LINK HERE]**

---

## 🔖 Releases
This repository is tagged with at least three releases (v1.0.0, v2.0.0, v3.0.0) marking
the project's progression. See the **Releases** tab on GitHub.
