# Bubbling Bubble

A simple, polished, single-player 3D mobile arcade game in the spirit of the classic Miniclip "Bubble Trouble": the player pops splitting bubbles with a projectile fired straight up. Published on the Apple App Store and Google Play.

## Language

**Bubbling Bubble**:
The title of the game. An original name; the game is a spiritual successor to Bubble Trouble, not a clone of its name, art or characters.

**Client**:
The human product owner. Role agents question the Client to size and scope tickets.

**Role agent**:
An AI agent that acts as one game-industry role (e.g. Producer, Game Designer) using that role's skill.

**Planet**:
The spherical world a level is played on. The player walks on its surface; gravity pulls everything toward its centre, so "up" is always away from the Planet's centre.

**Environment**:
A themed set of levels with its own Planet look and rules: Grass, Earth, Wind, Water, Fire, then a final Environment mixing them all.

**Level**:
One handcrafted bubble-clearing challenge on a Planet, belonging to one Environment.

**Aim angle**:
The adjustable direction the player fires in, relative to local "up" on the Planet.

**Relief**:
The topography of a Planet (hills, ridges, valleys), authored as height data. A level-design tool, not just decoration. Relief that blocks or bounces gameplay objects must look different from decorative relief.

**Bubble material**:
The look of a bubble, which changes per Environment (rubber, clay, soap, water, ember...). Each distinct bubble behavior gets a distinct material. Style details in `docs/art-style.md`.

**Free levels**:
The first few Levels, playable without paying.

**Full game unlock**:
The one-time purchase that opens every Level.

**Skin**:
A purchasable cosmetic look for the player character. Never affects gameplay.

**Legacy prototype**:
The earlier Unity/Netcode experiment in this repo (swords, shotgun, grass). Archived by tag, not built upon.
