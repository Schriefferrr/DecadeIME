using System;

namespace WinImeNext.TsfInterop;

/// <summary>Stage-1 placeholders; not yet reserved or registered on the host.</summary>
public static class ProductIdentity
{
    public const string DisplayName = "WinImeNext Prototype";
    public const ushort LanguageId = 0x0804; // zh-CN
    public const uint TextServiceCapabilities = 0;

    public static readonly Guid TextServiceClsid =
        new Guid("D8874B2E-5B13-49B1-982F-42D8C69D73A4");
    public static readonly Guid ProfileGuid =
        new Guid("7A11C7E2-0B6D-4B5F-9E2E-54B1F0C4D202");
}

public static class RiskGates
{
    public static void RequireIsolatedOptIn(string action)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("WINIMENEXT_ISOLATED_TEST"), "1", StringComparison.Ordinal))
            throw new InvalidOperationException(action + " disabled: set WINIMENEXT_ISOLATED_TEST=1 only in a disposable Windows test environment.");
    }

    public static bool IsIsolatedTest =>
        string.Equals(Environment.GetEnvironmentVariable("WINIMENEXT_ISOLATED_TEST"), "1", StringComparison.Ordinal);
}
