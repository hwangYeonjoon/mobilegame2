#!/usr/bin/env python3
"""Coordinated 044 promotion on the existing host; never promotes the review DB.

prepare: validate live Compose inputs and stop routing build 48 to the snapshot.
promote --play-public-confirmed: back up current live DB, replace only API image
and release settings, verify health, then activate the coupon campaign.
No credentials are printed. Existing volumes and commerce configuration survive.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import time
import urllib.request
import uuid

API = 'scrapguard-beta-api-1'
CADDY = 'scrapguard-beta-caddy-1'
STAGE = 'scrapguard-review044'
IMAGE = 'scrapguard-api:0.44.0'
WORK = Path('/opt/scrapguard-review044/promotion')
CHANGES = dict(RELEASE_TAG='0.44.0', CLIENT_MIN_BUILD='48', CLIENT_LATEST_BUILD='48',
               CLIENT_LATEST_VERSION='0.44.0', PLAY_UPDATE_AVAILABLE='true',
               CLIENT_UPDATE_NOTES='Rivet and social coupons are now available.')

def run(*args, capture=False, env=None):
    return subprocess.run(args, check=True, text=True, env=env,
                          stdout=subprocess.PIPE if capture else None).stdout

def inspect(name):
    return json.loads(run('docker', 'inspect', name, capture=True))[0]

def private(path, text):
    with open(path, 'x', opener=lambda p, f: os.open(p, f, 0o600)) as file:
        file.write(text)

def get(path, headers=None):
    req = urllib.request.Request('https://api.scrapguard.win'+path, headers=headers or {})
    with urllib.request.urlopen(req, timeout=15) as response:
        return json.load(response)

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('phase', choices=['prepare', 'promote'])
    parser.add_argument('--play-public-confirmed', action='store_true')
    args = parser.parse_args()
    assert os.geteuid() == 0
    live, caddy = inspect(API), inspect(CADDY)
    assert live['State']['Running'] and caddy['State']['Running']
    labels = live['Config']['Labels']
    deployment = Path(labels['com.docker.compose.project.working_dir'])
    files = labels['com.docker.compose.project.config_files'].split(',')
    envpath = deployment/'.env'
    assert envpath.is_file()
    compose = ['docker', 'compose', '--project-directory', str(deployment), '--env-file', str(envpath)]
    for file in files:
        assert Path(file).is_file()
        compose += ['-f', file]
    target_env = dict(os.environ, **CHANGES)
    config = json.loads(run(*compose, 'config', '--format', 'json', capture=True, env=target_env))
    desired = config['services']['api']
    assert desired['image'] == IMAGE
    current_env = dict(s.split('=', 1) for s in live['Config']['Env'])
    allowed = set(CHANGES)-{'RELEASE_TAG'}
    mismatch = [k for k, v in desired['environment'].items()
                if k not in allowed and str(v) != current_env.get(k)]
    assert not mismatch, 'Unintended environment changes: '+','.join(mismatch)
    original_env = envpath.read_text()
    source = Path(next(m['Source'] for m in caddy['Mounts'] if m['Destination']=='/etc/caddy/Caddyfile'))
    original_caddy = source.read_text()
    assert inspect(STAGE)['Image'] == json.loads(run('docker', 'image', 'inspect', IMAGE, capture=True))[0]['Id']
    if args.phase == 'prepare':
        assert not WORK.exists(), 'Preparation already exists; inspect before retrying.'
        assert json.loads((WORK.parent/'verification.json').read_text())['result'] == 'PASS'
        assert live['Config']['Image'] == 'scrapguard-api:0.40.1'
        assert get('/v1/release')['combatRules'] == 30
        WORK.mkdir(mode=0o700)
        private(WORK/'env.before', original_env)
        private(WORK/'container.before.json', json.dumps(live))
        private(WORK/'Caddyfile.before', original_caddy)
        route = ('\t@review044 {\n\t\tpath /v1/*\n\t\theader X-Scrap-Build 48\n'
                 '\t\theader X-Scrap-Rules 31\n\t}\n\thandle @review044 {\n'
                 '\t\treverse_proxy scrapguard-review044:8080\n\t}\n')
        assert original_caddy.count(route) == 1
        try:
            source.write_text(original_caddy.replace(route, ''))
            run('docker', 'exec', CADDY, 'caddy', 'validate', '--config', '/etc/caddy/Caddyfile')
            run('docker', 'restart', CADDY)
        except Exception:
            source.write_text(original_caddy)
            run('docker', 'restart', CADDY)
            raise
        private(WORK/'prepared.json', json.dumps({'envHash': hashlib.sha256(original_env.encode()).hexdigest(),
                'liveData': next(m['Source'] for m in live['Mounts'] if m['Destination']=='/data')}))
        print('PREPARED: old production remains live; review snapshot no longer receives public traffic.')
        return
    assert args.play_public_confirmed, 'Verify Play public release before promotion.'
    prepared = json.loads((WORK/'prepared.json').read_text())
    assert hashlib.sha256(original_env.encode()).hexdigest() == prepared['envHash']
    assert '@review044' not in original_caddy
    stamp = time.strftime('%Y%m%dT%H%M%SZ', time.gmtime())
    backup_name = 'live-before044-'+stamp+'.db'
    run('docker', 'exec', API, 'dotnet', 'ScrapGuard.Server.dll', '--backup-database', '/backups/'+backup_name)
    backups = Path(next(m['Source'] for m in live['Mounts'] if m['Destination']=='/backups'))
    assert (backups/backup_name).is_file() and Path(str(backups/backup_name)+'.keys').is_dir()
    updated = original_env
    for key, value in CHANGES.items():
        pattern = r'^'+re.escape(key)+r'=.*$'
        assert len(re.findall(pattern, updated, re.M)) <= 1
        if re.search(pattern, updated, re.M):
            updated = re.sub(pattern, key+'='+value, updated, flags=re.M)
        else:
            updated = updated.rstrip('\n')+'\n'+key+'='+value+'\n'
    envpath.write_text(updated)
    envpath.chmod(0o600)
    run(*compose, 'up', '-d', '--no-deps', '--no-build', 'api')
    for attempt in range(45):
        try:
            release = get('/v1/release')
            assert release['combatRules'] == 31 and release['minimumBuild'] == 48 and release['playAvailable']
            assert get('/health/ready')['status'] == 'ready'
            break
        except Exception:
            if attempt == 44:
                raise
            time.sleep(1)
    after = inspect(API)
    assert next(m['Source'] for m in after['Mounts'] if m['Destination']=='/data') == prepared['liveData']
    after_env = dict(s.split('=', 1) for s in after['Config']['Env'])
    assert all(after_env.get(k) == v for k, v in current_env.items() if k not in allowed)
    for paused in ['true', 'false']:
        run('docker', 'exec', API, 'dotnet', 'ScrapGuard.Server.dll', '--ops', 'coupon-set',
            '--request-id', uuid.uuid4().hex, '--operator', 'release044', '--reason', 'Play 48 public release',
            '--campaign', 'social-welcome-v1', '--codes', 'SGYT:youtube,SGTT:tiktok',
            '--gold', '500', '--parts', '5', '--hero', '5', '--paused', paused)
    run('docker', 'stop', STAGE)
    report = {'result':'PASS', 'version':'0.44.0', 'build':48, 'rules':31, 'minimumBuild':48,
              'playAvailable':True, 'liveDatabasePreserved':True, 'reviewRouteRemoved':True,
              'reviewStopped':True, 'campaignActive':True, 'backup':backup_name, 'completedUtc':stamp}
    private(WORK/'completed.json', json.dumps(report, indent=2)+'\n')
    print(json.dumps(report))

if __name__ == '__main__':
    main()
