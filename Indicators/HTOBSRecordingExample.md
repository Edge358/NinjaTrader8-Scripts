# HTOBSRecordingExample

[Back to the script directory](../README.md) | [Indicator source](HTOBSRecordingExample.cs) | [Required OBS helper](../AddOns/HTOBSMisc.cs)

Keep one OBS recording for the day and capture the time you spend in a position.
You start the recording and pause it each morning. This indicator resumes it
when a position opens in its selected input instrument, then pauses it 30 seconds
after all matching positions are flat. You stop the recording yourself at the
end of the day.

## What it watches

The indicator watches the **exact instrument and contract of its Input series**
on every connected NinjaTrader account, including simulation accounts. The trade
can be placed from any chart, SuperDOM, ATM or strategy.

For an NQ chart with an MNQ secondary series, select **MNQ as this indicator's
Input series**. It then responds to that MNQ contract. NQ, ES, CL and other MNQ
contract months do not affect it. Chart Trader's account selection is not used.

| Situation | Result |
| --- | --- |
| A matching position opens | Send the OBS resume hotkey. |
| Positions are already open when enabled | Send resume after reading those positions. |
| An order is submitted but has not filled | No action. |
| A position increases, reduces or reverses but remains open | Keep recording. |
| One account is flat but another still holds the instrument | Keep recording. |
| All matching positions are flat | Wait the configured delay, then send pause. |
| A new matching position opens during that delay | Cancel the pause and keep recording. |
| A previously watched account disconnects | Do not treat it as flat. Wait for known account state before starting a fresh flat delay. Recording continues until it reconnects or you disable and re-enable the controller. |

Long in one account and short in another are two open positions. They do not
cancel each other. A trade that opens and closes between timer checks still
starts a recording cycle when its position events are received.

Only one enabled controller is allowed per NinjaTrader process. Adding another
enabled instance reports a message in NinjaScript Output and leaves it inactive.
Removing the first does not automatically enable the second; reapply the second
instance's settings when you want it to take over.

## Files and installation

Both source files are required:

| File | Destination under `Documents\NinjaTrader 8\bin\Custom` |
| --- | --- |
| [HTOBSRecordingExample.cs](HTOBSRecordingExample.cs) | `Indicators` |
| [HTOBSMisc.cs](../AddOns/HTOBSMisc.cs) | `AddOns` |

Use the Documents location belonging to your NinjaTrader installation. Copy the
complete `.cs` files, including the indicator's generated section. Do not copy
the collection folder or a guide into Custom.

If either class is already installed, replace its existing source after keeping
a backup outside Custom. An older `HTMiscAO.cs` can also contain an `HTOBSMisc`
class; do not install a second definition alongside it. This example's helper
is not a drop-in replacement for every older script that used that class.

Open NinjaScript Editor and compile with **F5**. Resolve compile errors before
adding the indicator to a chart.

## Set up OBS once

1. Choose the scene and capture source you want to record. The indicator does
   not select a scene, display or chart for OBS.
2. In OBS **Settings > Hotkeys**, assign distinct keys:

   | OBS action | Example default |
   | --- | --- |
   | Unpause Recording | Ctrl+Shift+P |
   | Pause Recording | Alt+Shift+P |

3. Confirm those hotkeys work while the OBS window has focus. Avoid assigning
   the same combinations to other actions or applications.
4. Use a recording configuration that supports pausing. OBS's
   [recording-encoder guidance](https://obsproject.com/forum/threads/where-is-pause-recording-button-on-main-window.195682/)
   explains that "Same as stream" does not support pause.

Run one normal 64-bit OBS instance with its main window available. This helper
looks for `obs64`; it does not launch OBS or choose between multiple instances.

## Each recording session

1. Start recording in OBS, then pause it. Leave OBS running.
2. Add **HTOBSRecordingExample** to the chart and select its **Input series**.
   For the NQ/MNQ setup, choose the MNQ series explicitly.
3. Set **Enable recording control** to true and apply. It starts disabled so
   you can finish OBS and instrument setup before it sends any hotkeys.
4. Trade normally. Keep only one controller enabled.
5. At the end of the day, disable or remove the controller, then stop the
   recording manually in OBS.

A brief message in NinjaScript Output identifies the watched instrument and
reports hotkeys sent or delivery problems. There is no chart overlay.

## Settings

| Setting | Default | Meaning |
| --- | --- | --- |
| Enable recording control | False | Allow this chart instance to control OBS pause/resume. |
| Pause delay seconds | 30 | Extra recording time after all matching positions are confirmed flat. Range: 1 to 300. |
| Resume hotkey | Ctrl+Shift+P | Must match OBS's separate Unpause Recording action. |
| Pause hotkey | Alt+Shift+P | Must match OBS's separate Pause Recording action. |

Hotkeys accept Ctrl, Alt and Shift plus one letter, digit or F1 through F16.
At least Ctrl or Alt is required. Pause and resume must be different combinations;
do not configure a single toggle action for both.

## Limits and recording ownership

The indicator only sends pause and resume. It never starts/stops a recording,
changes a scene, submits an order, or changes a trading position.

It begins reacting after NinjaTrader reports the position, so it can miss the
actual entry moment and footage before the fill. It cannot recover video from
before OBS resumed.

The helper briefly brings OBS to the foreground, sends its hotkey, then attempts
to restore the previously active window. If focus changes before sending, it
cancels that attempt. If the user switches windows, it does not pull focus back.
Windows hotkey delivery has timing limits; a "sent" message is not confirmation
that OBS changed state. See Microsoft's [SendKeys documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.sendkeys.sendwait?view=windowsdesktop-9.0).

OBS must already be recording. The indicator cannot query whether OBS is stopped,
paused or recording. Manual changes during a trade are not automatically detected.
If the recording state gets out of step, disable the controller, set OBS to the
intended recording state, and re-enable it. An existing matching position causes
a new resume request.

Removing or disabling the indicator leaves OBS in its current state. If you do
that during a trade, pause OBS yourself when appropriate. Following a connection
loss, do not assume the recording has paused just because the chart looks flat.
Newly added accounts are discovered on a periodic check; the indicator does not
reconstruct trades completed before it subscribed to an account.

## InfoWriter

InfoWriter is optional and is not required for recording control. Its
[documentation](https://github.com/partouf/OBSInfoWriter#more-hotkeys) describes
pausing its recording timer with OBS so marker times match the shortened video.
Verify that behavior with your installed plugin version.

This example does **not** send Trade Entry or Trade Exit marker hotkeys. Existing
marker-producing scripts can continue to use InfoWriter separately. Pause/resume
control and trade-marker generation are different responsibilities.

## About the example

`HTOBSRecordingExample` reads account positions and subscribes to account-level
position changes. It matches the selected Input instrument by full name,
including the contract month. A timer checks the flat delay even when no market
ticks arrive or the chart tab is inactive.

`HTOBSMisc` supplies the hotkey sender, the single-controller guard and the
recording-state logic. The indicator demonstrates how to call the helper while
keeping account observation separate from Windows hotkey delivery.
