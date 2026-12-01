from pathlib import Path
import hashlib, json, shutil, struct, subprocess, zipfile, zlib

ROOT=Path(__file__).resolve().parent.parent
DIST=ROOT/'dist'
RUNTIME=DIST/'pdf-toolbox-v1.3.2-portable-win-x86'
if RUNTIME.exists():
    if RUNTIME.is_symlink() or RUNTIME.resolve().parent != DIST.resolve():
        raise SystemExit('Unexpected release staging path')
    shutil.rmtree(RUNTIME)
RUNTIME.mkdir(parents=True,exist_ok=True)
source=ROOT/'bin/Release'
if not (source/'PDFPatcher.exe').is_file(): raise SystemExit('Run build/build.ps1 first')
for p in source.glob('*.dll'): shutil.copy2(p,RUNTIME/p.name)
shutil.copy2(source/'PDFPatcher.exe',RUNTIME/'pdf工具包.exe')
shutil.copy2(source/'PDFPatcher.exe.config',RUNTIME/'pdf工具包.exe.config')
for name in ['SMART_DIRECTORY_README.md','BOOKMARK_README.md','QUICK_START.md','SECONDARY_DEVELOPMENT.md','THIRD_PARTY_NOTICES.md','TEST_REPORT.md','UPSTREAM_README.md','授权协议.txt']:
    shutil.copy2(ROOT/name,RUNTIME/name)
for name in ['COPYING','LICENSE']:
    shutil.copy2(ROOT/'JBig2'/name,RUNTIME/('JBig2-'+name+'.txt'))
sha=lambda b:hashlib.sha256(b).hexdigest()
manifest={p.name:{'sha256':sha(p.read_bytes()),'bytes':p.stat().st_size} for p in sorted(RUNTIME.iterdir()) if p.is_file()}
(RUNTIME/'FILES.sha256.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
files=sorted(p for p in RUNTIME.iterdir() if p.is_file())
portable=DIST/'pdf-toolbox-v1.3.2-portable-win-x86.zip'
with zipfile.ZipFile(portable,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
    for p in files: archive.write(p,RUNTIME.name+'/'+p.name)
def string(value):
    encoded=value.encode('utf-8'); length=len(encoded); prefix=bytearray()
    while length>=128: prefix.append((length&127)|128);length>>=7
    prefix.append(length)
    return bytes(prefix)+encoded
payload=bytearray(string('PDFTOOLBOX1')+struct.pack('<i',len(files)))
for p in files:
    data=p.read_bytes(); comp=zlib.compressobj(9,zlib.DEFLATED,-15); packed=comp.compress(data)+comp.flush()
    payload.extend(string(p.name)+struct.pack('<i',len(data))+string(sha(data))+struct.pack('<i',len(packed))+packed)
temp=DIST/'toolbox.payload'
temp.write_bytes(payload)
exe=DIST/'pdf-toolbox-v1.3.2-win-x86.exe'
csc=ROOT/'packages/Microsoft.Net.Compilers.Toolset.4.8.0/tasks/net472/csc.exe'
command=[str(csc),'/nologo','/target:winexe','/platform:x86','/optimize+',
         '/reference:System.Windows.Forms.dll','/out:'+str(exe),'/win32icon:'+str(ROOT/'App/PDFPatcher.ico'),
         '/resource:'+str(temp)+',toolbox.payload',str(ROOT/'build/Standalone.cs')]
r=subprocess.run(command,capture_output=True)
(DIST/'package-build.json').write_text(json.dumps({'command':command,'stdout':r.stdout.decode('utf-8',errors='replace'),'stderr':r.stderr.decode('utf-8',errors='replace'),'exit_status':r.returncode},ensure_ascii=False,indent=2),encoding='utf-8')
if r.returncode: raise SystemExit(r.stdout.decode('utf-8',errors='replace')+r.stderr.decode('utf-8',errors='replace'))
(DIST/'SHA256SUMS.txt').write_text(''.join(sha(p.read_bytes())+'  '+p.name+'\n' for p in [exe,portable]),encoding='utf-8')
print(json.dumps({'exe':str(exe),'portable':str(portable),'runtime_files':len(files),'payload_sha256':sha(payload)},ensure_ascii=False,indent=2))
