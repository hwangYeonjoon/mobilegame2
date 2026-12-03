#!/usr/bin/env python3
"""Prepare build 48 for review without changing the live rules-30 database.

Run as root on the existing Lightsail host, from a pinned source checkout.
This is a one-shot staging operation, NOT the production promotion command.
The stage uses a verified private snapshot. Commerce, ads, RTDN and new account
registration are disabled. Existing review credentials continue to work.
Only build-48/rules-31 requests are routed here. Keep Play managed publishing ON
until the production database and backend have been switched together.
"""
import json
import os
from pathlib import Path
import shutil
import subprocess
import time
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]
API = 'scrapguard-beta-api-1'
CADDY = 'scrapguard-beta-caddy-1'
STAGE = 'scrapguard-review044'
IMAGE = 'scrapguard-api:0.44.0'
WORK = Path('/opt/scrapguard-review044')

def run(*args, capture=False):
    return subprocess.run(args, check=True, text=True,
                          stdout=subprocess.PIPE if capture else None).stdout

def inspect(name):
    return json.loads(run('docker', 'inspect', name, capture=True))[0]

def private(path, value):
    with open(path, 'x', opener=lambda p, f: os.open(p, f, 0o600)) as file:
        file.write(value)

def get(url, headers=None):
    with urllib.request.urlopen(urllib.request.Request(url, headers=headers or {}), timeout=10) as response:
        return json.load(response)

def main():
    if os.geteuid() != 0:
        raise SystemExit('Run as root on the deployment host.')
    if WORK.exists():
        raise SystemExit('Stage directory already exists; inspect it before retrying. No live changes made.')
    api, caddy = inspect(API), inspect(CADDY)
    assert api['State']['Running'] and caddy['State']['Running']
    networks = api['NetworkSettings']['Networks']
    assert len(networks) == 1
    network = next(iter(networks))
    used = json.loads(run('docker', 'network', 'inspect', network, capture=True))[0]
    assert all(not c['IPv4Address'].startswith('172.31.248.4/') for c in used['Containers'].values())
    env = dict(x.split('=', 1) for x in api['Config']['Env'])
    assert env.get('GAME_DB') == '/data/scrapguard.db'
    mounts = {m['Destination']: m for m in api['Mounts']}
    caddy_path = Path(next(m['Source'] for m in caddy['Mounts'] if m['Destination'] == '/etc/caddy/Caddyfile'))
    original = caddy_path.read_text()
    marker = '\thandle {\n\t\treverse_proxy api:8080 {'
    assert original.count(marker) == 1 and '@review044' not in original
    assert get('https://api.scrapguard.win/v1/release')['combatRules'] == 30
    WORK.mkdir(mode=0o700)
    private(WORK/'Caddyfile.before', original)
    private(WORK/'live-env.json', json.dumps(env))
    private(WORK/'live-container.json', json.dumps(api))
    private(WORK/'source.txt', run('git', '-C', str(ROOT), 'rev-parse', 'HEAD', capture=True))
    run('docker', 'build', '-t', IMAGE, '-f', str(ROOT/'Server/Deploy/Dockerfile'), str(ROOT))
    stamp = time.strftime('%Y%m%dT%H%M%SZ', time.gmtime())
    backup_name = 'pre044-' + stamp + '.db'
    run('docker', 'exec', API, 'dotnet', 'ScrapGuard.Server.dll', '--backup-database', '/backups/'+backup_name)
    backup = Path(mounts['/backups']['Source'])/backup_name
    data = WORK/'data'
    data.mkdir(mode=0o700)
    shutil.copy2(backup, data/'scrapguard.db')
    assert Path(str(backup)+'.keys').is_dir(), 'Encrypted account backup keyring is missing'
    shutil.copytree(str(backup)+'.keys', str(data/'scrapguard.db')+'.keys')
    uid = int(run('docker', 'exec', API, 'id', '-u', capture=True).strip())
    gid = int(run('docker', 'exec', API, 'id', '-g', capture=True).strip())
    for path in [data, *data.rglob('*')]:
        os.chown(path, uid, gid)
        path.chmod(0o700 if path.is_dir() else 0o600)
    env.update(CLIENT_LATEST_BUILD='48', CLIENT_MIN_BUILD='48', CLIENT_LATEST_VERSION='0.44.0',
               PLAY_UPDATE_AVAILABLE='false', COMMERCE_MODE='disabled', COMMERCE_SALES_ENABLED='false',
               ADS_MODE='disabled', RTDN_ENABLED='false', REGISTRATION_ENABLED='false', MAINTENANCE_MODE='false',
               CLIENT_UPDATE_NOTES='Rivet and social coupons: build 48 pre-release validation.')
    env.pop('GOOGLE_APPLICATION_CREDENTIALS', None)
    assert all('\n' not in v and '\r' not in v for v in env.values())
    private(WORK/'stage.env', ''.join(k+'='+v+'\n' for k,v in env.items()))
    run('docker', 'run', '-d', '--name', STAGE, '--restart', 'unless-stopped', '--network', network,
        '--ip', '172.31.248.4', '--read-only', '--tmpfs', '/tmp:size=64m,mode=1777', '--cap-drop', 'ALL',
        '--security-opt', 'no-new-privileges:true', '--memory', '512m', '--pids-limit', '128',
        '--log-opt', 'max-size=10m', '--log-opt', 'max-file=3', '--env-file', str(WORK/'stage.env'),
        '-v', str(data)+':/data', IMAGE)
    for attempt in range(30):
        try:
            assert get('http://172.31.248.4:8080/health/ready')['status'] == 'ready'
            break
        except Exception:
            if attempt == 29:
                raise
            time.sleep(1)
    run('docker', 'exec', STAGE, 'dotnet', 'ScrapGuard.Server.dll', '--ops', 'coupon-set',
        '--request-id', uuid.uuid4().hex, '--operator', 'release044', '--reason', 'Isolated review database only',
        '--campaign', 'social-welcome-v1', '--codes', 'SGYT:youtube,SGTT:tiktok', '--gold', '500',
        '--parts', '5', '--hero', '5', '--paused', 'false')
    route = ('\t@review044 {\n\t\tpath /v1/*\n\t\theader X-Scrap-Build 48\n'
             '\t\theader X-Scrap-Rules 31\n\t}\n\thandle @review044 {\n'
             '\t\treverse_proxy scrapguard-review044:8080\n\t}\n')
    # Write in place because the running Caddy container bind-mounts this inode.
    try:
        caddy_path.write_text(original.replace(marker, route+marker))
        run('docker', 'exec', CADDY, 'caddy', 'validate', '--config', '/etc/caddy/Caddyfile')
        run('docker', 'restart', CADDY)
        for attempt in range(20):
            try:
                old = get('https://api.scrapguard.win/v1/release')
                new = get('https://api.scrapguard.win/v1/release', {'X-Scrap-Build':'48','X-Scrap-Rules':'31'})
                assert old['combatRules'] == 30 and new['combatRules'] == 31 and new['minimumBuild'] == 48
                break
            except Exception:
                if attempt == 19:
                    raise
                time.sleep(1)
    except Exception:
        caddy_path.write_text(original)
        run('docker', 'restart', CADDY)
        raise
    for name in ('privacy.html','en/privacy.html'):
        dest = next(m['Source'] for m in caddy['Mounts'] if m['Destination']=='/srv')
        shutil.copy2(ROOT/'Server/Deploy/public'/name, Path(dest)/name)
    private(WORK/'ready.json', json.dumps({'backup':str(backup),'build':48,'productionRules':30,'reviewRules':31}))
    print('REVIEW044_READY: legacy production unchanged; review snapshot active. Keep managed publishing enabled.')

if __name__ == '__main__':
    main()
