using System.Runtime.InteropServices;
using System.Text;

// Queries the real librime candidate pipeline. This is deliberately separate
// from the settings app: coverage must reflect the candidate users actually see.
static class Program
{
    private const string RimeDll = @"C:\Program Files\Rime\weasel-0.18.0\rime.dll";
    private const string SharedDir = @"C:\Program Files\Rime\weasel-0.18.0";
    private const string UserDir = @"C:\Users\Shinian\AppData\Roaming\Rime";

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
        public IntPtr Setup, SetNotificationHandler, Initialize, Finalize, StartMaintenance,
            IsMaintenanceMode, JoinMaintenanceThread, DeployerInitialize, Prebuild, Deploy,
            DeploySchema, DeployConfigFile, SyncUserData, CreateSession, FindSession,
            DestroySession, CleanupStaleSessions, CleanupAllSessions, ProcessKey,
            CommitComposition, ClearComposition, GetCommit, FreeCommit, GetContext,
            FreeContext, GetStatus, FreeStatus, SetOption, GetOption, SetProperty, GetProperty,
            GetSchemaList, FreeSchemaList, GetCurrentSchema, SelectSchema, SchemaOpen, ConfigOpen,
            ConfigClose, ConfigGetBool, ConfigGetInt, ConfigGetDouble, ConfigGetString,
            ConfigGetCString, ConfigUpdateSignature, ConfigBeginMap, ConfigNext, ConfigEnd,
            SimulateKeySequence, RegisterModule, FindModule, RunTask, GetSharedDataDir,
            GetUserDataDir, GetSyncDir, GetUserId, GetUserDataSyncDir, ConfigInit,
            ConfigLoadString, ConfigSetBool, ConfigSetInt, ConfigSetDouble, ConfigSetString,
            ConfigGetItem, ConfigSetItem, ConfigClear, ConfigCreateList, ConfigCreateMap,
            ConfigListSize, ConfigBeginList, GetInput, GetCaretPos, SelectCandidate,
            GetVersion, SetCaretPos, SelectCandidateOnCurrentPage, CandidateListBegin,
            CandidateListNext, CandidateListEnd, UserConfigOpen, CandidateListFromIndex,
            GetPrebuiltDataDir, GetStagingDir, CommitProto, ContextProto, StatusProto,
            GetStateLabel, DeleteCandidate, DeleteCandidateOnCurrentPage,
            GetStateLabelAbbreviated, SetInput, GetSharedDataDirS, GetUserDataDirS,
            GetPrebuiltDataDirS, GetStagingDirS, GetSyncDirS, HighlightCandidate,
            HighlightCandidateOnCurrentPage, ChangePage, GetCandidatePreview,
            FreeCandidatePreview;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeCandidate
    {
        public IntPtr Text;
        public IntPtr Comment;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RimeCandidateListIterator
    {
        public IntPtr Pointer;
        public int Index;
        public RimeCandidate Candidate;
    }

    [DllImport(RimeDll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr rime_get_api();

    private delegate void SetupDelegate(ref RimeTraits traits);
    private delegate void InitializeDelegate(ref RimeTraits traits);
    private delegate void FinalizeDelegate();
    private delegate UIntPtr CreateSessionDelegate();
    private delegate int ProcessKeyDelegate(UIntPtr session, int keycode, int mask);
    private delegate void DestroySessionDelegate(UIntPtr session);
    private delegate int CandidateListBeginDelegate(
        UIntPtr session, ref RimeCandidateListIterator iterator);
    private delegate int CandidateListNextDelegate(
        ref RimeCandidateListIterator iterator);
    private delegate void CandidateListEndDelegate(
        ref RimeCandidateListIterator iterator);

    private static T D<T>(IntPtr p) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(p);

    public static int Main(string[] args)
    {
        var input = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "decade-candidates.tsv");
        var query = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "decade-coverage-queries.txt");
        var limit = args.Length > 2 && int.TryParse(args[2], out var parsed) ? parsed : 200;
        var traits = new RimeTraits
        {
            DataSize = Marshal.SizeOf<RimeTraits>() - sizeof(int)
        };
        traits.SharedDataDir = Utf8(SharedDir);
        traits.UserDataDir = Utf8(UserDir);
        traits.DistributionName = Utf8("DecadeIME coverage probe");
        traits.DistributionCodeName = Utf8("decadeime-coverage");
        traits.DistributionVersion = Utf8("1.0");
        traits.AppName = Utf8("rime.decadeime-coverage");
        traits.MinLogLevel = 1;
        traits.LogDir = Utf8(Path.GetTempPath());
        try
        {
            var api = Marshal.PtrToStructure<RimeApi>(rime_get_api());
            D<SetupDelegate>(api.Setup)(ref traits);
            D<InitializeDelegate>(api.Initialize)(ref traits);
            var session = D<CreateSessionDelegate>(api.CreateSession)();
            if (session == UIntPtr.Zero)
                throw new InvalidOperationException("Could not create Rime session.");

            var process = D<ProcessKeyDelegate>(api.ProcessKey);
            var begin = D<CandidateListBeginDelegate>(api.CandidateListBegin);
            var next = D<CandidateListNextDelegate>(api.CandidateListNext);
            var end = D<CandidateListEndDelegate>(api.CandidateListEnd);
            var output = new StringBuilder();
            foreach (var line in File.ReadLines(query, Encoding.UTF8).Take(limit))
            {
                var pinyin = line.Trim();
                if (pinyin.Length == 0 || pinyin.StartsWith('#')) continue;
                process(session, 0xff1b, 0);
                foreach (var ch in pinyin.Where(c => !char.IsWhiteSpace(c)))
                    process(session, ch, 0);
                var iterator = new RimeCandidateListIterator();
                var candidates = new List<string>();
                if (begin(session, ref iterator) != 0)
                {
                    while (next(ref iterator) != 0)
                    {
                        var text = Marshal.PtrToStringUTF8(iterator.Candidate.Text) ?? string.Empty;
                        var comment = Marshal.PtrToStringUTF8(iterator.Candidate.Comment) ?? string.Empty;
                        candidates.Add(text + "\t" + comment);
                    }
                    end(ref iterator);
                }
                    output.AppendLine(pinyin + "\t" + string.Join("|", candidates));
                process(session, 0xff0d, 0);
            }
            File.WriteAllText(input, output.ToString(), new UTF8Encoding(false));
            D<DestroySessionDelegate>(api.DestroySession)(session);
            D<FinalizeDelegate>(api.Finalize)();
            return 0;
        }
        finally
        {
            Free(ref traits);
        }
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
