using System;
using System.IO;
using System.Media;

namespace CyberBot
{
    /// <summary>
    /// Handles voice greeting playback (carried over from Parts 1 and 2).
    /// Looks for greeting.wav in the application's Resources folder and
    /// falls back gracefully if the file is not found.
    /// </summary>
    public class GreetingService
    {
        private readonly string _wavPath;

        public GreetingService()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            _wavPath = Path.Combine(appDir, "Resources", "greeting.wav");
        }

        /// <summary>Plays greeting.wav. Never crashes if the file is missing.</summary>
        public void PlayGreeting()
        {
            if (!File.Exists(_wavPath))
            {
                Console.WriteLine("[GreetingService] greeting.wav not found at: " + _wavPath);
                return;
            }

            try
            {
                using var player = new SoundPlayer(_wavPath);
                player.Play();   // non-blocking
            }
            catch (Exception ex)
            {
                Console.WriteLine("[GreetingService] Playback error: " + ex.Message);
            }
        }
    }
}
