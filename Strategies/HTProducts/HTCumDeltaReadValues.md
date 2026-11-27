# HTCumDeltaReadValues

[Back to the script directory](../../README.md) | [View the source](HTCumDeltaReadValues.cs)

A sample strategy that reads the thirteen values HTCumDelta exposes for every
bar, the delta candle, the bar's delta, volume, buys and sells, the running
totals and the divergence values, and prints them to the NinjaScript Output
window. It places no orders. Use it to see the name of each value in code,
and copy the reading pattern into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTCumDelta. Without HTCumDelta installed,
this file stops every NinjaScript from compiling; remove it if you remove
HTCumDelta.

1. Save the complete [HTCumDeltaReadValues.cs](HTCumDeltaReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTCumDeltaReadValues`, and
   compile with **F5**.
4. Open the NinjaScript Output window, then enable the strategy on a chart
   with a Sim account, or run it in the Strategy Analyzer, with Tick Replay on
   for the data series in either case. HTCumDelta works from every trade, so
   without Tick Replay only the bars after loading have values; the strategy
   then says it needs Tick Replay and prints nothing else. From the loaded history it prints the last few
   bars (see Settings), then, live, one line for every bar as it closes. If
   nothing prints with Tick Replay on, check that HTCumDelta shows on a chart
   first.

## Settings

- **Bars to print from history** (default 5): how many of the most recent
  bars in the loaded history to print, oldest first, once the history is
  done. 0 prints none.
- **Print every bar (live only)** (default on): live, print one line for
  every bar as it closes.
- **Calculate:** the strategy always runs on every tick, whatever the
  Calculate box says.
- **CumDelta Type** (default Bar), **CumDelta Style** (default Volume) and
  **Load Days Back** (default 1): set them to match the indicator on your
  chart.

Load Days Back counts back from the last bar loaded. Bars before it have no
values and are not printed, so for a backtest longer than a day, raise it to
cover the whole test. Weekly needs 7 or more for a full week's total.

## What it prints

```text
HTCumDelta  NQ 12-26  Last 5 bars from history  (Bar, Volume, Load Days Back 1)
  Bar time                  O          H          L          C         BD         BV       Buys      Sells         TV         CD        BDD        BDP          D
  2026-11-19 03:25          0         13       -100        -94        -94        550        228        322     125718        618          0     -17.09        -94
  2026-11-19 03:30          0          6       -196       -174       -174        990        408        582     126708        444          0     -17.58       -174
  2026-11-19 03:35          0        197        -20        195        195       1005        600        405     127713        639          0       19.4        195
  2026-11-19 03:40          0        106        -10        106        106        662        384        278     128375        745          0      16.01        106
  2026-11-19 03:45          0         82         -8         23         23        719        371        348     129094        768          0        3.2         23
  In code:
    O      Delta Open   Delta candle open
    H      Delta High   Highest the delta reached in the bar
    L      Delta Low    Lowest the delta reached in the bar
    C      Delta Close  Delta candle close
    BD     BarDelta     The bar's buys minus sells
    BV     BarVol       The bar's volume (buys plus sells)
    Buys   BarBuys      The bar's volume at the ask
    Sells  BarSells     The bar's volume at the bid
    TV     TotVol       Volume since the last reset
    CD     CumDelta     Delta since the last reset
    BDD    BarDDvg      1 when the bar closed against its delta, else 0
    BDP    BarPDvg      The bar's delta as a percent of its volume
    D      Delta        Delta Close, signed (the chart shows its size in magnitude view)
```

Each row is one bar, labelled with its time on the chart. Live, each closed
bar prints as one line in the same columns:

```text
HTCumDelta  NQ 12-26  Bar closed  2026-11-19 03:50          0         84          0         55         55        647        351        296     129741        823          0        8.5         55
```

These are the thirteen values, under their names in code and on the chart:

| In code | On the chart | What it is |
| --- | --- | --- |
| `O` | Delta Open | The delta candle's open |
| `H` | Delta High | The highest the delta reached in the bar |
| `L` | Delta Low | The lowest the delta reached in the bar |
| `C` | Delta Close | The delta candle's close |
| `BD` | BarDelta | The bar's buys minus sells |
| `BV` | BarVol | The bar's volume traded at the bid or the ask |
| `Buys` | BarBuys | The bar's volume at the ask |
| `Sells` | BarSells | The bar's volume at the bid |
| `TV` | TotVol | Volume since the last reset |
| `CD` | CumDelta | Delta since the last reset |
| `BDD` | BarDDvg | 1 when the bar closed against its delta, else 0 |
| `BDP` | BarPDvg | The bar's delta as a percent of its volume |
| `D` | Delta | Delta Close, signed; with Show Bar Magnitude the chart's Delta shows its size |

## Reading a value in your own strategy

1. **Create the indicator with the same settings as your chart,** in
   `State.DataLoaded`:

   ```csharp
   cumDelta = _HTCumDelta(true, HTCumDeltaType.Bar, 1);
   cumDelta.CumDeltaStyle = HTCumDeltaStyle.Volume;
   ```

   The arguments after `true` are CumDelta Type and Load Days Back. Keep
   `true`: it is needed inside a strategy or Market Analyzer column.
2. **Run the strategy on every tick and update the indicator on every
   tick.** The delta high and low need every trade:

   ```csharp
   // in OnBarUpdate, with Calculate = Calculate.OnEachTick:
   if (CurrentBar < 1)
       return;
   cumDelta.Update();
   if (IsFirstTickOfBar)
   {
       double barDelta = cumDelta.BD[1];   // the bar that just closed
   }
   ```

   On the first tick of a bar, `[1]` is the bar that just closed and `[0]`
   the bar that has just started. Reading it from a strategy set to On Bar
   Close: not yet, on our list.
3. **Skip a bar with no volume.** A bar before Load Days Back reads 0.

## What the values mean

- **The reset depends on CumDelta Type.** Bar: the candle runs from zero to
  the bar's delta, and the totals restart each session. Daily: the running
  delta restarts each session. Weekly: each week. Chart: never.
- **Buys and sells** are trades at the ask and at the bid. A trade between
  the two is not counted.
- **In Percent style** the delta candle and Delta are in percent: for Bar,
  the bar's delta as a percent of its volume; for Daily, Weekly and Chart, a
  running sum of each bar's percent, so it can go well past 100. BarPDvg is
  always the bar's own percent.
- **Tick Replay is required.** The values are built from every trade in the
  bar; without Tick Replay only the bars after loading have them.

## About the code

The strategy creates the indicator once, updates it on every tick, and reads
the thirteen values of each bar on the first tick of the next bar. From
history it keeps only the rows it will print. A bar prints once the next bar
has started, so the last bar of a backtest is not printed, and with the
market closed the newest bar prints when trading resumes.
