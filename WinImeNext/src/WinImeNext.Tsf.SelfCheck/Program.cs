using System;
using System.Globalization;
using System.Runtime.InteropServices;
using WinImeNext.TsfInterop;

namespace WinImeNext.Tsf.SelfCheck;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 2 || args[0] != "selfcheck")
        {
            Console.Error.WriteLine("Usage: WinImeNext.Tsf.SelfCheck.exe selfcheck <interop|isolated-service>");
            return 2;
        }

        if (args[1] == "interop") return RunInterop(includeService: false);
        if (args[1] == "isolated-service")
        {
            if (!RiskGates.IsIsolatedTest)
            {
                Console.Error.WriteLine("isolated-service disabled: set WINIMENEXT_ISOLATED_TEST=1 only in a disposable Windows test environment.");
                return 2;
            }
            return RunInterop(includeService: true);
        }

        Console.Error.WriteLine("Unknown self-check scope. No TSF call was made.");
        return 2;
    }

    private static int RunInterop(bool includeService)
    {
        Console.WriteLine("scope=" + (includeService ? "isolated-service" : "interop"));
        Console.WriteLine("pid=" + System.Diagnostics.Process.GetCurrentProcess().Id +
            " processArchitecture=" + RuntimeInformation.ProcessArchitecture);
        var hr = NativeMethods.CoInitializeEx(IntPtr.Zero, 2); // COINIT_APARTMENTTHREADED
        Report("CoInitializeEx", hr);
        if (hr < 0) return 1;
        try
        {
            // TSF's thread manager needs a queue before it can service the thread.
            NativeMethods.PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
            hr = NativeMethods.CoCreateInstance(TfGuids.ThreadManagerClsid, IntPtr.Zero,
                ComConstants.CLSCTX_INPROC_SERVER, TfGuids.ThreadManager, out var rawManager);
            Report("CoCreateInstance.ITfThreadMgr", hr);
            if (hr < 0) return 1;

            var result = ComConstants.E_UNEXPECTED;
            try
            {
                var manager = (ITfThreadMgr)Marshal.GetObjectForIUnknown(rawManager);
                hr = manager.Activate(out var threadClientId);
                Report("ITfThreadMgr.Activate", hr);
                if (hr < 0) return 1;

                Console.WriteLine("threadClientId=0x" + threadClientId.ToString("X8", CultureInfo.InvariantCulture));
                var clientIdSource = (ITfClientId)manager;
                hr = clientIdSource.GetClientId(ProductIdentity.TextServiceClsid, out var serviceClientId);
                Report("ITfClientId.GetClientId", hr);
                Console.WriteLine("serviceClientId=0x" + serviceClientId.ToString("X8", CultureInfo.InvariantCulture));
                if (hr < 0) return 1;

                result = includeService
                    ? ExerciseService(manager, serviceClientId)
                    : ComConstants.S_OK;

                hr = manager.Deactivate();
                Report("ITfThreadMgr.Deactivate", hr);
                if (result >= 0 && hr < 0) result = hr;
                return result >= 0 ? 0 : 1;
            }
            finally
            {
                Marshal.Release(rawManager);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
        finally
        {
            NativeMethods.CoUninitialize();
        }
    }

    private static int ExerciseService(ITfThreadMgr manager, uint serviceClientId)
    {
        var service = new TextService();
        try
        {
            var unknown = Marshal.GetIUnknownForObject(service);
            try
            {
                foreach (var iid in new[] { TfGuids.TextInputProcessor, TfGuids.KeyEventSink, TfGuids.ThreadManagerEventSink, new Guid("AA80E803-2021-11D2-93E0-0060B067B86E") })
                {
                    var query = iid;
                    var queryHr = Marshal.QueryInterface(unknown, ref query, out var queried);
                    Report("CCW.QueryInterface " + iid.ToString("D"), queryHr);
                    if (queryHr < 0) return queryHr;
                    Marshal.Release(queried);
                }
            }
            finally
            {
                Marshal.Release(unknown);
            }

            var hr = service.Activate(manager, serviceClientId);
            Report("TextService.Activate(in-process)", hr);
            if (hr < 0) return hr;
            hr = service.Deactivate();
            Report("TextService.Deactivate", hr);
            return hr;
        }
        finally
        {
            service.Dispose();
        }
    }

    private static void Report(string call, int hr)
    {
        Console.WriteLine(call + " HRESULT=" + WinImeNext.Core.DiagnosticEvent.FormatHresult(hr));
    }
}
