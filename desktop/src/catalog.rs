use super::*;
pub const EMBED: &[u8] = include_bytes!("../../build/catalogue.gz");
#[derive(Default, Serialize, Debug)]
pub struct Item {
    pub id: String,
    pub code: String,
    pub title: String,
    pub local: String,
    pub date: u64,
    pub manifest: String,
    pub base: bool,
    #[serde(skip)]
    pub files: BTreeMap<String, (String, bool)>,
}
pub fn parse(b: &[u8]) -> Result<Vec<Item>> {
    let mut s = String::new();
    flate2::read::GzDecoder::new(b)
        .take(4_000_001)
        .read_to_string(&mut s)?;
    ensure!(s.len() < 4_000_000 && s.ends_with('\n'), "catalog");
    let mut out: Vec<Item> = vec![];
    for line in s.lines().skip(1) {
        if let Some(rel) = line.strip_prefix(' ') {
            let v: Vec<_> = rel.split('\t').collect();
            ensure!(
                (2..=3).contains(&v.len())
                    && v[1].len() == 64
                    && v[1].bytes().all(|c| c.is_ascii_hexdigit())
                    && !v[0].contains(['\\', ':', '\0'])
                    && v[0]
                        .split('/')
                        .all(|c| !c.is_empty() && !c.ends_with(['.', ' '])),
                "catalog"
            );
            ensure!(
                out.last_mut()
                    .context("catalog")?
                    .files
                    .insert(v[0].into(), (v[1].into(), v.len() == 2))
                    .is_none(),
                "catalog"
            );
        } else {
            let v: Vec<_> = line.split('\t').collect();
            ensure!(v.len() == 6 && v[0].parse::<u64>()? > 0, "catalog");
            out.push(Item {
                id: v[0].into(),
                code: v[1].into(),
                title: v[2].into(),
                local: v[3].into(),
                date: v[4].parse()?,
                manifest: v[5].into(),
                base: v[1] != "external",
                ..Default::default()
            });
        }
    }
    ensure!(
        out.len() == 21
            && out.iter().filter(|x| x.base).count() == 19
            && out
                .iter()
                .map(|x| &x.id)
                .collect::<std::collections::BTreeSet<_>>()
                .len()
                == out.len()
            && out
                .iter()
                .filter(|m| !m.base)
                .all(|m| matches!(m.id.as_str(), "2687318191" | "1918454158")),
        "catalog"
    );
    Ok(out)
}
pub fn newer(old: &[Item], new: &[Item]) -> Result<()> {
    ensure!(old.len() == new.len(), "catalog");
    for (a, b) in old.iter().zip(new) {
        ensure!(
            a.id == b.id
                && a.local == b.local
                && a.code == b.code
                && a.date <= b.date
                && (a.files.is_empty() || b.files.len() >= a.files.len() / 2)
                && (a.date != b.date || a.files == b.files),
            "catalog"
        );
    }
    Ok(())
}
fn cache() -> Result<PathBuf> {
    Ok(dirs::data_local_dir()
        .context("path")?
        .join("io.github.asalemo.squadarmoury/catalogue.gz"))
}
pub fn load() -> Result<Vec<Item>> {
    let builtin = parse(EMBED)?;
    if let Ok(bytes) = fs::read(cache()?) {
        if let Ok(v) = parse(&bytes) {
            if newer(&builtin, &v).is_ok() {
                return Ok(v);
            }
        }
    }
    Ok(builtin)
}
pub fn refresh() -> Result<bool> {
    let old = load()?;
    let mut b = vec![];
    reqwest::blocking::Client::builder().timeout(std::time::Duration::from_secs(20)).redirect(reqwest::redirect::Policy::none()).build()?.get("https://raw.githubusercontent.com/asalemo/squad-armoury-manager/main/build/catalogue.gz").send()?.error_for_status()?.take(2_000_001).read_to_end(&mut b)?;
    ensure!(b.len() <= 2_000_000, "catalog");
    let v = parse(&b)?;
    newer(&old, &v)?;
    if !v.iter().zip(old).any(|(a, b)| a.date > b.date) {
        return Ok(false);
    }
    let p = cache()?;
    let d = p.parent().context("path")?;
    fs::create_dir_all(d)?;
    let mut tmp = tempfile::NamedTempFile::new_in(d)?;
    tmp.write_all(&b)?;
    tmp.as_file().sync_all()?;
    tmp.persist(p)?;
    Ok(true)
}
pub fn select<'a>(all: &'a [Item], ids: &[String]) -> Result<Vec<&'a Item>> {
    let list: Vec<_> = all.iter().filter(|m| ids.contains(&m.id)).collect();
    ensure!(
        list.len() == ids.len() && list.iter().filter(|m| m.base).count() == 19,
        "profile"
    );
    Ok(list)
}
