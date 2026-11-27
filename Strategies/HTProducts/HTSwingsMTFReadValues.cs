// HTSwingsMTFReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads the two values HTSwingsMTF exposes (the newest
// unbroken swing high and swing low) and prints them to the NinjaScript
// Output window. It places no orders.
//
// Requires HTSwingsMTF. Without it installed, this file stops every
// NinjaScript from compiling; remove this file if you remove HTSwingsMTF.
#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using NinjaTrader.Cbi;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.NinjaScript.Indicators;
#endregion

namespace NinjaTrader.NinjaScript.Strategies
{
	public class HTSwingsMTFReadValues : Strategy
	{
		private _HTSwingsMTF swings;
		private double[] last = new double[2];
		private bool haveValues;
		private DateTime lastTime = DateTime.MinValue;
		private SessionIterator sessions;
		private DateTime sessionEnd = DateTime.MinValue;
		private bool sessionPrinted;
		private List<string> sessionChanges = new List<string>();
		private Queue<string> historyBlocks = new Queue<string>();

		private static readonly string[] Names = { "HTSwingHigh", "HTSwingLow" };
		private static readonly string[] Meanings =
		{
			"Newest unbroken swing high",
			"Newest unbroken swing low",
		};

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTSwingsMTFReadValues";
				Description						= "Sample: reads the HTSwingsMTF swing values and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTSwingsMTF, so the printed values match
				// the indicator on a chart with its default settings.
				LeftStrength		= 48;
				RightStrength		= 4;
				SessionsToPrint		= 1;
				PrintEveryBarLive	= false;
			}
			else if (State == State.Configure)
			{
				// This sample reads each bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// The swings come from the strategy's own bars; Use MTF stays
				// off (false). UseAsStrat (true) is for use inside a strategy or
				// column.
				swings = _HTSwingsMTF(true, LeftStrength, RightStrength, false, HTSMTFPeriod.Minute, 15);

				sessions		= new SessionIterator(BarsArray[0]);
				sessionChanges	= new List<string>();
				historyBlocks	= new Queue<string>();
			}
			else if (State == State.Realtime)
			{
				// Historical data is done: print the kept sessions, then the latest
				// values with the changes of the session in progress. A session
				// that ended with the history is reported when trading resumes.
				PrintHistoryBlocks();
				if (haveValues)
					Print(BuildBlock("Latest values", true));
			}
			else if (State == State.Terminated)
			{
				// A backtest ends without going live: print the kept sessions.
				PrintHistoryBlocks();
			}
		}

		protected override void OnBarUpdate()
		{
			if (CurrentBar < 0)
				return;

			DateTime time = Time[0];

			// A new session has started once the time passes the current
			// session's end.
			if (sessionEnd == DateTime.MinValue || time > sessionEnd)
			{
				// Report the session that just ended, with the values from its
				// last bar: from history always here, once every bar at its
				// closing time is in; live, when it had no bar at its close.
				if (sessionEnd != DateTime.MinValue && haveValues && !sessionPrinted)
					ReportSession(State == State.Realtime);

				sessions.GetNextSession(time, true);
				sessionEnd		= sessions.ActualSessionEnd;
				sessionPrinted	= false;
				sessionChanges.Clear();
			}

			// Reading a value is one line, for example:
			//     double swingHigh = swings.HTSwingHigh[0];
			// and "did this bar close above the swing high that stood before
			// it" is:
			//     bool above = CurrentBar >= 1 && swings.HTSwingHigh.IsValidDataPoint(1)
			//         && swings.HTSwingHigh[1] > 0 && Close[0] > swings.HTSwingHigh[1];
			// ([0] already shows the swings after this bar: a swing this bar
			// broke is gone from it.)
			// A value with none yet is skipped and the last one is kept.
			Series<double>[] series = { swings.HTSwingHigh, swings.HTSwingLow };
			double[] now = (double[])last.Clone();
			bool any = false;
			for (int i = 0; i < 2; i++)
			{
				if (!series[i].IsValidDataPoint(0))
					continue;
				now[i]	= series[i][0];
				any		= true;
			}

			if (any)
			{
				if (now[0] != last[0])
					NoteChange(time, "Swing high", now[0]);
				if (now[1] != last[1])
					NoteChange(time, "Swing low", now[1]);

				last		= now;
				haveValues	= true;
			}
			lastTime = time;

			// Live, report a completed session at its close.
			if (State == State.Realtime && !sessionPrinted && haveValues && time >= sessionEnd)
				ReportSession(true);
			else if (PrintEveryBarLive && State == State.Realtime && haveValues)
				Print(BuildBlock("Live", false));
		}

		// A new swing, or the one before it again after the newest one broke.
		private void NoteChange(DateTime time, string side, double price)
		{
			string text = price == 0
				? string.Format("{0:yyyy-MM-dd HH:mm}  {1}  none unbroken", time, side)
				: string.Format("{0:yyyy-MM-dd HH:mm}  {1}  {2}", time, side, Instrument.MasterInstrument.FormatPrice(price));

			if (State == State.Realtime)
				Print("HTSwingsMTF  " + Instrument.FullName + "  Swing change  " + text);
			else
				sessionChanges.Add(text);
		}

		// A completed session. Live, it prints at once. Before that, only the
		// last "Sessions to print from history" sessions are kept, and they
		// print in order when the history is done.
		private void ReportSession(bool live)
		{
			sessionPrinted = true;
			if (live)
			{
				Print(BuildBlock("Session complete", false));
				return;
			}
			if (SessionsToPrint <= 0)
				return;
			historyBlocks.Enqueue(BuildBlock("Session complete", true));
			while (historyBlocks.Count > SessionsToPrint)
				historyBlocks.Dequeue();
		}

		private void PrintHistoryBlocks()
		{
			while (historyBlocks.Count > 0)
				Print(historyBlocks.Dequeue());
		}

		private string BuildBlock(string heading, bool withChanges)
		{
			StringBuilder sb = new StringBuilder();
			sb.AppendLine(string.Format("HTSwingsMTF  {0}  {1}  {2}, {3}  (last bar {4})",
				Instrument.FullName, heading, LeftStrength, RightStrength, lastTime.ToString("yyyy-MM-dd HH:mm")));

			if (withChanges)
			{
				sb.AppendLine("  Swing changes this session");
				if (sessionChanges.Count == 0)
					sb.AppendLine("    none");
				foreach (string change in sessionChanges)
					sb.AppendLine("    " + change);
			}

			sb.AppendLine("  Values");
			for (int i = 0; i < 2; i++)
			{
				// 0 means no unbroken swing of that kind: none has formed yet,
				// or every one has been broken. Never a price.
				string value = last[i] == 0 ? "0 (none)" : Instrument.MasterInstrument.FormatPrice(last[i]);
				sb.AppendLine(string.Format("    {0,-11} {1,14}   {2}", Names[i], value, Meanings[i]));
			}
			return sb.ToString();
		}

		#region Properties

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Left", GroupName = "HTSwingsMTF settings", Order = 1)]
		public int LeftStrength { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Right", GroupName = "HTSwingsMTF settings", Order = 2)]
		public int RightStrength { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every bar (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryBarLive { get; set; }

		#endregion
	}
}
