const languages={en:"English",fr:"Français",de:"Deutsch",es:"Español",ru:"Русский",zh:"简体中文"};
const strings=Object.fromEntries(`mods|Load order|Ordre des mods|Ladereihenfolge|Orden de carga|Порядок модов|加载顺序
multi|Multiplayer|Multijoueur|Mehrspieler|Multijugador|Сетевая игра|多人游戏
diagnostics|Diagnostics|Diagnostic|Diagnose|Diagnóstico|Диагностика|诊断
settings|Settings|Réglages|Einstellungen|Ajustes|Настройки|设置
profile|Profile|Profil|Profil|Perfil|Профиль|配置
official|Official|Officielle|Offiziell|Oficial|Основная|官方
extended|Extended|Étendue|Erweitert|Ampliada|Расширенная|扩展
edit|Custom profile|Profil personnalisé|Eigenes Profil|Perfil personalizado|Свой профиль|自定义配置
scan|Check order|Vérifier l’ordre|Reihenfolge prüfen|Verificar orden|Проверить порядок|检查顺序
filter|Find a mod|Rechercher un mod|Mod suchen|Buscar mod|Найти мод|搜索模组
item|Mod|Mod|Mod|Mod|Мод|模组
current|Current|Actuel|Aktuell|Actual|Сейчас|当前
status|Local files|Fichiers locaux|Lokale Dateien|Archivos locales|Локальные файлы|本地文件
deep|Verify files|Vérifier les fichiers|Dateien prüfen|Verificar archivos|Проверить файлы|校验文件
live|Check Steam|Vérifier sur Steam|Steam prüfen|Consultar Steam|Проверить в Steam|检查 Steam
force|Force download|Forcer le téléchargement|Download anfordern|Forzar descarga|Загрузить сейчас|强制下载
apply|Apply order|Appliquer l’ordre|Übernehmen|Aplicar orden|Применить|应用顺序
compareHint|Check both PCs and compare the codes. They cover versions and target order only.|Vérifie les deux PC et compare les codes. Ils couvrent les versions et l’ordre cible uniquement.|Codes beider PCs vergleichen. Sie prüfen nur Versionen und Zielreihenfolge.|Compara los códigos de ambos equipos. Solo cubren versiones y orden previsto.|Сравните коды на двух ПК. Учитываются версии и целевой порядок.|比较两台电脑的代码。仅核对版本及目标顺序。
peer|Friend’s code|Code d’un ami|Code des Mitspielers|Código de un amigo|Код друга|好友代码
same|Same code|Codes identiques|Gleicher Code|Coinciden|Совпадают|相同
different|Different codes|Codes différents|Andere Codes|Distintos|Различаются|不同
extras|Other active mods|Autres mods actifs|Weitere aktive Mods|Otros mods activos|Другие активные моды|其他已启用模组
conflicts|File overlaps|Fichiers en commun|Dateiüberschneidungen|Archivos compartidos|Совпадения файлов|文件重叠
hint|Shared paths can be intentional. The first mod has priority. Patch files are excluded.|Un même chemin peut être volontaire. Le premier mod est prioritaire. Les patchs sont exclus.|Gleiche Pfade können beabsichtigt sein. Der erste Mod hat Vorrang. Patches sind ausgenommen.|Las coincidencias pueden ser intencionadas. El primer mod tiene prioridad. Se excluyen parches.|Совпадения возможны. Первый мод важнее. Патчи исключены.|相同路径可能符合预期。首个模组优先，不含补丁。
logs|Gladius logs|Journaux de Gladius|Gladius-Protokolle|Registros de Gladius|Журналы Gladius|游戏日志
read|Show recent issues|Voir les alertes récentes|Warnungen anzeigen|Ver alertas recientes|Последние ошибки|近期警告
paths|Folders|Dossiers|Ordner|Carpetas|Папки|目录
roots|Workshop folders ending in 489630, one per line|Dossiers Workshop terminés par 489630, un par ligne|Workshop-Ordner mit Endung 489630, einer pro Zeile|Carpetas de Workshop acabadas en 489630, una por línea|Папки Workshop с именем 489630, по одной в строке|Workshop 目录以 489630 结尾，每行一个
detect|Detect again|Détecter à nouveau|Neu erkennen|Detectar de nuevo|Найти снова|重新检测
remember|Save folders|Mémoriser les dossiers|Ordner speichern|Guardar carpetas|Сохранить папки|保存目录
backups|Load order backups|Sauvegardes de l’ordre|Sicherungen|Copias del orden|Резервные копии|顺序备份
restore|Restore|Restaurer|Wiederherstellen|Restaurar|Восстановить|恢复
updates|Updates|Mises à jour|Updates|Actualizaciones|Обновления|更新
catalog|Refresh catalogue|Actualiser le catalogue|Katalog aktualisieren|Actualizar catálogo|Обновить каталог|更新目录
upgrade|Update Manager|Mettre à jour le Manager|Manager aktualisieren|Actualizar Manager|Обновить Manager|更新管理器
auto|Check for updates at startup|Vérifier les mises à jour au démarrage|Beim Start nach Updates suchen|Buscar actualizaciones al inicio|Проверять обновления при запуске|启动时检查更新
cancel|Cancel|Annuler|Abbrechen|Cancelar|Отмена|取消
confirm|Confirm|Confirmer|Bestätigen|Confirmar|Подтвердить|确认
busy|Close Gladius or wait for the current task.|Ferme Gladius ou attends la fin de la tâche.|Gladius schließen oder warten.|Cierra Gladius o espera.|Закройте Gladius или подождите.|请关闭游戏或稍候。
working|Checking…|Vérification en cours…|Prüfung läuft…|Verificando…|Проверка…|正在检查…
ok|Up to date|À jour|Aktuell|Al día|Актуально|已更新
ready|Order correct|Ordre conforme|Reihenfolge korrekt|Orden correcto|Порядок верен|顺序正确
changed|Order needs fixing|Ordre à corriger|Reihenfolge ändern|Corregir orden|Измените порядок|需要调整顺序
blocked|Needs attention|À vérifier|Prüfung nötig|Revisar|Нужна проверка|需检查
missing|Missing|Absent|Fehlt|Falta|Отсутствует|缺失
duplicate|Two copies|Deux copies|Zwei Kopien|Dos copias|Две копии|重复安装
damaged|Incomplete or altered|Incomplet ou modifié|Unvollständig oder geändert|Incompleto o alterado|Изменено или неполно|文件异常
newer|Newer than catalogue|Plus récent que le catalogue|Neuer als Katalog|Posterior al catálogo|Новее каталога|比目录更新
acf|Steam cache incomplete|Cache Steam incomplet|Steam-Cache unvollständig|Caché incompleta|Неполный кеш Steam|缓存不完整
old|Out of date|Obsolète|Veraltet|Antiguo|Устарело|已过期
mismatch|Different manifest|Manifeste différent|Anderes Manifest|Manifiesto distinto|Другой манифест|清单不一致
download|Update available|Mise à jour disponible|Update verfügbar|Actualización disponible|Есть обновление|可更新
queued|Requested|Demandé|Angefordert|Solicitado|Запрошено|已请求
failed|Failed|Échec|Fehler|Error|Ошибка|失败
unavailable|Unavailable|Indisponible|Nicht verfügbar|No disponible|Недоступно|不可用
unsubscribed|Not subscribed|Non abonné|Nicht abonniert|Sin suscripción|Нет подписки|未订阅
downloading|Downloading|Téléchargement|Wird geladen|Descargando|Загрузка|下载中
unknown|Unverified|Non vérifié|Ungeprüft|Sin verificar|Не проверено|未验证
stale|Check again before applying.|Relance la vérification avant d’appliquer.|Vorher erneut prüfen.|Vuelve a verificar.|Повторите проверку.|请重新检查。
config|Select Gladius.xml in Settings.|Indique Gladius.xml dans les réglages.|Gladius.xml in Einstellungen wählen.|Elige Gladius.xml en Ajustes.|Укажите Gladius.xml в настройках.|在设置中选择 Gladius.xml。
xml|Invalid configuration|Configuration invalide|Ungültige Konfiguration|Configuración inválida|Неверная конфигурация|配置无效
path|Invalid folder|Dossier invalide|Ungültiger Ordner|Carpeta no válida|Неверная папка|无效目录
steam|Sign into Steam and close Gladius.|Connecte-toi à Steam et ferme Gladius.|Steam anmelden und Gladius schließen.|Inicia Steam y cierra Gladius.|Войдите в Steam и закройте Gladius.|请登录 Steam 并关闭游戏。
disable|Will be disabled|Seront désactivés|Wird deaktiviert|Se desactivarán|Будут отключены|将禁用
warning|Steam may pause other downloads.|Steam peut suspendre les autres téléchargements.|Steam kann andere Downloads pausieren.|Steam puede pausar otras descargas.|Steam может приостановить другие загрузки.|Steam 可能暂停其他下载。
saved|Saved|Enregistré|Gespeichert|Guardado|Сохранено|已保存
remove|Delete profile|Supprimer le profil|Profil löschen|Borrar perfil|Удалить профиль|删除配置
signed|This build uses manual updates on GitHub.|Cette version se met à jour manuellement sur GitHub.|Manuelles Update über GitHub.|Actualización manual en GitHub.|Ручное обновление на GitHub.|此版本需在 GitHub 手动更新。
installed|Installed|Installé|Installiert|Instalado|Установлено|已安装`.split("\n").map(line=>{const [key,...v]=line.split("|");return [key,v]}));
