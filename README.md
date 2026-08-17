## Maui T-Quilla Sunrise

A Windows .NET MAUI desktop app for managing your SQL Server credentials in the Windows Credential
Manager, driven by `cmdkey`.

> Built to learn MAUI. It targets Windows only.

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for more details.

## Acknowledgements

- [.NET MAUI](https://dotnet.microsoft.com/apps/maui)
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/MVVM)
- [CommunityToolkit.Maui](https://github.com/CommunityToolkit/Maui)
- MauiLeftSideNavBar — the left-side navigation control, built alongside this app

## Contact

For any questions or feedback, please contact me at ejritter87@gmail.com.

---

## What it does

On startup the app runs `cmdkey /list` and parses every entry it finds. Anything that cannot be
parsed into `server.domain.tld:port` form is reported as unmanageable and left alone.

The app is organised as two pages behind an always-visible left navigation bar:

### 1. User Info

Enter the username and password that will be written to every server you manage. Each field has an
**Add** button to commit it and an **eye** toggle to reveal or mask it.

Credentials are held in memory only for the lifetime of the app — nothing is written to disk.

**You cannot leave this page until both fields are set.** Clicking *Servers* beforehand raises a
modal prompt that cannot be dismissed by clicking outside it, and the navigation is cancelled.

### 2. Servers

- **Add a server** — type `Server.Domain.com:Port` and press Return or the **+** button. The address
  must be in that exact form or it cannot be managed.
- **Update All Credentials** — rewrites the credential of every server currently listed, after a
  confirmation that lists them.
- **Domain picker** — scope the list to one domain, or `###-ALL-###` for everything.
- **Search** — filters by server, domain, or port. Press **Return** to filter immediately, or just
  stop typing: the filter runs automatically 3 seconds after the last keystroke. Clearing the box
  restores the full list for the selected domain.
- **Multi-select and remove** — select any number of servers; **Remove Selected** shows a
  confirmation listing exactly what is about to be deleted before anything is removed.

When the last server in a domain is removed, that domain disappears and the picker falls back to
`###-ALL-###`.

## What it does not do

- Validate credentials against any system. You are assumed to know the correct credentials for the
  domains you are managing.
- Store credentials. Username and password live only for the application's lifetime.
- Target any platform other than Windows.

---

## Building

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) with the `maui-windows` workload
- Visual Studio 2026 (or 2022 17.x+) with the .NET MAUI workload
- Windows 10 version 2004 (19041) or later, x64

### The SDK pin matters

`global.json` pins the SDK to the **10.0.x** band on purpose. If a .NET 11 preview SDK is also
installed, it wins by default, and its `maui-windows` workload builds this `net10.0` app into a
binary that dies during native Windows App SDK startup with `0xC000027B` — no managed exception, no
event-log entry, just an immediate exit. Leave the pin in place.

### Build and run

```bash
dotnet build MauiTquillaSunriseApp.slnx
```

```bash
dotnet build MauiTquillaSunrise/MauiTquillaSunrise.csproj -f net10.0-windows10.0.19041.0 -t:Run
```

The app is unpackaged (`WindowsPackageType=None`) and ships the Windows App SDK runtime with it
(`WindowsAppSDKSelfContained`), so no machine-wide runtime install is needed.

### Navigation package

The left navigation bar comes from `MauiLeftSideNavBar`, which is **not** published to nuget.org. It
restores from the local feed `C:\Dev\artifacts\MauiLeftSideNavBar` (registered machine-wide as NuGet
source `mauiLeftSideNavBar`). Source lives at `C:\Dev\MauiLeftSideNavBar`; rebuild it with:

```bash
dotnet pack src/MauiLeftSideNavBar/MauiLeftSideNavBar.csproj -c Release
```

## Architecture

See [.agent/project_overview.md](.agent/project_overview.md) for the service layer, the nav-host
re-parenting constraints, and the styling system.
