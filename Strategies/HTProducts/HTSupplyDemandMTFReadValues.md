# HTSupplyDemandMTFReadValues

[Back to the script directory](../../README.md) | [View the source](HTSupplyDemandMTFReadValues.cs)

A sample strategy that reads the four values HTSupplyDemandMTF exposes, the
newest unbroken supply and demand zones, and prints them to the NinjaScript
Output window. It places no orders. Use it to see the name of each value in
code, and copy the reading pattern into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTSupplyDemandMTF. Without
HTSupplyDemandMTF installed, this file stops every NinjaScript from compiling;
remove it if you remove HTSupplyDemandMTF.

1. Save the complete [HTSupplyDemandMTFReadValues.cs](HTSupplyDemandMTFReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTSupplyDemandMTFReadValues`,
   and compile with **F5**.
4. Open the NinjaScript Output window, then run the strategy in the Strategy
   Analyzer on any instrument and intraday bar size (minute, second, tick,
   range or volume bars), or enable it on a chart with a Sim account. From
   the loaded history it prints the last completed session (see Settings),
   then, live, every zone change as it happens and one block for every
   session once it has closed. A session is as your trading hours
   define it; on a market that pauses after the close, the block prints when
   trading resumes.

## Settings

- **Sessions to print from history** (default 1): how many of the most recent
  completed sessions in the loaded history to print. 0 prints none; a larger
  number prints more, oldest first. They print once the history is done.
- **Print every bar (live only)** (default off): live, print the four values
  after every bar, not only at each session's close.
- The HTSupplyDemandMTF settings. Set them to match the indicator on your
  chart:
  - **Strength - Left** (default 48) and **Strength - Right** (default 4).
  - **Region Type** (default Wick).
  - **Use MTF** (default off): find the zones on a higher time frame instead
    of the chart's own bars. The higher time frame is set in the code, 15
    Minute, the indicator's default; see below to change it. Use it on charts
    with smaller bars than that: with larger chart bars, a change can show on
    a chart bar that closed before it happened.
  - **ZoneTickSize** (default 5): used with Region Type Tick.

Run live, it prints the kept sessions from history, then the latest values
with the zone changes of the session in progress, then each change and each
completed session after that.
If you enable it while the market is closed, the last bar loaded counts only
once trading resumes: the session that just ended shows first as the latest
values, and its Session complete block follows at the open.

## What it prints

Each block from history shows one completed session, labelled with its last
bar. Live blocks have no change list, since live changes print as they happen.

```text
HTSupplyDemandMTF  NQ 12-26  Session complete  Wick, 48, 4  (last bar 2026-11-17 16:00)
  Zone changes this session
    2026-11-17 09:50  Demand  26391.75 - 26366.50
    2026-11-17 10:15  Demand  26684.50 - 26658.50
    2026-11-17 15:55  Supply  27294.50 - 27238.50
  Newest unbroken zones
    SupplyHigh           27294.50   Top of the newest unbroken supply zone
    SupplyLow            27238.50   Bottom of the newest unbroken supply zone
    DemandHigh           26684.50   Top of the newest unbroken demand zone
    DemandLow            26658.50   Bottom of the newest unbroken demand zone
```

A zone change line shows the bar where the values changed and the zone's top
and bottom. These are the four values, under the indicator's own plot names:

| In code | What it is |
| --- | --- |
| `SupplyHigh` | Top of the newest unbroken supply zone |
| `SupplyLow` | Bottom of the newest unbroken supply zone |
| `DemandHigh` | Top of the newest unbroken demand zone |
| `DemandLow` | Bottom of the newest unbroken demand zone |

## Reading a value in your own strategy

1. **Create the indicator with the same settings as your chart,** in
   `State.DataLoaded`:

   ```csharp
   sd = _HTSupplyDemandMTF(true, 48, 4, HTSDMTFStyle.Wick, false, HTSDMTFPeriod.Minute, 15, 5);
   // in OnBarUpdate:
   double supplyLow = sd.SupplyLow[0];
   ```

   The arguments after `true` are Strength - Left, Strength - Right, Region
   Type, Use MTF, the MTF period type and value, and ZoneTickSize. Keep
   `true`: it is needed inside a strategy or Market Analyzer column.
2. **With Use MTF, add the higher time frame yourself.** A strategy that
   uses MTF must add the same series the indicator uses, in
   `State.Configure`: `AddDataSeries(BarsPeriodType.Minute, 15);`
   The zones then change when a 15-minute bar closes, so read after those
   bars too (`BarsInProgress == 1`), as the sample does. The chart's bars in
   between carry the latest values too.
3. **Skip a bar with no value.** Check `sd.SupplyHigh.IsValidDataPoint(0)`
   before reading, and keep the last values when there is none.

To use another higher time frame, change the two lines at the top of the
source (`MtfPeriodType` and `MtfPeriodValue`). The series the strategy adds
and the indicator both follow them. A strategy cannot change its series from
a setting, which is why it is set in the code.

## What the values mean

- **Newest, not nearest.** The values are the most recently formed zone of
  each kind that price has not broken. When that zone breaks, they go back to
  the one before it that is still unbroken, on the same bar. For the zone
  nearest to price, use the zones on the chart.
- **A zone appears when it is confirmed,** Strength - Right bars after the
  swing it starts from (higher time frame bars with Use MTF). The values
  change when that bar closes, never earlier.
- **0 means no unbroken zone of that kind:** none has formed yet, or every one
  has been broken. Never treat 0 as a price.
- **The values match an unedited chart.** Zones moved, merged or inserted by
  hand on the chart, or loaded from a zone file, are not in the strategy's
  copy.

## About the code

The strategy keeps the latest four values, notes every change, and reports
each completed session labelled with its last bar: live at its close (with
Use MTF, after the higher time frame bar that closes then), from history when
the next session begins. From history it keeps only the sessions it will
print. A backtest reports a session only once the test runs past its close:
to see a day's session, end the test on a later trading day, after the next
session has begun.
