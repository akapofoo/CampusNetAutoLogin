using System;
using System.IO;
using System.Text;

namespace CampusNet
{
    internal static class Logger
    {
        private static readonly object Sync = new object();
        private static string _path;

        public static event Action<string> LineWritten;

        public static void Init(string path)
        {
            _path = path;
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        public static void FileError(string message)
        {
            AppendToFile(FormatLine(message));
        }

        private static void Write(string level, string message)
        {
            string line = FormatLine(message);
            AppendToFile(line);

            Action<string> handler = LineWritten;
            if (handler != null)
            {
                try
                {
                    handler(line);
                }
                catch
                {
                }
            }
        }

        private static string FormatLine(string message)
        {
            return string.Format("{0:MM-dd HH:mm:ss}  {1}", DateTime.Now, message);
        }

        private static void AppendToFile(string line)
        {
            lock (Sync)
            {
                try
                {
                    if (!string.IsNullOrEmpty(_path))
                    {
                        FileInfo fi = new FileInfo(_path);
                        if (fi.Exists && fi.Length > 1024 * 1024)
                        {
                            string old = _path + ".old";
                            if (File.Exists(old))
                            {
                                File.Delete(old);
                            }
                            File.Move(_path, old);
                        }
                        File.AppendAllText(_path, line + Environment.NewLine, new UTF8Encoding(false));
                    }
                }
                catch
                {
                    // Logging must never take the application down.
                }
            }
        }
    }
}
