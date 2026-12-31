# Squad Armoury Manager 2.0.0

[Windows x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-Windows.zip) · [Linux x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-linux-x86_64.zip) · [macOS Intel](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-macos-x86_64.zip) · [macOS Apple Silicon](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-macos-arm64.zip)

[SHA-256](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/SHA256-all.txt) · [Previous version 1.3.4](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)

This optional tool checks Steam Workshop downloads and corrects mod load order for Gladius. Version 2.0 brings a Rust and Tauri desktop app, ten languages, custom profiles and multiplayer version codes. The T98 catalogue covers 8,676 files, including all 417 Wildlands files. In 2.0.0, use Settings → Refresh catalogue to get Visuals T98. The portable ZIP needs manual app upgrades. The Manager is public. Both Steam collections remain friends-only.

Extract the entire ZIP outside Mods. Keep the Steam library beside the executable.

- **Windows** requires WebView2. Open `squad-armoury-manager.exe` (unsigned).
- **Linux** requires GTK 3 and WebKitGTK 4.1. Use desktop mode and the native Steam library. For Windows paths in Proton, use the Windows Manager in the same prefix.
- **Mac** users should check About This Mac for Intel or Apple Silicon. The portable binaries are ad hoc signed and not notarized. macOS may block them. This download only provides the Manager.

1. On Linux and Mac, open a terminal in the extracted folder and run `./squad-armoury-manager`. If extraction lost the executable bit, run `chmod +x squad-armoury-manager` first.
2. Close Gladius and keep Steam signed in. Choose Official (14 items) or Extended (29). Check the order and versions. Steam may briefly show you in game.
3. Confirm any requested downloads, wait for Steam to finish and check again. The Manager does not subscribe to mods.
4. Verify files, review the proposed order and confirm before applying. The Manager backs up Gladius.xml first. Restore changes only the two mod lists.

Application updates are manual. [Build instructions](desktop/README.md) · [Legacy .NET console](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)

## Français

[Windows x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-Windows.zip) · [Linux x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-linux-x86_64.zip) · [macOS Intel](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-macos-x86_64.zip) · [macOS Apple Silicon](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/Squad-Armoury-Manager-2.0.0-macos-arm64.zip)

[Empreintes SHA-256](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.0/SHA256-all.txt) · [Version précédente 1.3.4](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)

Le Manager vérifie les téléchargements Steam et corrige l’ordre des mods de Gladius. La version 2.0 en Rust et Tauri propose dix langues, des profils personnalisés et un code de comparaison pour le multijoueur. Le catalogue T98 couvre 8 676 fichiers, dont les 417 fichiers de Wildlands. Dans la version 2.0.0, choisissez Réglages → Actualiser le catalogue pour obtenir Visuals T98. La version portable nécessite une mise à jour manuelle de l’application. Le Manager est public. Les deux collections Steam restent réservées aux amis.

Extrais le ZIP hors de Mods. Garde la bibliothèque Steam à côté du programme.

- **Windows** nécessite WebView2. Ouvre `squad-armoury-manager.exe` (non signé).
- **Linux** nécessite GTK 3 et WebKitGTK 4.1. Utilise le mode bureau et Steam natif. Pour les chemins Windows sous Proton, utilise le Manager Windows dans le même préfixe.
- **Mac** — vérifie le processeur dans « À propos de ce Mac ». Les exécutables portent une signature locale sans notarisation Apple. macOS peut bloquer leur ouverture. Seul le Manager est fourni.

1. Sur Linux et Mac, ouvre un terminal dans le dossier extrait et lance `./squad-armoury-manager`. Si le droit d’exécution a été perdu, lance d’abord `chmod +x squad-armoury-manager`.
2. Ferme Gladius et laisse Steam connecté. Choisis Officielle (14 articles) ou Étendue (29). Vérifie l’ordre et les versions. Steam peut brièvement afficher un statut en jeu.
3. Confirme les téléchargements souhaités, attends leur fin puis relance la vérification. Le Manager ne change aucun abonnement.
4. Vérifie les fichiers et relis l’ordre proposé avant de confirmer. Le Manager sauvegarde Gladius.xml avant toute écriture. La restauration ne modifie que les deux listes de mods.

Les mises à jour de l’application sont manuelles. [Guide détaillé](desktop/README.md) · [Ancienne console .NET](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)
