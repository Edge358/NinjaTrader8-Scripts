// HTConnectionWatch by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// Remembers every connection drop for the HTConnectionMA Market Analyzer column.
// Watches each connection and its price feed, and NinjaTrader's historical data and information servers.
// It changes nothing in NinjaTrader; Tools > Clear Connection Drops forgets the drops that are over.
// A drop starts when NinjaTrader reports a connection lost and ends only when it is connected again.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using NinjaTrader.Cbi;
using NinjaTrader.Gui.Tools;

namespace NinjaTrader.NinjaScript.AddOns
{
	public class HTConnectionWatch : AddOnBase
	{
		// The record lives in the AppDomain, in plain .NET types, so it survives a NinjaScript recompile
		// and every compiled copy of the column reads the same one.
		// Slot: [0] lock, [1] List<object[]> of drops { string what, DateTime start, DateTime end (MinValue while down) },
		// [2] the watching copy's token (null when no copy watches).
		private const string	SlotKey		= "HTTA.ConnectionWatch.v1";
		private const int		MaxDrops	= 200;

		// Short names, so the column's text fits a normal cell.
		public const string HistoryServer	= "HDS";	// NinjaTrader's historical data server
		public const string InfoServer		= "Info";	// NinjaTrader's information server
		// A price feed's record is its connection's name plus this, and a server's is this prefix plus HDS or Info.
		// A connection name never holds a line break, so neither can be mistaken for a connection's own name.
		private const string FeedSuffix		= "\nfeed";
		private const string ServerPrefix	= "\nserver\n";

		private readonly object	token		= new object();
		private readonly object	startLock	= new object();
		private volatile bool	stopped;
		private bool			started, errorReported;
		private int				unsubscribed;
		private Window			controlCenter;
		private NTMenuItem		toolsMenu, clearItem;
		private Separator		clearSeparator;

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name		= "HTConnectionWatch";
				Description	= "Remembers connection drops for the HTConnectionMA Market Analyzer column.";
			}
			else if (State == State.Terminated)
				Stop();
		}

		#region What the column reads

		public enum DropKind { Connection, PriceFeed, Server }

		public sealed class Drop
		{
			public string	What;		// the connection's name, HDS or Info
			public DropKind	Kind;
			public DateTime	Start;
			public DateTime	End;		// DateTime.MinValue while still down
			public bool Ongoing { get { return End == DateTime.MinValue; } }
		}

		// True while a copy of the add-on is watching.
		public static bool IsWatching
		{
			get
			{
				object[] slot = GetSlot(false);
				if (slot == null)
					return false;
				lock (slot[0])
					return slot[2] != null;
			}
		}

		// Every remembered drop, oldest first.
		public static List<Drop> GetDrops()
		{
			List<Drop> copy = new List<Drop>();
			object[] slot = GetSlot(false);
			if (slot == null)
				return copy;
			lock (slot[0])
				foreach (object[] entry in (List<object[]>)slot[1])
				{
					string what = (string)entry[0];
					DropKind kind = DropKind.Connection;
					if (what.StartsWith(ServerPrefix, StringComparison.Ordinal))
					{
						kind = DropKind.Server;
						what = what.Substring(ServerPrefix.Length);
					}
					else if (what.EndsWith(FeedSuffix, StringComparison.Ordinal))
					{
						kind = DropKind.PriceFeed;
						what = what.Substring(0, what.Length - FeedSuffix.Length);
					}
					copy.Add(new Drop { What = what, Kind = kind, Start = (DateTime)entry[1], End = (DateTime)entry[2] });
				}
			return copy;
		}

		// Forgets the drops that are over. Anything still down stays until it is back. Returns how many were removed.
		public static int ClearDrops()
		{
			object[] slot = GetSlot(false);
			if (slot == null)
				return 0;
			lock (slot[0])
				return ((List<object[]>)slot[1]).RemoveAll(entry => (DateTime)entry[2] != DateTime.MinValue);
		}

		#endregion

		#region Watching

		private static object[] GetSlot(bool create)
		{
			lock (string.Intern(SlotKey))
			{
				object[] slot = AppDomain.CurrentDomain.GetData(SlotKey) as object[];
				if (slot == null && create)
				{
					slot = new object[] { new object(), new List<object[]>(), null };
					AppDomain.CurrentDomain.SetData(SlotKey, slot);
				}
				return slot;
			}
		}

		private void Start()
		{
			lock (startLock)
			{
				if (started || stopped)
					return;
				started = true;
			}
			// Listen first, then take over from the copy before a recompile, which records until this moment,
			// so no drop is missed in between. That older copy lets go of the events when it next hears one.
			Connection.ConnectionStatusUpdate	+= OnConnectionStatus;
			NinjaTrader.Cbi.Log.LogEvent		+= OnLogEvent;
			object[] slot = GetSlot(true);
			lock (slot[0])
				slot[2] = token;

			// Catch up on anything that changed while no copy was watching (startup).
			try
			{
				DateTime now = DateTime.Now;
				foreach (Connection connection in ConnectionsSnapshot())
				{
					string name = ConnectionName(connection);
					Record(name, connection.Status, now);
					Record(name + FeedSuffix, connection.PriceStatus, now);
				}
			}
			catch (Exception ex) { ReportOnce(ex); }
		}

		private void Stop()
		{
			lock (startLock)
			{
				if (stopped)
					return;
				stopped = true;
			}
			// Keep watching until a newer copy takes over (see Start), so a recompile leaves no gap.
			Window window = controlCenter;
			if (window != null && !window.Dispatcher.HasShutdownStarted)
				window.Dispatcher.BeginInvoke(new Action(RemoveMenu));
		}

		// True while this copy keeps the record. A stopped copy that was replaced stops listening.
		private bool Watching()
		{
			object[] slot = GetSlot(false);
			bool owner = false;
			if (slot != null)
				lock (slot[0])
					owner = ReferenceEquals(slot[2], token);
			if (!owner && stopped && System.Threading.Interlocked.Exchange(ref unsubscribed, 1) == 0)
			{
				Connection.ConnectionStatusUpdate	-= OnConnectionStatus;
				NinjaTrader.Cbi.Log.LogEvent		-= OnLogEvent;
			}
			return owner;
		}

		private void OnConnectionStatus(object sender, ConnectionStatusEventArgs e)
		{
			try
			{
				if (e == null || e.Connection == null || !Watching())
					return;
				// The wall clock, not NinjaTrader's, which follows Playback.
				DateTime now = DateTime.Now;
				string name = ConnectionName(e.Connection);
				Record(name, e.Status, now);
				Record(name + FeedSuffix, e.PriceStatus, now);
			}
			catch (Exception ex) { ReportOnce(ex); }
		}

		// A drop starts when NinjaTrader reports the connection lost and ends only when it is connected again.
		// A lost connection that NinjaTrader then gives up on stays down until the user reconnects.
		private void Record(string what, ConnectionStatus status, DateTime now)
		{
			if (status == ConnectionStatus.ConnectionLost)
				Mark(what, true, now);
			else if (status == ConnectionStatus.Connected)
				Mark(what, false, now);
		}

		private void OnLogEvent(object sender, LogEventArgs e)
		{
			try
			{
				if (e == null || !Watching())
					return;
				// NinjaTrader names each message the same way in every language; the English text is a fallback.
				string name = e.Name ?? string.Empty;
				string text = e.Message ?? string.Empty;
				if (name == "ServerDataHDSConnectionLost" || IsServerLine(text, "Connection lost to the", "Historical Data Server"))
					Mark(ServerPrefix + HistoryServer, true, DateTime.Now);
				else if (name == "ServerDataHDSConnectionRestored" || IsServerLine(text, "Connection restored to the", "Historical Data Server"))
					Mark(ServerPrefix + HistoryServer, false, DateTime.Now);
				else if (name == "ServerDataISConnectionLost" || IsServerLine(text, "Connection lost to the", "Information Server"))
					Mark(ServerPrefix + InfoServer, true, DateTime.Now);
				else if (name == "ServerDataISConnectionRestored" || IsServerLine(text, "Connection restored to the", "Information Server"))
					Mark(ServerPrefix + InfoServer, false, DateTime.Now);
			}
			catch (Exception ex) { ReportOnce(ex); }
		}

		private static bool IsServerLine(string text, string start, string server)
		{
			return text.StartsWith(start, StringComparison.Ordinal) && text.IndexOf(server, StringComparison.Ordinal) > 0;
		}

		private void Mark(string what, bool down, DateTime now)
		{
			object[] slot = GetSlot(false);
			if (slot == null)
				return;
			lock (slot[0])
			{
				if (!ReferenceEquals(slot[2], token))
					return;
				List<object[]> drops = (List<object[]>)slot[1];
				object[] open = null;
				foreach (object[] entry in drops)
					if ((string)entry[0] == what && (DateTime)entry[2] == DateTime.MinValue)
						open = entry;
				if (down && open == null)
				{
					drops.Add(new object[] { what, now, DateTime.MinValue });
					// Keep the list short: drop the oldest drops that are over.
					while (drops.Count > MaxDrops)
					{
						int oldest = drops.FindIndex(entry => (DateTime)entry[2] != DateTime.MinValue);
						if (oldest < 0)
							break;
						drops.RemoveAt(oldest);
					}
				}
				else if (!down && open != null)
					open[2] = now < (DateTime)open[1] ? (DateTime)open[1] : now;
			}
		}

		private static List<Connection> ConnectionsSnapshot()
		{
			List<Connection> list = new List<Connection>();
			lock (Connection.Connections)
				list.AddRange(Connection.Connections);
			return list;
		}

		private static string ConnectionName(Connection connection)
		{
			try
			{
				if (connection.Options != null && !string.IsNullOrEmpty(connection.Options.Name))
					return connection.Options.Name;
			}
			catch { }
			return "Connection";
		}

		private void ReportOnce(Exception ex)
		{
			if (errorReported)
				return;
			errorReported = true;
			try { NinjaTrader.Code.Output.Process("HTConnectionWatch: " + ex.Message, PrintTo.OutputTab1); } catch { }
		}

		#endregion

		#region Control Center menu

		protected override void OnWindowCreated(Window window)
		{
			if (!(window is NinjaTrader.Gui.ControlCenter))
				return;
			Start();
			if (stopped || clearItem != null)
				return;
			try
			{
				toolsMenu = ((NinjaTrader.Gui.ControlCenter)window).FindFirst("ControlCenterMenuItemTools") as NTMenuItem;
				if (toolsMenu == null)
					return;
				controlCenter	= window;
				clearSeparator	= new Separator();
				clearItem		= new NTMenuItem
				{
					Header	= "Clear Connection Drops",
					ToolTip	= "HTConnectionWatch: forget the connection drops that are over",
					Style	= Application.Current.TryFindResource("MainMenuItem") as Style
				};
				clearItem.Click += OnClearClick;
				toolsMenu.Items.Add(clearSeparator);
				toolsMenu.Items.Add(clearItem);
				// Stopped while the item was being added: take it off again.
				if (stopped)
					RemoveMenu();
			}
			catch (Exception ex) { ReportOnce(ex); }
		}

		protected override void OnWindowDestroyed(Window window)
		{
			if (window != null && ReferenceEquals(window, controlCenter))
				RemoveMenu();
		}

		private void OnClearClick(object sender, RoutedEventArgs e)
		{
			ClearDrops();
		}

		private void RemoveMenu()
		{
			try
			{
				if (toolsMenu != null)
				{
					if (clearItem != null && toolsMenu.Items.Contains(clearItem))
						toolsMenu.Items.Remove(clearItem);
					if (clearSeparator != null && toolsMenu.Items.Contains(clearSeparator))
						toolsMenu.Items.Remove(clearSeparator);
				}
				if (clearItem != null)
					clearItem.Click -= OnClearClick;
			}
			catch { }
			clearItem		= null;
			clearSeparator	= null;
			toolsMenu		= null;
			controlCenter	= null;
		}

		#endregion
	}
}
