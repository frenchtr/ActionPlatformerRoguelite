# Play Mode iteration

Use this loop when a change has to be judged from what Play Mode is actually doing. Enter and leave Play Mode freely. Pause, read state, mutate through game APIs, step frames, and capture both the Game View and a framed Scene View before changing code again.

Cloud agents should follow `AGENTS.md` **Cursor Cloud specific instructions** first: open the GUI Editor on `DISPLAY=:1`, then run the recipe below.

## Commands

Built-in Pipeline commands still own Play Mode lifetime:

| Step | Command |
| --- | --- |
| Keep the unfocused Editor ticking | `unity command editor set_auto_tick` |
| Enter Play Mode | `unity command editor.playmode start` |
| Pause | `unity command editor.playmode pause` (this built-in command toggles; prefer `playtest observe`, which pauses without resuming) |
| Resume | `unity command editor.playmode pause` again, or leave Play Mode and start over |
| Leave Play Mode | `unity command editor.playmode stop` |
| Run C# | `unity command script eval -- --code '...'` |

Project commands live in the `playtest` group:

| Command | What it does |
| --- | --- |
| `unity command playtest status` | Play state, loaded scenes, player pose, vitals, gold, current Room |
| `unity command playtest wait_ready` | Wait until Gameplay, Hub, and the player exist and frames have advanced |
| `unity command playtest frame_scene` | Point Scene View at the player using the Game camera pose |
| `unity command playtest observe` | Pause, frame, capture `game.png` and `scene.png`, return status |
| `unity command playtest step -- --frames 8` | Advance a paused session by whole frames |
| `unity command playtest teleport -- --x 0 --y 1 --z 0` | Move the player through `CharacterMovementController.TeleportTo` |

Put Pipeline flags after `--`. `script eval` flags such as `--timeout` belong before that fence.

Raw `transform.position` writes are overwritten on the next motor step. Teleport through the playtest command or `TeleportTo`.

## Recipe

```bash
unity status --until-ready --project-path /agent/repos/actionplatformerroguelite --format json
unity command scene list_open --project-path /agent/repos/actionplatformerroguelite
# Play Mode starts from the open scene. Open Gameplay when it is not already active:
# unity command scene open --project-path /agent/repos/actionplatformerroguelite -- --path Assets/Scenes/Gameplay.unity
unity command editor set_auto_tick --project-path /agent/repos/actionplatformerroguelite
unity command editor.playmode start --project-path /agent/repos/actionplatformerroguelite
unity status --until-ready --project-path /agent/repos/actionplatformerroguelite --format json
unity command playtest wait_ready --project-path /agent/repos/actionplatformerroguelite -- --timeout 60
unity command playtest observe --project-path /agent/repos/actionplatformerroguelite -- --output-dir Screenshots/playtest
```

Then inspect `Screenshots/playtest/game.png`, `Screenshots/playtest/scene.png`, and the observe status. To try a change:

```bash
unity command script eval --project-path /agent/repos/actionplatformerroguelite -- --code '/* setup, read, or mutate live state */'
unity command playtest step --project-path /agent/repos/actionplatformerroguelite -- --frames 4 --output-dir Screenshots/playtest/step
```

Leave Play Mode when the session you started is done:

```bash
unity command editor.playmode stop --project-path /agent/repos/actionplatformerroguelite
```

If the Editor was already playing when you arrived, read state only. Do not pause, step, or stop that session.

## Capture notes

- `playtest observe` frames Scene View before the Scene View camera capture. An unframed Scene View is usually a wall close-up and is not useful.
- Game View capture uses the Game window when Pipeline capture is available, including Screen Space Overlay HUD.
- A single-color capture is suspect. Confirm `frameCount` moved with `playtest wait_ready` or `playtest status` before trusting the image.
- This Editor has no GPU. Expect software rendering around 2 FPS. Prefer pause, mutate, step, observe over real-time watching.
