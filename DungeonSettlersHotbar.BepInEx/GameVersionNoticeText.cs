using global::Refactor.Setting;
using global::Refactor.Util;

namespace DungeonSettlers10Slots;

// The dialog in the title on a game version the hotbar was not checked with (GameVersionCheck).
internal static class GameVersionNoticeText
{
    internal const string Key = "TEXTKEY_ExtendedHotbar_GameVersionNotice";

    internal static void Register()
    {
        var sheet = DataSheetManager.Instance?._text;
        if (sheet?._textTable == null) return;
        var row = new TextKeyTableData
        {
            English = "Extended Hotbar has not been checked with this game version yet. Its self check at the start found no problems, so it is active. Your saves are copied before they are first overwritten. If you notice a bug, please report it.",
            Korean = "Extended Hotbar는 아직 이 게임 버전에서 확인되지 않았습니다. 시작할 때의 자체 검사에서 문제가 없어 활성화되어 있습니다. 저장 파일은 처음 덮어쓰기 전에 복사됩니다. 오류를 발견하면 알려 주세요.",
            French = "Extended Hotbar n'a pas encore été vérifié avec cette version du jeu. Son autotest au démarrage n'a trouvé aucun problème, il est donc actif. Vos sauvegardes sont copiées avant leur premier remplacement. Si vous remarquez un bug, merci de le signaler.",
            German = "Extended Hotbar wurde mit dieser Spielversion noch nicht geprüft. Der Selbsttest beim Start war in Ordnung, deshalb ist die Mod aktiv. Deine Spielstände werden vor dem ersten Überschreiben kopiert. Fällt dir ein Fehler auf, melde ihn bitte.",
            Russian = "Extended Hotbar ещё не проверен с этой версией игры. Самопроверка при запуске не нашла проблем, поэтому мод активен. Ваши сохранения копируются перед первой перезаписью. Если вы заметите ошибку, пожалуйста, сообщите о ней.",
            ChineseSimplified = "Extended Hotbar 尚未在此游戏版本中验证。启动时的自检没有发现问题，因此已启用。你的存档在首次被覆盖之前会先复制。如果发现错误，请反馈。",
            ChineseTraditional = "Extended Hotbar 尚未在此遊戲版本中驗證。啟動時的自檢沒有發現問題，因此已啟用。你的存檔在首次被覆蓋之前會先複製。如果發現錯誤，請回報。",
            Japanese = "Extended Hotbar はこのゲームバージョンではまだ確認されていません。起動時の自己チェックで問題が見つからなかったため、有効になっています。セーブは最初に上書きされる前にコピーされます。不具合に気づいたら報告してください。",
            Spanish = "Extended Hotbar aún no se ha comprobado con esta versión del juego. Su autocomprobación al iniciar no encontró problemas, así que está activo. Tus partidas se copian antes de sobrescribirse por primera vez. Si notas un error, avísanos.",
            PortugueseBrazil = "O Extended Hotbar ainda não foi verificado com esta versão do jogo. A autoverificação ao iniciar não encontrou problemas, por isso está ativo. Seus jogos salvos são copiados antes de serem sobrescritos pela primeira vez. Se notar um erro, avise.",
        };
        sheet._textTable[Key] = TextKeyLanguageTool.GetPreferredText(
            TextKeyLanguageTool.GetTextByLanguage(row, LanguageSetting.GetCurrentLanguage()), row.English);
    }
}
