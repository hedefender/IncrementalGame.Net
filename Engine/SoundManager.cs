using System;
using System.IO;
using System.Windows.Media;

namespace IncrementalGame.Net.Engine
{
    public static class SoundManager
    {
        public static bool IsMuted { get; set; } = false;
        public static double Volume { get; set; } = 1.0;

        private static string _soundsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resources", "sounds");

        public static void PlaySound(string fileName)
        {
            if (IsMuted || Volume <= 0) return;

            try
            {
                string fullPath = Path.Combine(_soundsPath, fileName);
                if (!File.Exists(fullPath)) return;

                // For simple WAV sounds in WPF, MediaPlayer is versatile
                var player = new MediaPlayer();
                player.Open(new Uri(fullPath));
                player.Volume = Volume;
                player.Play();

                // Cleanup: MediaPlayer doesn't have a simple "on finished" for fires-and-forget 
                // but for small sounds we just let GC handle it or use a pool if it becomes high-freq.
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error playing sound {fileName}: {ex.Message}");
            }
        }
    }
}
