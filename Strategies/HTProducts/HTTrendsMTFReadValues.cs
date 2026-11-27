// HTTrendsMTFReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads the four values HTTrendsMTF exposes (the newest
// unbroken swing high and low, and the upper and lower trend lines nearest
// to price) and prints them to the NinjaScript Output window. It places no
// orders.
//
// Requires HTTrendsMTF. Without it installed, this file stops every
// NinjaScript from compiling; remove this file if you remove HTTrendsMTF.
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
	public class HTTrendsMTFReadValues : Strategy
	{
		private _HTTrendsMTF trends;
		private double[] last = new double[4];
		private bool haveValues;
		private DateTime lastTime = DateTime.MinValue;
		private SessionIterator sessions;
		private DateTime sessionEnd = DateTime.MinValue;
		private bool sessionPrinted;
		private List<string> sessionChanges = new List<string>();
		private Queue<string> historyBlocks = new Queue<string>();

		private static readonly string[] Names = { "SwingHighLast", "SwingLowLast", "TrendHighLast", "TrendLowLast" };
		private static readonly string[] Meanings =
		{
			"Newest unbroken swing high",
			"Newest unbroken swing low",
			"Upper trend line nearest to price, at the next bar",
			"Lower trend line nearest to price, at the next bar",
		};

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTTrendsMTFReadValues";
				Description						= "Sample: reads the HTTrendsMTF swing and trend values and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTTrendsMTF, so the printed values match
				// the indicator on a chart with its default settings.
				LeftStrength		= 48;
				RightStrength		= 4;
				BreakOnClose		= false;
				CalculateBroken		= true;
				TrendDaysBack		= 3;
				TrendBarsBack		= 1000;
				UseBarsBack			= false;
				TrendLinesDisplayed	= 10;
				CounterTrends		= true;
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
				// The swings and trends come from the strategy's own bars; Use MTF
				// stays off (false). UseAsStrat (true) is for use inside a
				// strategy or column.
				trends = _HTTrendsMTF(true, LeftStrength, RightStrength, false, HTTMTFPeriod.Minute, 15);

				// These settings are not part of the call above; set them on the
				// indicator right after it is created.
				trends.IsBreakOnClose		= BreakOnClose;
				trends.CalculateBroken		= CalculateBroken;
				trends.TrendLinesDaysBack	= TrendDaysBack;
				trends.TrendLinesBarsBack	= TrendBarsBack;
				trends.IsUseBarsVsDays		= UseBarsBack;
				trends.TrendLinesDisplayed	= TrendLinesDisplayed;
				trends.IsShowTrendsAB		= CounterTrends;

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
			//     double swingHigh = trends.SwingHighLast[0];
			// and "did this bar close above the upper trend line" is:
			//     bool above = CurrentBar >= 1 && trends.TrendHighLast.IsValidDataPoint(1)
			//         && trends.TrendHighLast[1] > 0 && Close[0] > trends.TrendHighLast[1];
			// ([1] is the line where it stood for this bar: each value is the
			// line's price at the bar after the one it was read on.)
			// A value with none yet is skipped and the last one is kept.
			Series<double>[] series = { trends.SwingHighLast, trends.SwingLowLast, trends.TrendHighLast, trends.TrendLowLast };
			double[] now = (double[])last.Clone();
			bool any = false;
			for (int i = 0; i < 4; i++)
			{
				if (!series[i].IsValidDataPoint(0))
					continue;
				now[i]	= series[i][0];
				any		= true;
			}

			if (any)
			{
				// The swings change only when a swing forms or breaks; the trend
				// values move every bar with the lines, so only swings are listed.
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
				Print("HTTrendsMTF  " + Instrument.FullName + "  Swing change  " + text);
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
			sb.AppendLine(string.Format("HTTrendsMTF  {0}  {1}  {2}, {3}  (last bar {4})",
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
			for (int i = 0; i < 4; i++)
			{
				// 0 means none: no unbroken swing, or no active trend line of
				// that kind. Never a price.
				string value = last[i] == 0 ? "0 (none)" : Instrument.MasterInstrument.FormatPrice(last[i]);
				sb.AppendLine(string.Format("    {0,-13} {1,14}   {2}", Names[i], value, Meanings[i]));
			}
			return sb.ToString();
		}

		#region Properties

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Left", GroupName = "HTTrendsMTF settings", Order = 1)]
		public int LeftStrength { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Right", GroupName = "HTTrendsMTF settings", Order = 2)]
		public int RightStrength { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Break On Close", GroupName = "HTTrendsMTF settings", Order = 3)]
		public bool BreakOnClose { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Calculate Broken", GroupName = "HTTrendsMTF settings", Order = 4)]
		public bool CalculateBroken { get; set; }

		[NinjaScriptProperty]
		[Range(0, int.MaxValue)]
		[Display(Name = "Trend DaysBack", GroupName = "HTTrendsMTF settings", Order = 5)]
		public int TrendDaysBack { get; set; }

		[NinjaScriptProperty]
		[Range(0, int.MaxValue)]
		[Display(Name = "Trend BarsBack", GroupName = "HTTrendsMTF settings", Order = 6)]
		public int TrendBarsBack { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "BarsBack Vs DaysBack", GroupName = "HTTrendsMTF settings", Order = 7)]
		public bool UseBarsBack { get; set; }

		[NinjaScriptProperty]
		[Range(0, int.MaxValue)]
		[Display(Name = "Trend Lines Displayed", GroupName = "HTTrendsMTF settings", Order = 8)]
		public int TrendLinesDisplayed { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Display CounterTrends", GroupName = "HTTrendsMTF settings", Order = 9)]
		public bool CounterTrends { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every bar (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryBarLive { get; set; }

		#endregion
	}
}
