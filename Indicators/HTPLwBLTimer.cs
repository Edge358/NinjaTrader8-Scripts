// HTPLwBLTimer by Edge358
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

namespace NinjaTrader.NinjaScript.Indicators
{
	// The lag is platform time minus the latest data's timestamp, in seconds: plus means the data is late.
	// While data arrives, it shows the delay of the latest trade, bid or ask update with a new timestamp.
	// When nothing new arrives for Lag Alarm seconds, it turns to the alarm color and counts up until data
	// arrives again, so a stalled feed or the daily break shows how long it has been.
	public class HTPLwBLTimer : Indicator
	{
		#region Private Variables

			bool isConfigSet				= false;

			//OnRender
			bool bMin						= false;
			int cbti   						= 0;
			int chartW 						= 0;
			float lbx 						= 0f;
			float lby 						= 0f;
			string sBarInfo					= "";
			TimeSpan tsBarTimer;
			DateTime dtLastBar;
			SharpDX.Vector2 				plStartVec2;
			SharpDX.Vector2 				plEndVec2;
			SharpDX.RectangleF 				timeRecF;
			SharpDX.DirectWrite.TextFormat 	myTimeFormat;

		#endregion


		#region OnStateChange

			protected override void OnStateChange()
			{
				if (State == State.SetDefaults)
				{
					Description						= @"Price Line w/Bar & Lag Timer for NT8 - NT8 Indy - Edge - htech.net";
					Name							= "HTPLwBLTimer";
					Calculate						= Calculate.OnBarClose;
					IsOverlay						= true;
	                IsAutoScale						= false;
					DrawOnPricePanel				= true;
					DisplayInDataBox				= false;
					PaintPriceMarkers				= false;
					ScaleJustification				= NinjaTrader.Gui.Chart.ScaleJustification.Right;
					IsSuspendedWhileInactive		= true;

					IsShowPriceLine					= true;
					PriceColor						= new Stroke(System.Windows.Media.Brushes.Yellow, NinjaTrader.Gui.DashStyleHelper.Dash, 2, 100);
					PriceLineRightOffset			= 0;

					IsShowBarTimer					= true;
					IsShowBarLag					= true;
					TimeOffset						= 50f;
					TimeFont		 				= new NinjaTrader.Gui.Tools.SimpleFont("Arial", 14) { Size = 14, Bold = true };
					TimeColor						= new Stroke(System.Windows.Media.Brushes.White, NinjaTrader.Gui.DashStyleHelper.Solid, 1, 100);
					LagWarningSeconds				= 1;
					LagAlarmSeconds					= 2;
					LagWarningColor					= new Stroke(System.Windows.Media.Brushes.Yellow, NinjaTrader.Gui.DashStyleHelper.Solid, 1, 100);
					LagAlarmColor					= new Stroke(System.Windows.Media.Brushes.Red, NinjaTrader.Gui.DashStyleHelper.Solid, 1, 100);
				}
				else if (State == State.Configure)
				{
					isConfigSet = true;
					myTimeFormat = TimeFont.ToDirectWriteTextFormat();
					myTimeFormat.TextAlignment = SharpDX.DirectWrite.TextAlignment.Leading;
					myTimeFormat.WordWrapping = SharpDX.DirectWrite.WordWrapping.NoWrap;	// one line, even with a large font
				}
				else if (State == State.DataLoaded)
				{
					if(!isConfigSet || BarsArray[0] == null) return;
					// Intraday time-based bars only: day, week and month bars carry a date without a closing time.
					bMin = BarsArray[0].BarsType.IsTimeBased && BarsArray[0].BarsType.IsIntraday;
				}
				else if (State == State.Realtime)
				{
					if(isConfigSet) StartRefreshTimer();
				}
				else if (State == State.Terminated)
				{
					if(!isConfigSet) return;

					StopRefreshTimer();

					if(myTimeFormat != null)
					{
						myTimeFormat.Dispose();
						myTimeFormat = null;
					}
				}
			}

		#endregion


		#region OnMarketData

			// Written by market data events, read by the chart's drawing and the refresh timer, always together under dataLock.
			// Nothing else runs under dataLock, so it is only ever held for a moment.
			private readonly object	dataLock = new object();
			private DateTime		latestStamp = DateTime.MinValue;	// timestamp of the latest update; MinValue = no data (start or feed reset)
			private long			arrivalCounter;						// live: Stopwatch reading when it arrived
			private DateTime		arrivalPlayback = DateTime.MinValue;	// Playback: playback clock when it arrived; MinValue when live
			private long			lastStampTicks;						// timestamp of the previous update (market data events only)

			// Kept as light as possible: it runs for every trade, bid and ask. The platform clock is read when the chart
			// draws, a few times a second, not here: live, the arrival is a Stopwatch reading, turned into platform time
			// at draw time by subtracting the time since.
			protected override void OnMarketData(MarketDataEventArgs marketDataUpdate)
			{
				// Only the lag needs the data.
				if(!IsShowBarLag) return;

				// A feed reset empties the lag until data arrives again.
				if(marketDataUpdate.IsReset)
				{
					lock(dataLock)
						latestStamp = DateTime.MinValue;
					lastStampTicks = 0;
					return;
				}

				// Live data only: with Tick Replay, historical ticks would leave an old, meaningless lag on screen.
				if(State != State.Realtime) return;

				MarketDataType type = marketDataUpdate.MarketDataType;
				if(type != MarketDataType.Last && type != MarketDataType.Bid && type != MarketDataType.Ask) return;

				DateTime stamp = marketDataUpdate.Time;
				if(stamp.Ticks <= 0) return;

				// One exchange event often arrives as a trade, a bid and an ask with the same timestamp. The first of them
				// carries the delay, so skip the repeats.
				if(stamp.Ticks == lastStampTicks) return;
				lastStampTicks = stamp.Ticks;

				Connection playback = Connection.PlaybackConnection;
				if(playback != null)
				{
					// Playback runs its own clock, at any speed, so read it here.
					DateTime playbackNow = playback.Now;
					lock(dataLock)
					{
						latestStamp = stamp;
						arrivalPlayback = playbackNow;
					}
				}
				else
				{
					long counter = System.Diagnostics.Stopwatch.GetTimestamp();
					lock(dataLock)
					{
						latestStamp = stamp;
						arrivalCounter = counter;
						arrivalPlayback = DateTime.MinValue;
					}
				}
			}

			// NinjaTrader's clock, in its own time zone setting like the bar times; the playback clock in Playback.
			private DateTime PlatformNow()
			{
				Connection playback = Connection.PlaybackConnection;
				return playback != null ? playback.Now : Core.Globals.Now;
			}

			// The lag to show: the latest update's delay while data arrives; once no data has arrived for Lag Alarm
			// seconds, the time since the latest data's timestamp, counting up. False when there is no reading.
			private bool ReadLag(out double value, out bool silent)
			{
				DateTime stamp, playbackArrival;
				long counter;
				lock(dataLock)
				{
					stamp = latestStamp;
					counter = arrivalCounter;
					playbackArrival = arrivalPlayback;
				}

				value = 0;
				silent = false;
				if(stamp == DateTime.MinValue) return false;

				// An update from Playback means nothing against the live clock, and the other way round: no reading until
				// the first update in the current mode.
				bool fromPlayback = playbackArrival != DateTime.MinValue;
				if(fromPlayback != (Connection.PlaybackConnection != null)) return false;

				// Time since the update arrived, in ticks: the Stopwatch live, the playback clock in Playback. The clock is
				// read after the snapshot, so an update arriving meanwhile cannot be later than now.
				long nowTicks = PlatformNow().Ticks;
				long elapsedTicks;
				if(fromPlayback)
				{
					elapsedTicks = nowTicks - playbackArrival.Ticks;
					if(elapsedTicks < 0) return false;	// Playback was rewound: no reading until data arrives
				}
				else
					elapsedTicks = Math.Max(0, (long)((System.Diagnostics.Stopwatch.GetTimestamp() - counter) * ((double)TimeSpan.TicksPerSecond / System.Diagnostics.Stopwatch.Frequency)));

				// The arrival in platform time and the delay it arrived with, worked out once per update, so redraws in
				// between show the same digits. Signed: plus when the data's timestamp is behind the platform clock
				// (late data); a small minus means the computer's clock is slightly behind the feed's.
				long arrivalKey = fromPlayback ? playbackArrival.Ticks : counter;
				if(arrivalKey != shownArrivalKey || stamp.Ticks != shownStampTicks)
				{
					long arrivalTicks	= nowTicks - elapsedTicks;
					shownArrivalKey		= arrivalKey;
					shownStampTicks		= stamp.Ticks;
					shownArrivalFrac	= arrivalTicks % TimeSpan.TicksPerSecond;
					shownDelayTicks		= arrivalTicks - stamp.Ticks;
				}

				// Silence: the time from the arrival to the start of the platform clock's current second, the second the
				// chart redraws on while silent. It is a whole number of seconds less the arrival's fraction, the whole
				// seconds taken from the elapsed time, so each redraw counts exactly one second more with the same digits
				// and a clock step or daylight-saving change does not move it. The count adds the delay the data arrived
				// with (never less than the silence itself), so it starts at Lag Alarm seconds or more, up to a second
				// after the silence reaches it.
				long wholeSeconds = (long)Math.Round((elapsedTicks - nowTicks % TimeSpan.TicksPerSecond + shownArrivalFrac) / (double)TimeSpan.TicksPerSecond);
				long silenceTicks = wholeSeconds * TimeSpan.TicksPerSecond - shownArrivalFrac;
				if(silenceTicks >= LagAlarmSeconds * TimeSpan.TicksPerSecond)
				{
					silent = true;
					value = (silenceTicks + Math.Max(0, shownDelayTicks)) / (double)TimeSpan.TicksPerSecond;
				}
				else
					value = shownDelayTicks / (double)TimeSpan.TicksPerSecond;
				return true;
			}

			// The arrival's fraction of a second and the delay last worked out; used on the chart's thread only.
			private long	shownArrivalKey, shownStampTicks, shownArrivalFrac, shownDelayTicks;

		#endregion


		#region Refresh timer

			// A chart redraws when data reaches it, not on a clock. When a platform-clock second passes with no redraw
			// (the data is silent, for example), this timer redraws the chart once, so the lag, the counter and the
			// bar timer keep moving. While the chart redraws on its own it does nothing.
			private volatile System.Windows.Threading.DispatcherTimer refreshTimer;
			private volatile bool	timerStopped;
			private long			lastRefreshSecond = -1;
			private long			lastRefreshCounter;		// Stopwatch reading of the last forced redraw
			private bool			timerErrorReported;
			// Set by OnRender; the timer and OnRender both run on the chart's thread.
			private long			lastRenderSecond = -1;	// platform-clock second of the last drawing
			private bool			drawnText;				// the last drawing showed a bar timer or lag

			private void StartRefreshTimer()
			{
				ChartControl chart = ChartControl;
				if(chart == null || chart.Dispatcher == null || timerStopped) return;
				if(!IsShowBarLag && !(IsShowBarTimer && bMin)) return;

				chart.Dispatcher.InvokeAsync(() =>
				{
					try
					{
						if(timerStopped || refreshTimer != null) return;
						System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background, chart.Dispatcher);
						timer.Interval = TimeSpan.FromMilliseconds(250);
						timer.Tick += OnRefreshTimer;
						refreshTimer = timer;
						timer.Start();
					}
					catch(Exception ex)
					{
						try { Print("HTPLwBLTimer: " + ex.Message); } catch { }
					}
				});
			}

			// The timer also stops itself on its next tick once timerStopped is set, so it never outlives the indicator.
			private void StopRefreshTimer()
			{
				timerStopped = true;
				System.Windows.Threading.DispatcherTimer timer = refreshTimer;
				if(timer == null) return;
				if(timer.Dispatcher.CheckAccess()) StopTimer(timer);
				else timer.Dispatcher.InvokeAsync(() => StopTimer(timer));
			}

			private void StopTimer(System.Windows.Threading.DispatcherTimer timer)
			{
				timer.Stop();
				timer.Tick -= OnRefreshTimer;
				if(refreshTimer == timer) refreshTimer = null;
			}

			// Runs on the chart's own thread.
			private void OnRefreshTimer(object sender, EventArgs e)
			{
				if(timerStopped)
				{
					System.Windows.Threading.DispatcherTimer timer = sender as System.Windows.Threading.DispatcherTimer;
					if(timer != null) StopTimer(timer);
					return;
				}
				try
				{
					ChartControl chart = ChartControl;
					if(chart == null || !IsVisible) return;

					// Nothing is drawn with no connection: redraw once to clear what is on screen, then wait.
					if(Connection.Connections.Count == 0)
					{
						if(drawnText)
						{
							drawnText = false;
							ForceRefresh();
						}
						return;
					}

					// Once per platform-clock second at most, and only if nothing redrew the chart in that second, so the
					// count and the bar timer move one second per redraw; a paused Playback clock redraws nothing.
					DateTime now = PlatformNow();
					long second = now.Ticks / TimeSpan.TicksPerSecond;
					if(second == lastRenderSecond || second == lastRefreshSecond) return;

					// Nothing to redraw for a chart that cannot be seen or has no bars yet.
					if(!chart.IsVisible || ChartBars == null || ChartBars.Count == 0) return;
					Window window = Window.GetWindow(chart);
					if(window != null && window.WindowState == WindowState.Minimized) return;

					// Nothing on screen and no lag to show yet: nothing to move.
					double value;
					bool silent;
					if(!drawnText && !(IsShowBarLag && ReadLag(out value, out silent))) return;

					// Playback faster than real time passes many seconds per real second: about one redraw a real second at most
					// (the gate is three quarters of a second, so timer jitter never makes 1x Playback skip a second).
					long counter = System.Diagnostics.Stopwatch.GetTimestamp();
					if(Connection.PlaybackConnection != null && counter - lastRefreshCounter < System.Diagnostics.Stopwatch.Frequency * 3 / 4) return;

					lastRefreshSecond = second;
					lastRefreshCounter = counter;
					ForceRefresh();
				}
				catch(Exception ex)
				{
					// An error in the timer must never reach NinjaTrader; report it once.
					if(!timerErrorReported)
					{
						timerErrorReported = true;
						try { Print("HTPLwBLTimer: " + ex.Message); } catch { }
					}
				}
			}

		#endregion


		#region OnBarUpdate

			protected override void OnBarUpdate() { }

		#endregion


		#region OnRenderTargetChanged

			public override void OnRenderTargetChanged()
			{
			    if (RenderTarget != null)
			    {
					PriceColor.RenderTarget = RenderTarget;
					TimeColor.RenderTarget = RenderTarget;
					LagWarningColor.RenderTarget = RenderTarget;
					LagAlarmColor.RenderTarget = RenderTarget;
			    }
			}

		#endregion


		#region OnRender

			// Where a colored lag starts, for the text before it; chart thread only.
			private string	lagPrefix;
			private float	lagX, lagY;

			// The minus sign character, as wide as the plus in common fonts, so the digits stay in place when the sign changes.
			private const string Minus = "\u2212";

			// Under a minute: an explicit sign and three decimal places. From a minute: m:ss, from an hour: h:mm:ss.
			private static string FormatLag(double value)
			{
				double size = Math.Abs(value);
				if(Math.Round(size, 3) < 60)	// 59.9996 shows as 1:00, never 60.000
					return value.ToString("+0.000;" + Minus + "0.000");

				string sign = value < 0 ? Minus : "+";
				long whole = (long)Math.Floor(Math.Round(size, 3));
				long hours = whole / 3600;
				long minutes = whole % 3600 / 60;
				long seconds = whole % 60;
				return hours > 0
					? string.Format("{0}{1}:{2:00}:{3:00}", sign, hours, minutes, seconds)
					: string.Format("{0}{1}:{2:00}", sign, minutes, seconds);
			}

			protected override void OnRender(ChartControl chartControl, ChartScale chartScale)
	        {
				#region SafteyCheck

					if(IsInHitTest || RenderTarget == null || ChartBars == null || ChartPanel == null || myTimeFormat == null) return;
					if(ChartBars.Bars == null || ChartBars.Bars.Count == 0 || ChartBars.ToIndex < 0) return;	// no bars loaded
		            base.OnRender(chartControl, chartScale);

				#endregion

				#region Variables

					cbti   	= ChartBars.ToIndex;
					chartW 	= ChartPanel.W;
					lbx 	= chartControl.GetXByBarIndex(ChartBars, cbti) + (int) (chartControl.BarWidth/2);
					lby		= chartScale.GetYByValue(ChartBars.Bars.GetClose(cbti));

				#endregion

				#region Bar Lag Timer

					if(IsShowBarTimer || IsShowBarLag)
					{
						if(Connection.Connections.Count == 0)
							drawnText = false;
						else
						{
							DateTime now = PlatformNow();
							lastRenderSecond = now.Ticks / TimeSpan.TicksPerSecond;
							sBarInfo = "";
							timeRecF.X = lbx + TimeOffset;
							timeRecF.Y = lby;
							timeRecF.Width = 500f;
							timeRecF.Height = myTimeFormat.FontSize;

//							//Change (X,Y) for sBarInfo Placement
//							//Example of Bottom Right Placement (ChartPanel.X/Y are the panel's offsets on the chart)
//							timeRecF.X = ChartPanel.X + ChartPanel.W - 200f;
//							timeRecF.Y = ChartPanel.Y + ChartPanel.H - 25f;

							if(IsShowBarTimer && bMin)
							{
								dtLastBar = ChartBars.GetTimeByBarIdx(chartControl, ChartBars.Count - 1);
								if(now <= dtLastBar)
								{
									tsBarTimer =  dtLastBar.Subtract(now);
									if(tsBarTimer.TotalHours >= 1) sBarInfo = ((int)tsBarTimer.TotalHours).ToString() + ":" + tsBarTimer.Minutes.ToString("D2") + ":" + tsBarTimer.Seconds.ToString("D2");
									else if(tsBarTimer.Minutes > 0) sBarInfo = tsBarTimer.Minutes.ToString() + ":" + tsBarTimer.Seconds.ToString("D2") ;
									else sBarInfo = tsBarTimer.Seconds.ToString();
								}
							}

							// The lag, colored by its size in either direction; always the alarm color while counting.
							string sLag = "";
							SharpDX.Direct2D1.Brush lagBrush = null;
							double lag;
							bool silent = false;
							if(IsShowBarLag && ReadLag(out lag, out silent))
							{
								sLag = FormatLag(lag);
								double size = Math.Round(Math.Abs(lag), 3, MidpointRounding.AwayFromZero);	// as shown, so +2.000 is never the warning color
								if(silent || size >= LagAlarmSeconds) lagBrush = LagAlarmColor.BrushDX;
								else if(size >= LagWarningSeconds) lagBrush = LagWarningColor.BrushDX;
							}

							int lagStart = 0;
							if(sLag.Length > 0)
							{
								if(sBarInfo.Length > 0) sBarInfo += "\t";
								lagStart = sBarInfo.Length;
								sBarInfo += sLag;
							}

							drawnText = sBarInfo.Length > 0;
							if(drawnText)
							{
								if(lagBrush == null)
									RenderTarget.DrawText(sBarInfo, myTimeFormat, timeRecF, TimeColor.BrushDX);
								else if(lagStart == 0)
									RenderTarget.DrawText(sLag, myTimeFormat, timeRecF, lagBrush);
								else
								{
									// The lag in its warning or alarm color, at the place it has in the whole line (a chart's
									// renderer ignores per-character colors, so the two parts are drawn separately).
									// The position is measured again only when the text before the lag changes.
									if(lagPrefix == null || lagPrefix.Length != lagStart || string.CompareOrdinal(sBarInfo, 0, lagPrefix, 0, lagStart) != 0)
									{
										using(SharpDX.DirectWrite.TextLayout layout = new SharpDX.DirectWrite.TextLayout(Core.Globals.DirectWriteFactory, sBarInfo, myTimeFormat, timeRecF.Width, timeRecF.Height))
											layout.HitTestTextPosition(lagStart, false, out lagX, out lagY);
										lagPrefix = sBarInfo.Substring(0, lagStart);
									}
									RenderTarget.DrawText(lagPrefix, myTimeFormat, timeRecF, TimeColor.BrushDX);
									SharpDX.RectangleF lagRecF = timeRecF;
									lagRecF.X += lagX;
									lagRecF.Y += lagY;
									lagRecF.Width = Math.Max(1f, timeRecF.Width - lagX);
									RenderTarget.DrawText(sLag, myTimeFormat, lagRecF, lagBrush);
								}
							}
						}
					}

				#endregion

				#region PriceLine

					if(IsShowPriceLine)
					{
						plStartVec2.X = lbx;
						plEndVec2.X = ChartPanel.X + chartW - PriceLineRightOffset;	// panel's right edge, even with a left price scale
						plStartVec2.Y = plEndVec2.Y = lby;
						RenderTarget.DrawLine(plStartVec2, plEndVec2, PriceColor.BrushDX, PriceColor.Width, PriceColor.StrokeStyle);
					}

				#endregion
			}

		#endregion


		#region Properties

			#region BarTimer

				[Display(Name="Show Bar Lag", Order=0, GroupName="BarInfo")]
				public bool IsShowBarLag { get; set; }

				[Display(Name="Show Bar Timer", Order=1, GroupName="BarInfo")]
				public bool IsShowBarTimer { get; set; }

				[Display(Name="BarInfo Font", Order=2, GroupName="BarInfo")]
				public SimpleFont TimeFont { get; set; }

				[Display(Name="BarInfo Color", Order=3, GroupName="BarInfo")]
				public Stroke TimeColor { get; set; }

				[Display(Name="BarInfo Offset", Order=4, Description=@"Offset/Spacing from LastBarOnChart", GroupName="BarInfo")]
				public float TimeOffset { get; set; }

				[Range(0.001, double.MaxValue)]
				[Display(Name="Lag Warning Seconds", Order=5, Description="A lag at least this long shows the warning color.", GroupName="BarInfo")]
				public double LagWarningSeconds { get; set; }

				[Range(0.001, double.MaxValue)]
				[Display(Name="Lag Alarm Seconds", Order=6, Description="A lag at least this long shows the alarm color. With no new data for this long, the lag counts up until data arrives.", GroupName="BarInfo")]
				public double LagAlarmSeconds { get; set; }

				[Display(Name="Lag Warning Color", Order=7, GroupName="BarInfo")]
				public Stroke LagWarningColor { get; set; }

				[Display(Name="Lag Alarm Color", Order=8, GroupName="BarInfo")]
				public Stroke LagAlarmColor { get; set; }

			#endregion

			#region PriceLine

				[Display(Name="Show Price Line", Order=0, GroupName="PriceLine")]
				public bool IsShowPriceLine { get; set; }

				[Display(Name="Price Line Color", Order=1, GroupName="PriceLine")]
				public Stroke PriceColor { get; set; }

				[Display(Name="PriceLine Offset", Order=2, Description=@"Offset/Spacing from Far Right Margin", GroupName="PriceLine")]
				public int PriceLineRightOffset { get; set; }

			#endregion

		#endregion

	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTPLwBLTimer[] cacheHTPLwBLTimer;
		public HTPLwBLTimer HTPLwBLTimer()
		{
			return HTPLwBLTimer(Input);
		}

		public HTPLwBLTimer HTPLwBLTimer(ISeries<double> input)
		{
			if (cacheHTPLwBLTimer != null)
				for (int idx = 0; idx < cacheHTPLwBLTimer.Length; idx++)
					if (cacheHTPLwBLTimer[idx] != null &&  cacheHTPLwBLTimer[idx].EqualsInput(input))
						return cacheHTPLwBLTimer[idx];
			return CacheIndicator<HTPLwBLTimer>(new HTPLwBLTimer(), input, ref cacheHTPLwBLTimer);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTPLwBLTimer HTPLwBLTimer()
		{
			return indicator.HTPLwBLTimer(Input);
		}

		public Indicators.HTPLwBLTimer HTPLwBLTimer(ISeries<double> input )
		{
			return indicator.HTPLwBLTimer(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTPLwBLTimer HTPLwBLTimer()
		{
			return indicator.HTPLwBLTimer(Input);
		}

		public Indicators.HTPLwBLTimer HTPLwBLTimer(ISeries<double> input )
		{
			return indicator.HTPLwBLTimer(input);
		}
	}
}

#endregion
