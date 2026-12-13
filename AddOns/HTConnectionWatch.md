# HTConnectionWatch

[Back to the script directory](../README.md) | [View the source](HTConnectionWatch.cs)

HTConnectionWatch monitors connections, price feeds and NinjaTrader's
historical data and information servers. It runs automatically and
places no orders.

## Which column do I need?

| What you want to see | Market Analyzer column |
| --- | --- |
| One warning across all connections, with elapsed time and a recovery reminder | [HTConnectionMA](../MarketAnalyzerColumns/HTConnectionMA.md) |
| Live lag for each instrument with connection warnings behind the reading | [HTLagConMA](../MarketAnalyzerColumns/HTLagConMA.md) |

## Install once

Both columns use [HTConnectionWatch.cs](HTConnectionWatch.cs).
Follow the [installation steps](../README.md#installing-a-script) and
place the add-on in `AddOns` before installing either column in
`MarketAnalyzerColumns`. If you already have the add-on, keep one copy
under its original name. A second copy can prevent compilation.

The add-on has no display of its own. Add the column you want to
Market Analyzer. If the monitor is inactive, HTConnectionMA shows
`No watch` and HTLagConMA shows `NW`. A disconnected feed alone does
not stop monitoring.

## What the monitor remembers

Monitoring begins when the add-on starts. Each reported loss remains
active until NinjaTrader reports that service has returned. A manual
disconnect alone does not count as a loss.

Both columns share the same history. The end of a recovery reminder
does not erase a drop. When a new drop brings the total above 200,
the monitor removes the oldest completed drops first. Active drops
always stay on the list, even if there are more than 200 of them.
Restarting NinjaTrader clears the history.

## For script authors

- `HTConnectionWatch.IsWatching` tells you whether monitoring is active.
- `HTConnectionWatch.GetDrops()` returns the retained drops, oldest first.
  Each entry has a name (`What`), a `Kind` of `Connection`, `PriceFeed`
  or `Server`, local `Start` and `End` times, and an `Ongoing` flag.
  Server names are `HDS` and `Info`. Check `Ongoing` before using `End`.
- `HTConnectionWatch.ClearDrops()` removes completed drops for **all**
  readers and returns the number removed. It leaves active drops in
  place. Clearing completed drops also clears the recovery reminder.
