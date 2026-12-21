# Changelog

All notable changes to Unravel. Versions follow [Semantic Versioning](https://semver.org/).

## [1.2.0] - Unreleased

Fixes for programs that were missing, uninstalls that didn't uninstall, and leftovers that belonged to another program.
It also includes everything listed under 1.1.0, which had no download of its own.

### Added
- **Forced uninstall** for programs whose own uninstaller is missing or broken, including programs Windows no longer lists ([#2](https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/issues/2)).
- Leftover scans find **scheduled tasks** a program left behind. Each one is exported to XML before it is deleted.
- The *Windows apps* page explains the "You'll need a new app to open this ms-gamingoverlay link" prompt and offers ways to stop it.
- A warning before removing a Windows app that handles `ms-*` links.

### Fixed
- **Windows Installer programs are now really uninstalled.** Many register an `/I` command, which only reconfigures them; Unravel now runs `MsiExec /X`.
- **Missing programs are listed:** per-user Windows Installer products, 32-bit per-user entries, and other signed-in users' programs.
- Failed and cancelled uninstalls are reported as such instead of "finished".
- Nothing is pre-selected for deletion while Windows still lists the program as installed.
- Leftover scans no longer claim files, services or shortcuts that belong to another installed program.
- WinGet: packages with spaces in their IDs are no longer dropped, Chinese, Japanese and Korean names no longer shift the columns, error messages follow Microsoft's table, one failing source no longer empties the list, and IDs that older WinGet versions shorten still find their program.
- Windows apps that can't be removed are recognised and protected.

Root causes and tests: [docs/BUGFIXES-1.2.md](https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/blob/main/docs/BUGFIXES-1.2.md).

## [1.1.0] - 2026-10-29

Source only; there was no separate download.

### Added
- **Post-uninstall verification:** every deleted item is looked up again and the PC is re-scanned.
- Responsive layout: the sidebar becomes an icon rail in narrow windows.

### Changed
- Install-tracker snapshots are about three times faster (31.6 s to 10.6 s on the test PC).
- Deletions, backups and process lookups no longer block the window.

### Fixed
- Overlapping toolbars and cards on several pages.

## [1.0.0] - 2026-10-29

First public release: uninstaller with Safe, Moderate and Advanced leftover scans, safety engine, quarantine and registry backups,
install tracker, WinGet, performance insights, live monitor, duplicate and orphan finder, privacy cleaners and Hunter mode.

[1.2.0]: https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/compare/v1.0.0...main
[1.1.0]: https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/commit/30ddff9
[1.0.0]: https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/releases/tag/v1.0.0
