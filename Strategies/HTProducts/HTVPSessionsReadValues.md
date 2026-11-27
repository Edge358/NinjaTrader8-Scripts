# HTVPSessionsReadValues

[Back to the script directory](../../README.md) | [View the source](HTVPSessionsReadValues.cs)

A sample strategy that reads every level HTVPSessions exposes, both ways it
exposes them, and prints them to the NinjaScript Output window. It places no
orders. Use it to see the name of each level in code, and copy the reading
pattern into your own strategy.

## Install and run

Requires NinjaTrader 8 Desktop and HTVPSessions. Without HTVPSessions
installed, or with an older one, this file stops every NinjaScript from
compiling; remove it if you remove HTVPSessions.

1. Save the complete [HTVPSessionsReadValues.cs](HTVPSessionsReadValues.cs)
   source file.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Strategies` within the
   Documents folder used by your NinjaTrader installation. If it is already
   installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTVPSessionsReadValues`, and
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
- **Profile Duration** (default Daily) and **Profile Type** (default VPO): the
  two HTVPSessions settings a strategy can choose. Set them to match the
  indicator on your chart. Every other HTVPSessions setting, such as the value
  area percent, keeps its default inside a strategy, so compare with a chart
  where those are at their defaults too.

Run live, it prints the kept sessions from history, then the latest values,
then one block for every session after that.

## What it prints

Each block shows one completed session, labelled with its closing minute:

```text
HTVPSessions  NQ 12-26  Session complete  Daily VPO  (last 1-minute bar 2026-11-16 16:00)
  Named levels calculated on the minute ending 2026-11-16 16:00
    Plot     Chart       Plot value   Name       Named value   What it is
  Current profile
    SPOC     VPOC          27430.00   POC           27430.00   Point of control
    SVAH     VAH           27705.00   VAH           27705.00   Value area high
  ...
  Previous profile
    PSPOC    PPOC          27808.75   PPOC          27808.75   Point of control
  ...
```

Each line has the plot you read in code, the plot's name on the chart, its
value, the same level's name in the named list, its value there, and what it
is. These are all 15:

| Profile | Plot in code | On the chart | Named | What it is |
| --- | --- | --- | --- | --- |
| Current | `SPOC` | `VPOC` | `POC` | Point of control |
| Current | `SVAH`, `SVAL` | `VAH`, `VAL` | `VAH`, `VAL` | Value area high and low |
| Current | `SVWAP` | `VWAP` | `VWAP` | VWAP |
| Current | `SMP` | `Mid` | `Mid` | Middle of the high and low |
| Current | `SHigh`, `SLow` | `High`, `Low` | `High`, `Low` | High and low so far |
| Previous | `PSPOC` | `PPOC` | `PPOC` | Point of control |
| Previous | `PSVAH`, `PSVAL` | `PVAH`, `PVAL` | `PVAH`, `PVAL` | Value area high and low |
| Previous | `PSVWAP` | `PVWAP` | `PVWAP` | VWAP at its close |
| Previous | `PSMP` | `PMid` | `PMid` | Middle of its high and low |
| Previous | `PSHigh`, `PSLow` | `PHigh`, `PLow` | `PHigh`, `PLow` | High and low |
| Previous | `PSPC` | `PClose` | `PClose` | Close |

"Current" is the profile still being built; "Previous" is the last completed
one. With Profile Duration Daily a profile is one session; with Weekly,
Monthly, Yearly or Contract it is that period.

## Reading a level in your own strategy

Four things make the values right:

1. **Add a 1-minute and a 30-minute series.** HTVPSessions builds its
   profile from 1-minute data (a TPO profile from 30-minute data), so a
   strategy that uses it adds them, whatever its own bar size. Add both every
   time, first the 1-minute one; the series a strategy adds must not depend on
   its settings:

   ```csharp
   AddDataSeries(BarsPeriodType.Minute, 1);
   AddDataSeries(BarsPeriodType.Minute, 30);
   ```
2. **Run the indicator on that 1-minute series, and read it there.** Create it
   with `BarsArray[1]` as its input, and read it when `BarsInProgress == 1`:

   ```csharp
   vps = _HTVPSessions(BarsArray[1], true, HTVPSType.Daily, HTPType.VPO);
   // in OnBarUpdate, when BarsInProgress == 1:
   double poc = vps.SPOC[0];
   ```

   On a chart above 1 minute this matters. A backtest that reads the
   indicator on the chart's own bars can see values from after the bar
   closed. On the 1-minute series every minute has its own value.

   The `1` in `BarsArray[1]` and `BarsInProgress == 1` is the position of the
   1-minute series among the series your strategy adds. If your strategy adds
   other series before it, use the 1-minute series' position instead.
3. **Keep `true`.** It is needed inside a strategy or Market Analyzer column,
   and it turns the plots on.
4. **Run your strategy on bar close** (Calculate: On bar close), as this
   sample does.

The named levels are one list of the latest values with the minute they were
calculated on. Call `Update()` first so the indicator is up to date for this
minute, then read the list:

```csharp
vps.Update();
Tuple<IDictionary<string, double>, DateTime> snapshot = vps.HTValuesSnapshot;
double poc;
if (snapshot != null && snapshot.Item1.TryGetValue("POC", out poc))
{
    // poc is the point of control as of snapshot.Item2
}
```

## Plots or named levels

Both give the same values at the same minute. Use the plots when you need
history (`vps.SPOC[1]` is the value one minute back); use
the named list when you only need the latest values and want to look levels
up by name.

## What the values mean

- **0 means "not yet"; a missing name means "not ready".** A plot is 0 until
  its profile has data, a previous-profile plot stays 0 until a profile has
  completed in the loaded data, and a named level is left out of the list
  until it can be calculated. Never treat 0 as a price.
- **Load enough history.** The previous profile needs the whole previous
  period loaded: the previous week for Weekly, the previous month for Monthly.
  With Contract, the current profile starts with the second session in the
  loaded data, and a previous profile appears only once a contract roll falls
  in the loaded data.
  With too little history the levels show a partial profile or 0, without any
  warning. The same holds on a chart.
- **Current levels move; previous levels do not.** The current profile changes
  every minute. The previous profile stays fixed until the next one starts.
- **TPO updates every 30 minutes.** With Profile Type TPO the profile and all
  its levels change when a 30-minute bar closes, and the named levels carry
  that bar's time. A new session's profile starts when its first 30-minute bar
  closes; until then the levels still show the session before.
- **Each block is one trading session.** The sample prints at every session
  close. With Profile Duration Weekly or longer, the current levels in a block
  are that profile so far.
- **The first session may be incomplete.** The block for the first session in
  the loaded data can show missing or partial values.

## About the code

The levels sit in one list, each with its plot, its name on the chart, its
named-list key and its meaning, so the print shows all 15 the same way. In
your own strategy you only need the lines you use, as in the examples above.
The strategy keeps the latest reading of every level and reports a completed
session at its closing minute, labelled with that minute. From history it
keeps only the sessions it will print. When no bar falls exactly on the close,
it reports the session's last values when the next session begins. In a
backtest, a last session with no bar at its close is not reported.
