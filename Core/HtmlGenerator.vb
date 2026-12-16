Imports System.Globalization
Imports System.Net
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions

''' <summary>
''' 生成HTMLへの追加断片。有料版が経過時間・目標バー等を差し込むための
''' 汎用フックで、このクラス自体は無料版にも含まれる。
''' </summary>
Public Class HtmlExtension
    Public Property ExtraCss As String = ""
    Public Property ExtraBodyHtml As String = ""
    Public Property ExtraScript As String = ""
End Class

''' <summary>
''' OBSブラウザソース用の単体HTMLを生成する。
''' 外部CDN・外部ファイルには一切依存せず、CSSとJavaScriptを埋め込む。
''' 利用者の入力(お知らせ文・フォント名・色)は必ずエスケープ/検証してから入れる。
''' </summary>
Public Module HtmlGenerator

    Public Function Generate(settings As OverlaySettings) As String
        Return Generate(settings, Nothing)
    End Function

    Public Function Generate(settings As OverlaySettings, extension As HtmlExtension) As String
        Dim s = settings.Clone()
        s.Normalize()
        If extension Is Nothing Then extension = New HtmlExtension()

        Dim showClock = (s.Template <> TemplateKind.Notice)
        Dim showNotice = (s.Template <> TemplateKind.Clock)
        Dim fontCss = SanitizeFontFamily(s.FontFamily)
        Dim bgRgba = ColorUtil.ToRgba(s.BackgroundColor, s.BackgroundOpacity)
        Dim widthCss = If(s.WidthPx > 0,
                          $"width: {s.WidthPx}px; max-width: calc(100vw - 48px);",
                          "max-width: calc(100vw - 48px);")
        Dim noticeFontSize = Math.Max(14, CInt(Math.Round(s.FontSizePx * 0.62)))

        Dim sb As New StringBuilder()
        sb.AppendLine("<!DOCTYPE html>")
        sb.AppendLine("<html lang=""ja"">")
        sb.AppendLine("<head>")
        sb.AppendLine("<meta charset=""utf-8"">")
        sb.AppendLine("<meta name=""viewport"" content=""width=device-width, initial-scale=1"">")
        sb.AppendLine("<title>OBSオーバーレイ</title>")
        sb.AppendLine("<style>")
        sb.AppendLine("* { box-sizing: border-box; }")
        sb.AppendLine("html, body { margin: 0; padding: 0; background: transparent; overflow: hidden; }")
        sb.AppendLine("body { font-family: " & fontCss & "; }")
        sb.AppendLine(".overlay {")
        sb.AppendLine("  position: fixed;")
        sb.AppendLine(PositionCss(s.Position))
        sb.AppendLine($"  {widthCss}")
        sb.AppendLine($"  padding: {s.PaddingPx}px {s.PaddingPx + 8}px;")
        sb.AppendLine($"  border-radius: {s.CornerRadiusPx}px;")
        sb.AppendLine($"  border-left: 8px solid {s.AccentColor};")
        sb.AppendLine($"  background: {bgRgba};")
        sb.AppendLine($"  color: {s.TextColor};")
        sb.AppendLine("  line-height: 1.35;")
        sb.AppendLine("}")
        If showClock Then
            sb.AppendLine(".clock-date {")
            sb.AppendLine($"  font-size: {Math.Max(13, CInt(Math.Round(s.FontSizePx * 0.42)))}px;")
            sb.AppendLine($"  color: {s.AccentColor};")
            sb.AppendLine("  letter-spacing: 0.08em;")
            sb.AppendLine("}")
            sb.AppendLine(".clock-time {")
            sb.AppendLine($"  font-size: {s.FontSizePx}px;")
            sb.AppendLine($"  font-weight: {If(s.Bold, "700", "400")};")
            sb.AppendLine("  font-variant-numeric: tabular-nums;")
            sb.AppendLine("  white-space: nowrap;")
            sb.AppendLine("}")
        End If
        If showNotice Then
            sb.AppendLine(".notice {")
            sb.AppendLine($"  font-size: {noticeFontSize}px;")
            sb.AppendLine($"  font-weight: {If(s.Bold, "700", "400")};")
            sb.AppendLine("  overflow-wrap: anywhere;")
            sb.AppendLine("}")
        End If
        If s.ShowNamePlate Then
            sb.AppendLine(".nameplate { margin-bottom: 10px; }")
            sb.AppendLine($".nameplate-name {{ font-size: {Math.Max(20, CInt(Math.Round(s.FontSizePx * 0.85)))}px; font-weight: 700; line-height: 1.2; }}")
            sb.AppendLine($".nameplate-sub {{ font-size: {Math.Max(13, CInt(Math.Round(s.FontSizePx * 0.42)))}px; color: {s.AccentColor}; letter-spacing: 0.08em; }}")
        End If
        If s.ShowCountdown Then
            sb.AppendLine(".countdown { margin-top: 10px; }")
            sb.AppendLine($".countdown-label {{ font-size: {Math.Max(13, CInt(Math.Round(s.FontSizePx * 0.42)))}px; color: {s.AccentColor}; letter-spacing: 0.08em; }}")
            sb.AppendLine($".countdown-time {{ font-size: {s.FontSizePx}px; font-weight: 700; font-variant-numeric: tabular-nums; white-space: nowrap; }}")
        End If
        If s.ShowScroll Then
            sb.AppendLine(".scroll { margin-top: 10px; overflow: hidden; white-space: nowrap; }")
            sb.AppendLine($".scroll-inner {{ display: inline-block; padding-left: 100%; font-size: {noticeFontSize}px; font-weight: {If(s.Bold, "700", "400")}; animation: overlayScroll {s.ScrollSeconds}s linear infinite; }}")
            sb.AppendLine("@keyframes overlayScroll { from { transform: translateX(0); } to { transform: translateX(-100%); } }")
        End If
        If s.EmbedImage Then
            sb.AppendLine(".overlay-image { display: block; max-width: 100%; height: auto; margin-bottom: 10px; }")
        End If
        If Not String.IsNullOrEmpty(extension.ExtraCss) Then sb.AppendLine(extension.ExtraCss)
        sb.AppendLine("</style>")
        sb.AppendLine("</head>")
        sb.AppendLine("<body>")
        sb.AppendLine("<main class=""overlay"" id=""overlay"">")
        If s.EmbedImage Then
            Dim embedded = ImageEmbedder.TryEmbed(s.ImagePath)
            If embedded IsNot Nothing Then
                Dim imgWidth = If(s.ImageWidthPx > 0, $" width=""{s.ImageWidthPx}""", "")
                sb.AppendLine($"  <img class=""overlay-image"" id=""overlayImage"" alt="""" src=""{embedded.DataUri}""{imgWidth}>")
            End If
        End If
        If s.ShowNamePlate Then
            sb.AppendLine("  <div class=""nameplate"" id=""nameplate"">")
            sb.AppendLine($"    <div class=""nameplate-name"" id=""nameplateName"">{EncodeNoticeText(s.NameText)}</div>")
            If Not String.IsNullOrWhiteSpace(s.SubNameText) Then
                sb.AppendLine($"    <div class=""nameplate-sub"" id=""nameplateSub"">{EncodeNoticeText(s.SubNameText)}</div>")
            End If
            sb.AppendLine("  </div>")
        End If
        If showClock Then
            If s.ShowDate Then sb.AppendLine("  <div class=""clock-date"" id=""clockDate""></div>")
            sb.AppendLine("  <div class=""clock-time"" id=""clockTime"">--:--</div>")
        End If
        If showNotice Then
            sb.AppendLine($"  <div class=""notice"" id=""notice"">{EncodeNoticeText(s.NoticeText)}</div>")
        End If
        If s.ShowCountdown Then
            sb.AppendLine("  <div class=""countdown"" id=""countdown"">")
            sb.AppendLine($"    <div class=""countdown-label"">{EncodeNoticeText(s.CountdownLabel)}</div>")
            sb.AppendLine("    <div class=""countdown-time"" id=""countdownTime"">--:--</div>")
            sb.AppendLine("  </div>")
        End If
        If s.ShowScroll Then
            sb.AppendLine($"  <div class=""scroll"" id=""scroll""><span class=""scroll-inner"" id=""scrollInner"">{EncodeNoticeText(s.ScrollText)}</span></div>")
        End If
        If Not String.IsNullOrEmpty(extension.ExtraBodyHtml) Then sb.AppendLine(extension.ExtraBodyHtml)
        sb.AppendLine("</main>")
        sb.AppendLine("<script>")
        sb.AppendLine("""use strict"";")
        If showClock Then sb.Append(ClockScript(s))
        If s.ShowCountdown Then sb.Append(CountdownScript(s))
        If Not String.IsNullOrEmpty(extension.ExtraScript) Then sb.AppendLine(extension.ExtraScript)
        sb.AppendLine("</script>")
        sb.AppendLine("</body>")
        sb.AppendLine("</html>")
        Return sb.ToString()
    End Function

    Private Function ClockScript(s As OverlaySettings) As String
        Dim sb As New StringBuilder()
        sb.AppendLine("const SHOW_DATE = " & If(s.ShowDate, "true", "false") & ";")
        sb.AppendLine("const SHOW_SECONDS = " & If(s.ShowSeconds, "true", "false") & ";")
        sb.AppendLine("const USE_24_HOUR = " & If(s.Use24Hour, "true", "false") & ";")
        sb.AppendLine("const WEEKDAYS = [""日"", ""月"", ""火"", ""水"", ""木"", ""金"", ""土""];")
        sb.AppendLine("function pad2(n) { return String(n).padStart(2, ""0""); }")
        sb.AppendLine("function updateClock() {")
        sb.AppendLine("  const now = new Date();")
        sb.AppendLine("  let hours = now.getHours();")
        sb.AppendLine("  let suffix = """";")
        sb.AppendLine("  if (!USE_24_HOUR) {")
        sb.AppendLine("    suffix = hours < 12 ? "" AM"" : "" PM"";")
        sb.AppendLine("    hours = hours % 12;")
        sb.AppendLine("    if (hours === 0) { hours = 12; }")
        sb.AppendLine("  }")
        sb.AppendLine("  let timeText = pad2(hours) + "":"" + pad2(now.getMinutes());")
        sb.AppendLine("  if (SHOW_SECONDS) { timeText += "":"" + pad2(now.getSeconds()); }")
        sb.AppendLine("  timeText += suffix;")
        sb.AppendLine("  document.getElementById(""clockTime"").textContent = timeText;")
        sb.AppendLine("  if (SHOW_DATE) {")
        sb.AppendLine("    const dateText = now.getFullYear() + ""/"" + pad2(now.getMonth() + 1) + ""/"" +")
        sb.AppendLine("      pad2(now.getDate()) + "" ("" + WEEKDAYS[now.getDay()] + "")"";")
        sb.AppendLine("    document.getElementById(""clockDate"").textContent = dateText;")
        sb.AppendLine("  }")
        sb.AppendLine("}")
        sb.AppendLine("updateClock();")
        sb.AppendLine("setInterval(updateClock, 250);")
        Return sb.ToString()
    End Function

    Private Function CountdownScript(s As OverlaySettings) As String
        Dim sb As New StringBuilder()
        sb.AppendLine($"const COUNTDOWN_SECONDS = {s.CountdownMinutes * 60};")
        sb.AppendLine("const COUNTDOWN_FINISHED = " & JsonSerializer.Serialize(s.CountdownFinishedText) & ";")
        sb.AppendLine("const COUNTDOWN_END = Date.now() + COUNTDOWN_SECONDS * 1000;")
        sb.AppendLine("function updateCountdown() {")
        sb.AppendLine("  const remain = Math.max(0, Math.ceil((COUNTDOWN_END - Date.now()) / 1000));")
        sb.AppendLine("  const el = document.getElementById(""countdownTime"");")
        sb.AppendLine("  if (remain <= 0) { el.textContent = COUNTDOWN_FINISHED; return; }")
        sb.AppendLine("  const h = Math.floor(remain / 3600);")
        sb.AppendLine("  const m = Math.floor((remain % 3600) / 60);")
        sb.AppendLine("  const sec = remain % 60;")
        sb.AppendLine("  const mm = String(m).padStart(2, ""0"");")
        sb.AppendLine("  const ss = String(sec).padStart(2, ""0"");")
        sb.AppendLine("  el.textContent = h > 0 ? h + "":"" + mm + "":"" + ss : mm + "":"" + ss;")
        sb.AppendLine("}")
        sb.AppendLine("updateCountdown();")
        sb.AppendLine("setInterval(updateCountdown, 250);")
        Return sb.ToString()
    End Function

    Private Function PositionCss(position As OverlayPosition) As String
        Select Case position
            Case OverlayPosition.TopLeft
                Return "  top: 24px; left: 24px;"
            Case OverlayPosition.TopCenter
                Return "  top: 24px; left: 50%; transform: translateX(-50%);"
            Case OverlayPosition.TopRight
                Return "  top: 24px; right: 24px;"
            Case OverlayPosition.BottomCenter
                Return "  bottom: 24px; left: 50%; transform: translateX(-50%);"
            Case OverlayPosition.BottomRight
                Return "  bottom: 24px; right: 24px;"
            Case Else
                Return "  bottom: 24px; left: 24px;"
        End Select
    End Function

    ''' <summary>お知らせ文をHTMLエスケープし、改行を br へ変換する。</summary>
    Public Function EncodeNoticeText(text As String) As String
        If text Is Nothing Then Return ""
        Dim normalized = text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf)
        Dim encoded = WebUtility.HtmlEncode(normalized)
        Return encoded.Replace(vbLf, "<br>")
    End Function

    ''' <summary>
    ''' フォント名をCSSへ安全に入れられる形にする。
    ''' 引用符や区切り文字を含む名前は取り除き、常に汎用フォントへ落とす。
    ''' </summary>
    Public Function SanitizeFontFamily(fontFamily As String) As String
        Dim cleaned As New StringBuilder()
        If fontFamily IsNot Nothing Then
            For Each c In fontFamily.Trim()
                If Char.IsLetterOrDigit(c) OrElse c = " "c OrElse c = "-"c OrElse c = "_"c Then
                    cleaned.Append(c)
                End If
            Next
        End If
        Dim name = cleaned.ToString().Trim()
        If name.Length = 0 OrElse name.Length > 64 Then name = "Yu Gothic UI"
        Return $"'{name}', 'Hiragino Kaku Gothic ProN', 'Noto Sans JP', sans-serif"
    End Function

    ''' <summary>
    ''' 生成HTMLが外部参照を持っていないか(単体で動くか)を確認する。
    ''' Base64埋め込み画像(data:image/...)は単体に含まれるため外部参照に数えない。
    ''' </summary>
    Public Function HasExternalReference(html As String) As Boolean
        If String.IsNullOrEmpty(html) Then Return False
        Dim lower = html.ToLowerInvariant()
        If lower.Contains("http://") OrElse lower.Contains("https://") OrElse
           lower.Contains("<link") OrElse lower.Contains("@import") OrElse
           lower.Contains("url(") Then Return True
        If Regex.IsMatch(html, "src\s*=\s*""(?!data:image/)", RegexOptions.IgnoreCase) Then Return True
        If Regex.IsMatch(html, "href\s*=\s*""(?!#)", RegexOptions.IgnoreCase) Then Return True
        Return False
    End Function

End Module
