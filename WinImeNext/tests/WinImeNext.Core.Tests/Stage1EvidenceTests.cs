using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Core;

namespace WinImeNext.Core.Tests;

[TestClass]
public sealed class Stage1EvidenceTests
{
    [TestMethod]
    public void CompleteSingleInstanceSequencePasses()
    {
        var report = Stage1Evidence.Evaluate(string.Join("\n",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"AdviseKeyEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"AdviseThreadMgrEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"Activate\",\"result\":\"success\",\"details\":{\"clientId\":32}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnSetFocus\",\"result\":\"success\",\"details\":{\"focus\":true}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnKeyDown\",\"result\":\"success\",\"details\":{\"active\":true,\"eaten\":false}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnSetFocus\",\"result\":\"success\",\"details\":{\"focus\":false}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"UnadviseThreadMgrEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"UnadviseKeyEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"Deactivate\",\"result\":\"success\"}"));

        Assert.IsTrue(report.Passed);
        Assert.AreEqual("one", report.ServiceInstanceId);
        Assert.AreEqual(0, report.Missing.Length);
    }

    [TestMethod]
    public void ActivationAndRegistrationAloneDoNotPass()
    {
        var report = Stage1Evidence.Evaluate(
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"Activate\",\"result\":\"success\",\"details\":{\"clientId\":32}}");

        Assert.IsFalse(report.Passed);
        CollectionAssert.Contains(report.Missing, "AdviseKeyEventSink success");
        CollectionAssert.Contains(report.Missing, "focus-in callback");
        CollectionAssert.Contains(report.Missing, "unhandled active key callback");
        CollectionAssert.Contains(report.Missing, "Deactivate success");
    }

    [TestMethod]
    public void EatenKeyAndFailedCleanupDoNotPass()
    {
        var report = Stage1Evidence.Evaluate(string.Join("\n",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"AdviseKeyEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"AdviseThreadMgrEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"Activate\",\"result\":\"success\",\"details\":{\"clientId\":32}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnSetFocus\",\"result\":\"success\",\"details\":{\"focus\":true}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnKeyDown\",\"result\":\"success\",\"details\":{\"active\":true,\"eaten\":true}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"OnSetFocus\",\"result\":\"success\",\"details\":{\"focus\":false}}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"UnadviseThreadMgrEventSink\",\"result\":\"failure\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"UnadviseKeyEventSink\",\"result\":\"success\"}",
            "{\"processId\":12,\"serviceInstanceId\":\"one\",\"event\":\"Deactivate\",\"result\":\"success\"}"));

        Assert.IsFalse(report.Passed);
        CollectionAssert.Contains(report.Missing, "unhandled active key callback");
        CollectionAssert.Contains(report.Missing, "UnadviseThreadMgrEventSink success");
    }
}
