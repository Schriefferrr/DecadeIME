using System;
using System.Runtime.InteropServices;

namespace WinImeNext.TsfInterop;

// Callback contracts implemented by the managed COM class. They deliberately
// omit [ComImport]: that attribute describes an RCW created from native COM,
// not an interface exposed by a managed COM callable wrapper.
[ComVisible(true)]
[Guid("AA80E7F7-2021-11D2-93E0-0060B067B86E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfTextInputProcessor
{
    [PreserveSig] int Activate(ITfThreadMgr manager, uint clientId);
    [PreserveSig] int Deactivate();
}

[ComVisible(true)]
[Guid("AA80E7F5-2021-11D2-93E0-0060B067B86E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfKeyEventSink
{
    [PreserveSig] int OnSetFocus([MarshalAs(UnmanagedType.Bool)] bool focus);
    [PreserveSig] int OnTestKeyDown([MarshalAs(UnmanagedType.Interface)] ITfContext context, UIntPtr virtualKey, IntPtr keyData, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int OnTestKeyUp([MarshalAs(UnmanagedType.Interface)] ITfContext context, UIntPtr virtualKey, IntPtr keyData, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int OnKeyDown([MarshalAs(UnmanagedType.Interface)] ITfContext context, UIntPtr virtualKey, IntPtr keyData, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int OnKeyUp([MarshalAs(UnmanagedType.Interface)] ITfContext context, UIntPtr virtualKey, IntPtr keyData, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int OnPreservedKey([MarshalAs(UnmanagedType.Interface)] ITfContext context, in Guid guid, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
}

[ComVisible(true)]
[Guid("AA80E80E-2021-11D2-93E0-0060B067B86E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfThreadMgrEventSink
{
    [PreserveSig] int OnInitDocumentMgr([MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr documentMgr);
    [PreserveSig] int OnUninitDocumentMgr([MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr documentMgr);
    [PreserveSig] int OnSetFocus([MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr? newDocumentMgr, [MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr? oldDocumentMgr);
    [PreserveSig] int OnPushContext([MarshalAs(UnmanagedType.Interface)] ITfContext context);
    [PreserveSig] int OnPopContext([MarshalAs(UnmanagedType.Interface)] ITfContext context);
}

[ComVisible(true)]
[Guid("AA80E803-2021-11D2-93E0-0060B067B86E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfEditSession
{
    [PreserveSig] int DoEditSession(uint editCookie);
}

