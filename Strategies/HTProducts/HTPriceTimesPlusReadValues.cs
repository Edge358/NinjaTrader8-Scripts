// HTPriceTimesPlusReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads every level HTPriceTimesPlus exposes and prints the
// values to the NinjaScript Output window. It places no orders.
//
// Requires HTPriceTimesPlus. Without it installed, this file stops every
// NinjaScript from compiling; remove this file if you remove HTPriceTimesPlus.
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
	public class HTPriceTimesPlusReadValues : Strategy
	{
		// One exposed level: the property you read in your own code, the name
		// the level has on the chart, and what it is.
		private class Level
		{
			public string Group;
			public string Property;
			public string ChartName;
			public string Meaning;
			public Series<double> Values;

			public Level(string group, string property, string chartName, string meaning, Series<double> values)
			{
				Group = group; Property = property; ChartName = chartName; Meaning = meaning; Values = values;
			}
		}

		private _HTPriceTimesPlus ptp;
		private List<Level> levels;
		private double[] lastValues;
		private bool[] lastValid;
		private DateTime lastTime = DateTime.MinValue;
		private bool haveValues;
		private SessionIterator sessions;
		private DateTime sessionEnd = DateTime.MinValue;
		private bool sessionPrinted;
		private Queue<string> historyBlocks = new Queue<string>();
		private DateTime lastReportedTime = DateTime.MinValue;

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTPriceTimesPlusReadValues";
				Description						= "Sample: reads every HTPriceTimesPlus level and prints it to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTPriceTimesPlus, so the printed values
				// match the indicator on a chart with its default settings.
				StartTime1			= 83000;
				StartTime2			= 80000;
				StartTime3			= 123000;
				RollingDays1		= 1;
				RollingDays2		= 2;
				RollingDays3		= 21;
				PrintEveryMinuteLive	= false;
				SessionsToPrint		= 1;
			}
			else if (State == State.Configure)
			{
				// HTPriceTimesPlus works from 1-minute data. A strategy that uses
				// it must add the same 1-minute series.
				AddDataSeries(BarsPeriodType.Minute, 1);

				// This sample reads each 1-minute bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// Run the indicator on the 1-minute series (BarsArray[1]), not on
				// the chart's bars. Then every minute has its own value, on any
				// chart. On a chart above 1 minute, a backtest reading the
				// chart's bars can see values from after the bar closed.
				// UseAsStrat (true) is for use inside a strategy or column.
				ptp = _HTPriceTimesPlus(BarsArray[1], true, StartTime1, StartTime2, StartTime3, RollingDays1, RollingDays2, RollingDays3);

				levels = new List<Level>
				{
					new Level("Start times",	"CurrentTime1",			"EOpen",	"Today's price at Start Time 1",			ptp.CurrentTime1),
					new Level("Start times",	"CurrentTime2",			"COpen",	"Today's price at Start Time 2",			ptp.CurrentTime2),
					new Level("Start times",	"CurrentTime3",			"AOpen",	"Today's price at Start Time 3",			ptp.CurrentTime3),
					new Level("Start times",	"PriorTime1",			"PEOpen",	"Prior day's price at Start Time 1",		ptp.PriorTime1),
					new Level("Start times",	"PriorTime2",			"PCOpen",	"Prior day's price at Start Time 2",		ptp.PriorTime2),
					new Level("Start times",	"PriorTime3",			"PAOpen",	"Prior day's price at Start Time 3",		ptp.PriorTime3),
					new Level("Overnight",		"GlobexHigh",			"CGH",		"Overnight high, up to Start Time 1",		ptp.GlobexHigh),
					new Level("Overnight",		"GlobexLow",			"CGL",		"Overnight low, up to Start Time 1",		ptp.GlobexLow),
					new Level("Day",			"CurrentDayHigh",		"CDH",		"Current day high so far",					ptp.CurrentDayHigh),
					new Level("Day",			"CurrentDayLow",		"CDL",		"Current day low so far",					ptp.CurrentDayLow),
					new Level("Day",			"PriorHigh",			"PDH",		"Prior day high",							ptp.PriorHigh),
					new Level("Day",			"PriorLow",				"PDL",		"Prior day low",							ptp.PriorLow),
					new Level("Day",			"PriorClose",			"PDC",		"Prior day close",							ptp.PriorClose),
					new Level("Day",			"PreviousClose",		"PPDC",		"Close of the day before the prior day",	ptp.PreviousClose),
					new Level("Week",			"CurrentWeekHigh",		"CWH",		"Current week high so far",					ptp.CurrentWeekHigh),
					new Level("Week",			"CurrentWeekLow",		"CWL",		"Current week low so far",					ptp.CurrentWeekLow),
					new Level("Week",			"PriorWeekHigh",		"PWH",		"Prior week high",							ptp.PriorWeekHigh),
					new Level("Week",			"PriorWeekLow",			"PWL",		"Prior week low",							ptp.PriorWeekLow),
					new Level("Week",			"PriorWeekClose",		"PWC",		"Prior week close",							ptp.PriorWeekClose),
					new Level("Month",			"CurrentMonthHigh",		"CMH",		"Current month high so far",				ptp.CurrentMonthHigh),
					new Level("Month",			"CurrentMonthLow",		"CML",		"Current month low so far",					ptp.CurrentMonthLow),
					new Level("Month",			"PriorMonthHigh",		"PMH",		"Prior month high",							ptp.PriorMonthHigh),
					new Level("Month",			"PriorMonthLow",		"PML",		"Prior month low",							ptp.PriorMonthLow),
					new Level("Month",			"PriorMonthClose",		"PMC",		"Prior month close",						ptp.PriorMonthClose),
					new Level("Contract",		"CurrentContractHigh",	"CCH",		"Current contract high so far",				ptp.CurrentContractHigh),
					new Level("Contract",		"CurrentContractLow",	"CCL",		"Current contract low so far",				ptp.CurrentContractLow),
					new Level("Contract",		"PriorContractHigh",	"PCH",		"Prior contract high",						ptp.PriorContractHigh),
					new Level("Contract",		"PriorContractLow",		"PCL",		"Prior contract low",						ptp.PriorContractLow),
					new Level("Contract",		"PriorContractClose",	"PCC",		"Prior contract close",						ptp.PriorContractClose),
					new Level("Rolling",		"RollingHigh1",			"RH1",		"Highest high, last Rolling Days 1",		ptp.RollingHigh1),
					new Level("Rolling",		"RollingLow1",			"RL1",		"Lowest low, last Rolling Days 1",			ptp.RollingLow1),
					new Level("Rolling",		"RollingHigh2",			"RH2",		"Highest high, last Rolling Days 2",		ptp.RollingHigh2),
					new Level("Rolling",		"RollingLow2",			"RL2",		"Lowest low, last Rolling Days 2",			ptp.RollingLow2),
					new Level("Rolling",		"RollingHigh3",			"RH3",		"Highest high, last Rolling Days 3",		ptp.RollingHigh3),
					new Level("Rolling",		"RollingLow3",			"RL3",		"Lowest low, last Rolling Days 3",			ptp.RollingLow3),
				};

				lastValues	= new double[levels.Count];
				lastValid	= new bool[levels.Count];
				sessions	= new SessionIterator(BarsArray[1]);
				historyBlocks	= new Queue<string>();
			}
			else if (State == State.Realtime)
			{
				// Historical data is done: print the kept sessions, then the
				// latest values read.
				PrintHistoryBlocks();
				if (haveValues && lastTime != lastReportedTime)
					PrintLevels("Latest values");
			}
			else if (State == State.Terminated)
			{
				// A backtest ends without going live: print the kept sessions.
				PrintHistoryBlocks();
			}
		}

		protected override void OnBarUpdate()
		{
			// Read on the 1-minute series, after every 1-minute bar closes.
			if (BarsInProgress != 1 || CurrentBars[1] < 0)
				return;

			if (BarsArray[1].IsFirstBarOfSession || sessionEnd == DateTime.MinValue)
			{
				// The session that just ended had no bar at its closing minute:
				// report the values from its last bar instead.
				if (BarsArray[1].IsFirstBarOfSession && haveValues && !sessionPrinted)
					ReportSession();

				sessions.GetNextSession(Times[1][0], true);
				sessionEnd		= sessions.ActualSessionEnd;
				sessionPrinted	= false;
			}

			// Reading a level is one line, for example: double pdh = ptp.PriorHigh[0];
			haveValues = false;
			for (int i = 0; i < levels.Count; i++)
			{
				Series<double> s = levels[i].Values;
				lastValid[i]	= s.IsValidDataPoint(0);
				lastValues[i]	= lastValid[i] ? s[0] : 0;
				if (lastValid[i])
					haveValues = true;
			}
			lastTime = Times[1][0];

			// Report a completed session at its closing minute.
			if (!sessionPrinted && haveValues && Times[1][0] >= sessionEnd)
			{
				ReportSession();
				sessionPrinted = true;
			}
			else if (PrintEveryMinuteLive && State == State.Realtime)
				PrintLevels("Live");
		}

		// A completed session. Live, it prints at once. Before that, only the
		// last "Sessions to print from history" sessions are kept, and they
		// print in order when the history is done.
		private void ReportSession()
		{
			lastReportedTime = lastTime;
			if (State == State.Realtime)
			{
				PrintLevels("Session complete");
				return;
			}
			if (SessionsToPrint <= 0)
				return;
			historyBlocks.Enqueue(BuildLevels("Session complete"));
			while (historyBlocks.Count > SessionsToPrint)
				historyBlocks.Dequeue();
		}

		private void PrintHistoryBlocks()
		{
			while (historyBlocks.Count > 0)
				Print(historyBlocks.Dequeue());
		}

		private void PrintLevels(string heading)
		{
			Print(BuildLevels(heading));
		}

		private string BuildLevels(string heading)
		{
			StringBuilder sb = new StringBuilder();
			sb.AppendLine(string.Format("HTPriceTimesPlus  {0}  {1}  (last 1-minute bar {2})",
				Instrument.FullName, heading, lastTime.ToString("yyyy-MM-dd HH:mm")));

			string group = null;
			for (int i = 0; i < levels.Count; i++)
			{
				Level level = levels[i];
				if (level.Group != group)
				{
					group = level.Group;
					sb.AppendLine("  " + group);
				}

				// A start-time or overnight level is 0 until that time has
				// arrived today; treat 0 as "not yet", never as a price.
				string value;
				if (!lastValid[i])
					value = "no value";
				else if (lastValues[i] == 0)
					value = "0 (not yet)";
				else
					value = Instrument.MasterInstrument.FormatPrice(lastValues[i]);

				sb.AppendLine(string.Format("    {0,-20} {1,-7} {2,14}   {3}", level.Property, level.ChartName, value, level.Meaning));
			}
			return sb.ToString();
		}

		#region Properties

		[NinjaScriptProperty]
		[Range(0, 235959)]
		[Display(Name = "Start Time 1 (HHMMSS)", GroupName = "HTPriceTimesPlus settings", Order = 1)]
		public int StartTime1 { get; set; }

		[NinjaScriptProperty]
		[Range(0, 235959)]
		[Display(Name = "Start Time 2 (HHMMSS)", GroupName = "HTPriceTimesPlus settings", Order = 2)]
		public int StartTime2 { get; set; }

		[NinjaScriptProperty]
		[Range(0, 235959)]
		[Display(Name = "Start Time 3 (HHMMSS)", GroupName = "HTPriceTimesPlus settings", Order = 3)]
		public int StartTime3 { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Rolling Days 1", GroupName = "HTPriceTimesPlus settings", Order = 4)]
		public int RollingDays1 { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Rolling Days 2", GroupName = "HTPriceTimesPlus settings", Order = 5)]
		public int RollingDays2 { get; set; }

		[NinjaScriptProperty]
		[Range(1, int.MaxValue)]
		[Display(Name = "Rolling Days 3", GroupName = "HTPriceTimesPlus settings", Order = 6)]
		public int RollingDays3 { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every minute (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryMinuteLive { get; set; }

		#endregion
	}
}
