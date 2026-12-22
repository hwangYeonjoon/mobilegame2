#!/usr/bin/env python3
"""Run a built macOS preview with an isolated local QA profile and bounded time."""
import argparse
from pathlib import Path
import plistlib
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('suite',choices=['winter','winterCloud','navigation','assault','battleClarity'])
parser.add_argument('--output',required=True)
args=parser.parse_args()
output=(ROOT/args.output).resolve();output.mkdir(parents=True,exist_ok=True)
bundle=ROOT/'Builds/macOS/ScrapGuard.app'
with (bundle/'Contents/Info.plist').open('rb') as f:exe=plistlib.load(f)['CFBundleExecutable']
command=[str(bundle/'Contents/MacOS'/exe),'-smoke','-'+args.suite+'Smoke','-profilePath',str(output/'profile.json'),'-smokeOutput',str(output),'-logFile',str(output/'player.log')]
if args.suite=='winterCloud':command+=['-winterEndpoint','http://127.0.0.1:5195']
with (output/'stdout.log').open('w') as log:
    process=subprocess.Popen(command,cwd=ROOT,stdout=log,stderr=subprocess.STDOUT)
    try:code=process.wait(timeout=240)
    except subprocess.TimeoutExpired:
        process.terminate()
        try:process.wait(timeout=10)
        except subprocess.TimeoutExpired:process.kill();process.wait()
        raise SystemExit('UI smoke exceeded four minutes; see '+str(output/'player.log'))
report=output/'report.txt'
if report.exists():print(report.read_text())
else:print('No completed smoke report; see '+str(output/'player.log'));code=code or 1
sys.exit(code)
