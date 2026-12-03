#!/usr/bin/env python3
"""Compose channel-specific coupon videos from existing game captures. No upload."""
import hashlib
import json
from pathlib import Path
import subprocess
from urllib.parse import urlencode

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Store/Promotions/coupons-20261203'
WORK=ROOT/'TestResults/CouponShorts044'
SOURCE=ROOT/'Store/Promotions/acquisition-20261126/short-transform.mp4'
SCREENS=ROOT/'TestResults/coupons-rivet-runtime/screens'

def run(args):
    subprocess.run(list(map(str,args)),check=True)

def main():
    for channel in ('youtube', 'tiktok'):
        metadata = OUT / f'{channel}.json'
        if metadata.exists() and json.loads(metadata.read_text()).get('publication_status') == 'published':
            raise SystemExit(f'Refusing to overwrite published campaign: {OUT}. Use a new campaign directory.')
    OUT.mkdir(parents=True,exist_ok=True)
    WORK.mkdir(parents=True,exist_ok=True)
    result=[]
    for channel,code in [('youtube','SGYT'),('tiktok','SGTT')]:
        cards=[('리벳 개발 화면','새 대원 리벳, 쿠폰으로 합류'),
               ('기존 플레이 영상 · 0.41','부품을 모아 로봇에 탑승!'),
               ('쿠폰 수령 개발 화면','코드 입력하고 리벳과 출격!')]
        clips=[]
        for i,(label,title) in enumerate(cards):
            overlay=WORK/f'{channel}-{i}.png'
            run(['swift',ROOT/'Tools/render_coupon_caption.swift',overlay,label,title,code])
            inputs=['-loop','1','-i',SCREENS/('en-12-rivet-pulse.png' if i==0 else 'ko-04-received.png')]
            duration=5 if i==0 else 8
            if i==1:
                inputs=['-ss','6','-i',SOURCE]
                duration=6
            target=WORK/f'{channel}-{i}.mp4'
            run(['ffmpeg','-hide_banner','-loglevel','error','-y',*inputs,'-loop','1','-i',overlay,
                 '-filter_complex','[0:v]scale=720:1280,setsar=1[base];[base][1:v]overlay=0:0[v]',
                 '-map','[v]','-an','-t',duration,'-r','30','-c:v','libx264','-preset','fast','-crf','19',
                 '-threads','2','-pix_fmt','yuv420p',target])
            clips.append(target)
        manifest=WORK/f'{channel}-concat.txt'
        manifest.write_text(''.join("file '"+str(p)+"'\n" for p in clips))
        output=OUT/f'rivet-coupon-{channel}.mp4'
        run(['ffmpeg','-hide_banner','-loglevel','error','-y','-f','concat','-safe','0','-i',manifest,
             '-i',ROOT/'Assets/Resources/Audio/Licensed/Overdrive.ogg','-t','19',
             '-c:v','copy','-af','volume=0.4,afade=t=out:st=17:d=2','-c:a','aac','-b:a','128k',
             '-movflags','+faststart',output])
        tags=dict(utm_source=channel,utm_medium='organic_video',utm_campaign='rivet_coupon_20261203')
        url='https://play.google.com/store/apps/details?'+urlencode(dict(id='io.github.hwangyeonjoon.scrapguard',**tags,referrer=urlencode(tags)))
        install = ('채널 프로필의 고철 수호대 링크 또는 아래 주소를 이용해 주세요.' if channel == 'youtube'
                   else 'Google Play에서 고철 수호대를 검색하거나 아래 주소를 이용해 주세요.')
        description=(f'새 대원 자력 회수원 리벳이 합류했습니다! 🤖\n쿠폰 코드: {code}\n'
            '보상: 리벳 영구 해금 + 골드 500 + 공용 부품 5\n\n'
            '고철 수호대를 0.44.0 이상으로 업데이트한 뒤, 서버 계정 연결 → 설정 → 쿠폰 등록에서 입력하세요.\n'
            '서버 계정당 같은 이벤트 보상은 1회만 받을 수 있으며 다른 채널 쿠폰과 중복 수령할 수 없습니다.\n'
            '업데이트가 아직 표시되지 않으면 Play 스토어 반영 후 이용해 주세요.\n\n'
            f'Android 설치: {install}\n{url}\n\n'
            '직접 개발한 게임의 업데이트 소개입니다. 영상은 0.44 리벳·쿠폰 개발 화면(정지 화면)과 '
            '0.41 Android 에뮬레이터 로봇 탑승 플레이를 편집했습니다.\n'
            '음악: Overdrive — Alexander Ehlers (tricksntraps), CC0 1.0.\n'
            '#고철수호대 #리벳 #쿠폰 #로봇게임 #인디게임'+(' #Shorts' if channel=='youtube' else ''))
        spec=dict(channel=channel,code=code,title='쿠폰으로 새 대원 리벳 합류! 🤖 | 고철 수호대'+(' #Shorts' if channel=='youtube' else ''),
                  description=description,file=output.name,duration=19,play_url=url,
                  sha256=hashlib.sha256(output.read_bytes()).hexdigest(),publication_status='prepared',
                  source_screens=['en-12-rivet-pulse.png','ko-04-received.png'],source_video=str(SOURCE.relative_to(ROOT)))
        (OUT/f'{channel}.json').write_text(json.dumps(spec,ensure_ascii=False,indent=2)+'\n')
        (OUT/f'{channel}-description.txt').write_text(description+'\n')
        result.append(spec)
    print(json.dumps([{'channel':s['channel'],'file':s['file'],'sha256':s['sha256']} for s in result]))

if __name__=='__main__':
    main()
