# HTConnectionWatch

[Back to the script directory](../README.md) | [View the source](HTConnectionWatch.cs)

The add-on behind the [HTConnectionMA](../MarketAnalyzerColumns/HTConnectionMA.md)
Market Analyzer column. Install both files and follow that guide.

From the moment NinjaTrader starts, it remembers every connection drop: each
connection and its price feed, and NinjaTrader's historical data and
information servers. It changes nothing in NinjaTrader and places no orders.
Its one menu item, **Tools > Clear Connection Drops** in the Control Center,
forgets the drops that are over, which turns a yellow cell green at once.

## Calls

Another script can read the same record:

- `HTConnectionWatch.GetDrops()` returns every remembered drop, oldest first:
  `What` (a connection's name, `HDS` or `Info`), `Kind` (`Connection`,
  `PriceFeed` or `Server`), `Start`, `End`, and `Ongoing` while it is still
  down.
- `HTConnectionWatch.ClearDrops()` forgets the drops that are over and returns
  how many.
- `HTConnectionWatch.IsWatching` is true while the add-on is running.

If NinjaTrader reports that `HTConnectionWatch` already exists, another script
on your computer uses the same name. Remove one of them before compiling.
