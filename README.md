# PerchPixies

Small, delightful helpers that live on the Windows taskbar. They keep your last five copied items and the thoughts you hand them, remind you to stretch, drink and focus by acting it out, and tell you when Claude Code or Hermes needs you.

![Taurus charges and cracks the screen](build-log/2026-12-25-taurus-charges-the-screen.gif)

| Character | Who |
|---|---|
| **Johnny** | An apricot newt with a mane from lavender to raspberry. Painted, shown as pixel art |
| **Virgo** | A harvest maiden with wheat and a crescent moon. Drawn entirely by code |
| **Taurus** | A battle-worn minotaur with an axe and a throne. Drawn entirely by code |

## Start

Windows 10 or 11, nothing to install: the compiler it uses is already part of Windows.

1. Download or clone this folder.
2. Double-click `Start Johnny.cmd`. The first time, it builds the program.
3. To quit, right-click the pet, then Quit. Under Who in the same menu you choose the character.

The program is not signed and it watches the mouse and the clipboard, so Windows or an antivirus program may warn you. Everything it does is in `src/`.

| Want to | Do this |
|---|---|
| Hand over a thought or a reminder | Click the pet and type, for example `call the dentist at 3`, then Enter |
| Be told before a call starts | Right-click the pet, Calendar, Connect. Works with Google, Outlook, Apple, Todoist and TickTick |
| Keep a list for today | Right-click the pet, Today's list, Add something. It suggests them through the day and sums up in the evening |
| Let your own planner fill that list | Optional: point the pet at a file with today's tasks (`docs/tasks-file.md`). It suggests them one by one, and a click prepares a Claude Code session |
| Get back something you copied | Hold Ctrl, right-click anywhere, scroll or point, let go, then Ctrl+V |
| The same from the keyboard | Ctrl+Alt+V, arrows, Enter |
| Focus, "I had a drink", settings | Right-click the pet, or Ctrl+Alt+J |
| Start with Windows | Run `tools/start-with-windows.ps1` (`-Off` undoes it) |

## Privacy

- Copied items stay in memory and go when the pet quits. Copies that an app marks as private are skipped, but not every password app marks them.
- Thoughts and settings are saved on your PC only.
- It makes no internet connections, unless you connect a calendar: then it reads that calendar every five minutes and nothing else. The link is kept encrypted on your PC.
- When Taurus shakes the screen, he shakes a picture of it that is kept in memory for a third of a second and never saved. You can turn that off in the menu.

## Claude Code and Hermes

The pet can wave (or charge) when a session needs an answer, and cheer when it is done. Taurus waits on his throne meanwhile. Only the event, the folder's name and the session number are passed on, never what was said.

- Claude Code: add `docs/claude-code-hooks.json` to your `~/.claude/settings.json`.
- Hermes: add `docs/hermes-hooks.yaml` to its `config.yaml`.

Change `C:\path\to\PerchPixies` in both to your own folder.

## For makers

- `docs/spec.md` says what it does and why. `tests/traceability.md` links every requirement to its test.
- `build.cmd` builds into `bin\`, `test.cmd` runs the tests. The code is C# 5 on the .NET Framework 4.8.
- `src/Core/` holds the rules, without any Windows calls. `src/Shell/` holds windows, hooks and drawing. `src/Shell/CodeDrawn/` holds the characters drawn by code.
- A character is a folder in `characters/`. The JSON for Virgo and Taurus is written by `art-source/<name>/make_character.py`; change `poses.py` and `clips.py` there, not the JSON.
- `build-log/` shows how it all came about, funny failures included.

## Licence

[MIT](LICENSE). Johnny's paintings were made with an AI image generator and then cut up, corrected and animated by hand and code. Virgo and Taurus contain no generated pictures. Much of the code was written with Claude Code.
