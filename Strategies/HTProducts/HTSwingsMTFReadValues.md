# HTSwingsMTFReadValues

[Back to the script directory](../../README.md) | [View the source](HTSwingsMTFReadValues.cs)

A sample strategy that reads the two values HTSwingsMTF exposes, the newest
unbroken swing high and swing low, and prints them to the NinjaScript Output
window. It places no orders. Use it to see the name of each value in code,
and copy the reading pattern into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTSwingsMTF. Without HTSwingsMTF
installed, this file stops every NinjaScript from compiling; remove it if you
remove HTSwingsMTF.

1. Save the complete [HTSwingsMTFReadValues.cs](HTSwingsMTFReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTSwingsMTFReadValues`, and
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
- **Print every bar (live only)** (default off): live, print both values
  after every bar, not only at each session's close.
- **Strength - Left** (default 48) and **Strength - Right** (default 4): set
  them to match the indicator on your chart.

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
HTSwingsMTF  NQ 12-26  Session complete  48, 4  (last bar 2026-11-17 16:00)
  Swing changes this session
    2026-11-17 09:35  Swing low  26751.25
    2026-11-17 09:50  Swing low  26366.50
    2026-11-17 10:15  Swing low  26658.50
    2026-11-17 15:55  Swing high  27294.50
  Values
    HTSwingHigh       27294.50   Newest unbroken swing high
    HTSwingLow        26658.50   Newest unbroken swing low
```

A swing change line shows the bar where the value changed. These are the two
values, under their names in code:

| In code | What it is |
| --- | --- |
| `HTSwingHigh` | The newest swing high that price has not broken |
| `HTSwingLow` | The newest swing low that price has not broken |

They are not plots, so they do not show in the Data Box; a strategy or
Market Analyzer column reads them. With the same strengths, and HTTrendsMTF's
Break On Close off, they equal HTTrendsMTF's `SwingHighLast` and
`SwingLowLast`, and with Region Type Line, HTSupplyDemandMTF's `SupplyHigh`
and `DemandLow`.

## Reading a value in your own strategy

1. **Create the indicator with the same strengths as your chart,** in
   `State.DataLoaded`:

   ```csharp
   swings = _HTSwingsMTF(true, 48, 4, false, HTSMTFPeriod.Minute, 15);
   // in OnBarUpdate:
   double swingHigh = swings.HTSwingHigh[0];
   ```

   The arguments after `true` are Strength - Left, Strength - Right, Use MTF
   (keep `false`), and the MTF period type and value (not used with Use MTF
   off). Keep `true`: it is needed inside a strategy or Market Analyzer
   column.
2. **Compare a bar with the swing that stood before it.** A value read on a
   bar already reflects that bar: a swing the bar broke is gone from it. To
   check whether this bar closed beyond a swing, use the value from the bar
   before (`swings.HTSwingHigh[1]`), as the example in the source does.
3. **Skip a bar with no value.** Check `IsValidDataPoint(0)` before reading,
   and keep the last value when there is none.

## What the values mean

- **Newest, not nearest.** A value is the most recently confirmed swing of
  that kind that price has not broken. A bar's high or low reaching beyond it
  breaks it, wicks included. When it breaks, the value goes back to the one
  before it that is still unbroken, on the same bar.
- **A swing appears when it is confirmed,** Strength - Right bars after its
  swing bar. The value changes on that bar, never earlier.
- **0 means no unbroken swing of that kind:** none has formed yet, or every
  one has been broken. Never treat 0 as a price.

## About the code

The strategy keeps the latest two values, notes every swing change, and
reports each completed session labelled with its last bar: live at its
close, from history when the next session begins. From history it keeps only
the sessions it will print. A backtest reports a session only once the test
runs past its close: to see a day's session, end the test on a later trading
day, after the next session has begun.
