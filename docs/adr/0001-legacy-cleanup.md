# 0001: Tag and remove the Legacy prototype

**Status:** Accepted (grilling #14, 2026-12-10)

## Context

`master` still holds the Legacy prototype: built-in render pipeline, the old Input Manager, Netcode for GameObjects 2.14, Standard Assets, a Virtual Joystick Pack and about 25 scripts (swords, shotgun, grass). The map says the prototype "stays tagged `legacy-prototype`", but no such tag exists yet. Netcode is dropped (multiplayer is out of scope). Agents tend to build on whatever code they find in `Assets/`.

## Decision

- Tag the current `master` as `legacy-prototype` and push the tag.
- In one cleanup PR, delete every legacy asset and script from `Assets/`, remove `com.unity.netcode.gameobjects` and unused modules from `Packages/manifest.json`, and remove Netcode project settings.
- New code starts from an empty `Assets/` laid out as in `docs/architecture.md`.
- Ideas worth keeping (radial gravity, spherical coordinates, the leash camera) are reread with `git show legacy-prototype:<path>` or from the `prototype/9-planet-feel` branch, and rewritten to the new standards, never copied as-is.

## Consequences

- The first Technical Director Ticket is this cleanup; nothing else can start before it merges.
- The legacy code is only reachable through git history, which keeps agents from extending it.
- Untracked local files (`.vscode/`, `bubble.slnx`) are git-ignored as part of the cleanup.
