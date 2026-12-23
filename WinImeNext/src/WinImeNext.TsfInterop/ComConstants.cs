using System;

namespace WinImeNext.TsfInterop;

/// <summary>
/// Values checked against Microsoft.Windows.SDK.Win32Metadata 71.0.52-preview.
/// See docs/test-plans/tsf-api-verification.md for extraction commands.
/// </summary>
public static class ComConstants
{
    public const int S_OK = 0;
    public const int S_FALSE = 1;
    public const int E_NOINTERFACE = unchecked((int)0x80004002);
    public const int E_FAIL = unchecked((int)0x80004005);
    public const int E_INVALIDARG = unchecked((int)0x80070057);
    public const int E_OUTOFMEMORY = unchecked((int)0x8007000E);
    public const int E_UNEXPECTED = unchecked((int)0x8000FFFF);
    public const int CLASS_E_NOAGGREGATION = unchecked((int)0x80040110);
    public const uint CLSCTX_INPROC_SERVER = 1;
    public const uint CLSCTX_LOCAL_SERVER = 4;
    public const uint TF_ES_SYNC = 1;
    public const uint TF_ES_READ = 2;
    public const uint TF_ES_READWRITE = 6;
    public const uint TF_TMF_NOACTIVATETIP = 1;
    public const uint TF_TMF_UIELEMENTENABLEDONLY = 4;
    public const uint TF_TMF_COMLESS = 8;
    public const uint TF_PROFILETYPE_INPUTPROCESSOR = 1;
    public const uint TF_IPP_FLAG_ACTIVE = 1;
    public const uint TF_IPP_FLAG_ENABLED = 2;
    public const uint TF_IPP_CAPS_UIELEMENTENABLED = 4;
    public const uint TF_IPPMF_FORPROCESS = 0x10000000;
    public const uint TF_IPPMF_FORSESSION = 0x20000000;
    public const uint TF_IPPMF_FORSYSTEMALL = 0x40000000;
    public const uint TF_IPPMF_ENABLEPROFILE = 1;
    public const uint TF_IPPMF_DISABLEPROFILE = 2;
    public const uint TF_IPPMF_DONTCARECURRENTINPUTLANGUAGE = 4;
}

public static class TfGuids
{
    public static readonly Guid ThreadManagerClsid =
        new Guid("529A9E6B-6587-4F23-AB9E-9C7D683E3C50");
    public static readonly Guid InputProcessorProfilesClsid =
        new Guid("33C53A50-F456-4884-B049-85FD643ECFED");
    public static readonly Guid ThreadManager =
        new Guid("AA80E801-2021-11D2-93E0-0060B067B86E");
    public static readonly Guid TextInputProcessor =
        new Guid("AA80E7F7-2021-11D2-93E0-0060B067B86E");
    public static readonly Guid KeyEventSink =
        new Guid("AA80E7F5-2021-11D2-93E0-0060B067B86E");
    public static readonly Guid KeystrokeManager =
        new Guid("AA80E7F0-2021-11D2-93E0-0060B067B86E");
    public static readonly Guid ThreadManagerEventSink =
        new Guid("AA80E80E-2021-11D2-93E0-0060B067B86E");
    public static readonly Guid Source =
        new Guid("4EA48A35-60AE-446F-8FD6-E6A8D82459F7");
    public static readonly Guid InputProcessorProfileManager =
        new Guid("71C6E74C-0F28-11D8-A82A-00065B84435C");
    public static readonly Guid CategoryManager =
        new Guid("c3acefb5-f69d-4905-938f-fcadcf4be830");
    public static readonly Guid InputProcessorProfiles =
        new Guid("1F02B6C5-7842-4EE6-8A0B-9A24183A95CA");
    public static readonly Guid CategoryOfTip =
        new Guid("534C48C1-0607-4098-A521-4FC899C73E90");
    public static readonly Guid TipKeyboard =
        new Guid("34745C63-B2F0-4784-8B67-5E12C8701A31");
    public static readonly Guid TipCapTsf3 =
        new Guid("07DCB4AF-98DE-4548-BEF7-25BD45979A1F");
    public static readonly Guid TipCapUiElementEnabled =
        new Guid("49D2F9CF-1F5E-11D7-A6D3-00065B84435C");
    public static readonly Guid TipCapInputModeCompartment =
        new Guid("CCF05DD7-4A87-11D7-A6E2-00065B84435C");
    public static readonly Guid TipCapComLess =
        new Guid("364215D9-75BC-11D7-A6EF-00065B84435C");
}
