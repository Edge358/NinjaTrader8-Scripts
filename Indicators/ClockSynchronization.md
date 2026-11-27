# Clock synchronization for NinjaTrader

[Back to the directory](../README.md) | [Market Analyzer lag](../MarketAnalyzerColumns/HTLagMA.md) | [Chart lag and timer](HTPLwBLTimer.md)

Check the computer's clock before interpreting a timestamp-lag reading. This
is a Windows setup guide; there is no NinjaScript file to install.

## Why it matters

The lag examples compare the incoming data timestamp with the platform clock.
A clock offset changes that result even if the data connection has not changed.
Synchronizing the clock helps remove one source of error; it does not eliminate
feed delays or make the displayed number a pure network-latency measurement.

## Check Windows first

1. Open **Settings > Time & language > Date & time**.
2. Turn on **Set time automatically** and check that the time zone and daylight
   saving settings match your location.
3. Select **Sync now**, where available, and check that synchronization succeeds.

Microsoft's [date, time and time-zone instructions](https://support.microsoft.com/en-us/windows/experience/personalization/set-time-date-and-time-zone-settings-in-windows)
cover these settings. The NTP Pool's [Windows instructions](https://www.ntppool.org/en/use.html)
also describe the synchronization check.

## Optional: choose a public time server

If your current time source works reliably, changing it is not required just to
use the lag examples. On a personally managed Windows PC, the classic dialog
allows you to choose a different Internet time server:

1. Open **Control Panel > Date and Time**. In Category view, choose
   **Clock and Region** first.
2. Select **Internet Time > Change settings**.
3. Enable **Synchronize with an Internet time server**.
4. Enter `pool.ntp.org`, or use `us.pool.ntp.org` for the United States pool.
5. Select **Update now**, confirm success, then save the settings.

![Annotated Windows Control Panel showing Date and Time, Internet Time, Change settings, and pool.ntp.org in the server field.](ClockSynchronization.jpg)

*The classic Windows Internet Time dialog, using the public `pool.ntp.org` service.
The screenshot shows Small icons view in Control Panel.*

The [NTP Pool setup guide](https://www.ntppool.org/en/use.html) describes the Windows
client and regional pools; its [United States page](https://www.ntppool.org/zone/us)
identifies the US pool. These names resolve to pool members rather than one
permanent server. A work-managed PC may use an organization-controlled time
source and may not offer these controls.

## Check the result

After synchronization, observe the lag display with fresh live data. A reading
that changed may reflect the clock correction, not a change in feed performance.
Do not deliberately offset the Windows clock just to make the lag display zero.
A successful Windows sync is also not proof that the PC remains aligned with
every timestamp supplied by a broker or data provider.

## Original discussion

Adapted from Edge's second post in
[Lag Timer for NT8 Market Analyzer on NexusFi](https://nexusfi.com/showthread.php?t=61073).
The original post includes these references:

- [CME Network Time Protocol guidance](https://cmegroupclientsite.atlassian.net/wiki/spaces/EPICSANDBOX/pages/457217083/Network+Time+Protocol)
- [United States NTP Pool](https://www.ntppool.org/zone/us)
