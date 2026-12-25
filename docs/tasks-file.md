# Today's tasks, from your own planner

The pet can suggest the tasks a planner picked for today, one at a time and spread over the day. Any program can write the file. Put its full path in `TasksFile` in `data/settings.json` while the pet is not running.

```json
{
  "date": "2027-01-04",
  "done_file": "C:/path/to/ticks.jsonl",
  "tasks": [
    { "id": "a1", "title": "Write the newsletter", "note": "Writing · 2 h", "hours": 2,
      "button": "Start session", "link": "claude://code/new?q=Write%20it&folder=C%3A%2Fwork",
      "quiet": [["09:00", "17:00"]] }
  ]
}
```

- `tasks` are in order, best first. Only `id` and `title` are needed. A file whose `date` is not today is ignored.
- `link` opens when the button is clicked. Only `claude://` links are opened. `claude://code/new` opens a new Claude Code session with the prompt filled in; nothing is sent until you press Enter there.
- `quiet` lists times of day at which the pet leaves that task alone.
- `done_file` is optional. A task marked done adds a line `{"item_id": "a1", "date": "2027-01-04", "done": true}`, and tasks ticked there by another program are not suggested.
