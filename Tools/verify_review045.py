#!/usr/bin/env python3
"""Verify Christmas mail through HTTPS against the isolated build-49 snapshot.

Retains one disposable QA fixture for audit. No production writes or credential
output. Direct fixture setup is permitted only for the known snapshot database.
"""
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import secrets
import sqlite3
import urllib.request
import urllib.error
import uuid


def main():
    work = Path('/opt/scrapguard-review045')
    assert os.geteuid() == 0 and json.loads((work/'ready.json').read_text())['build'] == 49
    live = json.loads((work/'live-container.json').read_text())
    live_db = Path(next(m['Source'] for m in live['Mounts'] if m['Destination'] == '/data'))/'scrapguard.db'
    stage_db = work/'data/scrapguard.db'
    assert stage_db.resolve() != live_db.resolve() and stage_db.is_file()
    token = secrets.token_urlsafe(32)
    hashed = hashlib.sha256(token.encode()).hexdigest().upper()
    blueprint = 'robot_snowflower_blueprint'
    mail = 'winter-2026-snowflower'
    with sqlite3.connect(stage_db) as db:
        state = json.loads(db.execute('SELECT state FROM accounts LIMIT 1').fetchone()[0])
        state.update(testProgress=True, activeRun='', activeStage=0, activeMode='', activeWeek='', gold=1000, parts=10)
        state['ownedCosmetics'] = [x for x in state.get('ownedCosmetics', []) if x != blueprint]
        db.execute('INSERT INTO accounts(id,token_hash,state,revision,created) VALUES(?,?,?,0,?)',
                   (uuid.uuid4().hex[:12].upper(), hashed, json.dumps(state), datetime.now(timezone.utc).isoformat()))
    headers = {'Authorization': 'Bearer '+token, 'X-Scrap-Build': '49', 'X-Scrap-Rules': '32', 'Content-Type': 'application/json'}

    def request(path, body=None, custom=None):
        req = urllib.request.Request('https://api.scrapguard.win'+path,
                data=None if body is None else json.dumps(body).encode(), headers=headers if custom is None else custom)
        try:
            with urllib.request.urlopen(req, timeout=20) as response:
                return response.status, json.load(response)
        except urllib.error.HTTPError as error:
            return error.code, json.load(error)

    status, before = request('/v1/bootstrap')
    assert status == 200 and blueprint not in before['state']['ownedCosmetics']
    gift = next(m for m in before['mailbox']['mails'] if m['id'] == mail)
    assert gift['claimable'] and gift['robot'] == 11 and before['mailbox']['notices']
    command = {'requestId': uuid.uuid4().hex, 'revision': before['revision'], 'type': 'mail_claim', 'id': mail, 'rulesVersion': 32}
    status, first = request('/v1/commands', command)
    assert status == 200 and first['success'] and blueprint in first['state']['ownedCosmetics']
    assert first['state']['gold']-before['state']['gold'] == 500 and first['state']['parts']-before['state']['parts'] == 5
    status, retry = request('/v1/commands', command)
    assert status == 200 and retry['success'] and retry['revision'] == first['revision']
    for target in [mail, 'all']:
        status, duplicate = request('/v1/commands', {**command, 'requestId': uuid.uuid4().hex, 'revision': first['revision'], 'id': target})
        assert status == 400 and not duplicate['success']
    status, after = request('/v1/bootstrap')
    assert status == 200 and after['state']['gold'] == first['state']['gold'] and after['state']['parts'] == first['state']['parts']
    gift = next(m for m in after['mailbox']['mails'] if m['id'] == mail)
    assert gift['claimedAt'] and not gift['claimable'] and blueprint in after['state']['ownedCosmetics']
    status, legacy = request('/v1/release', custom={'X-Scrap-Build': '48', 'X-Scrap-Rules': '31'})
    assert status == 200 and legacy['combatRules'] == 31 and legacy['minimumBuild'] == 48
    with sqlite3.connect('file:'+str(live_db)+'?mode=ro', uri=True) as db:
        assert db.execute('SELECT COUNT(*) FROM accounts WHERE token_hash=?', (hashed,)).fetchone()[0] == 0
    report = {'result': 'PASS', 'build': 49, 'transport': 'public HTTPS', 'environment': 'isolated review snapshot',
              'snowflowerUnlocked': True, 'goldGranted': 500, 'partsGranted': 5, 'receiptPersisted': True,
              'requestRetryIdempotent': True, 'individualAndClaimAllDuplicateBlocked': True,
              'legacyRules': 31, 'productionAccountCreated': False}
    (work/'verification.json').write_text(json.dumps(report, indent=2)+'\n')
    print(json.dumps(report))


if __name__ == '__main__':
    main()
