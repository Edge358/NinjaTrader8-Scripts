# HTPriceTimesPlusReadValues

[Back to the script directory](../../README.md) | [View the source](HTPriceTimesPlusReadValues.cs)

A sample strategy that reads every level HTPriceTimesPlus exposes and prints
them to the NinjaScript Output window. It places no orders. Use it to see the
name of each level in code, and copy the reading pattern into your own
strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTPriceTimesPlus. Without HTPriceTimesPlus
installed, this file stops every NinjaScript from compiling; remove it if you
remove HTPriceTimesPlus.

1. Save the complete [HTPriceTimesPlusReadValues.cs](HTPriceTimesPlusReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTPriceTimesPlusReadValues`,
   and compile with **F5**.
4. Open the NinjaScript Output window, then run the strategy in the Strategy
   Analyzer on any instrument and bar size, or enable it on a chart with a Sim
   account. From the loaded history it prints the last completed session (see
   Settings), then, live, one block for every session once its last bar has
   closed. A session is as your trading hours define it; on a market that
   pauses after the close, the block prints when trading resumes.

## Settings

- **Sessions to print from history** (default 1): how many of the most recent
  completed sessions in the loaded history to print. 0 prints none; a larger
  number prints more, oldest first. They print once the history is done.
- **Print every minute (live only)** (default off): live, print every level
  after every minute, not only at each session's close.
- The six HTPriceTimesPlus settings: Start Time 1, 2, 3 and Rolling Days 1, 2,
  3. Set them to match the indicator on your chart.

Run live, it prints the kept sessions from history, then the latest values,
then one block for every session after that.

## What it prints

Each block shows one completed session, labelled with its closing minute:

```text
HTPriceTimesPlus  NQ 12-26  Session complete  (last 1-minute bar 2026-11-16 16:00)
  Start times
    CurrentTime1         EOpen         27669.25   Today's price at Start Time 1
  ...
  Day
    PriorHigh            PDH           28607.75   Prior day high
  ...
```

Each line has the name you use in code, the level's name on the chart, its
value and what it is. These are all 35:

| Group | In code | On the chart | What it is |
| --- | --- | --- | --- |
| Start times | `CurrentTime1`, `CurrentTime2`, `CurrentTime3` | `EOpen`, `COpen`, `AOpen` | Today's price at Start Time 1, 2, 3 |
| Start times | `PriorTime1`, `PriorTime2`, `PriorTime3` | `PEOpen`, `PCOpen`, `PAOpen` | The prior day's price at Start Time 1, 2, 3 |
| Overnight | `GlobexHigh`, `GlobexLow` | `CGH`, `CGL` | Overnight high and low, up to Start Time 1 |
| Day | `CurrentDayHigh`, `CurrentDayLow` | `CDH`, `CDL` | Current day high and low so far |
| Day | `PriorHigh`, `PriorLow`, `PriorClose` | `PDH`, `PDL`, `PDC` | Prior day high, low, close |
| Day | `PreviousClose` | `PPDC` | Close of the day before the prior day |
| Week | `CurrentWeekHigh`, `CurrentWeekLow` | `CWH`, `CWL` | Current week high and low so far |
| Week | `PriorWeekHigh`, `PriorWeekLow`, `PriorWeekClose` | `PWH`, `PWL`, `PWC` | Prior week high, low, close |
| Month | `CurrentMonthHigh`, `CurrentMonthLow` | `CMH`, `CML` | Current month high and low so far |
| Month | `PriorMonthHigh`, `PriorMonthLow`, `PriorMonthClose` | `PMH`, `PML`, `PMC` | Prior month high, low, close |
| Contract | `CurrentContractHigh`, `CurrentContractLow` | `CCH`, `CCL` | Current contract high and low so far |
| Contract | `PriorContractHigh`, `PriorContractLow`, `PriorContractClose` | `PCH`, `PCL`, `PCC` | Prior contract high, low, close |
| Rolling | `RollingHigh1` to `RollingHigh3`, `RollingLow1` to `RollingLow3` | `RH1` to `RH3`, `RL1` to `RL3` | Highest high and lowest low over Rolling Days 1, 2, 3 |

The six start-time names on the chart are defaults and can be renamed in the
indicator's settings; the names in code never change.

## Reading a level in your own strategy

Three things make the values right:

1. **Add a 1-minute series.** HTPriceTimesPlus works from 1-minute data, so a
   strategy that uses it adds one, whatever its own bar size:
   `AddDataSeries(BarsPeriodType.Minute, 1);`
2. **Run the indicator on that 1-minute series, and read it there.** Create it
   with `BarsArray[1]` as its input, and read it when `BarsInProgress == 1`:

   ```csharp
   ptp = _HTPriceTimesPlus(BarsArray[1], true, 83000, 80000, 123000, 1, 2, 21);
   // in OnBarUpdate, when BarsInProgress == 1:
   double priorDayHigh = ptp.PriorHigh[0];
   ```

   On a chart above 1 minute this matters. A backtest that reads the
   indicator on the chart's own bars can see values from after the bar
   closed. On the 1-minute series every minute has its own value.

   The `1` in `BarsArray[1]` and `BarsInProgress == 1` is the position of the
   1-minute series among the series your strategy adds. If your strategy adds
   other series before it, use the 1-minute series' position instead.
3. **Pass the same settings as your chart.** The arguments after `true` are
   Start Time 1, 2 and 3 (HHMMSS) and Rolling Days 1, 2 and 3, in that order.
   The sample's defaults match the indicator's (08:30, 08:00, 12:30 and 1, 2,
   21 days), so its values match a chart with default settings.

Keep `true`: it is needed inside a strategy or Market Analyzer column.

## What the values mean

- **0 means "not yet".** A start-time or overnight level is 0 until that time
  has arrived today. Never treat 0 as a price.
- **Load enough history.** A level is only right when the data loaded covers
  it: the prior week needs the whole prior week, the prior month the whole
  prior month, the prior contract its whole run, and each rolling level its
  days back. With too little history these levels show partial values without
  any warning. The same holds on a chart.
- **Current levels move; prior levels do not.** Current day, week, month and
  contract levels change during their period. Prior levels stay fixed until
  the next period starts.
- **The first session may be incomplete.** The block for the first session in
  the loaded data can show missing or partial values.

## About the code

The levels sit in one list, each with its name in code, its name on the chart
and its meaning, so the print shows all 35 the same way. In your own strategy
you only need the lines you use, as in the example above. The strategy keeps
the latest reading of every level and reports a completed session at its
closing minute, labelled with that minute. From history it keeps only the
sessions it will print. When no bar falls exactly on the
close, it reports the session's last values when the next session begins. In
a backtest, a last session with no bar at its close is not reported.
