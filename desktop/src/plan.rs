use super::*;
use detect::{key, real, slash};
#[derive(Deserialize, Default, Clone)]
#[serde(default)]
pub struct Input {
    pub config: PathBuf,
    pub roots: Vec<PathBuf>,
    pub ids: Vec<String>,
    pub deep: bool,
    pub token: String,
    pub backup: String,
    pub request: Vec<String>,
}
#[derive(Serialize)]
pub struct Row {
    pub id: String,
    pub title: String,
    pub current: usize,
    pub status: String,
    pub detail: String,
    pub manifest: String,
    pub date: u64,
}
#[derive(Serialize)]
pub struct Plan {
    pub rows: Vec<Row>,
    pub extras: Vec<String>,
    pub disable: Vec<String>,
    pub conflicts: Vec<(String, Vec<String>)>,
    pub ready: bool,
    pub signature: String,
    pub token: String,
    pub changed: bool,
    pub backups: Vec<String>,
    #[serde(skip)]
    pub old: String,
    #[serde(skip)]
    pub new: String,
}
fn inspect(
    path: &Path,
    m: &Item,
    deep: bool,
    owners: &mut BTreeMap<String, Vec<String>>,
    name: &str,
    mut report: impl FnMut(usize, usize),
) -> Result<String> {
    let data = path.join("Data");
    ensure!(data.is_dir(), "missing");
    let mut found = BTreeMap::new();
    let mut nonempty = false;
    for file in walkdir::WalkDir::new(&data).follow_links(false) {
        let f = file?;
        ensure!(!f.path_is_symlink(), "link");
        if !f.file_type().is_file() {
            continue;
        }
        let rel = slash(f.path().strip_prefix(&data)?);
        if deep && !rel.ends_with(".ext") && !rel.ends_with(".patch") {
            owners
                .entry(rel.to_lowercase())
                .or_default()
                .push(name.into())
        }
        let size = f.metadata()?.len();
        nonempty |= size > 0;
        if !m.files.is_empty() && size == 0 {
            return Ok(rel);
        }
        found.insert(rel, f.into_path());
        report(found.len(), 0);
    }
    ensure!(nonempty, "missing");
    let total = m.files.values().filter(|v| deep || v.1).count();
    let mut done = 0;
    report(done, total);
    for (file, (sum, quick)) in &m.files {
        let Some(f) = found.remove(file) else {
            return Ok(file.clone());
        };
        if deep || *quick {
            let mut h = Sha256::new();
            std::io::copy(&mut fs::File::open(f)?, &mut h)?;
            done += 1;
            report(done, total);
            if format!("{:x}", h.finalize()) != *sum {
                return Ok(file.clone());
            }
        }
    }
    if deep && !m.files.is_empty() {
        return Ok(found.into_keys().next().unwrap_or_default());
    }
    Ok(String::new())
}
#[cfg(test)]
pub fn scan(input: &Input, all: &[Item]) -> Result<Plan> {
    scan_progress(input, all, |_| {})
}
pub fn scan_progress(input: &Input, all: &[Item], mut send: impl FnMut(Value)) -> Result<Plan> {
    let cfg = config::validate(&input.config)?;
    let selected = catalog::select(all, &input.ids)?;
    let mut roots = BTreeSet::new();
    for r in &input.roots {
        ensure!(
            r.is_absolute() && r.ends_with("workshop/content/489630"),
            "path"
        );
        if r.is_dir() {
            roots.insert(real(r));
        }
    }
    let [installed, off] = &cfg.lists;
    #[cfg(not(windows))]
    ensure!(
        !installed
            .iter()
            .chain(off)
            .any(|s| s.as_bytes().get(1) == Some(&b':')),
        "path"
    );
    let disabled: BTreeSet<_> = off.iter().map(|s| key(s)).collect();
    let active: Vec<_> = installed
        .iter()
        .map(|s| key(s))
        .filter(|k| !disabled.contains(k))
        .collect();
    let mut known = installed.clone();
    for raw in installed.iter().chain(off) {
        let path = Path::new(raw);
        if let Some(root) = path
            .parent()
            .filter(|p| p.is_absolute() && p.ends_with("workshop/content/489630") && p.is_dir())
        {
            roots.insert(real(root));
        }
    }
    let mut docs = BTreeMap::new();
    for r in &roots {
        let path = Path::new(r).join("../../appworkshop_489630.acf");
        docs.insert(
            r,
            fs::read_to_string(path)
                .ok()
                .and_then(|s| detect::vdf(&s).ok())
                .unwrap_or_default(),
        );
    }
    let local = input
        .config
        .parent()
        .unwrap()
        .parent()
        .unwrap()
        .join("Mods");
    let mut managed = BTreeSet::new();
    for s in &known {
        let path = Path::new(s);
        if path
            .parent()
            .is_some_and(|p| p.ends_with("workshop/content/489630"))
            && (all
                .iter()
                .any(|m| path.file_name() == Some(std::ffi::OsStr::new(&m.id)))
                || path.file_name().and_then(|v| v.to_str()).is_some_and(|id| {
                    [
                        "3864714146",
                        "2151033716",
                        "2571507843",
                        "2930131196",
                        "2417954545",
                        "2608754953",
                        "2948573618",
                        "2510489637",
                        "2776994696",
                        "2988658895",
                        "2988659037",
                        "2983861458",
                        "2126041761",
                        "2615628831",
                        "2626455568",
                        "2626456161",
                    ]
                    .contains(&id)
                }))
        {
            managed.insert(key(s));
        }
    }
    for m in all {
        let mut paths: Vec<_> = roots.iter().map(|r| Path::new(r).join(&m.id)).collect();
        if m.local != "-" {
            paths.push(local.join(&m.local))
        }
        for p in paths {
            let s = slash(&p);
            managed.insert(key(&s));
            if p.join("Data").is_dir() && !known.iter().any(|a| key(a) == key(&s)) {
                known.push(s)
            }
        }
    }
    let mut rows = vec![];
    let mut target = vec![];
    let mut owners = BTreeMap::new();
    let modules = selected.len();
    for (index, m) in selected.into_iter().enumerate() {
        let mut last = std::time::Instant::now();
        let mut phase = 0;
        let mut report = |done: usize, total: usize| {
            if done == 0 || phase != total || done == total || last.elapsed().as_millis() >= 100 {
                send(
                    json!({"index":index,"modules":modules,"title":m.title,"done":done,"total":total}),
                );
                phase = total;
                last = std::time::Instant::now();
            }
        };
        report(0, 0);
        let candidates: Vec<_> = roots
            .iter()
            .filter(|r| Path::new(r).join(&m.id).is_dir())
            .collect();
        let mut row = Row {
            id: m.id.clone(),
            title: m.title.clone(),
            current: 0,
            status: "missing".into(),
            detail: String::new(),
            date: 0,
            manifest: String::new(),
        };
        if candidates.len() > 1 {
            row.status = "duplicate".into()
        } else if let Some(&r) = candidates.first() {
            let p = Path::new(r).join(&m.id);
            let s = slash(&p);
            row.current = active
                .iter()
                .position(|k| *k == key(&s))
                .map_or(0, |i| i + 1);
            target.push(s);
            let (id, t, status) = detect::version(m, &docs[r]);
            row.manifest = id;
            row.date = t;
            row.status = status.into();
            match inspect(&p, m, input.deep, &mut owners, &m.title, report) {
                Ok(detail) if !detail.is_empty() => {
                    row.detail = detail;
                    if status == "ok" || input.deep && status == "newer" {
                        row.status = "damaged".into()
                    }
                }
                Err(e) => {
                    row.detail = e.to_string();
                    row.status = "damaged".into()
                }
                _ => {}
            }
        }
        rows.push(row);
    }
    send(json!({"finishing":true}));
    let chosen: BTreeSet<_> = target.iter().map(|s| key(s)).collect();
    let mut extras = vec![];
    let mut disable = vec![];
    if local.is_dir() {
        for f in fs::read_dir(&local)? {
            let dir = f?.path();
            let s = slash(&dir);
            if dir.join("Data").is_dir()
                && !disabled.contains(&key(&s))
                && !known.iter().any(|a| key(a) == key(&s))
            {
                extras.push(s);
            }
        }
    }
    let mut nextoff: Vec<_> = off
        .iter()
        .filter(|s| !chosen.contains(&key(s)))
        .cloned()
        .collect();
    for s in known {
        let k = key(&s);
        if chosen.contains(&k) {
            continue;
        }
        if managed.contains(&k) {
            if !disabled.contains(&k) {
                disable.push(s.clone());
                nextoff.push(s.clone())
            }
        } else if !disabled.contains(&k) {
            extras.push(s.clone());
            if input.deep && Path::new(&s).is_absolute() {
                let _ = inspect(
                    Path::new(&s),
                    &Item::default(),
                    true,
                    &mut owners,
                    &s,
                    |_, _| {},
                );
            }
        }
        target.push(s);
    }
    let ready = rows
        .iter()
        .all(|r| matches!(r.status.as_str(), "ok" | "newer"));
    let signature = if ready && extras.is_empty() {
        hash(
            rows.iter()
                .map(|r| format!("{}={}", r.id, r.manifest))
                .collect::<Vec<_>>()
                .join("\n")
                .as_bytes(),
        )[..12]
            .to_ascii_uppercase()
    } else {
        String::new()
    };
    let conflicts = owners.into_iter().filter(|(_, v)| v.len() > 1).collect();
    let new = if ready
        && !(rows.iter().enumerate().all(|(i, r)| r.current == i + 1)
            && disable.is_empty()
            && target.len() == installed.len())
    {
        cfg.render([target, nextoff])?
    } else {
        cfg.text.clone()
    };
    let token = hash(
        serde_json::to_string(&(&input.config, &rows, &cfg.text, &new, input.deep))?.as_bytes(),
    );
    Ok(Plan {
        rows,
        extras,
        disable,
        conflicts,
        ready,
        signature,
        token,
        changed: cfg.text != new,
        new,
        old: cfg.text,
        backups: config::backups(&input.config)?,
    })
}
pub fn restore(i: &Input, apply: bool) -> Result<Value> {
    let cfg = config::validate(&i.config)?;
    ensure!(config::backups(&i.config)?.contains(&i.backup), "backup");
    let saved = config::Config::parse(fs::read_to_string(
        config::archive(&i.config)?.join(&i.backup),
    )?)?;
    let new = cfg.render(saved.lists.clone())?;
    let token = hash(serde_json::to_vec(&(&i.config, &cfg.text, &new, &i.backup))?.as_slice());
    if apply {
        ensure!(i.token == token, "stale");
        config::replace(&i.config, &cfg.text, &new, config::stopped)?;
    }
    Ok(json!({"token":token,"lists":saved.lists}))
}
