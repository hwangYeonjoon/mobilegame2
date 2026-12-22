# Winter 0.45 assets

- `Assets/Resources/Art/RobotSnowflower-v1.png`: generated 2026-12-22 with the built-in image generation tool, using the project's `RobotFrame-fortress-v1.png` as a style reference. Original transparent output copied without raster editing. Full-body salvage guardian, pearl/teal armor, red scarf, brass bells, ice gauntlets and snowflake core. Not a third-party character.
- Runtime uses the same image for the mailbox, codex, build menu, battlefield and showcase. Existing frame skins do not replace this special design's identity.
- `FrostImpact.wav` and `WinterArrival.wav`: reproduce with `python3 ArtSource/Winter045/build_audio.py`. Layered from existing CC0 Kenney `Frost`, `Break`, `Assembly` recordings plus original additive-synthesis bell tones. Underlying sources and license copies: [audio provenance](../Audio/LICENSES.md). No downloaded Christmas song or borrowed melody.
- Mono 44.1 kHz PCM16. Impact 0.58 s; arrival 1.15 s. Offline peak capped at 0.7 before the runtime mix. Unity normalization is disabled for these cues to preserve headroom.

The source generation output was inspected for silhouette, complete body and transparency. Actual in-game import, visual review and speaker/headphone audition require the Unity runtime QA described in the release note.
