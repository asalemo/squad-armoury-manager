# Squad Armoury Manager 2.0.1

[Windows x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-Windows-x64-setup.exe) · [Linux x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-Linux-x64.AppImage) · [macOS Intel](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-macOS-x86_64.dmg) · [macOS Apple Silicon](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-macOS-arm64.dmg)

[SHA-256](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/SHA256SUMS.txt) · [2.0.0 ZIP](https://github.com/asalemo/squad-armoury-manager/releases/tag/v2.0.0) · [1.3.4](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)

Install 2.0.1 once to switch from the portable ZIP. The Manager checks GitHub at startup and asks before installing an update. You can turn off checks in Settings. Steam mod downloads remain separate. The online T100 catalogue covers both collections (10,250 files). Select Refresh catalogue before multiplayer.

- Windows x64 requires WebView2. Open the setup EXE.
- Linux x64 requires GTK 3 and WebKitGTK 4.1. Save the AppImage in a writable folder, mark it executable with <code>chmod +x Manager-Linux-x64.AppImage</code> and open it.
- On macOS, choose your processor under About This Mac. Open the DMG, drag the app into Applications and run the installed copy.

Each package has a detached Tauri signature. The updater verifies the file and version against the embedded public key. Windows may show an unknown publisher warning because there is no Authenticode certificate. Mac builds are ad hoc signed, without Developer ID or notarization. Gatekeeper may block opening the app. No security settings need to be changed by the Manager.

1. Close Gladius and keep Steam signed in. Choose Official (14 items) or Extended (29). Check the order and versions. Steam may briefly show you in game.
2. Confirm any requested downloads, wait for Steam to finish and check again. The Manager does not subscribe to mods.
3. Verify files, review the proposed order and confirm before applying. The Manager backs up Gladius.xml first. Restore changes only the two mod lists.

## Français

[Windows x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-Windows-x64-setup.exe) · [Linux x64](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-Linux-x64.AppImage) · [macOS Intel](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-macOS-x86_64.dmg) · [macOS Apple Silicon](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/Manager-macOS-arm64.dmg)

[SHA-256](https://github.com/asalemo/squad-armoury-manager/releases/download/v2.0.1/SHA256SUMS.txt) · [2.0.0 ZIP](https://github.com/asalemo/squad-armoury-manager/releases/tag/v2.0.0) · [1.3.4](https://github.com/asalemo/squad-armoury-manager/releases/tag/v1.3.4)

Installez la 2.0.1 une fois pour remplacer le ZIP portable. Le Manager recherche les mises à jour sur GitHub au démarrage et demande confirmation avant chaque installation. Les vérifications se désactivent dans Réglages. Le téléchargement des mods Steam reste indépendant. Le catalogue en ligne T100 couvre les deux collections et 10 250 fichiers.

- Windows x64 nécessite WebView2. Ouvrez le programme d’installation EXE.
- Linux x64 nécessite GTK 3 et WebKitGTK 4.1. Placez l’AppImage dans un dossier accessible en écriture, rendez-la exécutable avec <code>chmod +x Manager-Linux-x64.AppImage</code> et ouvrez-la.
- Sous macOS, vérifiez le processeur dans « À propos de ce Mac ». Ouvrez le DMG, glissez l’application dans Applications puis ouvrez la copie installée.

Chaque téléchargement dispose d’une signature Tauri séparée. Le Manager vérifie le fichier et sa version avec la clé publique intégrée. Faute de certificat Authenticode, Windows peut afficher « Éditeur inconnu ». Sur Mac, la signature est ad hoc, sans Developer ID ni notarisation. Gatekeeper peut bloquer l’ouverture de l’application.

1. Ferme Gladius et laisse Steam connecté. Choisis Officielle (14 articles) ou Étendue (29). Vérifie l’ordre et les versions. Steam peut brièvement afficher un statut en jeu.
2. Confirme les téléchargements souhaités, attends leur fin puis relance la vérification. Le Manager ne change aucun abonnement.
3. Vérifie les fichiers et relis l’ordre proposé avant de confirmer. Le Manager sauvegarde Gladius.xml avant toute écriture. La restauration ne modifie que les deux listes de mods.

[Build / Compilation](desktop/README.md)
