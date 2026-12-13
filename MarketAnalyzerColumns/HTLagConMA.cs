// HTLagConMA by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// Live lag and connection status in one cell. Requires HTConnectionWatch.
// Related forum example: https://nexusfi.com/showthread.php?t=61073
#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Tools;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.NinjaScript.AddOns;

#endregion

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	// The value is platform time minus the newest data's timestamp, in seconds: plus means the data is late.
	// While data arrives, the cell shows the delay of the latest trade, bid or ask update with a new timestamp.
	// When nothing new arrives for Alarm seconds, the cell turns to the alarm color and counts up
	// during an open session. NC means no current reading, EC a scheduled closure and NW no active watcher.
	public class HTLagConMA : Gui.NinjaScript.MarketAnalyzerColumnRenderBase
	{

		#region OnStateChange

			protected override void OnStateChange()
			{
				if (State == State.SetDefaults)
				{
					Description = "Live lag and connection warnings for this instrument. Requires HTConnectionWatch.";
					Name						= "HTLagConMA";
					Calculate					= Calculate.OnEachTick;
					DataType   					= typeof(double);
					IsEditable					= false;
					IsDataSeriesRequired		= false;	// uses live market data only; no bar history to load
					FormatDecimals	 			= 3;

					WarningSeconds				= 1;
					AlarmSeconds				= 2;
					NormalColor = Brushes.LimeGreen;
					WarningColor = Brushes.Yellow;
					AlarmColor = Brushes.Orange;
					ConnectionDownColor = Brushes.Red;
					FeedDownColor = Brushes.DarkRed;
					ServerDownColor = Brushes.HotPink;
				}
				else if (State == State.Configure)
				{
					// Colors are set from a timer thread and drawn by the grid, so use frozen copies.
					normalBrush = FreezeBrush(NormalColor, Brushes.LimeGreen);
					warningBrush = FreezeBrush(WarningColor, Brushes.Yellow);
					alarmBrush = FreezeBrush(AlarmColor, Brushes.Orange);
					connectionDownBrush = FreezeBrush(ConnectionDownColor, Brushes.Red);
					feedDownBrush = FreezeBrush(FeedDownColor, Brushes.DarkRed);
					serverDownBrush = FreezeBrush(ServerDownColor, Brushes.HotPink);
					shownFore		= Brushes.Red;
					shownBack		= Brushes.Transparent;
					ForeColor		= shownFore;
					BackColor		= shownBack;
					CurrentValue	= double.MinValue;	// no lag measurement yet
					CurrentText = "NC";
				}
				else if (State == State.Realtime)
					StartTimer();
				else if (State == State.Terminated)
				{
					lock (timerLock)
					{
						terminated = true;
						if (refreshTimer != null)
						{
							refreshTimer.Dispose();
							refreshTimer = null;
						}
					}
				}
			}

			private Brush normalBrush, warningBrush, alarmBrush, connectionDownBrush, feedDownBrush, serverDownBrush;

			private static Brush FreezeBrush(Brush brush, Brush fallback)
			{
				if (brush == null)
					return fallback;
				if (brush.IsFrozen)
					return brush;

				Brush copy = brush.Clone();
				if (!copy.CanFreeze)
					return fallback;
				copy.Freeze();
				return copy;
			}

		#endregion


		#region OnMarketData

			// Written by market data events, read by the timer, always together under dataLock.
			private DateTime sessionFloor, receivedAt;
			private readonly object	dataLock = new object();
			private DateTime		newestStamp;			// newest data timestamp seen; MinValue = no data (start or feed reset)
			private double			latestDelay;			// delay of the latest update, in seconds
			private long			arrivalCounter;			// Stopwatch reading when the latest update arrived
			private double			newestAge;				// age of the newest timestamp when the latest update arrived, in seconds
			private long			lastStampTicks;			// timestamp of the previous update (market data events only)

			protected override void OnMarketData(MarketDataEventArgs marketDataUpdate)
			{
				// Forget the old reading even when reconnecting within the same session.
				if (marketDataUpdate.IsReset)
				{
					lock (dataLock)
					{
						ClearReading();
						feedVersion++;
					}
					return;
				}

				MarketDataType type = marketDataUpdate.MarketDataType;
				if (type != MarketDataType.Last && type != MarketDataType.Bid && type != MarketDataType.Ask)
					return;

				DateTime stamp = marketDataUpdate.Time;
				if (stamp.Ticks <= 0)
					return;

				// Skip duplicate trade/quote timestamps only while the same feed selection is current.
				if (stamp.Ticks == System.Threading.Interlocked.Read(ref lastStampTicks))
				{
					FeedSelection cached = selectedFeed;
					if (cached != null && cached.Version == feedVersion && cached.Instrument == marketDataUpdate.Instrument)
						return;
				}

				FeedSelection selected = SelectFeed(marketDataUpdate.Instrument, true, true);
				if (selected == null || selected.Connection == null)
					return;

				DateTime now = Core.Globals.Now;
				long counter = System.Diagnostics.Stopwatch.GetTimestamp();
				lock (dataLock)
				{
					if (selected.Version != feedVersion || selected != selectedFeed || stamp.Ticks == lastStampTicks
						|| stamp < sessionFloor || now < sessionFloor)
						return;
					System.Threading.Interlocked.Exchange(ref lastStampTicks, stamp.Ticks);
					lastFeedName = selected.FeedName;
					receivedAt = now;
					// Signed seconds: plus when the data's timestamp is behind the platform clock (late data);
					// a small minus means the computer's clock is slightly behind the feed's.
					latestDelay = (now - stamp).TotalSeconds;
					arrivalCounter = counter;

					// Keep the newest timestamp. A newest one more than a minute ahead of the platform clock
					// (a bad timestamp, a clock change, a Playback rewind) is replaced, so the count's age part recovers.
					if (stamp > newestStamp || newestStamp > now.AddMinutes(1))
						newestStamp = stamp;
					newestAge = (now - newestStamp).TotalSeconds;
				}
			}

			// Call under dataLock so a feed change and its reading cannot pass each other.
			private void ClearReading()
			{
				newestStamp = DateTime.MinValue;
				System.Threading.Interlocked.Exchange(ref lastStampTicks, 0);
			}

			private sealed class FeedSelection
			{
				public readonly Cbi.Instrument Instrument;
				public readonly Connection Connection;
				public readonly string FeedName;
				public readonly int Version;
				public readonly bool CanRetryOnTick;

				public FeedSelection(Cbi.Instrument instrument, Connection connection, string feedName, int version, bool canRetryOnTick)
				{
					Instrument = instrument;
					Connection = connection;
					FeedName = feedName;
					Version = version;
					CanRetryOnTick = canRetryOnTick;
				}
			}

			// A disconnected feed disappears from the instrument lookup. Keep its identity
			// through the reset until a replacement actually delivers a trade or quote.
			private string lastFeedName;
			private volatile FeedSelection selectedFeed;
			private volatile int feedVersion;
			private int feedErrorReported;
			private Cbi.Instrument scheduleInstrument;
			private TradingHours schedule;
			private SessionIterator sessions;
			private DateTime sessionBegin, sessionEnd, lastClock, retrySchedule, retryFeed;
			private int scheduleVersion;

			protected override void OnConnectionStatusUpdate(ConnectionStatusEventArgs update)
			{
				if (update.PriceStatus == update.PreviousPriceStatus)
					return;
				lock (dataLock)
				{
					if (selectedFeed != null && update.Connection == selectedFeed.Connection && update.PriceStatus != ConnectionStatus.Connected)
						ClearReading();
					feedVersion++;
				}
			}

			// The first tick or refresh after a connection change selects the new feed.
			// Resolve outside dataLock; a delayed lookup must never replace a more recent selection.
			private FeedSelection SelectFeed(Cbi.Instrument instrument, bool retryUnavailable, bool fromTick = false)
			{
				if (instrument == null)
					return null;
				int version = feedVersion;
				FeedSelection previous = selectedFeed;
				if (previous != null && previous.Version == version && previous.Instrument == instrument
					&& (!retryUnavailable || (fromTick && !previous.CanRetryOnTick)
						|| (previous.Connection != null && previous.Connection.PriceStatus == ConnectionStatus.Connected)))
					return previous;

				Connection connection = null;
				string feedName = null;
				try
				{
					Connection candidate = instrument.GetMarketDataConnection();
					// A row can start during an outage. Use the reported feed's name for
					// matching even when its price stream cannot supply a reading yet.
					if (candidate != null)
					{
						if (candidate.PriceStatus == ConnectionStatus.Connected)
							connection = candidate;
						if (candidate.Options != null)
							feedName = candidate.Options.Name;
					}
				}
				catch (Exception ex)
				{
					if (System.Threading.Interlocked.Exchange(ref feedErrorReported, 1) == 0)
						try { Print("HTLagConMA: " + ex.Message); } catch { }
				}
				lock (dataLock)
				{
					if (version != feedVersion || instrument != Instrument)
						return null;
					if (selectedFeed != previous)
						return selectedFeed.Connection == connection ? selectedFeed : null;
					if (previous != null && (previous.Connection != connection || previous.Instrument != instrument))
					{
						ClearReading();
						if (previous.Instrument != instrument)
							sessionFloor = DateTime.MinValue;
					}
					selectedFeed = new FeedSelection(instrument, connection, feedName, version, connection != null || !fromTick);
					if (previous == null || previous.Instrument != instrument || lastFeedName == null)
						lastFeedName = selectedFeed.FeedName;
					return selectedFeed;
				}
			}

			// Only the refresh timer owns the iterator and advances its session.
			private string SessionStatus(DateTime now)
			{
				Cbi.Instrument instrument = Instrument;
				bool retry = now >= retryFeed || now < lastClock;
				if (retry)
					retryFeed = now.AddSeconds(1);
				FeedSelection selected = SelectFeed(instrument, retry);
				if (selected == null || selected.Connection == null || selected.Connection.PriceStatus != ConnectionStatus.Connected)
					return "NC";

				TradingHours hours = instrument.MasterInstrument.TradingHours;
				if (hours == null)
					return "NC";
				bool rewoundPastOpen = now < lastClock && now < sessionBegin;
				if (sessions == null || instrument != scheduleInstrument || hours != schedule || hours.Version != scheduleVersion || rewoundPastOpen
					|| (now < lastClock && now < retrySchedule))
				{
					if (rewoundPastOpen)
						lock (dataLock)
							ClearReading();
					scheduleInstrument = instrument;
					schedule = hours;
					scheduleVersion = hours.Version;
					sessions = new SessionIterator(hours);
					sessionEnd = retrySchedule = DateTime.MinValue;
				}
				lastClock = now;
				if (now >= sessionEnd)
				{
					if (now < retrySchedule)
						return "NC";
					// During a break NinjaTrader can return false and still supply the next session.
					retrySchedule = now.AddMinutes(1);
					sessions.GetNextSession(now, false);
					if (sessions.ActualSessionBegin == DateTime.MinValue || sessions.ActualSessionEnd <= now
						|| sessions.ActualSessionEnd <= sessions.ActualSessionBegin)
						return "NC";
					retrySchedule = DateTime.MinValue;
					sessionBegin = sessions.ActualSessionBegin;
					sessionEnd = sessions.ActualSessionEnd;
					lock (dataLock)
						sessionFloor = sessionBegin;
				}
				return now < sessionBegin ? "EC" : null;
			}

		#endregion


		#region Refresh timer

			// The timer is the only writer of the cell after Configure, so value and colors always match.
			// It runs four times a second while the column is live and is disposed when the column is removed.
			private const int		RefreshMilliseconds = 250;
			private readonly object	timerLock = new object();
			private volatile System.Threading.Timer refreshTimer;
			private int				refreshing;			// 1 while a refresh runs
			private volatile bool	terminated;
			private double			shownValue = double.MinValue;
			private Brush			shownFore, shownBack;
			private bool			timerErrorReported;
			private volatile string shownStatus = "NC";

			private void StartTimer()
			{
				if (refreshTimer != null)
					return;
				lock (timerLock)
				{
					if (refreshTimer == null && !terminated)
						refreshTimer = new System.Threading.Timer(OnRefreshTimer, null, 0, RefreshMilliseconds);
				}
			}

			private void OnRefreshTimer(object state)
			{
				// Skip when removed or while the previous refresh still runs. The lock is not held here, so removing the
				// column never waits on a cell update.
				if (terminated || System.Threading.Interlocked.CompareExchange(ref refreshing, 1, 0) != 0)
					return;
				try
				{
					if (terminated)
						return;

					string status = SessionStatus(Core.Globals.Now);
					if (status != null)
					{
						Show(double.MinValue, false, status);
						return;
					}

					bool hasSessionReading;
					double delay, age;
					long counter;
					lock (dataLock)
					{
						hasSessionReading = receivedAt >= sessionBegin && receivedAt < sessionEnd && newestStamp >= sessionBegin;
						delay = latestDelay;
						age = newestAge;
						counter = arrivalCounter;
					}

					if (!hasSessionReading)
					{
						Show(double.MinValue, false, "NC");
						return;
					}

					// Silence is the time since the latest update arrived, from the Stopwatch, so a feed that is late but
					// still flowing shows its delay instead of counting, and a clock step or daylight-saving change
					// does not move the count. The count is the age of the newest data: the silence plus how old the
					// newest timestamp was when that update arrived (never less than the silence itself).
					double silentSeconds = Math.Max(0, (System.Diagnostics.Stopwatch.GetTimestamp() - counter) / (double)System.Diagnostics.Stopwatch.Frequency);
					if (silentSeconds >= AlarmSeconds)
					{
						// No new data for Alarm seconds: count up. From a minute the display shows whole seconds,
						// so redraw only when that changes.
						double count = silentSeconds + Math.Max(0, age);
						Show(count >= 60 ? Math.Floor(count) : count, true);
					}
					else
						Show(delay, false);
				}
				catch (Exception ex)
				{
					// Clear any stale EC or lag if the feed or schedule could not be read.
					try { Show(double.MinValue, false, "NC"); } catch { }
					// An error on a timer thread must never reach NinjaTrader; report it once.
					if (!timerErrorReported)
					{
						timerErrorReported = true;
						try { Print("HTLagConMA: " + ex.Message); } catch { }
					}
				}
				finally
				{
					System.Threading.Interlocked.Exchange(ref refreshing, 0);
				}
			}

			// Rows refresh together. Share only active warnings for a short interval so
			// a large grid need not copy the watcher's entire history once per row.
			private static readonly object warningLock = new object();
			private static long nextRead;
			private static HTConnectionWatch.Drop[] activeDrops;

			private static HTConnectionWatch.Drop[] ActiveDrops()
			{
				lock (warningLock)
				{
					long now = System.Diagnostics.Stopwatch.GetTimestamp();
					if (activeDrops == null || now >= nextRead)
					{
						List<HTConnectionWatch.Drop> drops = HTConnectionWatch.GetDrops();
						drops.RemoveAll(drop => !drop.Ongoing);
						activeDrops = drops.ToArray();
						nextRead = now + System.Diagnostics.Stopwatch.Frequency / 20;
					}
					return activeDrops;
				}
			}

			private Brush DropBackground()
			{
				HTConnectionWatch.Drop[] drops = ActiveDrops();
				if (drops.Length == 0)
					return null;

				string current = null, last = null;
				lock (dataLock)
				{
					if (selectedFeed != null && selectedFeed.Instrument == Instrument)
					{
						current = selectedFeed.FeedName;
						last = lastFeedName;
					}
				}
				bool feedLost = false, historyLost = false;
				foreach (HTConnectionWatch.Drop drop in drops)
				{
					if (drop.Kind == HTConnectionWatch.DropKind.Server)
					{
						if (drop.What == HTConnectionWatch.HistoryServer)
							historyLost = true;
					}
					else if (drop.What == current || drop.What == last)
					{
						if (drop.Kind == HTConnectionWatch.DropKind.Connection)
							return connectionDownBrush;
						feedLost = true;
					}
				}
				return feedLost ? feedDownBrush : historyLost ? serverDownBrush : null;
			}

			private static Brush TextOn(Brush background)
			{
				SolidColorBrush solid = background as SolidColorBrush;
				if (solid == null)
					return Brushes.White;
				System.Windows.Media.Color c = solid.Color;
				return (299 * c.R + 587 * c.G + 114 * c.B) * solid.Opacity * c.A >= 128000 * 255
					? Brushes.Black : Brushes.White;
			}

			private void Show(double value, bool silent, string status = null)
			{
				Brush fore = status == null ? normalBrush : Brushes.Red;
				Brush back = Brushes.Transparent;
				if (!HTConnectionWatch.IsWatching)
				{
					status = "NW";
					fore = Brushes.Red;
				}
				else
				{
					Brush drop = DropBackground();
					if (drop != null)
					{
						back = drop;
						fore = TextOn(back);
					}
					else if (value != double.MinValue)
					{
						double size = Math.Abs(value);
						if (silent || size >= AlarmSeconds)
							back = alarmBrush;
						else if (size >= WarningSeconds)
							back = warningBrush;
						if (back != Brushes.Transparent)
							fore = TextOn(back);
					}
				}
				if (value == shownValue && fore == shownFore && back == shownBack && status == shownStatus)
					return;
				if (status != shownStatus)
				{
					shownStatus = status;
					CurrentText = status ?? string.Empty;
				}
				shownValue	= value;
				shownFore	= fore;
				shownBack	= back;
				ForeColor	= fore;
				BackColor	= back;
				CurrentValue = value;
			}

		#endregion


		#region OnBarUpdate

			protected override void OnBarUpdate() { }

		#endregion

		#region Formatting

		// Suppress the default cell text because OnRender draws the centered value.
		public override string Format(double value)
		{
			return string.Empty;
		}

		// Under a minute: an explicit sign and three decimal places. From a minute: m:ss, from an hour: h:mm:ss.
		// The grid keeps CurrentValue in seconds, so sorting and conditions still work.
		private static string FormatLag(double value)
		{
			double size = Math.Abs(value);
			if (Math.Round(size, 3) < 60)	// 59.9996 shows as 1:00, never 60.000
				return value.ToString("+0.000;-0.000");

			string sign = value < 0 ? "-" : "+";
			long whole = (long)Math.Floor(Math.Round(size, 3));
			long hours = whole / 3600;
			long minutes = whole % 3600 / 60;
			long seconds = whole % 60;
			return hours > 0
				? string.Format("{0}{1}:{2:00}:{3:00}", sign, hours, minutes, seconds)
				: string.Format("{0}{1}:{2:00}", sign, minutes, seconds);
		}

		public override void OnRender(DrawingContext dc, System.Windows.Size renderSize)
		{
			Brush back = BackColor;
			if (back != null)
				dc.DrawRectangle(back, null, new Rect(0, 0, renderSize.Width, renderSize.Height));

			double value = CurrentValue;
			if (Instrument == null)
				return;
			string label = shownStatus ?? (value == double.MinValue ? "NC" : FormatLag(value));

			Brush textBrush = ForeColor ?? Application.Current.TryFindResource("MAGridForeground") as Brush ?? Brushes.White;
			double pixelsPerDip = Owner == null ? 1 : VisualTreeHelper.GetDpi(Owner).PixelsPerDip;
			SimpleFont gridFont = GetGridFont();
			FormattedText formattedText = new FormattedText(
				label,
				Core.Globals.GeneralOptions.CurrentCulture,
				FlowDirection.LeftToRight,
				ToTypeface(gridFont),
				gridFont == null || gridFont.Size <= 0 ? 16 : gridFont.Size,
				textBrush,
				pixelsPerDip);

			dc.DrawText(formattedText, new Point(
				Math.Max(0, (renderSize.Width - formattedText.Width) / 2),
				Math.Max(0, (renderSize.Height - formattedText.Height) / 2)));
		}

		// Font of the Market Analyzer grid this column is drawn in, so a bold or resized grid applies here too.
		// The column has no direct link to its grid: find the grid on this window's thread whose cells hold this column, once.
		private Gui.MarketAnalyzer.MarketAnalyzerGrid ownerGrid;
		private DateTime nextGridSearch = DateTime.MinValue;

		private SimpleFont GetGridFont()
		{
			if (ownerGrid == null && DateTime.UtcNow >= nextGridSearch)
			{
				nextGridSearch = DateTime.UtcNow.AddSeconds(1);
				try
				{
					System.Windows.Threading.Dispatcher current = System.Windows.Threading.Dispatcher.CurrentDispatcher;
					foreach (PresentationSource source in PresentationSource.CurrentSources)
					{
						if (source == null || source.Dispatcher != current || source.RootVisual == null)
							continue;
						ownerGrid = FindOwnerGrid(source.RootVisual);
						if (ownerGrid != null)
							break;
					}
				}
				catch { }
			}

			return ownerGrid == null || ownerGrid.MarketAnalyzerProperties == null ? null : ownerGrid.MarketAnalyzerProperties.FontInfo;
		}

		private Gui.MarketAnalyzer.MarketAnalyzerGrid FindOwnerGrid(DependencyObject parent)
		{
			Gui.MarketAnalyzer.MarketAnalyzerGrid grid = parent as Gui.MarketAnalyzer.MarketAnalyzerGrid;
			if (grid != null)
				return HoldsThisColumn(grid) ? grid : null;

			int count = VisualTreeHelper.GetChildrenCount(parent);
			for (int i = 0; i < count; i++)
			{
				grid = FindOwnerGrid(VisualTreeHelper.GetChild(parent, i));
				if (grid != null)
					return grid;
			}
			return null;
		}

		private bool HoldsThisColumn(Gui.MarketAnalyzer.MarketAnalyzerGrid grid)
		{
			System.Data.DataView rows = grid.GridItemsSource;
			if (rows == null)
				return false;

			foreach (System.Data.DataRowView row in rows)
				foreach (object cell in row.Row.ItemArray)
				{
					Gui.MarketAnalyzer.RenderContainer container = cell as Gui.MarketAnalyzer.RenderContainer;
					if (container != null && ReferenceEquals(container.ColumnBase, this))
						return true;
				}
			return false;
		}

		private static Typeface ToTypeface(SimpleFont font)
		{
			if (font == null || font.Family == null)
				return new Typeface("Arial");

			return new Typeface(
				font.Family,
				font.Italic ? FontStyles.Italic : FontStyles.Normal,
				font.Bold ? FontWeights.Bold : FontWeights.Normal,
				FontStretches.Normal);
		}

		#endregion


		#region Properties


			[XmlIgnore]
			[Display(Name="Normal text", Order=1, GroupName="Colors")]
			public Brush NormalColor { get; set; }

			[Browsable(false)]
			public string NormalColorSerializable
			{
				get { return Serialize.BrushToString(NormalColor); }
				set { NormalColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Lag warning", Order=2, GroupName="Colors")]
			public Brush WarningColor { get; set; }

			[Browsable(false)]
			public string WarningColorSerializable
			{
				get { return Serialize.BrushToString(WarningColor); }
				set { WarningColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Lag alarm", Order=3, GroupName="Colors")]
			public Brush AlarmColor { get; set; }

			[Browsable(false)]
			public string AlarmColorSerializable
			{
				get { return Serialize.BrushToString(AlarmColor); }
				set { AlarmColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Connection lost", Order=4, GroupName="Colors")]
			public Brush ConnectionDownColor { get; set; }

			[Browsable(false)]
			public string ConnectionDownColorSerializable
			{
				get { return Serialize.BrushToString(ConnectionDownColor); }
				set { ConnectionDownColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Price feed lost", Order=5, GroupName="Colors")]
			public Brush FeedDownColor { get; set; }

			[Browsable(false)]
			public string FeedDownColorSerializable
			{
				get { return Serialize.BrushToString(FeedDownColor); }
				set { FeedDownColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Historical server lost", Order=6, GroupName="Colors")]
			public Brush ServerDownColor { get; set; }

			[Browsable(false)]
			public string ServerDownColorSerializable
			{
				get { return Serialize.BrushToString(ServerDownColor); }
				set { ServerDownColor = Serialize.StringToBrush(value); }
			}

			[Range(0.001, double.MaxValue)]
			[Display(Name="Warning seconds", Description="A delay at least this long shows the warning color.", Order=5, GroupName="Lag")]
			public double WarningSeconds { get; set; }

			[Range(0.001, double.MaxValue)]
			[Display(Name="Alarm seconds", Description="A delay at least this long shows the alarm color. With no new data for this long, the cell counts up until data arrives.", Order=6, GroupName="Lag")]
			public double AlarmSeconds { get; set; }



		#endregion

	}
}
