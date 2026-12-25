# Symbolic Link Creator

A small Windows desktop app that creates symbolic links and directory junctions from a simple drag-and-drop window. It saves disk space: keep the files in one place and link them into other folders.

![Symbolic Link Creator](Screenshot.png)

## Features

- **Two-stage window** — a compact drop zone first, then the item list and controls.
- **Drag & drop** — drop files and folders (one or many). Duplicate drops are ignored.
- **Grid or list view** — choose the item view in the options menu.
- **Batch processing** — each item shows a colored status: OK, or the reason it failed.
- **Manage items** — remove selected items (Delete key or Remove button) or clear all.
- **Destination history** — the destination box remembers recent folders. Open the list with the arrow or Alt+Down.
- **Two link types** — symbolic links (files and folders, needs admin) or junctions (folders only, no admin prompt).
- **Skip or overwrite** — when the link name already exists in the destination, skip it or replace it. Overwrite removes only an existing link or junction, never a real file or folder.
- **UAC on demand** — the app runs as a normal user. It asks for admin rights only when it creates symbolic links.
- **Open Dest** — open the destination folder in File Explorer after creation.
- **Options menu** — item view (List/Grid), default behavior when a file exists (Skip/Overwrite), and a window opacity slider (30% to 100%).
- **Translucent rounded window** — resizable, with a custom title bar; remembers its settings.
- **Single .exe** — framework-dependent; see [Requirements](#requirements).

## Download

Choose one of these two files:

1. `SymLinkGUI.exe` (about 150 MB) — self-contained. No .NET runtime needed. Download from the [Releases page](https://github.com/IRocK93/Symbolic-Link-Creator/releases).
2. `Symbolic.Link.Creator.exe` (about 200 KB) — needs the .NET 8 Desktop Runtime. Download from the [Releases page](https://github.com/IRocK93/Symbolic-Link-Creator/releases). Also in the repo root.

Both files do the same job. The auto-updater picks the small one when .NET 8 is installed.

Updater asset selection (simplified):
- If .NET 8 Desktop Runtime is installed, prefer `Symbolic.Link.Creator.exe`.
- Otherwise prefer `SymLinkGUI.exe`.
- If the preferred asset is missing, fall back to the first `.exe` asset.

## Requirements

- Windows 10 or 11, 64-bit.
- [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0). The .exe is small (about 200 KB) and needs this runtime to start.

## Usage

1. Run `Symbolic Link Creator.exe`.
2. Drag files or folders from File Explorer onto the drop zone.
3. Set the **Destination** folder: type a path, pick one from the history list, or use **Browse**.
4. Set **Skip existing?**:
   - **Skip** — keep the item that already exists in the destination.
   - **Overwrite** — remove an existing link or junction with the same name and create the new link instead.
5. Turn on **Junctions** if you want folder junctions without the UAC prompt (see the table below).
6. Click **Create Symbolic Links**. For symbolic links, accept the Windows UAC prompt.
7. Read the result line below the button, then use **Open Dest** to view the links.

**Reset** clears the item list and returns to the drop window. **Esc** closes the drop window. **Delete** removes the selected items from the list.

## Symbolic links vs junctions

|  | Symbolic links | Junctions |
|---|---|---|
| Works for | Files and folders | Folders only |
| Target location | Any drive or network path | Same drive only |
| Admin rights | Yes (UAC prompt) | No |
| Created with | `CreateSymbolicLink` (Win32) | `mklink /J` |

In both modes, the item in the destination has the same name as the source item. Each item succeeds or fails on its own; a failure on one item does not stop the rest.

## Options menu

Click **☰** to open the options menu. The menu closes with the **Close** button, the **☰** button, or a click anywhere outside the menu.

- **Item view** — List or Grid.
- **Default behavior if file exists in destination** — Skip or Overwrite. This sets the starting position of the **Skip existing?** toggle each time the app starts.
- **Window opacity** — drag the metallic slider to set the window from 30% to 100% opaque. The setting is saved.

## Saved data

The app stores its data in `%AppData%\SymLinkGUI\`:

- `settings.txt` — item view, default overwrite behavior, and window opacity.
- `last_dest.txt` — up to 10 recent destination folders.

## Build from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

Run `src\build.bat`, or run these commands in `src`:

```bat
dotnet publish -c Release
```

Output: `src\bin\Release\net8.0-windows\win-x64\publish\SymLinkGUI.exe` (single file). To publish a self-contained build (no .NET runtime needed on the target PC), run `dotnet publish -c Release -p:SelfContained=true` or use the `src/Properties/PublishProfiles/SelfContained.pubxml` profile.

## Code signing and MSI installer

The published .exe is not signed. Windows SmartScreen may warn on first run. To sign it, you need a code signing certificate (EV recommended for SmartScreen reputation):

1. Obtain a certificate (.pfx) from a certificate authority.
2. Install the Windows SDK and use `signtool`:

```bat
signtool sign /fd SHA256 /a /f yourcert.pfx /p <password> "Symbolic Link Creator.exe"
```

For an MSI installer, use WiX Toolset v4 (or Advanced Installer/Inno Setup) to package the published exe. Example with WiX:

```bat
dotnet tool install --global wix
wix build installer.wxs -o "SymbolicLinkCreator.msi"
```

Sign the MSI with the same `signtool` command. The app also checks GitHub releases on startup. If you confirm, it downloads the new version and replaces itself automatically using a PowerShell-based updater. The downloaded file is verified by size, PE header, and SHA256 digest before it is applied.

Remaining code-signing steps:
1. Obtain a code signing certificate (.pfx) from a certificate authority (EV recommended for SmartScreen reputation).
2. Sign `Symbolic Link Creator.exe` with `signtool` or `Set-AuthenticodeSignature`.
3. Sign the MSI with `signtool`.
4. Re-publish the release asset so the updater's SHA256 digest matches the signed file.

To test with a self-signed certificate:
1. Create a test certificate: `New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Test" -CertStoreLocation Cert:\CurrentUser\My`.
2. Sign the exe: `Set-AuthenticodeSignature -FilePath "Symbolic Link Creator.exe" -Certificate $cert`.
3. Install the certificate into `Cert:\CurrentUser\Root` and `Cert:\CurrentUser\TrustedPublisher` to make it trusted locally.
4. Run the exe and check SmartScreen behavior. A self-signed certificate will not remove SmartScreen warnings for other users.

## Verify links

The app includes a Verify screen that scans a folder for broken or missing links. Open it from the main window and scan a folder to list each link, its target, and its status (OK or Broken).

## Repository layout

| Path | Purpose |
|---|---|
| `src/SymLinkGUI.cs` | All app code (UI, controls, link creation) |
| `src/SymLinkGUI.csproj` | .NET 8 WinForms project and publish settings |
| `src/app.manifest` | Long path awareness, `asInvoker` (no auto elevation) |
| `src/build.bat` | Release publish script |
| `installer.wxs` | WiX v4 installer definition for the self-contained build |
| `src/icons8-link.ico`, `src/github_icon.png` | Embedded app and button icons |
| `Symbolic Link Creator.exe` | Release build of the app |

## Notes

- Symbolic links need Administrator rights. The app starts a hidden PowerShell process with the UAC prompt (`runas`) and reads the result into the item list.
- In Overwrite mode, an existing item is removed only if it is a link or junction. A real file or folder with the same name gives the failure reason "target exists and is not a link".
- Junction creation requires the source and the destination to be on the same drive.

## Support

If you find this app useful, you can [buy me a coffee on Ko-fi](https://ko-fi.com/IRocK).

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/IRocK)

## License

This project is licensed under the [MIT License](LICENSE).

## Credits

- Link icon by [Icons8](https://icons8.com).
- GitHub icon for the GitHub button.
- Built with .NET 8 Windows Forms.
