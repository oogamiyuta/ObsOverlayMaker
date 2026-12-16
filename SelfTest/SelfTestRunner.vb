Imports System.IO
Imports System.Text

''' <summary>
''' 自動検証(無料版)。生成HTMLの要素・色・フォント・タイマーJS、
''' 外部参照なし、エスケープ、設定の保存往復を機械検証し、
''' 架空のサンプルHTMLを生成する。
''' </summary>
Public Module SelfTestRunner

    Private _passed As Integer
    Private _failed As Integer
    Private ReadOnly _log As New StringBuilder()

    Public Function Run(outputDir As String) As Integer
        _passed = 0
        _failed = 0
        _log.Clear()
        Directory.CreateDirectory(outputDir)

        TestColor()
        TestNormalizeValidate()
        TestClockHtml()
        TestNoticeHtml()
        TestCombinedHtml()
        TestEscaping()
        TestFontSanitize()
        TestPositionAndSize()
        TestExtensionHook()
        TestSettingsRoundTrip(outputDir)
        TestEditionGates()
        TestPartLibrary()
        TestCountdownScroll()
        TestImageEmbed(outputDir)
        TestPreflight(outputDir)
        TestPreviewPresets()
        TestSamples(outputDir)

        Dim summary = $"selftest: {_passed} passed, {_failed} failed"
        _log.AppendLine(summary)
        Console.WriteLine(_log.ToString())
        File.WriteAllText(Path.Combine(outputDir, "selftest-report.txt"),
                          _log.ToString(), New UTF8Encoding(False))
        Return If(_failed = 0, 0, 1)
    End Function

    Private Sub Check(name As String, condition As Boolean, Optional detail As String = "")
        If condition Then
            _passed += 1
            _log.AppendLine($"PASS {name}")
        Else
            _failed += 1
            _log.AppendLine($"FAIL {name} {detail}")
        End If
    End Sub

    Private Sub Contains(name As String, html As String, fragment As String)
        Check(name, html.Contains(fragment), $"(missing: {fragment})")
    End Sub

    Private Sub NotContains(name As String, html As String, fragment As String)
        Check(name, Not html.Contains(fragment), $"(unexpected: {fragment})")
    End Sub

    ' ---------- 色 ----------

    Private Sub TestColor()
        Check("color #付き有効", ColorUtil.IsValidHex("#38BDF8"))
        Check("color #なし有効", ColorUtil.IsValidHex("38bdf8"))
        Check("color 短いのは不正", Not ColorUtil.IsValidHex("#FFF"))
        Check("color 非16進は不正", Not ColorUtil.IsValidHex("#GGGGGG"))
        Check("color 空は不正", Not ColorUtil.IsValidHex(""))
        Check("color Nothingは不正", Not ColorUtil.IsValidHex(Nothing))
        Check("color 正規化は大文字#付き", ColorUtil.NormalizeHex("38bdf8", "#000000") = "#38BDF8")
        Check("color 不正は既定色", ColorUtil.NormalizeHex("red", "#112233") = "#112233")
        Check("color rgba変換", ColorUtil.ToRgba("#101828", 72) = "rgba(16, 24, 40, 0.72)")
        Check("color rgba不透明", ColorUtil.ToRgba("#FFFFFF", 100) = "rgba(255, 255, 255, 1.00)")
        Check("color rgba透明", ColorUtil.ToRgba("#FFFFFF", 0) = "rgba(255, 255, 255, 0.00)")
        Check("color rgba範囲外は丸める", ColorUtil.ToRgba("#FFFFFF", 250) = "rgba(255, 255, 255, 1.00)")
    End Sub

    ' ---------- 設定の正規化・検証 ----------

    Private Sub TestNormalizeValidate()
        Dim s As New OverlaySettings With {
            .FontSizePx = 9999, .BackgroundOpacity = -5, .CornerRadiusPx = 999,
            .PaddingPx = -1, .WidthPx = 10, .TextColor = "あか", .FontFamily = "  "}
        s.Normalize()
        Check("normalize 文字サイズ上限", s.FontSizePx = 200)
        Check("normalize 不透明度下限", s.BackgroundOpacity = 0)
        Check("normalize 角丸上限", s.CornerRadiusPx = 80)
        Check("normalize 余白下限", s.PaddingPx = 0)
        Check("normalize 横幅下限", s.WidthPx = 160)
        Check("normalize 不正色は既定", s.TextColor = "#FFFFFF")
        Check("normalize 空フォントは既定", s.FontFamily = "Yu Gothic UI")

        Dim autoWidth As New OverlaySettings With {.WidthPx = 0}
        autoWidth.Normalize()
        Check("normalize 横幅0は自動のまま", autoWidth.WidthPx = 0)

        Dim emptyNotice As New OverlaySettings With {
            .Template = TemplateKind.Notice, .NoticeText = "   "}
        Check("validate 空のお知らせ文を指摘", emptyNotice.Validate().Count >= 1)
        Dim clockOnly As New OverlaySettings With {
            .Template = TemplateKind.Clock, .NoticeText = ""}
        Check("validate 時計のみは空文でも可", clockOnly.Validate().Count = 0)
        Dim badColor As New OverlaySettings With {.TextColor = "blue"}
        Check("validate 不正色を指摘", badColor.Validate().Count >= 1)
        Check("validate 既定設定は問題なし", New OverlaySettings().Validate().Count = 0)
    End Sub

    ' ---------- 時計テンプレート ----------

    Private Sub TestClockHtml()
        Dim s As New OverlaySettings With {
            .Template = TemplateKind.Clock, .FontSizePx = 64,
            .TextColor = "#FFE08A", .BackgroundColor = "#101828",
            .BackgroundOpacity = 50, .AccentColor = "#FF6B6B",
            .ShowDate = True, .ShowSeconds = True, .Use24Hour = True}
        Dim html = HtmlGenerator.Generate(s)
        Contains("clock DOCTYPE", html, "<!DOCTYPE html>")
        Contains("clock charset", html, "<meta charset=""utf-8"">")
        Contains("clock 時刻要素", html, "id=""clockTime""")
        Contains("clock 日付要素", html, "id=""clockDate""")
        NotContains("clock お知らせ要素なし", html, "id=""notice""")
        Contains("clock 文字色", html, "color: #FFE08A")
        Contains("clock 背景rgba", html, "background: rgba(16, 24, 40, 0.50)")
        Contains("clock アクセント色", html, "border-left: 8px solid #FF6B6B")
        Contains("clock 文字サイズ", html, "font-size: 64px")
        Contains("clock 更新関数", html, "function updateClock()")
        Contains("clock 定期更新", html, "setInterval(updateClock, 250)")
        Contains("clock 秒表示フラグ", html, "const SHOW_SECONDS = true")
        Contains("clock 24時間フラグ", html, "const USE_24_HOUR = true")
        Contains("clock 日付表示フラグ", html, "const SHOW_DATE = true")
        Contains("clock 等幅数字", html, "font-variant-numeric: tabular-nums")
        Contains("clock 背景透明", html, "background: transparent")
        Check("clock 外部参照なし", Not HtmlGenerator.HasExternalReference(html))

        Dim noDate As New OverlaySettings With {
            .Template = TemplateKind.Clock, .ShowDate = False,
            .ShowSeconds = False, .Use24Hour = False}
        Dim html2 = HtmlGenerator.Generate(noDate)
        NotContains("clock 日付なしは要素もなし", html2, "id=""clockDate""")
        Contains("clock 秒なしフラグ", html2, "const SHOW_SECONDS = false")
        Contains("clock 12時間フラグ", html2, "const USE_24_HOUR = false")
        Contains("clock AM/PM処理", html2, "suffix = hours < 12")
    End Sub

    ' ---------- お知らせテンプレート ----------

    Private Sub TestNoticeHtml()
        Dim s As New OverlaySettings With {
            .Template = TemplateKind.Notice,
            .NoticeText = "休憩中です" & vbLf & "まもなく再開します",
            .FontSizePx = 50}
        Dim html = HtmlGenerator.Generate(s)
        Contains("notice 要素", html, "id=""notice""")
        NotContains("notice 時計要素なし", html, "id=""clockTime""")
        NotContains("notice 時計JSなし", html, "updateClock")
        Contains("notice 本文1行目", html, "休憩中です")
        Contains("notice 改行はbr", html, "休憩中です<br>まもなく再開します")
        Contains("notice 文字サイズ換算", html, "font-size: 31px")
        Check("notice 外部参照なし", Not HtmlGenerator.HasExternalReference(html))
    End Sub

    Private Sub TestCombinedHtml()
        Dim html = HtmlGenerator.Generate(New OverlaySettings())
        Contains("combined 時計あり", html, "id=""clockTime""")
        Contains("combined お知らせあり", html, "id=""notice""")
        Contains("combined 既定文", html, "まもなく配信を開始します")
        Contains("combined フォント", html, "'Yu Gothic UI'")
        Contains("combined 太字", html, "font-weight: 700")
        Check("combined 外部参照なし", Not HtmlGenerator.HasExternalReference(html))

        Dim thin = HtmlGenerator.Generate(New OverlaySettings With {.Bold = False})
        Contains("combined 細字指定", thin, "font-weight: 400")
    End Sub

    ' ---------- エスケープ・注入対策 ----------

    Private Sub TestEscaping()
        Dim s As New OverlaySettings With {
            .Template = TemplateKind.Notice,
            .NoticeText = "<script>alert(1)</script> & ""引用"""}
        Dim html = HtmlGenerator.Generate(s)
        NotContains("escape scriptタグがそのまま入らない", html, "<script>alert(1)</script>")
        Contains("escape エスケープ済み", html, "&lt;script&gt;")
        Contains("escape アンパサンド", html, "&amp;")
        Check("escape EncodeNoticeText改行",
              HtmlGenerator.EncodeNoticeText("a" & vbCrLf & "b") = "a<br>b")
        Check("escape EncodeNoticeText Nothing",
              HtmlGenerator.EncodeNoticeText(Nothing) = "")
    End Sub

    Private Sub TestFontSanitize()
        Dim css = HtmlGenerator.SanitizeFontFamily("Yu Gothic UI")
        Check("font 通常名", css.StartsWith("'Yu Gothic UI'"))
        Dim evil = HtmlGenerator.SanitizeFontFamily("x'; } body { display:none } /*")
        Check("font 引用符と波括弧を除去",
              Not evil.Contains("}") AndAlso Not evil.Contains(";") AndAlso
              evil.Contains("sans-serif"))
        Check("font 空は既定", HtmlGenerator.SanitizeFontFamily("").Contains("'Yu Gothic UI'"))
        Check("font 日本語名を保持",
              HtmlGenerator.SanitizeFontFamily("游ゴシック").Contains("游ゴシック"))
    End Sub

    ' ---------- 配置・サイズ ----------

    Private Sub TestPositionAndSize()
        Dim cases = New Dictionary(Of OverlayPosition, String) From {
            {OverlayPosition.TopLeft, "top: 24px; left: 24px;"},
            {OverlayPosition.TopCenter, "top: 24px; left: 50%;"},
            {OverlayPosition.TopRight, "top: 24px; right: 24px;"},
            {OverlayPosition.BottomLeft, "bottom: 24px; left: 24px;"},
            {OverlayPosition.BottomCenter, "bottom: 24px; left: 50%;"},
            {OverlayPosition.BottomRight, "bottom: 24px; right: 24px;"}}
        For Each pair In cases
            Dim html = HtmlGenerator.Generate(
                New OverlaySettings With {.Position = pair.Key})
            Contains($"position {pair.Key}", html, pair.Value)
        Next

        Dim sized = HtmlGenerator.Generate(New OverlaySettings With {
            .WidthPx = 640, .CornerRadiusPx = 24, .PaddingPx = 12})
        Contains("size 横幅指定", sized, "width: 640px")
        Contains("size 角丸", sized, "border-radius: 24px")
        Contains("size 余白", sized, "padding: 12px 20px")
        Dim auto = HtmlGenerator.Generate(New OverlaySettings With {.WidthPx = 0})
        NotContains("size 自動幅はwidthなし", auto, "width: 0px")
    End Sub

    ' ---------- 拡張フック ----------

    Private Sub TestExtensionHook()
        Dim ext As New HtmlExtension With {
            .ExtraCss = ".extra { color: #123456; }",
            .ExtraBodyHtml = "<div id=""extra"">追加</div>",
            .ExtraScript = "const EXTRA = 1;"}
        Dim html = HtmlGenerator.Generate(New OverlaySettings(), ext)
        Contains("extension CSS差し込み", html, ".extra { color: #123456; }")
        Contains("extension 本文差し込み", html, "id=""extra""")
        Contains("extension JS差し込み", html, "const EXTRA = 1;")
        Check("extension なしでも生成可",
              HtmlGenerator.Generate(New OverlaySettings(), Nothing).Contains("</html>"))
    End Sub

    ' ---------- 設定の保存往復 ----------

    Private Sub TestSettingsRoundTrip(outputDir As String)
        Dim path = IO.Path.Combine(outputDir, "test-settings.json")
        Dim original As New OverlaySettings With {
            .Template = TemplateKind.Notice, .NoticeText = "架空のお知らせ",
            .FontFamily = "Meiryo", .FontSizePx = 72, .TextColor = "#AABBCC",
            .BackgroundOpacity = 33, .Position = OverlayPosition.TopRight,
            .ShowSeconds = False, .WidthPx = 800}
        Check("settings 保存成功", SettingsStore.SaveSettingsTo(path, original))
        Dim loaded = SettingsStore.LoadSettingsFrom(path)
        Check("settings テンプレート往復", loaded.Template = TemplateKind.Notice)
        Check("settings 本文往復", loaded.NoticeText = "架空のお知らせ")
        Check("settings フォント往復", loaded.FontFamily = "Meiryo")
        Check("settings サイズ往復", loaded.FontSizePx = 72)
        Check("settings 色往復", loaded.TextColor = "#AABBCC")
        Check("settings 不透明度往復", loaded.BackgroundOpacity = 33)
        Check("settings 配置往復", loaded.Position = OverlayPosition.TopRight)
        Check("settings 秒表示往復", loaded.ShowSeconds = False)
        Check("settings 横幅往復", loaded.WidthPx = 800)
        Dim parts As New OverlaySettings With {
            .ShowNamePlate = True, .NameText = "架空 太郎", .ShowCountdown = True,
            .CountdownMinutes = 10, .ShowScroll = True, .ScrollText = "告知",
            .CanvasWidth = 1280, .CanvasHeight = 720}
        SettingsStore.SaveSettingsTo(path, parts)
        Dim loadedParts = SettingsStore.LoadSettingsFrom(path)
        Check("settings 部品往復", loadedParts.ShowNamePlate AndAlso
              loadedParts.NameText = "架空 太郎" AndAlso loadedParts.CountdownMinutes = 10 AndAlso
              loadedParts.ScrollText = "告知" AndAlso loadedParts.CanvasWidth = 1280)

        Dim brokenPath = IO.Path.Combine(outputDir, "test-settings-broken.json")
        File.WriteAllText(brokenPath, "{ これはJSONではない", New UTF8Encoding(False))
        Check("settings 壊れたJSONは既定値",
              SettingsStore.LoadSettingsFrom(brokenPath).FontSizePx =
              New OverlaySettings().FontSizePx)
        Check("settings 存在しないファイルは既定値",
              SettingsStore.LoadSettingsFrom(
                  IO.Path.Combine(outputDir, "no-such-file.json")).Template =
              TemplateKind.ClockAndNotice)
    End Sub

    ' ---------- 版の出し分け ----------

    Private Sub TestEditionGates()
        Check("edition 無料版である", EditionGate.Current = Edition.Free)
        Check("edition IsProはFalse", Not EditionGate.IsPro)
        Check("edition 時計可", EditionGate.CanUseClockTemplate)
        Check("edition お知らせ可", EditionGate.CanUseNoticeTemplate)
        Check("edition HTML書き出し可", EditionGate.CanExportHtml)
        Check("edition 経過時間は有料", Not EditionGate.CanUseElapsedTimer)
        Check("edition 目標バーは有料", Not EditionGate.CanUseGoalBar)
        Check("edition アニメーションは有料", Not EditionGate.CanUseAnimation)
        Check("edition プリセットは有料", Not EditionGate.CanUsePresets)
        Check("edition シーン一括は有料", Not EditionGate.CanExportScenes)
        Check("edition 部品ライブラリ可", EditionGate.CanUsePartLibrary)
        Check("edition 出力前チェック可", EditionGate.CanUsePreflightCheck)
        Check("edition 画像埋め込み可", EditionGate.CanUseImageEmbed)
        Check("edition プレビュープリセット可", EditionGate.CanUsePreviewPresets)
        Check("edition プロジェクト保存は有料", Not EditionGate.CanUseProjectSave)
        Check("edition ライブデータは有料", Not EditionGate.CanUseLiveData)
        Check("edition OBS連携は有料", Not EditionGate.CanUseObsWebSocket)
    End Sub

    ' ---------- 部品ライブラリ ----------

    Private Sub TestPartLibrary()
        Check("parts 部品一覧は9件", PartLibrary.All().Count = 9)
        Check("parts 名前で引ける", PartLibrary.Find("waiting") IsNot Nothing)
        Check("parts 未知はNothing", PartLibrary.Find("nope") Is Nothing)
        Dim base As New OverlaySettings With {.TextColor = "#FFD166", .FontSizePx = 60}
        Dim waiting = PartLibrary.Apply(base, "waiting")
        Check("parts 待機はカウントダウン有効", waiting.ShowCountdown)
        Check("parts 待機はスクロール有効", waiting.ShowScroll)
        Check("parts 待機は既定文が入る", waiting.ScrollText <> "" AndAlso waiting.CountdownLabel <> "")
        Check("parts 見た目は保持", waiting.TextColor = "#FFD166" AndAlso waiting.FontSizePx = 60)
        Check("parts 元設定は不変", Not base.ShowCountdown)
        Dim nameplate = PartLibrary.Apply(base, "nameplate")
        Check("parts 名前テロップ有効", nameplate.ShowNamePlate AndAlso nameplate.NameText <> "")
        Dim unknown = PartLibrary.Apply(base, "unknown-id")
        Check("parts 未知idはそのまま", unknown.TextColor = "#FFD166" AndAlso Not unknown.ShowScroll)
        Dim html = HtmlGenerator.Generate(PartLibrary.Apply(
            New OverlaySettings With {.NameText = "架空 太郎", .SubNameText = "配信者"}, "nameplate"))
        Contains("parts 名前テロップ要素", html, "id=""nameplateName""")
        Contains("parts 名前表示", html, "架空 太郎")
        Contains("parts 肩書き表示", html, "配信者")
        Check("parts 外部参照なし", Not HtmlGenerator.HasExternalReference(html))
    End Sub

    Private Sub TestCountdownScroll()
        Dim s As New OverlaySettings With {
            .ShowCountdown = True, .CountdownLabel = "開始まで", .CountdownMinutes = 5,
            .CountdownFinishedText = "開始します",
            .ShowScroll = True, .ScrollText = "告知テスト", .ScrollSeconds = 12}
        Dim html = HtmlGenerator.Generate(s)
        Contains("countdown 要素", html, "id=""countdownTime""")
        Contains("countdown 秒数", html, "const COUNTDOWN_SECONDS = 300")
        Contains("countdown 終了文", html, "開始します")
        Contains("countdown 更新関数", html, "function updateCountdown()")
        Contains("scroll 要素", html, "id=""scrollInner""")
        Contains("scroll 本文", html, "告知テスト")
        Contains("scroll 速度", html, "animation: overlayScroll 12s linear infinite")
        Contains("scroll keyframes", html, "@keyframes overlayScroll")
        Check("countdown/scroll 外部参照なし", Not HtmlGenerator.HasExternalReference(html))
        Dim off = HtmlGenerator.Generate(New OverlaySettings())
        NotContains("countdown 無効時は要素なし", off, "countdownTime")
        NotContains("scroll 無効時は要素なし", off, "scrollInner")
        Dim evil As New OverlaySettings With {
            .ShowCountdown = True, .CountdownFinishedText = """; alert(1); //"}
        Dim evilHtml = HtmlGenerator.Generate(evil)
        NotContains("countdown 終了文はJSONエスケープ", evilHtml, """; alert(1); //")
    End Sub

    ' ---------- 画像Base64埋め込み ----------

    Private Function FakePngBytes(extra As Integer) As Byte()
        Dim header = New Byte() {&H89, &H50, &H4E, &H47, &HD, &HA, &H1A, &HA}
        Dim bytes(header.Length + extra - 1) As Byte
        Array.Copy(header, bytes, header.Length)
        Return bytes
    End Function

    Private Sub TestImageEmbed(outputDir As String)
        Dim png = ImageEmbedder.EmbedBytes(FakePngBytes(100))
        Check("image PNG判定", png IsNot Nothing AndAlso png.MimeType = "image/png")
        Check("image data URI", png.DataUri.StartsWith("data:image/png;base64,"))
        Check("image 小容量は警告なし", png.WarningLevel = 0)
        Check("image JPEG判定",
              ImageEmbedder.DetectMimeType(New Byte() {&HFF, &HD8, &HFF, 0}) = "image/jpeg")
        Check("image GIF判定",
              ImageEmbedder.DetectMimeType(New Byte() {&H47, &H49, &H46, &H38, &H39, &H61}) = "image/gif")
        Check("image 画像でないものはNothing",
              ImageEmbedder.EmbedBytes(Text.Encoding.UTF8.GetBytes("hello")) Is Nothing)
        Check("image 容量警告しきい値",
              ImageEmbedder.WarningLevelFor(ImageEmbedder.WarnBytes + 1) = 1)
        Check("image 容量過大しきい値",
              ImageEmbedder.WarningLevelFor(ImageEmbedder.TooLargeBytes + 1) = 2)
        Check("image 容量表示KB", ImageEmbedder.FormatBytes(2048) = "2.0 KB")

        Dim imagePath = IO.Path.Combine(outputDir, "test-image.png")
        File.WriteAllBytes(imagePath, FakePngBytes(200))
        Dim s As New OverlaySettings With {
            .EmbedImage = True, .ImagePath = imagePath, .ImageWidthPx = 320}
        Dim html = HtmlGenerator.Generate(s)
        Contains("image 埋め込みimg", html, "id=""overlayImage""")
        Contains("image data URI埋め込み", html, "src=""data:image/png;base64,")
        Contains("image 表示幅", html, "width=""320""")
        NotContains("image 実パスは入らない", html, imagePath)
        Check("image 埋め込みでも外部参照なし", Not HtmlGenerator.HasExternalReference(html))
        Check("image 外部srcは外部参照",
              HtmlGenerator.HasExternalReference("<img src=""logo.png"">"))
    End Sub

    ' ---------- 出力前チェック ----------

    Private Sub TestPreflight(outputDir As String)
        Dim okSettings As New OverlaySettings()
        Dim okHtml = HtmlGenerator.Generate(okSettings)
        Check("preflight 正常は指摘なし",
              ExportPreflight.Check(okSettings, okHtml).Count = 0)

        Dim missing As New OverlaySettings With {
            .EmbedImage = True,
            .ImagePath = IO.Path.Combine(outputDir, "no-such-image.png")}
        Dim missingIssues = ExportPreflight.Check(missing, HtmlGenerator.Generate(missing))
        Check("preflight 素材欠落を検出",
              missingIssues.Any(Function(i) i.Code = "image-missing" AndAlso
                                            i.Severity = PreflightSeverity.Error))

        Dim absIssues = ExportPreflight.Check(okSettings,
            "<html><body>C:\Users\someone\logo.png</body></html>")
        Check("preflight 絶対パスを検出",
              absIssues.Any(Function(i) i.Code = "absolute-path"))
        Check("preflight UNCパス判定",
              ExportPreflight.ContainsAbsolutePath("\\server\share\file.html"))
        Check("preflight 相対パスは誤検出しない",
              Not ExportPreflight.ContainsAbsolutePath("<a href=""#top"">top</a>"))

        Dim mojibakeIssues = ExportPreflight.Check(
            New OverlaySettings With {.NoticeText = "文字化け" & ChrW(&HFFFD)},
            okHtml)
        Check("preflight 文字化けを検出",
              mojibakeIssues.Any(Function(i) i.Code = "mojibake"))
        Check("preflight 通常文は文字化けでない",
              Not ExportPreflight.ContainsMojibake("まもなく配信を開始します"))

        Dim externalIssues = ExportPreflight.Check(okSettings,
            "<html><head><link rel=""stylesheet"" href=""style.css""></head></html>")
        Check("preflight 外部参照を検出",
              externalIssues.Any(Function(i) i.Code = "external-reference"))

        Dim emptyScroll As New OverlaySettings With {.ShowScroll = True, .ScrollText = " "}
        Check("preflight 空スクロールを検出",
              ExportPreflight.Check(emptyScroll, okHtml).
                  Any(Function(i) i.Code = "scroll-empty"))
        Check("preflight HasErrors判定", ExportPreflight.HasErrors(missingIssues))
        Check("preflight 整形にエラー表示",
              ExportPreflight.FormatIssues(missingIssues).Contains("[エラー]"))
    End Sub

    ' ---------- 解像度プリセット/セーフエリア ----------

    Private Sub TestPreviewPresets()
        Check("preset 一覧あり", PreviewPresets.All().Count >= 5)
        Check("preset フルHD位置", PreviewPresets.IndexOfSize(1920, 1080) = 0)
        Check("preset 縦位置", PreviewPresets.IndexOfSize(1080, 1920) >= 0)
        Check("preset 未知サイズは-1", PreviewPresets.IndexOfSize(1234, 567) = -1)
        Dim safe = PreviewPresets.SafeArea(1920, 1080, 5.0)
        Check("safe 余白X", Math.Abs(safe.X - 96) < 0.01)
        Check("safe 幅", Math.Abs(safe.Width - 1728) < 0.01)
        Check("safe 高さ", Math.Abs(safe.Height - 972) < 0.01)
        Check("checker 市松", PreviewPresets.CheckerCellIsDark(0, 0) = False AndAlso
              PreviewPresets.CheckerCellIsDark(1, 0) AndAlso
              PreviewPresets.CheckerCellIsDark(1, 1) = False)
        Check("preset FitScale横", Math.Abs(PreviewPresets.FitScale(1920, 1080, 960, 1080) - 0.5) < 0.001)
        Dim s As New OverlaySettings With {.CanvasWidth = 1080, .CanvasHeight = 1920}
        s.Normalize()
        Check("preset 縦キャンバス保持", s.CanvasWidth = 1080 AndAlso s.CanvasHeight = 1920)
    End Sub

    ' ---------- サンプル生成 ----------

    Private Sub TestSamples(outputDir As String)
        Dim clockPath = IO.Path.Combine(outputDir, "sample-overlay-clock.html")
        File.WriteAllText(clockPath, HtmlGenerator.Generate(New OverlaySettings With {
            .Template = TemplateKind.Clock, .NoticeText = ""}),
            New UTF8Encoding(False))
        Dim noticePath = IO.Path.Combine(outputDir, "sample-overlay-notice.html")
        File.WriteAllText(noticePath, HtmlGenerator.Generate(New OverlaySettings With {
            .Template = TemplateKind.ClockAndNotice,
            .NoticeText = "架空チャンネルの配信は20時からです"}),
            New UTF8Encoding(False))
        Check("samples 時計サンプル生成", File.Exists(clockPath) AndAlso
              File.ReadAllText(clockPath, Encoding.UTF8).Contains("clockTime"))
        Check("samples お知らせサンプル生成", File.Exists(noticePath) AndAlso
              File.ReadAllText(noticePath, Encoding.UTF8).Contains("架空チャンネル"))
        Dim waitingPath = IO.Path.Combine(outputDir, "sample-overlay-waiting.html")
        File.WriteAllText(waitingPath, HtmlGenerator.Generate(PartLibrary.Apply(
            New OverlaySettings With {.NoticeText = "架空チャンネルの待機画面です"}, "waiting")),
            New UTF8Encoding(False))
        Check("samples 待機画面サンプル生成",
              File.ReadAllText(waitingPath, Encoding.UTF8).Contains("countdownTime"))
        Check("samples 外部参照なし",
              Not HtmlGenerator.HasExternalReference(File.ReadAllText(clockPath, Encoding.UTF8)) AndAlso
              Not HtmlGenerator.HasExternalReference(File.ReadAllText(noticePath, Encoding.UTF8)))
    End Sub

End Module
