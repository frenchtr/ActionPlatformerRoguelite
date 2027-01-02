# Agent skills

### Issue tracker

Issues live in Jira project `APR` at `https://frenchtr.atlassian.net`. See `Docs/agents/issue-tracker.md`.

### Triage labels

Triage uses the default labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `Docs/agents/triage-labels.md`.

### Domain docs

Single-context: `GLOSSARY.md` at the repo root and ADRs in `Docs/adr/`. See `Docs/agents/domain.md`.

### Editor tools

Write Editor tool UI with UI Toolkit, not IMGUI. Put layout in UXML and styles in USS where it makes sense. Use UI Toolkit data binding for tool state: view models with `[CreateProperty]` and `INotifyBindablePropertyChanged`, bound in UXML (`<Bindings>`) or in C# (`SetBinding`). Keep `SerializedObject` and `PropertyField` binding for serialized asset data.

## Cursor Cloud specific instructions

Cloud agents iterate from live Play Mode, not from a guessed scene dump. The saved environment boots with the Editor closed. Open the GUI Editor on the VNC display before driving Play Mode:

```bash
export DISPLAY=:1
unity open /agent/repos/actionplatformerroguelite --editor-version 6000.7.0f1
unity status --until-ready --project-path /agent/repos/actionplatformerroguelite --format json
```

Then follow `Docs/agents/playmode-iteration.md`. The short loop is:

1. Open `Assets/Scenes/Gameplay.unity` if it is not already the active scene
2. `unity command editor set_auto_tick`
3. `unity command editor.playmode start`, then `unity status --until-ready`
4. `unity command playtest wait_ready`
5. `unity command playtest observe` to pause, frame Scene View, capture Game View and Scene View, and read player state
6. Pause is already on after observe. Mutate with `playtest teleport` or `script eval`, then `playtest step` and observe again
7. `unity command editor.playmode stop` when finished with a session you started

Use the project's `6000.7.0f1` Editor. There is no GPU; software rendering is slow, so pause and step instead of watching real time.
