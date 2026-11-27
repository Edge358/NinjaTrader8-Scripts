# HTPLwBLTimer

[Back to the script directory](../README.md) | [View the source](HTPLwBLTimer.cs)

A chart indicator combining a price line, a bar countdown and a data-timestamp
lag display. Each display can be switched on or off independently.

![Chart showing a yellow price line, a 1:49 bar countdown and a .081 lag reading near the latest bar, with HTLagMA in the Market Analyzer.](HTPLwBLTimer.png)

*Price line, bar countdown (1:49) and lag readout beside the latest bar. HTLagMA is also shown at the upper left. This older example image includes other indicators; only the price line, countdown and lag display belong to this chart example. It shows the earlier readout style, which used the opposite sign: the same reading now shows as `−0.081`, the computer's clock slightly behind the feed's.*

## What it shows

- A dashed yellow line extending right from the close of the last visible bar.
- A countdown for intraday time-based bars, such as minute bars.
- How late the market data is, in seconds: the platform clock compared with
  the timestamp of the latest trade, bid or ask update. When data stops
  arriving, the lag turns red and counts up until it starts again.

The price line follows the last visible bar when you scroll back. The countdown
uses the latest bar in the chart's loaded series, and the lag display uses the
latest received data. Those readouts do not turn into historical values when
you scroll back.

## Install and use

Requires NinjaTrader 8 Desktop. No HTech product is required.

1. Save the complete [HTPLwBLTimer.cs](HTPLwBLTimer.cs)
   source file, including its generated section.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Indicators` within the
   Documents folder used by your NinjaTrader installation. If this indicator
   is already installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTPLwBLTimer`, and compile
   with **F5**. Resolve any reported compile errors before adding it to a chart.
4. Open a chart's Indicators window, add `HTPLwBLTimer`, and apply it.
5. Start with a live minute chart and leave room to the right of the bars for
   the readout. Adjust **BarInfo Offset** if needed.

## Settings

| Group | Setting | Purpose and default |
| --- | --- | --- |
| BarInfo | Show Bar Lag | Display the timestamp difference. On. |
| BarInfo | Show Bar Timer | Display the countdown on intraday time-based bars. On. |
| BarInfo | BarInfo Font | Readout font. Bold Arial, size 14. |
| BarInfo | BarInfo Color | Readout text color. White. |
| BarInfo | BarInfo Offset | Horizontal spacing from the last visible bar. 50. |
| BarInfo | Lag Warning Seconds | A lag at least this long shows the warning color. 1. |
| BarInfo | Lag Alarm Seconds | A lag at least this long shows the alarm color, and this long with no new data starts the count. 2. |
| BarInfo | Lag Warning Color | Lag text color from Lag Warning Seconds up to Lag Alarm Seconds. Yellow. |
| BarInfo | Lag Alarm Color | Lag text color at Lag Alarm Seconds or more, and while counting. Red. |
| PriceLine | Show Price Line | Display the price line. On. |
| PriceLine | Price Line Color | Line color, dash style and width. Yellow, dashed, width 2. |
| PriceLine | PriceLine Offset | Distance to leave before the right end of the line. 0. |

## Alternate X/Y placement

![Alternate placement with the 2:20 countdown and .068 lag readout near the bottom of the chart, with HTLagMA at the upper left.](HTPLwBLTimer-XYPlacement.png)

*The countdown and lag readout are placed near the bottom of the chart instead
of beside the latest bar; the lag shows as `−0.068` in the current style. Both
screenshots are from the [original NexusFi
discussion](https://nexusfi.com/showthread.php?p=906697&t=61073#post906697) and include other chart tools.*

The supplied source uses `timeRecF.X` and `timeRecF.Y` in `OnRender` to position
the readout. The active assignments place it beside the last visible bar; the
commented alternative below them positions it relative to the chart panel's
width and height. Change those X/Y assignments to choose another position.
This is a source-code adjustment, not a separate placement setting in the
indicator's properties. **BarInfo Offset** adjusts the horizontal spacing in
the default bar-following placement.

## Reading the timer and lag

The bar countdown is only drawn for intraday time-based bars (not day, week or
month bars). It is blank once the latest bar's timestamp has passed. The timer and lag text require an active
NinjaTrader connection.

The lag calculation is **platform time minus the data's timestamp**. Trades,
bid updates and ask updates all count.

| Example | Meaning |
| --- | --- |
| `+0.125` | The newest data is 125 milliseconds late. |
| `−0.010` | The computer's clock is 10 milliseconds behind the feed's clock. Harmless at this size. |
| `+5.250` in red | No new data for about 5 seconds; the lag keeps counting, once a second, until data arrives. |
| `+1:05`, `+1:02:05` | The same count past a minute (minutes:seconds) or an hour (hours:minutes:seconds). |

Data cannot arrive before it happens, so a minus always means the two clocks
disagree, never that the data is early. Readings within about a tenth of a
second either way are normal; at that size the display cannot tell a little
feed delay from a little clock difference. Every reading carries its sign, so
the digits stay in place when the sign changes.

| Situation | Lag color |
| --- | --- |
| Under Lag Warning Seconds (default 1) | BarInfo Color. |
| From Lag Warning Seconds up to, but not including, Lag Alarm Seconds (default 2) | Lag Warning Color. |
| Lag Alarm Seconds or more | Lag Alarm Color. |
| No new data for Lag Alarm Seconds | Lag Alarm Color, counting up until data arrives. |

Colors use the size of the difference in either direction. During normal
trading the lag shows each update's delay and does not count, even when the
feed is steadily late. The count starts up to about a second after Lag Alarm
Seconds with no new data, and stops when data arrives again, at the latest
about a second later. A thinly traded contract can go a few
seconds without a trade or quote and turn red for a moment; that is real
silence, not a fault. During the daily maintenance break and over a weekend
with the connection up, the lag counts the whole time, so you can see how long
it has been.

A chart redraws when new data reaches it, not on a clock. When a second passes
without a redraw (the data is silent, for example), the indicator redraws the
chart once, so the lag, the count and the bar countdown keep moving. While the
chart redraws on its own, it adds nothing.

The countdown and the lag use NinjaTrader's clock, in the time zone set in
NinjaTrader's options, the same zone the bar times use. In Playback they follow
the playback clock, so the lag reads near zero there. Only live data updates
the lag; historical ticks from Tick Replay do not. The lag is empty until the
first live data arrives, and a feed reset empties it until data returns.

The lag needs a data feed that stamps its updates to the millisecond, as
Rithmic does. On a feed that stamps whole seconds, the reading includes
up to a second of rounding.

Settings saved with an earlier version of this indicator load with the default
1 and 2 seconds and the yellow and red lag colors.

For Windows clock settings and time-server guidance, see
[Clock synchronization for NinjaTrader](ClockSynchronization.md).

## About the code

`OnMarketData` records the latest update's timestamp and when it arrived, as
a `Stopwatch` reading. Updates that repeat the previous timestamp (one exchange
event often arrives as a trade, a bid and an ask) are skipped. With live data,
NinjaTrader's clock is read when the chart draws and by the refresh timer, not
per update, which keeps the indicator lighter than the earlier version; in
Playback, each update reads the playback clock. `OnRender` draws the line and
readout, with the lag in its warning or alarm color. A small timer on the chart
asks for a redraw when a second passes without one. It asks for nothing while
the chart redraws on its own or is minimized, only one last redraw to clear
the readout when the connection drops, and it stops when the indicator is
removed. `OnBarUpdate` is empty, so the default **Calculate: On bar close**
does not schedule `OnMarketData` or `OnRender`.

The readout is positioned beside the last visible bar. Comments in the source
also show an alternative text placement. The complete source retains
NinjaTrader's automatically generated section.

## Original discussion

Edge shared the example in the July 8 reply to
[Lag Timer for NT8 Market Analyzer on NexusFi](https://nexusfi.com/showthread.php?p=906697&t=61073#post906697).
That reply describes the chart version and names the `HTPLwBLTimer.zip` attachment.
