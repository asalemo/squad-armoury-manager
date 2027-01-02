# RC Franc · 19 / 21

The current source and catalogue target 19 Squad Armoury modules plus two optional sound mods. The 2.0.1 installers below support the previous collection only. Do not apply their order to Franc. Use a build showing 19 / 21 or configure the order manually.

Les sources et le catalogue actuels couvrent les 19 modules de Squad Armoury et deux mods audio facultatifs. Les installateurs 2.0.1 ci-dessous gèrent les anciennes collections. Utilisez une version affichant 19 / 21 ou réglez manuellement l’ordre de Franc.

Mods/Installed · 12 → 08 → 05 → 04 → 03 → 02 → 01 → 00 → 11 → 10 → 07 → 13 → 14 → 15 → 16 → 17 Deployment → 18 → 19 → 20

Extended / Étendue · + Echoes of the Past Battles → Too Many Voices

Disable / Désactiver · Compat 17, Invasive Wildlife and replaced mods / et les mods remplacés.

# Squad Armoury Manager 2.0.1

## Français

Installez la 2.0.1 une fois pour remplacer le ZIP portable. Le Manager recherche les mises à jour sur GitHub au démarrage et demande confirmation avant chaque installation. Les vérifications se désactivent dans Réglages. Le téléchargement des mods Steam reste indépendant. La RC exige la version 19/21.

- Windows x64 nécessite WebView2. Ouvrez le programme d’installation EXE.
- Linux x64 nécessite GTK 3 et WebKitGTK 4.1. Placez l’AppImage dans un dossier accessible en écriture, rendez-la exécutable avec <code>chmod +x Manager-Linux-x64.AppImage</code> et ouvrez-la.
- Sous macOS, vérifiez le processeur dans « À propos de ce Mac ». Ouvrez le DMG, glissez l’application dans Applications puis ouvrez la copie installée.

Chaque téléchargement dispose d’une signature Tauri séparée. Le Manager vérifie le fichier et sa version avec la clé publique intégrée. Faute de certificat Authenticode, Windows peut afficher « Éditeur inconnu ». Sur Mac, la signature est ad hoc, sans Developer ID ni notarisation. Gatekeeper peut bloquer l’ouverture de l’application.

1. Choisir Officielle (14) ou Étendue (21) et cliquer sur Vérifier l’ordre. Si nécessaire, sélectionner Configuration/Gladius.xml et les dossiers steamapps/workshop/content/489630 dans Réglages. Chaque ligne doit désigner une bibliothèque différente. Les dossiers ne sont mémorisés que sur demande.
2. Vérifier les fichiers compare les empreintes des douze modules du projet. Les autres mods sont contrôlés par leur dossier Data et leur version Steam. Diagnostic indique les chemins qui se chevauchent dans l’ordre proposé. Un remplacement peut être intentionnel. Les fichiers .patch et .ext ne sont pas analysés sémantiquement. Les alertes des journaux restent sur la machine.
3. Fermer Gladius avant de consulter Steam. Steam peut brièvement afficher un statut en jeu. Le Manager interroge le client local pour les articles accessibles au compte. Pour les téléchargements, confirmer la liste puis relancer Vérifier sur Steam une fois le transfert terminé. Le Manager ne souscrit à aucun mod. Une demande acceptée par Steam ne garantit pas la fin du transfert.
4. Appliquer l’ordre affiche les modifications pour confirmation. Les copies locales gérées et les articles de la collection non retenus sont désactivés. Les mods tiers hors catalogue conservent leur état. Une sauvegarde de Gladius.xml précède toute écriture dans SquadArmoury-Backups/ModOrder. Restaurer ne reprend que les deux listes de mods.
5. Pour le multijoueur, appliquer l’ordre et vérifier les fichiers sur chaque poste avant de comparer les codes. Le code reprend les identifiants et manifestes Steam dans l’ordre cible. Les mods supplémentaires empêchent son affichage. Un même code ne garantit pas une partie sans désynchronisation.
6. Profil personnalisé conserve la base officielle et permet de choisir les ajouts de la collection étendue. Compat 17 exige tous les ajouts. Les profils et la langue sont enregistrés dans le stockage local du Manager.
7. Actualiser le catalogue récupère les informations des mods via HTTPS. La vérification de l’application est indépendante. La version installable demande confirmation avant chaque mise à jour. La version portable reste manuelle.

La détection Linux vise la version native et Steam Deck en mode bureau. Pour un jeu exécuté dans Proton, ne pas appliquer un profil natif à un fichier de configuration utilisant des chemins Windows. Utiliser le Manager Windows dans le même environnement. Aucune validation en jeu n’a été effectuée.

## English

Install 2.0.1 once to switch from the portable ZIP. The Manager checks GitHub at startup and asks before installing an update. You can turn off checks in Settings. Steam mod downloads remain separate. The RC requires the 19/21 build.

- Windows x64 requires WebView2. Open the setup EXE.
- Linux x64 requires GTK 3 and WebKitGTK 4.1. Save the AppImage in a writable folder, mark it executable with <code>chmod +x Manager-Linux-x64.AppImage</code> and open it.
- On macOS, choose your processor under About This Mac. Open the DMG, drag the app into Applications and run the installed copy.

Each package has a detached Tauri signature. The updater verifies the file and version against the embedded public key. Windows may show an unknown publisher warning because there is no Authenticode certificate. Mac builds are ad hoc signed, without Developer ID or notarization. Gatekeeper may block opening the app. No security settings need to be changed by the Manager.

Close Gladius before using Steam, applying changes or restoring a backup. Choose Official or Extended, check the order, then verify the files. Review each proposed change before confirming. Settings accepts absolute configuration and Workshop paths. Restoring a backup only restores mod lists. Online checks contact the signed-in Steam client, which may display a game status. Recheck after downloads finish. No subscriptions are changed. Catalogue refresh is optional.

## Build and verification

Run from the desktop directory with the parent build/catalogue.gz present. Use a current stable Rust toolchain, Python 3.10+ and native Tauri 2 prerequisites. On this workstation wrap heavy commands with the shared background.py launcher.

- cargo test --locked
- cargo clippy --locked --all-targets -- -D warnings
- node tests/ui.cjs with Playwright available and Chromium installed. CHROMIUM_PATH can override the browser path. Uses an ephemeral loopback server and a mocked IPC bridge.
- python package.py produces a native ZIP in target/distribution, resolves the Steam runtime from Cargo build messages and runs --self-check inside a disposable staging directory. This check reads embedded assets and catalogue only.
- The release workflow uses python installers.py on each native host. It checks the public key in update.pub against tauri.conf.json and embeds that key. The signing key stays outside the repository and CI. The artifacts from CI are unsigned until the release maintainer signs them locally.
- Sign the Windows installer, Linux AppImage, Mac DMGs and both Mac .app.tar.gz archives using Tauri CLI signer sign with --app-version matching the release. Publish each .sig file and latest.json with the four updater URLs, signatures and version. Mac updates use .app.tar.gz. Startup checks default to on. Every installation requires confirmation. Run node tests/updates.cjs to simulate the confirmation flow.
- The catalogue source is build/catalogue.gz on the main branch of asalemo/squad-armoury-manager. Refresh accepts the same item identities and nondecreasing revision dates. A change to collection membership requires a new application build.
- To add a language, append its BCP 47 code and native label to languages in ui/more.js, add a final translation column to each row and rerun the UI tests. Missing translations fall back to English. Steam titles, raw log text and native error messages keep their original language.
