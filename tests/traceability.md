# Traceability matrix

Made by `python tests/make_matrix.py`. Rule tests run with `test.cmd`; files under `windows/` say how to run them; manual checks are in `manual-checks.md`.

| Req ID | Requirement (short) | Rule tests | Other checks |
|---|---|---|---|
| REQ-001 | While the pet is running, the system shall show it standing on the top… | BrainTests.dropped_past_the_edge_lands_inside | manual M1 |
| REQ-001.1 | When a character starts, is switched to or comes back from "Hide for n… | ComingAndGoingTests.comes_in_before_anything_else<br>ComingAndGoingTests.goes_out_once_and_says_when<br>ComingAndGoingTests.lands_before_leaving<br>PresenceTests.quit_is_never_lost<br>PresenceTests.a_smaller_wish_does_not_undo_a_bigger_one<br>PresenceTests.asking_twice_does_not_wait<br>PresenceTests.hides_and_comes_back<br>PresenceTests.full_screen_cuts_the_show_short<br>PresenceTests.no_show_without_animations<br>PresenceTests.greets_on_arrival<br>TouchTests.nothing_to_touch_while_he_comes_and_goes | windows/WindowsTests.cs, manual M13 |
| REQ-002 | While nothing else is happening, the pet shall sometimes walk to anoth… | BrainTests.walks_sometimes_and_rests_between | - |
| REQ-003 | When the cursor comes within 140 pixels of the pet, the pet shall stop… | BrainTests.stops_walking_near_the_cursor_and_for_2_seconds_after<br>PlaceTests.screen_and_art_units_agree | - |
| REQ-004 | The system shall pass every click outside the pet's visible body, list… | MouseHookTests.every_other_click_passes<br>PlaceTests.a_click_finds_him_at_every_scale | windows/live_mouse.py |
| REQ-005 | The pet shall never take keyboard focus unless the thought bubble or t… | - | manual M2 |
| REQ-006 | While a full-screen window is in front on the pet's monitor, or the us… | FullScreenTests.full_screen_apps_keep_their_own_clicks<br>FullScreenTests.a_press_we_kept_is_still_finished_if_full_screen_starts<br>PlaceTests.full_screen_is_the_whole_monitor<br>PresenceTests.full_screen_hides_until_called<br>PresenceTests.full_screen_cuts_the_show_short<br>WaitingTests.a_wave_outlasts_a_full_screen_window | manual M3 |
| REQ-006.1 | While the pet is hidden, each waiting reminder shall show as a pulsati… | WaitingTests.each_reminder_has_its_symbol<br>WaitingTests.a_thirsty_pet_shows_its_drop_when_hidden<br>WaitingTests.a_note_that_is_out_waits_again_when_hidden | manual M3 |
| REQ-006.2 | If several reminders are waiting while the pet is hidden, then the ico… | WaitingTests.hidden_reminders_take_turns_and_come_back_one_at_a_time | - |
| REQ-006.3 | When the user clicks the pet's taskbar icon, the pet shall come back a… | PresenceTests.hides_and_comes_back<br>PresenceTests.full_screen_hides_until_called<br>WaitingTests.hidden_reminders_take_turns_and_come_back_one_at_a_time | manual M3 |
| REQ-006.4 | Where Windows animation effects are turned off, the symbols shall stay… | WaitingTests.symbols_pulse_only_with_animations_on | - |
| REQ-007 | When the user drags the pet, it shall stay with the cursor, then drop … | BrainTests.drag_and_drop<br>BrainTests.dropped_past_the_edge_lands_inside<br>PlaceTests.carried_by_where_he_was_grabbed<br>TouchTests.a_shaky_click_is_still_a_click<br>TouchTests.goes_where_the_hand_goes | - |
| REQ-028 | The creature's art, name and movement settings shall live in one chara… | - | windows/WindowsTests.cs |
| REQ-028.1 | The right-click menu shall let the user choose which character is on s… | - | manual M12 |
| REQ-028.2 | Where a character is drawn by code, every change from one pose to anot… | - | windows/WindowsTests.cs |
| REQ-028.3 | If the chosen character cannot be loaded or drawn, then the pet shall … | - | windows/WindowsTests.cs |
| REQ-028.4 | Where a character's two sides differ (Taurus: one armoured arm, one ax… | MomentTests.left_is_left_on_the_screen | windows/WindowsTests.cs |
| REQ-029.1 | Virgo shall stand 10% taller than the chosen size, and at small sizes … | - | windows/WindowsTests.cs |
| REQ-029.2 | Taurus shall look grittier than the others (scars, iron, a stained axe… | - | `art-source/taurus/taurus-character-sheet.jpg`, by eye |
| REQ-029 | The system shall draw the pet as pixel art by default, about 66 pixels… | PlaceTests.whole_pixels_at_every_scale | windows/WindowsTests.cs |
| REQ-020 | While the cursor is more than 140 pixels away, the pet shall get on wi… | BrainTests.minds_its_own_business_when_far | - |
| REQ-020.1 | While the cursor is within 140 pixels, the pet shall stand to attentio… | BrainTests.stands_to_attention_and_watches_when_close<br>BrainTests.looks_far_up_and_down<br>BrainTests.turns_to_face_the_cursor<br>MomentTests.left_is_left_on_the_screen | - |
| REQ-020.2 | While the cursor is moving further away, the pet shall look over at it… | BrainTests.curious_glances_as_the_cursor_leaves<br>TouchTests.a_cursor_going_away_counts_a_moment_longer | - |
| REQ-020.3 | When a new window opens, the pet shall look towards it within 1 second… | BrainTests.turns_to_a_new_window<br>BrainTests.looks_at_a_new_window_but_not_too_often | - |
| REQ-027 | While the pet is awake, its mane shall ripple gently, droop when it is… | BrainTests.the_mane_shows_the_mood<br>MomentTests.the_mane_lags_swings_past_and_settles<br>MomentTests.looks_the_same_at_any_size_and_rate<br>MomentTests.blinks_now_and_then_unless_still<br>MomentTests.left_is_left_on_the_screen | - |
| REQ-021 | When the cursor hovers over the pet, it shall react within 100 ms. | BrainTests.hover_reacts_at_once<br>MomentTests.draws_often_only_when_something_moves | - |
| REQ-022 | When the user clicks the pet, it shall play a click reaction and open … | BrainTests.a_click_gets_a_reaction<br>PlaceTests.a_click_finds_him_at_every_scale<br>TouchTests.stroking_is_back_and_forth<br>TouchTests.a_shaky_click_is_still_a_click | manual M4 |
| REQ-023 | The pet shall have at least three different idle movements, including … | BrainTests.sits_and_does_push_ups<br>BrainTests.idles_vary_and_never_repeat | - |
| REQ-024 | Where Windows animation effects are turned off, the pet shall change p… | BrainTests.no_walking_when_windows_animations_are_off<br>PresenceTests.no_show_without_animations | - |
| REQ-030 | When text or an image is copied, the system shall add it to a list of … | ClipboardTests.keeps_the_last_five_newest_first<br>ClipboardTests.copying_the_same_thing_again_moves_it_up<br>ClipboardTests.images_are_kept_and_told_apart<br>ClipboardTests.empty_text_is_not_an_item<br>ClipboardTests.words_or_picture | windows/WindowsTests.cs |
| REQ-030.1 | When files or folders are copied, the system shall add them to the sam… | ClipboardTests.copied_files_are_kept_unless_private<br>ClipboardTests.files_line_up_with_text_and_pictures | windows/WindowsTests.cs, manual M14 |
| REQ-030.2 | When a copy holds a picture as well as blank text, only a web address,… | - | windows/WindowsTests.cs, manual M14 |
| REQ-031 | If the copying app marks the content as excluded from clipboard histor… | ClipboardTests.private_copies_are_refused | windows/WindowsTests.cs |
| REQ-032 | The system shall keep copied items in memory only and discard them whe… | ClipboardTests.forget_empties_the_list | - |
| REQ-033 | When the user holds Ctrl and right-clicks, on the pet or anywhere else… | FullScreenTests.full_screen_apps_keep_their_own_clicks<br>MouseHookTests.ctrl_right_click_is_kept_from_the_app<br>MouseHookTests.its_release_is_kept_even_if_ctrl_was_let_go_first<br>MouseHookTests.every_other_click_passes<br>PlaceTests.the_list_stays_on_screen | windows/live_mouse.py |
| REQ-034 | The combination shall be changeable, and Ctrl+Alt+V shall open the sam… | MouseHookTests.the_combination_can_change<br>SettingsTests.settings_are_remembered | manual M5 |
| REQ-035 | While the list is open, hovering over an item or turning the scroll wh… | ClipboardTests.wheel_moves_one_and_stops_at_the_ends<br>ClipboardTests.small_wheel_steps_add_up<br>MouseHookTests.the_wheel_is_ours_only_while_the_list_is_open | windows/live_mouse.py |
| REQ-036 | The system shall draw items at relative sizes of 15 for the selected i… | ClipboardTests.sizes_are_15_10_8<br>ClipboardTests.sizes_move_smoothly | - |
| REQ-037 | When the user clicks an item, presses Enter, or lets go of Ctrl after … | ClipboardTests.letting_go_of_ctrl_loads_only_after_ctrl_right_click<br>ClipboardTests.enter_and_click_load<br>ClipboardTests.an_empty_list_never_loads | windows/WindowsTests.cs, manual M5 |
| REQ-038 | The system shall not paste for the user; they press Ctrl+V. | - | by design: no code sends a paste; manual M5 |
| REQ-039 | When Esc is pressed or the user clicks outside the list, the system sh… | ClipboardTests.esc_and_outside_click_cancel<br>ClipboardTests.an_empty_list_never_loads | windows/live_mouse.py |
| REQ-040 | When an older item is loaded, the system shall move it to the front of… | ClipboardTests.loading_an_older_item_moves_it_to_the_front | windows/WindowsTests.cs |
| REQ-041 | The system shall show text as one shortened line and images as a small… | ClipboardTests.text_becomes_one_short_line | windows/WindowsTests.cs |
| REQ-042 | The right-click menu shall offer "Forget copied items", which empties … | ClipboardTests.forget_empties_the_list | - |
| REQ-043 | While the list is open beside the pet, the pet shall hold up the selec… | BrainTests.holds_up_the_selected_item | manual M5 |
| REQ-050 | When the user types a thought and presses Enter, the pet shall tuck it… | PouchTests.thoughts_survive_a_restart<br>PouchTests.a_damaged_file_is_set_aside_not_lost<br>SavedFileTests.a_busy_file_is_not_a_damaged_one | - |
| REQ-050.1 | The system shall not lose a saved thought, setting or answer because i… | SavedFileTests.a_busy_file_is_not_a_damaged_one<br>SavedFileTests.a_save_that_fails_is_tried_again<br>SavedFileTests.damaged_files_are_all_kept<br>SavedFileTests.a_tick_waits_for_the_planner_to_let_go | - |
| REQ-051 | When a thought includes a time, the system shall show the date and tim… | TimeTests.says_what_it_understood | - |
| REQ-051.1 | The system shall understand times written as "at 3", "in 20 minutes", … | PouchTests.repeating_thoughts_come_round_again<br>TimeTests.at_a_time<br>TimeTests.a_time_already_gone_means_the_next_one<br>TimeTests.in_a_while<br>TimeTests.on_a_day<br>TimeTests.again_and_again<br>TimeTests.ordinary_notes_have_no_time<br>TimeTests.only_a_time_still_makes_a_note | - |
| REQ-051.2 | If the system cannot understand a time, then it shall say so in the bu… | TimeTests.muddled_times_are_owned_up_to<br>TimeTests.one_click_choices | manual M4 |
| REQ-052 | When a thought's time arrives, the pet shall take the note out and kee… | BrainTests.holds_the_note_out_until_answered<br>PouchTests.due_until_done_or_put_off<br>PouchTests.repeating_thoughts_come_round_again<br>WaitingTests.a_note_that_is_out_waits_again_when_hidden<br>WaitingTests.a_note_answered_in_the_menu_is_put_away<br>WaitingTests.every_card_brings_its_own_words_and_answers<br>WaitingTests.done_comes_back_next_time_but_let_go_is_gone | manual M4 |
| REQ-053 | If the pet was closed at that time, then it shall bring the thought ba… | PouchTests.late_thoughts_say_so<br>WaitingTests.a_note_that_is_out_waits_again_when_hidden | - |
| REQ-054 | Where a thought has no time, the pet shall keep it in the pouch withou… | PouchTests.untimed_thoughts_never_interrupt<br>TimeTests.ordinary_notes_have_no_time | - |
| REQ-055 | The right-click menu shall offer "Look in the pouch", which lists ever… | WaitingTests.a_note_answered_in_the_menu_is_put_away<br>WaitingTests.every_card_brings_its_own_words_and_answers<br>WaitingTests.done_comes_back_next_time_but_let_go_is_gone | manual M4 |
| REQ-060 | When a Claude Code session on this PC needs an answer, the pet shall p… | ClaudeTests.reads_the_hook_events<br>ClaudeTests.several_sessions_at_once<br>ClaudeTests.understands_hermes<br>WaitingTests.waves_until_looked_at<br>WaitingTests.waves_even_with_the_cursor_left_lying_on_it<br>WaitingTests.a_wave_outlasts_a_full_screen_window<br>WaitingTests.turning_the_agents_off_stops_the_wave | - |
| REQ-061 | When a Claude Code session finishes a turn, the pet shall play a short… | BrainTests.a_finished_agent_sometimes_gets_the_showpiece<br>BrainTests.a_short_all_done<br>ClaudeTests.reads_the_hook_events<br>ClaudeTests.understands_hermes<br>WaitingTests.says_when_a_turn_is_finished | - |
| REQ-062 | When the user hovers over the pet after either event, it shall show th… | ClaudeTests.shows_only_the_folder_name<br>ClaudeTests.says_who_finished<br>TouchTests.only_a_free_hand_that_moves_is_looking<br>WaitingTests.waves_until_looked_at<br>WaitingTests.waves_even_with_the_cursor_left_lying_on_it | - |
| REQ-063 | If the pet is not running, then Claude Code shall carry on without an … | - | windows/notify.py |
| REQ-064 | Where the character charges the screen to get attention (Taurus), it s… | - | windows/WindowsTests.cs, manual M15 |
| REQ-064.1 | Where the character has a showpiece (Taurus: the charge), it shall als… | BrainTests.the_showpiece_comes_once_or_twice_an_hour<br>BrainTests.a_finished_agent_sometimes_gets_the_showpiece | - |
| REQ-065 | While a Claude Code or Hermes session on this PC is working, a charact… | BrainTests.waits_while_someone_works<br>ClaudeTests.knows_who_is_still_working<br>ClaudeTests.understands_hermes | - |
| REQ-090 | Where a tasks file is set, the pet shall suggest today's open tasks on… | WaitingTests.tasks_are_spread_over_the_day_best_first | - |
| REQ-091 | When the user clicks a task's start button, the system shall open its … | WaitingTests.each_answer_to_a_task_counts<br>WaitingTests.only_links_into_claude_are_kept<br>WaitingTests.every_card_brings_its_own_words_and_answers | manual M16 |
| REQ-092 | A suggested task shall offer "Later", "Not today" and "Done". "Done" t… | SavedFileTests.a_tick_waits_for_the_planner_to_let_go<br>WaitingTests.each_answer_to_a_task_counts<br>WaitingTests.a_tick_in_the_planner_puts_the_task_away<br>WaitingTests.every_card_brings_its_own_words_and_answers | - |
| REQ-093 | While the user is focusing or away, the pet shall not suggest a task. … | WaitingTests.tasks_wait_for_a_good_moment | - |
| REQ-094 | The right-click menu shall list today's open tasks, each with its star… | WaitingTests.every_card_brings_its_own_words_and_answers | manual M16 |
| REQ-095 | When the user picks "Add something" under "Today's list", the pet shal… | WaitingTests.a_typed_list_is_suggested_and_carried_over | manual M17 |
| REQ-096 | A typed task that is not done shall move on to the next day, until it … | WaitingTests.a_typed_list_is_suggested_and_carried_over | - |
| REQ-097 | When the time for suggesting tasks is over (8 pm, or as set) and there… | WaitingTests.the_day_ends_with_a_recap | manual M17 |
| REQ-100 | Where a calendar is connected, the pet shall hold out a note 10 minute… | CalendarTests.times_are_turned_into_this_pcs_time<br>CalendarTests.changed_and_cancelled_days_are_respected<br>CalendarTests.repeats_end_when_they_should<br>CalendarTests.whole_days_and_texts<br>WaitingTests.says_when_something_is_about_to_start | manual M18 |
| REQ-101 | An event's note shall go before every other reminder, also during focu… | WaitingTests.says_when_something_is_about_to_start<br>WaitingTests.an_event_goes_before_everything_else | - |
| REQ-102 | The right-click menu shall list what is still to come today, and let t… | - | windows/WindowsTests.cs, manual M18 |
| REQ-103 | From that moment until an event of at most 4 hours ends, the pet shall… | WaitingTests.no_task_during_a_meeting | - |
| REQ-104 | Where an event has a Zoom, Meet, Teams, Webex or Whereby link, the not… | CalendarTests.only_well_known_meeting_links | manual M18 |
| REQ-105 | If a calendar cannot be reached, then the last known events shall stay… | - | windows/WindowsTests.cs |
| REQ-070 | When the user picks "Focus" from the right-click menu, the pet shall s… | BrainTests.works_during_focus<br>CareTests.focus_lasts_20_minutes<br>CareTests.stopping_focus_early_is_quiet | - |
| REQ-071 | While a focus session is running, the system shall hold stretch and wa… | CareTests.focus_holds_the_others_until_after<br>WaitingTests.tasks_wait_for_a_good_moment<br>WaitingTests.focus_holds_reminders_but_not_timed_thoughts | - |
| REQ-072 | When 60 minutes of PC use pass without a stretch, the pet shall do a b… | BrainTests.stretches_big<br>CareTests.a_stretch_after_60_minutes | - |
| REQ-072.1 | Where the character has a guided stretch, it shall lead the user throu… | - | windows/WindowsTests.cs |
| REQ-073 | When 90 minutes of PC use pass without a drink, the pet shall become d… | CareTests.droopy_after_90_minutes<br>CareTests.water_waits_for_the_fountain_click<br>WaitingTests.a_thirsty_pet_shows_its_drop_when_hidden | - |
| REQ-074 | When the pet has been droopy for 5 minutes, a small fountain shall spr… | BrainTests.the_fountain_starts_behind_and_ends_in_front<br>BrainTests.the_whole_water_scene<br>MomentTests.the_fountain_rises_sprays_and_sinks<br>WaitingTests.clicking_the_fountain_away_restarts_the_count | - |
| REQ-075 | While the fountain is showing, the pet shall keep drinking excitedly u… | BrainTests.the_whole_water_scene<br>MomentTests.the_fountain_rises_sprays_and_sinks<br>PlaceTests.the_fountain_is_clicked_on_its_own_side | - |
| REQ-076 | When the user clicks the fountain away, the system shall restart the 9… | BrainTests.the_whole_water_scene<br>CareTests.a_drink_restarts_the_count<br>CareTests.water_waits_for_the_fountain_click<br>PlaceTests.the_fountain_is_clicked_on_its_own_side<br>TouchTests.the_fountain_is_clicked_not_carried<br>WaitingTests.clicking_the_fountain_away_restarts_the_count | - |
| REQ-077 | When the user picks "I had a drink" from the right-click menu, the pet… | BrainTests.had_a_drink_skips_the_droop<br>BrainTests.had_a_drink_ends_a_droop<br>CareTests.a_drink_restarts_the_count | - |
| REQ-078 | When the user picks "I had a stretch" from the right-click menu, the p… | BrainTests.stretches_big<br>CareTests.a_stretch_restarts_the_count | - |
| REQ-079 | While the PC is locked or unused for more than 5 minutes, the system s… | CareTests.counts_pause_when_locked_or_unused | manual M7 |
| REQ-079.1 | If the pet restarts within 4 hours, then the stretch and water counts … | CareTests.a_restart_keeps_the_count | - |
| REQ-080 | While it is between 10 pm and 6 am, the pet shall yawn now and then an… | BrainTests.yawns_and_curls_up_at_night | - |
| REQ-081 | The right-click menu shall let the user turn each reminder off separat… | CareTests.each_reminder_can_be_off<br>SavedFileTests.damaged_files_are_all_kept<br>SavedFileTests.knows_the_first_day<br>SettingsTests.settings_are_remembered<br>WaitingTests.turning_the_agents_off_stops_the_wave<br>WaitingTests.tasks_wait_for_a_good_moment<br>WaitingTests.water_turned_off_and_on_again_still_reminds | manual M6 |
| REQ-082 | The right-click menu shall let the user change the focus, stretch and … | CareTests.times_can_change<br>SettingsTests.settings_are_remembered | - |
| NFR-001 | The clipboard list opens within 150 ms. | - | windows/WindowsTests.cs, windows/live_mouse.py |
| NFR-002 | The pet uses under 2% of the processor on average while idle, measured… | MomentTests.draws_often_only_when_something_moves | windows/measure.py |
| NFR-003 | The pet uses under 250 MB of memory. | - | windows/measure.py |
| NFR-004 | Step 1 makes no internet connections, except to read the calendars the… | - | windows/measure.py, windows/WindowsTests.cs |
| NFR-005 | The pet, list and bubble are sharp and correctly placed at 100%, 150% … | PlaceTests.whole_pixels_at_every_scale<br>PlaceTests.a_click_finds_him_at_every_scale<br>PlaceTests.screen_and_art_units_agree<br>PlaceTests.the_list_stays_on_screen | manual M8 |
| NFR-006 | Everything on the right-click menu and in the list can be used from th… | ClipboardTests.arrows_and_numbers_select | manual M6 |
