# MauiTquillaSunrise — Project Overview

> Generated during the left-nav / pure-XAML refactor. Keep this current when the architecture moves.

## Purpose

A Windows-only .NET MAUI desktop app for managing SQL Server credentials in the **Windows Credential
Manager**. It shells out to `cmdkey` to list, add, and delete credential targets, presenting them
grouped by domain.

It deliberately does **not** validate credentials against any server, and does **not** persist them:
the username and password live in memory only and are gone when the app closes.

## Tech stack

| Item | Value |
| --- | --- |
| Target framework | `net10.0-windows10.0.19041.0` (Windows only — no Android/iOS/MacCatalyst) |
| SDK | Pinned to **10.0.400** by `global.json` (see "Build gotchas") |
| MAUI | `Microsoft.Maui.Controls` 10.0.90, workload `maui-windows 10.0.20` |
| MVVM | `CommunityToolkit.Mvvm` 8.4.2 — partial properties, not backing fields |
| Toolkit | `CommunityToolkit.Maui` 15.0.0 (`IPopupService`) |
| Navigation | `MauiLeftSideNavBar` **1.1.3** (local NuGet feed, see below) |
| Icons | `IconFont.Maui.FluentIcons` (transitively via MauiLeftSideNavBar) |
| UI style | **Pure XAML.** C# Markup was used briefly (commit `4831947`) and has been fully removed. |

## Architecture

```
App (Application)
 └── AppShell (Shell, flyout disabled — kept only so Shell.Current anchors popups)
      └── LeftNavHostPage : MauiLeftSideNavBarPage
           ├── nav item "User Info" → UserInfoPage   (default)
           └── nav item "Servers"   → ServersPage
```

MVVM over a service layer:

| Layer | Types |
| --- | --- |
| Pages | `LeftNavHostPage`, `UserInfoPage`, `ServersPage`, `GeneralAlertPopup`, `CredentialsRequiredPopup` |
| ViewModels | `UserInfoViewModel`, `ServersViewModel`, `GeneralAlertPopupViewModel`, `CredentialsRequiredPopupViewModel` |
| Services | `ICmdKeyRunner`, `ICredentialService`, `IServerService`, `IDialogService` |
| Models | `ServerModel`, `DomainModel`, `UserModel` |
| Helpers | `Utility/Utilities.cs` — `cmdkey` string formatting and server-name parsing |

- `ICmdKeyRunner` is the only thing that starts a process. Fully async — nothing blocks the UI thread.
- `IServerService` owns the servers, the domains, and the per-domain index. It exposes plain
  read-only lists rather than `ObservableCollection`, because it works on background threads and
  mutating a bound observable collection off the UI thread throws. ViewModels project those
  snapshots into their own observable collections on the main thread.
- `ICredentialService` holds the in-memory `UserModel` and is what the navigation guard queries.
- `IDialogService` wraps `IPopupService` so no ViewModel touches `Shell.Current` or `PopupOptions`.

All services and both page ViewModels are **singletons**.

## Three things to know about the nav host

`MauiLeftSideNavBarPage` activates a page by taking its `Content`, setting `page.Content = null`, and
re-parenting that view into its own content area. Consequences the code is built around:

1. **Page lifecycle events never fire — and neither does `Loaded`.** `OnAppearing` is dead, and an
   `EventToCommandBehavior` on `Loaded` attached to the content root does **not** fire either
   (verified: the server list stayed empty until Reload was pressed). `ServersViewModel.EnsureLoaded()`
   is therefore called by `LeftNavHostPage` from the nav item's page factory, which runs on every
   activation and no-ops after the first.
2. **Bindings must be anchored on the content root.** `x:DataType` is declared on the root layout as
   well as the `ContentPage`, because the layout is what survives the re-parent.
3. **Page factories must return the same instance.** `AddNavItem`'s factory is invoked on every
   activation while the drained content is cached once, so pages are registered as DI singletons.

`App.CreateWindow` resolves `AppShell` from `IServiceProvider` rather than taking it as a constructor
parameter. Constructor arguments are built before the constructor body runs, so injecting the shell
would inflate every page's XAML before `InitializeComponent()` merged `Colors.xaml` / `Styles.xaml`
into `Application.Resources`, and every `StaticResource` lookup would fail.

## Navigation guard

`UserInfoPage` cannot be left until both a username and a password are set. This required a library
change: `MauiLeftSideNavBar` 1.1.2 had no way to cancel a navigation (`ActivateNavItem` was private
and each item's tap was a bare `Command`). Version **1.1.3** adds:

```csharp
public Func<string, string, Task<bool>>? NavigatingAsync { get; set; }   // (fromLabel, toLabel)
```

`LeftNavHostPage.GuardNavigationAsync` returns `false` and shows `CredentialsRequiredPopup` with
`CanBeDismissedByTappingOutsideOfPopup = false`. The guard is bypassed for the default item and for
the programmatic `NavigateTo`, so the consumer can always move the selection itself.

Library source: `C:\Dev\MauiLeftSideNavBar`. It packs to the local feed
`C:\Dev\artifacts\MauiLeftSideNavBar`, which is registered machine-wide as NuGet source
`mauiLeftSideNavBar`. It is **not** on nuget.org.

## Search behaviour on ServersPage

- Pressing **Return** filters immediately and cancels any pending idle timer.
- Otherwise the filter runs **3 seconds** after typing stops; the timer restarts on every keystroke
  (`CancellationTokenSource` + `Task.Delay`, in `ServersViewModel.RestartSearchDebounce`).
- An empty box on either trigger clears the filter and restores every server in the selected domain.
- Matching is case-insensitive across `ServerName`, `DomainName`, and `Port`.

## Multi-select on ServersPage

`CollectionView.SelectedItems` binds **OneWayToSource** and the view mutates its list in place
without ever re-assigning, so a `SelectedItems="{Binding ...}"` binding never reached the ViewModel
and the Remove button stayed hidden. The selection is instead handed over explicitly:

```xml
SelectionChangedCommand="{Binding SelectionChangedCommand}"
SelectionChangedCommandParameter="{Binding Source={x:Reference ServerList}, Path=SelectedItems}"
```

The parameter is the same live `IList<object>` the view owns, so the ViewModel can also clear the
view's selection after a delete.

## Styling

- Single dark "retro" palette derived from `Resources/Images/retro_background.svg`. All colours are
  `Tquilla*` keys in `Resources/Styles/Colors.xaml`; no literal colours appear in page XAML.
- `Resources/Styles/Styles.xaml` holds the scale (4/8/12/16/24/32 spacing, 28/20/16/14/12 type),
  surfaces (`PanelBorder`, `ListRowBorder`, `BadgeBorder`, `InputShellBorder`), and buttons
  (`PrimaryButton`, `SecondaryButton`, `DangerButton`, `IconButton`). Interactive targets are ≥44dp
  and carry `VisualStateManager` states.
- There is **no light theme**, so the styles do not use `AppThemeBinding`. See follow-ups.

## Build gotchas

- **`global.json` pins SDK 10.0.400 and must stay.** This machine also has SDK `11.0.100-preview.6`,
  whose workload band ships `maui-windows 11.0.0-preview`. Building this `net10.0` app with that SDK
  produces a binary that dies during native Windows App SDK startup with `0xC000027B`
  (`STATUS_STOWED_EXCEPTION`) before any managed code runs — no exception, no event-log entry.
  Pinning to 10.0.400 (`maui-windows 10.0.20`) resolves it.
- `WindowsAppSDKSelfContained=true` — the app is unpackaged (`WindowsPackageType=None`), so it ships
  the Windows App SDK runtime instead of depending on a machine-wide install of a matching version.
- `Colors.xaml` / `Styles.xaml` are `MauiXaml` (compiled dictionaries), not `MauiAsset`.

## Refactor log — left-nav + pure-XAML rewrite

What this change set did, for anyone reading the diff cold.

### Structure

- Replaced the single `MainPage` with `UserInfoPage` + `ServersPage` behind `LeftNavHostPage`.
- **Reverted the C# Markup experiment** (commit `4831947`). Every page, popup, and item template is
  XAML again; `CommunityToolkit.Maui.Markup` is gone, as are `Controls/*`, `View/`, `BasePage`,
  `BasePopup`, and `HotReloadService` (that existed only because C# Markup does not hot-reload).
- Split the 646-line `MainViewModel` into `UserInfoViewModel` + `ServersViewModel` over
  `ICmdKeyRunner` / `ICredentialService` / `IServerService` / `IDialogService`.
- Models moved from field-based `[ObservableProperty]` to partial properties.
- Consolidated onto `MauiTquillaSunriseApp.slnx`; deleted the legacy `.sln` (it mapped
  `Debug|x64` → `Release|Any CPU`) and the stale `MauiTquillaSunrise.Tests` folder, which held only
  build output with no sources and was never tracked.

### Behaviour changes (deliberate, not refactoring artefacts)

- **"Update All Credentials" was broken and now works.** It wrote the credential using the bare host
  name but verified using `server.domain:port`, so the check could never match and it always
  reported failure. Both sides now use the full address.
- **Adding an existing server no longer deletes it.** The old `switch (found)` removed the server on
  a duplicate add; the behaviour is now add-or-update.
- **Alerts no longer show a Cancel button** — only true confirmations do (`ShowCancel`). The delete
  confirmation is unchanged: same prompt, same server listing, same boolean result.
- `GeneralAlertPopupViewModel.ApplyQueryAttributes` no longer throws when a caller omits a key.

### Async correctness

Every `async void` command became `async Task` with a `CancellationToken`; the `cmdkey` shell-out
moved off the UI thread (it used `ReadToEnd()`); the manual `_isBusy` flag became an observable
`IsBusy` driving `CanExecute`; and the domain dictionary is keyed by `string` rather than by a
mutable `DomainModel` with no `Equals`/`GetHashCode`.

### Two defects found during on-device verification

Both were introduced by this refactor and are fixed — see the nav-host and multi-select sections
above for the mechanism:

1. `Loaded` does not fire on re-parented nav-host content, so the server list stayed empty until
   Reload was pressed. Fixed with `ServersViewModel.EnsureLoaded()`.
2. `CollectionView.SelectedItems` binds OneWayToSource and mutates in place, so the ViewModel never
   saw a selection and **Remove Selected** never appeared. Fixed with
   `SelectionChangedCommandParameter`.

Verified on device: nav shell, guard blocking + modal popup, search on Return, 3s idle search,
empty-box reset, multi-select, and delete-with-confirmation against a throwaway credential that was
added and then removed through the app.

### Companion library change — not in this repo

The navigation guard required a new hook in `MauiLeftSideNavBar`, released as **1.1.3**:

```csharp
public Func<string, string, Task<bool>>? NavigatingAsync { get; set; }
```

That source lives at `C:\Dev\MauiLeftSideNavBar`, which **is not under version control**. The change
is additive, so existing consumers on 1.1.2 are unaffected, but the only durable artefact is the
package in `C:\Dev\artifacts\MauiLeftSideNavBar`. Putting that repo under git is listed below.

## Follow-ups

- [ ] Serilog file logging per the `maui-mvvm-development` standard (rolling, 1-day retention,
      `%LocalAppData%`). Currently only `AddDebug()` in DEBUG.
- [ ] A genuine light palette plus `AppThemeBinding` throughout, if the app should ever follow the
      system theme.
- [ ] Recreate the xUnit test project. The old `MauiTquillaSunrise.Tests` folder held only stale
      build output — no sources, never tracked by git — and has been deleted. Highest-value targets:
      `ServersViewModel` filtering/debounce and `ServerService` parsing.
- [ ] `Utilities.GetFullServerName` throws `InvalidDataException` for control flow on every malformed
      credential target; a `TryParse` shape would be cheaper and clearer.
- [ ] `Utilities.GenerateBogusServers` is test-only scaffolding still shipping in the app. The dev
      machine's credential store is full of its output (`server0`–`server50`), all of which the app
      correctly reports as unmanageable.
- [ ] **Put `C:\Dev\MauiLeftSideNavBar` under version control.** The 1.1.3 guard hook this app now
      depends on exists only as working-tree source plus a packed `.nupkg` on a local feed. If that
      folder is lost, this app cannot be restored from a clean machine.
- [ ] `MauiLeftSideNavBar` is not on nuget.org and its `PackageProjectUrl` is still the
      `YourGitHub` placeholder.
