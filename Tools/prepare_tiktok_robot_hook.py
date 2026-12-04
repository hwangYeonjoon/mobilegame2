#!/usr/bin/env python3
"""Build a 15-second TikTok edit from recorded gameplay; publishing is separate."""
import argparse
import hashlib
import json
import subprocess
from pathlib import Path
from urllib.parse import urlencode

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Store/Promotions/tiktok-robot-hook-20261204'
WORK = ROOT / 'TestResults/TikTokHook20261204'
SOURCE = ROOT / 'Store/Promotions/robot-codex-041/gameplay-portrait.mp4'
CUTS = [(0.75, 2, '이 로봇, 직접 만듭니다', 'play'),
        (9, 3, '적을 부수고 부품을 모아', 'play'),
        (13, 3, '전투 중 로봇을 조립하면', 'play'),
        (16, 4, '이제 내가 탑승할 차례', 'play'),
        (0, 3, '고철이 내 로봇이 된다', 'end')]

def run(args):
    subprocess.run([str(a) for a in args], check=True)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--language', choices=['ko', 'en'], default='ko')
    language = parser.parse_args().language
    english = language == 'en'
    out = OUT.with_name(OUT.name + '-en') if english else OUT
    work = WORK.with_name(WORK.name + 'English') if english else WORK
    cuts = ([(0.75, 2, 'You can build this robot', 'play'),
             (9, 3, 'Break enemies. Collect parts.', 'play'),
             (13, 3, 'Assemble it mid-battle', 'play'),
             (16, 4, "Now you're the pilot", 'play'),
             (0, 3, 'From scrap to your robot', 'end')] if english else CUTS)
    meta = out / 'tiktok.json'
    if meta.exists() and json.loads(meta.read_text()).get('publication_status') in ('submitted', 'published'):
        raise SystemExit('Refusing to overwrite a submitted or published campaign.')
    out.mkdir(parents=True, exist_ok=True)
    work.mkdir(parents=True, exist_ok=True)
    clips = []
    for i, (start, duration, headline, mode) in enumerate(cuts):
        overlay = work / f'caption-{i}.png'
        run(['swift', ROOT/'Tools/render_tiktok_hook_caption.swift', overlay, headline, mode, language])
        clip = work / f'clip-{i}.mp4'
        run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-ss', start, '-i', SOURCE,
             '-loop', '1', '-i', overlay, '-filter_complex',
             '[0:v]crop=540:832:0:128,scale=600:924,setsar=1,pad=720:1280:28:260:color=0x09131a[game];[game][1:v]overlay=0:0[v]',
             '-map', '[v]', '-an', '-t', duration, '-r', '30', '-c:v', 'libx264', '-preset', 'fast',
             '-crf', '19', '-threads', '2', '-pix_fmt', 'yuv420p', clip])
        clips.append(clip)
    concat = work / 'clips.txt'
    concat.write_text(''.join(f"file '{p}'\n" for p in clips))
    video = out / ('scrap-to-robot-tiktok-en.mp4' if english else 'scrap-to-robot-tiktok.mp4')
    run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', concat,
         '-ss', '8', '-i', ROOT/'Assets/Resources/Audio/Licensed/Overdrive.ogg',
         '-map', '0:v', '-map', '1:a', '-c:v', 'copy', '-af', 'volume=0.32,afade=t=in:d=0.15,afade=t=out:st=14:d=1',
         '-c:a', 'aac', '-b:a', '128k', '-t', '15', '-movflags', '+faststart', video])
    tags = dict(utm_source='tiktok', utm_medium='organic_video', utm_campaign='scrap_to_robot_20261204' + ('_en' if english else ''))
    url = 'https://play.google.com/store/apps/details?' + urlencode(dict(id='io.github.hwangyeonjoon.scrapguard', **tags, referrer=urlencode(tags)))
    description = ('적을 부숴 모은 부품이, 내가 타는 로봇이 된다 🤖\n'
        '🎁 쿠폰 SGTT → 리벳 영구 해금 + 골드 500 + 공용 부품 5\n'
        'Google Play에서 「고철 수호대」 검색!\n\n'
        '0.44.0 이상으로 설치·업데이트 후 서버 계정 연결 → 설정 → 쿠폰 등록 → SGTT 입력. '
        '서버 계정당 이벤트 1회이며 다른 채널 쿠폰과 중복 수령할 수 없습니다.\n\n'
        '직접 개발한 게임의 홍보 영상입니다. 기존 0.41 Android 에뮬레이터 실제 플레이를 15초로 컷 편집했습니다. '
        '장면 사이에 시간 생략이 있으며 현재 버전의 UI와 다를 수 있습니다.\n'
        '음악: Overdrive — Alexander Ehlers (tricksntraps), CC0 1.0.\n'
        '#고철수호대 #로봇게임 #모바일게임 #인디게임 #게임추천')
    if english:
        description = ("Break enemies. Collect parts. Build a robot you can pilot. 🤖\n"
            "🎁 Code SGTT: permanently unlock Rivet + 500 gold + 5 common parts.\n"
            "Find Scrap Guard on Google Play!\n\n"
            "Update to v0.44.0+, connect your server account, then open Settings → Redeem coupon and enter SGTT. "
            "One reward per server account for this event; codes from other channels cannot be combined.\n"
            "English is available in Settings → Language.\n\n"
            "I'm the developer of Scrap Guard. This 15-second promo uses real Android emulator gameplay from v0.41 "
            "with Korean UI and English captions. Clips skip time; the current UI may differ.\n"
            "Music: Overdrive by Alexander Ehlers (tricksntraps), CC0 1.0.\n"
            "#ScrapGuard #RobotGame #IndieGame #AndroidGaming #MobileGaming")
    data = dict(channel='tiktok', account='mr7rp6', language=language,
                title='From scrap to a robot you can pilot' if english else '고철이 내 로봇이 되는 순간',
                description=description, file=video.name, duration=15, code='SGTT', play_url=url,
                publication_status='prepared', sha256=hashlib.sha256(video.read_bytes()).hexdigest(),
                source=str(SOURCE.relative_to(ROOT)), source_sha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                cuts=[dict(start=s, duration=d, headline=h, mode=m) for s,d,h,m in cuts],
                source_version='0.41.0', coupon_minimum_version='0.44.0',
                disclosures='own-brand promotion; existing real emulator gameplay; edited music; no speed changes')
    meta.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n')
    (out/'tiktok-description.txt').write_text(description+'\n')
    print(json.dumps(dict(file=str(video), seconds=15, bytes=video.stat().st_size)))

if __name__ == '__main__':
    main()
