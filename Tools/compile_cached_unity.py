#!/usr/bin/env python3
"""Compile current C# against an existing Unity import cache. Does NOT run Unity or build a player."""
import argparse
from pathlib import Path
import re
import subprocess

ROOT=Path(__file__).resolve().parents[1]
UNITY=Path('/Applications/Unity/Hub/Editor/6000.3.7f1/Unity.app/Contents/Resources/Scripting')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output',default='TestResults/cached-compile')
    args=parser.parse_args()
    out=(ROOT/args.output).resolve();out.mkdir(parents=True,exist_ok=True)
    assemblies={'Core':'Assets/Game/Core','Runtime':'Assets/Game/Runtime','Editor':'Assets/Editor','Tests':'Assets/Tests/EditMode'}
    for name,source in assemblies.items():
        choices=list((ROOT/'Library/Bee/artifacts').glob(f'*.dag/ScrapGuard.{name}.rsp'))
        if not choices:raise SystemExit('Missing Unity import cache for '+name)
        template=max(choices,key=lambda p:p.stat().st_mtime)
        lines=[]
        for line in template.read_text().splitlines():
            if re.match(r'^"?Assets/.+\.cs"?$',line):continue
            if line.startswith('-out:'):line=f'-out:"{out}/ScrapGuard.{name}.dll"'
            if line.startswith('-refout:'):line=f'-refout:"{out}/ScrapGuard.{name}.ref.dll"'
            if line.startswith('-r:'):
                for dependency in assemblies:
                    if (out/f'ScrapGuard.{dependency}.ref.dll').exists():
                        line=re.sub(r'Library/Bee/artifacts/[^"\n]*/ScrapGuard\.'+dependency+r'(?:\.ref)?\.dll',str(out/f'ScrapGuard.{dependency}.ref.dll'),line)
            lines.append(line)
        lines.extend('"'+str(p.relative_to(ROOT))+'"' for p in sorted((ROOT/source).glob('*.cs')))
        response=out/f'{name}.rsp';response.write_text('\n'.join(lines)+'\n')
        result=subprocess.run([str(UNITY/'NetCoreRuntime/dotnet'),str(UNITY/'DotNetSdkRoslyn/csc.dll'),'@'+str(response)],cwd=ROOT,text=True,capture_output=True)
        (out/f'{name}.log').write_text(result.stdout+result.stderr)
        print(f'{name}: '+('PASS' if result.returncode==0 else 'FAIL'))
        if result.returncode:print(result.stdout+result.stderr);return result.returncode
    print('Cached-reference C# compile only; player runtime, asset import and device QA remain required.')
    return 0

if __name__=='__main__':raise SystemExit(main())
