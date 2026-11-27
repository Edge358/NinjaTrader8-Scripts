// HTOBSMisc by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// OBS hotkey helper used by HTOBSRecordingExample.
// Sends the OBS hotkeys a calling script asks for, one or several per call. It places no orders
// and decides nothing on its own.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace NinjaTrader.NinjaScript.AddOns
{
    public class HTOBSMisc : AddOnBase
    {
        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "HTOBSMisc";
                Description = "Sends OBS hotkeys for other scripts, such as HTOBSRecordingExample.";
            }
        }

        // A named semaphore also covers older custom assemblies retained after a recompile.
        // Unlike a Mutex, the lease can be released by a different cleanup thread.
        public static IDisposable TryAcquireController()
        {
            var semaphore = new Semaphore(1, 1, "Local\\HTOBSRecordingExample-" + Process.GetCurrentProcess().Id);
            if (!semaphore.WaitOne(0)) { semaphore.Dispose(); return null; }
            return new ControllerLease(semaphore);
        }

        private sealed class ControllerLease : IDisposable
        {
            private Semaphore semaphore;
            public ControllerLease(Semaphore value) { semaphore = value; }
            public void Dispose()
            {
                Semaphore value = Interlocked.Exchange(ref semaphore, null);
                if (value == null) return;
                try { value.Release(); } finally { value.Dispose(); }
            }
        }

        // Deliberately accept a single modified letter/digit/function key, not arbitrary typing.
        // Settings use familiar names such as Ctrl+Shift+P, rather than SendKeys escape syntax.
        public static string ToSendKeys(string combination)
        {
            if (string.IsNullOrWhiteSpace(combination)) throw new ArgumentException("A hotkey is required.");
            string[] parts = combination.Trim().ToUpperInvariant().Split('+');
            bool ctrl = false, alt = false, shift = false;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                string part = parts[i].Trim();
                if (part == "CTRL" && !ctrl) ctrl = true;
                else if (part == "ALT" && !alt) alt = true;
                else if (part == "SHIFT" && !shift) shift = true;
                else throw new ArgumentException("Use Ctrl, Alt and Shift once each, followed by one key.");
            }
            if (!ctrl && !alt) throw new ArgumentException("Use Ctrl or Alt in the hotkey.");
            string key = parts[parts.Length - 1].Trim();
            int function;
            if (key.Length == 1 && ((key[0] >= 'A' && key[0] <= 'Z') || (key[0] >= '0' && key[0] <= '9')))
                key = key.ToLowerInvariant();
            // Windows' key sender (SendKeys) knows F1 through F16 only.
            else if (key.StartsWith("F") && int.TryParse(key.Substring(1), out function) && function >= 1 && function <= 16)
                key = "{F" + function + "}";
            else throw new ArgumentException("Use a letter, digit, or F1 through F16.");
            return (ctrl ? "^" : "") + (alt ? "%" : "") + (shift ? "+" : "") + key;
        }

        public static bool TrySendHotkey(string combination, Func<bool> stillWanted, out string error)
        {
            return SendHotkeys(DesktopFactory(), new[] { combination }, stillWanted, out error);
        }

        // Sends several hotkeys in order while OBS has focus once, for example a marker hotkey
        // followed by Unpause Recording. Every hotkey is checked before OBS is touched, so one
        // mistyped entry sends nothing.
        public static bool TrySendHotkeys(IEnumerable<string> combinations, Func<bool> stillWanted, out string error)
        {
            return SendHotkeys(DesktopFactory(), combinations, stillWanted, out error);
        }

        internal static Func<IHTOBSDesktop> DesktopFactory = () => new HTOBSWindowsDesktop();

        internal static bool SendHotkey(IHTOBSDesktop desktop, string combination, Func<bool> stillWanted, out string error)
        {
            return SendHotkeys(desktop, new[] { combination }, stillWanted, out error);
        }

        // The test seam runs the actual focus/cleanup sequence without touching real windows.
        internal static bool SendHotkeys(IHTOBSDesktop desktop, IEnumerable<string> combinations, Func<bool> stillWanted, out string error)
        {
            error = null;
            IntPtr previous = IntPtr.Zero, obs = IntPtr.Zero;
            bool activated = false;
            int sent = 0, total = 0;
            try
            {
                if (combinations == null) throw new ArgumentException("A hotkey is required.");
                List<string> keys = combinations.Select(ToSendKeys).ToList();
                total = keys.Count;
                if (total == 0) throw new ArgumentException("A hotkey is required.");
                if (!stillWanted()) return false;
                obs = desktop.FindOBS();
                if (obs == IntPtr.Zero) { error = "Open one OBS window before enabling recording control."; return false; }
                previous = desktop.Foreground;
                if (!desktop.Activate(obs)) { error = "Windows did not allow OBS to receive the hotkey."; return false; }
                activated = true;
                for (int i = 0; i < total; i++)
                {
                    // The first wait lets OBS take focus; later ones give OBS time to act on the previous hotkey.
                    desktop.Wait(i == 0 ? 50 : 250);
                    // Account events may have canceled a delayed pause while focus was changing.
                    if (!stillWanted())
                    {
                        if (sent > 0) error = "Command canceled after " + sent + " of " + total + " hotkeys.";
                        return false;
                    }
                    if (desktop.Foreground != obs)
                    {
                        error = sent == 0 ? "Focus moved away from OBS; hotkey canceled."
                            : "Focus moved away from OBS after " + sent + " of " + total + " hotkeys; the rest were canceled.";
                        return false;
                    }
                    desktop.Send(keys[i]);
                    sent++;
                }
                desktop.Wait(50);
                // Success means sent, not that OBS acknowledged a recording-state change.
                return true;
            }
            catch (Exception ex)
            {
                error = "OBS hotkey failed: " + ex.Message;
                if (sent > 0) error += " (" + sent + " of " + total + " hotkeys were sent.)";
                return false;
            }
            finally
            {
                // Restore only while OBS still owns focus. Never pull the user out of another window.
                if (activated && previous != IntPtr.Zero && previous != obs)
                {
                    try { if (desktop.Foreground == obs) desktop.Activate(previous); }
                    catch { /* Best-effort restoration must not hide the original error. */ }
                }
            }
        }
    }

    internal interface IHTOBSDesktop
    {
        IntPtr FindOBS();
        IntPtr Foreground { get; }
        bool Activate(IntPtr window);
        void Wait(int milliseconds);
        void Send(string keys);
    }

    internal sealed class HTOBSWindowsDesktop : IHTOBSDesktop
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        public IntPtr Foreground { get { return GetForegroundWindow(); } }
        public bool Activate(IntPtr window) { return SetForegroundWindow(window); }
        public void Wait(int milliseconds) { Thread.Sleep(milliseconds); }
        public void Send(string keys) { System.Windows.Forms.SendKeys.SendWait(keys); }
        public IntPtr FindOBS()
        {
            Process[] processes = Process.GetProcessesByName("obs64");
            try
            {
                // Choosing arbitrarily between two recorders could affect the wrong recording.
                return processes.Length == 1 ? processes[0].MainWindowHandle : IntPtr.Zero;
            }
            finally { foreach (Process process in processes) process.Dispose(); }
        }
    }

    public enum HTOBSCommand { None, Resume, Pause }

    // No NinjaTrader or OBS calls here: this is the position/tail policy used by the indicator.
    // The caller serializes access. Time is elapsed milliseconds from a monotonic Stopwatch.
    public sealed class HTOBSRecordingState
    {
        private readonly string instrument;
        private readonly long delay;
        private readonly Dictionary<object, bool?> positions = new Dictionary<object, bool?>();
        private bool activeCycle;
        private bool? lastSent;
        private long? flatSince;
        public long Revision { get; private set; }

        public HTOBSRecordingState(string instrumentName, int pauseDelaySeconds)
        {
            if (string.IsNullOrWhiteSpace(instrumentName)) throw new ArgumentException("Instrument is required.");
            if (pauseDelaySeconds < 1 || pauseDelaySeconds > 300) throw new ArgumentOutOfRangeException("pauseDelaySeconds");
            instrument = instrumentName;
            delay = pauseDelaySeconds * 1000L;
        }

        public bool Matches(string name) { return string.Equals(name, instrument, StringComparison.OrdinalIgnoreCase); }

        public void Observe(object account, string instrumentName, bool? open, long now)
        {
            if (!Matches(instrumentName)) return;
            if (account == null) throw new ArgumentNullException("account");
            bool? previous;
            if (positions.TryGetValue(account, out previous) && previous == open) return;
            positions[account] = open;
            Revision++;
            if (open == true) activeCycle = true;
            if (positions.Values.Any(p => p != false)) flatSince = null;
            else if (activeCycle && flatSince == null) flatSince = now;
        }

        public HTOBSCommand Desired(long now)
        {
            if (!activeCycle) return HTOBSCommand.None;
            bool shouldPause = flatSince.HasValue && now - flatSince.Value >= delay;
            if (shouldPause) return lastSent == false ? HTOBSCommand.None : HTOBSCommand.Pause;
            return lastSent == true ? HTOBSCommand.None : HTOBSCommand.Resume;
        }

        public bool IsCurrent(HTOBSCommand command, long revision, long now)
        {
            return revision == Revision && Desired(now) == command;
        }

        public void Sent(HTOBSCommand command, long revision)
        {
            if (command == HTOBSCommand.None) return;
            lastSent = command == HTOBSCommand.Resume;
            // An event arriving during SendKeys must still cause a corrective Resume next time.
            if (command == HTOBSCommand.Pause && revision == Revision && positions.Values.All(p => p == false)) activeCycle = false;
        }
    }
}
