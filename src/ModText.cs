using System.Collections.Generic;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;

namespace StS2UnDoFloor;

/// <summary>
/// The mod's own user-facing text, in the languages the game ships with.
/// <para>
/// The language follows the game's setting (<see cref="LocManager.Language"/>, a three-letter code such as
/// <c>eng</c> or <c>kor</c>); anything the mod has no entry for falls back to English. Words the game already
/// translates — the act number, the room type, "Cancel" — are read from the game's own loc tables through
/// <see cref="GameText"/> so they always match the rest of the UI, with a hard-coded fallback in case a game
/// update moves the key.
/// </para>
/// <para>
/// Translations are filled per language below. A new language only needs a dictionary added to
/// <see cref="ByLanguage"/>; a missing key silently uses the English one.
/// </para>
/// </summary>
public static class ModText
{
    // Keys. Every value is a composition format: {0}/{1} are filled in by the helpers at the bottom of this file.
    private const string KeyPreviousAct = "previousAct";
    private const string KeyNextAct = "nextAct";
    private const string KeyPastAct = "pastAct";
    private const string KeyFloor = "floor";
    private const string KeyRewindBody = "rewindBody";
    private const string KeyJumpBody = "jumpBody";
    private const string KeyTravelHere = "travelHere";
    private const string KeyRedoFloor = "redoFloor";
    private const string KeyKeepResult = "keepResult";
    private const string KeyCancel = "cancel";
    private const string KeyCountAsLoss = "countAsLoss";
    private const string KeyKeepResultBlitz = "keepResultBlitz";
    private const string KeySettingNote = "settingNote";
    private const string KeyRunCountsAsLoss = "runCountsAsLoss";
    private const string KeyCountThisRun = "countThisRun";
    private const string KeyRewindCountsAsLoss = "rewindCountsAsLoss";
    private const string KeyRecordedAsLoss = "recordedAsLoss";
    private const string KeyDiscardLater = "discardLater";
    private const string KeyShowCheckpoints = "showCheckpoints";

    private static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        [KeyPreviousAct] = "Previous act",
        [KeyNextAct] = "Next act",
        [KeyPastAct] = "{0} (past)",
        [KeyFloor] = "Floor {0}",
        [KeyRewindBody] = "Go back to {0}, {1}?\nLater floors stay available as another timeline.",
        [KeyJumpBody] = "Jump to {0}, {1} of an earlier timeline?\nYour current path stays available too.",
        [KeyTravelHere] = "Travel here",
        [KeyRedoFloor] = "Redo this floor",
        [KeyKeepResult] = "Keep result, re-pick path",
        [KeyCancel] = "Cancel",
        [KeyCountAsLoss] = "Count rewound runs as losses",
        [KeyKeepResultBlitz] = "Keep result, continue",
        [KeySettingNote] = "Default for the rewind dialog's checkbox. A rewind made with it ticked records that run as a loss, even a run already in progress.",
        [KeyRewindCountsAsLoss] = "Rewinding will record this run as a loss.",
        [KeyRecordedAsLoss] = "This run was recorded as a loss because a rewind was used.",
        [KeyRunCountsAsLoss] = "This run was rewound and will be recorded as a loss.",
        [KeyCountThisRun] = "Count this run as a loss",
        [KeyDiscardLater] = "Erase later floors from the records",
        [KeyShowCheckpoints] = "Show restore points"
    };

    private static readonly Dictionary<string, Dictionary<string, string>> ByLanguage =
        new Dictionary<string, Dictionary<string, string>>
        {
            ["eng"] = English,

            ["zhs"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "上一阶段",
                [KeyNextAct] = "下一阶段",
                [KeyPastAct] = "{0}（过去）",
                [KeyFloor] = "第{0}层",
                [KeyRewindBody] = "返回{0} {1}？\n之后的楼层会作为另一条时间线保留。",
                [KeyJumpBody] = "跳转到旧时间线的{0} {1}？\n当前路线同样会保留。",
                [KeyTravelHere] = "前往此处",
                [KeyRedoFloor] = "重玩此层",
                [KeyKeepResult] = "保留结果，重选路线",
                [KeyCancel] = "取消",
                [KeyCountAsLoss] = "使用过回溯的对局记为失败",
                [KeyKeepResultBlitz] = "保留结果，继续",
                [KeySettingNote] = "回溯对话框中复选框的默认值。勾选时回溯，该局将记为失败，进行中的对局也一样。",
                [KeyRewindCountsAsLoss] = "回溯后，本局将记为失败。",
                [KeyRecordedAsLoss] = "由于使用了回溯，本局记为失败。",
                [KeyRunCountsAsLoss] = "本局已使用回溯，将记为失败。",
                [KeyCountThisRun] = "将本局记为失败",
                [KeyDiscardLater] = "删除之后楼层的记录",
                [KeyShowCheckpoints] = "显示回溯点"
            },

            ["zht"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "上一幕",
                [KeyNextAct] = "下一幕",
                [KeyPastAct] = "{0}（過去）",
                [KeyFloor] = "第 {0} 層",
                [KeyRewindBody] = "返回{0} {1}？\n之後的樓層會保留為另一條時間線。",
                [KeyJumpBody] = "跳至舊時間線的{0} {1}？\n目前的路線同樣會保留。",
                [KeyTravelHere] = "前往此處",
                [KeyRedoFloor] = "重玩此層",
                [KeyKeepResult] = "保留結果，重選路線",
                [KeyCancel] = "取消",
                [KeyCountAsLoss] = "使用過回溯的對局記為失敗",
                [KeyKeepResultBlitz] = "保留結果，繼續",
                [KeySettingNote] = "回溯對話框中核取方塊的預設值。勾選時回溯，該局將記為失敗，進行中的對局也一樣。",
                [KeyRewindCountsAsLoss] = "回溯後，本局將記為失敗。",
                [KeyRecordedAsLoss] = "由於使用了回溯，本局記為失敗。",
                [KeyRunCountsAsLoss] = "本局已使用回溯，將記為失敗。",
                [KeyCountThisRun] = "將本局記為失敗",
                [KeyDiscardLater] = "刪除之後樓層的記錄",
                [KeyShowCheckpoints] = "顯示回溯點"
            },

            ["deu"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Vorheriger Akt",
                [KeyNextAct] = "Nächster Akt",
                [KeyPastAct] = "{0} (Vergangenheit)",
                [KeyFloor] = "Ebene {0}",
                [KeyRewindBody] = "Zurück zu {0}, {1}?\nSpätere Ebenen bleiben als andere Zeitlinie erhalten.",
                [KeyJumpBody] = "Zu {0}, {1} einer früheren Zeitlinie springen?\nDein aktueller Pfad bleibt ebenfalls erhalten.",
                [KeyTravelHere] = "Hierher reisen",
                [KeyRedoFloor] = "Diese Ebene wiederholen",
                [KeyKeepResult] = "Ergebnis behalten, Pfad neu wählen",
                [KeyCancel] = "Abbrechen",
                [KeyCountAsLoss] = "Zurückgespulte Runs als Niederlage werten",
                [KeyKeepResultBlitz] = "Ergebnis behalten, weiter",
                [KeySettingNote] = "Standard für das Kästchen im Zurückspul-Dialog. Ein Zurückspulen mit Haken wertet den Run als Niederlage, auch einen laufenden.",
                [KeyRewindCountsAsLoss] = "Zurückspulen wertet diesen Run als Niederlage.",
                [KeyRecordedAsLoss] = "Dieser Run wurde als Niederlage gewertet, weil zurückgespult wurde.",
                [KeyRunCountsAsLoss] = "Dieser Run wurde zurückgespult und wird als Niederlage gewertet.",
                [KeyCountThisRun] = "Diesen Run als Niederlage werten",
                [KeyDiscardLater] = "Spätere Ebenen aus den Aufzeichnungen löschen",
                [KeyShowCheckpoints] = "Wiederherstellungspunkte anzeigen"
            },

            ["esp"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Acto anterior",
                [KeyNextAct] = "Acto siguiente",
                [KeyPastAct] = "{0} (pasado)",
                [KeyFloor] = "Piso {0}",
                [KeyRewindBody] = "¿Volver a {0}, {1}?\nLos pisos posteriores se conservan como otra línea temporal.",
                [KeyJumpBody] = "¿Saltar a {0}, {1} de una línea temporal anterior?\nTu ruta actual también se conserva.",
                [KeyTravelHere] = "Viajar aquí",
                [KeyRedoFloor] = "Repetir este piso",
                [KeyKeepResult] = "Conservar el resultado y elegir otra ruta",
                [KeyCancel] = "Cancelar",
                [KeyCountAsLoss] = "Contar las partidas rebobinadas como derrotas",
                [KeyKeepResultBlitz] = "Conservar el resultado y continuar",
                [KeySettingNote] = "Valor por defecto de la casilla del diálogo de rebobinado. Rebobinar con ella marcada hace que esa partida cuente como derrota, incluso una en curso.",
                [KeyRewindCountsAsLoss] = "Si rebobinas, esta partida contará como derrota.",
                [KeyRecordedAsLoss] = "Esta partida se registró como derrota porque se usó el rebobinado.",
                [KeyRunCountsAsLoss] = "Esta partida se rebobinó y contará como derrota.",
                [KeyCountThisRun] = "Contar esta partida como derrota",
                [KeyDiscardLater] = "Borrar los pisos posteriores del registro",
                [KeyShowCheckpoints] = "Mostrar puntos de restauración"
            },

            ["fra"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Acte précédent",
                [KeyNextAct] = "Acte suivant",
                [KeyPastAct] = "{0} (passé)",
                [KeyFloor] = "Étage {0}",
                [KeyRewindBody] = "Revenir à {0}, {1} ?\nLes étages suivants restent accessibles comme autre ligne temporelle.",
                [KeyJumpBody] = "Aller à {0}, {1} d'une ligne temporelle précédente ?\nVotre chemin actuel reste également disponible.",
                [KeyTravelHere] = "Voyager ici",
                [KeyRedoFloor] = "Refaire cet étage",
                [KeyKeepResult] = "Garder le résultat, rechoisir le chemin",
                [KeyCancel] = "Annuler",
                [KeyCountAsLoss] = "Compter les parties rembobinées comme des défaites",
                [KeyKeepResultBlitz] = "Garder le résultat, continuer",
                [KeySettingNote] = "Valeur par défaut de la case du dialogue de rembobinage. Rembobiner avec la case cochée compte la partie comme une défaite, même en cours.",
                [KeyRewindCountsAsLoss] = "Rembobiner comptera cette partie comme une défaite.",
                [KeyRecordedAsLoss] = "Cette partie a été comptée comme une défaite car un rembobinage a été utilisé.",
                [KeyRunCountsAsLoss] = "Cette partie a été rembobinée et sera comptée comme une défaite.",
                [KeyCountThisRun] = "Compter cette partie comme une défaite",
                [KeyDiscardLater] = "Effacer les étages suivants des enregistrements",
                [KeyShowCheckpoints] = "Afficher les points de restauration"
            },

            ["ind"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Babak sebelumnya",
                [KeyNextAct] = "Babak berikutnya",
                [KeyPastAct] = "{0} (lampau)",
                [KeyFloor] = "Lantai {0}",
                [KeyRewindBody] = "Kembali ke {0}, {1}?\nLantai setelahnya tetap tersedia sebagai garis waktu lain.",
                [KeyJumpBody] = "Lompat ke {0}, {1} dari garis waktu sebelumnya?\nJalur Anda saat ini juga tetap tersedia.",
                [KeyTravelHere] = "Pergi ke sini",
                [KeyRedoFloor] = "Ulangi lantai ini",
                [KeyKeepResult] = "Simpan hasil, pilih jalur lagi",
                [KeyCancel] = "Batalkan",
                [KeyCountAsLoss] = "Hitung run yang diputar ulang sebagai kekalahan",
                [KeyKeepResultBlitz] = "Simpan hasil, lanjutkan",
                [KeySettingNote] = "Bawaan untuk kotak centang di dialog putar ulang. Memutar ulang saat dicentang membuat run itu dicatat kalah, termasuk run yang sedang berjalan.",
                [KeyRewindCountsAsLoss] = "Memutar ulang akan mencatat run ini sebagai kekalahan.",
                [KeyRecordedAsLoss] = "Run ini dicatat sebagai kekalahan karena memakai putar ulang.",
                [KeyRunCountsAsLoss] = "Run ini sudah diputar ulang dan akan dicatat sebagai kekalahan.",
                [KeyCountThisRun] = "Hitung run ini sebagai kekalahan",
                [KeyDiscardLater] = "Hapus catatan lantai setelahnya",
                [KeyShowCheckpoints] = "Tampilkan titik pemulihan"
            },

            ["ita"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Atto precedente",
                [KeyNextAct] = "Atto successivo",
                [KeyPastAct] = "{0} (passato)",
                [KeyFloor] = "Piano {0}",
                [KeyRewindBody] = "Tornare a {0}, {1}?\nI piani successivi restano disponibili come un'altra linea temporale.",
                [KeyJumpBody] = "Saltare a {0}, {1} di una linea temporale precedente?\nAnche il percorso attuale resta disponibile.",
                [KeyTravelHere] = "Viaggia qui",
                [KeyRedoFloor] = "Rigioca questo piano",
                [KeyKeepResult] = "Mantieni il risultato, riscegli il percorso",
                [KeyCancel] = "Annulla",
                [KeyCountAsLoss] = "Conta le run riavvolte come sconfitte",
                [KeyKeepResultBlitz] = "Mantieni il risultato, continua",
                [KeySettingNote] = "Valore predefinito della casella nella finestra di riavvolgimento. Riavvolgere con la casella spuntata registra la run come sconfitta, anche se in corso.",
                [KeyRewindCountsAsLoss] = "Riavvolgere registrerà questa run come sconfitta.",
                [KeyRecordedAsLoss] = "Questa run è stata registrata come sconfitta perché è stato usato un riavvolgimento.",
                [KeyRunCountsAsLoss] = "Questa run è stata riavvolta e sarà registrata come sconfitta.",
                [KeyCountThisRun] = "Conta questa run come sconfitta",
                [KeyDiscardLater] = "Cancella i piani successivi dalle registrazioni",
                [KeyShowCheckpoints] = "Mostra i punti di ripristino"
            },

            ["jpn"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "前の層",
                [KeyNextAct] = "次の層",
                [KeyPastAct] = "{0}（過去）",
                [KeyFloor] = "{0}階",
                [KeyRewindBody] = "{0} {1}に戻りますか？\nそれ以降の階は別の時間軸として残ります。",
                [KeyJumpBody] = "以前の時間軸の{0} {1}に移動しますか？\n現在の経路もそのまま残ります。",
                [KeyTravelHere] = "ここへ進む",
                [KeyRedoFloor] = "この階をやり直す",
                [KeyKeepResult] = "結果を保持して分岐を選び直す",
                [KeyCancel] = "キャンセル",
                [KeyCountAsLoss] = "巻き戻したランを敗北として記録",
                [KeyKeepResultBlitz] = "結果を保持して続行",
                [KeySettingNote] = "巻き戻しダイアログのチェックボックスの初期値です。チェックしたまま巻き戻すと、進行中のランでもそのランは敗北として記録されます。",
                [KeyRewindCountsAsLoss] = "巻き戻すと、このランは敗北として記録されます。",
                [KeyRecordedAsLoss] = "巻き戻しを使ったため、このランは敗北として記録されました。",
                [KeyRunCountsAsLoss] = "このランは巻き戻しを使ったため、敗北として記録されます。",
                [KeyCountThisRun] = "このランを敗北として記録",
                [KeyDiscardLater] = "それ以降の階の記録を消す",
                [KeyShowCheckpoints] = "復元ポイントを表示"
            },

            ["kor"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "이전 막",
                [KeyNextAct] = "다음 막",
                [KeyPastAct] = "{0} (과거)",
                [KeyFloor] = "{0}층",
                [KeyRewindBody] = "{0} {1} 시점으로 돌아갈까요?\n이후 층은 다른 시간선으로 그대로 남습니다.",
                [KeyJumpBody] = "이전 시간선의 {0} {1} 시점으로 이동할까요?\n현재 경로도 그대로 남습니다.",
                [KeyTravelHere] = "여기로 이동",
                [KeyRedoFloor] = "이 층 다시 하기",
                [KeyKeepResult] = "결과 유지, 경로 다시 선택",
                [KeyCancel] = "취소",
                [KeyCountAsLoss] = "되돌리기를 쓴 런은 패배로 기록",
                [KeyKeepResultBlitz] = "결과 유지, 계속 진행",
                [KeySettingNote] = "되돌리기 다이얼로그 체크박스의 기본값입니다. 체크한 채 되돌리면, 진행 중인 런이라도 그 런은 패배로 기록됩니다.",
                [KeyRewindCountsAsLoss] = "되돌리면 이 런은 패배로 기록됩니다.",
                [KeyRecordedAsLoss] = "되돌리기를 사용해 이 런은 패배로 기록되었습니다.",
                [KeyRunCountsAsLoss] = "이 런은 되돌리기를 사용해 패배로 기록됩니다.",
                [KeyCountThisRun] = "이 런을 패배로 기록",
                [KeyDiscardLater] = "이후 층 기록 지우기",
                [KeyShowCheckpoints] = "되돌리기 기록 표시"
            },

            ["pol"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Poprzedni akt",
                [KeyNextAct] = "Następny akt",
                [KeyPastAct] = "{0} (przeszłość)",
                [KeyFloor] = "Piętro {0}",
                [KeyRewindBody] = "Wrócić do: {0}, {1}?\nPóźniejsze piętra pozostaną jako inna linia czasu.",
                [KeyJumpBody] = "Przejść do: {0}, {1} z wcześniejszej linii czasu?\nObecna ścieżka również pozostanie dostępna.",
                [KeyTravelHere] = "Podróżuj tutaj",
                [KeyRedoFloor] = "Powtórz to piętro",
                [KeyKeepResult] = "Zachowaj wynik, wybierz ścieżkę ponownie",
                [KeyCancel] = "Anuluj",
                [KeyCountAsLoss] = "Licz cofnięte runy jako porażki",
                [KeyKeepResultBlitz] = "Zachowaj wynik, kontynuuj",
                [KeySettingNote] = "Domyślna wartość pola w oknie cofania. Cofnięcie z zaznaczonym polem zapisuje run jako porażkę, nawet trwający.",
                [KeyRewindCountsAsLoss] = "Cofnięcie zapisze ten run jako porażkę.",
                [KeyRecordedAsLoss] = "Ten run zapisano jako porażkę, bo użyto cofnięcia.",
                [KeyRunCountsAsLoss] = "Ten run został cofnięty i zostanie zapisany jako porażka.",
                [KeyCountThisRun] = "Licz ten run jako porażkę",
                [KeyDiscardLater] = "Usuń zapisy późniejszych pięter",
                [KeyShowCheckpoints] = "Pokazuj punkty przywracania"
            },

            ["ptb"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Ato anterior",
                [KeyNextAct] = "Próximo ato",
                [KeyPastAct] = "{0} (passado)",
                [KeyFloor] = "Andar {0}",
                [KeyRewindBody] = "Voltar para {0}, {1}?\nOs andares seguintes continuam disponíveis como outra linha do tempo.",
                [KeyJumpBody] = "Ir para {0}, {1} de uma linha do tempo anterior?\nSeu caminho atual também continua disponível.",
                [KeyTravelHere] = "Viajar para cá",
                [KeyRedoFloor] = "Refazer este andar",
                [KeyKeepResult] = "Manter o resultado e escolher outro caminho",
                [KeyCancel] = "Cancelar",
                [KeyCountAsLoss] = "Contar runs rebobinadas como derrotas",
                [KeyKeepResultBlitz] = "Manter resultado, continuar",
                [KeySettingNote] = "Padrão da caixa no diálogo de rebobinar. Rebobinar com ela marcada registra aquela run como derrota, mesmo em andamento.",
                [KeyRewindCountsAsLoss] = "Rebobinar registrará esta run como derrota.",
                [KeyRecordedAsLoss] = "Esta run foi registrada como derrota porque o rebobinar foi usado.",
                [KeyRunCountsAsLoss] = "Esta run foi rebobinada e será registrada como derrota.",
                [KeyCountThisRun] = "Contar esta run como derrota",
                [KeyDiscardLater] = "Apagar os registros dos andares seguintes",
                [KeyShowCheckpoints] = "Mostrar pontos de restauração"
            },

            ["rus"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Предыдущий акт",
                [KeyNextAct] = "Следующий акт",
                [KeyPastAct] = "{0} (прошлое)",
                [KeyFloor] = "Этаж {0}",
                [KeyRewindBody] = "Вернуться к {0}, {1}?\nПоследующие этажи останутся как другая временная линия.",
                [KeyJumpBody] = "Перейти к {0}, {1} из прежней временной линии?\nТекущий путь тоже останется доступен.",
                [KeyTravelHere] = "Отправиться сюда",
                [KeyRedoFloor] = "Пройти этот этаж заново",
                [KeyKeepResult] = "Сохранить результат, выбрать путь заново",
                [KeyCancel] = "Отменить",
                [KeyCountAsLoss] = "Засчитывать перемотанные забеги как поражения",
                [KeyKeepResultBlitz] = "Сохранить результат, продолжить",
                [KeySettingNote] = "Значение по умолчанию для флажка в окне перемотки. Перемотка с отмеченным флажком засчитывает забег как поражение, даже уже идущий.",
                [KeyRewindCountsAsLoss] = "После перемотки этот забег будет засчитан как поражение.",
                [KeyRecordedAsLoss] = "Этот забег засчитан как поражение, так как использовалась перемотка.",
                [KeyRunCountsAsLoss] = "Этот забег был перемотан и будет засчитан как поражение.",
                [KeyCountThisRun] = "Засчитать этот забег как поражение",
                [KeyDiscardLater] = "Стереть записи последующих этажей",
                [KeyShowCheckpoints] = "Показывать точки восстановления"
            },

            ["spa"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Acto anterior",
                [KeyNextAct] = "Acto siguiente",
                [KeyPastAct] = "{0} (pasado)",
                [KeyFloor] = "Piso {0}",
                [KeyRewindBody] = "¿Volver a {0}, {1}?\nLos pisos posteriores se conservan como otra línea temporal.",
                [KeyJumpBody] = "¿Saltar a {0}, {1} de una línea temporal anterior?\nTu ruta actual también se conserva.",
                [KeyTravelHere] = "Viajar aquí",
                [KeyRedoFloor] = "Repetir este piso",
                [KeyKeepResult] = "Conservar el resultado y elegir otra ruta",
                [KeyCancel] = "Cancelar",
                [KeyCountAsLoss] = "Contar las partidas rebobinadas como derrotas",
                [KeyKeepResultBlitz] = "Conservar el resultado y continuar",
                [KeySettingNote] = "Valor predeterminado de la casilla del diálogo de rebobinado. Rebobinar con ella marcada hace que esa partida cuente como derrota, incluso una en curso.",
                [KeyRewindCountsAsLoss] = "Si rebobinas, esta partida contará como derrota.",
                [KeyRecordedAsLoss] = "Esta partida se registró como derrota porque se usó el rebobinado.",
                [KeyRunCountsAsLoss] = "Esta partida se rebobinó y contará como derrota.",
                [KeyCountThisRun] = "Contar esta partida como derrota",
                [KeyDiscardLater] = "Borrar los pisos posteriores del registro",
                [KeyShowCheckpoints] = "Mostrar puntos de restauración"
            },

            ["tha"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "องก์ก่อนหน้า",
                [KeyNextAct] = "องก์ถัดไป",
                [KeyPastAct] = "{0} (อดีต)",
                [KeyFloor] = "ชั้น {0}",
                [KeyRewindBody] = "ย้อนกลับไปที่ {0} {1} หรือไม่?\nชั้นถัดจากนั้นจะยังคงอยู่เป็นอีกเส้นเวลาหนึ่ง",
                [KeyJumpBody] = "ข้ามไปที่ {0} {1} ของเส้นเวลาก่อนหน้าหรือไม่?\nเส้นทางปัจจุบันของคุณจะยังคงอยู่เช่นกัน",
                [KeyTravelHere] = "เดินทางมาที่นี่",
                [KeyRedoFloor] = "เล่นชั้นนี้ใหม่",
                [KeyKeepResult] = "เก็บผลลัพธ์ไว้ แล้วเลือกเส้นทางใหม่",
                [KeyCancel] = "ยกเลิก",
                [KeyCountAsLoss] = "นับรอบที่ใช้การย้อนกลับเป็นการแพ้",
                [KeyKeepResultBlitz] = "เก็บผลลัพธ์ แล้วไปต่อ",
                [KeySettingNote] = "ค่าเริ่มต้นของช่องทำเครื่องหมายในหน้าต่างย้อนกลับ หากย้อนกลับขณะติ๊กไว้ รอบนั้นจะถูกบันทึกเป็นการแพ้ แม้เป็นรอบที่กำลังเล่นอยู่",
                [KeyRewindCountsAsLoss] = "หากย้อนกลับ รอบนี้จะถูกบันทึกเป็นการแพ้",
                [KeyRecordedAsLoss] = "รอบนี้ถูกบันทึกเป็นการแพ้เพราะใช้การย้อนกลับ",
                [KeyRunCountsAsLoss] = "รอบนี้ใช้การย้อนกลับแล้ว และจะถูกบันทึกเป็นการแพ้",
                [KeyCountThisRun] = "นับรอบนี้เป็นการแพ้",
                [KeyDiscardLater] = "ลบบันทึกของชั้นถัดจากนั้น",
                [KeyShowCheckpoints] = "แสดงจุดย้อนกลับ"
            },

            ["tur"] = new Dictionary<string, string>
            {
                [KeyPreviousAct] = "Önceki sahne",
                [KeyNextAct] = "Sonraki sahne",
                [KeyPastAct] = "{0} (geçmiş)",
                [KeyFloor] = "{0}. Kat",
                [KeyRewindBody] = "{0}, {1} konumuna dönülsün mü?\nSonraki katlar başka bir zaman çizgisi olarak kalır.",
                [KeyJumpBody] = "Önceki bir zaman çizgisindeki {0}, {1} konumuna geçilsin mi?\nMevcut yolun da kullanılabilir kalır.",
                [KeyTravelHere] = "Buraya git",
                [KeyRedoFloor] = "Bu katı tekrar oyna",
                [KeyKeepResult] = "Sonucu koru, yolu yeniden seç",
                [KeyCancel] = "İptal Et",
                [KeyCountAsLoss] = "Geri sarılan koşuları yenilgi say",
                [KeyKeepResultBlitz] = "Sonucu koru, devam et",
                [KeySettingNote] = "Geri sarma penceresindeki kutunun varsayılanı. Kutu işaretliyken geri sarmak, devam eden bir koşuyu bile yenilgi olarak kaydeder.",
                [KeyRewindCountsAsLoss] = "Geri sarmak bu koşuyu yenilgi olarak kaydeder.",
                [KeyRecordedAsLoss] = "Geri sarma kullanıldığı için bu koşu yenilgi olarak kaydedildi.",
                [KeyRunCountsAsLoss] = "Bu koşu geri sarıldı ve yenilgi olarak kaydedilecek.",
                [KeyCountThisRun] = "Bu koşuyu yenilgi say",
                [KeyDiscardLater] = "Sonraki katların kayıtlarını sil",
                [KeyShowCheckpoints] = "Geri yükleme noktalarını göster"
            }
        };

    /// <summary>The game's current language code, or <c>eng</c> before the LocManager exists.</summary>
    public static string Language
    {
        get
        {
            LocManager? manager = LocManager.Instance;
            return string.IsNullOrEmpty(manager?.Language) ? "eng" : manager!.Language;
        }
    }

    private static string Get(string key)
    {
        if (ByLanguage.TryGetValue(Language, out Dictionary<string, string>? table) &&
            table.TryGetValue(key, out string? text))
        {
            return text;
        }
        return English[key];
    }

    /// <summary>"&lt; Previous act", the button that steps back to the previous act with checkpoints.</summary>
    public static string PreviousActButton => "<  " + Get(KeyPreviousAct);

    /// <summary>"Next act &gt;", the button that steps forward towards the act being played.</summary>
    public static string NextActButton => Get(KeyNextAct) + "  >";

    /// <summary>Header above the act buttons: the act shown right now.</summary>
    public static string ActHeader(int actNumber, bool isPast)
    {
        string act = GameText.Act(actNumber);
        return isPast ? string.Format(Get(KeyPastAct), act) : act;
    }

    /// <summary>Dialog title: act, floor and room type of the clicked node.</summary>
    public static string DialogTitle(int actNumber, int floor, MapPointType pointType) =>
        $"{GameText.Act(actNumber)} - {Floor(floor)} - {GameText.RoomName(pointType)}";

    /// <summary>Dialog body when the node is on the path currently being played.</summary>
    public static string RewindBody(int actNumber, int floor) =>
        string.Format(Get(KeyRewindBody), GameText.Act(actNumber), Floor(floor));

    /// <summary>Dialog body when the node belongs to a timeline that was left behind.</summary>
    public static string JumpBody(int actNumber, int floor) =>
        string.Format(Get(KeyJumpBody), GameText.Act(actNumber), Floor(floor));

    public static string Cancel => GameText.Cancel ?? Get(KeyCancel);

    public static string TravelHere => Get(KeyTravelHere);

    public static string RedoFloor => Get(KeyRedoFloor);

    public static string KeepResult => Get(KeyKeepResult);

    /// <summary>The "keep result" choice in Blitz, where there is no path to re-pick.</summary>
    public static string KeepResultBlitz => Get(KeyKeepResultBlitz);

    /// <summary>Label of the opt-in toggle (Settings > Mods) that records a rewound run as a loss.</summary>
    public static string CountAsLoss => Get(KeyCountAsLoss);

    /// <summary>Explanation under the toggle on Settings > Mods.</summary>
    public static string SettingNote => Get(KeySettingNote);

    /// <summary>Dialog line once the run in progress is marked to be recorded as a loss.</summary>
    public static string RunCountsAsLoss => Get(KeyRunCountsAsLoss);

    /// <summary>The rewind dialog's per-rewind checkbox.</summary>
    public static string CountThisRun => Get(KeyCountThisRun);

    /// <summary>Dialog line while the per-rewind checkbox is ticked.</summary>
    public static string RewindCountsAsLoss => Get(KeyRewindCountsAsLoss);

    /// <summary>End-of-run / run-history quote for a run the mod recorded as a loss.</summary>
    public static string RecordedAsLossQuote => Get(KeyRecordedAsLoss);

    /// <summary>The rewind dialog's per-rewind checkbox that drops the checkpoints after the chosen one.</summary>
    public static string DiscardLater => Get(KeyDiscardLater);

    /// <summary>The map-screen and Settings > Mods toggle that shows or hides every checkpoint.</summary>
    public static string ShowCheckpoints => Get(KeyShowCheckpoints);

    private static string Floor(int floor) => string.Format(Get(KeyFloor), floor);
}

/// <summary>
/// Words the game already translates, read from its own loc tables. Every lookup is guarded: a game update that
/// renames a key must not take the mod's UI down with it, so the caller gets null (or the raw enum name) instead.
/// </summary>
internal static class GameText
{
    /// <summary>"Act 3" in the game's wording, which is not always "&lt;word&gt; &lt;number&gt;".</summary>
    internal static string Act(int actNumber)
    {
        LocString? loc = Lookup("gameplay_ui", "ACT_NUMBER");
        if (loc == null)
        {
            return $"Act {actNumber}";
        }
        loc.Add("actNumber", actNumber);
        return Format(loc) ?? $"Act {actNumber}";
    }

    /// <summary>The room type's display name, as the map legend and history tooltips show it.</summary>
    internal static string RoomName(MapPointType pointType)
    {
        string? key = pointType switch
        {
            MapPointType.Shop => "ROOM_MERCHANT",
            MapPointType.Treasure => "ROOM_TREASURE",
            MapPointType.RestSite => "ROOM_REST",
            MapPointType.Monster => "ROOM_ENEMY",
            MapPointType.Elite => "ROOM_ELITE",
            MapPointType.Boss => "ROOM_BOSS",
            MapPointType.Ancient => "ROOM_ANCIENT",
            _ => null
        };
        if (key == null)
        {
            return pointType.ToString();
        }
        LocString? loc = Lookup("static_hover_tips", key + ".title");
        return (loc == null ? null : Format(loc)) ?? pointType.ToString();
    }

    /// <summary>The game's "Cancel", or null when the key is gone.</summary>
    internal static string? Cancel
    {
        get
        {
            LocString? loc = Lookup("main_menu_ui", "MODDING_POPUP.cancel");
            return loc == null ? null : Format(loc);
        }
    }

    private static LocString? Lookup(string table, string key)
    {
        try
        {
            return LocString.GetIfExists(table, key);
        }
        catch
        {
            return null;
        }
    }

    private static string? Format(LocString loc)
    {
        try
        {
            string text = loc.GetFormattedText();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }
}
