using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinImeNext.Core;

namespace WinImeNext.Core.Tests;

[TestClass]
public sealed class InputSessionTests
{
    [TestMethod]
    public void ActivationIncrementsGenerationAndRejectsNestedActivation()
    {
        var session = new InputSession();
        Assert.AreEqual(InputState.Inactive, session.State);
        Assert.IsTrue(session.Activate());
        Assert.AreEqual(1, session.Generation);
        Assert.IsFalse(session.Activate());
    }

    [TestMethod]
    public void InactiveSessionDoesNotCountOrAcceptKeys()
    {
        var session = new InputSession();
        Assert.IsFalse(session.RecordKeyDown());
        Assert.AreEqual(0, session.KeyDownCount);
    }

    [TestMethod]
    public void KeyCountIsBoundedAndResetOnDeactivate()
    {
        var session = new InputSession();
        session.Activate();
        Assert.IsTrue(session.RecordKeyDown());
        Assert.IsTrue(session.Deactivate());
        Assert.AreEqual(InputState.Inactive, session.State);
        Assert.AreEqual(0, session.KeyDownCount);
        Assert.AreEqual(2, session.Generation);
        Assert.IsFalse(session.IsCurrent(1));
        Assert.IsFalse(session.Deactivate());
    }
}

