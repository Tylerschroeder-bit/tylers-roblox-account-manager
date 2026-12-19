# How the manager works

This guide follows a click through version 1.2.1. The links point to the implementation in [Manager.cs](Manager.cs). All application code is in that file. [Tests.cs](Tests.cs) is compiled only for the separate test runner.

## Saving an experience

Suppose you paste `https://www.roblox.com/games/189707/Natural-Disaster-Survival`.

1. [FavoriteGame.Parse](Manager.cs#L28-L54) extracts the positive numeric Place ID `189707`. The title in the URL is ignored. Only public game pages and numeric IDs are intended. Use Roblox directly for private invitations.
2. [SaveGame and LoadName](Manager.cs#L352-L373) save the numeric ID, select the entry and request its display name. Saving the same ID again refreshes the existing row.
3. [RobloxNames.Fetch](Manager.cs#L101-L139) uses two HTTPS requests to get the experience ID and title. The title is matched to the returned experience ID. Different places can share the same experience name.
4. [Library](Manager.cs#L141-L222) saves the title and selection locally. An unavailable title leaves the Place ID usable. Right-click a game to retry the lookup or remove the entry.

## Choosing Main or Alt

[Account](Manager.cs#L56-L82) gives each of ten slots a separate Edge user data folder. Main uses `Browser\Slot01` and Alt uses `Browser\Slot02`. Right-click the account selector or press **F2** to rename a slot. The label is set by the user and does not verify the identity signed in to Roblox.

[Join](Manager.cs#L380-L385) takes the selected game and profile. The app rebuilds a public Roblox URL from the number, checks it against an allowlist and [starts Edge](Manager.cs#L256-L261). For the example above, Edge receives `https://www.roblox.com/games/189707/-` and the chosen profile directory. The app never runs pasted text as a shell command.

The user chooses **Play** on Roblox. Check the username on the site first. Browser policies can affect which profile opens.

## Multi-client

[PairMode](Manager.cs#L224-L242) is off each time the manager starts. Enabling it requests a Windows synchronization object in the current session to try to allow multiple clients. It checks for existing player processes in that session first. [The confirmation](Manager.cs#L415-L423) explains the risk. Closing the manager releases its hold on the object.

This can fail or cause account restrictions. Use only where permitted. The app does not inject code into the player, change game files or run gameplay macros.

## Network and local data

| Component | Data and destination |
| --- | --- |
| Public lookup | `apis.roblox.com/universes/v1/places/{placeId}/universe` receives a numeric Place ID. |
| Title lookup | `games.roblox.com/v1/games?universeIds={id}` receives the numeric experience ID. |
| Game page | Edge navigates to `www.roblox.com` in the selected profile. Edge and the Roblox site handle normal web requests and sign-in. |
| Saved settings | `slots.txt` stores aliases and a legacy selection. `games.tsv` stores the list, titles and selected ID. |
| Browser sessions | Edge maintains its own data under the `Browser` subfolder. Signed-in sessions can persist after the manager closes. |

The two lookup requests disable cookies, redirects and default Windows credentials. Roblox can still see normal connection information such as the source IP address. The manager has no telemetry, automatic updates, background listener or remote command service.

All three local items live under `%LOCALAPPDATA%\Tyler's Roblox Account Manager`. The saved file formats are unchanged. See the [upgrade steps](README.md#upgrading-from-120) before opening the new app. **Keep this entire folder private.** Anyone who can use your signed-in Windows session may be able to open your signed-in accounts through the profile selector. For a shared PC, use separate Windows logins. Review [Roblox's account safety guidance](https://en.help.roblox.com/hc/en-us/articles/203313380-Keep-Your-Account-Safe).

## Review the build

Read [build.ps1](build.ps1) before running it. It uses the installed .NET Framework compiler and framework assemblies. It does not fetch packages. The ordinary build compiles the application without running it. With `-Test`, the script compiles and runs a separate test executable.

The test runner uses fictitious profiles, temporary settings under `build`, and simulated API responses. It captures the intended Edge command before it runs. The screenshot in the README comes from this test. No live account is needed. The suite does not test login, actual client launches or multi-client behavior.

For the 1.2.1 release, a local rebuild with Microsoft C# compiler 14.8.10001.0 and the same output filename matched the distributed application outside the PE timestamp and .NET module version ID. This was a local comparison. It does not certify security or guarantee identical hashes for future builds.

## Attribution

This Windows application adapts portions of [ic3w0lf22/Roblox-Account-Manager at 73a291e](https://github.com/ic3w0lf22/Roblox-Account-Manager/tree/73a291ef3ba4834a9738cbce47f02f3b3b31c3b5), including the account and favorite-game concepts and optional multi-client behavior. It uses a different interface, public title lookup and Edge-based launch flow. The upstream account authentication, cookie import, remote server and updater are omitted. See [LICENSE.txt](LICENSE.txt) for GPLv3 terms and the warranty disclaimer.

