# HTLagMA

[Back to the script directory](../README.md) | [View the source](HTLagMA.cs)

A Market Analyzer column that shows how late each instrument's market data is,
in seconds, by comparing the data's timestamp with the NinjaTrader platform
clock. Once a trade or quote arrives during an open session, a pause in updates can start the silence count.
It works on its own; no HTech product or chart indicator is required.

![Market Analyzer with seven futures and the HTLagMA column: six front months read a few thousandths of a second in green, and the far-month NQ 06-27 counts up in red at +2.956.](HTLagMA-Analyzer.png)

*Six front-month futures read a few thousandths of a second. The far-month NQ
06-27, a thinly traded contract, has had no new data for almost three seconds,
so its cell is red and counting.*

<a id="what-the-number-means"></a>

## Reading the Lag cell

The calculation is **platform time minus the data's timestamp**. Trades, bid
updates and ask updates all count.

| Example | Meaning |
| --- | --- |
| `NC` | No current reading. The row is starting, its price feed or schedule is unavailable, or it is waiting for a fresh trade or quote after a reset or session open. |
| `EC` | The price feed is connected and the instrument's Trading Hours schedule shows the exchange is closed. |
| `+0.125` | The newest data is 125 milliseconds late. |
| `-0.010` | The computer's clock is 10 milliseconds behind the feed's clock. Harmless at this size. |
| `+2.956` on red | With the default settings, the latest update was 2.956 seconds late or the silence count has reached 2.956 seconds. |
| `+1:05`, `+1:02:05` | The same count past a minute (minutes:seconds) or an hour (hours:minutes:seconds). |

Data cannot arrive before it happens, so a minus always means the two clocks
disagree, never that the data is early. The data's timestamp comes from the
exchange or the feed's servers, which keep very precise time; Windows usually
keeps the computer's clock only within a few hundredths of a second. The
reading is the real delay less however far the computer's clock runs slow: a
10-millisecond delay on a clock 30 milliseconds slow reads `-0.020`.

Readings within about a tenth of a second either way are normal. At that size
the column cannot tell a little feed delay from a little clock difference.

Under a minute, the display shows a sign and three decimal places. Every
reading carries its sign, plus or minus, so the digits stay in place when the
sign changes. Sorting and Market Analyzer conditions use numeric readings in seconds. The status labels carry no lag measurement. The font follows the Market Analyzer grid's font settings.

## Colors and the count

| Situation | Display |
| --- | --- |
| `NC` or `EC` | Red text on the normal grid background. |
| Delay under Warning seconds (default 1) | Lime-green text on the normal grid background. |
| Delay from Warning seconds up to, but not including, Alarm seconds (default 2) | Black text on a yellow background. |
| Delay of Alarm seconds or more | White text on a red background. |
| Updates stop for Alarm seconds after a reading in an open session | White text on the alarm background (red by default). The count continues until updates resume, the feed disconnects, or the session closes. |

Colors use the size of the difference in either direction. During normal
trading the cell shows each update's delay and does not count, even when the
feed is steadily late. The count starts only after Alarm seconds with no new
data and stops as soon as data arrives again. A backward clock correction within the same session preserves the current reading and the silence count.

## Install and use

1. Save the complete [HTLagMA.cs](HTLagMA.cs) file.
2. Place the file in `Documents\NinjaTrader 8\bin\Custom\MarketAnalyzerColumns`
   within the Documents folder used by your NinjaTrader installation. If
   `HTLagMA.cs` is already installed, keep a backup outside the Custom folder
   and replace the existing file instead of adding a duplicate.
3. Open NinjaTrader's NinjaScript Editor, open `HTLagMA` under Market Analyzer
   Columns, and compile with **F5**. Resolve any compile errors before use.
4. From the Control Center, open **New > Market Analyzer**. Right-click inside
   it and choose **Columns**. Add **HTLagMA** directly from the available list.
   Keep the Instrument column first and place HTLagMA after it.
5. Add instruments and connect to their market data. The values update when
   trades or bid and ask updates arrive for those instruments.

This is a custom Market Analyzer column. Do not install it in Indicators or
select the generic Indicator column to load it. No template is needed or
included. NinjaTrader's [Working with Columns guide](https://ninjatrader.com/support/helpguides/nt8/working_with_columns.htm)
explains the column controls.

## Settings

| Setting | Purpose |
| --- | --- |
| Warning seconds | A delay at least this long shows the warning color. Default: 1. |
| Alarm seconds | A delay at least this long shows the alarm color, and this long with no new data starts the count. Default: 2. |
| PosColor | Numeric text color below Warning seconds. Default: lime green. |
| WarningColor | Background from Warning seconds up to Alarm seconds. Default: yellow. Text stays black. |
| NegColor | Background at Alarm seconds or more, and while counting. Default: red. Text stays white. |
| BarsBack | Retained setting with no effect on this column's calculation. |

Despite their names, PosColor and NegColor do not represent positive and negative
numbers. Only each Stroke setting's brush is used; line width and dash style do
not affect the cell. If Alarm seconds is not above Warning seconds, the yellow
warning never shows.

A saved setup that predates the warning and alarm settings uses their defaults of 1 and 2 seconds.

## Limits

This is a timestamp comparison, not a direct network-delay measurement. Feed
timestamps and the computer's clock both affect it. If the computer's clock is
behind the feed's by more than a fraction of a second, every delay reading
shifts by that amount; the count never reads less than the time since data
last arrived. The count is how old the newest data is: the time since data last
arrived plus how late it was when it arrived. It starts after Alarm seconds
with no new data, whatever the clocks say, and a clock change or
daylight-saving change does not move it.

A quiet instrument counts too. A thinly traded contract, such as a far month,
can go a few seconds without a new trade or quote and turn red for a moment;
that is real silence, not a fault. Front-month futures update many times a
second and usually show small lag readings. The instrument's full Trading Hours schedule covers the daily break, weekends and the holidays in its template.

The row starts at `NC`. If you connect during a closure, `EC` can appear before the first quote. At the scheduled reopen, `EC` clears. The row shows `NC` until a fresh trade, bid or ask from the new session supplies a lag reading. If NinjaTrader switches price feeds during the session, the first fresh update from the replacement feed supplies its lag reading.

Use live market data to assess current delay. Historical or replayed
timestamps should not be interpreted as current live-feed delay.

For Windows clock settings and time-server guidance, see
[Clock synchronization for NinjaTrader](../Indicators/ClockSynchronization.md).

## About the code

`OnMarketData` records the newest data timestamp and the latest update's
delay. Updates that repeat the previous timestamp (one exchange event often
arrives as a trade, a bid and an ask) are skipped, which keeps the column light. A timer refreshes the cell four times a second: it shows the latest
delay, or the count once no update has arrived for Alarm seconds (timed with a
`Stopwatch`, so clock changes do not affect it), and sets the colors to match. It starts when the row goes live and stops when the column is removed. The timer checks the next scheduled opening or closing against the platform clock. `CurrentValue` remains numeric. `OnRender` draws the centered text and
background; `Format` returns an empty string to suppress the default text. The
grid-font helper finds the owning Market Analyzer grid so its font can be used.

The complete column source has no indicator-style NinjaScript-generated wrapper
section. Nothing has been removed from the bottom of the file.

## Original discussion

Edge shared the earlier example in
[Lag Timer for NT8 Market Analyzer on NexusFi](https://nexusfi.com/showthread.php?t=61073).
That post describes a ZIP and a template. This collection supplies the current
standalone source and installation steps above.

![Earlier HTLagMA Market Analyzer example alongside a chart with a price line, bar countdown and lag readout.](HTLagMA.png)

*The earlier example in the Market Analyzer at the upper left, from the
[original NexusFi discussion](https://nexusfi.com/showthread.php?t=61073).
Other chart tools are also visible.*

Compared with the early forum example, this version counts bid and ask updates
as well as trades, shows plus for late data, counts up when data stops, and
adds centered rendering, grid-font support, adjustable warning and alarm
seconds, a yellow warning background, a red alarm background and reset
handling. It is not an unchanged copy of the early forum example.
