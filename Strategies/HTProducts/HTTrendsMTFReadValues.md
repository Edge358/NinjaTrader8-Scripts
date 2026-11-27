# HTTrendsMTFReadValues

[Back to the script directory](../../README.md) | [View the source](HTTrendsMTFReadValues.cs)

A sample strategy that reads the four values HTTrendsMTF exposes, the newest
unbroken swing high and low and the upper and lower trend lines nearest to
price, and prints them to the NinjaScript Output window. It places no orders.
Use it to see the name of each value in code, and copy the reading pattern
into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTTrendsMTF. Without HTTrendsMTF
installed, this file stops every NinjaScript from compiling; remove it if you
remove HTTrendsMTF.

1. Save the complete [HTTrendsMTFReadValues.cs](HTTrendsMTFReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTTrendsMTFReadValues`, and
   compile with **F5**.
4. Open the NinjaScript Output window, then run the strategy in the Strategy
   Analyzer on any instrument and intraday bar size (minute, second, tick,
   range or volume bars), or enable it on a chart with a Sim account. From
   the loaded history it prints the last completed session (see Settings),
   then, live, every swing change as it happens and one block for every
   session once it has closed. A session is as your trading hours define it;
   on a market that pauses after the close, the block prints when trading
   resumes.

## Settings

- **Sessions to print from history** (default 1): how many of the most recent
  completed sessions in the loaded history to print. 0 prints none; a larger
  number prints more, oldest first. They print once the history is done.
- **Print every bar (live only)** (default off): live, print the four values
  after every bar, not only at each session's close.
- The HTTrendsMTF settings. Set them to match the indicator on your chart:
  - **Strength - Left** (default 48) and **Strength - Right** (default 4).
  - **Break On Close** (default off): a swing breaks only when a bar opens or
    closes beyond it, not on a wick.
  - **Calculate Broken** (default on).
  - **Trend DaysBack** (default 3), **Trend BarsBack** (default 1000) and
    **BarsBack Vs DaysBack** (default off): how far back trend lines are
    found, in days or in bars.
  - **Trend Lines Displayed** (default 10) and **Display CounterTrends**
    (default on; spelled "Display ConterTrends" in the indicator's settings):
    which trend lines count.

Use MTF stays off. Reading the values with Use MTF on: not yet, on our list.

Run live, it prints the kept sessions from history, then the latest values
with the swing changes of the session in progress, then each change and each
completed session after that. If you enable it while the market is closed,
the last bar loaded counts only once trading resumes: the session that just
ended shows first as the latest values, and its Session complete block
follows at the open.

## What it prints

Each block from history shows one completed session, labelled with its last
bar. Live blocks have no change list, since live changes print as they
happen.

```text
HTTrendsMTF  NQ 12-26  Session complete  48, 4  (last bar 2026-11-17 16:00)
  Swing changes this session
    2026-11-17 09:35  Swing low  26751.25
    2026-11-17 09:50  Swing low  26366.50
    2026-11-17 10:15  Swing low  26658.50
    2026-11-17 15:55  Swing high  27294.50
  Values
    SwingHighLast       27294.50   Newest unbroken swing high
    SwingLowLast        26658.50   Newest unbroken swing low
    TrendHighLast       27285.75   Upper trend line nearest to price, at the next bar
    TrendLowLast        26668.75   Lower trend line nearest to price, at the next bar
```

A swing change line shows the bar where the value changed. Trend values move
every bar with their lines, so they are shown in the values only. These are
the four values, under the indicator's own plot names:

| In code | What it is |
| --- | --- |
| `SwingHighLast` | The newest swing high that price has not broken |
| `SwingLowLast` | The newest swing low that price has not broken |
| `TrendHighLast` | The active upper trend line nearest to the close, at its price on the next bar |
| `TrendLowLast` | The active lower trend line nearest to the close, at its price on the next bar |

## Reading a value in your own strategy

1. **Create the indicator with the same strengths as your chart,** in
   `State.DataLoaded`, then set the other settings on it right away; they are
   not part of the call:

   ```csharp
   trends = _HTTrendsMTF(true, 48, 4, false, HTTMTFPeriod.Minute, 15);
   trends.IsBreakOnClose = false;
   trends.TrendLinesDaysBack = 3;
   // in OnBarUpdate:
   double swingHigh = trends.SwingHighLast[0];
   ```

   The arguments after `true` are Strength - Left, Strength - Right, Use MTF
   (keep `false`), and the MTF period type and value (not used with Use MTF
   off). Keep `true`: it is needed inside a strategy or Market Analyzer
   column. The source shows every setting the sample passes on. Two copies
   created with the same arguments are one and the same indicator, so give
   each copy different strengths if it needs different settings.
2. **Compare a bar with the line where it stood for that bar.** Each trend
   value is the line's price on the bar after the one it was read on, so to
   check whether this bar closed beyond a line, use the value from the bar
   before (`trends.TrendHighLast[1]`), as the example in the source does.
3. **Skip a bar with no value.** Check `IsValidDataPoint(0)` before reading,
   and keep the last value when there is none.

## What the values mean

- **Swings: newest, not nearest.** A swing value is the most recently
  confirmed swing of that kind that price has not broken. When it breaks,
  the value goes back to the one before it that is still unbroken, on the
  same bar.
- **A swing appears when it is confirmed,** Strength - Right bars after its
  swing bar. The value changes on that bar, never earlier.
- **Trends: nearest to price.** A trend value is the active line of that kind
  closest to the bar's close. It is not always a line drawn on the chart.
  Display CounterTrends off leaves out the counter-trend lines.
- **0 means none:** no unbroken swing of that kind, or no active trend line.
  Never treat 0 as a price.
- **Trend lines cover only the last part of the history.** Trend DaysBack (or
  Trend BarsBack) counts back from the last bar loaded, and before that the
  trend values are 0. In a backtest only the last days of the test have trend
  values; raise Trend DaysBack to cover more. The same holds on a chart.
- **The values match the chart with the same settings and history.** The
  trend values depend on where the loaded history ends, so compare a chart
  and a strategy over the same bars.

## About the code

The strategy keeps the latest four values, notes every swing change, and
reports each completed session labelled with its last bar: live at its
close, from history when the next session begins. From history it keeps only
the sessions it will print. A backtest reports a session only once the test
runs past its close: to see a day's session, end the test on a later trading
day, after the next session has begun.
