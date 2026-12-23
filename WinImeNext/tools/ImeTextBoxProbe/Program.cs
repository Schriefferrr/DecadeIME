using System.Runtime.InteropServices;
using System.Text;

static class Program
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(
        uint count,
        [In] Input[] inputs,
        int size);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool enable);

    [DllImport("user32.dll")]
    private static extern bool SwitchToThisWindow(IntPtr window, bool altTab);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var output = args.Length > 0
            ? args[0]
            : Path.Combine(Path.GetTempPath(), "decade-ime-textbox-probe.txt");
        var form = new Form
        {
            Text = "DecadeIME IME TextBox Probe",
            Width = 520,
            Height = 180,
            StartPosition = FormStartPosition.CenterScreen,
            TopMost = true
        };
        var box = new TextBox
        {
            Multiline = true,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 18)
        };
        form.Controls.Add(box);
        form.Shown += async (_, _) =>
        {
            var activated = false;
            for (var attempt = 0; attempt < 20 && !activated; attempt++)
            {
                var foreground = GetForegroundWindow();
                var foregroundThread = GetWindowThreadProcessId(foreground, out _);
                var currentThread = GetCurrentThreadId();
                _ = AttachThreadInput(currentThread, foregroundThread, true);
                SwitchToThisWindow(form.Handle, true);
                _ = BringWindowToTop(form.Handle);
                _ = SetForegroundWindow(form.Handle);
                _ = SetFocus(box.Handle);
                form.Activate();
                box.Focus();
                _ = AttachThreadInput(currentThread, foregroundThread, false);
                await Task.Delay(250);
                activated = GetForegroundWindow() == form.Handle;
            }
            await Task.Delay(5000);
            var activeWindow = GetForegroundWindow();
            _ = GetWindowThreadProcessId(activeWindow, out var foregroundProcess);
            await File.WriteAllTextAsync(
                output + ".status",
                $"inputSize={Marshal.SizeOf<Input>()}\n" +
                $"activated={activated}\n" +
                $"foreground={foregroundProcess == Environment.ProcessId}\n");
            if (!activated) return;
            SendText(args.Length > 1 ? args[1] : "nihao");
            await Task.Delay(500);
            if (args.Contains("--second-candidate", StringComparer.Ordinal))
            {
                SendChord(0x11, 0x27);
                await Task.Delay(250);
            }
            var commitKey = args.Contains("--commit-up", StringComparer.Ordinal)
                ? (ushort)0x26
                : (ushort)0x20;
            SendChord(0x11, commitKey);
            await Task.Delay(2000);
            await File.WriteAllTextAsync(output, box.Text, new UTF8Encoding(false));
            form.Close();
        };
        Application.Run(form);
    }

    private static void SendText(string text)
    {
        var events = new List<(ushort Key, bool Up)>();
        foreach (var ch in text)
        {
            var key = (ushort)char.ToUpperInvariant(ch);
            events.Add((key, false));
            events.Add((key, true));
        }
        SendBatch(events.ToArray());
    }

    private static void SendBatch(params (ushort Key, bool Up)[] events)
    {
        var inputs = events.Select(item => new Input
        {
            Type = 1,
            Union = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = item.Key,
                    Flags = item.Up ? 2u : 0u
                }
            }
        }).ToArray();
        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        if (sent != inputs.Length)
            throw new InvalidOperationException(
                $"SendInput sent {sent}/{inputs.Length}; error={Marshal.GetLastWin32Error()}.");
    }

    private static void SendChord(ushort modifier, ushort key)
    {
        SendBatch(
            (modifier, false),
            (key, false),
            (key, true),
            (modifier, true));
    }
}
