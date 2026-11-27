# HTOBSMisc

[Back to the script directory](../README.md) | [View the source](HTOBSMisc.cs)

The OBS helper used by [HTOBSRecordingExample](../Indicators/HTOBSRecordingExample.md).
Install both files and follow that guide for OBS hotkeys and daily operation.

Installing this add-on alone adds no menu, button or automatic recording action.
Another script calls it. It does not need the AI Bridge or an HTech product.

It provides a hotkey sender that checks each key combination, a guard so only one
script controls OBS at a time, and the recording-state rules used by the example.
It contains no order-management code and decides nothing on its own: it sends
only the hotkeys a calling script asks for.

## Calls

- `HTOBSMisc.TrySendHotkey` sends one combination such as `Ctrl+Shift+P`.
- `HTOBSMisc.TrySendHotkeys` sends several in order while OBS has focus once,
  for example a marker hotkey followed by Unpause Recording. Every combination
  is checked first, so one mistyped entry sends nothing. OBS gets a short pause
  between hotkeys to act on each one.

Both take a callback that confirms the command is still wanted and return an
error message when they cannot send. If the callback cancels before anything is
sent, they return false with no message. If sending stops partway, the message
says how many hotkeys went. A true return means the keystrokes were sent, not
that OBS acknowledged them. Combinations use Ctrl or Alt, optionally Shift,
plus one letter, digit or F1 through F16.

Use the indicator as the complete calling example, including how it releases
control and unsubscribes on removal.

If NinjaTrader reports that `HTOBSMisc` already exists, another script on your
computer uses the same name. Remove one of them before compiling.
