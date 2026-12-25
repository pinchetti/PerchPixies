# Spec: PerchPixies (desktop pet)

**Tier:** 3 (several small modules, a new interface, no server)
**Status:** accepted, 2026-12-23
**Last updated:** 2026-12-23

## 1. Summary

A small original creature that lives on the Windows taskbar. It holds your last five copied items and the thoughts you hand it, tells you when Claude Code needs you, and shows by its own behaviour when it's time to focus, stretch, drink or stop. It should be a delight first and a tool second, without ever getting in the way.

**Name:** the family is **PerchPixies**; one creature is a PerchPixie, and the first is **Johnny** (chosen 23 Dec).

## 2. Goals and non-goals

**Goals**
- The user wants it on screen every day.
- Getting back an earlier copied item is quicker and nicer than Win+V.
- Reminders are acted out by the creature, not shown as pop-ups.

**Non-goals**
- An installer, code signing, a store listing or payments.
- Mac, Linux, phones or a browser extension.
- Blocking ads, or changing Windows themes.
- Sound effects.
- An AI chat companion.
- Licensed characters.

## 3. Steps

| Step | Contents |
|---|---|
| **1** | The creature, eyes, hover and click reactions, taskbar walking, clipboard, typed thoughts, Claude Code, the four reminders |
| **2** | Spoken thoughts, climbing window sides, dancing to music |

## 4. Look and movement

- **Character (chosen 23 Dec):** an original aquatic newt with a baby dragon's head: long tapering horse-like muzzle, tiny horn nubs, very large round eyes. A full mane of wide, thin, translucent sheets, layered closely like pages, sweeps back from its head: lavender at the root, rose-raspberry at the broad rippling edge. The sheets part only near the ends. They must never look like strands, snakes or tubes. Apricot speckled skin, cream belly, a belly pouch for thoughts and copied items, thick tail, sticky toe pads. Its long arms and legs stretch, so it can reach for windows and hold things up. It must not resemble an existing film, game or brand character.
- **How the mane moves:** as if drifting in slow water. The roots stay fixed, a ripple travels out to the ends, and the ends lag behind when the head turns, swing past, then settle. Neighbouring layers move slightly out of step.
- **Master picture (chosen 23 Dec):** `art-source/newt-master.png`: medium-long head, biggest eyes, apricot. Every pose is made from it.
- **Art direction:** warm, hand-painted storybook animation: soft watercolour edges, natural colours, gentle and curious. Use this as a mood, and describe those qualities in image prompts.
- **Two layers.** Painted poses come from an image generator. Anything that responds to the moment (eyes following the cursor, gripping a window edge, squash and stretch) is moved by code on top. Head, eyes, pupils, arms, legs and five to seven overlapping layers of mane are therefore separate pieces from the body, so the limbs can stretch and the mane can ripple.
- **Painted poses, step 1:** idle, walk, curious, petted, settle to work, focus done, stretch, droopy, annoyed head shake, turn around, drinking, needs you, all done, yawn, asleep, and the fountain.
- **Pixel look (chosen 23 Dec):** Johnny appears on screen as pixel art. The painted pieces are still the source: code moves them, then draws the result on a coarse pixel grid with a fixed set of colours that keeps the mane's lavender and raspberry. The painted look stays available as a switch. Target look: `art-source/johnny-pixel-144.png`.

## 5. Scenarios

1. **Earlier copy.** The user copies three things, then needs the first. They hold Ctrl and right-click in their document, scroll two along, let go, and press Ctrl+V in their document.
2. **Held thought.** They click the pet and type "call the dentist at 3". The bubble confirms "today, 3:00 pm". At 3 the pet pulls the note out of its pouch.
3. **Water.** After 90 minutes the pet droops. Five minutes later a little fountain sprays its head. It shakes its head, annoyed, then turns around and drinks very happily until the user clicks the fountain away.
4. **Already had a drink.** The user right-clicks and picks "I had a drink". The pet plays the happy drinking part only, and the 90 minutes start again.
5. **Claude Code needs an answer.** The pet perks up and waves. The user hovers over it to see which project is asking.
6. **Presenting.** The user goes full screen. Johnny disappears and nothing pops up. A water drop pulses on his taskbar icon wherever the taskbar is still visible.

## 6. Requirements

### Presence and movement

| ID | Step | Requirement |
|---|---|---|
| REQ-001 | 1 | While the pet is running, the system shall show it standing on the top edge of the taskbar on the main monitor. |
| REQ-001.1 | 1 | When a character starts, is switched to or comes back from "Hide for now", it shall play its own way of appearing, and when it quits, is switched away from or is hidden, its own way of disappearing. Nothing else shall interrupt either. Choosing Quit a second time, a full-screen window, or Windows animations being off shall skip it. A Quit chosen while it is hiding or switching shall still quit. Johnny climbs out of a burrow and dives back in; Virgo walks out through a clump of wheat, and leaves by a crescent moon that fills over her and wanes to nothing. Taurus walks out of the dark through a stone gate that rises from the floor, eyes first, and leaves the same way. (23 Dec 2026; Taurus changed 25 Dec 2026.) |
| REQ-002 | 1 | While nothing else is happening, the pet shall sometimes walk to another place on the taskbar and rest between walks. |
| REQ-003 | 1 | When the cursor comes within 140 pixels of the pet, the pet shall stop walking until the cursor has been away for 2 seconds. |
| REQ-004 | 1 | The system shall pass every click outside the pet's visible body, list, bubble or menu to the window underneath. |
| REQ-005 | 1 | The pet shall never take keyboard focus unless the thought bubble or the shortcut's list is open. |
| REQ-006 | 1 | While a full-screen window is in front on the pet's monitor, or the user has picked "Hide for now", the system shall hide the pet and show no bubbles or pop-ups. |
| REQ-006.1 | 1 | While the pet is hidden, each waiting reminder shall show as a pulsating symbol on the pet's taskbar icon: a water drop for a drink, a bell for a timed reminder, a stretching figure for a stretch. |
| REQ-006.2 | 1 | If several reminders are waiting while the pet is hidden, then the icon shall take turns showing each symbol. |
| REQ-006.3 | 1 | When the user clicks the pet's taskbar icon, the pet shall come back and act out the waiting reminders one at a time. |
| REQ-006.4 | 1 | Where Windows animation effects are turned off, the symbols shall stay steady instead of pulsating. |
| REQ-007 | 1 | When the user drags the pet, it shall stay with the cursor, then drop back to the taskbar at the place it was released. |
| REQ-008 | 2 | Where climbing is on, the pet shall climb only the left or right outer side of a window that is not maximised or full screen. |
| REQ-009 | 2 | The pet shall never stand on, walk along or cover the top edge of a window. |
| REQ-010 | 2 | When choosing where to go, the pet shall prefer screen space that no window covers. |
| REQ-011 | 2 | If the window it is on moves, resizes, closes or is maximised, then the pet shall let go and return to the taskbar. |
| REQ-012 | 2 | When the pet starts to climb, it shall stretch an arm to the window's side edge and pull itself across. |

### Being alive

| ID | Step | Requirement |
|---|---|---|
| REQ-028 | 1 | The creature's art, name and movement settings shall live in one character folder, separate from the jobs, so another character can replace it without changing any job. |
| REQ-028.1 | 1 | The right-click menu shall let the user choose which character is on screen. |
| REQ-028.2 | 1 | Where a character is drawn by code, every change from one pose to another shall be a continuous movement, including sitting down, getting up and turning round. |
| REQ-028.3 | 1 | If the chosen character cannot be loaded or drawn, then the pet shall bring out one that works, say so in a bubble, and start with that one next time. Choosing such a character in the menu shall leave the present one on screen. (Added 25 Dec 2026, after the program stopped at every start.) |
| REQ-028.4 | 1 | Where a character's two sides differ (Taurus: one armoured arm, one axe hand), turning round shall move its head, lean and feet, and shall never swap its arms, armour, shading or weapon. (Added 25 Dec 2026.) |
| REQ-029.1 | 1 | Virgo shall stand 10% taller than the chosen size, and at small sizes be drawn with bolder colours, heavier outlines, fewer fine lines and a thin pale edge. Large sizes keep every detail. (23 Dec 2026.) |
| REQ-029.2 | 1 | Taurus shall look grittier than the others (scars, iron, a stained axe) and stand about a quarter taller than Johnny. (25 Dec 2026.) |
| REQ-029 | 1 | The system shall draw the pet as pixel art by default, about 66 pixels tall at 100% scaling (165 on the user's screen), with every part on one even pixel grid, and offer the painted look and three other sizes in the right-click menu. (Changed 23 Dec 2026: first cut to a quarter because he took up too much space, then made 50% bigger.) |
| REQ-020 | 1 | While the cursor is more than 140 pixels away, the pet shall get on with its own business and shall not follow the cursor continuously. |
| REQ-020.1 | 1 | While the cursor is within 140 pixels, the pet shall stand to attention, with its eyes and whole head following the cursor the whole time: with the cursor above, it shall look up far enough to show the underside of its jaw. The water scene (REQ-074 and REQ-075) is the one exception: it carries on until the fountain is clicked away. |
| REQ-020.2 | 1 | While the cursor is moving further away, the pet shall look over at it curiously for 1 to 3 seconds, at irregular gaps of 20 to 60 seconds. |
| REQ-020.3 | 1 | When a new window opens, the pet shall look towards it within 1 second, no more than once every 30 seconds. |
| REQ-027 | 1 | While the pet is awake, its mane shall ripple gently, droop when it is thirsty, and lift when it wants attention. |
| REQ-021 | 1 | When the cursor hovers over the pet, it shall react within 100 ms. |
| REQ-022 | 1 | When the user clicks the pet, it shall play a click reaction and open the thought bubble. |
| REQ-023 | 1 | The pet shall have at least three different idle movements, including sitting down and push-ups, and shall not play the same one twice in a row. |
| REQ-024 | 1 | Where Windows animation effects are turned off, the pet shall change pose without walking or looping movement. |
| REQ-025 | 2 | While the PC is playing music, the pet shall sometimes play a short dance in time with the sound level. |
| REQ-026 | 2 | The system shall use the PC's sound level only in the moment and shall not record or save audio. |

### Clipboard

| ID | Step | Requirement |
|---|---|---|
| REQ-030 | 1 | When text or an image is copied, the system shall add it to a list of the last five items, newest first. |
| REQ-030.1 | 1 | When files or folders are copied, the system shall add them to the same list as one item, shown by name with their icon, or as the photo itself for a single picture file. It shall keep only where they are, never their contents, and pasting shall copy them, never move them. If they are no longer there, it shall say so. (23 Dec 2026.) |
| REQ-030.2 | 1 | When a copy holds a picture as well as blank text, only a web address, or a saved file, the system shall keep the picture. |
| REQ-031 | 1 | If the copying app marks the content as excluded from clipboard history or monitoring, then the system shall not keep it. |
| REQ-032 | 1 | The system shall keep copied items in memory only and discard them when the pet closes. |
| REQ-033 | 1 | When the user holds Ctrl and right-clicks, on the pet or anywhere else on screen, the system shall open the list there and keep that click from reaching the app underneath. |
| REQ-034 | 1 | The combination shall be changeable, and Ctrl+Alt+V shall open the same list at the cursor from the keyboard. |
| REQ-035 | 1 | While the list is open, hovering over an item or turning the scroll wheel shall select it. |
| REQ-036 | 1 | The system shall draw items at relative sizes of 15 for the selected item, 10 for the items next to it and 8 for the rest, moving smoothly between sizes. |
| REQ-037 | 1 | When the user clicks an item, presses Enter, or lets go of Ctrl after opening the list with Ctrl and right-click, the system shall make the selected item the current clipboard and close the list. |
| REQ-038 | 1 | The system shall not paste for the user; they press Ctrl+V. |
| REQ-039 | 1 | When Esc is pressed or the user clicks outside the list, the system shall close it and leave the clipboard unchanged. |
| REQ-040 | 1 | When an older item is loaded, the system shall move it to the front of the list without duplicating it. |
| REQ-041 | 1 | The system shall show text as one shortened line and images as a small picture. |
| REQ-042 | 1 | The right-click menu shall offer "Forget copied items", which empties the list at once. |
| REQ-043 | 1 | While the list is open beside the pet, the pet shall hold up the selected item. |

### Holding thoughts

| ID | Step | Requirement |
|---|---|---|
| REQ-050 | 1 | When the user types a thought and presses Enter, the pet shall tuck it into its pouch and save it on this PC. |
| REQ-050.1 | 1 | The system shall not lose a saved thought, setting or answer because its file is busy, damaged or half written: it shall try a busy file again, keep a damaged one beside the new one, and replace a file only with a whole one. |
| REQ-051 | 1 | When a thought includes a time, the system shall show the date and time it understood before the bubble closes. |
| REQ-051.1 | 1 | The system shall understand times written as "at 3", "in 20 minutes", "tomorrow at 9" and "every hour", in the same line as the thought. |
| REQ-051.2 | 1 | If the system cannot understand a time, then it shall say so in the bubble and offer 10 minutes, 1 hour and tomorrow morning as one-click choices. |
| REQ-052 | 1 | When a thought's time arrives, the pet shall take the note out and keep it visible until the user picks "Done", "10 more minutes" or "1 more hour" with one click. |
| REQ-053 | 1 | If the pet was closed at that time, then it shall bring the thought back when it next starts and say it is late. If it was hidden, REQ-006.1 applies. |
| REQ-054 | 1 | Where a thought has no time, the pet shall keep it in the pouch without interrupting. |
| REQ-055 | 1 | The right-click menu shall offer "Look in the pouch", which lists every held thought. |
| REQ-056 | 2 | When the user presses and holds the pet without moving for half a second, the system shall listen until they let go, then show the words for them to confirm. |
| REQ-057 | 2 | The system shall turn speech into text on this PC and shall not save the audio. |

### Claude Code

| ID | Step | Requirement |
|---|---|---|
| REQ-060 | 1 | When a Claude Code session on this PC needs an answer, the pet shall perk up and wave until it is hovered over or the session continues. |
| REQ-061 | 1 | When a Claude Code session finishes a turn, the pet shall play a short "all done" reaction. |
| REQ-062 | 1 | When the user hovers over the pet after either event, it shall show the project's folder name and no conversation content. |
| REQ-063 | 1 | If the pet is not running, then Claude Code shall carry on without an error and with no more than 1 second of delay. |
| REQ-064 | 1 | Where the character charges the screen to get attention (Taurus), it shall run back until it is about 10% smaller, paw the ground, charge, and crack the screen where it hits: a small circle with cracks running out of it, and a shake of under half a second. The crack shall clear by itself within 4 seconds and let every click through. The shake shall not move any real window: a picture of the screen, kept in memory only, moves in front of it. The menu shall offer to turn the shake off, and neither shall appear while Windows animations are off. (25 Dec 2026.) |
| REQ-064.1 | 1 | Where the character has a showpiece (Taurus: the charge), it shall also play it of its own accord once or twice an hour, and in place of about one in three "all done" reactions to a finished session, but not within ten minutes of the last one for a finished session, and never during a focus session. (25 Dec 2026.) |
| REQ-065 | 1 | While a Claude Code or Hermes session on this PC is working, a character with a seat for it (Taurus: his throne) shall sit down to wait for half a minute when it starts and again every 3 to 5 minutes, and go about its own business in between. It shall stop waiting when the session finishes, needs an answer, or has been silent for 30 minutes. Hermes reports through its own hooks, see `hermes-hooks.yaml`. (25 Dec 2026. Changed the same day: he sat there all day.) |

### Tasks for today

Added 25 Dec 2026. The tasks come from a file a planner writes each morning (`docs/tasks-file.md`).

| ID | Step | Requirement |
|---|---|---|
| REQ-090 | 1 | Where a tasks file is set, the pet shall suggest today's open tasks one at a time, best first, spread over what is left of the day between 9 am and 8 pm, at least 45 minutes apart. |
| REQ-091 | 1 | When the user clicks a task's start button, the system shall open its link, which prepares a Claude Code session with that task filled in and does not send it. Only `claude://` links shall be opened. |
| REQ-092 | 1 | A suggested task shall offer "Later", "Not today" and "Done". "Done" ticks it off in the planner too, and a task ticked there shall not be suggested. The answers shall outlast a restart. |
| REQ-093 | 1 | While the user is focusing or away, the pet shall not suggest a task. If a suggestion is not answered for 10 minutes, then the pet shall put it away and bring it back later. |
| REQ-094 | 1 | The right-click menu shall list today's open tasks, each with its start button, "Done" and "Not today". |
| REQ-095 | 1 | When the user picks "Add something" under "Today's list", the pet shall open a bubble that puts each line typed on today's list and stays open for the next. A typed task shall be suggested like any other, and not within 45 minutes of the first one being typed. |
| REQ-096 | 1 | A typed task that is not done shall move on to the next day, until it is done or taken off the list. |
| REQ-097 | 1 | When the time for suggesting tasks is over (8 pm, or as set) and there was anything on today's list, the pet shall hold out a recap: how many were done, which ones, what moves on, and the first event of tomorrow. Once a day, and also from the menu. |

### Calendar

Added 25 Dec 2026. Google, Outlook, Apple, Todoist and TickTick all give out the same kind of private, read-only link, so there is nothing to sign in to.

| ID | Step | Requirement |
|---|---|---|
| REQ-100 | 1 | Where a calendar is connected, the pet shall hold out a note 10 minutes (or as set) before each event with a time, saying how many minutes are left, until it is answered or the event is 3 minutes old. Repeats, time zones, and moved, cancelled and declined events shall be respected. |
| REQ-101 | 1 | An event's note shall go before every other reminder, also during focus; what was held out makes way and comes back. |
| REQ-102 | 1 | The right-click menu shall list what is still to come today, and let the user connect a calendar by pasting its private link, with the steps for each service, and disconnect it. The link shall be stored encrypted for this Windows user, never logged or shown again, and taken out of the copied items. |
| REQ-103 | 1 | From that moment until an event of at most 4 hours ends, the pet shall not suggest a task or give the recap. |
| REQ-104 | 1 | Where an event has a Zoom, Meet, Teams, Webex or Whereby link, the note shall offer "Join". No other link in a calendar shall ever be offered or opened. |
| REQ-105 | 1 | If a calendar cannot be reached, then the last known events shall stay. If its link is refused three times in a row, then the pet shall say so once. |

### Focus and care

| ID | Step | Requirement |
|---|---|---|
| REQ-070 | 1 | When the user picks "Focus" from the right-click menu, the pet shall settle down to work for 20 minutes, then look up and show it is done. |
| REQ-071 | 1 | While a focus session is running, the system shall hold stretch and water reminders, and show them afterwards one at a time. Reminders with a time the user set shall still appear on time. |
| REQ-072 | 1 | When 60 minutes of PC use pass without a stretch, the pet shall do a big stretch as the hint. |
| REQ-072.1 | 1 | Where the character has a guided stretch, it shall lead the user through neck, back and arms, saying each part in a bubble as it does it. (Added 23 Dec 2026 with Virgo.) |
| REQ-073 | 1 | When 90 minutes of PC use pass without a drink, the pet shall become droopy. |
| REQ-074 | 1 | When the pet has been droopy for 5 minutes, a small fountain shall spray its head, and the pet shall shake its head annoyed, turn around and drink happily. |
| REQ-075 | 1 | While the fountain is showing, the pet shall keep drinking excitedly until the user clicks the fountain away. |
| REQ-076 | 1 | When the user clicks the fountain away, the system shall restart the 90-minute water count. |
| REQ-077 | 1 | When the user picks "I had a drink" from the right-click menu, the pet shall play only the drinking animation, with no droopy wait, and restart the water count. |
| REQ-078 | 1 | When the user picks "I had a stretch" from the right-click menu, the pet shall play the stretch animation and restart the stretch count. |
| REQ-079 | 1 | While the PC is locked or unused for more than 5 minutes, the system shall pause the stretch and water counts. |
| REQ-079.1 | 1 | If the pet restarts within 4 hours, then the stretch and water counts shall carry on where they were, to within 5 minutes. |
| REQ-080 | 1 | While it is between 10 pm and 6 am, the pet shall yawn now and then and curl up when left alone. |
| REQ-081 | 1 | The right-click menu shall let the user turn each reminder off separately, and quit the pet. |
| REQ-082 | 1 | The right-click menu shall let the user change the focus, stretch and water times, starting at 20, 60 and 90 minutes. |

## 7. Data

| What | Fields | Kept |
|---|---|---|
| Copied item | type, content, time copied | Memory only, five at most |
| Thought | text, created, due (optional), state (held, shown, done) | On this PC until marked done |
| Task of today | read from the planner's file; the answers given today | On this PC, until the next day |
| Settings | shortcut, reminders on or off, position | On this PC |
| Counters | time since last stretch and last drink | Memory only |

## 8. Non-functional requirements

| ID | Target |
|---|---|
| NFR-001 | The clipboard list opens within 150 ms. |
| NFR-002 | The pet uses under 2% of the processor on average while idle, measured over 10 minutes. |
| NFR-003 | The pet uses under 250 MB of memory. |
| NFR-004 | Step 1 makes no internet connections, except to read the calendars the user has connected (REQ-102), every five minutes and only at the links they pasted. (Changed 25 Dec 2026.) |
| NFR-005 | The pet, list and bubble are sharp and correctly placed at 100%, 150% and 200% display scaling. |
| NFR-006 | Everything on the right-click menu and in the list can be used from the keyboard. |

## 9. Risks

1. **It becomes annoying.** Every reminder can be turned off, and full screen hides everything.
2. **Private data in copied items.** Not every password app marks its copies as private, so some may still appear. Items are never saved, and "Forget copied items" clears them.
3. **The painted poses don't match each other.** Approve one character sheet before making any poses, and make every pose from it.
4. **Work devices.** It reads copied items, so think twice before running it on an employer's computer.

## 10. Definition of done, step 1

- [ ] Every step 1 requirement is covered by a passing test or a written manual check.
- [ ] Every NFR is measured and recorded.
- [ ] A copy flagged as private never appears in the list.
- [ ] Setting a timed reminder takes under 5 seconds from clicking the pet, in five tries out of five.
- [ ] Getting an older copied item takes under 3 seconds, in five tries out of five.
- [ ] The whole water scene plays from droopy to fountain click, and "I had a drink" skips the droopy part.
- [ ] An hour of normal work passes without a click landing on the pet by mistake.
- [ ] **The real test:** after a week, the user still has it running by choice.

## 11. Decisions confirmed, 23 Dec

1. The clipboard and the reminders must both be brilliant: easy to set and easy to use.
2. The work is split into the two steps in section 3.
3. Letting go of Ctrl, as well as clicking, loads the selected item.
4. Copied files line up with text and pictures (changed 23 Dec 2026; they were ignored at first). Files copied from inside a zip or an email attachment are not on the disk yet, so they are not kept.
5. Reminder counts pause when the PC is locked or unused.
6. The pixel look is the default.
7. The first PerchPixie is called Johnny.

## 12. Open questions

None that block the build.
