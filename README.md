# Fielddraft

Portable offline writing desk for a folder of Markdown chapters. Open a folder on your computer or a USB drive, write, and take the same files to another editor.

[Русский](README.ru.md)

![Fielddraft](fielddraft.png)

## Run

- **Windows:** download and extract the [portable release](https://github.com/hilsetapp/fielddraft/raw/refs/heads/main/downloads/Fielddraft-Windows-x64.zip). Open Fielddraft.exe and choose your manuscript folder.
- **From source:** compile Fielddraft.cs with the .NET Framework 4.x C# compiler, or use the Windows portable GitHub Actions workflow.

## Writing

- Use numbered filenames such as 01 Arrival.md and 02 The Letter.md to set manuscript order.
- Notes are saved separately. Export combines chapters in filename order into one Markdown file.
- Edits autosave after a pause. Snapshot keeps a dated copy of the active file in the project folder.
- Use Ctrl+S to save, Ctrl+O to open a folder, Ctrl+N for a new chapter, and F11 to hide the chapter list.

The application has no account, sync, network calls or AI features. The manuscript folder, including its hidden subfolders, contains your work and snapshots.
