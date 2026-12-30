# Windows release smoke test

Use a Windows test account or a disposable VM with an isolated app profile. Install the packaged release candidate and perform these checks before publishing.

1. Launch the app with a fresh profile. Confirm startup succeeds and Account Management opens.
2. Create a Checking asset account with an opening date at least five months ago. Confirm it appears in the Active list.
3. For the same account, select the month four months ago in Monthly Check-in, open the transaction dialog, set its date to that month, and save a balance of 100. Repeat for the following month with a balance of 350. Confirm each recorded balance appears in the corresponding row and disables its add action.
4. Open Dashboard. Confirm the monthly chart shows the two balances and its percentage tooltip on the second month shows the actual +250% change while the plotted value is capped at +100%.
5. Leave the following past month without a balance and record 400 for the month after it. Confirm the Dashboard shows a gap at the unrecorded month and the later month has no month-over-month percentage.
6. Close and relaunch the app. Return to Monthly Check-in and confirm the balances persist in the same months.

Record the package version and the result of each step with the release checks.
