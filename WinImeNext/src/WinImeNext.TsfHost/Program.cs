using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WinImeNext.TsfHost;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var seconds = 15;
        var output = Path.Combine(Path.GetTempPath(), "WinImeNext-host-" + Process.GetCurrentProcess().Id + ".jsonl");
        var activateProfile = false;
        var launchNotepad = false;
        var setDefaultProfile = false;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--seconds" && i + 1 < args.Length)
            {
                if (!int.TryParse(args[++i], out seconds) || seconds < 1 || seconds > 3600) return Usage();
            }
            else if (args[i] == "--output" && i + 1 < args.Length)
            {
                output = Path.GetFullPath(args[++i]);
            }
            else if (args[i] == "--activate-profile")
            {
                activateProfile = true;
            }
            else if (args[i] == "--launch-notepad")
            {
                launchNotepad = true;
            }
            else if (args[i] == "--set-default-profile")
            {
                setDefaultProfile = true;
            }
            else return Usage();
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ProfileActivationLease? activation = null;
        if (activateProfile)
        {
            activation = ProfileActivationLease.Prepare(output, setDefaultProfile);
            if (activation == null) return 1;
        }

        using var form = new HostForm(seconds, output, activation, launchNotepad);
        Application.Run(form);
        return 0;
    }

    private static int Usage()
    {
        MessageBox.Show("Usage: WinImeNext.TsfHost.exe [--seconds 1..3600] [--output path.jsonl] [--activate-profile] [--set-default-profile] [--launch-notepad]",
            "WinImeNext TSF test host", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return 2;
    }
}

internal sealed class HostForm : Form
{
    private readonly Timer _timer;
    private readonly string _output;
    private readonly TextBox _textBox;
    private readonly ProfileActivationLease? _activation;
    private readonly bool _launchNotepad;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private bool _closedLogged;

    public HostForm(int seconds, string output, ProfileActivationLease? activation, bool launchNotepad)
    {
        _output = output;
        _activation = activation;
        _launchNotepad = launchNotepad;
        Text = "WinImeNext standard Edit test host - PID " + Process.GetCurrentProcess().Id;
        Width = 760;
        Height = 360;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new System.Drawing.Size(520, 220);

        _textBox = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            Dock = DockStyle.Fill,
            Name = "StandardEdit"
        };
        Controls.Add(_textBox);
        _timer = new Timer { Interval = seconds * 1000 };
        _timer.Tick += (_, __) => Close();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _activation?.Activate();
        if (_launchNotepad)
        {
            try
            {
                Process.Start(new ProcessStartInfo("C:\\Windows\\System32\\notepad.exe")
                {
                    UseShellExecute = true
                });
                Write("Host.NotepadLaunched", new { });
            }
            catch (Exception ex)
            {
                Write("Host.NotepadLaunchFailed", new { error = ex.GetType().Name, message = ex.Message });
            }
        }
        BeginInvoke(new Action(() =>
        {
            _textBox.Focus();
            _activation?.AssociateEdit(_textBox.Handle);
            Write("HostFocused", new
            {
                processId = Process.GetCurrentProcess().Id,
                threadId = Environment.CurrentManagedThreadId,
                processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
                windowHandle = Handle.ToInt64(),
                editHandle = _textBox.Handle.ToInt64(),
                productModuleLoaded = ProductModuleLoaded()
            });
        }));
        Write("HostShown", new
        {
            processId = Process.GetCurrentProcess().Id,
            threadId = Environment.CurrentManagedThreadId,
            processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            windowHandle = Handle.ToInt64(),
            windowClassName = GetClassName(Handle),
            editHandle = _textBox.Handle.ToInt64(),
            editClassName = GetClassName(_textBox.Handle),
            textLength = _textBox.TextLength
        });
        _timer.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel && !_closedLogged)
        {
            _closedLogged = true;
            Write("HostClosed", new
            {
                processId = Process.GetCurrentProcess().Id,
                threadId = Environment.CurrentManagedThreadId,
                processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
                elapsedMilliseconds = _clock.ElapsedMilliseconds,
                textLength = _textBox.TextLength,
                productModuleLoaded = ProductModuleLoaded()
            });
        }
        _activation?.Dispose();
    }

    private static bool ProductModuleLoaded()
    {
        foreach (ProcessModule module in Process.GetCurrentProcess().Modules)
        {
            if (string.Equals(module.ModuleName, "WinImeNext.Tsf.dll", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private void Write(string name, object fields)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_output)!);
        var json = new JavaScriptSerializer().Serialize(new
        {
            timestamp = DateTimeOffset.UtcNow.ToString("O"),
            processId = Process.GetCurrentProcess().Id,
            eventName = name,
            fields
        });
        File.AppendAllText(_output, json + Environment.NewLine, new UTF8Encoding(false));
    }

    private static string GetClassName(IntPtr handle)
    {
        var buffer = new StringBuilder(256);
        return GetClassNameW(handle, buffer, buffer.Capacity) == 0 ? string.Empty : buffer.ToString();
    }

    [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetClassNameW(IntPtr hWnd, StringBuilder className, int maxCount);
}

