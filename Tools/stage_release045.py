#!/usr/bin/env python3
"""Prepare build 49 for review without changing the live rules-31 database.

Run as root on the existing Lightsail host, from a pinned source checkout.
This is a one-shot staging operation, NOT the production promotion command.
The stage uses a verified private snapshot. Commerce, ads, RTDN and new account
registration are disabled. Existing review credentials continue to work.
Only build-49/rules-32 requests are routed here. Keep Play managed publishing ON
until the production database and backend have been switched together.
"""
import json
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import time
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
API = 'scrapguard-beta-api-1'
CADDY = 'scrapguard-beta-caddy-1'
STAGE = 'scrapguard-review045'
IMAGE = 'scrapguard-api:0.45.0'
WORK = Path('/opt/scrapguard-review045')

ROUTE = ('\t@review045 {\n\t\tpath /v1/*\n\t\theader X-Scrap-Build 49\n'
         '\t\theader X-Scrap-Rules 32\n\t}\n\thandle @review045 {\n'
         '\t\treverse_proxy scrapguard-review045:8080\n\t}\n')

def route_review(caddy_path, original):
    marker = '\thandle {\n\t\treverse_proxy api:8080 {'
    assert original.count(marker) == 1 and '@review045' not in original
    try:
        caddy_path.write_text(original.replace(marker, ROUTE+marker))
        run('docker', 'exec', CADDY, 'caddy', 'validate', '--config', '/etc/caddy/Caddyfile')
        # This deployment disables Caddy's admin API, so reload is unavailable.
        run('docker', 'restart', CADDY)
        for attempt in range(20):
            try:
                old = get('https://api.scrapguard.win/v1/release')
                new = get('https://api.scrapguard.win/v1/release', {'X-Scrap-Build':'49','X-Scrap-Rules':'32'})
                assert old['combatRules'] == 31 and new['combatRules'] == 32 and new['minimumBuild'] == 49
                return
            except Exception:
                if attempt == 19:
                    raise
                time.sleep(1)
    except Exception:
        caddy_path.write_text(original)
        run('docker', 'restart', CADDY)
        raise

def resume_routing():
    assert os.geteuid() == 0 and WORK.is_dir() and not (WORK/'ready.json').exists()
    live, stage, caddy = inspect(API), inspect(STAGE), inspect(CADDY)
    assert live['State']['Running'] and stage['State']['Running'] and caddy['State']['Running']
    assert live['Config']['Image'] == 'scrapguard-api:0.44.0' and stage['Config']['Image'] == IMAGE
    stage_env = dict(x.split('=', 1) for x in stage['Config']['Env'])
    assert all(stage_env.get(k) == v for k,v in {'CLIENT_LATEST_BUILD':'49','CLIENT_MIN_BUILD':'49',
        'COMMERCE_MODE':'disabled','ADS_MODE':'disabled','RTDN_ENABLED':'false','REGISTRATION_ENABLED':'false'}.items())
    stage_data = Path(next(m['Source'] for m in stage['Mounts'] if m['Destination'] == '/data'))
    live_data = Path(next(m['Source'] for m in live['Mounts'] if m['Destination'] == '/data'))
    assert stage_data == WORK/'data' and stage_data.resolve() != live_data.resolve()
    assert get('http://172.31.248.4:8080/health/ready')['status'] == 'ready'
    assert get('http://172.31.248.4:8080/v1/release')['combatRules'] == 32
    assert get('https://api.scrapguard.win/v1/release')['combatRules'] == 31
    caddy_path = Path(next(m['Source'] for m in caddy['Mounts'] if m['Destination'] == '/etc/caddy/Caddyfile'))
    original = (WORK/'Caddyfile.before').read_text()
    assert caddy_path.read_text() == original, 'Review current routing before retrying'
    backups = Path(next(m['Source'] for m in live['Mounts'] if m['Destination'] == '/backups'))
    candidates = list(backups.glob('pre045-*.db'))
    assert len(candidates) == 1 and Path(str(candidates[0])+'.keys').is_dir()
    run('docker', 'exec', API, 'dotnet', 'ScrapGuard.Server.dll', '--verify-backup', '/backups/'+candidates[0].name)
    route_review(caddy_path, original)
    private(WORK/'ready.json', json.dumps({'backup':str(candidates[0]),'build':49,'productionRules':31,'reviewRules':32}))
    print('REVIEW045_READY: legacy production unchanged; review snapshot active. Keep managed publishing enabled.')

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
    assert api['Config']['Image'] == 'scrapguard-api:0.44.0'
    assert not run('git', '-C', str(ROOT), 'status', '--porcelain', capture=True).strip(), 'Use a clean pinned source checkout'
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
    assert original.count(marker) == 1 and '@review045' not in original
    assert get('https://api.scrapguard.win/v1/release')['combatRules'] == 31
    WORK.mkdir(mode=0o700)
    private(WORK/'Caddyfile.before', original)
    private(WORK/'live-env.json', json.dumps(env))
    private(WORK/'live-container.json', json.dumps(api))
    private(WORK/'source.txt', run('git', '-C', str(ROOT), 'rev-parse', 'HEAD', capture=True))
    run('docker', 'build', '-t', IMAGE, '-f', str(ROOT/'Server/Deploy/Dockerfile'), str(ROOT))
    stamp = time.strftime('%Y%m%dT%H%M%SZ', time.gmtime())
    backup_name = 'pre045-' + stamp + '.db'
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
    env.update(CLIENT_LATEST_BUILD='49', CLIENT_MIN_BUILD='49', CLIENT_LATEST_VERSION='0.45.0',
               PLAY_UPDATE_AVAILABLE='false', COMMERCE_MODE='disabled', COMMERCE_SALES_ENABLED='false',
               ADS_MODE='disabled', RTDN_ENABLED='false', REGISTRATION_ENABLED='false', MAINTENANCE_MODE='false',
               CLIENT_UPDATE_NOTES='Christmas mailbox and Snowflower Guardian: build 49 review validation.')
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
    route_review(caddy_path, original)
    private(WORK/'ready.json', json.dumps({'backup':str(backup),'build':49,'productionRules':31,'reviewRules':32}))
    print('REVIEW045_READY: legacy production unchanged; review snapshot active. Keep managed publishing enabled.')

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--resume-routing', action='store_true')
    args = parser.parse_args()
    resume_routing() if args.resume_routing else main()
