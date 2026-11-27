# HTVwapPlusReadValues

[Back to the script directory](../../README.md) | [View the source](HTVwapPlusReadValues.cs)

A sample strategy that reads every level HTVwapPlus exposes and prints them to
the NinjaScript Output window. It places no orders. Use it to see the name of
each level in code, and copy the reading pattern into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTVwapPlus. Without HTVwapPlus installed,
this file stops every NinjaScript from compiling; remove it if you remove
HTVwapPlus.

1. Save the complete [HTVwapPlusReadValues.cs](HTVwapPlusReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTVwapPlusReadValues`, and
   compile with **F5**.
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
- The four HTVwapPlus settings. Set them to match the indicator on your chart:
  - **Vwap Type** (default Weekly): Daily, Weekly, Monthly, Yearly, Contract,
    Chart (from the first loaded bar), Date or DaysBack.
  - **Rolling Sessions on** (default off) and **Rolling Sessions** (default
    1): with Daily or Weekly and a count above 1, the VWAP covers the current
    session or week plus the ones before it, and moves on by one at each new
    session or week. For DaysBack, the count is how many trading sessions
    the VWAP covers, counting the last loaded one.
  - **Start date (Date type)**: where a Date VWAP starts. A date before the
    loaded history starts it at the first loaded bar.

Run live, it prints the kept sessions from history, then the latest values,
then one block for every session after that. The bands use the indicator's
standard deviation multipliers (1, 2 and 3, with midpoints at 0.5, 1.5 and
2.5).

## What it prints

Each block shows one completed session, labelled with its closing minute:

```text
HTVwapPlus  NQ 12-26  Session complete  Daily  (last 1-minute bar 2026-11-17 16:00)
  Current
    VW    DVW           27087.25   VWAP so far
  ...
  Prior
    VW1   DVW1          27541.25   VWAP at the prior period's close
  ...
```

Each line has the name you use in code, the level's name on the chart, its
value and what it is. The chart name starts with the VWAP type's letter (D, W,
M, Y, C, A for Chart) and, with Rolling Sessions, the count (`D3VW`); Date and
DaysBack names have no letter. These are all 22:

| Group | In code | On the chart (Daily) | What it is |
| --- | --- | --- | --- |
| Current | `VW` | `DVW` | The VWAP so far |
| Current | `U1`, `U2`, `U3` | `DU1`, `DU2`, `DU3` | The VWAP plus 1, 2 and 3 standard deviations |
| Current | `L1`, `L2`, `L3` | `DL1`, `DL2`, `DL3` | The VWAP minus 1, 2 and 3 standard deviations |
| Midpoints | `U05`, `U15`, `U25` | `U05`, `U15`, `U25` | The VWAP plus 0.5, 1.5 and 2.5 standard deviations |
| Midpoints | `L05`, `L15`, `L25` | `L05`, `L15`, `L25` | The VWAP minus 0.5, 1.5 and 2.5 standard deviations |
| Prior | `VW1` | `DVW1` | The VWAP at the prior period's close |
| Prior | `VW2`, `VW3` | `DVW2`, `DVW3` | The VWAP at the close two and three periods back |
| Prior | `YU1`, `YU2`, `YU3` | `DPU1`, `DPU2`, `DPU3` | Plus 1, 2 and 3 standard deviations at the prior period's close |
| Prior | `YL1`, `YL2`, `YL3` | `DPL1`, `DPL2`, `DPL3` | Minus 1, 2 and 3 standard deviations at the prior period's close |

A period is the VWAP type's own: a session for Daily, a week for Weekly, and
so on. With Rolling Sessions, the prior levels are the rolling VWAP and bands
as they stood at the prior session's or week's close. Prior levels are
rounded to the tick; current levels are not.

## Reading a level in your own strategy

Three things make the values right:

1. **Add a 1-minute series.** HTVwapPlus works from 1-minute data, so a
   strategy that uses it adds one, whatever its own bar size:
   `AddDataSeries(BarsPeriodType.Minute, 1);`
2. **Run the indicator on that 1-minute series, and read it there.** Create it
   with `BarsArray[1]` as its input, and read it when `BarsInProgress == 1`:

   ```csharp
   vwap = _HTVwapPlus(BarsArray[1], true, HTVWPType.Weekly, false, 1);
   // in OnBarUpdate, when BarsInProgress == 1:
   double weeklyVwap = vwap.VW[0];
   ```

   On a chart above 1 minute this matters. A backtest that reads the
   indicator on the chart's own bars can see values from after the bar
   closed. On the 1-minute series every minute has its own value.

   The `1` in `BarsArray[1]` and `BarsInProgress == 1` is the position of the
   1-minute series among the series your strategy adds. If your strategy adds
   other series before it, use the 1-minute series' position instead.
3. **Pass the same settings as your chart.** The arguments after `true` are
   the VWAP type, Rolling Sessions on, and the Rolling Sessions count, in that
   order. The sample's defaults match the indicator's (Weekly, off, 1), so
   its values match a chart with default settings. A Date VWAP's start date
   is set on the indicator right after it is created (see the source).

Keep `true`: it is needed inside a strategy or Market Analyzer column.

## What the values mean

- **0 means "not yet".** A prior level is 0 until a period has completed. With
  Chart, Date and DaysBack there is only one period, so their prior levels
  stay 0, and before a Date or DaysBack start every level is 0. Never treat 0
  as a price.
- **Load enough history.** A level is only right when the data loaded covers
  it: a Monthly VWAP needs the whole month, a Contract VWAP the contract's
  whole run, a Yearly VWAP the whole year, and a rolling VWAP all the sessions
  or weeks it covers. The prior levels need the prior periods in full. With
  too little history these levels show partial values without any warning.
  The same holds on a chart.
- **DaysBack is for reading, not for backtesting.** It counts back from the
  last session loaded when the strategy starts and does not move on after
  that.
- **The first session may be incomplete.** The block for the first session in
  the loaded data can show missing or partial values.

## About the code

The levels sit in one list, each with its name in code and its meaning, so the
print shows all 22 the same way; the chart names come from the indicator. In
your own strategy you only need the lines you use, as in the example above.
The strategy keeps the latest reading of every level and reports a completed
session at its closing minute, labelled with that minute. From history it
keeps only the sessions it will print. When no bar falls exactly on the close,
it reports the session's last values when the next session begins. In a
backtest, a last session with no bar at its close is not reported.
