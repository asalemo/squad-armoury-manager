#![cfg_attr(
    all(not(debug_assertions), target_os = "windows"),
    windows_subsystem = "windows"
)]
use anyhow::{anyhow, bail, ensure, Context, Result};
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use sha2::{Digest, Sha256};
use std::{
    collections::{BTreeMap, BTreeSet},
    fs,
    io::{Read, Write},
    path::{Path, PathBuf},
};
mod catalog;
mod config;
mod detect;
mod live;
mod plan;
#[cfg(test)]
mod tests;
use catalog::Item;
use plan::Input;
fn hash(b: &[u8]) -> String {
    format!("{:x}", Sha256::digest(b))
}
static LOCK: std::sync::Mutex<()> = std::sync::Mutex::new(());
fn exec(op: &str, i: Input, progress: tauri::ipc::Channel<Value>) -> Result<Value> {
    let _guard = LOCK.try_lock().map_err(|_| anyhow!("busy"))?;
    if std::env::args().nth(1).as_deref() == Some("--ui-check") {
        ensure!(op == "init", "smoke");
        return Ok(
            json!({"items":catalog::parse(catalog::EMBED)?,"paths":{"configs":[],"roots":[]},"smoke":true}),
        );
    }
    match op {
        "init" => {
            return Ok(
                json!({"version":env!("CARGO_PKG_VERSION"),"items":catalog::load()?,"paths":detect::detect()?,"signed":option_env!("SA_UPDATE_KEY").is_some()}),
            )
        }
        "catalog" => return Ok(json!(catalog::refresh()?)),
        "logs" => return Ok(json!(detect::logs(&i.config)?)),
        "preview" | "restore" => return plan::restore(&i, op == "restore"),
        "github" | "official" | "extended" => {
            open::that(match op {
                "official" => "https://steamcommunity.com/sharedfiles/filedetails/?id=3864714839",
                "extended" => "https://steamcommunity.com/sharedfiles/filedetails/?id=3864715067",
                _ => "https://github.com/asalemo/squad-armoury-manager/releases/latest",
            })?;
            return Ok(Value::Null);
        }
        _ => {}
    }
    let p = plan::scan_progress(&i, &catalog::load()?, |event| {
        let _ = progress.send(event);
    })?;
    match op {
        "scan" => Ok(serde_json::to_value(p)?),
        "apply" => {
            ensure!(p.ready && p.token == i.token, "stale");
            config::replace(&i.config, &p.old, &p.new, config::stopped)?;
            Ok(Value::Null)
        }
        "live" => live::check(&p, &[]),
        "download" => {
            ensure!(!i.request.is_empty() && p.token == i.token, "stale");
            live::check(&p, &i.request)
        }
        _ => bail!("command"),
    }
}
#[tauri::command]
async fn action(
    op: String,
    input: Input,
    progress: tauri::ipc::Channel<Value>,
) -> Result<Value, String> {
    tauri::async_runtime::spawn_blocking(move || {
        exec(&op, input, progress).map_err(|e| e.to_string())
    })
    .await
    .map_err(|e| e.to_string())?
}
#[tauri::command]
async fn update(app: tauri::AppHandle, version: String) -> Result<String, String> {
    use tauri_plugin_updater::UpdaterExt;
    let key = option_env!("SA_UPDATE_KEY").ok_or("unsigned")?;
    let updater = app
        .updater_builder()
        .pubkey(key)
        .endpoints(vec![
            "https://github.com/asalemo/squad-armoury-manager/releases/latest/download/latest.json"
                .parse()
                .unwrap(),
        ])
        .map_err(|e| e.to_string())?
        .build()
        .map_err(|e| e.to_string())?;
    if let Some(u) = updater.check().await.map_err(|e| e.to_string())? {
        if version.is_empty() {
            return Ok(u.version);
        }
        if version != u.version {
            return Err("stale".into());
        }
        u.download_and_install(|_, _| {}, || {})
            .await
            .map_err(|e| e.to_string())?;
        return Ok("installed".into());
    }
    Ok(String::new())
}
#[tauri::command]
fn smoke_done(app: tauri::AppHandle, count: usize) {
    app.exit(if count == 19 { 0 } else { 2 });
}
fn main() {
    let mut context: tauri::Context<tauri::Wry> = tauri::generate_context!();
    if std::env::args().nth(1).as_deref() == Some("--self-check") {
        for name in ["index.html", "style.css", "lang.js", "more.js", "main.js"] {
            assert!(context.assets().get(&name.into()).is_some(), "{name}");
        }
        let cat = catalog::parse(catalog::EMBED).expect("catalog");
        assert!(cat.iter().map(|m| m.files.len()).sum::<usize>() == 13910);
        println!("2.0.3 OK {}", cat.len());
        return;
    }
    if std::env::args().nth(1).as_deref() == Some("--ui-check") {
        let d = tempfile::tempdir().expect("smoke");
        context.config_mut().app.windows.clear();
        let data = d.path().join("webview");
        std::thread::spawn(|| {
            std::thread::sleep(std::time::Duration::from_secs(30));
            std::process::exit(3)
        });
        tauri::Builder::default()
            .plugin(tauri_plugin_updater::Builder::new().build())
            .setup(move |app| {
                tauri::WebviewWindowBuilder::new(
                    app,
                    "test",
                    tauri::WebviewUrl::App("index.html".into()),
                )
                .visible(false)
                .focused(false)
                .data_directory(data)
                .build()?;
                Ok(())
            })
            .invoke_handler(tauri::generate_handler![action, smoke_done])
            .run(context)
            .expect("ui-check");
        return;
    }
    tauri::Builder::default()
        .plugin(tauri_plugin_updater::Builder::new().build())
        .invoke_handler(tauri::generate_handler![action, update])
        .run(context)
        .expect("desktop");
}
