// HTNCMA by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
// Market Analyzer net change column with settable colors.
#region Using declarations
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Data;
using NinjaTrader.Gui;
using NinjaTrader.NinjaScript;

#endregion

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public class HTNCMA : MarketAnalyzerColumn
	{
		// Frozen copies of the six color settings. ForeColor is set from market data
		// events and drawn by the grid, so the brushes it uses must be frozen.
		private Brush upSmallBrush;
		private Brush upMediumBrush;
		private Brush upLargeBrush;
		private Brush downSmallBrush;
		private Brush downMediumBrush;
		private Brush downLargeBrush;

		// The cell's text. The cell's value is the percent change, so sorting ranks the moves by size.
		private string cellText = string.Empty;

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description					= @"Displays percent and point net change from the prior close.";
				Name						= "HTNCMA";
				IsDataSeriesRequired			= false;
				DataType					= typeof(double);

				// Defaults suit a dark grid. A saved setup without these settings
				// loads with these same colors.
				UpSmallColor				= Brushes.Green;
				UpMediumColor				= Brushes.LimeGreen;
				UpLargeColor				= Brushes.Lime;
				DownSmallColor				= Brushes.Pink;
				DownMediumColor				= Brushes.Red;
				DownLargeColor				= Brushes.OrangeRed;
			}
			else if (State == State.Configure)
			{
				// Setups saved by an earlier version stored this column as text; keep it numeric.
				DataType					= typeof(double);
				CurrentValue				= double.MinValue;

				upSmallBrush				= FreezeBrush(UpSmallColor, Brushes.Green);
				upMediumBrush				= FreezeBrush(UpMediumColor, Brushes.LimeGreen);
				upLargeBrush				= FreezeBrush(UpLargeColor, Brushes.Lime);
				downSmallBrush				= FreezeBrush(DownSmallColor, Brushes.Pink);
				downMediumBrush				= FreezeBrush(DownMediumColor, Brushes.Red);
				downLargeBrush				= FreezeBrush(DownLargeColor, Brushes.OrangeRed);
			}
			else if (State == State.Realtime)
			{
				// Fill the cell straight away from the last known price, as NinjaTrader's own
				// Last price column does, instead of waiting for the next trade.
				if (Instrument != null && Instrument.MarketData != null && Instrument.MarketData.Last != null)
					Update(Instrument, Instrument.MarketData.Last.Price);
			}
		}

		protected override void OnMarketData(MarketDataEventArgs marketDataUpdate)
		{
			if (marketDataUpdate.IsReset)
			{
				SetNoValue();
				return;
			}

			if (marketDataUpdate.MarketDataType == MarketDataType.Last)
				Update(marketDataUpdate.Instrument, marketDataUpdate.Price);
			// The prior close can arrive after the last trade when data starts; fill the cell then too.
			else if (marketDataUpdate.MarketDataType == MarketDataType.LastClose && marketDataUpdate.Instrument.MarketData.Last != null)
				Update(marketDataUpdate.Instrument, marketDataUpdate.Instrument.MarketData.Last.Price);
		}

		// Works out the change from the prior close for one price and shows it.
		private void Update(NinjaTrader.Cbi.Instrument instrument, double price)
		{
			if (instrument.MarketData.LastClose == null)
			{
				SetNoValue();
				return;
			}

			double lastClose = instrument.MarketData.LastClose.Price;
			if (lastClose == 0 || lastClose == double.MinValue || double.IsNaN(lastClose) || double.IsInfinity(lastClose)
				|| price == double.MinValue || double.IsNaN(price) || double.IsInfinity(price))
			{
				SetNoValue();
				return;
			}

			double pointChange = price - lastClose;
			// Divide by the size of the close, so a rise stays positive even after a negative settlement.
			double percentChange = pointChange / Math.Abs(lastClose);
			string percentText = percentChange.ToString("+0.00%;-0.00%;0.00%");
			string pointText = instrument.MasterInstrument.FormatPrice(Math.Abs(pointChange));

			if (pointChange > 0)
				pointText = "+" + pointText;
			else if (pointChange < 0)
				pointText = "-" + pointText;

			cellText = percentText + "   " + pointText;
			ForeColor = GetChangeBrush(percentChange);
			CurrentValue = percentChange * 100;	// in percent, so a filter or condition of 2 means 2%
		}

		private void SetNoValue()
		{
			cellText = string.Empty;
			CurrentValue = double.MinValue;
		}

		// The grid shows this text; the value behind it stays the percent change, for sorting.
		public override string Format(double value)
		{
			return value == double.MinValue ? string.Empty : cellText;
		}

		// Under 1% uses the small color, 1% up to 2% the medium color, 2% and more the large color.
		private Brush GetChangeBrush(double percentChange)
		{
			double absolutePercentChange = Math.Abs(percentChange);
			bool isPositive = percentChange >= 0;

			if (absolutePercentChange < 0.01)
				return isPositive ? upSmallBrush : downSmallBrush;
			if (absolutePercentChange < 0.02)
				return isPositive ? upMediumBrush : downMediumBrush;

			return isPositive ? upLargeBrush : downLargeBrush;
		}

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

		#region Properties

		[XmlIgnore]
		[Display(Name = "Up under 1%", Order = 1, GroupName = "Colors")]
		public Brush UpSmallColor { get; set; }

		[Browsable(false)]
		public string UpSmallColorSerializable
		{
			get { return Serialize.BrushToString(UpSmallColor); }
			set { UpSmallColor = Serialize.StringToBrush(value); }
		}

		[XmlIgnore]
		[Display(Name = "Up 1% to 2%", Order = 2, GroupName = "Colors")]
		public Brush UpMediumColor { get; set; }

		[Browsable(false)]
		public string UpMediumColorSerializable
		{
			get { return Serialize.BrushToString(UpMediumColor); }
			set { UpMediumColor = Serialize.StringToBrush(value); }
		}

		[XmlIgnore]
		[Display(Name = "Up 2% and more", Order = 3, GroupName = "Colors")]
		public Brush UpLargeColor { get; set; }

		[Browsable(false)]
		public string UpLargeColorSerializable
		{
			get { return Serialize.BrushToString(UpLargeColor); }
			set { UpLargeColor = Serialize.StringToBrush(value); }
		}

		[XmlIgnore]
		[Display(Name = "Down under 1%", Order = 4, GroupName = "Colors")]
		public Brush DownSmallColor { get; set; }

		[Browsable(false)]
		public string DownSmallColorSerializable
		{
			get { return Serialize.BrushToString(DownSmallColor); }
			set { DownSmallColor = Serialize.StringToBrush(value); }
		}

		[XmlIgnore]
		[Display(Name = "Down 1% to 2%", Order = 5, GroupName = "Colors")]
		public Brush DownMediumColor { get; set; }

		[Browsable(false)]
		public string DownMediumColorSerializable
		{
			get { return Serialize.BrushToString(DownMediumColor); }
			set { DownMediumColor = Serialize.StringToBrush(value); }
		}

		[XmlIgnore]
		[Display(Name = "Down 2% and more", Order = 6, GroupName = "Colors")]
		public Brush DownLargeColor { get; set; }

		[Browsable(false)]
		public string DownLargeColorSerializable
		{
			get { return Serialize.BrushToString(DownLargeColor); }
			set { DownLargeColor = Serialize.StringToBrush(value); }
		}

		#endregion
	}
}
