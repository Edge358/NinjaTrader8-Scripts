# HTVPOrderFlowReadValues

[Back to the script directory](../../README.md) | [View the source](HTVPOrderFlowReadValues.cs)

A sample strategy that reads the five values HTVPOrderFlow exposes for every
bar, the bar's POC, VWAP, value area high and low, and midpoint, and prints
them to the NinjaScript Output window. It places no orders. Use it to see the
name of each value in code, and copy the reading pattern into your own
strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTVPOrderFlow. Without HTVPOrderFlow
installed, this file stops every NinjaScript from compiling; remove it if you
remove HTVPOrderFlow.

1. Save the complete [HTVPOrderFlowReadValues.cs](HTVPOrderFlowReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTVPOrderFlowReadValues`, and
   compile with **F5**.
4. Open the NinjaScript Output window, then enable the strategy on a chart
   with a Sim account, or run it in the Strategy Analyzer, with Tick Replay on
   for the data series in either case. HTVPOrderFlow works from every trade,
   so without Tick Replay there are no values; the strategy then says so once
   and prints nothing else. From the loaded history it prints the last few
   bars (see Settings), then, live, one line for every bar as it closes. If
   nothing prints with Tick Replay on, check that HTVPOrderFlow shows on a
   chart first.

## Settings

- **Bars to print from history** (default 5): how many of the most recent
  bars in the loaded history to print, oldest first, once the history is
  done. 0 prints none.
- **Print every bar (live only)** (default on): live, print one line for
  every bar as it closes.
- **ValueArea Percent** (default 70): set it to match the indicator on your
  chart. It moves the value area high and low.

## What it prints

```text
HTVPOrderFlow  NQ 12-26  Last 5 bars from history  (value area 70%)
  Bar time                 POC        VWAP         VAH         VAL    MidPoint
  2026-11-19 02:15    27680.00    27677.25    27702.00    27672.00    27681.00
  2026-11-19 02:20    27710.00    27711.00    27715.00    27704.50    27710.50
  2026-11-19 02:25    27704.50    27701.25    27711.00    27698.50    27700.50
  2026-11-19 02:30    27700.00    27691.25    27700.00    27687.50    27688.75
  2026-11-19 02:35    27718.75    27713.50    27722.25    27710.25    27708.50
  In code:
    BarPOC   POC       Price with the most volume in the bar
    BarVWAP  VWAP      The bar's volume weighted average price
    BarVAH   VAH       Top of the bar's value area
    BarVAL   VAL       Bottom of the bar's value area
    BarMP    MidPoint  Halfway between the bar's high and low
```

Each row is one bar, labelled with its time on the chart. Live, each closed
bar prints as one line in the same columns:

```text
HTVPOrderFlow  NQ 12-26  Bar closed  2026-11-19 02:35    27718.75    27713.50    27722.25    27710.25    27708.50
```

These are the five values, under their names in code and on the chart:

| In code | On the chart | What it is |
| --- | --- | --- |
| `BarPOC` | POC | The price with the most volume in the bar |
| `BarVWAP` | VWAP | The bar's volume weighted average price |
| `BarVAH` | VAH | The top of the bar's value area |
| `BarVAL` | VAL | The bottom of the bar's value area |
| `BarMP` | MidPoint | Halfway between the bar's high and low |

## Reading a value in your own strategy

1. **Create the indicator,** in `State.DataLoaded`, and set its value area
   percent if yours is not 70:

   ```csharp
   orderFlow = _HTVPOrderFlow(true);
   orderFlow.pctOfVolumeInVA = 70;
   // in OnBarUpdate:
   double poc = orderFlow.BarPOC[0];
   ```

   Keep `true`: it is needed inside a strategy or Market Analyzer column.
2. **Read `[0]` once the bar has closed.** With Calculate set to On Bar
   Close, as in this sample, `[0]` is the bar that just closed and `[1]` the
   one before it. On every tick, the closed bar's values are on `[1]` once
   the next bar starts, and `[0]` is the bar still forming, live only.
3. **Skip a bar with no value.** Check `IsValidDataPoint(0)` before reading.

## What the values mean

- **Per bar, not per session.** Each value describes one bar only. For session
  levels, use HTVPSessions.
- **The value area** is the range around the POC that holds ValueArea Percent
  of the bar's volume.
- **Prices are on the tick.** VWAP and MidPoint are rounded to the nearest
  tick.
- **Tick Replay is required.** The values are built from every trade in the
  bar; without Tick Replay there are none.
- **On a chart, Start Days Back** limits how many days the indicator draws.
  Inside a strategy every loaded bar after the first two has values.
- **The bar in progress when the strategy starts** can be missing some of
  its trades, so its values can be off. Every bar after it is complete.

## About the code

The strategy creates the indicator once, reads the five values of every bar
that has closed, and keeps only the history rows it will print. Live, it
prints each bar as it closes.
