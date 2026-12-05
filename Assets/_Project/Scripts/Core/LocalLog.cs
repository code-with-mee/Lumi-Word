using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Lumi.Core
{
    /// <summary>
    /// Local debug log for testers (F-K4): warnings, errors and exceptions are appended to
    /// persistentDataPath/lumi_log.txt (rotated at 256 KB to lumi_log.old.txt). Fully offline: nothing is sent anywhere.
    /// </summary>
    public static class LocalLog
    {
        const long MaxBytes = 256 * 1024;
        static string _path;
        static bool _started;

        public static string FilePath => _path;

        public static void Start(string directory = null)
        {
            if (_started) return;
            _started = true;
            var dir = directory ?? Application.persistentDataPath;
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "lumi_log.txt");
            Application.logMessageReceivedThreaded += OnLog;
            Write("INFO", $"Session start · {Application.productName} {Application.version} · {SystemInfo.deviceModel} · {SystemInfo.operatingSystem}", null);
        }

        public static void Stop()
        {
            if (!_started) return;
            Application.logMessageReceivedThreaded -= OnLog;
            _started = false;
        }

        static void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Log) return;
            Write(type.ToString().ToUpperInvariant(), message, type == LogType.Exception || type == LogType.Error ? stackTrace : null);
        }

        static readonly object Gate = new();

        public static void Write(string level, string message, string stack)
        {
            if (_path == null) return;
            try
            {
                lock (Gate)
                {
                    var fi = new FileInfo(_path);
                    if (fi.Exists && fi.Length > MaxBytes)
                    {
                        var old = Path.Combine(fi.DirectoryName ?? "", "lumi_log.old.txt");
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(_path, old);
                    }
                    var sb = new StringBuilder();
                    sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(" [").Append(level).Append("] ").AppendLine(message);
                    if (!string.IsNullOrEmpty(stack)) sb.AppendLine(stack.TrimEnd());
                    File.AppendAllText(_path, sb.ToString());
                }
            }
            catch (Exception) { /* never let logging break the game */ }
        }
    }
}
