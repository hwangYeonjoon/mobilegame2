#!/usr/bin/env python3
"""Exercise HTTPS coupon redemption on the isolated release-044 snapshot only.

Creates one disposable test fixture in that snapshot. Does not print credentials
or mutate the production database. Retains the fixture for audit/replay evidence.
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
    work = Path('/opt/scrapguard-review044')
    assert os.geteuid() == 0 and json.loads((work/'ready.json').read_text())['build'] == 48
    live = json.loads((work/'live-container.json').read_text())
    live_db = Path(next(m['Source'] for m in live['Mounts'] if m['Destination']=='/data'))/'scrapguard.db'
    stage_db = work/'data/scrapguard.db'
    assert stage_db.resolve() != live_db.resolve() and stage_db.is_file()
    token = secrets.token_urlsafe(32)
    hashed = hashlib.sha256(token.encode()).hexdigest().upper()
    with sqlite3.connect(stage_db) as db:
        state = json.loads(db.execute('SELECT state FROM accounts LIMIT 1').fetchone()[0])
        state.update(testProgress=True, activeRun='', activeStage=0, activeMode='', activeWeek='', gold=1000, parts=10, selectedHero=0)
        for hero in state['heroes']:
            if hero['id'] == 5:
                hero['unlocked'] = False
        db.execute('INSERT INTO accounts(id,token_hash,state,revision,created) VALUES(?,?,?,0,?)',
                   (uuid.uuid4().hex[:12].upper(),hashed,json.dumps(state),datetime.now(timezone.utc).isoformat()))
    headers = {'Authorization':'Bearer '+token,'X-Scrap-Build':'48','X-Scrap-Rules':'31','Content-Type':'application/json'}
    def request(path, body=None, custom=None):
        req = urllib.request.Request('https://api.scrapguard.win'+path,
                data=None if body is None else json.dumps(body).encode(), headers=headers if custom is None else custom)
        try:
            with urllib.request.urlopen(req, timeout=20) as response:
                return response.status,json.load(response)
        except urllib.error.HTTPError as error:
            return error.code,json.load(error)
    status, before = request('/v1/bootstrap')
    assert status == 200 and len(before['state']['heroes']) == 6 and not before['state']['heroes'][5]['unlocked']
    command = {'requestId':uuid.uuid4().hex,'revision':before['revision'],'type':'coupon_redeem','value':'SGYT','rulesVersion':31}
    status, first = request('/v1/commands',command)
    assert status == 200 and first['success'] and first['state']['heroes'][5]['unlocked']
    assert first['state']['gold']-before['state']['gold'] == 500 and first['state']['parts']-before['state']['parts'] == 5
    status, retry = request('/v1/commands',command)
    assert status == 200 and retry['success'] and retry['revision'] == first['revision']
    status, duplicate = request('/v1/commands',{**command,'requestId':uuid.uuid4().hex,'revision':first['revision'],'value':'SGTT'})
    assert status == 400 and not duplicate['success']
    status, selected = request('/v1/commands',{'requestId':uuid.uuid4().hex,'revision':first['revision'],'type':'hero_select','hero':5,'rulesVersion':31})
    assert status == 200 and selected['success'] and selected['state']['selectedHero'] == 5
    status, after = request('/v1/bootstrap')
    assert status == 200 and after['state']['gold'] == first['state']['gold'] and after['state']['parts'] == first['state']['parts']
    status, legacy = request('/v1/release',custom={'X-Scrap-Build':'47','X-Scrap-Rules':'30'})
    assert status == 200 and legacy['combatRules'] == 30 and legacy['minimumBuild'] <= 47
    with sqlite3.connect('file:'+str(live_db)+'?mode=ro',uri=True) as db:
        assert db.execute('SELECT COUNT(*) FROM accounts WHERE token_hash=?',(hashed,)).fetchone()[0] == 0
    report = {'result':'PASS','build':48,'transport':'public HTTPS','environment':'isolated review snapshot',
              'rivetUnlocked':True,'rivetSelected':True,'goldGranted':500,'partsGranted':5,
              'requestRetryIdempotent':True,'crossChannelDuplicateBlocked':True,'legacyRules':30,'productionAccountCreated':False}
    (work/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
    print(json.dumps(report))

if __name__ == '__main__':
    main()
