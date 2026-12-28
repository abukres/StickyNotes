# Sticky Notes

A simple Windows system tray app to create quick sticky notes. Can render Markdown.

Sticky Notes lives in the Windows system tray and gives you lightweight, always-available notes. Open as many notes as you need, resize them however you like, paste plain text with `Ctrl+V`, paste formatted or Markdown content with `Ctrl+Q`, or press `Ctrl+E` to render what you typed.

## Features

- **System tray app** – runs quietly in the system tray. Left-click the tray icon or choose **New note** to open a note; the app keeps running when notes are closed. Both the tray menu and a note's right-click menu include **Support**, which opens the project page on GitHub, and **Help**, which lists all keyboard shortcuts.
- **Multiple notes** – open as many notes as you want with `Ctrl+N`, the system-wide `Alt+N` shortcut, or from the tray menu. New notes cascade slightly down and to the right so they are easy to spot.
- **Resizable and remembered** – drag any edge or corner to resize a note. The last size is saved and reused for new notes, even after restarting the app.
- **Paste plain, formatted, or images** – `Ctrl+V` (or **Paste** in the context menu) pastes plain text and removes all clipboard formatting, or pastes an image from the clipboard and resizes the note to fit it. Press `Ctrl+Q` (**Paste with formatting**) to keep rich clipboard formatting or paste Markdown rendered.
- **Markdown rendering** – press `Ctrl+Q` to paste Markdown with formatting, or `Ctrl+E` to render typed Markdown: headings, **bold**, *italic*, ~~strikethrough~~, `inline code`, fenced code blocks, lists and task lists, blockquotes, horizontal rules, links, images, and tables. Typed and pasted text stays as plain text until you render it.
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
| `Ctrl+V` | Paste as plain text (removes formatting) or an image |
| `Ctrl+Q` | Paste with formatting (keeps clipboard formatting or renders Markdown) |
| `Ctrl+C` | Copy selected text |
| `Ctrl+X` | Cut selected text |
| `Ctrl+A` | Select all text |
| `Ctrl+A` then `Delete` / `Backspace` | Clear the whole note |
| Double-click | Toggle between rendered and raw Markdown editing |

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
