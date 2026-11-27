# HTFFNews

[Back to the script directory](../README.md) | [View the source](HTFFNews.cs)

An indicator example that reads Forex Factory's weekly news calendar, filters
it by currency and impact, and displays event times on a NinjaTrader chart.

![Chart showing news-event times as colored vertical lines with rotated event-title labels.](HTFFNews.png)

*HTFFNews supplies the news-event lines and labels. This chart also uses other indicators.*

## What it shows

- Vertical lines at selected news-event times.
- Optional vertical labels with the event titles.
- An optional list of selected events in the NinjaScript Output window,
  including previous and forecast values when supplied in the calendar.

The defaults show USD events with high, medium and low impact. Lines, labels
and output printing are all enabled. High-impact events are red, medium-impact
events yellow, and low-impact events white.

## Install and use

Requires NinjaTrader 8 Desktop and access to the calendar feed for downloads.
With labels on (the default), the indicator draws both the lines and the labels
itself. With **Label News** off, it marks the events with NinjaTrader's own
vertical lines instead. No HTech product is required.

1. Save the complete [HTFFNews.cs](HTFFNews.cs) source file,
   including its generated section.
2. Place it in `Documents\NinjaTrader 8\bin\Custom\Indicators` within the
   Documents folder used by your NinjaTrader installation. If this indicator
   is already installed, replace that file instead of adding another copy.
3. Open NinjaTrader's NinjaScript Editor, open `HTFFNews`, and compile with
   **F5**. Resolve any reported compile errors before adding it to a chart.
4. Open a chart's Indicators window, add `HTFFNews`, and choose the currencies
   and impact levels you want to display.
5. Apply the settings. To see the printed event list, open the NinjaScript
   Output window before applying them.

## Settings

| Group | Setting | Purpose |
| --- | --- | --- |
| Download Once Weekly! | Force XML Download | Replace the cached calendar with a fresh download on this load. Resets after loading. |
| Settings | Draw News | Draw event lines. |
| Settings | Label News | Draw event titles beside their chart times. |
| Settings | Print News | Print selected events to the NinjaScript Output window. |
| Impact | Today Only | Restrict selection to the current day when the indicator loads. Off by default. |
| Impact | Show All Impact | Bypass the individual impact filters. Off by default. |
| Impact | Show High Impact, Show Mid Impact, Show Low Impact | Select impact levels individually. All three on by default. |
| Impact | ImpactColorHigh, ImpactColorMid, ImpactColorLow | Set each impact level's line color, dash style and width. |
| Impact | News Label Font | Set the label font. Bold Arial, size 14 by default. |
| Country | Show All | Bypass the individual currency filters. Off by default. |
| Country | Show USD, Show AUD, Show CAD, Show CHF, Show CNY, Show EUR, Show GBP, Show JPY, Show NZD | Select currencies. Only USD is on by default. |

The feed uses currency codes even though this settings group is called Country.

## Calendar downloads

The script reads the weekly XML feed at
`https://nfs.faireconomy.media/ff_calendar_thisweek.xml` and stores it as
`ff_calendar_thisweek.xml` in the Windows temporary folder.

It downloads when that file is missing, when it holds no event from the
current week on (the week starts on Sunday), or when **Force XML Download** is
selected; it tries at most once an hour on its own. Otherwise it reuses the
cached file, so it downloads about once a week. Please
keep it that way and avoid forcing repeated downloads; the feed is a free
service of its provider.

A download runs while the chart loads. It gives up after about 15 seconds
without a response and prints
a message to the NinjaScript Output window; if an older cached file exists, the
indicator uses it. A download that fails or is not a calendar never replaces
the cached file. A successful download replaces it. The indicator does not keep
an archive of earlier weeks, and this collection does not include calendar data.

## Settings and limits

The calendar is loaded and filtered when the indicator loads. It does not
continuously refilter at midnight or update event details in the background.
Reload it when you need a new selection or updated data.

Events without a clock time, such as "All Day" holidays or "Tentative" items,
are skipped. The feed's times are UTC; each event is converted on its own date
into the time zone set in NinjaTrader's options, the zone the chart uses, so a
clock change during the week comes out right. **Today Only** compares the full
date in that zone. Timed entries without a High, Medium or Low impact, such as
non-economic items, appear only with **Show All Impact**.

This is a calendar-reading and chart-labeling example, not a news service or
an order-management tool.

## About the code

`NewsEventListAll` decides whether to download and reads the XML file;
`Download` fetches it into a temporary file and keeps it only if it is a
calendar. `Parse` converts each timed XML event to a record. `GetSelectedNews`
filters the records and prints them, and with labels off draws NinjaTrader
vertical lines, each with its own tag. `OnRender` draws the lines and labels
for events in the visible chart range. The complete source retains
NinjaTrader's automatically generated section.

## Original discussion

Edge shared this indicator in
[Forex Factory News - Weekly XML Export on NexusFi](https://nexusfi.com/showthread.php?t=61003).
The July 5 follow-up identifies `HTFFNews_v2.zip` as the corrected version,
including cleanup when the indicator is removed and built-in labeling.

This collection's version builds on v2 with fixes: untimed events no longer
stop the week from loading, the cache renews itself each week, downloads are
checked before they replace the cache, times follow NinjaTrader's time zone per
event date, Today Only matches the full date, and repeated event titles each
keep their own line.
