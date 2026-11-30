"""Run reproducible x86 smoke checks against a built or extracted runtime."""
from pathlib import Path
import argparse
import datetime
import hashlib
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parent.parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--binary-dir', type=Path, default=ROOT/'bin/Release')
parser.add_argument('--output', type=Path, default=ROOT/'test-results'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S'))
parser.add_argument('--harness', choices=['all', 'UiSmoke', 'FunctionalSmoke'], default='all')
args = parser.parse_args()
binary = args.binary_dir.resolve()
output = args.output.resolve()
if output.exists() and any(output.iterdir()):
    parser.error('Use a new --output directory to avoid overwriting fixture results.')
output.mkdir(parents=True, exist_ok=True)
fixture = ROOT/'build/tests/input.pdf'
compiler = ROOT/'packages/Microsoft.Net.Compilers.Toolset.4.8.0/tasks/net472/csc.exe'
if not compiler.is_file():
    parser.error('Run build/build.ps1 first to restore the pinned compiler.')
records = []

def run(command, cwd, timeout=100):
    result = subprocess.run(command, cwd=cwd, capture_output=True, timeout=timeout)
    return {'command': [str(x) for x in command], 'cwd': str(cwd),
            'stdout': result.stdout.decode('utf-8-sig', errors='replace'),
            'stderr': result.stderr.decode('utf-8-sig', errors='replace'),
            'exit_status': result.returncode}

for name in (['UiSmoke', 'FunctionalSmoke'] if args.harness == 'all' else [args.harness]):
    harness = binary/(name+'.exe')
    record = {'harness': name, 'fixture_sha256': hashlib.sha256(fixture.read_bytes()).hexdigest()}
    record['compile'] = run([str(compiler), '/nologo', '/target:exe', '/platform:x86',
        '/out:'+str(harness), '/reference:'+str(binary/'itextsharp.dll'),
        '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
        '/reference:System.Core.dll', str(ROOT/'build/tests'/(name+'.cs'))], ROOT)
    if record['compile']['exit_status'] == 0:
        (output/name).mkdir()
        record['execution'] = run([str(harness), str(output/name), str(fixture)], binary)
        print(record['execution']['stdout'], end='')
        print(record['execution']['stderr'], file=sys.stderr, end='')
    records.append(record)
    (output/'results.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf-8')
    if record.get('execution', record['compile'])['exit_status']:
        raise SystemExit(1)
print('Verified results: '+str(output/'results.json'))
