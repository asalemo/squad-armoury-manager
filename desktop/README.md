# Squad Armoury Manager 2.0

## Français

Version 2.0.0 pour Windows, Linux et macOS avec le catalogue Wildlands T74 du Manager 1.3.4. Linux x64 nécessite GTK 3 et WebKitGTK 4.1. Sur Mac, choisir arm64 pour Apple Silicon ou x86_64 pour Intel. Les exécutables Mac ne sont pas notariés. La présence du Manager ne garantit pas la disponibilité de Gladius pour macOS. Les chemins Windows des préfixes Proton restent protégés contre une réécriture en chemins Unix. Décompresser le dossier complet et garder la bibliothèque Steam à côté du programme. Sous Windows x64, WebView2 doit être présent. L’exécutable Windows est non signé. Il ne faut rien installer dans les dossiers du jeu.

1. Choisir Officielle (14) ou Étendue (29) et cliquer sur Vérifier l’ordre. Si nécessaire, sélectionner Configuration/Gladius.xml et les dossiers steamapps/workshop/content/489630 dans Réglages. Chaque ligne doit désigner une bibliothèque différente. Les dossiers ne sont mémorisés que sur demande.
2. Vérifier les fichiers compare les empreintes des douze modules du projet. Les autres mods sont contrôlés par leur dossier Data et leur version Steam. Diagnostic indique les chemins qui se chevauchent dans l’ordre proposé. Un remplacement peut être intentionnel. Les fichiers .patch et .ext ne sont pas analysés sémantiquement. Les alertes des journaux restent sur la machine.
3. Fermer Gladius avant de consulter Steam. Steam peut brièvement afficher un statut en jeu. Le Manager interroge le client local pour les articles accessibles au compte. Pour les téléchargements, confirmer la liste puis relancer Vérifier sur Steam une fois le transfert terminé. Le Manager ne souscrit à aucun mod. Une demande acceptée par Steam ne garantit pas la fin du transfert.
4. Appliquer l’ordre affiche les modifications pour confirmation. Les copies locales gérées et les articles de la collection non retenus sont désactivés. Les mods tiers hors catalogue conservent leur état. Une sauvegarde de Gladius.xml précède toute écriture dans SquadArmoury-Backups/ModOrder. Restaurer ne reprend que les deux listes de mods.
5. Pour le multijoueur, appliquer l’ordre et vérifier les fichiers sur chaque poste avant de comparer les codes. Le code reprend les identifiants et manifestes Steam dans l’ordre cible. Les mods supplémentaires empêchent son affichage. Un même code ne garantit pas une partie sans désynchronisation.
6. Profil personnalisé conserve la base officielle et permet de choisir les ajouts de la collection étendue. Compat 17 exige tous les ajouts. Les profils et la langue sont enregistrés dans le stockage local du Manager.
7. Actualiser le catalogue récupère le fichier public du dépôt via HTTPS. La vérification automatique au démarrage est facultative. Le programme Windows fourni ici utilise les mises à jour manuelles de l’application. La mise à jour intégrée nécessite une compilation avec clé publique et des paquets signés.

La détection Linux vise la version native et Steam Deck en mode bureau. Pour un jeu exécuté dans Proton, ne pas appliquer un profil natif à un fichier de configuration utilisant des chemins Windows. Utiliser le Manager Windows dans le même environnement. Aucune validation en jeu n’a été effectuée.

## English

Extract all files together. Keep the Steam runtime alongside the application. On Linux and macOS run `./squad-armoury-manager` from the extracted directory. Linux requires GTK 3 and WebKitGTK 4.1. Mac binaries are not notarized. Close Gladius before using Steam, applying changes or restoring a backup. Choose Official or Extended, check the order, then verify the files. Review each proposed change before confirming. Settings accepts absolute configuration and Workshop paths. Restoring a backup only restores mod lists. Online checks contact the signed-in Steam client, which may display a game status. Recheck after downloads finish. No subscriptions are changed. Catalogue refresh is optional. This portable build uses manual application updates.

## Build and verification

Run from the desktop directory with the parent build/catalogue.gz present. Use a current stable Rust toolchain, Python 3.10+ and native Tauri 2 prerequisites. On this workstation wrap heavy commands with the shared background.py launcher.

- cargo test --locked
- cargo clippy --locked --all-targets -- -D warnings
- node tests/ui.cjs with Playwright available and Chromium installed. CHROMIUM_PATH can override the browser path. Uses an ephemeral loopback server and a mocked IPC bridge.
- python package.py produces a native ZIP in target/distribution, resolves the Steam runtime from Cargo build messages and runs --self-check inside a disposable staging directory. This check reads embedded assets and catalogue only.
- python package.py --bundle additionally invokes cargo-tauri 2 on the native host. Windows targets NSIS, Linux targets deb and AppImage, macOS targets app and dmg. Apple signing and notarization are separate release steps. Validate the Steam runtime and its redistribution terms before public distribution.
- To enable integrated app updates, supply SA_UPDATE_KEY with the Tauri public key at compile time. Supply TAURI_SIGNING_PRIVATE_KEY only to the release builder. Publish signed assets and latest.json with the platform URLs, signatures and version in a future GitHub release. Never commit the private key. For signed installer builds, startup checks default to on. Installation always requires confirmation, including after a startup check. Run node tests/updates.cjs to check these flows with a simulated release.
- The catalogue source is build/catalogue.gz on the main branch of asalemo/squad-armoury-manager. Refresh accepts the same item identities and nondecreasing revision dates. A change to collection membership requires a new application build.
- To add a language, append its BCP 47 code and native label to languages in ui/more.js, add a final translation column to each row and rerun the UI tests. Missing translations fall back to English. Steam titles, raw log text and native error messages keep their original language.
