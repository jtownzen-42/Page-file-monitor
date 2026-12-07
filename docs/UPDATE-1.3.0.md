# Pagefile Monitor 1.3.0 — December 3, 2026

Programs crash or refuse to start when committed memory reaches the commit limit, and Windows gives little warning before it does. 1.3.0 adds that warning to Pro.

## What is new

- **Early-warning notifications (Pro).** A Windows notification from the Pagefile Monitor tray icon when committed memory reaches 85% of the commit limit, and a critical one at 95%. Either level must hold for five seconds, so brief spikes stay silent. An all-clear follows once it falls below 80%.
- **No repeats.** The same level is not shown again within 15 minutes. A critical alert can still follow a warning.
- **Recorded.** Every alert is also written to the event history (Changes → Events).
- **Start in the tray at sign-in (opt-in).** A checkbox in Settings adds the installed dashboard to your own Windows sign-in list, so the tray icon is there to show notifications after you close the window. It needs no administrator rights and is off by default. If two dashboards are open, only the first shows notifications.

The service runs in the background without a desktop, so it cannot show notifications itself. They appear while the dashboard is open or in the tray; turn on the sign-in checkbox to keep the tray running. Free keeps the colour pressure bar on the Overview tab.

Thresholds are fixed in this version. Alerts start one minute after Pro is verified, because the license is checked on the service's one-minute inventory cycle.

## Verified

- The alert rules have 13 automated tests covering thresholds, the five-second hold, gaps, unreadable samples, a clock set backwards, the 15-minute quiet period and the notification feed.
- See the pull request for the Windows build and full test results.

## Not verified

No notification has been seen on screen yet: that needs an active Pro license on a PC under real memory pressure. Everything listed as unvalidated in `UPDATE-1.1.1.md` and `UPDATE-1.2.1.md` is unchanged.
