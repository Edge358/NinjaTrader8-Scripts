// HTPriceMarkerExample by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
#region Using declarations
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Windows.Media;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.NinjaScript;
#endregion

// HTPriceMarkerExample
// Draws custom price markers that sit on top, because NinjaTrader's own markers are turned off.
//   1. This script's plot marker is turned off in SetDefaults.
//   2. The data series price marker is turned off in DataLoaded and put back in Terminated.
//   3. OnRender draws our own markers on the price scale: gold for the last close, the plot's color for the plot.
// Other indicators' price markers still draw over ours; turn those off in their own settings.
// Assumes the price scale is on the right.

namespace NinjaTrader.NinjaScript.Indicators
{
	public class HTPriceMarkerExample : Indicator
	{
		private bool changedSeriesMarker;	// true once this copy turned the data series marker off

		private SharpDX.DirectWrite.TextFormat	textFormat;	// made on the first render, remade if the label font changes
		private string							textFontKey;	// the label font textFormat was made from
		private SharpDX.Direct2D1.Brush			goldDX;		// close marker background
		private SharpDX.Direct2D1.Brush			blackDX;	// marker text

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name				= "HTPriceMarkerExample";
				Description			= "Custom price markers on the price scale, with NinjaTrader's own markers turned off.";
				IsOverlay			= true;
				Calculate			= Calculate.OnPriceChange;
				PaintPriceMarkers	= false;	// 1. this script's plot markers off
				AddPlot(Brushes.DodgerBlue, "Line");
			}
			else if (State == State.DataLoaded)
			{
				// 2. Data series price marker off. ChartBars is null when the script is not on a chart
				// (Market Analyzer, Strategy Analyzer, a strategy started from the Strategies tab), so check it first.
				// Same as unticking "Price marker" in the Data Series window.
				// The chart saves the data series setting with the workspace, so after a save and reopen
				// it already reads "off". Record the trader's own setting in this indicator's saved
				// settings and keep that record; but a marker that reads "on" cannot have been turned off
				// by this indicator, so record it again then (a template or default saved elsewhere).
				if (ChartBars != null)
				{
					if (!SeriesMarkerRecorded || ChartBars.Properties.PaintPriceMarker)
					{
						SeriesMarkerWasOn		= ChartBars.Properties.PaintPriceMarker;
						SeriesMarkerRecorded	= true;
					}
					ChartBars.Properties.PaintPriceMarker = false;
					changedSeriesMarker = true;
				}
			}
			else if (State == State.Terminated)
			{
				// Removing the indicator puts the data series marker back the way the trader had it.
				// Without this, the marker stays off on the chart after the indicator is gone.
				// NinjaTrader also sends Terminated to copies that never reached DataLoaded
				// (the settings window makes some), so only undo what this copy changed.
				if (changedSeriesMarker && ChartBars != null)
					ChartBars.Properties.PaintPriceMarker = SeriesMarkerWasOn;

				if (textFormat != null)	{ textFormat.Dispose();	textFormat = null; }
				if (goldDX != null)		{ goldDX.Dispose();		goldDX = null; }
				if (blackDX != null)	{ blackDX.Dispose();	blackDX = null; }
			}
		}

		protected override void OnBarUpdate()
		{
			// Any plot works; this one sits 6 ticks above the close so both markers are easy to see.
			Value[0] = Close[0] + 6 * TickSize;
		}

		// DirectX brushes belong to one render target, so make them here and remake them when it changes.
		// The plot's brush needs none of this: NinjaTrader keeps Plots[0].BrushDX ready for us.
		public override void OnRenderTargetChanged()
		{
			if (goldDX != null)		goldDX.Dispose();
			if (blackDX != null)	blackDX.Dispose();
			goldDX	= RenderTarget == null ? null : Brushes.Gold.ToDxBrush(RenderTarget);
			blackDX	= RenderTarget == null ? null : Brushes.Black.ToDxBrush(RenderTarget);
		}

		protected override void OnRender(ChartControl chartControl, ChartScale chartScale)
		{
			base.OnRender(chartControl, chartScale);	// draws the plot line itself
			if (ChartBars == null || ChartBars.ToIndex < 0 || goldDX == null) return;

			// The chart's label font. Not tied to the render target, so it lives until Terminated,
			// and is made again only when the trader changes the label font in Chart Properties.
			NinjaTrader.Gui.Tools.SimpleFont labelFont = chartControl.Properties.LabelFont;
			string fontKey = labelFont.Family + "|" + labelFont.Size + "|" + labelFont.Bold + "|" + labelFont.Italic;
			if (textFormat == null || fontKey != textFontKey)
			{
				if (textFormat != null) textFormat.Dispose();
				textFormat	= labelFont.ToDirectWriteTextFormat();
				textFontKey	= fontKey;
			}

			int last = ChartBars.ToIndex;	// last bar on screen (scroll back and the markers follow)

			// 3. NinjaTrader clips indicator drawing to the chart panel, so nothing reaches the
			// price scale. Lift the clip, draw, then put the same clip back for whatever draws next.
			RenderTarget.PopAxisAlignedClip();
			try
			{
				DrawMarker(chartScale, Bars.GetClose(last), goldDX);
				if (Value.IsValidDataPointAt(last))
					DrawMarker(chartScale, Value.GetValueAt(last), Plots[0].BrushDX);
			}
			finally
			{
				RenderTarget.PushAxisAlignedClip(new SharpDX.RectangleF(ChartPanel.X, ChartPanel.Y, ChartPanel.W, ChartPanel.H), SharpDX.Direct2D1.AntialiasMode.Aliased);
			}
		}

		// One marker: a filled box on the price scale with the price in it, centered on the price.
		private void DrawMarker(ChartScale chartScale, double price, SharpDX.Direct2D1.Brush background)
		{
			string text	= Instrument.MasterInstrument.FormatPrice(price);
			float x		= ChartPanel.X + ChartPanel.W;	// left edge of the right price scale
			float y		= chartScale.GetYByValue(price);

			// The layout holds the price text, which changes, so it is the one thing made per render.
			using (SharpDX.DirectWrite.TextLayout layout = new SharpDX.DirectWrite.TextLayout(Core.Globals.DirectWriteFactory, text, textFormat, 500, 100))
			{
				float w = layout.Metrics.Width + 8;		// 4 px padding each side
				float h = layout.Metrics.Height + 4;	// 2 px padding top and bottom
				RenderTarget.FillRectangle(new SharpDX.RectangleF(x, y - h / 2, w, h), background);
				RenderTarget.DrawTextLayout(new SharpDX.Vector2(x + 4, y - h / 2 + 2), layout, blackDX);
			}
		}

		// Saved with the workspace: the trader's own data series price marker setting, recorded once
		// before this indicator turned it off. Shown read-only rather than hidden: NinjaTrader copies
		// an indicator internally, and that copy leaves out [Browsable(false)] properties.
		[ReadOnly(true)]
		[Display(Name = "Recorded", Description = "Whether the original setting has been recorded.", Order = 1, GroupName = "Data series price marker")]
		public bool SeriesMarkerRecorded { get; set; }

		[ReadOnly(true)]
		[Display(Name = "Restore to on", Description = "The data series price marker is turned back on when this indicator is removed.", Order = 2, GroupName = "Data series price marker")]
		public bool SeriesMarkerWasOn { get; set; }
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTPriceMarkerExample[] cacheHTPriceMarkerExample;
		public HTPriceMarkerExample HTPriceMarkerExample()
		{
			return HTPriceMarkerExample(Input);
		}

		public HTPriceMarkerExample HTPriceMarkerExample(ISeries<double> input)
		{
			if (cacheHTPriceMarkerExample != null)
				for (int idx = 0; idx < cacheHTPriceMarkerExample.Length; idx++)
					if (cacheHTPriceMarkerExample[idx] != null &&  cacheHTPriceMarkerExample[idx].EqualsInput(input))
						return cacheHTPriceMarkerExample[idx];
			return CacheIndicator<HTPriceMarkerExample>(new HTPriceMarkerExample(), input, ref cacheHTPriceMarkerExample);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTPriceMarkerExample HTPriceMarkerExample()
		{
			return indicator.HTPriceMarkerExample(Input);
		}

		public Indicators.HTPriceMarkerExample HTPriceMarkerExample(ISeries<double> input )
		{
			return indicator.HTPriceMarkerExample(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTPriceMarkerExample HTPriceMarkerExample()
		{
			return indicator.HTPriceMarkerExample(Input);
		}

		public Indicators.HTPriceMarkerExample HTPriceMarkerExample(ISeries<double> input )
		{
			return indicator.HTPriceMarkerExample(input);
		}
	}
}

#endregion
