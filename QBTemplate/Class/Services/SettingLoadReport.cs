namespace QBTemplate.Class.Services
{
    // 設定の読み込みで、起動は継続できるがユーザーへ通知すべき事象があったかを呼び出し側へ伝える。
    // 起動を中止すべき失敗(読み取り不能・バックアップ失敗)は、この結果ではなく例外で通知する
    public sealed record SettingLoadReport(string BackupPath, string InvalidLanguage)
    {
        // 設定ファイルの内容が不正だったため、既定設定で起動した(BackupPathに原本を退避済み)
        public bool IsFileInvalid => BackupPath != null;

        // 言語設定だけが不正だったため、en-USへ戻した(ほかの設定は維持)
        public bool IsLanguageInvalid => InvalidLanguage != null;
    }
}
