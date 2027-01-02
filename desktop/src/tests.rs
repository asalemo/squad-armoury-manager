use super::*;
fn xml(installed: &str) -> String {
    format!("\u{feff}<configuration>\r\n<!-- & -->\r\n<entry value='{}' name='Mods/Installed'/>\r\n<entry name=\"Other\" value=\"é\"/>\r\n</configuration>",installed)
}
#[test]
fn xml_roundtrip() {
    let c = config::Config::parse(xml("X&amp;Y")).unwrap();
    let b = c.render([vec!["R&D".into()], vec!["abc".into()]]).unwrap();
    assert!(b.starts_with("\u{feff}<configuration>\r\n<!-- & -->\r\n<entry value='R&amp;D'"));
    assert!(b.contains("value=\"é\""));
    assert!(c.render([vec!["b,c".into()], vec![]]).is_err());
}
#[test]
fn bad_configs() {
    for s in ["<!DOCTYPE configuration><configuration/>","<configuration><entry name='Mods/Installed' value=''/><entry name='Mods/Installed' value=''/></configuration>","<configuration></configuration>","<notconfig/>","<configuration><entry></configuration>"]{assert!(config::Config::parse(s.into()).is_err())}
}
#[test]
fn catalog() {
    let mut a = catalog::parse(catalog::EMBED).unwrap();
    assert_eq!(a.iter().map(|m| m.files.len()).sum::<usize>(), 13910);
    assert_eq!(
        a.iter()
            .flat_map(|m| m.files.values())
            .filter(|v| v.1)
            .count(),
        629
    );
    let b = catalog::parse(catalog::EMBED).unwrap();
    catalog::newer(&b, &a).unwrap();
    a[0].date -= 1;
    assert!(catalog::newer(&b, &a).is_err());
    let mut ids: Vec<_> = b.iter().filter(|m| m.base).map(|m| m.id.clone()).collect();
    assert_eq!(catalog::select(&b, &ids).unwrap().len(), 19);
    ids.push(b[0].id.clone());
    assert!(catalog::select(&b, &ids).is_err());
}
fn write(p: &Path, b: &str) {
    fs::create_dir_all(p.parent().unwrap()).unwrap();
    fs::write(p, b).unwrap()
}
fn fixture() -> (tempfile::TempDir, Input, Vec<Item>) {
    let dir = tempfile::tempdir().unwrap();
    let root = dir.path().join("workshop/content/489630");
    let cfg = dir.path().join("Configuration/Gladius.xml");
    let mut cat = catalog::parse(catalog::EMBED).unwrap();
    let mut entries = String::new();
    for m in &mut cat {
        m.files.clear();
        m.files.insert("A.xml".into(), (hash(b"payload"), true));
        write(&root.join(&m.id).join("Data/A.xml"), "payload");
        let id = if m.manifest == "-" {
            "123"
        } else {
            &m.manifest
        };
        entries += &format!(
            "\"{}\" {{\"manifest\" \"{}\" \"timeupdated\" \"{}\"}}\n",
            m.id, id, m.date
        );
    }
    write(&dir.path().join("workshop/appworkshop_489630.acf"),&format!("\"AppWorkshop\"{{\"appid\" \"489630\" \"WorkshopItemsInstalled\"{{{entries}}} \"WorkshopItemDetails\"{{{entries}}}}}"));
    let local = dir.path().join("Mods/Squad Armoury");
    write(&local.join("Data/X"), "local");
    write(&cfg, &xml(&format!("Other,{}", detect::slash(&local))));
    let input = Input {
        config: cfg,
        roots: vec![root],
        ids: cat.iter().map(|m| m.id.clone()).collect(),
        deep: true,
        ..Default::default()
    };
    (dir, input, cat)
}
#[test]
fn apply_backup_restore() {
    let (_d, mut i, c) = fixture();
    let p = plan::scan(&i, &c).unwrap();
    assert!(p.ready && p.changed);
    assert_eq!(p.disable.len(), 1);
    assert_eq!(p.extras, ["Other"]);
    assert_eq!(p.conflicts.len(), 1);
    assert!(config::replace(&i.config, &p.old, &p.new, || bail!("busy")).is_err());
    assert_eq!(config::validate(&i.config).unwrap().text, p.old);
    config::replace(&i.config, &p.old, &p.new, || Ok(())).unwrap();
    assert!(config::replace(&i.config, &p.old, &p.new, || Ok(())).is_err());
    let q = plan::scan(&i, &c).unwrap();
    assert!(!q.changed);
    assert_eq!(q.rows[0].current, 1);
    i.backup = q.backups[0].clone();
    assert_eq!(
        fs::read_to_string(config::archive(&i.config).unwrap().join(&i.backup)).unwrap(),
        p.old
    );
    assert!(plan::restore(&i, false).unwrap()["lists"][0][0] == "Other");
    i.backup = "../Gladius.xml".into();
    assert!(plan::restore(&i, false).is_err());
}
#[test]
fn broken_and_duplicate() {
    let (d, mut i, c) = fixture();
    write(&i.config, &xml(""));
    let p = plan::scan(&i, &c).unwrap();
    assert_eq!(p.signature.len(), 12);
    let w = i.roots[0].join("3865828209/Data/A.xml");
    write(&w, "old");
    assert!(!plan::scan(&i, &c).unwrap().ready);
    write(&w, "payload");
    let extra = d.path().join("second/workshop/content/489630");
    write(&extra.join("3865828209/Data/A.xml"), "payload");
    i.roots.push(extra);
    assert!(plan::scan(&i, &c)
        .unwrap()
        .rows
        .iter()
        .any(|r| r.status == "duplicate"));
    i.roots.pop();
    fs::remove_file(w).unwrap();
    assert!(!plan::scan(&i, &c).unwrap().ready);
}
#[test]
fn cache() {
    assert!(detect::vdf("broken").is_err());
    let m = Item {
        id: "1".into(),
        date: 101,
        ..Default::default()
    };
    let a=detect::vdf(r#""AppWorkshop"{"appid" "489630" "WorkshopItemsInstalled"{"1"{"timeupdated" "100" "manifest" "14"}} "WorkshopItemDetails"{"1"{"timeupdated" "100" "manifest" "14"}}}"#).unwrap();
    assert_eq!(detect::version(&m, &a).2, "old");
}
#[test]
fn diagnostics() {
    let (d, i, _) = fixture();
    write(
        &d.path().join("Logs/Gladius.error.log"),
        "OK\nError 192.168.0.1 missing animation",
    );
    let logs = detect::logs(&i.config).unwrap();
    assert_eq!(logs.len(), 1);
    assert!(!logs[0].contains("192."));
}
#[test]
#[ignore = "Requires a directory of original, staged Workshop articles"]
fn release_files() {
    let source = PathBuf::from(std::env::var("SA_FIXTURES").unwrap());
    let (_d, mut i, _) = fixture();
    write(&i.config, &xml(""));
    let items = catalog::parse(catalog::EMBED).unwrap();
    let mut files = 0;
    for m in &items {
        if m.files.is_empty() {
            continue;
        }
        let origin = match m.code.as_str() {
            "16-Relics" => "FrancHF1",
            "08" | "05" | "04" | "01" | "00" => "SteamFranc",
            _ if source.join("FrancHF2/Articles").join(&m.code).exists() => "FrancHF2",
            _ => "SteamFranc",
        };
        let src = source
            .join(origin)
            .join("Articles")
            .join(&m.code)
            .join("Data");
        let target = i.roots[0].join(&m.id).join("Data");
        fs::remove_file(target.join("A.xml")).unwrap();
        for rel in m.files.keys() {
            let dest = target.join(rel);
            fs::create_dir_all(dest.parent().unwrap()).unwrap();
            fs::copy(src.join(rel), dest).unwrap();
            files += 1;
        }
    }
    for count in [21, 19] {
        i.ids = items
            .iter()
            .filter(|m| count == 21 || m.base)
            .map(|m| m.id.clone())
            .collect();
        let p = plan::scan(&i, &items).unwrap();
        for row in &p.rows {
            assert_eq!(row.status, "ok", "{} {}", row.title, row.detail)
        }
        assert!(p.ready && p.changed && p.rows.len() == count);
        config::replace(&i.config, &p.old, &p.new, || Ok(())).unwrap();
        let q = plan::scan(&i, &items).unwrap();
        assert!(!q.changed && q.signature.len() == 12 && q.signature == p.signature);
        println!(
            "{count} items, {files} catalogue entries, {} overlapping paths, {}",
            q.conflicts.len(),
            q.signature
        );
    }
}
#[test]
fn empty_valid_game_and_foreign_settings() {
    let t="<configuration><entry name='General/Language' value='English'/><entry name='General/TerminatedAbnormally' value='0'/></configuration>";
    let c = config::Config::parse(t.into()).unwrap();
    let b = c
        .render([vec!["A".into(), "B".into()], vec!["B".into()]])
        .unwrap();
    assert!(b.starts_with(t.trim_end_matches("</configuration>")));
}
#[test]
fn reject_paths_and_duplicates() {
    let a = xml("x").replace(
        "</configuration>",
        "<entry name='Mods/Installed' value='x'/></configuration>",
    );
    assert!(config::Config::parse(a).is_err());
    let bytes = flate2::write::GzEncoder::new(Vec::new(), flate2::Compression::fast());
    let mut zip = bytes;
    zip.write_all(
        format!(
            "# test\n1\tXX\tTest\t-\t1\t-\n ../escape\t{}\n",
            "1".repeat(64)
        )
        .as_bytes(),
    )
    .unwrap();
    assert!(catalog::parse(&zip.finish().unwrap()).is_err());
}

#[test]
fn progress_counts_only_requested_hashes() {
    let (_d, mut input, mut cat) = fixture();
    for item in &mut cat {
        write(&input.roots[0].join(&item.id).join("Data/B.xml"), "extra");
        item.files.insert("B.xml".into(), (hash(b"extra"), false));
    }
    for deep in [false, true] {
        input.deep = deep;
        let mut events = Vec::new();
        plan::scan_progress(&input, &cat, |event| events.push(event)).unwrap();
        let count = if deep { 2 } else { 1 };
        assert_eq!(
            events
                .iter()
                .filter(|e| e["done"] == count && e["total"] == count)
                .count(),
            cat.len()
        );
        assert_eq!(events.last().unwrap()["finishing"], true);
    }
}
