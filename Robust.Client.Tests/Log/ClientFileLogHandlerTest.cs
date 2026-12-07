using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Robust.Client.Log;
using Serilog.Events;
using Serilog.Parsing;

namespace Robust.Client.Tests.Log;

[TestFixture]
public sealed class ClientFileLogHandlerTest
{
    private string _dir = default!;

    [SetUp]
    public void SetUp()
    {
        _dir = Path.Combine(Path.GetTempPath(), "rt_clientlog_" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, true);
    }

    private static LogEvent Event(string text, LogEventLevel level = LogEventLevel.Information)
    {
        return new LogEvent(DateTimeOffset.Now, level, null, new MessageTemplateParser().Parse(text),
            Array.Empty<LogEventProperty>());
    }

    private static string Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [Test]
    public void KeepsTheLogBefore()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "client.log"), "old run\n");

        using (var handler = new ClientFileLogHandler(_dir))
        {
            Assert.That(handler.Path, Is.EqualTo(Path.Combine(_dir, "client.log")));
            handler.Log("test", Event("new run"));
        }

        Assert.Multiple(() =>
        {
            Assert.That(Read(Path.Combine(_dir, "client.prev.log")), Is.EqualTo("old run\n"));
            Assert.That(Read(Path.Combine(_dir, "client.log")), Does.EndWith("[INFO] test: new run" + Environment.NewLine));
        });
    }

    [Test]
    public void ClientsAtTheSameTimeGetTheirOwnFile()
    {
        using var a = new ClientFileLogHandler(_dir);
        using var b = new ClientFileLogHandler(_dir);
        using var c = new ClientFileLogHandler(_dir);
        using var d = new ClientFileLogHandler(_dir);
        Assert.Multiple(() =>
        {
            Assert.That(Path.GetFileName(a.Path), Is.EqualTo("client.log"));
            Assert.That(Path.GetFileName(b.Path), Is.EqualTo("client2.log"));
            Assert.That(Path.GetFileName(c.Path), Is.EqualTo("client3.log"));
            Assert.That(d.Path, Is.Null);
        });
        d.Log("test", Event("nowhere")); // No file: nothing happens
    }

    [Test]
    public void StartsAgainWhenFull()
    {
        using (var handler = new ClientFileLogHandler(_dir, 1000))
        {
            for (var i = 0; i < 100; i++)
                handler.Log("test", Event($"line {i:D3} of the test log"));
        }

        var files = Directory.GetFiles(_dir).Select(Path.GetFileName).OrderBy(n => n).ToArray();
        var current = Read(Path.Combine(_dir, "client.log"));
        Assert.Multiple(() =>
        {
            Assert.That(files, Is.EqualTo(new[] { "client.log", "client.prev.log" }));
            Assert.That(new FileInfo(Path.Combine(_dir, "client.prev.log")).Length, Is.LessThan(1200));
            Assert.That(current.Length, Is.LessThan(1200));
            Assert.That(current, Does.Contain("line 099"));
        });
    }
}
