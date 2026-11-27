// HTSupplyDemandMTFReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads the four values HTSupplyDemandMTF exposes (the
// newest unbroken supply and demand zones) and prints them to the
// NinjaScript Output window. It places no orders.
//
// Requires HTSupplyDemandMTF. Without it installed, this file stops every
// NinjaScript from compiling; remove this file if you remove HTSupplyDemandMTF.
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
	public class HTSupplyDemandMTFReadValues : Strategy
	{
		// The higher time frame used when "Use MTF" is on. A strategy cannot
		// change the series it adds from a setting, so it is fixed here. To use
		// another, change these two lines; both the series this strategy adds
		// and the indicator follow them. The indicator's default is 15 Minute.
		private const HTSDMTFPeriod	MtfPeriodType	= HTSDMTFPeriod.Minute;
		private const int			MtfPeriodValue	= 15;

		private _HTSupplyDemandMTF sd;
		private double[] last = new double[4];
		private bool haveValues;
		private DateTime lastTime = DateTime.MinValue;
		private SessionIterator sessions;
		private DateTime sessionEnd = DateTime.MinValue;
		private bool sessionPrinted;
		private List<string> sessionChanges = new List<string>();
		private Queue<string> historyBlocks = new Queue<string>();

		private static readonly string[] Names = { "SupplyHigh", "SupplyLow", "DemandHigh", "DemandLow" };
		private static readonly string[] Meanings =
		{
			"Top of the newest unbroken supply zone",
			"Bottom of the newest unbroken supply zone",
			"Top of the newest unbroken demand zone",
			"Bottom of the newest unbroken demand zone",
		};

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTSupplyDemandMTFReadValues";
				Description						= "Sample: reads the HTSupplyDemandMTF zone values and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTSupplyDemandMTF, so the printed values
				// match the indicator on a chart with its default settings.
				LeftStrength		= 48;
				RightStrength		= 4;
				RegionType			= HTSDMTFStyle.Wick;
				UseMTF				= false;
				ZoneTickSize		= 5;
				SessionsToPrint		= 1;
				PrintEveryBarLive	= false;
			}
			else if (State == State.Configure)
			{
				// With "Use MTF" on, HTSupplyDemandMTF finds its zones on a higher
				// time frame. A strategy that uses it must add that same series.
				// It is added every time, so the setting can be switched freely.
				// Use a higher time frame than the chart's bars: with a smaller
				// one, a change can show on a chart bar that closed before it
				// happened.
				AddDataSeries(ToBarsPeriodType(MtfPeriodType), MtfPeriodValue);

				// This sample reads each bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// The zones come from the chart's own bars, or with Use MTF from
				// the higher time frame. UseAsStrat (true) is for use inside a
				// strategy or column.
				sd = _HTSupplyDemandMTF(true, LeftStrength, RightStrength, RegionType, UseMTF, MtfPeriodType, MtfPeriodValue, ZoneTickSize);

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
			if (CurrentBars[0] < 0)
				return;

			// With Use MTF the zones change when a higher time frame bar closes,
			// so read after those bars too. Otherwise read on the chart's bars.
			if (BarsInProgress == 1 && !(UseMTF && CurrentBars[1] >= 0))
				return;

			// The time this reading belongs to: the bar's own time, or the chart
			// bar's when the higher time frame bar is stamped earlier (daily and
			// longer bars carry only their date).
			DateTime time = Times[BarsInProgress][0] > Times[0][0] ? Times[BarsInProgress][0] : Times[0][0];

			// A new session has started once the time passes the current
			// session's end, on whichever series gets there first.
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
			//     double supplyLow = sd.SupplyLow[0];
			// and, on the chart's bars (BarsInProgress == 0), "did this bar reach
			// the supply zone that stood before it" is:
			//     bool reached = CurrentBar >= 1 && sd.SupplyLow.IsValidDataPoint(1)
			//         && sd.SupplyLow[1] > 0 && High[0] >= sd.SupplyLow[1];
			// (Without Use MTF, [0] already shows the zones after this bar: a
			// zone this bar broke is gone from it, and a zone this bar confirmed
			// is in it. With Use MTF, the zones change only when a higher time
			// frame bar closes.)
			// A bar with no value yet is skipped and the last values are kept.
			if (sd.SupplyHigh.IsValidDataPoint(0) && sd.SupplyLow.IsValidDataPoint(0)
				&& sd.DemandHigh.IsValidDataPoint(0) && sd.DemandLow.IsValidDataPoint(0))
			{
				double[] now = { sd.SupplyHigh[0], sd.SupplyLow[0], sd.DemandHigh[0], sd.DemandLow[0] };

				if (now[0] != last[0] || now[1] != last[1])
					NoteChange(time, "Supply", now[0], now[1]);
				if (now[2] != last[2] || now[3] != last[3])
					NoteChange(time, "Demand", now[2], now[3]);

				last		= now;
				haveValues	= true;
			}
			lastTime = time;

			// Live, report a completed session at its close. With Use MTF the
			// higher time frame bar closing then comes last, so wait for it.
			int closeSeries = UseMTF ? 1 : 0;
			if (State == State.Realtime && BarsInProgress == closeSeries && !sessionPrinted && haveValues && time >= sessionEnd)
				ReportSession(true);
			else if (BarsInProgress == 0 && PrintEveryBarLive && State == State.Realtime && haveValues
				&& !(UseMTF && time >= sessionEnd))
				Print(BuildBlock("Live", false));
		}

		// A new zone, or the one before it again after the newest one broke.
		private void NoteChange(DateTime time, string side, double high, double low)
		{
			string text = high == 0 && low == 0
				? string.Format("{0:yyyy-MM-dd HH:mm}  {1}  none unbroken", time, side)
				: string.Format("{0:yyyy-MM-dd HH:mm}  {1}  {2} - {3}", time, side,
					Instrument.MasterInstrument.FormatPrice(high), Instrument.MasterInstrument.FormatPrice(low));

			if (State == State.Realtime)
				Print("HTSupplyDemandMTF  " + Instrument.FullName + "  Zone change  " + text);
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
			sb.AppendLine(string.Format("HTSupplyDemandMTF  {0}  {1}  {2}{3}, {4}, {5}  (last bar {6})",
				Instrument.FullName, heading, UseMTF ? "MTF " + MtfPeriodValue + " " + MtfPeriodType + ", " : "",
				RegionType, LeftStrength, RightStrength, lastTime.ToString("yyyy-MM-dd HH:mm")));

			if (withChanges)
			{
				sb.AppendLine("  Zone changes this session");
				if (sessionChanges.Count == 0)
					sb.AppendLine("    none");
				foreach (string change in sessionChanges)
					sb.AppendLine("    " + change);
			}

			sb.AppendLine("  Newest unbroken zones");
			for (int i = 0; i < 4; i++)
			{
				// 0 means there is no unbroken zone of that kind: none has
				// formed yet, or every one has been broken. Never a price.
				string value = last[i] == 0 ? "0 (none unbroken)" : Instrument.MasterInstrument.FormatPrice(last[i]);
				sb.AppendLine(string.Format("    {0,-11} {1,17}   {2}", Names[i], value, Meanings[i]));
			}
			return sb.ToString();
		}

		private static BarsPeriodType ToBarsPeriodType(HTSDMTFPeriod period)
		{
			switch (period)
			{
				case HTSDMTFPeriod.Tick:	return BarsPeriodType.Tick;
				case HTSDMTFPeriod.Volume:	return BarsPeriodType.Volume;
				case HTSDMTFPeriod.Range:	return BarsPeriodType.Range;
				case HTSDMTFPeriod.Second:	return BarsPeriodType.Second;
				case HTSDMTFPeriod.Day:		return BarsPeriodType.Day;
				case HTSDMTFPeriod.Week:	return BarsPeriodType.Week;
				case HTSDMTFPeriod.Month:	return BarsPeriodType.Month;
				case HTSDMTFPeriod.Year:	return BarsPeriodType.Year;
				default:					return BarsPeriodType.Minute;
			}
		}

		#region Properties

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Left", GroupName = "HTSupplyDemandMTF settings", Order = 1)]
		public int LeftStrength { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Strength - Right", GroupName = "HTSupplyDemandMTF settings", Order = 2)]
		public int RightStrength { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Region Type", GroupName = "HTSupplyDemandMTF settings", Order = 3)]
		public HTSDMTFStyle RegionType { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Use MTF", Description = "Find the zones on the higher time frame set in the code (15 Minute unless changed there).", GroupName = "HTSupplyDemandMTF settings", Order = 4)]
		public bool UseMTF { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "ZoneTickSize", GroupName = "HTSupplyDemandMTF settings", Order = 5)]
		public double ZoneTickSize { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every bar (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryBarLive { get; set; }

		#endregion
	}
}
