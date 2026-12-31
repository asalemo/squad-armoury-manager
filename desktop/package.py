"""Build a portable archive using the library emitted for this exact Cargo target."""
import argparse, hashlib, json, os, platform, shutil, subprocess, sys, tempfile, zipfile
from pathlib import Path
os.chdir(Path(__file__).resolve().parent)
parser=argparse.ArgumentParser()
parser.add_argument('--debug',action='store_true')
parser.add_argument('--offline',action='store_true')
parser.add_argument('--bundle',action='store_true')
args=parser.parse_args()
target={'win32':'windows','darwin':'macos','linux':'linux'}[sys.platform]
lib={'windows':'steam_api64.dll','macos':'libsteam_api.dylib','linux':'libsteam_api.so'}[target]
cmd=['cargo','build','--locked','--features','custom-protocol','--message-format=json-render-diagnostics','-j','2']
if not args.debug:cmd+=['--release']
if args.offline:cmd+=['--offline']
def build():
    binary=runtime=None
    with subprocess.Popen(cmd,stdout=subprocess.PIPE,text=True,encoding='utf8') as process:
        for line in process.stdout:
            m=json.loads(line)
            if m['reason']=='build-script-executed' and 'steamworks-sys' in m['package_id']:
                runtime=Path(m['out_dir'])/lib
            if m['reason']=='compiler-artifact' and m.get('executable') and m['target']['name']=='squad-armoury-manager':
                binary=Path(m['executable'])
    if process.returncode or not binary or not runtime or not runtime.is_file():sys.exit('Build or Steam runtime missing')
    return binary,runtime
# The portable archive cannot be replaced by an installer.
public_key = os.environ.pop('SA_UPDATE_KEY', '').strip()
binary,runtime=build()
folder=Path('target')/'distribution'
folder.mkdir(exist_ok=True,parents=True)
version=json.loads(Path('tauri.conf.json').read_text())['version']
name=f'Squad-Armoury-Manager-{version}-{target}-{platform.machine()}'+('-dev' if args.debug else '')
with tempfile.TemporaryDirectory(dir=folder) as temp:
    root=Path(temp).resolve()
    for f in [binary,runtime,Path('README.md')]:
        shutil.copy2(f,root/f.name)
    if target=='macos':
        for item in (root/binary.name,root/lib):
            subprocess.run(['lipo',str(item),'-verify_arch',platform.machine()],check=True)
        subprocess.run(['codesign','--force','--sign','-',str(root/lib)],check=True)
        subprocess.run(['codesign','--force','--sign','-',str(root/binary.name)],check=True)
        for item in (root/binary.name,root/lib):
            subprocess.run(['codesign','--verify','--strict',str(item)],check=True)
    subprocess.run([str(root/binary.name),'--self-check'],cwd=root,check=True,timeout=35)
    archive=folder/(name+'.zip')
    with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
        for f in [binary,runtime,Path('README.md')]:z.write(root/f.name,f.name)
    with zipfile.ZipFile(archive) as z:
        assert not z.testzip()
    print(archive,hashlib.sha256(archive.read_bytes()).hexdigest())
if args.bundle:
    assert not args.debug
    dest=Path('target')/'native'/lib
    dest.parent.mkdir(exist_ok=True)
    shutil.copy2(runtime,dest)
    bundle={'targets':{'windows':['nsis'],'linux':['deb','appimage'],'macos':['app','dmg']}[target]}
    if target=='macos':bundle['macOS']={'frameworks':[dest.as_posix()]}
    elif target=='windows':bundle['resources']={dest.as_posix():lib}
    else:bundle['linux']={'deb':{'files':{'/usr/lib/'+lib:dest.as_posix()}},'appimage':{'files':{'usr/lib/'+lib:dest.as_posix()}}}
    if public_key:
        os.environ['SA_UPDATE_KEY'] = public_key
        assert os.environ.get('TAURI_SIGNING_PRIVATE_KEY')
        bundle['createUpdaterArtifacts']=True
    subprocess.run(['cargo','tauri','build','--config',json.dumps({'bundle':bundle}),'--ci'],check=True)
