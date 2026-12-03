# Pagefile Monitor 1.3.1 — December 3, 2026

A reliability release from a full code audit. Data formats, policy, licensing rules and recommendations are unchanged. Update with Settings → Update installed service from the new release folder; telemetry, backups, policy and the license stay where they are.

## Fixes

- **Administrator actions no longer pause sampling.** Confirm heavy, record exhaustion review, acknowledge, apply, restore, return to system-managed, auto-grow policy and automatic growth all read WMI, the database or backups. They did that while holding the lock the one-second sampler needs, so a slow WMI read could stall sampling for several seconds and record a coverage gap. They now hold a separate change lock; the sampler keeps running.
- **A slow change is no longer reported as failed.** The elevated helper gave up on the service after 10 seconds. An apply or restore that took longer (WMI read, backup, write, read-back) could finish in the service while the helper said it timed out. Settings commands now wait up to 3 minutes; status polls still time out after 10 seconds.
- **Disk counters recover after a failed rebuild.** When the drive list changed and the new performance counters could not be created, the new drive list was already published, so the service never tried again and disk latency stayed empty until another drive change. The drive list is now published only after the counters are built.
- **Turning auto-grow off approves nothing.** Disable auto-grow used to record the current configuration as the approved baseline. It now only turns automation off and saves the ceiling; an outside change still needs **Acknowledge outside change**.
- **Pro stays on for every kind of failed check.** Only timeouts and web errors counted as "Gumroad unreachable". Other failures to send the request (for example a proxy or TLS set-up error) turned Pro off until the next check. Now anything short of a JSON answer from Gumroad keeps Pro on, as LICENSING.md already promised.
- **Slow boots don't fail the service start.** Starting reads the WMI inventory, which right after boot (including the restart that verifies a page-file change) can take longer than Windows' 30-second start limit. The service now asks Windows for up to two more minutes.
- **Update rollback restores what it can.** If restoring one file failed after a failed update, the rest were left as new versions and the real error was replaced by the copy error. Every file is now attempted, the original error is shown, and `update-status.txt` lists any file to copy back by hand.
- **Update no longer stops on an unreadable process.** Checking whether the installed dashboard is open could throw on a process whose path Windows hides or that exited mid-check.
- **A missing `owner.sid` is reported.** The dashboard connection used to fail silently; it now writes an `ipc-error` event that names the file.
- **Dashboard:** the Changes tab keeps the transaction state current until you load the change log; the auto-grow ceiling box shows the service's saved ceiling instead of always 64.
- Drive letters are parsed directly instead of through the host's path rules, so a `?:\pagefile.sys` entry cannot throw.
- The recovery tool's help lists `--license-activate` and `--license-deactivate`.

## Tests

68 automated tests: the 65 in 1.3.0 plus rollback, drive parsing and timeout coverage. See [validation/RESULTS-2026-12-03.md](../validation/RESULTS-2026-12-03.md) for where they ran and what that does and does not prove.

## Not validated

The service's new locking was compiled and reviewed but has not run on Windows yet. Run the build, the tests and `PagefileMonitor.Tests.exe --live` on the PC, then a short `--measure ... --seconds 180` check, before installing. Everything listed as unvalidated in 1.2.1 and 1.1.1 is unchanged: VM resize and reboot recovery, and live Gumroad activation. Version 1.3.1 also includes the 1.3.0 alerts.
