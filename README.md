# Fielddraft

An offline writing desk for a folder of Markdown chapters. Keep your draft in a directory you can carry on a USB drive or open in any text editor.

**[Download for Windows](https://github.com/hilsetapp/fielddraft/raw/refs/heads/main/downloads/Fielddraft-Windows-x64.zip)** · [Releases](https://github.com/hilsetapp/fielddraft/releases) · [Try the sample manuscript](examples/the-last-ferry) · [Русский](README.ru.md)

![Fielddraft showing an open manuscript, its chapters and the writing area](fielddraft.png)

*The Last Ferry, the sample manuscript included in this repository.*

## Write, revise, export

| Task | In Fielddraft |
| --- | --- |
| Start writing | Open a local or USB folder, then create a chapter. Changes save after a short pause. |
| Arrange chapters | Number the filenames, for example `01 The crossing.md` and `02 The ticket office.md`. |
| Keep research nearby | Open **Notes**. They stay in their own Markdown file and are left out of the manuscript export. |
| Save a version before revising | Click **Snapshot** to keep a dated copy of the active file. |
| Prepare a manuscript | Click **Export manuscript** to join the chapters in filename order. |

## Run from a USB drive

Extract the Windows ZIP and keep `Fielddraft.exe` beside your project folder. Use **Open folder** to select the project. For a first run with sample text, download this repository as a ZIP and open `examples/the-last-ferry`.

```text
The last ferry/
├── 01 The crossing.md
├── 02 The ticket office.md
├── 03 An empty berth.md
├── .fielddraft/Notes.md
└── .fielddraft-snapshots/
```

Fielddraft creates the last two entries when you use Notes or Snapshot. Copy the whole folder to carry them with you.

`Ctrl+O` opens a folder · `Ctrl+N` creates a chapter · `Ctrl+S` saves · `F11` toggles the chapter list.

## Build from source

Fielddraft is a Windows Forms application for .NET Framework 4.x. The [Windows build workflow](.github/workflows/windows.yml) compiles [Fielddraft.cs](Fielddraft.cs) and packages the portable executable. The app works offline and stores chapters as plain Markdown. It has no account, sync or AI features.
