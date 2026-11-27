// HTVPSessionsReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads every level HTVPSessions exposes, both ways (its
// plots and its named current levels), and prints the values to the
// NinjaScript Output window. It places no orders.
//
// Requires HTVPSessions. Without it installed, or with an older one, this
// file stops every NinjaScript from compiling; remove this file if you remove
// HTVPSessions.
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
	public class HTVPSessionsReadValues : Strategy
	{
		// One exposed level: the plot you read in your own code, the plot's
		// name on the chart, the key of the same level in the named list, and
		// what it is.
		private class Level
		{
			public string Group;
			public string Property;
			public string ChartName;
			public string Key;
			public string Meaning;
			public Series<double> Values;

			public Level(string group, string property, string chartName, string key, string meaning, Series<double> values)
			{
				Group = group; Property = property; ChartName = chartName; Key = key; Meaning = meaning; Values = values;
			}
		}

		private _HTVPSessions vps;
		private List<Level> levels;
		private double[] lastPlots;
		private bool[] lastPlotValid;
		private double[] lastNamed;
		private bool[] lastNamedValid;
		private DateTime lastNamedTime = DateTime.MinValue;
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
				Name							= "HTVPSessionsReadValues";
				Description						= "Sample: reads every HTVPSessions level, plots and named levels, and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTVPSessions, so the printed values match
				// the indicator on a chart with its default settings.
				ProfileDuration			= HTVPSType.Daily;
				ProfileType			= HTPType.VPO;
				PrintEveryMinuteLive	= false;
				SessionsToPrint		= 1;
			}
			else if (State == State.Configure)
			{
				// HTVPSessions builds its profile from 1-minute data (a TPO profile
				// from 30-minute data). A strategy that uses it must add the same
				// series. Add both every time: the series a strategy adds must not
				// depend on its settings.
				AddDataSeries(BarsPeriodType.Minute, 1);
				AddDataSeries(BarsPeriodType.Minute, 30);

				// This sample reads each 1-minute bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// Run the indicator on the 1-minute series (BarsArray[1]), not on
				// the chart's bars. Then every minute has its own value, on any
				// chart. On a chart above 1 minute, a backtest reading the chart's
				// bars can see values from after the bar closed.
				// UseAsStrat (true) is for use inside a strategy or column; it
				// also switches the plots on.
				vps = _HTVPSessions(BarsArray[1], true, ProfileDuration, ProfileType);

				levels = new List<Level>
				{
					new Level("Current profile",	"SPOC",		"VPOC",		"POC",		"Point of control",				vps.SPOC),
					new Level("Current profile",	"SVAH",		"VAH",		"VAH",		"Value area high",				vps.SVAH),
					new Level("Current profile",	"SVAL",		"VAL",		"VAL",		"Value area low",				vps.SVAL),
					new Level("Current profile",	"SVWAP",	"VWAP",		"VWAP",		"VWAP",							vps.SVWAP),
					new Level("Current profile",	"SMP",		"Mid",		"Mid",		"Middle of the high and low",	vps.SMP),
					new Level("Current profile",	"SHigh",	"High",		"High",		"High so far",					vps.SHigh),
					new Level("Current profile",	"SLow",		"Low",		"Low",		"Low so far",					vps.SLow),
					new Level("Previous profile",	"PSPOC",	"PPOC",		"PPOC",		"Point of control",				vps.PSPOC),
					new Level("Previous profile",	"PSVAH",	"PVAH",		"PVAH",		"Value area high",				vps.PSVAH),
					new Level("Previous profile",	"PSVAL",	"PVAL",		"PVAL",		"Value area low",				vps.PSVAL),
					new Level("Previous profile",	"PSVWAP",	"PVWAP",	"PVWAP",	"VWAP at its close",			vps.PSVWAP),
					new Level("Previous profile",	"PSMP",		"PMid",		"PMid",		"Middle of its high and low",	vps.PSMP),
					new Level("Previous profile",	"PSHigh",	"PHigh",	"PHigh",	"High",							vps.PSHigh),
					new Level("Previous profile",	"PSLow",	"PLow",		"PLow",		"Low",							vps.PSLow),
					new Level("Previous profile",	"PSPC",		"PClose",	"PClose",	"Close",						vps.PSPC),
				};

				lastPlots		= new double[levels.Count];
				lastPlotValid	= new bool[levels.Count];
				lastNamed		= new double[levels.Count];
				lastNamedValid	= new bool[levels.Count];
				sessions		= new SessionIterator(BarsArray[1]);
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

			// Way 1, the plots. Reading a plot is one line, for example:
			// double poc = vps.SPOC[0];
			haveValues = false;
			for (int i = 0; i < levels.Count; i++)
			{
				Series<double> s = levels[i].Values;
				lastPlotValid[i]	= s.IsValidDataPoint(0);
				lastPlots[i]		= lastPlotValid[i] ? s[0] : 0;
				if (lastPlotValid[i])
					haveValues = true;
			}

			// Way 2, the named levels: one list of the latest values, with the
			// minute they were calculated on. A level that is not ready is not
			// in the list. Update() first brings the indicator up to this minute.
			vps.Update();
			Tuple<IDictionary<string, double>, DateTime> snapshot = vps.HTValuesSnapshot;
			lastNamedTime = snapshot != null ? snapshot.Item2 : DateTime.MinValue;
			for (int i = 0; i < levels.Count; i++)
			{
				double value = 0;
				lastNamedValid[i]	= snapshot != null && snapshot.Item1.TryGetValue(levels[i].Key, out value);
				lastNamed[i]		= lastNamedValid[i] ? value : 0;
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
			sb.AppendLine(string.Format("HTVPSessions  {0}  {1}  {2} {3}  (last 1-minute bar {4})",
				Instrument.FullName, heading, ProfileDuration, ProfileType, lastTime.ToString("yyyy-MM-dd HH:mm")));
			sb.AppendLine(string.Format("  Named levels calculated on the minute ending {0}",
				lastNamedTime == DateTime.MinValue ? "(none yet)" : lastNamedTime.ToString("yyyy-MM-dd HH:mm")));
			sb.AppendLine(string.Format("    {0,-8} {1,-7} {2,14}   {3,-7} {4,14}   {5}", "Plot", "Chart", "Plot value", "Name", "Named value", "What it is"));

			string group = null;
			for (int i = 0; i < levels.Count; i++)
			{
				Level level = levels[i];
				if (level.Group != group)
				{
					group = level.Group;
					sb.AppendLine("  " + group);
				}

				sb.AppendLine(string.Format("    {0,-8} {1,-7} {2,14}   {3,-7} {4,14}   {5}",
					level.Property, level.ChartName, PlotText(i), level.Key, NamedText(i), level.Meaning));
			}
			return sb.ToString();
		}

		// A previous-profile plot is 0 until a profile has completed; treat 0
		// as "not yet", never as a price.
		private string PlotText(int i)
		{
			if (!lastPlotValid[i])
				return "no value";
			if (lastPlots[i] == 0)
				return "0 (not yet)";
			return Instrument.MasterInstrument.FormatPrice(lastPlots[i]);
		}

		// A named level that is not ready yet is left out of the list.
		private string NamedText(int i)
		{
			return lastNamedValid[i] ? Instrument.MasterInstrument.FormatPrice(lastNamed[i]) : "not listed";
		}

		#region Properties

		[NinjaScriptProperty]
		[Display(Name = "Profile Duration", GroupName = "HTVPSessions settings", Order = 1)]
		public HTVPSType ProfileDuration { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "Profile Type", GroupName = "HTVPSessions settings", Order = 2)]
		public HTPType ProfileType { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Sessions to print from history", GroupName = "Output", Order = 1)]
		public int SessionsToPrint { get; set; }

		[Display(Name = "Print every minute (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryMinuteLive { get; set; }

		#endregion
	}
}
