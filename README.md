# Tyler's Roblox Account Manager

Save Roblox games once, pick a Microsoft Edge profile and open the game page in that profile. You choose **Play** on Roblox.

[**Download v1.2.1 for Windows**](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/releases/tag/v1.2.1) · [Read the source](Manager.cs) · [How it works](REVIEW.md) · [Verify the download](#verify-the-download)

![Games list with Epic Minigames selected and the Alt profile ready to open the game in Edge](docs/manager.png)

*Sample data from the offline test. This is an unofficial, unsigned Windows app.*

## Upgrading from 1.2.0

Before opening 1.2.1, close the old manager and its Edge windows. In File Explorer, open **%LOCALAPPDATA%** and find the old account manager folder. Look for `slots.txt`, `games.tsv` and the `Browser` folder inside. Rename the entire folder to **Tyler's Roblox Account Manager**. Keep it in the same Windows account and location.

If the new folder already exists, skip the rename. If both folders exist, keep both and check which holds your settings before continuing. Never overwrite a profile. Repeat for each Windows user who used the old version. Use only the new app afterward. Edge may ask you to sign in again.

## Get started

1. Download the Windows ZIP from the release page. Extract it and open **Tyler's Roblox Account Manager.exe** as a normal user. You'll need Windows, Microsoft Edge and .NET Framework 4.8.
2. Paste a public game link or a numeric Place ID, then click **Save Game**. The manager looks up the experience name on Roblox. Saved games are shared across the ten profile slots for this Windows user.
3. Choose **Main** and click **Join Game**. Sign in on the official Roblox website in Edge if needed. Check the username before pressing **Play**.
4. For a different account, select **Alt** and repeat. The label is a shortcut you control. It cannot confirm who is signed in.

Right-click a saved game to refresh its name or remove it. To rename a profile, select it and press **F2**. A failed name lookup leaves the Place ID available.

## Before you run it

- **Sign-in stays in Edge.** The manager doesn't request passwords, read browser cookies or import tokens. Edge can keep sessions signed in. Anyone using your Windows login may be able to open them.
- **Keep your data private.** The manager stores game settings and Edge profile folders under `%LOCALAPPDATA%\Tyler's Roblox Account Manager`. Never share that folder.
- **Multi-client starts off.** It attempts to allow more than one player in a Windows session. It can fail or carry account risk. Use it only where permitted. Leave it off for ordinary profile switching.
- **Review before running.** No admin access, disabled protections or antivirus exclusions are required. See [the code walkthrough and privacy notes](REVIEW.md) for network destinations, file storage and the limits of testing.

## Verify the download

Compare the Windows ZIP with `SHA256SUMS.txt` on the [release page](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/releases/tag/v1.2.1). In PowerShell, from the download folder, run

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\Tyler-Roblox-Account-Manager-1.2.1-Windows.zip
```

The expected SHA-256 for the **extracted executable** is

```text
47B895B8EC9130879EB17AE73AE596748576F4D70041629041044ABBACD5BE06
```

Matching hashes identify the files in this release. They do not establish safety. The executable is unsigned and has no independent security certification.

## Build or test from source

Download the [v1.2.1 source](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/tree/v1.2.1) and extract it. Read [Manager.cs](Manager.cs) and [build.ps1](build.ps1), then open Windows PowerShell in the extracted folder. The build uses Microsoft's installed .NET Framework compiler. No package restore is needed.

```powershell
.\build.ps1
```

The output is in `build\`. The compiler generates a fresh timestamp and module ID, so your rebuilt executable may have a different hash. To run the separate [offline checks](Tests.cs), use

```powershell
.\build.ps1 -Test
```

The checks use sample settings and intercept Edge launch requests. They cover game selection, saved profiles, input validation, lookup failures and account routing. They never sign in or join a live game.

## Credits and license

Adapted from [ic3w0lf22/Roblox-Account-Manager](https://github.com/ic3w0lf22/Roblox-Account-Manager/tree/73a291ef3ba4834a9738cbce47f02f3b3b31c3b5). Distributed under [GPL version 3](LICENSE.txt), without warranty. This project is independent of Roblox Corporation.

