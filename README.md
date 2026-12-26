# Sticky Notes

A simple Windows system tray app to create quick sticky notes. Can render Markdown.

Sticky Notes lives in the Windows system tray and gives you lightweight, always-available notes. Open as many notes as you need, resize them however you like, and paste or type Markdown to have it rendered in place.

## Features

- **System tray app** – runs quietly in the system tray. Left-click the tray icon or choose **New note** to open a note; the app keeps running when notes are closed. The tray menu also includes **Support**, which opens the project page on GitHub.
- **Multiple notes** – open as many notes as you want with `Ctrl+N`, the system-wide `Alt+N` shortcut, or from the tray menu. New notes cascade slightly down and to the right so they are easy to spot.
- **Resizable and remembered** – drag any edge or corner to resize a note. The last size is saved and reused for new notes, even after restarting the app.
- **Markdown rendering** – type or paste Markdown and it is detected and rendered automatically: headings, **bold**, *italic*, ~~strikethrough~~, `inline code`, fenced code blocks, lists and task lists, blockquotes, horizontal rules, links, images, and tables. Plain text stays plain text.
- **Always on top** – press `Alt+T` to toggle always-on-top for the current note. A dark rectangle appears in the top-left corner while always-on-top is active.
- **Taskbar access** – when you click outside a note, its button appears on the taskbar so you can jump back to it with a single click.
- **Custom note window** – borderless pale-yellow sticky note with a title bar for dragging and a close button.

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+N` | Open a new note |
| `Alt+N` | Open a new note from anywhere (global shortcut) |
| `Alt+T` | Toggle always-on-top for the current note |
| `Ctrl+E` | Toggle between rendered Markdown and raw Markdown editing |
| Double-click | Toggle between rendered and raw Markdown editing |
| `Ctrl+A` then `Delete` / `Backspace` | Clear the whole note |

## Getting started

### Requirements

- Windows
- [.NET 11 SDK](https://dotnet.microsoft.com/download)

### Run from source

```powershell
git clone https://github.com/abukres/StickyNotes.git
cd StickyNotes
dotnet run --project StickyNotes
```

### Build

```powershell
dotnet build StickyNotes.slnx
```

The built executable is placed in `StickyNotes\bin\Debug\net11.0-windows\StickyNotes.exe` (or `Release` when built with `-c Release`).

### Tests

```powershell
dotnet test StickyNotes.slnx
```

## Settings

The last used note size is stored in:

```text
%APPDATA%\StickyNotes\settings.json
```

Delete this file to reset the saved size.
