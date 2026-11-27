// HTTextBoxBindDemo by Edge358
// https://github.com/Edge358/NinjaTrader8-Scripts
// https://www.htech.net | https://www.youtube.com/@HtechNet
#region Using declarations
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Xml.Serialization;
using NinjaTrader.Gui.Chart;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
	public class HTTextBoxBindDemo : Indicator, INotifyPropertyChanged
	{
		private volatile string boxText = "44";
		private TextBox myTextBox;

		public event PropertyChangedEventHandler PropertyChanged;

		// The TextBox is bound to this. Typing changes it, and setting it in code changes the box.
		[Browsable(false)]
		[XmlIgnore]
		public string BoxText
		{
			get { return boxText; }
			set
			{
				boxText = value;
				if (PropertyChanged != null)
					PropertyChanged(this, new PropertyChangedEventArgs("BoxText"));
			}
		}

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Name		= "HTTextBoxBindDemo";
				Description	= "One TextBox bound both ways to a property.";
				Calculate	= Calculate.OnBarClose;
				IsOverlay	= true;
			}
			else if (State == State.DataLoaded)
			{
				if (ChartControl != null)
					ChartControl.Dispatcher.InvokeAsync(BuildTextBox);
			}
			else if (State == State.Terminated)
			{
				if (ChartControl != null)
					ChartControl.Dispatcher.InvokeAsync(RemoveTextBox);
			}
		}

		protected override void OnBarUpdate()
		{
			if (State != State.Realtime)
				return;

			// Code to box: the bar's range in ticks. Calculate decides how often:
			// On bar close = once per bar, On price change = every price change.
			BoxText = ((int)Math.Round((High[0] - Low[0]) / TickSize)).ToString();
		}

		private void BuildTextBox()
		{
			myTextBox = new TextBox
			{
				Width				= 60,
				HorizontalAlignment	= HorizontalAlignment.Right,
				VerticalAlignment	= VerticalAlignment.Top,
				Margin				= new Thickness(0, 10, 100, 0),
				HorizontalContentAlignment	= HorizontalAlignment.Center
			};

			myTextBox.SetBinding(TextBox.TextProperty, new Binding("BoxText")
			{
				Source				= this,
				Mode				= BindingMode.TwoWay,
				UpdateSourceTrigger	= UpdateSourceTrigger.PropertyChanged
			});

			myTextBox.PreviewKeyDown += OnBoxPreviewKeyDown;
			UserControlCollection.Add(myTextBox);
		}

		private void RemoveTextBox()
		{
			if (myTextBox == null)
				return;

			myTextBox.PreviewKeyDown -= OnBoxPreviewKeyDown;
			BindingOperations.ClearBinding(myTextBox, TextBox.TextProperty);
			UserControlCollection.Remove(myTextBox);
			myTextBox = null;
		}

		// The chart grabs typed keys to open its instrument selector.
		// Insert the character ourselves and mark the key handled so the chart never sees it.
		private void OnBoxPreviewKeyDown(object sender, KeyEventArgs e)
		{
			// Numbers only: swallow letters and spaces, Shift included, so they never reach the chart.
			// Ctrl and Alt combinations pass, so Ctrl+A, Ctrl+C and Ctrl+V still work in the box.
			bool ctrlOrAlt = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) != 0;
			if (!ctrlOrAlt && ((e.Key >= Key.A && e.Key <= Key.Z) || e.Key == Key.Space))
			{
				e.Handled = true;
				return;
			}

			if (Keyboard.Modifiers != ModifierKeys.None)
				return;

			string ch = null;
			if (e.Key >= Key.D0 && e.Key <= Key.D9)
				ch = ((int)(e.Key - Key.D0)).ToString();
			else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
				ch = ((int)(e.Key - Key.NumPad0)).ToString();
			else if (e.Key == Key.OemPeriod || e.Key == Key.Decimal)
				ch = ".";
			else if (e.Key == Key.OemMinus || e.Key == Key.Subtract)
				ch = "-";

			if (ch == null)
				return;

			int pos = myTextBox.SelectionStart;
			myTextBox.SelectedText = ch;
			myTextBox.Select(pos + 1, 0);
			e.Handled = true;
		}
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private HTTextBoxBindDemo[] cacheHTTextBoxBindDemo;
		public HTTextBoxBindDemo HTTextBoxBindDemo()
		{
			return HTTextBoxBindDemo(Input);
		}

		public HTTextBoxBindDemo HTTextBoxBindDemo(ISeries<double> input)
		{
			if (cacheHTTextBoxBindDemo != null)
				for (int idx = 0; idx < cacheHTTextBoxBindDemo.Length; idx++)
					if (cacheHTTextBoxBindDemo[idx] != null &&  cacheHTTextBoxBindDemo[idx].EqualsInput(input))
						return cacheHTTextBoxBindDemo[idx];
			return CacheIndicator<HTTextBoxBindDemo>(new HTTextBoxBindDemo(), input, ref cacheHTTextBoxBindDemo);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.HTTextBoxBindDemo HTTextBoxBindDemo()
		{
			return indicator.HTTextBoxBindDemo(Input);
		}

		public Indicators.HTTextBoxBindDemo HTTextBoxBindDemo(ISeries<double> input )
		{
			return indicator.HTTextBoxBindDemo(input);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.HTTextBoxBindDemo HTTextBoxBindDemo()
		{
			return indicator.HTTextBoxBindDemo(Input);
		}

		public Indicators.HTTextBoxBindDemo HTTextBoxBindDemo(ISeries<double> input )
		{
			return indicator.HTTextBoxBindDemo(input);
		}
	}
}

#endregion
