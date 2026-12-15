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
        Check("samples 外部参照なし",
              Not HtmlGenerator.HasExternalReference(File.ReadAllText(clockPath, Encoding.UTF8)) AndAlso
              Not HtmlGenerator.HasExternalReference(File.ReadAllText(noticePath, Encoding.UTF8)))
    End Sub

End Module
