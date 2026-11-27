// HTVwapPlusReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads every level HTVwapPlus exposes and prints the values
// to the NinjaScript Output window. It places no orders.
//
// Requires HTVwapPlus. Without it installed, this file stops every
// NinjaScript from compiling; remove this file if you remove HTVwapPlus.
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
	public class HTVwapPlusReadValues : Strategy
	{
		// One exposed level: the property you read in your own code, its plot
		// number, and what it is. The name the level has on the chart depends on
		// the VWAP type (DVW for Daily, WVW for Weekly, ...), so it is read from
		// the indicator.
		private class Level
		{
			public string Group;
			public string Property;
			public int Plot;
			public string Meaning;
			public Series<double> Values;

			public Level(string group, string property, int plot, string meaning, Series<double> values)
			{
				Group = group; Property = property; Plot = plot; Meaning = meaning; Values = values;
			}
		}

		private _HTVwapPlus vwap;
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
				Name							= "HTVwapPlusReadValues";
				Description						= "Sample: reads every HTVwapPlus level and prints it to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTVwapPlus, so the printed values match the
				// indicator on a chart with its default settings.
				VwapType			= HTVWPType.Weekly;
				UseRollingSessions	= false;
				RollingSessions		= 1;
				StartDate			= new DateTime(2021, 1, 5);
				PrintEveryMinuteLive	= false;
				SessionsToPrint		= 1;
			}
			else if (State == State.Configure)
			{
				// HTVwapPlus works from 1-minute data. A strategy that uses it must
				// add the same 1-minute series.
				AddDataSeries(BarsPeriodType.Minute, 1);

				// This sample reads each 1-minute bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// Run the indicator on the 1-minute series (BarsArray[1]), not on
				// the chart's bars. Then every minute has its own value, on any
				// chart. On a chart above 1 minute, a backtest reading the chart's
				// bars can see values from after the bar closed.
				// UseAsStrat (true) is for use inside a strategy or column.
				vwap = _HTVwapPlus(BarsArray[1], true, VwapType, UseRollingSessions, RollingSessions);

				// The start date is not one of the indicator's call arguments; set
				// it before the indicator's first bar. Only the Date type uses it.
				// Calls with the same arguments share one indicator, so a strategy
				// can use one start date per type and rolling setting.
				// DaysBack counts back from the last session loaded when the
				// strategy starts and does not move on after that: use it to read
				// levels, not to backtest trades.
				vwap.VStartDate = StartDate;

				levels = new List<Level>
				{
					new Level("Current",	"VW",	0,	"VWAP so far",							vwap.VW),
					new Level("Current",	"U3",	1,	"VWAP + 3 SD",							vwap.U3),
					new Level("Current",	"U2",	2,	"VWAP + 2 SD",							vwap.U2),
					new Level("Current",	"U1",	3,	"VWAP + 1 SD",							vwap.U1),
					new Level("Current",	"L1",	4,	"VWAP - 1 SD",							vwap.L1),
					new Level("Current",	"L2",	5,	"VWAP - 2 SD",							vwap.L2),
					new Level("Current",	"L3",	6,	"VWAP - 3 SD",							vwap.L3),
					new Level("Midpoints",	"U25",	16,	"VWAP + 2.5 SD",						vwap.U25),
					new Level("Midpoints",	"U15",	17,	"VWAP + 1.5 SD",						vwap.U15),
					new Level("Midpoints",	"U05",	18,	"VWAP + 0.5 SD",						vwap.U05),
					new Level("Midpoints",	"L05",	19,	"VWAP - 0.5 SD",						vwap.L05),
					new Level("Midpoints",	"L15",	20,	"VWAP - 1.5 SD",						vwap.L15),
					new Level("Midpoints",	"L25",	21,	"VWAP - 2.5 SD",						vwap.L25),
					new Level("Prior",		"VW1",	7,	"VWAP at the prior period's close",		vwap.VW1),
					new Level("Prior",		"VW2",	8,	"VWAP at the close two periods back",	vwap.VW2),
					new Level("Prior",		"VW3",	9,	"VWAP at the close three periods back",	vwap.VW3),
					new Level("Prior",		"YU1",	10,	"+ 1 SD at the prior period's close",	vwap.YU1),
					new Level("Prior",		"YL1",	11,	"- 1 SD at the prior period's close",	vwap.YL1),
					new Level("Prior",		"YU2",	12,	"+ 2 SD at the prior period's close",	vwap.YU2),
					new Level("Prior",		"YL2",	13,	"- 2 SD at the prior period's close",	vwap.YL2),
					new Level("Prior",		"YU3",	14,	"+ 3 SD at the prior period's close",	vwap.YU3),
					new Level("Prior",		"YL3",	15,	"- 3 SD at the prior period's close",	vwap.YL3),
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

			// Reading a level is one line, for example: double vw = vwap.VW[0];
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
			string type = VwapType.ToString();
			if (VwapType == HTVWPType.DaysBack)
				type += ", " + RollingSessions + (RollingSessions == 1 ? " session" : " sessions");
			else if (VwapType == HTVWPType.Date)
				type += ", start date " + StartDate.ToString("yyyy-MM-dd");
			else if (UseRollingSessions && RollingSessions > 1 && (VwapType == HTVWPType.Daily || VwapType == HTVWPType.Weekly))
				type += ", rolling " + RollingSessions + (VwapType == HTVWPType.Weekly ? " weeks" : " sessions");
			sb.AppendLine(string.Format("HTVwapPlus  {0}  {1}  {2}  (last 1-minute bar {3})",
				Instrument.FullName, heading, type, lastTime.ToString("yyyy-MM-dd HH:mm")));

			string group = null;
			for (int i = 0; i < levels.Count; i++)
			{
				Level level = levels[i];
				if (level.Group != group)
				{
					group = level.Group;
					sb.AppendLine("  " + group);
				}

				// A prior level is 0 until a period has completed, and stays 0
				// for Chart, Date and DaysBack, which have one period only. Before a
				// Date or DaysBack start every level is 0. Treat 0 as "not yet",
				// never as a price.
				string value;
				if (!lastValid[i])
					value = "no value";
				else if (lastValues[i] == 0)
					value = "0 (not yet)";
				else
					value = Instrument.MasterInstrument.FormatPrice(lastValues[i]);

				sb.AppendLine(string.Format("    {0,-5} {1,-7} {2,14}   {3}", level.Property, vwap.Plots[level.Plot].Name, value, level.Meaning));
			}
			return sb.ToString();
		}

		#region Properties

		[NinjaScriptProperty]
		[Display(Name = "Vwap Type", GroupName = "HTVwapPlus settings", Order = 1)]
		public HTVWPType VwapType { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Rolling Sessions on", Description = "Daily and Weekly: the VWAP covers the current session or week plus the ones before it.", GroupName = "HTVwapPlus settings", Order = 2)]
		public bool UseRollingSessions { get; set; }

		[NinjaScriptProperty]
		[Range(1, 10)]
		[Display(Name = "Rolling Sessions", Description = "How many sessions or weeks a rolling VWAP covers. For DaysBack: how many trading sessions it covers, counting the last loaded one.", GroupName = "HTVwapPlus settings", Order = 3)]
		public int RollingSessions { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Start date (Date type)", GroupName = "HTVwapPlus settings", Order = 4)]
		public DateTime StartDate { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every minute (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryMinuteLive { get; set; }

		#endregion
	}
}
