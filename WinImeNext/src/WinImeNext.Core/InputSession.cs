using System;

namespace WinImeNext.Core;

public enum InputState
{
    Inactive,
    Active,
    Composing
}

public sealed class InputSession
{
    public InputState State { get; private set; }
    public long Generation { get; private set; }
    public int KeyDownCount { get; private set; }

    public bool Activate()
    {
        if (State != InputState.Inactive) return false;
        Generation++;
        State = InputState.Active;
        return true;
    }

    public bool RecordKeyDown()
    {
        if (State != InputState.Active) return false;
        if (KeyDownCount < int.MaxValue) KeyDownCount++;
        return true;
    }

    public bool Deactivate()
    {
        if (State == InputState.Inactive) return false;
        Generation++;
        State = InputState.Inactive;
        KeyDownCount = 0;
        return true;
    }

    public bool IsCurrent(long generation)
    {
        return State != InputState.Inactive && generation == Generation;
    }
}
