# Troubleshooting

Start with **Activity & recovery** in the app. It lists everything Unravel did and every error, and the same log is in
`%LOCALAPPDATA%\Unravel\Logs`.

## "Windows protected your PC" when starting Unravel

The download isn't code-signed yet, so SmartScreen doesn't recognise it. Check that your file matches the SHA-256 on the
[release page](https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/releases/latest):

```powershell
Get-FileHash .\Unravel-*-win-x64.exe -Algorithm SHA256
```

If it matches, choose **More info → Run anyway**. You can also [build it from source](../README.md#%EF%B8%8F-build-from-source).

## A leftover can't be ticked

It is blocked because it is system-critical, for example a Windows folder or a core service. This can't be overridden.

## Some leftovers are still present after deleting

- **After restart** means the file was in use. Windows removes it at the next restart.
- Items for all users (Program Files, `HKEY_LOCAL_MACHINE`) need administrator rights. Press **Restart as administrator** and scan again.
- **Kept** means you left the item unticked.

## The program is still installed after its uninstaller ran

Its uninstaller failed or was cancelled. The wizard shows the reason when the uninstaller reports one. While Windows still
lists the program, Unravel pre-selects nothing. Useful next steps:

- *Another installation is running*: wait for it to finish, or restart Windows.
- *Needs administrator rights*: use **Restart as administrator**.
- A broken Windows Installer program: try **Repair** first, then uninstall. **Forced MSI uninstall** is in its right-click menu when it applies.
- The uninstaller is missing or always fails: select the program and use **Forced uninstall**.
- An entry for a program that is already gone: right-click it and choose **Remove entry**. It is backed up first.

## A program isn't in the list

Unravel lists what is registered with Windows. A portable app that was only unzipped has nothing to list: delete its folder.
If an installed program disappeared from the list but its files are still there, use **Forced uninstall** and type its name.
Components and updates are hidden by default; you can show them under **Settings › Uninstaller**.

## No restore point was created

Restore points need administrator rights and System Protection switched on. Windows may also skip one if another was made in the last 24 hours.

## Package manager shows an error

It uses Microsoft's WinGet. If WinGet is missing or too old, install or update **App Installer** from the Microsoft Store.

## Undo a cleanup

| What was removed | Where to restore it |
|---|---|
| Registry keys and values | **Settings › Registry backups** |
| Files in quarantine | **Activity & recovery** |
| Files from the uninstall wizard | Windows Recycle Bin (unless you turned that option off) |
| An install-tracker cleanup | **Install tracker › Undo cleanup** |

Secure delete and free-space wiping can't be undone.

## Still stuck?

[Open a bug report](https://github.com/Mahdi-hasan-shuvo/unravel-uninstaller/issues/new?template=bug_report.yml) with the
version from **About & help** and the relevant log lines. Remove anything private first.
