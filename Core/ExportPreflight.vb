Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions

Public Enum PreflightSeverity
    Warning = 0
    [Error] = 1
End Enum

''' <summary>出力前チェックの指摘1件。</summary>
Public Class PreflightIssue
    Public Property Severity As PreflightSeverity
    Public Property Code As String = ""
    Public Property Message As String = ""
    Public Overrides Function ToString() As String
        Return $"[{If(Severity = PreflightSeverity.Error, "エラー", "警告")}] {Message}"
    End Function
End Class

''' <summary>
''' 出力前チェック。素材欠落・絶対パスの混入・文字化け・外部参照・
''' 容量過大などを書き出し前に検出する。生成HTMLは単体で動く前提。
''' </summary>
Public Module ExportPreflight

    ''' <summary>HTML全体がこの容量を超えたら警告する。</summary>
    Public Const HtmlWarnBytes As Long = 2000000
    ''' <summary>HTML全体がこの容量を超えたらエラーにする。</summary>
    Public Const HtmlErrorBytes As Long = 8000000

    Private ReadOnly MojibakePatterns As String() = {
        ChrW(&HFFFD), "Ã", "â€", "縺", "繧", "繝", "譁", "�"}

    Public Function Check(settings As OverlaySettings, html As String) As List(Of PreflightIssue)
        Dim issues As New List(Of PreflightIssue)()
        If settings Is Nothing Then settings = New OverlaySettings()
        If html Is Nothing Then html = ""

        ' --- 素材欠落 ---
        If settings.EmbedImage Then
            If String.IsNullOrWhiteSpace(settings.ImagePath) Then
                Add(issues, PreflightSeverity.Error, "image-missing",
                    "画像の埋め込みが有効ですが、画像ファイルが選ばれていません。")
            ElseIf Not File.Exists(settings.ImagePath) Then
                Add(issues, PreflightSeverity.Error, "image-missing",
                    "埋め込む画像ファイルが見つかりません。素材の場所を確認してください。")
            Else
                Dim embedded = ImageEmbedder.TryEmbed(settings.ImagePath)
                If embedded Is Nothing Then
                    Add(issues, PreflightSeverity.Error, "image-format",
                        "選んだファイルは対応画像(PNG/JPEG/GIF/WebP/BMP)として読めません。")
                ElseIf embedded.WarningLevel = 2 Then
                    Add(issues, PreflightSeverity.Warning, "image-size", embedded.Message)
                ElseIf embedded.WarningLevel = 1 Then
                    Add(issues, PreflightSeverity.Warning, "image-size", embedded.Message)
                End If
                If Not html.Contains("data:image/") Then
                    Add(issues, PreflightSeverity.Error, "image-not-embedded",
                        "画像がHTMLへ埋め込まれていません。書き出し直してください。")
                End If
            End If
        ElseIf Not String.IsNullOrWhiteSpace(settings.ImagePath) AndAlso
               Not File.Exists(settings.ImagePath) Then
            Add(issues, PreflightSeverity.Warning, "image-missing",
                "指定した画像ファイルが見つかりません(埋め込み無効のためHTMLには影響しません)。")
        End If

        ' --- 部品の空欄 ---
        If settings.ShowNamePlate AndAlso String.IsNullOrWhiteSpace(settings.NameText) Then
            Add(issues, PreflightSeverity.Error, "nameplate-empty",
                "名前テロップが有効ですが、名前が空です。")
        End If
        If settings.ShowCountdown AndAlso settings.CountdownMinutes <= 0 Then
            Add(issues, PreflightSeverity.Error, "countdown-invalid",
                "カウントダウンの分数は1分以上にしてください。")
        End If
        If settings.ShowScroll AndAlso String.IsNullOrWhiteSpace(settings.ScrollText) Then
            Add(issues, PreflightSeverity.Error, "scroll-empty",
                "告知スクロールが有効ですが、告知文が空です。")
        End If

        ' --- 絶対パス混入 ---
        If ContainsAbsolutePath(html) OrElse
           (Not String.IsNullOrWhiteSpace(settings.ImagePath) AndAlso
            html.Contains(settings.ImagePath)) Then
            Add(issues, PreflightSeverity.Error, "absolute-path",
                "生成HTMLにパソコン内の絶対パスが含まれています。" &
                "配布・共有すると場所が漏れるため、書き出しを中止してください。")
        End If

        ' --- 文字化け ---
        If ContainsMojibake(html) OrElse ContainsMojibake(settings.NoticeText) OrElse
           ContainsMojibake(settings.NameText) OrElse ContainsMojibake(settings.ScrollText) OrElse
           ContainsMojibake(settings.CountdownLabel) Then
            Add(issues, PreflightSeverity.Warning, "mojibake",
                "文字化けの可能性がある文字が含まれています。表示文を確認してください。")
        End If

        ' --- 外部参照(単体HTMLの前提を壊すもの) ---
        If HtmlGenerator.HasExternalReference(html) Then
            Add(issues, PreflightSeverity.Error, "external-reference",
                "生成HTMLに外部参照(http/https/外部ファイル)が含まれています。" &
                "単体ファイルで動かなくなるため、書き出しを中止してください。")
        End If

        ' --- 容量 ---
        Dim htmlBytes = Encoding.UTF8.GetByteCount(html)
        If htmlBytes > HtmlErrorBytes Then
            Add(issues, PreflightSeverity.Error, "html-size",
                $"HTMLが大きすぎます({ImageEmbedder.FormatBytes(htmlBytes)})。" &
                "埋め込み画像を縮小してください。")
        ElseIf htmlBytes > HtmlWarnBytes Then
            Add(issues, PreflightSeverity.Warning, "html-size",
                $"HTMLがやや大きいです({ImageEmbedder.FormatBytes(htmlBytes)})。" &
                "OBSの読み込みが遅くなる場合があります。")
        End If

        Return issues
    End Function

    Public Function HasErrors(issues As List(Of PreflightIssue)) As Boolean
        Return issues IsNot Nothing AndAlso
               issues.Any(Function(i) i.Severity = PreflightSeverity.Error)
    End Function

    Public Function FormatIssues(issues As List(Of PreflightIssue)) As String
        If issues Is Nothing OrElse issues.Count = 0 Then
            Return "出力前チェック: 問題は見つかりませんでした。"
        End If
        Return String.Join(vbLf, issues.Select(Function(i) i.ToString()))
    End Function

    ''' <summary>Windows絶対パス・UNC・file://・Unixホームパスらしい文字列か。</summary>
    Public Function ContainsAbsolutePath(text As String) As Boolean
        If String.IsNullOrEmpty(text) Then Return False
        If Regex.IsMatch(text, "(?<![A-Za-z0-9])[A-Za-z]:[\\/]") Then Return True
        If Regex.IsMatch(text, "\\\\[^\s\\]+\\[^\s\\]+") Then Return True
        Dim lower = text.ToLowerInvariant()
        Return lower.Contains("file://") OrElse lower.Contains("/home/") OrElse
               lower.Contains("/users/")
    End Function

    ''' <summary>置換文字・典型的な文字化け断片・制御文字を含むか。</summary>
    Public Function ContainsMojibake(text As String) As Boolean
        If String.IsNullOrEmpty(text) Then Return False
        For Each pattern In MojibakePatterns
            If text.Contains(pattern) Then Return True
        Next
        For Each c In text
            If Char.IsControl(c) AndAlso c <> vbTab AndAlso c <> vbCr AndAlso c <> vbLf Then
                Return True
            End If
        Next
        Return False
    End Function

    Private Sub Add(issues As List(Of PreflightIssue), severity As PreflightSeverity,
                    code As String, message As String)
        issues.Add(New PreflightIssue With {
            .Severity = severity, .Code = code, .Message = message})
    End Sub

End Module
