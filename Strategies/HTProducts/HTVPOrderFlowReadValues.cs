// HTVPOrderFlowReadValues by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
//
// Sample strategy: reads the five values HTVPOrderFlow exposes for every bar
// (the bar's POC, VWAP, value area high and low, and midpoint) and prints them
// to the NinjaScript Output window. It places no orders.
//
// Requires HTVPOrderFlow and Tick Replay on the data series. Without
// HTVPOrderFlow installed, this file stops every NinjaScript from compiling;
// remove this file if you remove HTVPOrderFlow.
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
	public class HTVPOrderFlowReadValues : Strategy
	{
		private _HTVPOrderFlow orderFlow;
		private Series<double>[] series;
		private Queue<string> historyRows = new Queue<string>();
		private bool historyPrinted;
		private bool tickReplayWarned;
		private string instrumentName;

		// Code name, name on the chart, meaning.
		private static readonly string[] CodeNames	= { "BarPOC", "BarVWAP", "BarVAH", "BarVAL", "BarMP" };
		private static readonly string[] ChartNames	= { "POC", "VWAP", "VAH", "VAL", "MidPoint" };
		private static readonly string[] Meanings	=
		{
			"Price with the most volume in the bar",
			"The bar's volume weighted average price",
			"Top of the bar's value area",
			"Bottom of the bar's value area",
			"Halfway between the bar's high and low",
		};

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name							= "HTVPOrderFlowReadValues";
				Description						= "Sample: reads the HTVPOrderFlow values of every bar and prints them to the Output window. Places no orders.";
				Calculate						= Calculate.OnBarClose;
				IsExitOnSessionCloseStrategy	= false;
				BarsRequiredToTrade				= 0;

				// The same default as HTVPOrderFlow, so the printed values match
				// the indicator on a chart with its default settings.
				ValueAreaPercent	= 70;
				BarsToPrint			= 5;
				PrintEveryBarLive	= true;
			}
			else if (State == State.Configure)
			{
				// This sample reads each bar once it has closed.
				Calculate = Calculate.OnBarClose;
			}
			else if (State == State.DataLoaded)
			{
				// UseAsStrat (true) is for use inside a strategy or column.
				orderFlow = _HTVPOrderFlow(true);

				// ValueArea Percent is not one of the indicator's call arguments;
				// set it before the indicator's first bar. Calls with the same
				// arguments share one indicator, so a strategy can use one value
				// area percent.
				orderFlow.pctOfVolumeInVA = ValueAreaPercent;

				instrumentName	= Instrument.FullName;
				series		= new Series<double>[] { orderFlow.BarPOC, orderFlow.BarVWAP, orderFlow.BarVAH, orderFlow.BarVAL, orderFlow.BarMP };
				historyRows	= new Queue<string>();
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
			if (CurrentBar < 0)
				return;

			// Without Tick Replay the indicator has no values at all.
			if (!Bars.IsTickReplay)
			{
				if (!tickReplayWarned)
					Print("HTVPOrderFlow  " + instrumentName + "  needs Tick Replay on the data series; no values to read.");
				tickReplayWarned = true;
				return;
			}

			// Reading a value is one line, for example:
			//     double poc = orderFlow.BarPOC[0];
			// and "did this bar close above its own value area" is:
			//     bool above = orderFlow.BarVAH.IsValidDataPoint(0) && Close[0] > orderFlow.BarVAH[0];
			// [0] is the bar that just closed, as this sample runs On Bar Close.
			// On every tick, the closed bar's values are on [1] from the next
			// bar's first tick, and [0] is the bar still forming (live only).
			// A bar with no value is skipped.
			if (!orderFlow.BarPOC.IsValidDataPoint(0))
				return;

			string row = BuildRow();

			if (State == State.Realtime)
			{
				if (PrintEveryBarLive)
					Print("HTVPOrderFlow  " + instrumentName + "  Bar closed  " + row);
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
			StringBuilder sb = new StringBuilder(Time[0].ToString("yyyy-MM-dd HH:mm"));
			for (int i = 0; i < series.Length; i++)
				sb.Append(string.Format("  {0,10}", Instrument.MasterInstrument.FormatPrice(series[i][0])));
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
			sb.AppendLine(string.Format("HTVPOrderFlow  {0}  Last {1} bars from history  (value area {2}%)",
				instrumentName, historyRows.Count, ValueAreaPercent));
			sb.Append("  Bar time        ");
			for (int i = 0; i < ChartNames.Length; i++)
				sb.Append(string.Format("  {0,10}", ChartNames[i]));
			sb.AppendLine();
			while (historyRows.Count > 0)
				sb.AppendLine("  " + historyRows.Dequeue());
			sb.AppendLine("  In code:");
			for (int i = 0; i < CodeNames.Length; i++)
				sb.AppendLine(string.Format("    {0,-8} {1,-9} {2}", CodeNames[i], ChartNames[i], Meanings[i]));
			Print(sb.ToString());
		}

		#region Properties

		[NinjaScriptProperty]
		[Range(1, 100)]
		[Display(Name = "ValueArea Percent", GroupName = "HTVPOrderFlow settings", Order = 1)]
		public double ValueAreaPercent { get; set; }

		[Range(0, int.MaxValue)]
		[Display(Name = "Bars to print from history", GroupName = "Output", Order = 1)]
		public int BarsToPrint { get; set; }

		[Display(Name = "Print every bar (live only)", GroupName = "Output", Order = 2)]
		public bool PrintEveryBarLive { get; set; }

		#endregion
	}
}
