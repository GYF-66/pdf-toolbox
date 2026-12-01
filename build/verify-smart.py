"""Verify one-click bookmarks against a built or extracted Windows runtime."""
from pathlib import Path
import argparse
import datetime
import hashlib
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parent.parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--input', type=Path, required=True)
parser.add_argument('--binary-dir', type=Path, default=ROOT/'bin/Release')
parser.add_argument('--output', type=Path, default=ROOT/'test-results'/('smart-'+datetime.datetime.now().strftime('%Y%m%d-%H%M%S')))
parser.add_argument('--ui-text', type=Path, help='Optional three-heading text fixture for the UI regression')
parser.add_argument('--ui-blank', type=Path, help='Optional blank scan fixture; use together with --ui-text')
args = parser.parse_args()
if bool(args.ui_text) != bool(args.ui_blank):
    parser.error('Supply both --ui-text and --ui-blank for UI checks.')
binary, output = args.binary_dir.resolve(), args.output.resolve()
inputs = [args.input.resolve()]
if args.ui_text:
    inputs += [args.ui_text.resolve(), args.ui_blank.resolve()]
if not all(p.is_file() for p in inputs):
    parser.error('Every input must be an existing PDF.')
if output.exists() and any(output.iterdir()):
    parser.error('Use a new --output directory to preserve previous results.')
compiler = ROOT/'packages/Microsoft.Net.Compilers.Toolset.4.8.0/tasks/net472/csc.exe'
if not compiler.is_file():
    parser.error('Run build/build.ps1 first to restore the compiler.')
output.mkdir(parents=True, exist_ok=True)
records = []

def run(command, cwd, label, timeout=None):
    try:
        result = subprocess.run([str(x) for x in command], cwd=str(cwd), capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired as error:
        result = subprocess.CompletedProcess(command, 124, error.stdout or b'',
            (error.stderr or b'')+b'\nHarness timeout; child process terminated.\n')
    for stream in ('stdout', 'stderr'):
        (output/(label+'-'+stream+'.bin')).write_bytes(getattr(result, stream))
    return {'command': [str(x) for x in command], 'cwd': str(cwd),
            'stdout': result.stdout.decode('utf-8-sig', errors='replace'),
            'stderr': result.stderr.decode('utf-8-sig', errors='replace'),
            'exit_status': result.returncode}

for name, extra in [('SmartDirectorySmoke', [inputs[0]])] + (
        [('SmartDirectoryUiSmoke', inputs[1:]), ('SmartColorDirectorySmoke', [])] if args.ui_text else []):
    harness = binary/(name+'.exe')
    record = {'harness': name, 'inputs': {
        str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in extra}}
    record['compile'] = run([compiler, '/nologo', '/target:exe', '/platform:x86',
        '/out:'+str(harness), '/reference:'+str(binary/'itextsharp.dll'),
        '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll',
        '/reference:System.Core.dll', ROOT/'build/tests'/(name+'.cs')], ROOT, name+'-compile')
    if record['compile']['exit_status'] == 0:
        destination = output/name
        destination.mkdir()
        record['execution'] = run([harness, destination, *extra], binary, name,
            timeout=120 if name=='SmartDirectoryUiSmoke' else None)
        print(record['execution']['stdout'], end='')
        print(record['execution']['stderr'], file=sys.stderr, end='')
    records.append(record)
    (output/'results.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf-8')
    if record.get('execution', record['compile'])['exit_status']:
        raise SystemExit(1)
print('Verified results: '+str(output/'results.json'))
