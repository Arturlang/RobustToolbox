using System;
using System.Diagnostics;
using System.IO;
using Robust.Shared.Log;
using Robust.Shared.Utility;
using Serilog.Events;

namespace Robust.Client.Log
{
    /// <summary>
    /// The client log on disk, so a player can send it: the same lines as the console, in
    /// [user data]/logs/client.log. The log before is kept as client.prev.log. A file of more than
    /// <see cref="DefaultMaxBytes"/> (10 MB) starts again (the full one becomes client.prev.log). A second client that runs at
    /// the same time writes client2.log, a third client3.log; more get no file.
    /// </summary>
    internal sealed class ClientFileLogHandler : ILogHandler, IDisposable
    {
        public const long DefaultMaxBytes = 10 * 1024 * 1024;
        private const int MaxClients = 3;
        private const long FlushMs = 1000;

        private readonly object _lock = new();
        private readonly Stopwatch _sinceFlush = Stopwatch.StartNew();
        private readonly string? _path;
        private readonly string? _prevPath;
        private readonly long _maxBytes;
        private StreamWriter? _writer;
        private long _bytes;

        /// <summary>The file written, or null if none could be opened</summary>
        public string? Path => _writer != null ? _path : null;

        public ClientFileLogHandler(string directory, long maxBytes = DefaultMaxBytes)
        {
            _maxBytes = maxBytes;
            Directory.CreateDirectory(directory);
            for (var i = 1; i <= MaxClients; i++)
            {
                var name = i == 1 ? "client" : $"client{i}";
                var path = System.IO.Path.Combine(directory, name + ".log");
                var prevPath = System.IO.Path.Combine(directory, name + ".prev.log");
                if (TryOpen(path, prevPath))
                {
                    _path = path;
                    _prevPath = prevPath;
                    return;
                }
            }
        }

        /// <summary>Keeps the last log as the previous one and starts a new file. False if another client has it.</summary>
        private bool TryOpen(string path, string prevPath)
        {
            try
            {
                if (File.Exists(path))
                    File.Move(path, prevPath, true); // Fails while another client writes it (no FileShare.Delete)

                // Read: a player can open the file while the client runs
                var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
                _writer = new StreamWriter(stream, EncodingHelpers.UTF8);
                _bytes = 0;
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public void Log(string sawmillName, LogEvent message)
        {
            lock (_lock)
            {
                if (_writer == null)
                    return;

                var name = LogMessage.LogLevelToName(message.Level.ToRobust());
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{name}] {sawmillName}: {message.RenderMessage()}";
                _writer.WriteLine(line);
                _bytes += line.Length + 1;
                if (message.Exception != null)
                {
                    var text = message.Exception.ToString();
                    _writer.WriteLine(text);
                    _bytes += text.Length + 1;
                }

                // Warnings and errors at once (the client may stop next); the rest once a second
                if (message.Level >= LogEventLevel.Warning || _sinceFlush.ElapsedMilliseconds >= FlushMs)
                {
                    _writer.Flush();
                    _sinceFlush.Restart();
                }

                if (_bytes >= _maxBytes)
                    Restart();
            }
        }

        private void Restart()
        {
            _writer!.Dispose();
            _writer = null;
            if (!TryOpen(_path!, _prevPath!))
                _writer = null;
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
    }
}
