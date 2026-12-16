# Logos

Logos is a C# application designed to parse Bible verse text from `theWord` Bible software clipboard and display it on the screen.

## Build and test

Use Windows 11 and the .NET 11 SDK. Run these commands from the repository root.

```powershell
dotnet build Logos.slnx -c Release
dotnet test Logos.slnx -c Release --no-build
```

## Usage

1. Start Logos and copy a reference such as `約 3:16` from theWord. Automatic detection is enabled by default. You can also paste a reference manually or enter custom text and press Enter.
2. Drag projected text to reposition it. Use the mouse wheel to change its size.
3. Press Esc or right-click the projected text to dismiss it. If another application owns the global Esc shortcut, click the overlay first or use right-click.
4. On the drawing page, choose a pen color and width. Start drawing to annotate a snapshot of the selected screen. Press Esc or right-click to return.

## Settings

The settings page controls the theme and target display. When the selected monitor is unavailable, Logos uses the primary display. Automatic clipboard clearing is off by default. If enabled, it applies only after a recognized reference is displayed automatically.

Portable installations keep `LOGOS.json` next to the executable. Under Program Files, new installations use `%LocalAppData%\Logos\LOGOS.json`. Existing portable files take precedence. Logos attempts to preserve malformed settings as `LOGOS.json.invalid` before loading defaults.

## Architecture

- `Core` parses and formats references independently of WPF.
- `Models` defines persisted settings and cached font and color lists.
- `ViewModels` holds shared commands and projection state across pages.
- `Services` handles persistence, clipboard notifications, hotkeys, themes, display capture and overlay lifetime.
- `Views`, `Controls`, `Converters` and `Resources` contain the WPF interface.
- `Logos.Tests` exercises parsing, settings recovery and presentation behavior with an in-memory presentation service.

## Contributing

Contributions are welcome! Please submit a pull request or open an issue.

## License

This project is licensed under the MIT License.
