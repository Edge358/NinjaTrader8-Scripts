# HTConnectionMA

[Back to the script directory](../README.md) | [View the source](HTConnectionMA.cs) | [The add-on it needs](../AddOns/HTConnectionWatch.md)

A Market Analyzer column that tells you at a glance whether a connection is
down: your broker or data connection, its price feed, or NinjaTrader's
historical data server. Each has its own color and a running count. When
everything is back, the cell stays yellow for a few minutes with what dropped
and when, so a short drop is not missed.

It works with any connection NinjaTrader supports (Rithmic, CQG, Kinetick,
Tradovate and the rest) and needs no HTech product. It needs the small
[HTConnectionWatch](../AddOns/HTConnectionWatch.md) add-on, which does the
watching from the moment NinjaTrader starts.

![The HTConnectionMA column in its four alert colors: red RithmicNTB 0:01 for a lost connection, dark red RithmicNTB 0:01 for a lost price feed, pink HDS 0:05 for the history server, and yellow RithmicNTB 06:28 once everything is back.](HTConnectionMA.png)

*The four alert colors, one per row. With nothing down the cell reads `OK` in
green.*

![A working Market Analyzer with NQ and ES rows; the last column, renamed X and as narrow as the others, reads OK in green on every row.](HTConnectionMA-Analyzer.png)

*In a working Market Analyzer: the last column, renamed `X` and kept narrow.
Only the color matters; when something drops, the whole cell turns red, dark
red, pink or yellow.*

## Reading the cell

| Cell | Meaning |
| --- | --- |
| `OK` in green | Nothing is down. |
| Red, `RithmicNTB 0:42` | A connection is lost, counting up. The name is the connection's name in your Connections list. |
| Dark red, `RithmicNTB 0:42` | Only that connection's price feed is lost, counting up. |
| Pink, `HDS 0:12` | NinjaTrader's historical data server is down, counting up. |
| Yellow, `HDS 10:05` | Everything is back. The latest drop and when it started, with the date when that was an earlier day. Turns green after Recovered minutes (default 5). |
| `No watch` on red | The HTConnectionWatch add-on is not running, so nothing is being watched. |

When two things are down at once, the cell shows the worst: a lost connection,
then a lost price feed, then the server.

**Why the colors differ.** A lost connection can stop live prices and order
routing; a lost price feed stops prices while orders may still go through. The
historical data server is where charts load their history from; live bars do
not come from it. A chart that was already running keeps its data through a
server drop. The risk is a chart opened or reloaded during those seconds, which
can load short. Most server drops last about ten seconds and NinjaTrader moves
to another server by itself.

**A drop ends only when the connection is back.** NinjaTrader often gives up on
a lost connection and disconnects it. The cell then stays red until you
reconnect.

## Clearing yellow sooner

In the Control Center, choose **Tools > Clear Connection Drops** to turn a
yellow cell green before its minutes run out. Anything still down stays.

## Alerts

The cell's value is a number the Market Analyzer can sort and test: 0 green,
1 yellow, 2 pink, 3 dark red, 4 red (-1 if the add-on is not running). A
Market Analyzer alert on this column, for example "greater than or equal to 2",
can play a sound the moment something drops.

## Install and use

1. Save both files: [HTConnectionWatch.cs](../AddOns/HTConnectionWatch.cs) and
   [HTConnectionMA.cs](HTConnectionMA.cs).
2. Place `HTConnectionWatch.cs` in `Documents\NinjaTrader 8\bin\Custom\AddOns`
   and `HTConnectionMA.cs` in
   `Documents\NinjaTrader 8\bin\Custom\MarketAnalyzerColumns`, within the
   Documents folder used by your NinjaTrader installation. The column does not
   compile without the add-on.
3. Open NinjaTrader's NinjaScript Editor and compile with **F5**. Resolve any
   compile errors before use.
4. From the Control Center, open **New > Market Analyzer**, or use one you
   already have. Right-click inside it and choose **Columns**, then add
   **HTConnectionMA** from the available list. Widen it to read the text, or
   rename it and keep it narrow if the color is all you need.
5. One row is enough. Every row shows the same thing, because the drops belong
   to NinjaTrader, not to the row's instrument.

This is a custom Market Analyzer column. Do not install it in Indicators or
select the generic Indicator column to load it. NinjaTrader's
[Working with Columns guide](https://ninjatrader.com/support/helpguides/nt8/working_with_columns.htm)
explains the column controls.

## Settings

| Setting | Purpose |
| --- | --- |
| Historical data server | Show drops of NinjaTrader's historical data server. Default: on. |
| Information server | Show drops of NinjaTrader's information server, `Info` in the cell (pink while down). Default: off. |
| Recovered minutes | How long the cell stays yellow after a drop is over. 0 turns green at once. Default: 5. |
| OK color | Text color when nothing is down. Default: lime green; on a light grid, pick a darker green. |
| Connection down color | Background while a connection is lost. Default: red. Text stays white. |
| Price feed down color | Background while a price feed is lost. Default: dark red. Text stays white. |
| Server down color | Background while a NinjaTrader server is down. Default: pink. Text stays black. |
| Recovered color | Background for Recovered minutes after a drop. Default: gold. Text stays black. |

![The column's properties: the Colors group with OK, connection down, price feed down, server down and recovered colors; the Watch group with Historical data server checked, Information server unchecked and Recovered minutes 5; then NinjaTrader's own Setup, Visual and Conditions groups, with the label X.](HTConnectionMA-Settings.png)

*The column's settings at their defaults, renamed `X` under Setup > Label.
Setup, Visual and Conditions are NinjaTrader's own column settings.*

**Information server** is off by default. It is a separate NinjaTrader server
that carries no prices or chart history, and NinjaTrader does not always log
when it comes back, so with this on the cell can stay pink until NinjaTrader
restarts.

## Limits

- The record starts when NinjaTrader starts. Drops before that are not known.
- A connection you disconnect yourself is not a drop. Only a connection
  NinjaTrader reports lost counts.
- A connection lost and never reconnected stays red until you reconnect it or
  restart NinjaTrader.
- NinjaTrader's log keeps every drop with its exact times; the cell shows only
  one drop at a time.
- The historical data server is watched through the messages NinjaTrader
  writes to its log when that server drops and comes back.

## About the code

`HTConnectionWatch` listens to NinjaTrader's connection status updates and log
messages and keeps one list of drops: what dropped, when, and when it came
back. It keeps that list in plain .NET types in the application domain, so a
NinjaScript compile neither loses it nor makes two copies record twice: the
newest compiled copy takes over and the older one stops listening. The column
reads that list once a second on a timer, picks the color and text, and draws
them centered in the grid's own font (the drawing and grid-font code is the
same as in [HTLagMA](HTLagMA.md)). Times use the computer's clock, so Playback
does not move them.
