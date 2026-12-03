using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace SupremeVBE.Diagnostics
{
    internal static class AddInLog
    {
        private static readonly object Gate = new object();

        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SupremeVBE",
            "logs",
            "supremevbe.log");

        public static string FilePath
        {
            get { return LogPath; }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Error(string message, Exception exception)
        {
            Write("ERROR", message, exception);
        }

        private static void Write(string level, string message, Exception exception)
        {
            try
            {
                string line = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)
                    + " " + level + " " + message;
                if (exception != null)
                {
                    line = line + Environment.NewLine + exception;
                }

                lock (Gate)
                {
                    string directory = Path.GetDirectoryName(FilePath);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    File.AppendAllText(FilePath, line + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                }
            }
            catch (Exception)
            {
                // Logging must not take down the VBE.
            }
        }
    }
}
