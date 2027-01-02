Object.assign(languages,{it:"Italiano",pt:"Português",pl:"Polski",ja:"日本語"});
for(const row of `mods|Ordine mod|Ordem dos mods|Kolejność modów|読み込み順
multi|Multigiocatore|Multijogador|Gra wieloosobowa|マルチプレイ
diagnostics|Diagnostica|Diagnóstico|Diagnostyka|診断
settings|Impostazioni|Configurações|Ustawienia|設定
profile|Profilo|Perfil|Profil|プロファイル
official|Ufficiale|Oficial|Oficjalna|公式
extended|Estesa|Estendida|Rozszerzona|拡張
edit|Profilo personale|Perfil personalizado|Własny profil|カスタム設定
scan|Controlla ordine|Verificar ordem|Sprawdź kolejność|順序を確認
filter|Cerca mod|Procurar mod|Szukaj moda|MODを検索
item|Mod|Mod|Mod|MOD
current|Attuale|Atual|Teraz|現在
status|File locali|Ficheiros locais|Pliki lokalne|ローカルファイル
deep|Verifica file|Verificar arquivos|Sprawdź pliki|ファイルの検証
live|Verifica su Steam|Consultar Steam|Sprawdź na Steam|Steamで確認
force|Forza download|Forçar download|Wymuś pobieranie|強制ダウンロード
apply|Applica ordine|Aplicar ordem|Zastosuj|順序を適用
compareHint|Confronta i codici dei due PC. Indicano solo le versioni e l’ordine previsto.|Compare os códigos dos dois PCs. Cobrem apenas as versões e a ordem prevista.|Porównaj kody obu komputerów. Uwzględniają tylko wersje i kolejność docelową.|両方のPCでコードを比較します。バージョンと適用予定の順序のみを確認します。
peer|Codice amico|Código do amigo|Kod znajomego|フレンドのコード
same|Codici uguali|Códigos iguais|Zgodne kody|一致
different|Codici diversi|Códigos diferentes|Różne kody|不一致
extras|Altre mod attive|Outros mods ativos|Inne aktywne mody|有効な他のMOD
conflicts|File sovrapposti|Arquivos sobrepostos|Wspólne pliki|重複ファイル
hint|I percorsi condivisi possono essere intenzionali. Prevale la prima mod. Patch escluse.|Os caminhos comuns podem ser intencionais. O primeiro mod tem prioridade. Patches excluídos.|Wspólne ścieżki mogą być zamierzone. Pierwszy mod ma priorytet. Pominięto łatki.|重複が意図的な場合もあります。先頭のMODが優先されます。パッチは対象外です。
logs|Registri di Gladius|Registros de Gladius|Dzienniki Gladius|Gladiusのログ
read|Avvisi recenti|Avisos recentes|Ostatnie ostrzeżenia|最近の警告
paths|Cartelle|Pastas|Foldery|フォルダー
roots|Cartelle Workshop che terminano in 489630, una per riga|Pastas do Workshop que terminam em 489630, uma por linha|Foldery Workshop z końcówką 489630, jeden w wierszu|末尾が489630のWorkshopフォルダーを1行ずつ入力
detect|Rileva di nuovo|Detectar novamente|Wykryj ponownie|再検出
remember|Salva cartelle|Salvar pastas|Zapisz foldery|フォルダーを保存
backups|Backup dell’ordine|Cópias da ordem|Kopie kolejności|順序のバックアップ
restore|Ripristina|Restaurar|Przywróć|復元
updates|Aggiornamenti|Atualizações|Aktualizacje|更新
catalog|Aggiorna catalogo|Atualizar catálogo|Odśwież katalog|カタログを更新
upgrade|Aggiorna Manager|Atualizar Manager|Aktualizuj aplikację|アプリを更新
auto|Cerca aggiornamenti all’avvio|Verificar atualizações ao iniciar|Sprawdzaj aktualizacje przy starcie|起動時に更新を確認
cancel|Annulla|Cancelar|Anuluj|キャンセル
confirm|Conferma|Confirmar|Potwierdź|確認
busy|Chiudi Gladius o attendi.|Feche o Gladius ou aguarde.|Zamknij Gladius lub poczekaj.|ゲームを終了するか、お待ちください。
working|Verifica in corso…|Verificando…|Sprawdzanie…|確認中…
ok|Aggiornato|Atualizado|Aktualny|最新
ready|Ordine corretto|Ordem correta|Prawidłowa kolejność|順序は正常です
changed|Ordine da correggere|Corrigir ordem|Popraw kolejność|順序の修正が必要です
blocked|Da verificare|Verificar|Do sprawdzenia|要確認
missing|Mancante|Ausente|Brak|未インストール
duplicate|Due copie|Duas cópias|Dwie kopie|重複インストール
damaged|Incompleto o alterato|Incompleto ou alterado|Niepełny lub zmieniony|不足または変更あり
newer|Più recente del catalogo|Mais recente que o catálogo|Nowszy niż katalog|カタログより新しい
acf|Cache Steam incompleta|Cache do Steam incompleto|Niepełna pamięć Steam|Steamキャッシュ不足
old|Obsoleto|Desatualizado|Nieaktualny|古いバージョン
mismatch|Manifesto diverso|Manifesto diferente|Inny manifest|マニフェスト不一致
download|Aggiornamento disponibile|Atualização disponível|Dostępna aktualizacja|更新あり
queued|Richiesto|Solicitado|Zlecono|要求済み
failed|Errore|Falha|Błąd|失敗
unavailable|Non disponibile|Indisponível|Niedostępny|利用不可
unsubscribed|Non iscritto|Sem inscrição|Brak subskrypcji|未購読
downloading|Download in corso|Baixando|Pobieranie|ダウンロード中
unknown|Non verificato|Não verificado|Nie sprawdzono|未確認
stale|Ripeti la verifica prima di applicare.|Verifique novamente antes de aplicar.|Sprawdź ponownie przed zastosowaniem.|適用前にもう一度確認してください。
config|Seleziona Gladius.xml nelle impostazioni.|Selecione Gladius.xml nas configurações.|Wskaż Gladius.xml w ustawieniach.|設定でGladius.xmlを選択してください。
xml|Configurazione non valida|Configuração inválida|Błędna konfiguracja|無効な設定
path|Cartella non valida|Pasta inválida|Błędny folder|無効なフォルダー
steam|Accedi a Steam e chiudi Gladius.|Entre no Steam e feche o Gladius.|Zaloguj się do Steam i zamknij Gladius.|Steamにログインし、Gladiusを終了してください。
disable|Saranno disattivate|Serão desativados|Zostaną wyłączone|無効にするMOD
warning|Steam può sospendere altri download.|O Steam pode pausar outros downloads.|Steam może wstrzymać inne pobieranie.|Steamでほかのダウンロードが一時停止することがあります。
saved|Salvato|Salvo|Zapisano|保存しました
remove|Elimina profilo|Excluir perfil|Usuń profil|プロファイルを削除
signed|Questa versione si aggiorna manualmente su GitHub.|Atualize esta versão manualmente pelo GitHub.|Tę wersję aktualizuje się ręcznie na GitHubie.|このバージョンはGitHubから手動で更新してください。
installed|Installato|Instalado|Zainstalowano|インストール済み`.split("\n")){
 const [key,...values]=row.split("|");strings[key].push(...values)
}

strings.inventory=['Files found','Fichiers trouvés','Gefundene Dateien','Archivos encontrados','Найдено файлов','已找到文件','File trovati','Arquivos encontrados','Znalezione pliki','検出ファイル'];
strings.checked=['Files verified','Fichiers contrôlés','Geprüfte Dateien','Archivos verificados','Проверено файлов','已检查文件','File verificati','Arquivos verificados','Sprawdzone pliki','確認済みファイル'];
