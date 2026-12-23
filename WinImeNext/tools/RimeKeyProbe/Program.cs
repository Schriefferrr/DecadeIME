using System.Runtime.InteropServices;
using System.Text;

static class Program
{
    private const string RimeDll = @"C:\Program Files\Rime\weasel-0.18.0\rime.dll";
    private const string SharedDir = @"C:\Program Files\Rime\weasel-0.18.0";
    private const string DefaultUserDir = @"C:\Users\Shinian\AppData\Roaming\Rime";
    private const int ControlMask = 1 << 2;
    private const int ReleaseMask = 1 << 30;

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeTraits
    {
        public int DataSize;
        public IntPtr SharedDataDir;
        public IntPtr UserDataDir;
        public IntPtr DistributionName;
        public IntPtr DistributionCodeName;
        public IntPtr DistributionVersion;
        public IntPtr AppName;
        public IntPtr Modules;
        public int MinLogLevel;
        public IntPtr LogDir;
        public IntPtr PrebuiltDataDir;
        public IntPtr StagingDir;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeApi
    {
        public int DataSize;
        public IntPtr Setup;
        public IntPtr SetNotificationHandler;
        public IntPtr Initialize;
        public IntPtr Finalize;
        public IntPtr StartMaintenance;
        public IntPtr IsMaintenanceMode;
        public IntPtr JoinMaintenanceThread;
        public IntPtr DeployerInitialize;
        public IntPtr Prebuild;
        public IntPtr Deploy;
        public IntPtr DeploySchema;
        public IntPtr DeployConfigFile;
        public IntPtr SyncUserData;
        public IntPtr CreateSession;
        public IntPtr FindSession;
        public IntPtr DestroySession;
        public IntPtr CleanupStaleSessions;
        public IntPtr CleanupAllSessions;
        public IntPtr ProcessKey;
        public IntPtr CommitComposition;
        public IntPtr ClearComposition;
        public IntPtr GetCommit;
        public IntPtr FreeCommit;
        public IntPtr GetContext;
        public IntPtr FreeContext;
        public IntPtr GetStatus;
        public IntPtr FreeStatus;
        public IntPtr SetOption;
        public IntPtr GetOption;
        public IntPtr SetProperty;
        public IntPtr GetProperty;
        public IntPtr GetSchemaList;
        public IntPtr FreeSchemaList;
        public IntPtr GetCurrentSchema;
        public IntPtr SelectSchema;
        public IntPtr SchemaOpen;
        public IntPtr ConfigOpen;
        public IntPtr ConfigClose;
        public IntPtr ConfigGetBool;
        public IntPtr ConfigGetInt;
        public IntPtr ConfigGetDouble;
        public IntPtr ConfigGetString;
        public IntPtr ConfigGetCString;
        public IntPtr ConfigUpdateSignature;
        public IntPtr ConfigBeginMap;
        public IntPtr ConfigNext;
        public IntPtr ConfigEnd;
        public IntPtr SimulateKeySequence;
        public IntPtr RegisterModule;
        public IntPtr FindModule;
        public IntPtr RunTask;
        public IntPtr GetSharedDataDir;
        public IntPtr GetUserDataDir;
        public IntPtr GetSyncDir;
        public IntPtr GetUserId;
        public IntPtr GetUserDataSyncDir;
        public IntPtr ConfigInit;
        public IntPtr ConfigLoadString;
        public IntPtr ConfigSetBool;
        public IntPtr ConfigSetInt;
        public IntPtr ConfigSetDouble;
        public IntPtr ConfigSetString;
        public IntPtr ConfigGetItem;
        public IntPtr ConfigSetItem;
        public IntPtr ConfigClear;
        public IntPtr ConfigCreateList;
        public IntPtr ConfigCreateMap;
        public IntPtr ConfigListSize;
        public IntPtr ConfigBeginList;
        public IntPtr GetInput;
        public IntPtr GetCaretPos;
        public IntPtr SelectCandidate;
        public IntPtr GetVersion;
        public IntPtr SetCaretPos;
        public IntPtr SelectCandidateOnCurrentPage;
        public IntPtr CandidateListBegin;
        public IntPtr CandidateListNext;
        public IntPtr CandidateListEnd;
        public IntPtr UserConfigOpen;
        public IntPtr CandidateListFromIndex;
        public IntPtr GetPrebuiltDataDir;
        public IntPtr GetStagingDir;
        public IntPtr CommitProto;
        public IntPtr ContextProto;
        public IntPtr StatusProto;
        public IntPtr GetStateLabel;
        public IntPtr DeleteCandidate;
        public IntPtr DeleteCandidateOnCurrentPage;
        public IntPtr GetStateLabelAbbreviated;
        public IntPtr SetInput;
        public IntPtr GetSharedDataDirS;
        public IntPtr GetUserDataDirS;
        public IntPtr GetPrebuiltDataDirS;
        public IntPtr GetStagingDirS;
        public IntPtr GetSyncDirS;
        public IntPtr HighlightCandidate;
        public IntPtr HighlightCandidateOnCurrentPage;
        public IntPtr ChangePage;
        public IntPtr GetCandidatePreview;
        public IntPtr FreeCandidatePreview;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeCommit
    {
        public int DataSize;
        public IntPtr Text;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeStatus
    {
        public int DataSize;
        public IntPtr SchemaId;
        public IntPtr SchemaName;
        public int IsDisabled;
        public int IsComposing;
        public int IsAsciiMode;
        public int IsFullShape;
        public int IsSimplified;
        public int IsTraditional;
        public int IsAsciiPunct;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeComposition
    {
        public int Length;
        public int CursorPos;
        public int SelStart;
        public int SelEnd;
        public IntPtr Preedit;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeMenu
    {
        public int PageSize;
        public int PageNo;
        public int IsLastPage;
        public int HighlightedCandidateIndex;
        public int NumCandidates;
        public IntPtr Candidates;
        public IntPtr SelectKeys;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeContext
    {
        public int DataSize;
        public RimeComposition Composition;
        public RimeMenu Menu;
        public IntPtr CommitTextPreview;
        public IntPtr SelectLabels;
    }

    [DllImport(RimeDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr rime_get_api();

    private static T Delegate<T>(IntPtr pointer) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(pointer);

    private delegate void SetupDelegate(ref RimeTraits traits);
    private delegate void InitializeDelegate(ref RimeTraits traits);
    private delegate void FinalizeDelegate();
    private delegate UIntPtr CreateSessionDelegate();
    private delegate int ProcessKeyDelegate(UIntPtr session, int keycode, int mask);
    private delegate int GetCommitDelegate(UIntPtr session, ref RimeCommit commit);
    private delegate int FreeCommitDelegate(ref RimeCommit commit);
    private delegate int GetStatusDelegate(UIntPtr session, ref RimeStatus status);
    private delegate int FreeStatusDelegate(ref RimeStatus status);
    private delegate int GetContextDelegate(UIntPtr session, ref RimeContext context);
    private delegate int FreeContextDelegate(ref RimeContext context);
    private delegate void DestroySessionDelegate(UIntPtr session);
    private delegate int GetOptionDelegate(UIntPtr session, [MarshalAs(UnmanagedType.LPUTF8Str)] string option);
    private delegate void SetOptionDelegate(UIntPtr session, [MarshalAs(UnmanagedType.LPUTF8Str)] string option, int value);

    public static int Main(string[] args)
    {
        var userDirIndex = Array.IndexOf(args, "--user-dir");
        var userDir = userDirIndex >= 0 && userDirIndex + 1 < args.Length
            ? args[userDirIndex + 1]
            : DefaultUserDir;
        var traits = new RimeTraits
        {
            DataSize = Marshal.SizeOf<RimeTraits>() - sizeof(int)
        };
        traits.SharedDataDir = Utf8(SharedDir);
        traits.UserDataDir = Utf8(userDir);
        traits.DistributionName = Utf8("DecadeIME probe");
        traits.DistributionCodeName = Utf8("decadeime-probe");
        traits.DistributionVersion = Utf8("1.0");
        traits.AppName = Utf8("rime.decadeime-probe");
        traits.MinLogLevel = 1;
        traits.LogDir = Utf8(Path.GetTempPath());
        try
        {
            var api = Marshal.PtrToStructure<RimeApi>(rime_get_api());
            var setup = Delegate<SetupDelegate>(api.Setup);
            setup(ref traits);
            Delegate<InitializeDelegate>(api.Initialize)(ref traits);
            var session = Delegate<CreateSessionDelegate>(api.CreateSession)();
            if (session == UIntPtr.Zero)
                throw new InvalidOperationException("Could not create Rime session.");

            var process = Delegate<ProcessKeyDelegate>(api.ProcessKey);
            var getCommit = Delegate<GetCommitDelegate>(api.GetCommit);
            var freeCommit = Delegate<FreeCommitDelegate>(api.FreeCommit);
            var getStatus = Delegate<GetStatusDelegate>(api.GetStatus);
            var freeStatus = Delegate<FreeStatusDelegate>(api.FreeStatus);
            var getOption = Delegate<GetOptionDelegate>(api.GetOption);
            var getContext = Delegate<GetContextDelegate>(api.GetContext);
            var freeContext = Delegate<FreeContextDelegate>(api.FreeContext);
            void Key(int keycode, int mask = 0) => process(session, keycode, mask);
            void ControlChord(int keycode)
            {
                Key(0xffe3, ControlMask);
                Key(keycode, ControlMask);
                Key(keycode, ControlMask | ReleaseMask);
                Key(0xffe3, ControlMask | ReleaseMask);
            }
            var inputIndex = Array.IndexOf(args, "--input");
            var input = inputIndex >= 0 && inputIndex + 1 < args.Length
                ? args[inputIndex + 1]
                : "nihao";
            var commitKeyIndex = Array.IndexOf(args, "--commit-key");
            var commitKey = commitKeyIndex >= 0 && commitKeyIndex + 1 < args.Length
                ? args[commitKeyIndex + 1]
                : "space";
            var commitKeycode = commitKey.ToLowerInvariant() switch
            {
                "space" => (int)' ',
                "up" => 0xff52,
                _ => throw new ArgumentException(
                    "Unsupported --commit-key value: " + commitKey + ". Use space or Up.")
            };
            foreach (var ch in input)
                Key(ch);

            string before = GetStatusText(getStatus, freeStatus, session, getOption);
            var initialContext = GetContextText(getContext, freeContext, session);
            Console.WriteLine($"initial={initialContext}");
            if (args.Contains("--candidate-navigation", StringComparer.Ordinal))
            {
                // Control+Right is deliberately sent with the modifier mask,
                // matching the key event Weasel receives from Windows.
                ControlChord(0xff53);
                var moved = GetContextText(getContext, freeContext, session);
                Console.WriteLine($"afterControlRight={moved}");
                if (!moved.Contains("highlight=1", StringComparison.Ordinal))
                    return 2;
                // PreviousCandidate deliberately declines at index 0, so
                // move back from index 1 and confirm that the highlight is
                // restored without changing the composition caret.
                ControlChord(0xff51);
                var back = GetContextText(getContext, freeContext, session);
                Console.WriteLine($"afterControlLeft={back}");
                if (!back.Contains("highlight=0", StringComparison.Ordinal))
                    return 2;
                ControlChord(0xff53);
            }
            if (args.Contains("--plain-caret", StringComparer.Ordinal))
            {
                // Plain Left/Right must remain navigator-owned. Move the
                // caret into the syllable boundary and confirm it changes
                // while the highlighted candidate stays at index 0.
                Key(0xff51);
                var caretMoved = GetContextText(getContext, freeContext, session);
                Console.WriteLine($"afterPlainLeft={caretMoved}");
                if (!caretMoved.Contains("highlight=0", StringComparison.Ordinal) ||
                    caretMoved == initialContext)
                    return 2;
                Key(0xff53);
                var caretRestored = GetContextText(getContext, freeContext, session);
                Console.WriteLine($"afterPlainRight={caretRestored}");
                if (caretRestored != initialContext)
                    return 2;
            }
            if (args.Contains("--with-modifier", StringComparer.Ordinal))
                Key(0xffe3, ControlMask);
            string afterModifier = GetStatusText(getStatus, freeStatus, session, getOption);
            if (args.Contains("--with-modifier", StringComparer.Ordinal))
            {
                Key(commitKeycode, ControlMask);
                Key(commitKeycode, ControlMask | ReleaseMask);
                Key(0xffe3, ControlMask | ReleaseMask);
            }
            else
            {
                ControlChord(commitKeycode);
            }
            var commit = new RimeCommit
            {
                DataSize = Marshal.SizeOf<RimeCommit>() - sizeof(int)
            };
            string text = getCommit(session, ref commit) != 0
                ? Marshal.PtrToStringUTF8(commit.Text) ?? string.Empty
                : string.Empty;
            freeCommit(ref commit);
            string after = GetStatusText(getStatus, freeStatus, session, getOption);
            Console.WriteLine($"before={before}");
            Console.WriteLine($"afterModifier={afterModifier}");
            Console.WriteLine($"commit={text}");
            Console.WriteLine($"after={after}");
            Console.WriteLine($"final={GetContextText(getContext, freeContext, session)}");
            Delegate<DestroySessionDelegate>(api.DestroySession)(session);
            Delegate<FinalizeDelegate>(api.Finalize)();
            var expectedIndex = Array.IndexOf(args, "--expect");
            var expected = expectedIndex >= 0 && expectedIndex + 1 < args.Length
                ? args[expectedIndex + 1]
                : args.Contains("--candidate-navigation", StringComparer.Ordinal)
                    ? null
                    : "hello";
            var committed = expected == null || text == expected;
            return committed && after.Contains("ascii=0", StringComparison.Ordinal) ? 0 : 1;
        }
        finally
        {
            Free(ref traits);
        }
    }

    private static string GetStatusText(
        GetStatusDelegate getStatus,
        FreeStatusDelegate freeStatus,
        UIntPtr session,
        GetOptionDelegate getOption)
    {
        var status = new RimeStatus
        {
            DataSize = Marshal.SizeOf<RimeStatus>() - sizeof(int)
        };
        getStatus(session, ref status);
        var text = $"composing={status.IsComposing} ascii={getOption(session, "ascii_mode")}";
        freeStatus(ref status);
        return text;
    }

    private static string GetContextText(
        GetContextDelegate getContext,
        FreeContextDelegate freeContext,
        UIntPtr session)
    {
        var context = new RimeContext
        {
            DataSize = Marshal.SizeOf<RimeContext>() - sizeof(int)
        };
        var text = "unavailable";
        if (getContext(session, ref context) != 0)
        {
            text = $"highlight={context.Menu.HighlightedCandidateIndex} " +
                   $"candidates={context.Menu.NumCandidates} " +
                   $"preedit={Marshal.PtrToStringUTF8(context.Composition.Preedit) ?? string.Empty} " +
                   $"cursor={context.Composition.CursorPos}";
            freeContext(ref context);
        }
        return text;
    }

    private static IntPtr Utf8(string value) => Marshal.StringToCoTaskMemUTF8(value);

    private static void Free(ref RimeTraits traits)
    {
        foreach (var pointer in new[]
                 {
                     traits.SharedDataDir, traits.UserDataDir, traits.DistributionName,
                     traits.DistributionCodeName, traits.DistributionVersion,
                     traits.AppName, traits.LogDir
                 })
            if (pointer != IntPtr.Zero)
                Marshal.FreeCoTaskMem(pointer);
    }
}
