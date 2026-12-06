using System.Collections.Generic;
using System.Globalization;

namespace ImportarIPhone
{
    // Idioma de la interfaz: español, inglés o japonés.
    public static class L
    {
        public static bool En { get; private set; }
        public static bool Ja { get; private set; }

        static readonly Dictionary<string, string> Japones = new Dictionary<string, string>
        {
            { "Copy", "コピー" },
            { "An unexpected error occurred:\n\n", "予期しないエラーが発生しました。\n\n" },
            { "the copy was cancelled", "コピーはキャンセルされました" },
            { "under 1 min", "1分未満" },
            { "MMMM d, yyyy", "yyyy年M月d日" },
            { "MMMM yyyy", "yyyy年M月" },
            { "never reached the PC", "PCにコピーできませんでした" },
            { "the copy was incomplete", "コピーが完了しませんでした" },
            { " item", "件" }, { " items", "件" },
            { " new", " 件未コピー" },
            { "all on this PC", "すべてPCに保存済み" },
            { "Select new", "未保存分を選択" },
            { "Clear selection", "選択を解除" },
            { "✓ On PC", "✓ PCに保存済み" },
            { "iPhone Photo Importer", "iPhone写真取り込み" },
            { "iPhone Photos", "iPhoneの写真" },
            { " — thumbnails disabled", " — サムネイル取得なし（速度確認用）" },
            { "Show:", "表示：" },
            { "Everything", "すべて" },
            { "Photos only", "写真のみ" },
            { "Videos only", "動画のみ" },
            { "Hide what's already on this PC", "PCに保存済みの項目を隠す" },
            { "Reload", "再読み込み" },
            { "Select all new", "未保存分をすべて選択" },
            { "Change folder", "保存先を変更" },
            { "Open folder", "保存先を開く" },
            { "Include the short video of Live Photos", "Live Photosの短い動画も含める" },
            { "How to fix it", "対処方法" },
            { "Connect your iPhone with a USB cable…", "iPhoneをUSBケーブルで接続してください…" },
            { "Unlock your iPhone and, if it asks, tap “Trust”.", "iPhoneのロックを解除し、確認が表示されたら「信頼」をタップしてください。" },
            { "Lost the connection to the iPhone. Check the cable, unlock it and click “Reload”.", "iPhoneとの接続が切れました。ケーブルを確認し、ロックを解除して「再読み込み」を押してください。" },
            { "Reading ", "読み込み中：" },
            { "The first time after plugging it in, this can take a few minutes.", "初回の読み込みには数分かかることがあります。" },
            { " of ", " / " },
            { " folders  ·  ", "個のフォルダー  ·  " },
            { " files found. You can start choosing.", "件を検出しました。写真を選べます。" },
            { "The iPhone isn't showing any photos or videos. Unlock it and click “Reload”.", "iPhoneに写真や動画が表示されません。ロックを解除して「再読み込み」を押してください。" },
            { "⚠  Some thumbnails couldn't be loaded. Check the connection and make sure the iPhone is unlocked.", "⚠ 一部のサムネイルを読み込めません。接続とiPhoneのロック状態を確認してください。" },
            { " photos and videos (", "件の写真・動画（" },
            { " not on this PC yet", "件はPCに未保存" },
            { "everything is on this PC", "すべてPCに保存済み" },
            { "Looking for the iPhone…", "iPhoneを検索中…" },
            { "The newest month your iPhone shares over USB is ", "iPhoneがUSB経由で共有している最新の月は" },
            { ".  Missing newer photos or videos?", "です。これより新しい写真や動画がありませんか？" },
            { "Missing newer photos or videos?", "新しい写真や動画が見つかりませんか？" },
            { "Click the photos and videos you want to copy", "コピーする写真や動画を選んでください" },
            { " selected", "件選択中" },
            { "Stopping…", "停止中…" },
            { "Stop", "停止" },
            { "Copy ", "選択した" },
            { " to PC", "件をPCにコピー" },
            { "Copy to PC", "PCにコピー" },
            { "Save to:  ", "保存先： " },
            { "Demo mode: these are sample photos and nothing is copied.", "デモモード：サンプル写真を表示しています。コピーは行いません。" },
            { "Can't save to ", "保存できません：" },
            { "Choose another folder with “Change folder”.", "「保存先を変更」から別のフォルダーを選んでください。" },
            { "Not enough space on ", "空き容量が不足しています：" },
            { "You need ", "必要な容量：" },
            { " and there's ", "、空き容量：" },
            { " free.", "" },
            { "Getting ready…", "準備中…" },
            { "faltan ", "残り " },
            { " left", "" },
            { "Copying ", "コピー中 " },
            { "Stopped. ", "中断しました。" },
            { "Done: ", "完了：" },
            { " copied", "件をコピー" },
            { " in ", "、所要時間 " },
            { "The iPhone won't let the photos be read: unlock it to keep copying…", "iPhoneのロックを解除してください。解除後にコピーを続けます…" },
            { " couldn't be copied (they're still selected so you can retry). Make sure the iPhone is unlocked.\nReason: ", "件をコピーできませんでした。再試行できるよう選択状態にしています。iPhoneのロックを確認してください。\n原因：" },
            { "The iPhone was disconnected. ", "iPhoneとの接続が切れました。" },
            { " Reconnect it and click “Reload”.", " 再接続して「再読み込み」を押してください。" },
            { "Opening ", "開いています：" },
            { "Couldn't open ", "開けませんでした：" },
            { "Windows couldn't open the file:\n\n", "Windowsでファイルを開けませんでした。\n\n" },
            { "Choose the folder where your iPhone photos and videos will be saved", "iPhoneの写真や動画を保存するフォルダーを選んでください" },
            { "Still copying. Do you want to stop and exit?\n\nEverything copied so far is kept.", "コピー中です。停止して終了しますか？\n\nここまでにコピーしたファイルは保存されています。" },
            { " (is the iPhone locked? unlock it and try again): ", "（iPhoneがロック中の場合は解除して再試行してください）：" },
            { " min", "分" }, { " h ", "時間" }
        };

        public static string T(string espanol, string ingles)
        {
            if (Ja)
            {
                string japones;
                return Japones.TryGetValue(ingles, out japones) ? japones : ingles;
            }
            return En ? ingles : espanol;
        }

        public static CultureInfo Cultura
        {
            get { return CultureInfo.GetCultureInfo(Ja ? "ja-JP" : En ? "en-US" : "es-MX"); }
        }

        public static void Iniciar(string forzado)
        {
            string guardado = forzado ?? Config.LeerIdioma();
            if (forzado == "ja") Config.GuardarIdioma("ja");
            if (guardado != "es" && guardado != "en" && guardado != "ja")
            {
                guardado = "ja";
                if (forzado == null) Config.GuardarIdioma(guardado);
            }
            Ja = guardado == "ja";
            En = guardado == "en";
        }

        public static void CambiarSiguiente()
        {
            if (Ja) { Ja = false; En = true; Config.GuardarIdioma("en"); }
            else if (En) { En = false; Config.GuardarIdioma("es"); }
            else { Ja = true; Config.GuardarIdioma("ja"); }
        }
    }
}
