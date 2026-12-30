# Miru desktop

The starting point for this desktop is the reviewed local app commit `469afa9bf9c143f025812cabaa77968e494130b1`, tree `6cea35a1af9af893099487390828869eeebce3b9`. Miru has its own version history. The collector source pin is in `src/Miru/Miru.csproj`.

## Readings

Overview keeps the summary visible while you switch between device inventory, load and volumes. The device cards and the Hardware page share the selection. The current display mode and refresh rate come from the monitor inventory. Preferred and adapter-reported dimensions are listed separately. A GPU link requires a unique matching adapter key in the same collection.

The Processes page uses a virtualized table. CPU load needs two comparable readings. The inspector distinguishes filtered processes from ones that have ended.

## Checking the app

Check all pages at the minimum window size and the usual size in light and dark themes. Test card navigation and process scrolling, then save and reopen two snapshots with mixed filename prefixes. Confirm that the cleanup schedule preserves the older Akira files.

On each platform, verify startup and restart, the tray, sign-in, alerts and permission prompts. The tests use isolated settings and synthetic data by default. Real display inventory is opt-in. Native macOS bundles use ad-hoc signatures for local testing.
