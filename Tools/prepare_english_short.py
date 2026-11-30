#!/usr/bin/env python3
"""Create English captions over the tracked real-gameplay Short. No upload."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
from urllib.parse import urlencode

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Store/Promotions/overseas-20261130"
WORK = ROOT / "TestResults/Overseas20261130"
SOURCE = ROOT / "Store/Promotions/acquisition-20261126/short-transform.mp4"
FFMPEG = shutil.which("ffmpeg") or "/opt/homebrew/bin/ffmpeg"
SPEC = [
    (0, 1, "Build it. Then pilot it.", "Break enemies. Salvage parts."),
    (1, 3, "Start small.", "Collect the parts you need."),
    (3, 6, "Turn scrap into a robot.", "Assemble during the battle."),
    (6, 14, "Now take the controls.", "Your parts. Your robot."),
]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    for i, (_, _, headline, subline) in enumerate(SPEC):
        subprocess.run(["swift", str(ROOT / "Tools/render_promo_caption.swift"),
                        str(WORK / f"caption-{i}.png"), headline, subline], check=True)
    command = [FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-i", str(SOURCE)]
    for i in range(len(SPEC)):
        command += ["-loop", "1", "-i", str(WORK / f"caption-{i}.png")]
    filters = []
    previous = "0:v"
    for i, (start, end, _, _) in enumerate(SPEC):
        target = f"v{i}"
        filters.append(f"[{previous}][{i+1}:v]overlay=0:0:enable='gte(t,{start})*lt(t,{end})'[{target}]")
        previous = target
    video = OUT / "short-transform-en.mp4"
    command += ["-filter_complex", ";".join(filters), "-map", f"[{previous}]", "-map", "0:a",
                "-t", "14", "-r", "30", "-c:v", "libx264", "-preset", "fast", "-crf", "19",
                "-threads", "2", "-pix_fmt", "yuv420p", "-c:a", "copy", "-movflags", "+faststart", str(video)]
    subprocess.run(command, check=True)
    tags = dict(utm_source="youtube", utm_medium="organic_video", utm_campaign="yt_short_en_robot_20261130")
    link = "https://play.google.com/store/apps/details?" + urlencode(dict(
        id="io.github.hwangyeonjoon.scrapguard", hl="en_US", **tags, referrer=urlencode(tags)))
    description = (
        "Break enemies. Salvage parts. Build and pilot your own robot.\n"
        "I'm the developer of Scrap Guard, an indie Android action game.\n"
        "Get it on Google Play using the Scrap Guard link in my channel profile.\n\n"
        "English support is available in the current release (Settings, then Language). "
        "This Short uses real Android emulator gameplay from version 0.41 with Korean UI and new English captions. "
        "The footage is edited with cuts; it is not a victory or device-performance demonstration.\n\n"
        f"Copy/open the direct Play link:\n{link}\n\n"
        "Music: Overdrive by Alexander Ehlers (tricksntraps), CC0 1.0. "
        "Edited background music, not recorded device audio.\n"
        "#ScrapGuard #RobotGame #IndieGame #AndroidGaming #Shorts"
    )
    metadata = dict(title="From scrap to a robot you can pilot | Scrap Guard #Shorts",
                    description=description, language="en", file=video.name, duration_seconds=14,
                    campaign=tags["utm_campaign"], direct_play_url=link,
                    channel_id="UCNFKX_NnUQPGwRyEz0ADE9g", channel_handle="@mrGrooveSpher",
                    related_video_id="5yfN0J4dO9Q", publication_status="prepared",
                    source=str(SOURCE.relative_to(ROOT)),
                    source_sha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                    sha256=hashlib.sha256(video.read_bytes()).hexdigest(),
                    editing="Only existing caption areas replaced. Gameplay pixels/timing/audio preserved; Korean 0.41 gameplay.")
    (OUT / "short-en.json").write_text(json.dumps(metadata, ensure_ascii=False, indent=2) + "\n")
    (OUT / "description-en.txt").write_text(description + "\n")
    print(video)


if __name__ == "__main__":
    main()
