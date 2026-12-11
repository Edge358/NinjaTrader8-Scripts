// HTConnectionMA by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// Market Analyzer column that shows whether any connection has dropped. Needs the HTConnectionWatch add-on.
#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Tools;
using NinjaTrader.NinjaScript.AddOns;
#endregion

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	// Green OK: nothing is down. While something is down the cell shows its name and a running count:
	// red for a lost connection, dark red for a lost price feed, pink for NinjaTrader's historical data server
	// (and its information server, when that setting is on).
	// Yellow: everything is back; it shows what dropped and when it started, for Recovered minutes
	// (or until Tools > Clear Connection Drops in the Control Center), then turns green again.
	// The cell's value is 0 (green), 1 (yellow), 2 (pink), 3 (dark red) or 4 (red), so a Market Analyzer
	// condition or alert can use it; -1 means the HTConnectionWatch add-on is not running.
	// Every row shows the same thing: the drops belong to NinjaTrader, not to the row's instrument.
	public class HTConnectionMA : Gui.NinjaScript.MarketAnalyzerColumnRenderBase
	{
		#region OnStateChange

			protected override void OnStateChange()
			{
				if (State == State.SetDefaults)
				{
					Description				= @"Shows whether any connection has dropped. Needs the HTConnectionWatch add-on.";
					Name					= "HTConnectionMA";
					Calculate				= Calculate.OnEachTick;
					DataType				= typeof(double);
					IsEditable				= false;
					IsDataSeriesRequired	= false;	// reads the add-on's record only; no bar history to load

					WatchHistoryServer		= true;
					WatchInfoServer			= false;
					RecoveredMinutes		= 5;
					OkColor					= Brushes.LimeGreen;
					ConnectionDownColor		= Brushes.Red;
					FeedDownColor			= Brushes.DarkRed;
					ServerDownColor			= Brushes.HotPink;
					RecoveredColor			= Brushes.Gold;
				}
				else if (State == State.Configure)
				{
					// Colors are set from a timer thread and drawn by the grid, so use frozen copies.
					okBrush			= Freeze(OkColor, Brushes.LimeGreen);
					connectionBrush	= Freeze(ConnectionDownColor, Brushes.Red);
					feedBrush		= Freeze(FeedDownColor, Brushes.DarkRed);
					serverDownBrush	= Freeze(ServerDownColor, Brushes.HotPink);
					recoveredBrush	= Freeze(RecoveredColor, Brushes.Gold);
					// Show the real state from the start, then keep it current once the column runs.
					try { Refresh(DateTime.Now); } catch { }
				}
				else if (State == State.DataLoaded || State == State.Realtime)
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

			private Brush okBrush, connectionBrush, feedBrush, serverDownBrush, recoveredBrush;

			private static Brush Freeze(Brush brush, Brush fallback)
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


		#region Refresh timer

			// The timer is the only writer of the cell after Configure. Once a second, so a red cell counts up.
			private const int		RefreshMilliseconds = 1000;
			private readonly object	timerLock = new object();
			private System.Threading.Timer refreshTimer;
			private int				refreshing;
			private volatile bool	terminated;
			private bool			timerErrorReported;
			private volatile string	shownText = string.Empty;
			private Brush			shownFore, shownBack;

			private void StartTimer()
			{
				lock (timerLock)
				{
					if (refreshTimer == null && !terminated)
						refreshTimer = new System.Threading.Timer(OnRefreshTimer, null, 0, RefreshMilliseconds);
				}
			}

			private void OnRefreshTimer(object state)
			{
				if (terminated || System.Threading.Interlocked.CompareExchange(ref refreshing, 1, 0) != 0)
					return;
				try
				{
					if (!terminated)
						Refresh(DateTime.Now);	// the wall clock, not NinjaTrader's, which follows Playback
				}
				catch (Exception ex)
				{
					if (!timerErrorReported)
					{
						timerErrorReported = true;
						try { Print("HTConnectionMA: " + ex.Message); } catch { }
					}
				}
				finally
				{
					System.Threading.Interlocked.Exchange(ref refreshing, 0);
				}
			}

			private void Refresh(DateTime now)
			{
				if (!HTConnectionWatch.IsWatching)
				{
					Show(-1, Brushes.White, connectionBrush, "No watch");
					return;
				}

				// While something is down, the worst kind shows: a connection, then a price feed, then a server.
				// Within a kind, the one down longest.
				HTConnectionWatch.Drop down = null, latest = null;
				foreach (HTConnectionWatch.Drop drop in HTConnectionWatch.GetDrops())
				{
					if (!Watched(drop))
						continue;
					if (drop.Ongoing)
					{
						if (down == null || Rank(drop.Kind) > Rank(down.Kind) || (drop.Kind == down.Kind && drop.Start < down.Start))
							down = drop;
					}
					else if (latest == null || drop.End >= latest.End)
						latest = drop;
				}

				if (down != null)
				{
					// "RithmicNTB 0:42", "HDS 0:12", counting up.
					string text = down.What + " " + Clock(now - down.Start);
					if (down.Kind == HTConnectionWatch.DropKind.Connection)
						Show(4, Brushes.White, connectionBrush, text);
					else if (down.Kind == HTConnectionWatch.DropKind.PriceFeed)
						Show(3, Brushes.White, feedBrush, text);
					else
						Show(2, Brushes.Black, serverDownBrush, text);
				}
				else if (latest != null && now < latest.End.AddMinutes(RecoveredMinutes))
					// "HDS 10:05": what dropped and when it started; the date as well when that was not today.
					Show(1, Brushes.Black, recoveredBrush, latest.What + " "
						+ latest.Start.ToString(latest.Start.Date == now.Date ? "HH:mm" : "MMM d HH:mm"));
				else
					Show(0, okBrush, Brushes.Transparent, "OK");
			}

			private static int Rank(HTConnectionWatch.DropKind kind)
			{
				return kind == HTConnectionWatch.DropKind.Connection ? 3 : kind == HTConnectionWatch.DropKind.PriceFeed ? 2 : 1;
			}

			private bool Watched(HTConnectionWatch.Drop drop)
			{
				if (drop.Kind != HTConnectionWatch.DropKind.Server)
					return true;
				return drop.What == HTConnectionWatch.InfoServer ? WatchInfoServer : WatchHistoryServer;
			}

			private void Show(double value, Brush fore, Brush back, string text)
			{
				if (text == shownText && fore == shownFore && back == shownBack && value == CurrentValue)
					return;
				shownText	= text;
				shownFore	= fore;
				shownBack	= back;
				ForeColor	= fore;
				BackColor	= back;
				CurrentText	= text;
				CurrentValue = value;
			}

			// A running count: 0:42, 4:05, 1:02:05.
			private static string Clock(TimeSpan span)
			{
				long whole = Math.Max(0, (long)span.TotalSeconds);
				long hours = whole / 3600, minutes = whole % 3600 / 60, seconds = whole % 60;
				return hours > 0
					? string.Format("{0}:{1:00}:{2:00}", hours, minutes, seconds)
					: string.Format("{0}:{1:00}", minutes, seconds);
			}

		#endregion


		#region OnBarUpdate

			protected override void OnBarUpdate() { }

		#endregion


		#region Formatting

			// Suppress the default cell text because OnRender draws the centered text.
			public override string Format(double value)
			{
				return string.Empty;
			}

			public override void OnRender(DrawingContext dc, System.Windows.Size renderSize)
			{
				Brush back = BackColor;
				if (back != null)
					dc.DrawRectangle(back, null, new Rect(0, 0, renderSize.Width, renderSize.Height));

				if (Instrument == null)
					return;
				string label = shownText ?? string.Empty;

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

			[Display(Name="Historical data server", Description="Show drops of NinjaTrader's historical data server. Charts load their history from it.", Order=1, GroupName="Watch")]
			public bool WatchHistoryServer { get; set; }

			[Display(Name="Information server", Description="Show drops of NinjaTrader's information server.", Order=2, GroupName="Watch")]
			public bool WatchInfoServer { get; set; }

			[Range(0, 1440)]
			[Display(Name="Recovered minutes", Description="How long the cell stays yellow after a drop is over. 0 turns green at once.", Order=3, GroupName="Watch")]
			public int RecoveredMinutes { get; set; }

			[XmlIgnore]
			[Display(Name="OK color", Description="Text color when nothing is down.", Order=1, GroupName="Colors")]
			public Brush OkColor { get; set; }

			[Browsable(false)]
			public string OkColorSerializable
			{
				get { return Serialize.BrushToString(OkColor); }
				set { OkColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Connection down color", Description="Cell color while a connection is lost.", Order=2, GroupName="Colors")]
			public Brush ConnectionDownColor { get; set; }

			[Browsable(false)]
			public string ConnectionDownColorSerializable
			{
				get { return Serialize.BrushToString(ConnectionDownColor); }
				set { ConnectionDownColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Price feed down color", Description="Cell color while a connection's price feed is lost.", Order=3, GroupName="Colors")]
			public Brush FeedDownColor { get; set; }

			[Browsable(false)]
			public string FeedDownColorSerializable
			{
				get { return Serialize.BrushToString(FeedDownColor); }
				set { FeedDownColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Server down color", Description="Cell color while NinjaTrader's historical data or information server is down.", Order=4, GroupName="Colors")]
			public Brush ServerDownColor { get; set; }

			[Browsable(false)]
			public string ServerDownColorSerializable
			{
				get { return Serialize.BrushToString(ServerDownColor); }
				set { ServerDownColor = Serialize.StringToBrush(value); }
			}

			[XmlIgnore]
			[Display(Name="Recovered color", Description="Cell color for Recovered minutes after a drop is over.", Order=5, GroupName="Colors")]
			public Brush RecoveredColor { get; set; }

			[Browsable(false)]
			public string RecoveredColorSerializable
			{
				get { return Serialize.BrushToString(RecoveredColor); }
				set { RecoveredColor = Serialize.StringToBrush(value); }
			}

		#endregion
	}
}
