use super::*;
use quick_xml::{
    escape::{escape, unescape},
    events::Event,
    Reader,
};
use std::ops::Range;
const KEYS: [&str; 2] = ["Mods/Installed", "Mods/Disabled"];
#[derive(Default)]
pub struct Config {
    pub text: String,
    pub lists: [Vec<String>; 2],
    spans: [Option<Range<usize>>; 2],
    end: usize,
}
impl Config {
    pub fn parse(text: String) -> Result<Self> {
        ensure!(text.len() < 16 * 1024 * 1024, "xml");
        let mut c = Self::default();
        let raw = text.trim_start_matches('\u{feff}');
        let base = text.len() - raw.len();
        let mut r = Reader::from_str(raw);
        let (mut depth, mut root, mut lang, mut session) = (0, false, false, false);
        loop {
            let pos = r.buffer_position() as usize;
            let ev = r.read_event()?;
            match &ev {
                Event::Start(e) | Event::Empty(e) => {
                    if depth == 0 {
                        ensure!(!root && e.name().as_ref() == b"configuration", "xml");
                        root = true;
                    }
                    if depth == 1 && e.name().as_ref() == b"entry" {
                        let (mut name, mut val) = (String::new(), None);
                        for a in e.attributes() {
                            let a = a?;
                            match a.key.as_ref() {
                                b"name" => {
                                    name = unescape(std::str::from_utf8(&a.value)?)?.into_owned()
                                }
                                b"value" => {
                                    let valstr = std::str::from_utf8(&a.value)?;
                                    let from = (valstr.as_ptr() as usize)
                                        .checked_sub(text.as_ptr() as usize)
                                        .context("xml")?;
                                    ensure!(
                                        text.get(from..from + valstr.len()) == Some(valstr),
                                        "xml"
                                    );
                                    val = Some((
                                        from..from + valstr.len(),
                                        unescape(valstr)?.into_owned(),
                                    ));
                                }
                                _ => {}
                            }
                        }
                        lang |= name == "General/Language";
                        session |= name == "General/TerminatedAbnormally";
                        if let Some(i) = KEYS.iter().position(|k| *k == name) {
                            ensure!(c.spans[i].is_none(), "xml");
                            let (range, s) = val.context("xml")?;
                            c.spans[i] = Some(range);
                            c.lists[i] = s
                                .split(',')
                                .filter(|v| !v.is_empty())
                                .map(String::from)
                                .collect();
                        }
                    }
                    if matches!(ev, Event::Start(_)) {
                        depth += 1
                    }
                }
                Event::End(_) => {
                    ensure!(depth > 0, "xml");
                    depth -= 1;
                    if depth == 0 {
                        c.end = base + pos;
                    }
                }
                Event::DocType(_) => bail!("xml"),
                Event::Text(t) if depth == 0 => {
                    ensure!(t.iter().all(u8::is_ascii_whitespace), "xml")
                }
                Event::Eof => break,
                _ => {}
            }
        }
        ensure!(
            depth == 0 && c.end > 0 && (c.spans[0].is_some() || lang && session),
            "xml"
        );
        c.text = text;
        Ok(c)
    }
    pub fn render(&self, lists: [Vec<String>; 2]) -> Result<String> {
        let mut edits = vec![];
        for (i, key) in KEYS.iter().enumerate() {
            if lists[i] == self.lists[i] {
                continue;
            }
            ensure!(
                lists[i]
                    .iter()
                    .all(|p| !p.contains([',', '\r', '\n', '\t'])),
                "path"
            );
            let s = escape(lists[i].join(",")).to_string();
            if let Some(span) = self.spans[i].clone() {
                edits.push((span, s))
            } else {
                let nl = if self.text.contains("\r\n") {
                    "\r\n"
                } else {
                    "\n"
                };
                edits.push((
                    self.end..self.end,
                    format!("\t<entry name=\"{key}\" value=\"{s}\" />{nl}"),
                ));
            }
        }
        edits.sort_by_key(|e| e.0.start);
        let mut result = self.text.clone();
        for (r, s) in edits.into_iter().rev() {
            result.replace_range(r, &s)
        }
        ensure!(Self::parse(result.clone())?.lists == lists, "xml");
        Ok(result)
    }
}
pub fn validate(path: &Path) -> Result<Config> {
    ensure!(
        path.is_absolute()
            && path.ends_with("Configuration/Gladius.xml")
            && !path.is_symlink()
            && path.is_file(),
        "config"
    );
    Config::parse(fs::read_to_string(path)?)
}
pub fn stopped() -> Result<()> {
    #[cfg(windows)]
    use std::os::windows::process::CommandExt;
    #[cfg(windows)]
    let result = std::process::Command::new("tasklist.exe")
        .creation_flags(0x08000000)
        .args(["/NH", "/FO", "CSV"])
        .output()?;
    #[cfg(not(windows))]
    let result = std::process::Command::new("ps")
        .args(["-A", "-o", "comm="])
        .output()?;
    ensure!(result.status.success() && !result.stdout.is_empty(), "busy");
    for line in String::from_utf8_lossy(&result.stdout).lines() {
        let n = line
            .split(',')
            .next()
            .unwrap_or("")
            .trim_matches('"')
            .rsplit('/')
            .next()
            .unwrap_or("")
            .to_ascii_lowercase();
        ensure!(
            !matches!(
                n.as_str(),
                "gladius.exe" | "gladius" | "gladius.bin" | "gladius.x86_64"
            ),
            "busy"
        )
    }
    Ok(())
}
pub fn archive(p: &Path) -> Result<PathBuf> {
    Ok(p.parent()
        .and_then(Path::parent)
        .context("config")?
        .join("SquadArmoury-Backups/ModOrder"))
}
pub fn backups(p: &Path) -> Result<Vec<String>> {
    let dir = archive(p)?;
    let mut files = vec![];
    if dir.is_dir() {
        for f in fs::read_dir(dir)? {
            let f = f?;
            let n = f.file_name().to_string_lossy().to_string();
            if f.file_type()?.is_file() && n.starts_with("Gladius-") && n.ends_with(".xml") {
                files.push(n)
            }
        }
    }
    files.sort();
    files.reverse();
    Ok(files)
}
pub fn replace(p: &Path, old: &str, new: &str, guard: fn() -> Result<()>) -> Result<()> {
    guard()?;
    ensure!(validate(p)?.text == old, "stale");
    Config::parse(new.into())?;
    if old == new {
        return Ok(());
    }
    let dir = archive(p)?;
    fs::create_dir_all(&dir)?;
    let stamp = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)?
        .as_nanos();
    let mut save = fs::OpenOptions::new()
        .write(true)
        .create_new(true)
        .open(dir.join(format!("Gladius-{stamp}.xml")))?;
    save.set_permissions(fs::metadata(p)?.permissions())?;
    save.write_all(old.as_bytes())?;
    save.sync_all()?;
    let mut tmp = tempfile::NamedTempFile::new_in(p.parent().context("config")?)?;
    tmp.as_file()
        .set_permissions(fs::metadata(p)?.permissions())?;
    tmp.write_all(new.as_bytes())?;
    tmp.as_file().sync_all()?;
    guard()?;
    ensure!(validate(p)?.text == old, "stale");
    tmp.persist(p)?;
    ensure!(validate(p)?.text == new, "xml");
    Ok(())
}
