using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using WinImeNext.TsfInterop;

namespace WinImeNext.TsfHost;

internal sealed class ProfileActivationLease : IDisposable
{
    private readonly string _output;
    private readonly List<Action> _cleanup = new List<Action>();
    private ITfThreadMgr? _threadManager;
    private ITfInputProcessorProfileMgr? _profileManager;
    private ITfInputProcessorProfiles? _inputProfiles;
    private ITfDocumentMgr? _documentManager;
    private ITfContext? _context;
    private uint _threadClientId;
    private Guid _previousDefaultClsid;
    private Guid _previousDefaultProfile;
    private bool _hasPreviousDefault;
    private bool _defaultChanged;
    private readonly bool _setDefaultProfile;
    private TfInputProcessorProfile _previousProfile;
    private bool _hasPreviousProfile;
    private bool _profileActivated;
    private bool _disposed;

    private ProfileActivationLease(string output, bool setDefaultProfile)
    {
        _output = output;
        _setDefaultProfile = setDefaultProfile;
    }

    public static ProfileActivationLease? Prepare(string output, bool setDefaultProfile)
    {
        var lease = new ProfileActivationLease(output, setDefaultProfile);
        if (lease.Initialize()) return lease;
        lease.Dispose();
        return null;
    }

    private bool Initialize()
    {
        var hr = NativeMethods.CoInitializeEx(IntPtr.Zero, 2); // COINIT_APARTMENTTHREADED
        Write("ProfileActivation.CoInitializeEx", hr);
        if (hr < 0) return false;
        _cleanup.Add(NativeMethods.CoUninitialize);

        NativeMethods.PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
        var clsid = TfGuids.ThreadManagerClsid;
        var iid = TfGuids.ThreadManager;
        hr = NativeMethods.CoCreateInstance(clsid, IntPtr.Zero,
            ComConstants.CLSCTX_INPROC_SERVER, iid, out var rawThreadManager);
        Write("ProfileActivation.CoCreateInstance.ThreadMgr", hr);
        if (hr < 0) return false;
        try
        {
            _threadManager = (ITfThreadMgr)Marshal.GetObjectForIUnknown(rawThreadManager);
        }
        finally
        {
            Marshal.Release(rawThreadManager);
        }

        hr = _threadManager.Activate(out _threadClientId);
        Write("ProfileActivation.ThreadMgrActivate", hr, new Dictionary<string, object>
        {
            ["threadClientId"] = "0x" + _threadClientId.ToString("X8", CultureInfo.InvariantCulture)
        });
        if (hr < 0) return false;

        clsid = TfGuids.InputProcessorProfilesClsid;
        iid = TfGuids.InputProcessorProfileManager;
        hr = NativeMethods.CoCreateInstance(clsid, IntPtr.Zero,
            ComConstants.CLSCTX_INPROC_SERVER, iid, out var rawProfileManager);
        Write("ProfileActivation.CoCreateInstance.ProfileMgr", hr);
        if (hr < 0) return false;
        try
        {
            _profileManager = (ITfInputProcessorProfileMgr)Marshal.GetObjectForIUnknown(rawProfileManager);
        }
        finally
        {
            Marshal.Release(rawProfileManager);
        }

        clsid = TfGuids.InputProcessorProfilesClsid;
        iid = TfGuids.InputProcessorProfiles;
        hr = NativeMethods.CoCreateInstance(clsid, IntPtr.Zero,
            ComConstants.CLSCTX_INPROC_SERVER, iid, out var rawInputProfiles);
        Write("ProfileActivation.CoCreateInstance.InputProfiles", hr);
        if (hr < 0) return false;
        try
        {
            _inputProfiles = (ITfInputProcessorProfiles)Marshal.GetObjectForIUnknown(rawInputProfiles);
        }
        finally
        {
            Marshal.Release(rawInputProfiles);
        }

        var defaultCategory = TfGuids.TipKeyboard;
        hr = _inputProfiles.GetDefaultLanguageProfile(ProductIdentity.LanguageId, in defaultCategory,
            out _previousDefaultClsid, out _previousDefaultProfile);
        _hasPreviousDefault = hr >= 0 &&
            _previousDefaultClsid != Guid.Empty && _previousDefaultProfile != Guid.Empty;
        Write("ProfileActivation.GetDefaultProfile.Before", hr, new Dictionary<string, object>
        {
            ["clsid"] = _previousDefaultClsid.ToString("D"),
            ["profile"] = _previousDefaultProfile.ToString("D")
        });

        var category = TfGuids.TipKeyboard;
        hr = _profileManager.GetActiveProfile(in category, out _previousProfile);
        _hasPreviousProfile = hr >= 0 &&
            _previousProfile.ProfileType == ComConstants.TF_PROFILETYPE_INPUTPROCESSOR &&
            _previousProfile.Clsid != Guid.Empty;
        Write("ProfileActivation.GetActiveProfile.Before", hr, ProfileFields(_previousProfile));
        return true;
    }

    public void Activate()
    {
        if (_disposed || _profileManager == null || _profileActivated) return;

        var category = TfGuids.TipKeyboard;
        var before = TfGuids.TipKeyboard;
        var hr = _profileManager.GetActiveProfile(in before, out var beforeProfile);
        Write("ProfileActivation.GetActiveProfile.AtActivate", hr, ProfileFields(beforeProfile));

        var clsid = ProductIdentity.TextServiceClsid;
        var profile = ProductIdentity.ProfileGuid;
        if (_setDefaultProfile && _inputProfiles != null)
        {
            hr = _inputProfiles.SetDefaultLanguageProfile(ProductIdentity.LanguageId, in clsid, in profile);
            Write("ProfileActivation.SetDefaultProfile", hr, new Dictionary<string, object>
            {
                ["clsid"] = clsid.ToString("D"),
                ["profile"] = profile.ToString("D")
            });
            if (hr >= 0) _defaultChanged = true;
            hr = _inputProfiles.ActivateLanguageProfile(in clsid, ProductIdentity.LanguageId, in profile);
            Write("ProfileActivation.ActivateLanguageProfile", hr, new Dictionary<string, object>
            {
                ["clsid"] = clsid.ToString("D"),
                ["profile"] = profile.ToString("D")
            });
        }
        var hkl = IntPtr.Zero;
        hr = _profileManager.ActivateProfile(
            ComConstants.TF_PROFILETYPE_INPUTPROCESSOR,
            ProductIdentity.LanguageId,
            in clsid,
            in profile,
            hkl,
            ComConstants.TF_IPPMF_FORPROCESS);
        Write("ProfileActivation.ActivateProfile", hr, new Dictionary<string, object>
        {
            ["clsid"] = clsid.ToString("D"),
            ["profile"] = profile.ToString("D"),
            ["languageId"] = "0x" + ProductIdentity.LanguageId.ToString("X4", CultureInfo.InvariantCulture),
            ["flags"] = "0x" + ComConstants.TF_IPPMF_FORPROCESS.ToString("X8", CultureInfo.InvariantCulture)
        });
        if (hr < 0) return;
        _profileActivated = true;

        hr = _profileManager.GetActiveProfile(in category, out var activeProfile);
        var matches = hr >= 0 &&
            activeProfile.Clsid == ProductIdentity.TextServiceClsid &&
            activeProfile.Profile == ProductIdentity.ProfileGuid;
        Write("ProfileActivation.GetActiveProfile.After", hr, ProfileFields(activeProfile, matches));
    }

    public bool AssociateEdit(IntPtr editHandle)
    {
        if (_disposed || _threadManager == null || _profileManager == null) return false;
        if (_documentManager == null)
        {
            var hr = _threadManager.CreateDocumentMgr(out _documentManager);
            Write("Host.AssociateFocus.CreateDocumentMgr", hr);
            if (hr < 0) return false;
            hr = _documentManager.CreateContext(_threadClientId, 0, null, out _context, out _);
            Write("Host.AssociateFocus.CreateContext", hr);
            if (hr < 0) return false;
            hr = _documentManager.Push(_context);
            Write("Host.AssociateFocus.PushContext", hr);
            if (hr < 0) return false;
        }

        var focusHr = _threadManager.AssociateFocus(editHandle, _documentManager, out var previous);
        Write("Host.AssociateFocus", focusHr, new Dictionary<string, object>
        {
            ["editHandle"] = editHandle.ToInt64(),
            ["previousPresent"] = previous != null
        });
        if (previous != null) Marshal.FinalReleaseComObject(previous);
        return focusHr >= 0;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_profileManager != null && _profileActivated)
        {
            if (_hasPreviousProfile && !IsProductProfile(_previousProfile))
            {
                var clsid = _previousProfile.Clsid;
                var profile = _previousProfile.Profile;
                var hr = _profileManager.ActivateProfile(
                    _previousProfile.ProfileType,
                    _previousProfile.LangId,
                    in clsid,
                    in profile,
                    _previousProfile.Hkl,
                    ComConstants.TF_IPPMF_FORPROCESS);
                Write("ProfileActivation.RestorePrevious", hr, ProfileFields(_previousProfile));
            }
            else
            {
                var clsid = ProductIdentity.TextServiceClsid;
                var profile = ProductIdentity.ProfileGuid;
                var hkl = IntPtr.Zero;
                var hr = _profileManager.DeactivateProfile(
                    ComConstants.TF_PROFILETYPE_INPUTPROCESSOR,
                    ProductIdentity.LanguageId,
                    in clsid,
                    in profile,
                    hkl,
                    ComConstants.TF_IPPMF_FORPROCESS);
                Write("ProfileActivation.DeactivateProfile", hr);
            }
        }

        if (_defaultChanged && _inputProfiles != null && _hasPreviousDefault)
        {
            var previousClsid = _previousDefaultClsid;
            var previousProfile = _previousDefaultProfile;
            var hr = _inputProfiles.SetDefaultLanguageProfile(ProductIdentity.LanguageId,
                in previousClsid, in previousProfile);
            Write("ProfileActivation.RestoreDefaultProfile", hr, new Dictionary<string, object>
            {
                ["clsid"] = previousClsid.ToString("D"),
                ["profile"] = previousProfile.ToString("D")
            });
            if (hr >= 0)
            {
                hr = _inputProfiles.ActivateLanguageProfile(in previousClsid,
                    ProductIdentity.LanguageId, in previousProfile);
                Write("ProfileActivation.RestoreActiveLanguageProfile", hr);
            }
        }

        if (_threadManager != null)
        {
            var hr = _threadManager.Deactivate();
            Write("ProfileActivation.ThreadMgrDeactivate", hr);
            Marshal.FinalReleaseComObject(_threadManager);
            _threadManager = null;
        }
        if (_context != null)
        {
            Marshal.FinalReleaseComObject(_context);
            _context = null;
        }
        if (_documentManager != null)
        {
            Marshal.FinalReleaseComObject(_documentManager);
            _documentManager = null;
        }
        if (_profileManager != null)
        {
            Marshal.FinalReleaseComObject(_profileManager);
            _profileManager = null;
        }
        if (_inputProfiles != null)
        {
            Marshal.FinalReleaseComObject(_inputProfiles);
            _inputProfiles = null;
        }

        for (var i = _cleanup.Count - 1; i >= 0; i--) _cleanup[i]();
        _cleanup.Clear();
    }

    private static bool IsProductProfile(TfInputProcessorProfile profile) =>
        profile.Clsid == ProductIdentity.TextServiceClsid &&
        profile.Profile == ProductIdentity.ProfileGuid;

    private static Dictionary<string, object> ProfileFields(TfInputProcessorProfile profile,
        bool? matchesProduct = null)
    {
        var fields = new Dictionary<string, object>
        {
            ["profileType"] = profile.ProfileType,
            ["languageId"] = "0x" + profile.LangId.ToString("X4", CultureInfo.InvariantCulture),
            ["clsid"] = profile.Clsid.ToString("D"),
            ["profile"] = profile.Profile.ToString("D"),
            ["flags"] = "0x" + profile.Flags.ToString("X8", CultureInfo.InvariantCulture)
        };
        if (matchesProduct.HasValue) fields["matchesProduct"] = matchesProduct.Value;
        return fields;
    }

    private void Write(string name, int hr, Dictionary<string, object>? fields = null)
    {
        var json = new JavaScriptSerializer().Serialize(new
        {
            timestamp = DateTimeOffset.UtcNow.ToString("O"),
            processId = System.Diagnostics.Process.GetCurrentProcess().Id,
            eventName = name,
            result = hr >= 0 ? "success" : "failure",
            hresult = "0x" + hr.ToString("X8", CultureInfo.InvariantCulture),
            fields = fields ?? new Dictionary<string, object>()
        });
        var directory = Path.GetDirectoryName(_output);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        File.AppendAllText(_output, json + Environment.NewLine, new UTF8Encoding(false));
    }
}
