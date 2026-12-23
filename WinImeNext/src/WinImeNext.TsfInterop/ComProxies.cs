using System;
using System.Runtime.InteropServices;

namespace WinImeNext.TsfInterop;

// These are tiny RCW-facing declarations. They contain no managed COM class
// implementation or handwritten IUnknown vtable.
[ComImport, Guid("AA80E801-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfThreadMgr
{
    [PreserveSig] int Activate(out uint clientId);
    [PreserveSig] int Deactivate();
    [PreserveSig] int CreateDocumentMgr(out ITfDocumentMgr documentMgr);
    [PreserveSig] int EnumDocumentMgrs(out IntPtr enumDocumentMgrs);
    [PreserveSig] int GetFocus(out ITfDocumentMgr documentMgr);
    [PreserveSig] int SetFocus([MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr documentMgr);
    [PreserveSig] int AssociateFocus(IntPtr hwnd, [MarshalAs(UnmanagedType.Interface)] ITfDocumentMgr documentMgr, out ITfDocumentMgr previous);
    [PreserveSig] int IsThreadFocus([MarshalAs(UnmanagedType.Bool)] out bool isFocus);
    [PreserveSig] int GetFunctionProvider(in Guid clsid, out IntPtr provider);
    [PreserveSig] int EnumFunctionProviders(out IntPtr enumProviders);
    [PreserveSig] int GetGlobalCompartment(out ITfCompartmentMgr compartmentMgr);
}

[ComImport, Guid("AA80E7F4-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfDocumentMgr
{
    [PreserveSig] int CreateContext(uint clientId, uint flags, [MarshalAs(UnmanagedType.IUnknown)] object? punk, out ITfContext context, out uint editCookie);
    [PreserveSig] int Push([MarshalAs(UnmanagedType.Interface)] ITfContext context);
    [PreserveSig] int Pop(uint editCookie);
    [PreserveSig] int GetTop(out ITfContext context);
    [PreserveSig] int GetBase(out ITfContext context);
    [PreserveSig] int EnumContexts(out IntPtr enumContexts);
}

[ComImport, Guid("AA80E7FD-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfContext
{
    [PreserveSig] int RequestEditSession(uint clientId, [MarshalAs(UnmanagedType.Interface)] ITfEditSession editSession, uint flags, out int hrSession);
    [PreserveSig] int InWriteSession(uint clientId, [MarshalAs(UnmanagedType.Bool)] out bool isWrite);
    [PreserveSig] int GetSelection(uint clientId, uint flags, int count, IntPtr selection, out int fetched);
    [PreserveSig] int SetSelection(uint clientId, uint flags, IntPtr selection);
    [PreserveSig] int GetStart(uint clientId, out ITfRange range);
    [PreserveSig] int GetEnd(uint clientId, out ITfRange range);
    [PreserveSig] int GetActiveView(out ITfContextView view);
    [PreserveSig] int EnumViews(out IntPtr enumViews);
    [PreserveSig] int GetStatus(out IntPtr status);
    [PreserveSig] int GetProperty(in Guid guid, out IntPtr property);
    [PreserveSig] int GetAppProperty(in Guid guid, out IntPtr property);
    [PreserveSig] int TrackProperties(IntPtr properties, int propertyCount, IntPtr names, int nameCount, out IntPtr tracked);
    [PreserveSig] int EnumProperties(out IntPtr enumProperties);
    [PreserveSig] int GetDocumentMgr(out ITfDocumentMgr documentMgr);
    [PreserveSig] int CreateRangeBackup(uint clientId, IntPtr range, out IntPtr backup);
}

[ComImport, Guid("AA80E7FF-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfRange
{
    [PreserveSig] int GetText(uint flags, int maxChars, IntPtr text, int bufferChars, out int fetched);
    [PreserveSig] int SetText(uint editCookie, uint flags, IntPtr text, int charCount);
}

[ComImport, Guid("2433BF8E-0F9B-435C-BA2C-180611978C30"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfContextView
{
    [PreserveSig] int GetRangeFromPoint(uint flags, IntPtr point, out ITfRange range);
    [PreserveSig] int GetTextExt(uint flags, IntPtr range, out NativeRect rect, [MarshalAs(UnmanagedType.Bool)] out bool clipped);
    [PreserveSig] int GetScreenExt(out NativeRect rect);
    [PreserveSig] int GetWnd(out IntPtr hwnd);
}

[StructLayout(LayoutKind.Sequential)]
public struct NativeRect
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}

[ComImport, Guid("4EA48A35-60AE-446F-8FD6-E6A8D82459F7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfSource
{
    [PreserveSig] int AdviseSink(in Guid riid, [MarshalAs(UnmanagedType.IUnknown)] object sink, out uint cookie);
    [PreserveSig] int UnadviseSink(uint cookie);
}

[ComImport, Guid("1F02B6C5-7842-4EE6-8A0B-9A24183A95CA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfInputProcessorProfiles
{
    [PreserveSig] int Register(in Guid clsid);
    [PreserveSig] int Unregister(in Guid clsid);
    [PreserveSig] int AddLanguageProfile(in Guid clsid, ushort langId, in Guid profile, IntPtr description, uint descriptionLength, IntPtr iconFile, uint iconLength, uint iconIndex);
    [PreserveSig] int RemoveLanguageProfile(in Guid clsid, ushort langId, in Guid profile);
    [PreserveSig] int EnumInputProcessorInfo(out IntPtr enumInputProcessorInfo);
    [PreserveSig] int GetDefaultLanguageProfile(ushort langId, in Guid category, out Guid clsid, out Guid profile);
    [PreserveSig] int SetDefaultLanguageProfile(ushort langId, in Guid clsid, in Guid profile);
    [PreserveSig] int ActivateLanguageProfile(in Guid clsid, ushort langId, in Guid profile);
    [PreserveSig] int GetActiveLanguageProfile(in Guid clsid, out ushort langId, out Guid profile);
}

[ComImport, Guid("c3acefb5-f69d-4905-938f-fcadcf4be830"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfCategoryMgr
{
    [PreserveSig] int RegisterCategory(in Guid clsid, in Guid category, in Guid item);
    [PreserveSig] int UnregisterCategory(in Guid clsid, in Guid category, in Guid item);
    [PreserveSig] int EnumCategoriesInItem(in Guid item, out IntPtr enumCategories);
    [PreserveSig] int EnumItemsInCategory(in Guid category, out IntPtr enumItems);
    [PreserveSig] int FindClosestCategory(in Guid item, out Guid category, IntPtr categoryList, uint categoryCount);
    [PreserveSig] int RegisterGUIDDescription(in Guid clsid, in Guid item, [MarshalAs(UnmanagedType.LPWStr)] string? description, uint length);
    [PreserveSig] int UnregisterGUIDDescription(in Guid clsid, in Guid item);
    [PreserveSig] int GetGUIDDescription(in Guid item, out IntPtr description);
    [PreserveSig] int RegisterGUIDDWORD(in Guid clsid, in Guid item, uint value);
    [PreserveSig] int UnregisterGUIDDWORD(in Guid clsid, in Guid item);
    [PreserveSig] int GetGUIDDWORD(in Guid item, out uint value);
    [PreserveSig] int RegisterGUID(in Guid item, out uint atom);
    [PreserveSig] int GetGUID(uint atom, out Guid item);
    [PreserveSig] int IsEqualTfGuidAtom(uint atom, in Guid item, [MarshalAs(UnmanagedType.Bool)] out bool equal);
}

[ComImport, Guid("71C6E74C-0F28-11D8-A82A-00065B84435C"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfInputProcessorProfileMgr
{
    [PreserveSig] int ActivateProfile(uint profileType, ushort langId, in Guid clsid, in Guid profile, IntPtr hkl, uint flags);
    [PreserveSig] int DeactivateProfile(uint profileType, ushort langId, in Guid clsid, in Guid profile, IntPtr hkl, uint flags);
    [PreserveSig] int GetProfile(uint profileType, ushort langId, in Guid clsid, in Guid profile, IntPtr hkl, out TfInputProcessorProfile value);
    [PreserveSig] int EnumProfiles(ushort langId, out IntPtr enumProfiles);
    [PreserveSig] int ReleaseInputProcessor(in Guid clsid, uint flags);
    [PreserveSig] int RegisterProfile(in Guid clsid, ushort langId, in Guid profile,
        [MarshalAs(UnmanagedType.LPWStr)] string? description, uint descriptionLength,
        [MarshalAs(UnmanagedType.LPWStr)] string? iconFile, uint iconLength, uint iconIndex,
        IntPtr hklSubstitute, uint preferredLayout, [MarshalAs(UnmanagedType.Bool)] bool enabledByDefault,
        uint flags);
    [PreserveSig] int UnregisterProfile(in Guid clsid, ushort langId, in Guid profile, uint flags);
    [PreserveSig] int GetActiveProfile(in Guid category, out TfInputProcessorProfile value);
}

[StructLayout(LayoutKind.Sequential)]
public struct TfInputProcessorProfile
{
    public uint ProfileType;
    public ushort LangId;
    public Guid Clsid;
    public Guid Profile;
    public Guid Category;
    public IntPtr HklSubstitute;
    public uint Caps;
    public IntPtr Hkl;
    public uint Flags;
}

[ComImport, Guid("7DCF57AC-18AD-438B-824D-979BFFB74B7C"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfCompartmentMgr
{
    [PreserveSig] int GetCompartment(in Guid guid, out IntPtr compartment);
    [PreserveSig] int ClearCompartment(uint clientId, in Guid guid);
    [PreserveSig] int EnumCompartments(out IntPtr enumCompartments);
}

[ComImport, Guid("AA80E7F0-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfKeystrokeMgr
{
    [PreserveSig] int AdviseKeyEventSink(uint clientId, [MarshalAs(UnmanagedType.Interface)] ITfKeyEventSink sink, [MarshalAs(UnmanagedType.Bool)] bool foreground);
    [PreserveSig] int UnadviseKeyEventSink(uint clientId);
    [PreserveSig] int GetForeground(out Guid clsid);
    [PreserveSig] int TestKeyDown(UIntPtr wParam, IntPtr lParam, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int TestKeyUp(UIntPtr wParam, IntPtr lParam, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int KeyDown(UIntPtr wParam, IntPtr lParam, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int KeyUp(UIntPtr wParam, IntPtr lParam, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
    [PreserveSig] int GetPreservedKey(ITfContext context, IntPtr preservedKey, out Guid guid);
    [PreserveSig] int IsPreservedKey(in Guid guid, IntPtr preservedKey, [MarshalAs(UnmanagedType.Bool)] out bool preserved);
    [PreserveSig] int PreserveKey(uint clientId, in Guid guid, IntPtr preservedKey, IntPtr description, uint descriptionLength);
    [PreserveSig] int UnpreserveKey(in Guid guid, IntPtr preservedKey);
    [PreserveSig] int SetPreservedKeyDescription(in Guid guid, IntPtr description, uint descriptionLength);
    [PreserveSig] int GetPreservedKeyDescription(in Guid guid, out IntPtr description);
    [PreserveSig] int SimulatePreservedKey(ITfContext context, in Guid guid, [MarshalAs(UnmanagedType.Bool)] out bool eaten);
}

[ComImport, Guid("D60A7B49-1B9F-4BE2-B702-47E9DC05DEC3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITfClientId
{
    [PreserveSig] int GetClientId(in Guid clsid, out uint clientId);
}

