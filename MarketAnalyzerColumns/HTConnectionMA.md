# HTConnectionMA

[Back to the script directory](../README.md) | [View the source](HTConnectionMA.cs) | [The add-on it needs](../AddOns/HTConnectionWatch.md) | [Watch it being built](https://youtu.be/eOrlvd_9Sp4)

HTConnectionMA shows connection problems across NinjaTrader. Every row
shows the same warning, so one row is enough. While a connection is down
you see its name and how long it has been down. After recovery,
the cell shows the start time of the drop. This reminder lasts five
minutes by default.

You need **HTConnectionMA** and [HTConnectionWatch](../AddOns/HTConnectionWatch.md).
If you already use HTLagConMA, you have the add-on.
See [Install and use](#install-and-use).

![Four examples. Red and dark red show one second down, pink shows five seconds down, and gold shows a drop that started at 06:28.](HTConnectionMA.png)

*These examples show separate events. On pink, `0:05` means five seconds
down. On gold, `06:28` is the local time the drop started.*

![NQ and ES have different lag readings, while both rows show OK in the column labeled X.](HTConnectionMA-Analyzer.png)

*The last column is HTConnectionMA with the label `X`. It shows `OK` on
both rows. The separate Lag column has a different reading for each
instrument.*

## Reading the cell

| Default display | Meaning | Alert value |
| --- | --- | --- |
| Green `OK` | No watched drop or recovery reminder is active. | 0 |
| Red, `RithmicNTB 0:42` | A connection has been down for 42 seconds. | 4 |
| Dark red, `RithmicNTB 0:42` | The price feed has been down for 42 seconds. | 3 |
| Hot pink, `HDS 0:12` | The historical data server connection has been down for 12 seconds. An information server warning uses `Info` if enabled. | 2 |
| Gold, `HDS 10:05` | Service is back. The most recently restored connection dropped at 10:05. An earlier day also shows the date. | 1 |
| Red, `No watch` | The add-on is inactive. | -1 |

**When several connections drop**, a connection loss takes priority over
a price feed loss, then a server loss. For two drops of the same kind,
the one that has been down longer appears first. The recovery reminder
appears only after all watched drops have ended.

**Live prices can continue during a historical server outage.** A chart
that needs data from that server may load with gaps. The column reports
the connection status. It cannot verify that chart history is complete.

## Alerts

Use the values in the table for [Market Analyzer alerts](https://ninjatrader.com/support/helpguides/nt8/configuring_alerts.htm).
For example, `>= 2` covers all watched outages. It excludes the recovery
reminder and `No watch`. Use `= -1` to check for an inactive monitor.

For a lag reading and a warning specific to each instrument's feed, see
[HTLagConMA](HTLagConMA.md). Its alert values are seconds.

## Install and use

1. Save [HTConnectionWatch.cs](../AddOns/HTConnectionWatch.cs) and
   [HTConnectionMA.cs](HTConnectionMA.cs). You need only one copy of the
   add-on, even if you use both connection columns.
2. Follow the [installation steps](../README.md#installing-a-script).
   Put the add-on in `AddOns` first, then the column in
   `MarketAnalyzerColumns`. The column needs the add-on to compile.
3. Add **HTConnectionMA** directly to your Market Analyzer with at least
   one instrument row. Widen the column to see the name and time, or
   keep it narrow if you only want the color. See NinjaTrader's
   [Working with Columns](https://ninjatrader.com/support/helpguides/nt8/working_with_columns.htm).

## Settings

| Setting | Purpose |
| --- | --- |
| Historical data server | Show `HDS` warnings. On by default. |
| Information server | Show `Info` warnings. Off by default. |
| Recovered minutes | Show the reminder for 5 minutes by default. Set to 0 to skip it. The range is 0 to 1,440 minutes. |
| OK color | Lime green text by default. A darker green may be easier to read on a light grid. |
| Connection down color | Red background by default. Text stays white. |
| Price feed down color | Dark red background by default. Text stays white. |
| Server down color | Hot pink background by default. Text stays black. |
| Recovered color | Gold background by default. Text stays black. |

![HTConnectionMA settings with the historical data server enabled, the information server disabled and Recovered minutes set to 5.](HTConnectionMA-Settings.png)

*Default colors and monitoring settings. The example uses `X` as the
column label.*

## Limits

- The column can only show drops recorded since the monitor started.
- A manual disconnect alone does not count as a drop. If NinjaTrader
  reports a loss first and then disconnects, the warning remains until
  the connection returns or NinjaTrader restarts.
- If the information server is enabled and NinjaTrader never reports
  its return, the warning can remain until NinjaTrader restarts.
- Times follow your computer's local clock, including during Playback.
