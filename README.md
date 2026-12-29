# SCRAPX 0.7.3 BETA

A native Windows utility for RUST players. Built with C# / .NET 8 / WPF / MVVM. No WebView, no Electron.

**Status:** early development. The GRAPHICS and DROPS tabs are implemented with demo data only. All other sections show "THIS SECTION IS UNDER DEVELOPMENT".

## Game isolation

SCRAPX is a fully independent application. It does not read or modify RUST files, game configs or process memory, and it does not interact with Easy Anti-Cheat. IMPORT, EXPORT, APPLY and CLAIM are currently demo stubs and write nothing to disk. This is not a guarantee against bans.

## Build

- Locally (Windows, .NET 8 SDK): `dotnet build src/SCRAPX/SCRAPX.csproj`
- Or with GitHub Actions: `.github/workflows/build.yml` publishes a single-file `.exe` to Releases.

## Replacing graphics

| What | Where |
| --- | --- |
| Font | `Themes/Fonts.xaml` |
| Icons | `Themes/Icons.xaml` |
| Logo and banner | `Themes/Brand.xaml` |
| Colors | `Themes/Colors.xaml` |

Put asset files into `src/SCRAPX/Assets/`.

## Performance

No background timers, polling or animations. RAM and CPU measurements have not been done yet.

## Server list source (0.7.1)

The SERVERS tab needs a data source. BattleMetrics made its API paid in July 2026, so SCRAPX uses Steam by default:

- **Steam (free):** create a personal Steam Web API key at https://steamcommunity.com/dev/apikey (domain: `localhost`) and paste it into SERVERS > SOURCE. Gives players, slots, last wipe, group limit, type and wipe cycle. Rates and BP wipe are guessed from the server title. The online chart is built locally from your own refreshes.
- **BattleMetrics (optional, paid):** paste a token to get the full 7-day chart and next wipe.

Keys are stored on your PC in `%APPDATA%\SCRAPX\server_settings.json` in plain text (not encrypted). Never share them.
