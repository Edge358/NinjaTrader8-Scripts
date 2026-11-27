// HTOBSRecordingExample by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// One recording controller, one exact input instrument, every connected account.
// OBS recording start/stop and scene selection remain manual.
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Threading;
using NinjaTrader.Cbi;
using NinjaTrader.NinjaScript.AddOns;

namespace NinjaTrader.NinjaScript.Indicators
{
    public class HTOBSRecordingExample : Indicator
    {
        private readonly object gate = new object();
        private readonly Dictionary<Account, long> versions = new Dictionary<Account, long>();
        private readonly HashSet<Account> knownAccounts = new HashSet<Account>();
        private readonly Stopwatch clock = new Stopwatch();
        private HTOBSRecordingState recorder;
        private Dispatcher dispatcher;
        private DispatcherTimer timer;
        private IDisposable lease;
        private volatile bool stopped;
        private string watchedInstrument;
        private string lastError;
        private long retryAfter;
        private bool sending;

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "HTOBSRecordingExample";
                Description = "Resume OBS for the input instrument on any account; pause after all matching positions are flat.";
                IsOverlay = true;
                IsSuspendedWhileInactive = false;
                Calculate = Calculate.OnEachTick;
                EnableRecordingControl = false;
                PauseDelaySeconds = 30;
                ResumeHotkey = "Ctrl+Shift+P";
                PauseHotkey = "Alt+Shift+P";
            }
            else if (State == State.Realtime && ChartControl != null)
            {
                // Bars follows this indicator's selected Input series, including a secondary MNQ series.
                watchedInstrument = Bars.Instrument.FullName;
                dispatcher = ChartControl.Dispatcher;
                dispatcher.BeginInvoke(new Action(Start));
            }
            else if (State == State.Terminated)
            {
                stopped = true;
                // No hotkey on removal. In particular, never pause an unrelated manual recording.
                if (dispatcher != null && !dispatcher.HasShutdownStarted)
                    dispatcher.BeginInvoke(new Action(Stop));
                else Stop();
            }
        }

        protected override void OnBarUpdate() { }

        private void Start()
        {
            if (stopped || !EnableRecordingControl || timer != null) return;
            try
            {
                string resume = HTOBSMisc.ToSendKeys(ResumeHotkey);
                if (resume == HTOBSMisc.ToSendKeys(PauseHotkey)) throw new ArgumentException("Pause and resume must use different hotkeys.");
                lease = HTOBSMisc.TryAcquireController();
                if (lease == null) throw new InvalidOperationException("Another HTOBSRecordingExample already controls OBS. Enable only one instance.");
                recorder = new HTOBSRecordingState(watchedInstrument, PauseDelaySeconds);
                clock.Start();
                timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher);
                timer.Interval = TimeSpan.FromMilliseconds(250);
                timer.Tick += OnTimer;
                timer.Start();
                Print("HTOBSRecordingExample: watching " + watchedInstrument + " on all connected accounts. Start and pause OBS manually first.");
                OnTimer(null, EventArgs.Empty);
            }
            catch (Exception ex) { Print("HTOBSRecordingExample: " + ex.Message); Stop(); }
        }

        private void OnTimer(object sender, EventArgs e)
        {
            if (stopped || sending) return;
            sending = true;
            try
            {
                RefreshAccounts();
                HTOBSCommand command;
                long revision;
                lock (gate) { command = recorder.Desired(clock.ElapsedMilliseconds); revision = recorder.Revision; }
                if (command == HTOBSCommand.None || clock.ElapsedMilliseconds < retryAfter) return;
                string error;
                bool sent = HTOBSMisc.TrySendHotkey(command == HTOBSCommand.Resume ? ResumeHotkey : PauseHotkey,
                    () =>
                    {
                        if (stopped) return false;
                        // Recheck positions/connections after the focus delay, before sending a pause.
                        RefreshAccounts();
                        lock (gate) return !stopped && recorder.IsCurrent(command, revision, clock.ElapsedMilliseconds);
                    }, out error);
                if (sent)
                {
                    lock (gate) recorder.Sent(command, revision);
                    lastError = null;
                    retryAfter = 0;
                    Print("HTOBSRecordingExample: " + command + " hotkey sent for " + watchedInstrument + ".");
                }
                else if (error != null)
                {
                    retryAfter = clock.ElapsedMilliseconds + 2000;
                    if (error != lastError) Print("HTOBSRecordingExample: " + error);
                    lastError = error;
                }
            }
            catch (Exception ex)
            {
                // Unknown state must never turn into an all-flat decision.
                lock (gate)
                    foreach (Account account in knownAccounts)
                        recorder.Observe(account, watchedInstrument, null, clock.ElapsedMilliseconds);
                if (lastError != ex.Message) Print("HTOBSRecordingExample: account state unavailable: " + ex.Message);
                lastError = ex.Message;
            }
            finally { sending = false; if (stopped) ReleaseLease(); }
        }

        private static bool Connected(Account account)
        {
            return account != null && account.Connection != null && account.Connection.Status == ConnectionStatus.Connected;
        }

        private void RefreshAccounts()
        {
            Account[] all;
            lock (Account.All) all = Account.All.ToArray();
            foreach (Account account in all)
            {
                // Subscribe even before connection so a brief first trade is not lost between polls.
                bool add;
                lock (gate)
                {
                    add = !versions.ContainsKey(account);
                    if (add)
                    {
                        versions.Add(account, 0);
                    }
                }
                if (add) account.PositionUpdate += OnAccountPosition;
            }

            Account[] watched;
            lock (gate) watched = versions.Keys.ToArray();
            foreach (Account account in watched)
            {
                long version;
                bool connected = all.Contains(account) && Connected(account);
                lock (gate)
                {
                    // Dormant accounts never observed connected must not prevent an all-flat pause.
                    if (!connected && !knownAccounts.Contains(account)) continue;
                    if (connected) knownAccounts.Add(account);
                    version = versions[account];
                }
                bool? open = null;
                if (connected)
                {
                    lock (account.Positions)
                        open = account.Positions.Any(p => p.Instrument != null && recorder.Matches(p.Instrument.FullName)
                            && p.MarketPosition != MarketPosition.Flat && p.Quantity != 0);
                    if (!Connected(account)) open = null;
                }
                lock (gate)
                {
                    // Never overwrite an event that arrived while the position snapshot was read.
                    if (versions[account] == version)
                        recorder.Observe(account, watchedInstrument, open, clock.ElapsedMilliseconds);
                }
            }
        }

        // Account events run inside NinjaTrader's own order and position processing, so this
        // handler must never throw: an exception there can disrupt NinjaTrader's work.
        private void OnAccountPosition(object sender, PositionEventArgs e)
        {
            try
            {
                if (stopped || e.Position == null || e.Position.Instrument == null) return;
                Account account = sender as Account;
                if (account == null) account = e.Position.Account;
                if (account == null) return;
                string instrument = e.Position.Instrument.FullName;
                bool? open = Connected(account) ? (bool?)(e.MarketPosition != MarketPosition.Flat && e.Quantity != 0) : null;
                lock (gate)
                {
                    if (stopped || !versions.ContainsKey(account) || !recorder.Matches(instrument)) return;
                    if (!open.HasValue && !knownAccounts.Contains(account)) return;
                    if (open.HasValue) knownAccounts.Add(account);
                    versions[account]++;
                    // Account events see manual, ATM and strategy trades, regardless of the order-entry chart.
                    recorder.Observe(account, instrument, open, clock.ElapsedMilliseconds);
                }
            }
            catch (Exception ex)
            {
                Print("HTOBSRecordingExample: a position update was skipped: " + ex.Message);
            }
        }

        private void Stop()
        {
            stopped = true;
            if (timer != null) { timer.Stop(); timer.Tick -= OnTimer; timer = null; }
            Account[] watched;
            lock (gate) { watched = versions.Keys.ToArray(); versions.Clear(); knownAccounts.Clear(); }
            foreach (Account account in watched) account.PositionUpdate -= OnAccountPosition;
            // Hold ownership until an in-flight command has completed or been canceled.
            if (!sending) ReleaseLease();
            clock.Stop();
        }

        private void ReleaseLease()
        {
            IDisposable owned = Interlocked.Exchange(ref lease, null);
            if (owned != null) owned.Dispose();
        }

        [Display(Name="Enable recording control", Order=0, GroupName="OBS")]
        public bool EnableRecordingControl { get; set; }

        [Range(1, 300)]
        [Display(Name="Pause delay seconds", Order=1, GroupName="OBS")]
        public int PauseDelaySeconds { get; set; }

        [Display(Name="Resume hotkey", Order=2, GroupName="OBS")]
        public string ResumeHotkey { get; set; }

        [Display(Name="Pause hotkey", Order=3, GroupName="OBS")]
        public string PauseHotkey { get; set; }
    }
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTOBSRecordingExample[] cacheHTOBSRecordingExample;
		public HTOBSRecordingExample HTOBSRecordingExample()
		{
			return HTOBSRecordingExample(Input);
		}

		public HTOBSRecordingExample HTOBSRecordingExample(ISeries<double> input)
		{
			if (cacheHTOBSRecordingExample != null)
				for (int idx = 0; idx < cacheHTOBSRecordingExample.Length; idx++)
					if (cacheHTOBSRecordingExample[idx] != null &&  cacheHTOBSRecordingExample[idx].EqualsInput(input))
						return cacheHTOBSRecordingExample[idx];
			return CacheIndicator<HTOBSRecordingExample>(new HTOBSRecordingExample(), input, ref cacheHTOBSRecordingExample);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTOBSRecordingExample HTOBSRecordingExample()
		{
			return indicator.HTOBSRecordingExample(Input);
		}

		public Indicators.HTOBSRecordingExample HTOBSRecordingExample(ISeries<double> input )
		{
			return indicator.HTOBSRecordingExample(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTOBSRecordingExample HTOBSRecordingExample()
		{
			return indicator.HTOBSRecordingExample(Input);
		}

		public Indicators.HTOBSRecordingExample HTOBSRecordingExample(ISeries<double> input )
		{
			return indicator.HTOBSRecordingExample(input);
		}
	}
}

#endregion
