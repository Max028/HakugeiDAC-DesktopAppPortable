using System.Globalization;

namespace HakugeiDesk;

/// <summary>
/// Every user-visible string. Each T(...) lists the same text in this order:
/// Italian, English, Simplified Chinese, Japanese (first line), French, German, Spanish, Brazilian Portuguese (second line).
/// Priority: --lang=it|en|zh|ja|fr|de|es|pt on the command line, then the language chosen in the app (settings.json),
/// then Windows' display language; anything else falls back to English.
/// Strings are resolved once at startup, so changing language restarts the app.
/// </summary>
public static class L
{
    // Must stay first: static fields initialise in textual order.
    static readonly int Lang = Detect();

    static int Detect()
    {
        var forced = Environment.GetCommandLineArgs()
            .FirstOrDefault(a => a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))?[7..];
        var chosen = Dac.AppSettings.Load().Language;
        var code = (forced ?? (chosen.Length > 0 ? chosen : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)).ToLowerInvariant();
        int index = Array.IndexOf(Dac.AppSettings.Languages, code);
        return index < 0 ? 1 : index;
    }

    /// <summary>Code of the language in use (see AppSettings.Languages).</summary>
    public static string Code => Dac.AppSettings.Languages[Lang];

    static string T(string it, string en, string zh, string ja, string fr, string de, string es, string pt) =>
        Lang switch { 0 => it, 2 => zh, 3 => ja, 4 => fr, 5 => de, 6 => es, 7 => pt, _ => en };

    /// <summary>Tag for the window's xml:lang (glyph forms for Han characters, hyphenation, quotes).</summary>
    public static readonly string Ietf = T("it-IT", "en-US", "zh-CN", "ja-JP", "fr-FR", "de-DE", "es-ES", "pt-BR");

    public static string F(string format, params object[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

    // ---- window ----------------------------------------------------------------------------------
    public static readonly string Minimize = T(
        "Riduci a icona", "Minimize", "最小化", "最小化",
        "Réduire", "Minimieren", "Minimizar", "Minimizar");
    public static readonly string Maximize = T(
        "Ingrandisci", "Maximize", "最大化", "最大化",
        "Agrandir", "Maximieren", "Maximizar", "Maximizar");
    public static readonly string Restore = T(
        "Ripristina", "Restore", "还原", "元に戻す",
        "Restaurer", "Wiederherstellen", "Restaurar", "Restaurar");
    public static readonly string Close = T(
        "Chiudi", "Close", "关闭", "閉じる",
        "Fermer", "Schließen", "Cerrar", "Fechar");
    public static readonly string LanguageTitle = T(
        "Lingua", "Language", "语言", "言語",
        "Langue", "Sprache", "Idioma", "Idioma");
    public static readonly string SystemLanguage = T(
        "Lingua di sistema", "System language", "跟随系统", "システムの言語",
        "Langue du système", "Systemsprache", "Idioma del sistema", "Idioma do sistema");

    public static readonly string ThemeTitle = T(
        "Tema", "Theme", "主题", "テーマ",
        "Thème", "Design", "Tema", "Tema");
    public static readonly string ThemeSystem = T(
        "Tema di sistema", "System theme", "跟随系统", "システムのテーマ",
        "Thème du système", "Systemdesign", "Tema del sistema", "Tema do sistema");
    public static readonly string ThemeLight = T(
        "Chiaro", "Light", "浅色", "ライト",
        "Clair", "Hell", "Claro", "Claro");
    public static readonly string ThemeDark = T(
        "Scuro", "Dark", "深色", "ダーク",
        "Sombre", "Dunkel", "Oscuro", "Escuro");

    // ---- device card ------------------------------------------------------------------------------
    public static readonly string Searching = T(
        "Ricerca del DAC…", "Looking for the DAC…", "正在查找 DAC…", "DAC を検索中…",
        "Recherche du DAC…", "DAC wird gesucht…", "Buscando el DAC…", "Procurando o DAC…");
    public static readonly string ConnectDac = T(
        "Collega l'adattatore HAKUGEI", "Connect the HAKUGEI adapter", "请连接 HAKUGEI 转接器", "HAKUGEI アダプターを接続してください",
        "Branchez l'adaptateur HAKUGEI", "HAKUGEI-Adapter anschließen", "Conecta el adaptador HAKUGEI", "Conecte o adaptador HAKUGEI");
    public static readonly string ReadingSettings = T(
        "Lettura dell'EQ…", "Reading the EQ…", "正在读取 EQ…", "EQ を読み込み中…",
        "Lecture de l'EQ…", "EQ wird gelesen…", "Leyendo el EQ…", "Lendo o EQ…");
    public static readonly string Connected = T(
        "Collegato", "Connected", "已连接", "接続済み",
        "Connecté", "Verbunden", "Conectado", "Conectado");
    public static readonly string Firmware = T(
        "Firmware {0}", "Firmware {0}", "固件 {0}", "ファームウェア {0}",
        "Firmware {0}", "Firmware {0}", "Firmware {0}", "Firmware {0}");
    public static readonly string Simulation = T(
        "Modalità demo: nessun DAC collegato", "Demo mode: no DAC connected", "演示模式：未连接 DAC", "デモモード：DAC 未接続",
        "Mode démo : aucun DAC branché", "Demomodus: kein DAC angeschlossen", "Modo demo: ningún DAC conectado", "Modo demo: nenhum DAC conectado");

    // ---- EQ switch and global gain ----------------------------------------------------------------
    public static readonly string EqTitle = T(
        "Equalizzatore", "Equalizer", "均衡器", "イコライザー",
        "Égaliseur", "Equalizer", "Ecualizador", "Equalizador");
    public static readonly string EqHint = T(
        "Spento, il DAC ignora le cinque bande. Modificare una banda lo accende.",
        "When off, the DAC ignores the five bands. Editing a band turns it on.",
        "关闭时 DAC 忽略五个频段。调整任一频段会将其打开。",
        "オフの間、DAC は 5 つのバンドを無視します。バンドを編集するとオンになります。",
        "Éteint, le DAC ignore les cinq bandes. Modifier une bande l'allume.",
        "Ausgeschaltet ignoriert der DAC die fünf Bänder. Das Bearbeiten eines Bandes schaltet ihn ein.",
        "Apagado, el DAC ignora las cinco bandas. Editar una banda lo enciende.",
        "Desligado, o DAC ignora as cinco bandas. Editar uma banda o liga.");
    public static readonly string GlobalGainTitle = T(
        "Guadagno globale", "Global gain", "全局增益", "グローバルゲイン",
        "Gain global", "Globale Verstärkung", "Ganancia global", "Ganho global");
    public static readonly string GlobalGainHint = T(
        "Guadagno analogico del DAC, da −18 a +3 dB a passi di 1,5 dB.",
        "The DAC's analog gain, −18 to +3 dB in 1.5 dB steps.",
        "DAC 的模拟增益，−18 至 +3 dB，步进 1.5 dB。",
        "DAC のアナログゲイン。−18〜+3 dB、1.5 dB 刻み。",
        "Gain analogique du DAC, de −18 à +3 dB par pas de 1,5 dB.",
        "Analoge Verstärkung des DAC, −18 bis +3 dB in Schritten von 1,5 dB.",
        "Ganancia analógica del DAC, de −18 a +3 dB en pasos de 1,5 dB.",
        "Ganho analógico do DAC, de −18 a +3 dB em passos de 1,5 dB.");
    public static readonly string GlobalGainUnknown = T(
        "Valore sconosciuto: non viene modificato", "Unknown value: left untouched", "未知数值：不作修改", "不明な値：変更しません",
        "Valeur inconnue : laissée telle quelle", "Unbekannter Wert: bleibt unverändert", "Valor desconocido: no se modifica", "Valor desconhecido: não é alterado");

    // ---- response graph and bands -----------------------------------------------------------------
    public static readonly string ResponseTitle = T(
        "Risposta in frequenza", "Frequency response", "频率响应", "周波数特性",
        "Réponse en fréquence", "Frequenzgang", "Respuesta en frecuencia", "Resposta em frequência");
    public static readonly string StreamNote = T(
        "Frequenze per lo stream a {0} kHz impostato in Windows", "Frequencies for the {0} kHz stream set in Windows",
        "频率按 Windows 设置的 {0} kHz 采样率计算", "Windows で設定された {0} kHz のストリームに対する周波数",
        "Fréquences pour le flux à {0} kHz réglé dans Windows", "Frequenzen für den in Windows eingestellten {0}-kHz-Stream",
        "Frecuencias para el flujo de {0} kHz configurado en Windows", "Frequências para o fluxo de {0} kHz definido no Windows");
    public static readonly string StreamNoteAssumed = T(
        "Frequenze per uno stream a {0} kHz (formato di Windows non letto)", "Frequencies for a {0} kHz stream (Windows format not read)",
        "频率按 {0} kHz 采样率计算（未读取到 Windows 格式）", "{0} kHz のストリームを想定した周波数（Windows の形式を取得できません）",
        "Fréquences pour un flux à {0} kHz (format Windows non lu)", "Frequenzen für einen {0}-kHz-Stream (Windows-Format nicht gelesen)",
        "Frecuencias para un flujo de {0} kHz (formato de Windows no leído)", "Frequências para um fluxo de {0} kHz (formato do Windows não lido)");
    public static readonly string StreamHint = T(
        "Il DSP del DAC sposta le bande in proporzione alla frequenza di campionamento: un'app in modalità esclusiva a un'altra frequenza le sente spostate.",
        "The DAC's DSP shifts the bands with the sample rate: an app in exclusive mode at another rate hears them shifted.",
        "DAC 的 DSP 会随采样率移动频段：以其他采样率独占播放的应用会听到偏移后的频段。",
        "DAC の DSP はサンプルレートに比例してバンドを移動させます。別のレートの排他モードのアプリでは位置がずれて聞こえます。",
        "Le DSP du DAC décale les bandes avec la fréquence d'échantillonnage : une app en mode exclusif à une autre fréquence les entend décalées.",
        "Der DSP des DAC verschiebt die Bänder mit der Abtastrate: Eine App im exklusiven Modus mit anderer Rate hört sie verschoben.",
        "El DSP del DAC desplaza las bandas con la frecuencia de muestreo: una app en modo exclusivo a otra frecuencia las oye desplazadas.",
        "O DSP do DAC desloca as bandas com a taxa de amostragem: um app em modo exclusivo em outra taxa as ouve deslocadas.");
    public static readonly string Band = T(
        "Banda {0}", "Band {0}", "频段 {0}", "バンド {0}",
        "Bande {0}", "Band {0}", "Banda {0}", "Banda {0}");
    public static readonly string TypePeak = T(
        "Peak", "Peak", "峰值", "ピーク",
        "Peak", "Peak", "Peak", "Peak");
    public static readonly string TypeLowShelf = T(
        "Low shelf", "Low shelf", "低架", "ローシェルフ",
        "Low shelf", "Low Shelf", "Low shelf", "Low shelf");
    public static readonly string TypeHighShelf = T(
        "High shelf", "High shelf", "高架", "ハイシェルフ",
        "High shelf", "High Shelf", "High shelf", "High shelf");
    public static readonly string FilterTypeName = T(
        "Tipo di filtro", "Filter type", "滤波器类型", "フィルターの種類",
        "Type de filtre", "Filtertyp", "Tipo de filtro", "Tipo de filtro");
    public static readonly string Frequency = T(
        "Frequenza", "Frequency", "频率", "周波数",
        "Fréquence", "Frequenz", "Frecuencia", "Frequência");
    public static readonly string Gain = T(
        "Guadagno", "Gain", "增益", "ゲイン",
        "Gain", "Verstärkung", "Ganancia", "Ganho");
    public static readonly string QName = T(
        "Q", "Q", "Q 值", "Q",
        "Q", "Güte (Q)", "Q", "Q");
    public static readonly string ShelfLimits = T(
        "Shelf: ±6 dB, Q 0,7–1,0", "Shelf: ±6 dB, Q 0.7–1.0", "架式：±6 dB，Q 0.7–1.0", "シェルフ：±6 dB、Q 0.7〜1.0",
        "Shelf : ±6 dB, Q 0,7–1,0", "Shelf: ±6 dB, Q 0,7–1,0", "Shelf: ±6 dB, Q 0,7–1,0", "Shelf: ±6 dB, Q 0,7–1,0");

    // ---- DAC memory -------------------------------------------------------------------------------
    public static readonly string MemoryTitle = T(
        "Memoria del DAC", "DAC memory", "DAC 存储", "DAC のメモリ",
        "Mémoire du DAC", "DAC-Speicher", "Memoria del DAC", "Memória do DAC");
    public static readonly string SaveButton = T(
        "Salva nel DAC", "Save to DAC", "保存到 DAC", "DAC に保存",
        "Enregistrer dans le DAC", "Im DAC speichern", "Guardar en el DAC", "Salvar no DAC");
    public static readonly string FlatButton = T(
        "Bande piatte", "Flat bands", "频段归零", "バンドをフラットに",
        "Bandes à plat", "Bänder flach", "Bandas planas", "Bandas planas");
    public static readonly string FlatHint = T(
        "Riporta le cinque bande ai valori di fabbrica (0 dB).", "Puts the five bands back to the factory values (0 dB).",
        "将五个频段恢复为出厂值（0 dB）。", "5 つのバンドを工場出荷時の値（0 dB）に戻します。",
        "Remet les cinq bandes aux valeurs d'usine (0 dB).", "Setzt die fünf Bänder auf die Werkswerte (0 dB) zurück.",
        "Devuelve las cinco bandas a los valores de fábrica (0 dB).", "Volta as cinco bandas aos valores de fábrica (0 dB).");
    public static readonly string Saving = T(
        "Salvataggio e verifica…", "Saving and verifying…", "正在保存并校验…", "保存して確認中…",
        "Enregistrement et vérification…", "Speichern und prüfen…", "Guardando y verificando…", "Salvando e verificando…");
    public static readonly string Unsaved = T(
        "Modifiche attive ma non salvate: scollegando il DAC si perdono.",
        "Changes are active but not saved: unplugging the DAC loses them.",
        "更改已生效但未保存：拔下 DAC 后将丢失。",
        "変更は有効ですが未保存です。DAC を抜くと失われます。",
        "Modifications actives mais non enregistrées : débrancher le DAC les efface.",
        "Änderungen sind aktiv, aber nicht gespeichert: Beim Abziehen des DAC gehen sie verloren.",
        "Cambios activos pero no guardados: al desconectar el DAC se pierden.",
        "Alterações ativas, mas não salvas: desconectar o DAC as apaga.");
    public static readonly string AllSaved = T(
        "Tutto salvato nel DAC: l'EQ resta anche su altri dispositivi.",
        "Everything is saved in the DAC: the EQ stays on other devices too.",
        "全部已保存在 DAC 中：在其他设备上 EQ 同样有效。",
        "すべて DAC に保存済み：他の機器でも EQ が有効です。",
        "Tout est enregistré dans le DAC : l'EQ reste aussi sur d'autres appareils.",
        "Alles ist im DAC gespeichert: Der EQ bleibt auch an anderen Geräten erhalten.",
        "Todo guardado en el DAC: el EQ se mantiene también en otros dispositivos.",
        "Tudo salvo no DAC: o EQ continua também em outros aparelhos.");
    public static readonly string NoChanges = T(
        "Nessuna modifica in questa sessione. Salva per rendere permanente l'EQ attivo ora.",
        "No changes in this session. Save to make the EQ active now permanent.",
        "本次会话没有更改。保存即可将当前生效的 EQ 永久保留。",
        "このセッションでの変更はありません。保存すると現在有効な EQ が保持されます。",
        "Aucune modification dans cette session. Enregistrez pour rendre permanent l'EQ actif.",
        "Keine Änderungen in dieser Sitzung. Speichern macht den aktiven EQ dauerhaft.",
        "Sin cambios en esta sesión. Guarda para conservar el EQ activo ahora.",
        "Nenhuma alteração nesta sessão. Salve para manter o EQ ativo agora.");
    public static readonly string SaveHint = T(
        "Durante il salvataggio il DAC si scollega per circa un secondo e l'audio si interrompe.",
        "While saving, the DAC disconnects for about a second and the sound stops.",
        "保存时 DAC 会断开约一秒，声音会中断。",
        "保存中は DAC が約 1 秒切断され、音が途切れます。",
        "Pendant l'enregistrement, le DAC se déconnecte environ une seconde et le son s'interrompt.",
        "Beim Speichern trennt sich der DAC etwa eine Sekunde lang und der Ton setzt aus.",
        "Al guardar, el DAC se desconecta un segundo y el sonido se corta.",
        "Ao salvar, o DAC se desconecta por cerca de um segundo e o som para.");
    public static readonly string QuitUnsavedTitle = T(
        "Modifiche non salvate", "Unsaved changes", "未保存的更改", "未保存の変更",
        "Modifications non enregistrées", "Nicht gespeicherte Änderungen", "Cambios sin guardar", "Alterações não salvas");
    public static readonly string QuitUnsavedText = T(
        "L'EQ attuale non è salvato nel DAC e si perde scollegandolo. Salvarlo prima di uscire?",
        "The current EQ is not saved in the DAC and is lost when it is unplugged. Save it before quitting?",
        "当前 EQ 尚未保存到 DAC，拔下后将丢失。退出前保存吗？",
        "現在の EQ は DAC に保存されておらず、抜くと失われます。終了する前に保存しますか？",
        "L'EQ actuel n'est pas enregistré dans le DAC et sera perdu au débranchement. L'enregistrer avant de quitter ?",
        "Der aktuelle EQ ist nicht im DAC gespeichert und geht beim Abziehen verloren. Vor dem Beenden speichern?",
        "El EQ actual no está guardado en el DAC y se pierde al desconectarlo. ¿Guardarlo antes de salir?",
        "O EQ atual não está salvo no DAC e se perde ao desconectá-lo. Salvar antes de sair?");

    // ---- errors -----------------------------------------------------------------------------------
    public static readonly string ErrHidBusy = T(
        "Il DAC è in uso da un'altra app che ne blocca il controllo. Chiudila e riprova.",
        "Another app is holding the DAC's control interface. Close it and try again.",
        "另一个应用占用了 DAC 的控制接口。请关闭该应用后重试。",
        "別のアプリが DAC の制御インターフェースを使用中です。そのアプリを閉じてから再試行してください。",
        "Une autre app bloque l'interface de contrôle du DAC. Fermez-la et réessayez.",
        "Eine andere App belegt die Steuerschnittstelle des DAC. Schließen Sie sie und versuchen Sie es erneut.",
        "Otra app está usando la interfaz de control del DAC. Ciérrala y vuelve a intentarlo.",
        "Outro app está usando a interface de controle do DAC. Feche-o e tente de novo.");
    public static readonly string ErrNotCompatible = T(
        "Il DAC ha risposto in modo inatteso: per sicurezza non viene controllato.",
        "The DAC answered unexpectedly: it is left alone to be safe.",
        "DAC 的响应不符合预期：为安全起见不进行控制。",
        "DAC の応答が想定外です。安全のため操作しません。",
        "Le DAC a répondu de façon inattendue : par sécurité, il n'est pas piloté.",
        "Der DAC hat unerwartet geantwortet: Sicherheitshalber wird er nicht gesteuert.",
        "El DAC respondió de forma inesperada: por seguridad no se controla.",
        "O DAC respondeu de forma inesperada: por segurança, não é controlado.");
    public static readonly string ErrUnknownFilter = T(
        "Il DAC riporta un tipo di filtro sconosciuto ({0}).", "The DAC reports an unknown filter type ({0}).",
        "DAC 报告了未知的滤波器类型（{0}）。", "DAC が不明なフィルターの種類（{0}）を返しました。",
        "Le DAC indique un type de filtre inconnu ({0}).", "Der DAC meldet einen unbekannten Filtertyp ({0}).",
        "El DAC indica un tipo de filtro desconocido ({0}).", "O DAC informa um tipo de filtro desconhecido ({0}).");
    public static readonly string ErrNoReply = T(
        "Il DAC non ha risposto (registro 0x{0:X2}).", "The DAC did not answer (register 0x{0:X2}).",
        "DAC 无响应（寄存器 0x{0:X2}）。", "DAC が応答しませんでした（レジスタ 0x{0:X2}）。",
        "Le DAC n'a pas répondu (registre 0x{0:X2}).", "Der DAC hat nicht geantwortet (Register 0x{0:X2}).",
        "El DAC no respondió (registro 0x{0:X2}).", "O DAC não respondeu (registrador 0x{0:X2}).");
    public static readonly string ErrNotAcknowledged = T(
        "Il DAC non ha confermato la scrittura (registro 0x{0:X2}).", "The DAC did not confirm the write (register 0x{0:X2}).",
        "DAC 未确认写入（寄存器 0x{0:X2}）。", "DAC が書き込みを確認しませんでした（レジスタ 0x{0:X2}）。",
        "Le DAC n'a pas confirmé l'écriture (registre 0x{0:X2}).", "Der DAC hat das Schreiben nicht bestätigt (Register 0x{0:X2}).",
        "El DAC no confirmó la escritura (registro 0x{0:X2}).", "O DAC não confirmou a gravação (registrador 0x{0:X2}).");
    public static readonly string ErrReadBack = T(
        "La rilettura non corrisponde al valore scritto (registro 0x{0:X2}).", "The read-back differs from the value written (register 0x{0:X2}).",
        "回读值与写入值不一致（寄存器 0x{0:X2}）。", "読み戻した値が書き込んだ値と異なります（レジスタ 0x{0:X2}）。",
        "La relecture diffère de la valeur écrite (registre 0x{0:X2}).", "Der zurückgelesene Wert weicht vom geschriebenen ab (Register 0x{0:X2}).",
        "La relectura no coincide con el valor escrito (registro 0x{0:X2}).", "A releitura difere do valor gravado (registrador 0x{0:X2}).");
    public static readonly string ErrDisconnected = T(
        "DAC scollegato.", "DAC disconnected.", "DAC 已断开。", "DAC が切断されました。",
        "DAC débranché.", "DAC getrennt.", "DAC desconectado.", "DAC desconectado.");
    public static readonly string ErrConnectionLost = T(
        "Connessione persa: {0}", "Connection lost: {0}", "连接已断开：{0}", "接続が切れました：{0}",
        "Connexion perdue : {0}", "Verbindung verloren: {0}", "Conexión perdida: {0}", "Conexão perdida: {0}");
    public static readonly string ErrConnectFirst = T(
        "Collega prima il DAC.", "Connect the DAC first.", "请先连接 DAC。", "先に DAC を接続してください。",
        "Branchez d'abord le DAC.", "Schließen Sie zuerst den DAC an.", "Conecta primero el DAC.", "Conecte o DAC primeiro.");
    public static readonly string ErrNotBackAfterSave = T(
        "Il DAC non è tornato dopo il salvataggio. Scollegalo e ricollegalo.",
        "The DAC did not come back after saving. Unplug it and plug it in again.",
        "保存后 DAC 未重新连接。请拔下后重新插入。",
        "保存後に DAC が戻りませんでした。抜き差ししてください。",
        "Le DAC n'est pas revenu après l'enregistrement. Débranchez-le puis rebranchez-le.",
        "Der DAC ist nach dem Speichern nicht zurückgekehrt. Ziehen Sie ihn ab und schließen Sie ihn wieder an.",
        "El DAC no volvió tras guardar. Desconéctalo y vuelve a conectarlo.",
        "O DAC não voltou após salvar. Desconecte e conecte de novo.");
    public static readonly string ErrSaveMismatch = T(
        "Dopo il salvataggio il DAC riporta valori diversi da quelli salvati: ora vengono mostrati quelli letti.",
        "After saving, the DAC reports values other than those saved: the values read are shown now.",
        "保存后 DAC 返回的数值与保存的不一致：现在显示读取到的数值。",
        "保存後、DAC の値が保存した値と異なります。読み取った値を表示しています。",
        "Après l'enregistrement, le DAC indique d'autres valeurs : les valeurs lues sont affichées.",
        "Nach dem Speichern meldet der DAC andere Werte als gespeichert: Angezeigt werden jetzt die gelesenen Werte.",
        "Tras guardar, el DAC indica valores distintos de los guardados: ahora se muestran los leídos.",
        "Após salvar, o DAC informa valores diferentes dos salvos: agora são mostrados os valores lidos.");
    public static readonly string ErrSaveSettings = T(
        "Impossibile salvare le impostazioni: {0}", "Could not save settings: {0}", "无法保存设置：{0}", "設定を保存できませんでした：{0}",
        "Impossible d'enregistrer les réglages : {0}", "Einstellungen konnten nicht gespeichert werden: {0}",
        "No se pudieron guardar los ajustes: {0}", "Não foi possível salvar as configurações: {0}");
}
