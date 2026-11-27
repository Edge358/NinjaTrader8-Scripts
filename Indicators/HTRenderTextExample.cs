// HTRenderTextExample by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.Gui.SuperDom;
using NinjaTrader.Gui.Tools;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.NinjaScript.DrawingTools;
#endregion

// Originally posted by Edge as HTBlank; renamed for this example collection.
// Original discussion: https://discourse.ninjatrader.com/t/directx-error-on-workspace-switch-d2derr-wrong-resource-domain-from-onrender-despite-sharpdx-best-practices/2964/6
// Compares DrawText with DrawTextLayout. Both draw the same sample string.
// Usage guide: HTRenderTextExample.md, beside this file.

namespace NinjaTrader.NinjaScript.Indicators
{
	public class HTRenderTextExample : Indicator
	{
		private bool 	isConfigSet	= false;
		private string 	myString 	= "Test String";
		private SharpDX.DirectWrite.TextFormat myTextFormat;
		
		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description = "Demonstrates drawing text and a line directly on a chart with OnRender.";
				Name						= "HTRenderTextExample";
				Calculate					= Calculate.OnBarClose;
				IsOverlay					= true;
				PaintPriceMarkers			= false;
				ScaleJustification			= NinjaTrader.Gui.Chart.ScaleJustification.Right;
				IsSuspendedWhileInactive	= true;
				
				MyStroke					= new Stroke(System.Windows.Media.Brushes.Red, NinjaTrader.Gui.DashStyleHelper.Dash, 2f, 100);
				MySimpleFont		 		= new NinjaTrader.Gui.Tools.SimpleFont("Arial", 16) { Size = 16, Bold = true };
			}
			else if (State == State.Configure)
			{
				isConfigSet = true;
				myTextFormat = MySimpleFont.ToDirectWriteTextFormat();
				myTextFormat.TextAlignment = SharpDX.DirectWrite.TextAlignment.Leading;
			}
			else if (State == State.Terminated)
			{
				if(!isConfigSet) return;
				
				if(myTextFormat != null)
				{
					myTextFormat.Dispose();
					myTextFormat = null;
				}
			}
		}
		
		protected override void OnBarUpdate() { }
		
		
		public override void OnRenderTargetChanged()
		{
		   if (RenderTarget != null) MyStroke.RenderTarget = RenderTarget;
		}
		
		
	   	protected override void OnRender(ChartControl chartControl, ChartScale chartScale)
        {
			if(IsInHitTest || RenderTarget == null || ChartPanel == null || myTextFormat == null || MyStroke == null) return; 
	        base.OnRender(chartControl, chartScale);
			
			//DrawLine across the middle of this indicator's panel.
			//ChartPanel.X and .Y are the panel's offsets on the chart, so add them; a lower panel or a left price scale moves them.
			float y = ChartPanel.Y + ChartPanel.H / 2f;
			RenderTarget.DrawLine(new SharpDX.Vector2(ChartPanel.X, y), new SharpDX.Vector2(ChartPanel.X + ChartPanel.W, y), MyStroke.BrushDX, MyStroke.Width, MyStroke.StrokeStyle);

			//DrawText from the middle of the panel
			float x = ChartPanel.X + ChartPanel.W / 2f;
			RenderTarget.DrawText(myString, myTextFormat, new SharpDX.RectangleF(x, y, 250f, 50f ), MyStroke.BrushDX);
			
			//DrawTextLayout
			using(SharpDX.DirectWrite.TextLayout myTextLayout = new SharpDX.DirectWrite.TextLayout(Core.Globals.DirectWriteFactory, myString, myTextFormat, 250f, 50f))
			{
				RenderTarget.DrawTextLayout(new SharpDX.Vector2(x - myTextLayout.Metrics.Width/2, y - myTextLayout.Metrics.Height), myTextLayout, MyStroke.BrushDX);
			}
		}		
		
		
		[Display(Name="MyStroke", Description=@"Line color, width and dash style; the text uses the same color.", Order=0, GroupName="Settings")]
		public Stroke MyStroke { get; set; }
	
		[Display(Name="MySimpleFont", Description=@"MySimpleFont", Order=1, GroupName="Settings")]
		public SimpleFont MySimpleFont { get; set; }
		
		
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTRenderTextExample[] cacheHTRenderTextExample;
		public HTRenderTextExample HTRenderTextExample()
		{
			return HTRenderTextExample(Input);
		}

		public HTRenderTextExample HTRenderTextExample(ISeries<double> input)
		{
			if (cacheHTRenderTextExample != null)
				for (int idx = 0; idx < cacheHTRenderTextExample.Length; idx++)
					if (cacheHTRenderTextExample[idx] != null &&  cacheHTRenderTextExample[idx].EqualsInput(input))
						return cacheHTRenderTextExample[idx];
			return CacheIndicator<HTRenderTextExample>(new HTRenderTextExample(), input, ref cacheHTRenderTextExample);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTRenderTextExample HTRenderTextExample()
		{
			return indicator.HTRenderTextExample(Input);
		}

		public Indicators.HTRenderTextExample HTRenderTextExample(ISeries<double> input )
		{
			return indicator.HTRenderTextExample(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTRenderTextExample HTRenderTextExample()
		{
			return indicator.HTRenderTextExample(Input);
		}

		public Indicators.HTRenderTextExample HTRenderTextExample(ISeries<double> input )
		{
			return indicator.HTRenderTextExample(input);
		}
	}
}

#endregion
