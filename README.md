# Tyler's Roblox Account Manager

Save Roblox games and open them in separate Microsoft Edge profiles. You choose the account in the manager, then click **Play** on Roblox.

[**Download for Windows (ZIP)**](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/releases/download/v1.2.1/Tyler-Roblox-Account-Manager-1.2.1-Windows.zip) · [Release notes and checksums](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/releases/tag/v1.2.1) · [How it works](REVIEW.md) · [Source code](Manager.cs)

**Version 1.2.1** · Unofficial, unsigned app. Requires Windows, Microsoft Edge installed in Program Files, .NET Framework 4.8 and the Roblox player to play games. No GitHub account, developer tools or administrator access needed to run the manager.

## First-time setup

1. **Download the Windows ZIP** above. Right-click it in File Explorer and choose **Extract All**. Open the extracted folder and double-click **Tyler's Roblox Account Manager.exe**. Leave **Multi-client** off for normal use.
2. **Save a game.** Paste a public Roblox game page link or its numeric Place ID. For example, enter `189707` for Natural Disaster Survival. Click **Save Game**. The manager looks up the title and saves the game for all ten slots in your Windows account.
3. **Open your first account.** Select the saved game, choose **Main** and click **Join Game**. A separate Edge window or tab opens. Sign in on the official Roblox website if prompted. Check the username and click **Play**. If the Roblox player is missing, follow the installation instructions on Roblox.
4. **Add another account.** Choose **Alt**, click **Join Game** and sign in to the other account in that Edge profile. Each slot has its own browser data. Even if you're already signed in through your usual browser, a new slot can ask you to sign in.

**Main** and **Alt** are labels you can change with **F2**. Renaming a slot leaves the signed-in account unchanged. Right-click a saved game to refresh its title or remove it. If a title lookup fails, you can still use the saved Place ID.

![Games list with Epic Minigames selected and the Alt profile ready to open the game in Edge](docs/manager.png)

*The screenshot uses example accounts and games from the offline tests.*

## Troubleshooting

- **Can't find the app?** Use the download above. GitHub's **Code → Download ZIP** contains source files for developers.
- **Windows shows an unfamiliar publisher?** This app is unsigned. [Check the download](#verify-the-download) and review the source before deciding whether to run it. Leave Windows security protections enabled.
- **The wrong account appears?** Check the username in the Edge window opened by that slot. Sign out there and sign back in with the intended account.
- **Edge opens but the game hasn't started?** Click **Play** on the game page and allow the official Roblox player to open if prompted.

## Privacy and multi-client use

- **Sign-in stays in Edge.** The manager doesn't request passwords, read browser cookies or import tokens. Edge can keep sessions signed in. Anyone using your Windows login may be able to open them.
- **Keep your data private.** The manager stores game settings and Edge profile folders under `%LOCALAPPDATA%\Tyler's Roblox Account Manager`. Never share that folder.
- **Multi-client starts off.** It attempts to allow more than one player in a Windows session. It can fail or carry account risk. Use it only where permitted. Leave it off for ordinary profile switching.
- **Review before running.** No admin access, disabled protections or antivirus exclusions are required. See [the code walkthrough and privacy notes](REVIEW.md) for network destinations, file storage and the limits of testing.

## Upgrading from 1.2.0

Before opening 1.2.1, close the old manager and its Edge windows. In File Explorer, open **%LOCALAPPDATA%** and find the old account manager folder. Look for `slots.txt`, `games.tsv` and the `Browser` folder inside. Rename the entire folder to **Tyler's Roblox Account Manager**. Keep it in the same Windows account and location.

If the new folder already exists, skip the rename. If both folders exist, keep both and check which holds your settings before continuing. Never overwrite a profile. Repeat for each Windows user who used the old version. Use only the new app afterward. Edge may ask you to sign in again.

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

Download the [v1.2.1 source ZIP](https://github.com/Tylerschroeder-bit/tylers-roblox-account-manager/releases/download/v1.2.1/Tyler-Roblox-Account-Manager-1.2.1-Source.zip) and extract it. Read [Manager.cs](Manager.cs) and [build.ps1](build.ps1), then open Windows PowerShell in the extracted folder. The build uses Microsoft's installed .NET Framework compiler. No package restore is needed.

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

