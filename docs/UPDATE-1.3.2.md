# Pagefile Monitor 1.3.2 — December 8, 2026

A dashboard fix for the 1.3.0 tray setting. The service, data formats, licensing and recommendations are unchanged.

## Fixed

- **Closing the window no longer turns off memory alerts.** With "Start Pagefile Monitor in the tray when I sign in" on, the tray started at sign-in, but opening the dashboard and clicking the close button quit the whole app, tray icon included. Pro alerts then stopped reaching you until the next sign-in. Now, while that setting is on, closing the window leaves Pagefile Monitor in the tray, and a one-time notification says so. To really close it, right-click the tray icon and choose **Exit dashboard**.
- With the setting off, the close button quits as before.
- Signing out and shutting down are never held up by the tray.

## Tests

One new automated test covers the close rule: setting on, setting off, Exit dashboard, and sign-out. The full suite runs on a GitHub Windows runner for every pull request.

## Not validated

The close button, the tray notification and sign-out with the tray running have not been tried on a real Windows desktop. Everything listed as unvalidated in 1.3.1 is unchanged.
