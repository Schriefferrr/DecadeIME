using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Core;

namespace WinImeNext.Core.Tests;

[TestClass]
public sealed class JsonLineLogTests
{
    private string _directory = null!;

    [TestInitialize]
    public void Initialize()
    {
        _directory = Path.Combine(Path.GetTempPath(), "WinImeNext-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [TestMethod]
    public void HresultUsesEightHexDigitsForNegativeAndPositiveCodes()
    {
        Assert.AreEqual("0x80070005", DiagnosticEvent.FormatHresult(unchecked((int)0x80070005)));
        Assert.AreEqual("0x00000000", DiagnosticEvent.FormatHresult(0));
    }

    [TestMethod]
    public void WriteProducesStructuredJsonlWithoutLeakingAnException()
    {
        using var log = new JsonLineLog(_directory, maxFileBytes: 4096, maxFiles: 2);
        log.Write(new DiagnosticEvent
        {
            ProcessId = 12,
            ThreadId = 13,
            ServiceInstanceId = "sanitized-id",
            Event = "Deactivate",
            Result = "success",
            Details = new Dictionary<string, object?> { ["reason"] = "test", ["eaten"] = false, ["count"] = 2 }
        });
        using var stream = new FileStream(log.CurrentPath, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        var content = reader.ReadToEnd();
        StringAssert.Contains(content, "\"event\":\"Deactivate\"");
        StringAssert.Contains(content, "\"hresult\":\"0x00000000\"");
        StringAssert.Contains(content, "\"reason\":\"test\"");
        StringAssert.Contains(content, "\"eaten\":false");
        StringAssert.Contains(content, "\"count\":2");
        Assert.AreEqual(1, Regex.Matches(content, Environment.NewLine).Count);
    }

    [TestMethod]
    public void ConcurrentLogInstancesKeepEveryJsonLineIntact()
    {
        const int instances = 4;
        const int writesPerInstance = 100;
        var logs = Enumerable.Range(0, instances)
            .Select(_ => new JsonLineLog(_directory, prefix: "shared", maxFileBytes: 1024 * 1024, maxFiles: 2))
            .ToArray();

        Task.WaitAll(logs.Select((log, index) => Task.Run(() =>
        {
            for (var i = 0; i < writesPerInstance; i++)
            {
                log.Write(new DiagnosticEvent
                {
                    ProcessId = 42,
                    ThreadId = index,
                    ServiceInstanceId = "instance-" + index,
                    Event = "ConcurrentWrite",
                    Result = "success",
                    Details = new Dictionary<string, object?> { ["index"] = i }
                });
            }
        })).ToArray());

        foreach (var log in logs) log.Dispose();
        var lines = File.ReadAllLines(logs[0].CurrentPath);
        Assert.AreEqual(instances * writesPerInstance, lines.Length);
        foreach (var line in lines)
        {
            StringAssert.StartsWith(line, "{");
            StringAssert.EndsWith(line, "}");
            Assert.IsNotNull(line);
        }
    }
}

