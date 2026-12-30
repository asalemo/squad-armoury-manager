use super::*;
#[cfg(windows)]
use std::os::windows::process::CommandExt;
pub fn slash(p: &Path) -> String {
    p.to_string_lossy()
        .replace('\\', "/")
        .trim_end_matches('/')
        .to_owned()
}
pub fn key(p: &str) -> String {
    let s = slash(Path::new(p));
    if cfg!(windows) {
        s.to_lowercase()
    } else {
        s
    }
}
pub fn detect() -> Result<Value> {
    let home = dirs::home_dir().context("path")?;
    let mut options = vec![
        home.join(".steam/steam"),
        home.join(".steam/root"),
        home.join("snap/steam/common/.local/share/Steam"),
        home.join(".local/share/Steam"),
        home.join("Library/Application Support/Steam"),
        home.join(".var/app/com.valvesoftware.Steam/.local/share/Steam"),
    ];
    #[cfg(windows)]
    {
        if let Ok(o) = std::process::Command::new("reg.exe")
            .creation_flags(0x08000000)
            .args(["query", r"HKCU\Software\Valve\Steam", "/v", "SteamPath"])
            .output()
        {
            if let Some((_, p)) = String::from_utf8_lossy(&o.stdout).split_once("REG_SZ") {
                options.push(p.trim().into())
            }
        }
        if let Some(p) = std::env::var_os("ProgramFiles(x86)") {
            options.push(PathBuf::from(p).join("Steam"))
        }
    }
    let re = regex::Regex::new(r#"(?i)"path"\s+"([^"]+)""#)?;
    for base in options.clone() {
        if let Ok(s) = fs::read_to_string(base.join("steamapps/libraryfolders.vdf")) {
            for m in re.captures_iter(&s) {
                options.push(m[1].replace("\\\\", "\\").into())
            }
        }
    }
    let mut configs = vec![
        home.join("Documents"),
        home.join(".config"),
        home.join("Library/Application Support"),
        home.join("snap/steam/common/.config"),
        home.join(".var/app/com.valvesoftware.Steam/config"),
    ];
    configs.extend(dirs::config_dir());
    configs.extend(dirs::document_dir());
    configs.extend(dirs::data_dir());
    let mut roots = BTreeSet::new();
    for base in options {
        let p = base.join("steamapps");
        configs.push(p.join("compatdata/489630/pfx/drive_c/users/steamuser/Documents"));
        let d = p.join("workshop/content/489630");
        if d.is_dir() {
            roots.insert(real(&d));
        }
    }
    let configs: BTreeSet<_> = configs
        .iter()
        .map(|p| p.join("Proxy Studios/Gladius/Configuration/Gladius.xml"))
        .filter(|p| p.is_file())
        .map(|p| real(&p))
        .collect();
    Ok(json!({"configs":configs,"roots":roots}))
}
pub fn real(p: &Path) -> String {
    let s = slash(&p.canonicalize().unwrap_or_else(|_| p.into()));
    s.trim_start_matches("//?/").into()
}
type Fields = BTreeMap<String, String>;
pub fn vdf(s: &str) -> Result<Fields> {
    let re = regex::Regex::new(r#"(?m)//[^\n]*|"((?:\\.|[^"\\])*)"|[{}]"#)?;
    let mut stack: Vec<String> = vec![];
    let mut key = None;
    let mut out = Fields::new();
    let mut end = 0;
    for cap in re.captures_iter(s) {
        let m = cap.get(0).unwrap();
        ensure!(
            s[end..m.start()]
                .trim_matches([' ', '\n', '\r', '\t', '\u{feff}'])
                .is_empty(),
            "acf"
        );
        end = m.end();
        match m.as_str() {
            "{" => stack.push(key.take().context("acf")?),
            "}" => {
                ensure!(key.is_none() && stack.pop().is_some(), "acf")
            }
            t if t.starts_with("//") => {}
            _ => {
                if let Some(k) = key.take() {
                    let path = format!("{}/{}", stack.join("/"), k);
                    ensure!(out.insert(path, cap[1].into()).is_none(), "acf");
                } else {
                    key = Some(cap[1].into())
                }
            }
        }
    }
    ensure!(
        s[end..].trim().is_empty()
            && key.is_none()
            && stack.is_empty()
            && out.get("AppWorkshop/appid").is_some_and(|s| s == "489630"),
        "acf"
    );
    Ok(out)
}
pub fn version(m: &Item, a: &Fields) -> (String, u64, &'static str) {
    let get = |section: &str, key: &str| {
        a.get(&format!("AppWorkshop/{section}/{}/{key}", m.id))
            .and_then(|v| v.parse::<u64>().ok())
            .unwrap_or_default()
    };
    let t = get("WorkshopItemsInstalled", "timeupdated");
    let id = get("WorkshopItemsInstalled", "manifest");
    let latest = |k: &str| {
        let v = get("WorkshopItemDetails", &format!("latest_{k}"));
        if v == 0 {
            get("WorkshopItemDetails", k)
        } else {
            v
        }
    };
    let last = latest("timeupdated");
    let remote = latest("manifest");
    let issue = if [t, id, last, remote].contains(&0) || last < t {
        "acf"
    } else if t < m.date || last > t {
        "old"
    } else if id != remote || t == m.date && m.manifest != "-" && id.to_string() != m.manifest {
        "mismatch"
    } else if t > m.date {
        "newer"
    } else {
        "ok"
    };
    (id.to_string(), t, issue)
}
pub fn logs(cfg: &Path) -> Result<Vec<String>> {
    config::validate(cfg)?;
    let d = cfg.parent().unwrap().parent().unwrap().join("Logs");
    let mut out = vec![];
    let mut paths = vec![];
    for f in fs::read_dir(d)? {
        let f = f?;
        if f.file_type()?.is_file() && f.path().extension().is_some_and(|e| e == "log") {
            paths.push((f.metadata()?.modified()?, f.path()))
        }
    }
    paths.sort();
    let re=regex::Regex::new("(?i)error|assertion|failed|warning|does not exist|desync|exception|missing|duplicate|out of sync")?;
    let redact = regex::Regex::new(
        r"(?i)(?:[A-Z]:[\\/]|/)(?:users|home)[\\/][^\\/]+|\b\d{17}\b|\b(?:\d{1,3}\.){3}\d{1,3}\b",
    )?;
    for (_, p) in paths.into_iter().rev().take(4) {
        use std::io::{Seek, SeekFrom};
        let mut f = fs::File::open(p)?;
        f.seek(SeekFrom::Start(
            f.metadata()?.len().saturating_sub(1024 * 1024),
        ))?;
        let mut b = vec![];
        f.take(1024 * 1024).read_to_end(&mut b)?;
        for l in String::from_utf8_lossy(&b)
            .lines()
            .rev()
            .filter(|l| re.is_match(l))
            .take(50)
        {
            out.push(redact.replace_all(l, "…").chars().take(420).collect())
        }
    }
    Ok(out)
}
