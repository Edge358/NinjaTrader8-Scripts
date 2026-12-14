# HTLagConMA

[Back to the script directory](../README.md) | [View the source](HTLagConMA.cs) | [The add-on it needs](../AddOns/HTConnectionWatch.md) | [Watch it being built](https://youtu.be/7Auum2HWnKM)

HTLagConMA combines live lag and connection warnings in one Market Analyzer
cell per instrument. The number shows how late the latest trade or quote
was. The background can warn you of a connection problem even while live
prices are updating.

You need **HTLagConMA** and **HTConnectionWatch**. If you already use
HTConnectionMA, you have the add-on. See [Install and use](#install-and-use).

![Example readings for normal lag, warning, alarm, silence, three outages and the three status codes](HTLagConMA.png)

*These are separate examples. In the pink cell, `+0.013` means the latest
update was 13 milliseconds late. NinjaTrader has lost its connection to
the historical data server, but live prices are still arriving.*

## Reading the cell

The number is in seconds. A plus sign means the data is late. A small
minus sign can mean your [computer clock](../Indicators/ClockSynchronization.md)
is behind the feed. Use live data to judge current lag.

| Default appearance | Meaning |
| --- | --- |
| Lime green on the usual background | Lag is below the warning threshold. |
| Yellow | Lag is at least 1 second but less than 2 seconds in either direction. |
| Orange | Lag is at least 2 seconds in either direction, or no fresh update has arrived for 2 seconds after a reading. |
| Red | The row's connection was lost. |
| Dark red | The row's price feed was lost. |
| Hot pink | NinjaTrader lost its historical data server connection. This warning applies to all rows. |

**When the number counts up.** After the first trade, bid or ask of an
open session, a pause can turn the cell orange. The count shows how old
the latest data is. For example, `+1:12` means one minute and 12 seconds.
At one hour the display switches to hours, minutes and seconds. A quiet
contract can count up even when its feed is connected.

| Code | Meaning |
| --- | --- |
| `NC` | No current reading. The row may be waiting for a feed or the first new quote or trade after a reset or session open. |
| `EC` | The instrument's trading hours show a scheduled closure. |
| `NW` | No Watch. The add-on is inactive. This code takes the place of the usual reading. |

A manual disconnect can leave the row at `NC`. With the default colors,
a red or dark red background means NinjaTrader reported a loss.

## With more than one connection

A drop on an unrelated feed leaves the row alone. If a backup takes over,
the original feed warning clears when the backup delivers a fresh trade
or quote. If the row starts without an identifiable feed, it can show `NC`
without a connection color.

When warnings overlap, a connection loss comes first, then a price feed
loss, then a historical server loss. The lag colors return as soon as
all applicable warnings clear. There is no recovery reminder in this
column.

**A normal lag reading cannot confirm that earlier data is complete.**
If a chart needs history from an unavailable server, opening or reloading
it may leave gaps even while live quotes are arriving.

## Install and use

1. Save [HTConnectionWatch.cs](../AddOns/HTConnectionWatch.cs) and
   [HTLagConMA.cs](HTLagConMA.cs). One copy of the add-on is enough.
   You can use this column without HTLagMA or HTConnectionMA.
2. Follow the [installation steps](../README.md#installing-a-script).
   Put the add-on in `AddOns` first, then the column in
   `MarketAnalyzerColumns`. The column needs the add-on to compile.
3. Add **HTLagConMA** directly to your Market Analyzer. Add a row for
   each instrument you want to watch. See NinjaTrader's
   [Working with Columns](https://ninjatrader.com/support/helpguides/nt8/working_with_columns.htm).

## Settings and alerts

| Setting | Default | What it controls |
| --- | --- | --- |
| Warning seconds | 1 | When the lag warning begins. Keep this below Alarm seconds. |
| Alarm seconds | 2 | How much lag or silence triggers the alarm. |
| Normal text | Lime green | The usual lag reading. |
| Lag warning / Lag alarm | Yellow / Orange | The two lag backgrounds. |
| Connection lost / Price feed lost | Red / Dark red | Warnings for the row's feed. |
| Historical server lost | Hot pink | The historical data warning across all rows. |

**Sorting and alerts use signed seconds.** A pink `+0.013` still has a
value of `0.013`. A condition of `>= 2` covers data at least two seconds
late. It will miss a reading of `-2` even though the background can turn
orange. The count stays in seconds, so `+1:12` has a value of `72`.
`NC` and `EC` have no lag reading. While `NW` is visible, a live lag
value can still be available to alerts.

For alerts on connection drops or a reminder after service returns, use
[HTConnectionMA](HTConnectionMA.md). For lag alone,
[HTLagMA](HTLagMA.md) works without the add-on.
