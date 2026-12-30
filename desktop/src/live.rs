use super::*;
use std::time::{Duration, Instant};
use steamworks::{Client, PublishedFileId};
fn eligible(flags: u32, local: u64, date: u64, duplicate: bool) -> bool {
    !duplicate
        && date != 0
        && flags & 1 != 0
        && flags & 16 == 0
        && (flags & 40 != 0 || flags & 4 == 0 || local != 0 && local < date)
}
pub fn check(p: &plan::Plan, request: &[String]) -> Result<Value> {
    config::stopped()?;
    let c = Client::init_app(489630u32).map_err(|_| anyhow!("steam"))?;
    ensure!(
        c.user().logged_on() && c.utils().app_id().0 == 489630,
        "steam"
    );
    let ids = p
        .rows
        .iter()
        .map(|r| PublishedFileId(r.id.parse().unwrap()))
        .collect();
    let ugc = c.ugc();
    let (tx, rx) = std::sync::mpsc::channel();
    ugc.query_items(ids)
        .map_err(|_| anyhow!("steam"))?
        .set_allow_cached_response(0)
        .fetch(move |response| {
            let _ = tx.send(response.ok().map(|v| {
                v.iter()
                    .flatten()
                    .filter(|x| !x.banned && x.consumer_app_id.is_some_and(|id| id.0 == 489630))
                    .map(|x| (x.published_file_id.0, u64::from(x.time_updated)))
                    .collect::<BTreeMap<_, _>>()
            }));
        });
    let start = Instant::now();
    let dates = loop {
        c.run_callbacks();
        if let Ok(v) = rx.try_recv() {
            break v.context("steam")?;
        }
        ensure!(start.elapsed() < Duration::from_secs(22), "steam");
        std::thread::sleep(Duration::from_millis(50));
    };
    let mut rows = vec![];
    for r in &p.rows {
        let id = PublishedFileId(r.id.parse()?);
        let date = *dates.get(&id.0).unwrap_or(&0);
        let flags = ugc.item_state(id).bits();
        let can = eligible(flags, r.date, date, r.status == "duplicate");
        let status = if can && request.contains(&r.id) {
            config::stopped()?;
            if ugc.download_item(id, true) {
                "queued"
            } else {
                "failed"
            }
        } else if date == 0 {
            "unavailable"
        } else if flags & 1 == 0 {
            "unsubscribed"
        } else if flags & 16 != 0 {
            "downloading"
        } else if can {
            "download"
        } else if r.date == 0 || r.status == "duplicate" {
            "unknown"
        } else {
            "ok"
        };
        rows.push(json!({"id":r.id,"date":date,"status":status}));
    }
    Ok(json!(rows))
}
#[test]
fn subscriptions() {
    assert!(eligible(5, 10, 11, false));
    assert!(eligible(37, 10, 10, false));
    for f in [0, 4, 16, 21] {
        assert!(!eligible(f, 10, 11, false))
    }
    assert!(!eligible(5, 10, 10, false));
    assert!(!eligible(5, 10, 11, true));
    assert!(!eligible(5, 10, 0, false));
}
