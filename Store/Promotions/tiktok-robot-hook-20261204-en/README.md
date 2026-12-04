# Scrap Guard — English TikTok robot promo

English-caption counterpart of `../tiktok-robot-hook-20261204`. The 15-second edit opens with the piloted robot, then shows collecting parts, assembling it during battle, and piloting it. The final three seconds display the SGTT code, reward, redemption path, and requirements.

- File: `scrap-to-robot-tiktok-en.mp4`, 720×1280, 15 seconds, H.264/AAC.
- Source: `../robot-codex-041/gameplay-portrait.mp4`, real Android emulator gameplay from v0.41.0. The footage retains Korean UI; the overlay and post explicitly disclose this. No generated gameplay or playback-speed changes. Cuts skip time.
- English game support: Settings → Language → English. Coupon menu: Settings → Redeem coupon. These labels were checked against the game's localization and language-selection code.
- Coupon: `SGTT`, permanent Rivet unlock, 500 gold, and 5 common parts. Requires v0.44.0+ and a connected server account. One reward per server account for this event across channel codes.
- Audio: edited background music, `Overdrive` by Alexander Ehlers / tricksntraps, CC0 1.0. See `ArtSource/Audio/LICENSES.md`.
- Description: `tiktok-description.txt`, including the developer's own-brand disclosure, footage version, English-language setting, and coupon requirements.

Build: `python3 Tools/prepare_tiktok_robot_hook.py --language en`. English and Korean files use separate directories. Submitted or published outputs cannot be overwritten by the builder.

Validation: ffprobe confirmed duration, dimensions, video/audio codecs. All five sections were inspected in a contact sheet, including the opening robot frame and final coupon card. TikTok's feed preview showed the English headline and coupon clearly. Music copyright and Content Check Lite both reported no issues.

Publication URL: https://www.tiktok.com/@mr7rp6/video/7715253523625069825

Published on 2026-12-04 at 10:25 KST to `@mr7rp6` (이선생 게임공방). After the initial review, Studio showed Everyone visibility with the review indicator cleared. The video URL played the 15-second English-caption edit and showed the full English description and promotional-content label.

The confirmed publication state is recorded in `tiktok.json`. No paid promotion was purchased. The description asks viewers to search Google Play; the JSON campaign link was not included in the published caption. SGTT is shared with the Korean TikTok posts, so coupon redemptions alone cannot distinguish this English video from those posts.
