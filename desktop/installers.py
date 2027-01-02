"""Build installable artifacts. Only the public key is used in CI."""
from pathlib import Path
import tempfile, os, platform, subprocess, sys, shutil, json
from subprocess import run
os.chdir(Path(__file__).parent)
dest=Path("target/installers")
# Keep prior build outputs outside the artifact upload path.
if dest.exists():
 assert not dest.is_symlink() and dest.resolve().parent==Path('target').resolve()
 dest.rename(Path(tempfile.mkdtemp(dir=dest.parent))/'previous-installers')
dest.mkdir(parents=True)
os.environ["SA_UPDATE_KEY"]=Path("update.pub").read_text().strip()
assert os.environ["SA_UPDATE_KEY"]==json.loads(Path("tauri.conf.json").read_text())["plugins"]["updater"]["pubkey"]
mac=sys.platform=='darwin'
win=sys.platform=='win32'
lib="libsteam_api.dylib" if mac else "steam_api64.dll" if win else "libsteam_api.so"
exe="squad-armoury-manager"+(".exe" if win else "")
cmd=['cargo','build','--locked','--release','--features','custom-protocol','--message-format=json-render-diagnostics','-j','2']
with subprocess.Popen(cmd,stdout=subprocess.PIPE,text=True,encoding="utf8") as proc:
 for line in proc.stdout:
  msg=json.loads(line)
  if msg.get("reason")=="compiler-message":print(msg["message"]["rendered"],flush=True)
  if msg.get("reason")=="build-script-executed" and 'steamworks-sys' in msg["package_id"]:
   runtime=Path(msg['out_dir'])/lib
if proc.returncode:sys.exit(proc.returncode)
def call(*args,**kwargs):run(args,check=True,**kwargs)
root=Path('target/release').resolve()
shutil.copy2(runtime,root/lib)
call(str(root/exe),'--self-check',cwd=root,timeout=45)
bundles=Path('target/release/bundle')
if bundles.exists():
 assert not bundles.is_symlink() and bundles.resolve().parent==root
 bundles.rename(Path(tempfile.mkdtemp(dir=root))/'previous-bundle')
bundle={"targets":["app" if mac else "nsis" if win else "appimage"]}
if mac:bundle['macOS']={'frameworks':[(root/lib).as_posix()],'signingIdentity':'-'}
elif win:bundle['resources']={(root/lib).as_posix():lib}
else:bundle["linux"]={"appimage":{"files":{"usr/lib/"+lib:(root/lib).as_posix()}}}
Path("target/install.json").write_text(json.dumps({"bundle":bundle}))
call("npx.cmd" if win else "npx","--yes","@tauri-apps/cli@2.13.1","bundle","--config",str(Path("target/install.json").resolve()),"--ci")
if mac:
 app,=(bundles/'macos').glob("*.app")
 arch=platform.machine()
 prefix="Manager-macOS-"+arch
 binary=app/"Contents/MacOS"/exe
 assert (app/"Contents/Frameworks"/lib).is_file()
 call("install_name_tool","-change","@loader_path/"+lib,"@rpath/"+lib,binary)
 call("otool","-L",binary)
 call("codesign","--force","--sign","-",app/"Contents/Frameworks"/lib)
 call("codesign","--force","--sign","-",app)
 call("codesign","--verify","--deep","--strict",app)
 call("lipo",app/"Contents/MacOS"/exe,"-verify_arch",arch)
 call(app.resolve()/"Contents/MacOS"/exe,"--self-check",timeout=40)
 call(app.resolve()/"Contents/MacOS"/exe,"--ui-check",timeout=60)
 call("tar","czf",(dest/(prefix+".app.tar.gz")).resolve(),"-C",app.parent,app.name)
 disk=tempfile.TemporaryDirectory(prefix='manager-dmg-')
 folder=Path(disk.name)
 call("ditto",app,folder/app.name)
 (folder/"Applications").symlink_to("/Applications")
 call("hdiutil","create","-volname","Squad Armoury Manager","-srcfolder",folder,"-format","UDZO",dest/(prefix+".dmg"))
 call("hdiutil","verify",dest/(prefix+".dmg"))
 disk.cleanup()
elif win:
 installer,=(bundles/"nsis").glob("*.exe")
 shutil.copy2(installer,dest/"Manager-Windows-x64-setup.exe")
else:
 image,=(bundles/"appimage").glob("*.AppImage")
 scratch=tempfile.TemporaryDirectory(prefix="manager-check-")
 call(str(image.resolve()),"--appimage-extract",cwd=scratch.name,stdout=subprocess.DEVNULL)
 appdir=Path(scratch.name)/"squashfs-root"
 assert list(appdir.rglob(lib))
 call(str(appdir.resolve()/"AppRun"),"--self-check",timeout=40)
 shutil.copy2(image,dest/"Manager-Linux-x64.AppImage")
