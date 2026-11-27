// HTCumDeltaReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads the thirteen values HTCumDelta exposes for every bar
// (the delta candle, the bar's delta, volume, buys and sells, the running
// totals and the divergence values) and prints them to the NinjaScript Output
// window. It places no orders.
//
// Requires HTCumDelta and Tick Replay on the data series. Without HTCumDelta
// installed, this file stops every NinjaScript from compiling; remove this file
// if you remove HTCumDelta.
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
	public class HTCumDeltaReadValues : Strategy
	{
		private _HTCumDelta cumDelta;
		private Series<double>[] series;
		private Queue<string> historyRows = new Queue<string>();
		private bool historyPrinted;
		private bool tickReplayWarned;
		private string instrumentName;

		// Code name, name on the chart, meaning.
		private static readonly string[] CodeNames	= { "O", "H", "L", "C", "BD", "BV", "Buys", "Sells", "TV", "CD", "BDD", "BDP", "D" };
		private static readonly string[] ChartNames	=
		{
			"Delta Open", "Delta High", "Delta Low", "Delta Close", "BarDelta", "BarVol", "BarBuys",
			"BarSells", "TotVol", "CumDelta", "BarDDvg", "BarPDvg", "Delta",
		};
		private static readonly string[] Meanings	=
		{
			"Delta candle open",
			"Highest the delta reached in the bar",
			"Lowest the delta reached in the bar",
			"Delta candle close",
			"The bar's buys minus sells",
			"The bar's volume (buys plus sells)",
			"The bar's volume at the ask",
			"The bar's volume at the bid",
			"Volume since the last reset",
			"Delta since the last reset",
			"1 when the bar closed against its delta, else 0",
			"The bar's delta as a percent of its volume",
			"Delta Close, signed (the chart shows its size in magnitude view)",
		};

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTCumDeltaReadValues";
				Description						= "Sample: reads the HTCumDelta values of every bar and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnEachTick;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same defaults as HTCumDelta, so the printed values match
				// the indicator on a chart with its default settings.
				CumDeltaType		= HTCumDeltaType.Bar;
				CumDeltaStyle		= HTCumDeltaStyle.Volume;
				LoadDaysBack		= 1;
				BarsToPrint			= 5;
				PrintEveryBarLive	= true;
			}
			else if (State == State.Configure)
			{
				// HTCumDelta builds each bar from every trade. This sample runs
				// on every tick and reads a bar on the first tick of the next one.
				Calculate = Calculate.OnEachTick;
			}
			else if (State == State.DataLoaded)
			{
				// UseAsStrat (true) is for use inside a strategy or column.
				cumDelta = _HTCumDelta(true, CumDeltaType, LoadDaysBack);

				// CumDelta Style is not one of the indicator's call arguments;
				// set it before the indicator's first bar. Calls with the same
				// arguments share one indicator, so a strategy can use one style
				// per type and days back.
				cumDelta.CumDeltaStyle = CumDeltaStyle;

				instrumentName	= Instrument.FullName;
				historyRows		= new Queue<string>();
			}
			else if (State == State.Realtime)
			{
				// Historical data is done: print the kept bars.
				PrintHistory();
			}
			else if (State == State.Terminated)
			{
				// A backtest ends without going live: print the kept bars.
				PrintHistory();
			}
		}

		protected override void OnBarUpdate()
		{
			if (CurrentBar < 1)
				return;

			// Without Tick Replay only the bars after loading have values.
			if (!Bars.IsTickReplay)
			{
				if (!tickReplayWarned)
					Print("HTCumDelta  " + instrumentName + "  needs Tick Replay on the data series; nothing printed.");
				tickReplayWarned = true;
				return;
			}

			// Let the indicator see every trade: live, it only updates when it
			// is read, and the delta high and low need every trade.
			cumDelta.Update();

			// A bar is complete on the first tick of the next bar: then [1] is
			// the bar that just closed. [0] is the bar still forming.
			if (!IsFirstTickOfBar)
				return;

			// D is built inside the indicator once it has loaded, so the list is
			// made on the first bar rather than in State.DataLoaded.
			if (series == null)
				series = new Series<double>[]
				{
					cumDelta.O, cumDelta.H, cumDelta.L, cumDelta.C, cumDelta.BD, cumDelta.BV, cumDelta.Buys,
					cumDelta.Sells, cumDelta.TV, cumDelta.CD, cumDelta.BDD, cumDelta.BDP, cumDelta.D,
				};

			// Reading a value is one line, for example:
			//     double barDelta = cumDelta.BD[1];
			// and "did the bar that just closed go against its delta" is:
			//     bool diverged = cumDelta.BDD[1] == 1;
			// A bar before Load Days Back reads 0 for its volume (so does a bar
			// with no trade at the bid or ask); it is skipped. Load Days Back
			// counts back from the last bar loaded, so in a long backtest only
			// the last days have values: raise it to cover the whole test.
			if (cumDelta.BV[1] == 0)
				return;

			string row = BuildRow();

			if (State == State.Realtime)
			{
				if (PrintEveryBarLive)
					Print("HTCumDelta  " + instrumentName + "  Bar closed  " + row);
				return;
			}

			// From history, keep only the bars that will be printed.
			if (BarsToPrint <= 0)
				return;
			historyRows.Enqueue(row);
			while (historyRows.Count > BarsToPrint)
				historyRows.Dequeue();
		}

		private string BuildRow()
		{
			StringBuilder sb = new StringBuilder(Time[1].ToString("yyyy-MM-dd HH:mm"));
			for (int i = 0; i < series.Length; i++)
				sb.Append(string.Format("  {0,9}", series[i][1].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)));
			return sb.ToString();
		}

		private void PrintHistory()
		{
			if (historyPrinted)
				return;
			historyPrinted = true;
			if (historyRows.Count == 0)
				return;

			StringBuilder sb = new StringBuilder();
			sb.AppendLine(string.Format("HTCumDelta  {0}  Last {1} bars from history  ({2}, {3}, Load Days Back {4})",
				instrumentName, historyRows.Count, CumDeltaType, CumDeltaStyle, LoadDaysBack));
			sb.Append("  Bar time        ");
			for (int i = 0; i < CodeNames.Length; i++)
				sb.Append(string.Format("  {0,9}", CodeNames[i]));
			sb.AppendLine();
			while (historyRows.Count > 0)
				sb.AppendLine("  " + historyRows.Dequeue());
			sb.AppendLine("  In code:");
			for (int i = 0; i < CodeNames.Length; i++)
				sb.AppendLine(string.Format("    {0,-6} {1,-12} {2}", CodeNames[i], ChartNames[i], Meanings[i]));
			Print(sb.ToString());
		}

		#region Properties

		[NinjaScriptProperty]
		[Display(Name = "CumDelta Type", GroupName = "HTCumDelta settings", Order = 1)]
		public HTCumDeltaType CumDeltaType { get; set; }

		[NinjaScriptProperty]
		[Display(Name = "CumDelta Style", GroupName = "HTCumDelta settings", Order = 2)]
		public HTCumDeltaStyle CumDeltaStyle { get; set; }

		[NinjaScriptProperty]
		[Range(0, 3650)]
		[Display(Name = "Load Days Back", GroupName = "HTCumDelta settings", Order = 3)]
		public int LoadDaysBack { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Bars to print from history", GroupName = "Output", Order = 1)]
		public int BarsToPrint { get; set; }

		[Display(Name = "Print every bar (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryBarLive { get; set; }

		#endregion
	}
}
