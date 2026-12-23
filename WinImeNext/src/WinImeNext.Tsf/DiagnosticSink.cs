using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using WinImeNext.Core;
using WinImeNext.TsfInterop;

namespace WinImeNext.Tsf;

public sealed class DiagnosticSink
{
    private readonly JsonLineLog _log;
    private readonly string _instanceId;
    private readonly string _profile;
    private readonly Func<long> _generation;

    public DiagnosticSink(JsonLineLog log, string instanceId, string profile, Func<long> generation)
    {
        _log = log; _instanceId = instanceId; _profile = profile; _generation = generation;
    }

    public void Write(string name, int hr, IDictionary<string, object?>? details = null)
    {
        _log.Write(new DiagnosticEvent
        {
            ProcessId = System.Diagnostics.Process.GetCurrentProcess().Id,
            ThreadId = Environment.CurrentManagedThreadId,
            ServiceInstanceId = _instanceId,
            ProfileGuid = _profile,
            ContextGeneration = _generation(),
            Event = name,
            Result = hr >= 0 ? "success" : "failure",
            Hresult = DiagnosticEvent.FormatHresult(hr),
            Details = details
        });
    }
}

internal static class Detail
{
    public static Dictionary<string, object?> Of(params object?[] pairs)
    {
        if (pairs.Length % 2 != 0) throw new ArgumentException("Expected key/value pairs.", nameof(pairs));
        var result = new Dictionary<string, object?>();
        for (int i = 0; i < pairs.Length; i += 2)
            result[Convert.ToString(pairs[i], System.Globalization.CultureInfo.InvariantCulture)!] = pairs[i + 1];
        return result;
    }
}

[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
[Guid("D8874B2E-5B13-49B1-982F-42D8C69D73A4")]
public sealed class TextService : ITfTextInputProcessor, ITfKeyEventSink, ITfThreadMgrEventSink, ITfEditSession, IDisposable
{
    private const string CommitText = "\u6C49";

    private readonly JsonLineLog _log = new JsonLineLog(prefix: "tsf-" + System.Diagnostics.Process.GetCurrentProcess().Id);
    private readonly string _instanceId = Guid.NewGuid().ToString("D");
    private ITfThreadMgr? _manager;
    private ITfKeystrokeMgr? _keystrokeManager;
    private ITfSource? _threadSource;
    private bool _keyAdvised;
    private uint _threadCookie;
    private bool _threadAdvised;
    private uint _clientId;
    private bool _isActive;
    private long _generation;
    private int _keyDownCount;
    private DiagnosticSink? _diagnostics;
    private bool _disposed;
    private ITfContext? _editContext;

    private DiagnosticSink Diag => _diagnostics ?? (_diagnostics =
        new DiagnosticSink(_log, _instanceId, ProductIdentity.ProfileGuid.ToString("D"), () => _generation));

    public int Activate(ITfThreadMgr manager, uint clientId)
    {
        if (manager == null) { Diag.Write("Activate", ComConstants.E_INVALIDARG); return ComConstants.E_INVALIDARG; }
        if (_disposed) return ComConstants.E_UNEXPECTED;
        if (_isActive) { Diag.Write("Activate.Rejected", ComConstants.E_UNEXPECTED); return ComConstants.E_UNEXPECTED; }
        _manager = manager;
        _clientId = clientId;
        _generation++;
        _isActive = true;

        var keystrokeManager = manager as ITfKeystrokeMgr;
        if (keystrokeManager == null) { Diag.Write("AdviseKeyEventSink.NoKeystrokeManager", ComConstants.E_NOINTERFACE); RollBackActivation(ComConstants.E_NOINTERFACE, "QueryInterface.ITfKeystrokeMgr"); return ComConstants.E_NOINTERFACE; }
        _keystrokeManager = keystrokeManager;
        var hr = keystrokeManager.AdviseKeyEventSink(clientId, this, true);
        Diag.Write("AdviseKeyEventSink", hr, Detail.Of("clientId", clientId, "foreground", true));
        if (hr < 0) { RollBackActivation(hr, "AdviseKeyEventSink"); return hr; }
        _keyAdvised = true;

        var source = manager as ITfSource;
        if (source == null) { Diag.Write("AdviseThreadMgrEventSink.NoSource", ComConstants.E_NOINTERFACE); RollBackActivation(ComConstants.E_NOINTERFACE, "QueryInterface.ITfSource"); return ComConstants.E_NOINTERFACE; }
        _threadSource = source;
        hr = source.AdviseSink(TfGuids.ThreadManagerEventSink, this, out var threadCookie);
        Diag.Write("AdviseThreadMgrEventSink", hr, Detail.Of("cookie", threadCookie));
        if (hr < 0) { RollBackActivation(hr, "AdviseThreadMgrEventSink"); return hr; }
        _threadCookie = threadCookie;
        _threadAdvised = true;
        Diag.Write("Activate", ComConstants.S_OK, Detail.Of("clientId", clientId, "pid", System.Diagnostics.Process.GetCurrentProcess().Id, "managedThreadId", Environment.CurrentManagedThreadId));
        return ComConstants.S_OK;
    }

    private void RollBackActivation(int originalHr, string stage)
    {
        if (_threadSource != null && _threadAdvised)
        {
            var hr = _threadSource.UnadviseSink(_threadCookie);
            Diag.Write("UnadviseThreadMgrEventSink.Rollback", hr);
            _threadAdvised = false;
        }
        if (_keystrokeManager != null && _keyAdvised)
        {
            var hr = _keystrokeManager.UnadviseKeyEventSink(_clientId);
            Diag.Write("UnadviseKeyEventSink.Rollback", hr, Detail.Of("clientId", _clientId));
        }
        ResetState();
        Diag.Write("Activate.Rollback", originalHr, Detail.Of("stage", stage));
    }

    private void ResetState()
    {
        _threadSource = null;
        _keystrokeManager = null;
        _manager = null;
        _keyAdvised = false;
        _threadCookie = 0;
        _threadAdvised = false;
        _clientId = 0;
        _generation++;
        _isActive = false;
        _keyDownCount = 0;
    }

    public int Deactivate()
    {
        if (!_isActive) { Diag.Write("Deactivate", ComConstants.S_OK, Detail.Of("alreadyInactive", true)); return ComConstants.S_OK; }
        var firstError = ComConstants.S_OK;
        if (_threadSource != null && _threadAdvised)
        {
            var hr = _threadSource.UnadviseSink(_threadCookie);
            Diag.Write("UnadviseThreadMgrEventSink", hr, Detail.Of("cookie", _threadCookie));
            if (hr < 0) firstError = hr;
            _threadAdvised = false;
        }
        if (_keystrokeManager != null && _keyAdvised)
        {
            var hr = _keystrokeManager.UnadviseKeyEventSink(_clientId);
            Diag.Write("UnadviseKeyEventSink", hr, Detail.Of("clientId", _clientId));
            if (hr < 0 && firstError >= 0) firstError = hr;
        }
        ResetState();
        Diag.Write("Deactivate", firstError, Detail.Of("generation", _generation));
        return firstError;
    }

    ~TextService()
    {
        Dispose(disposing: false);
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        lock (_log) { if (!_disposed) { _log.Dispose(); _disposed = true; } }
    }

    public int OnSetFocus(bool focus)
    {
        Diag.Write("OnSetFocus", ComConstants.S_OK, Detail.Of("focus", focus, "active", _isActive));
        return ComConstants.S_OK;
    }

    private int LogKey(string name, UIntPtr virtualKey, IntPtr keyData, bool eaten, out bool result)
    {
        result = eaten;
        if (!_isActive)
        {
            Diag.Write(name + ".Inactive", ComConstants.S_OK, Detail.Of("virtualKey", virtualKey.ToUInt64(), "eaten", false));
            return ComConstants.S_OK;
        }
        if (name == "OnKeyDown" && _keyDownCount < int.MaxValue) _keyDownCount++;
        Diag.Write(name, ComConstants.S_OK, Detail.Of("virtualKey", virtualKey.ToUInt64(), "keyData", keyData.ToInt64(), "eaten", eaten, "active", _isActive));
        return ComConstants.S_OK;
    }

    private bool IsCommitKey(UIntPtr virtualKey) =>
        _isActive && virtualKey.ToUInt64() == 0x53;

    public int OnTestKeyDown(ITfContext context, UIntPtr virtualKey, IntPtr keyData, out bool eaten) =>
        LogKey("OnTestKeyDown", virtualKey, keyData, IsCommitKey(virtualKey), out eaten);

    public int OnTestKeyUp(ITfContext context, UIntPtr virtualKey, IntPtr keyData, out bool eaten) =>
        LogKey("OnTestKeyUp", virtualKey, keyData, IsCommitKey(virtualKey), out eaten);

    public int OnKeyDown(ITfContext context, UIntPtr virtualKey, IntPtr keyData, out bool eaten)
    {
        var handled = IsCommitKey(virtualKey);
        var hr = LogKey("OnKeyDown", virtualKey, keyData, handled, out eaten);
        if (handled) CommitHan(context);
        return hr;
    }

    public int OnKeyUp(ITfContext context, UIntPtr virtualKey, IntPtr keyData, out bool eaten) =>
        LogKey("OnKeyUp", virtualKey, keyData, IsCommitKey(virtualKey), out eaten);

    private void CommitHan(ITfContext? context)
    {
        if (context == null)
        {
            Diag.Write("CommitHan.NoContext", ComConstants.E_INVALIDARG);
            return;
        }

        Diag.Write("CommitHan.BeforeRequest", ComConstants.S_OK,
            Detail.Of("sessionType", GetType().FullName,
                "editSession", this is ITfEditSession,
                "contextType", context.GetType().FullName));
        _editContext = context;
        try
        {
            var hr = context.RequestEditSession(_clientId, this,
                ComConstants.TF_ES_READWRITE | ComConstants.TF_ES_SYNC, out var sessionHr);
            Diag.Write("CommitHan.RequestEditSession", hr,
                Detail.Of("sessionHr", DiagnosticEvent.FormatHresult(sessionHr),
                    "sessionHrInt", sessionHr));
        }
        catch (Exception ex)
        {
            Diag.Write("CommitHan.RequestException", ComConstants.E_FAIL,
                Detail.Of("type", ex.GetType().FullName, "message", ex.Message,
                    "hresult", DiagnosticEvent.FormatHresult(ex.HResult)));
        }
        finally
        {
            _editContext = null;
        }
    }

    public int DoEditSession(uint editCookie)
    {
        try
        {
            Diag.Write("CommitHan.DoEditSession", ComConstants.S_OK,
                Detail.Of("editCookie", editCookie));
            var context = _editContext;
            if (context == null)
            {
                Diag.Write("CommitHan.EditSessionNoContext", ComConstants.E_UNEXPECTED);
                return ComConstants.E_UNEXPECTED;
            }

            ITfRange? range = null;
            IntPtr text = IntPtr.Zero;
            try
            {
            var result = context.GetEnd(editCookie, out range);
            Diag.Write("CommitHan.GetEnd", result);
            if (result < 0 || range == null) return result;

            text = Marshal.StringToHGlobalUni(CommitText);
            result = range.SetText(editCookie, 0, text, CommitText.Length);
            Diag.Write("CommitHan.SetText", result, Detail.Of("charCount", CommitText.Length));
            if (result >= 0) DeliverVisibleText(context);
            return result;
            }
            finally
            {
                if (text != IntPtr.Zero) Marshal.FreeHGlobal(text);
                if (range != null) Marshal.FinalReleaseComObject(range);
            }
        }
        catch (Exception ex)
        {
            Diag.Write("CommitHan.Exception", ComConstants.E_FAIL,
                Detail.Of("type", ex.GetType().FullName, "message", ex.Message,
                    "hresult", DiagnosticEvent.FormatHresult(ex.HResult)));
            return ComConstants.E_FAIL;
        }
    }

    private void DeliverVisibleText(ITfContext context)
    {
        ITfContextView? view = null;
        try
        {
            var hr = context.GetActiveView(out view);
            Diag.Write("CommitHan.GetActiveView", hr);
            if (hr < 0 || view == null) return;
            hr = view.GetWnd(out var hwnd);
            Diag.Write("CommitHan.GetWnd", hr, Detail.Of("hwnd", hwnd.ToInt64()));
            if (hr < 0 || hwnd == IntPtr.Zero) return;
            var posted = PostMessageW(hwnd, 0x0102, new IntPtr(0x6C49), IntPtr.Zero);
            Diag.Write("CommitHan.PostMessage", posted ? ComConstants.S_OK : ComConstants.E_FAIL,
                Detail.Of("hwnd", hwnd.ToInt64(), "character", "0x6C49"));
        }
        catch (Exception ex)
        {
            Diag.Write("CommitHan.DeliverException", ComConstants.E_FAIL,
                Detail.Of("type", ex.GetType().FullName, "message", ex.Message));
        }
        finally
        {
            if (view != null) Marshal.FinalReleaseComObject(view);
        }
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

    public int OnPreservedKey(ITfContext context, in Guid guid, out bool eaten) { eaten = false; Diag.Write("OnPreservedKey", ComConstants.S_OK, Detail.Of("guid", guid.ToString("D"), "eaten", false)); return ComConstants.S_OK; }

    public int OnInitDocumentMgr(ITfDocumentMgr documentMgr)
    {
        Diag.Write("OnInitDocumentMgr", ComConstants.S_OK, Detail.Of("token", documentMgr == null ? 0 : documentMgr.GetHashCode()));
        return ComConstants.S_OK;
    }
    public int OnUninitDocumentMgr(ITfDocumentMgr documentMgr)
    {
        Diag.Write("OnUninitDocumentMgr", ComConstants.S_OK, Detail.Of("token", documentMgr == null ? 0 : documentMgr.GetHashCode()));
        return ComConstants.S_OK;
    }
    public int OnSetFocus(ITfDocumentMgr? newDocumentMgr, ITfDocumentMgr? oldDocumentMgr)
    {
        Diag.Write("OnSetFocus.ThreadMgr", ComConstants.S_OK, Detail.Of("hasNew", newDocumentMgr != null, "hasOld", oldDocumentMgr != null, "generation", _generation));
        return ComConstants.S_OK;
    }
    public int OnPushContext(ITfContext context)
    {
        Diag.Write("OnPushContext", ComConstants.S_OK, Detail.Of("token", context == null ? 0 : context.GetHashCode()));
        return ComConstants.S_OK;
    }
    public int OnPopContext(ITfContext context)
    {
        Diag.Write("OnPopContext", ComConstants.S_OK, Detail.Of("token", context == null ? 0 : context.GetHashCode()));
        return ComConstants.S_OK;
    }

}
