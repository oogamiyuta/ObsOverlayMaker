Imports System.Globalization

''' <summary>オーバーレイのテンプレート種別。</summary>
Public Enum TemplateKind
    Clock = 0
    Notice = 1
    ClockAndNotice = 2
End Enum

''' <summary>画面上の配置位置。</summary>
Public Enum OverlayPosition
    TopLeft = 0
    TopCenter = 1
    TopRight = 2
    BottomLeft = 3
    BottomCenter = 4
    BottomRight = 5
End Enum

''' <summary>
''' オーバーレイの見た目設定。色は "#RRGGBB" 形式の文字列で持つ
''' (プリセットJSONやHTML生成でそのまま扱えるため)。
''' </summary>
Public Class OverlaySettings

    Public Property Template As TemplateKind = TemplateKind.ClockAndNotice
    Public Property NoticeText As String = "まもなく配信を開始します"
    Public Property FontFamily As String = "Yu Gothic UI"
    Public Property FontSizePx As Integer = 48
    Public Property TextColor As String = "#FFFFFF"
    Public Property BackgroundColor As String = "#101828"
    ''' <summary>背景の不透明度(0=透明、100=不透明)。</summary>
    Public Property BackgroundOpacity As Integer = 72
    Public Property AccentColor As String = "#38BDF8"
    Public Property Position As OverlayPosition = OverlayPosition.BottomLeft
    Public Property ShowDate As Boolean = True
    Public Property ShowSeconds As Boolean = True
    Public Property Use24Hour As Boolean = True
    Public Property CornerRadiusPx As Integer = 16
    Public Property PaddingPx As Integer = 20
    ''' <summary>オーバーレイの横幅(px)。0の場合は内容に合わせる。</summary>
    Public Property WidthPx As Integer = 0
    Public Property Bold As Boolean = True

    ' --- テンプレート部品(部品ライブラリ) ---
    Public Property ShowNamePlate As Boolean = False
    Public Property NameText As String = ""
    Public Property SubNameText As String = ""
    Public Property ShowCountdown As Boolean = False
    Public Property CountdownLabel As String = "配信開始まで"
    ''' <summary>カウントダウンの分数(HTML表示時点から数える)。</summary>
    Public Property CountdownMinutes As Integer = 5
    Public Property CountdownFinishedText As String = "まもなく開始します"
    Public Property ShowScroll As Boolean = False
    Public Property ScrollText As String = ""
    ''' <summary>告知スクロールが1周する秒数。</summary>
    Public Property ScrollSeconds As Integer = 20

    ' --- 画像素材(Base64埋め込み) ---
    ''' <summary>埋め込む画像の場所(このパソコン内だけの設定。HTMLには入れない)。</summary>
    Public Property ImagePath As String = ""
    Public Property EmbedImage As Boolean = False
    ''' <summary>埋め込み画像の表示幅(px)。0の場合は元サイズ(枠内に収める)。</summary>
    Public Property ImageWidthPx As Integer = 0

    ' --- プレビュー(OBS解像度・セーフエリア) ---
    Public Property CanvasWidth As Integer = 1920
    Public Property CanvasHeight As Integer = 1080
    Public Property ShowSafeArea As Boolean = True
    Public Property PreviewChecker As Boolean = True


    Public Function Clone() As OverlaySettings
        Return DirectCast(MemberwiseClone(), OverlaySettings)
    End Function

    ''' <summary>範囲外の値を丸め、不正な色は既定色へ戻す。</summary>
    Public Sub Normalize()
        If NoticeText Is Nothing Then NoticeText = ""
        If NameText Is Nothing Then NameText = ""
        If SubNameText Is Nothing Then SubNameText = ""
        If CountdownLabel Is Nothing Then CountdownLabel = ""
        If CountdownFinishedText Is Nothing Then CountdownFinishedText = ""
        If ScrollText Is Nothing Then ScrollText = ""
        If ImagePath Is Nothing Then ImagePath = ""
        CountdownMinutes = Clamp(CountdownMinutes, 1, 600)
        ScrollSeconds = Clamp(ScrollSeconds, 5, 120)
        ImageWidthPx = If(ImageWidthPx <= 0, 0, Clamp(ImageWidthPx, 40, 1920))
        CanvasWidth = Clamp(CanvasWidth, 320, 7680)
        CanvasHeight = Clamp(CanvasHeight, 240, 4320)
        If String.IsNullOrWhiteSpace(FontFamily) Then FontFamily = "Yu Gothic UI"
        FontSizePx = Clamp(FontSizePx, 12, 200)
        BackgroundOpacity = Clamp(BackgroundOpacity, 0, 100)
        CornerRadiusPx = Clamp(CornerRadiusPx, 0, 80)
        PaddingPx = Clamp(PaddingPx, 0, 80)
        WidthPx = If(WidthPx <= 0, 0, Clamp(WidthPx, 160, 1920))
        TextColor = ColorUtil.NormalizeHex(TextColor, "#FFFFFF")
        BackgroundColor = ColorUtil.NormalizeHex(BackgroundColor, "#101828")
        AccentColor = ColorUtil.NormalizeHex(AccentColor, "#38BDF8")
        If Not [Enum].IsDefined(GetType(TemplateKind), Template) Then Template = TemplateKind.ClockAndNotice
        If Not [Enum].IsDefined(GetType(OverlayPosition), Position) Then Position = OverlayPosition.BottomLeft
    End Sub

    ''' <summary>利用者へ知らせるべき問題を列挙する(空なら問題なし)。</summary>
    Public Function Validate() As List(Of String)
        Dim problems As New List(Of String)()
        If Template <> TemplateKind.Clock AndAlso String.IsNullOrWhiteSpace(NoticeText) Then
            problems.Add("お知らせ文が空です。テロップに表示する文章を入力してください。")
        End If
        If Not ColorUtil.IsValidHex(TextColor) Then problems.Add("文字色が #RRGGBB 形式ではありません。")
        If Not ColorUtil.IsValidHex(BackgroundColor) Then problems.Add("背景色が #RRGGBB 形式ではありません。")
        If Not ColorUtil.IsValidHex(AccentColor) Then problems.Add("アクセント色が #RRGGBB 形式ではありません。")
        If FontSizePx < 12 OrElse FontSizePx > 200 Then problems.Add("文字サイズは12〜200pxの範囲で指定してください。")
        If ShowNamePlate AndAlso String.IsNullOrWhiteSpace(NameText) Then
            problems.Add("名前テロップが有効ですが、名前が空です。")
        End If
        If ShowScroll AndAlso String.IsNullOrWhiteSpace(ScrollText) Then
            problems.Add("告知スクロールが有効ですが、告知文が空です。")
        End If
        If EmbedImage AndAlso String.IsNullOrWhiteSpace(ImagePath) Then
            problems.Add("画像の埋め込みが有効ですが、画像ファイルが選ばれていません。")
        End If
        Return problems
    End Function

    Public Shared Function Clamp(value As Integer, minValue As Integer, maxValue As Integer) As Integer
        Return Math.Max(minValue, Math.Min(maxValue, value))
    End Function

End Class

''' <summary>色文字列の検証・変換。生成HTMLへ入れる値は必ずここを通す。</summary>
Public Module ColorUtil

    ''' <summary>"#RRGGBB" または "RRGGBB" として正しいか。</summary>
    Public Function IsValidHex(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return False
        Dim s = value.Trim()
        If s.StartsWith("#") Then s = s.Substring(1)
        If s.Length <> 6 Then Return False
        For Each c In s
            If Not Uri.IsHexDigit(c) Then Return False
        Next
        Return True
    End Function

    ''' <summary>正しい色は "#RRGGBB"(大文字)へ、正しくなければ既定色へ。</summary>
    Public Function NormalizeHex(value As String, fallback As String) As String
        If Not IsValidHex(value) Then Return fallback
        Dim s = value.Trim()
        If s.StartsWith("#") Then s = s.Substring(1)
        Return "#" & s.ToUpperInvariant()
    End Function

    ''' <summary>"#RRGGBB" と不透明度(0〜100)から CSS の rgba() 文字列を作る。</summary>
    Public Function ToRgba(hex As String, opacityPercent As Integer) As String
        Dim normalized = NormalizeHex(hex, "#000000")
        Dim r = Integer.Parse(normalized.Substring(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
        Dim g = Integer.Parse(normalized.Substring(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
        Dim b = Integer.Parse(normalized.Substring(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
        Dim alpha = OverlaySettings.Clamp(opacityPercent, 0, 100) / 100.0
        Return $"rgba({r}, {g}, {b}, {alpha.ToString("0.00", CultureInfo.InvariantCulture)})"
    End Function

End Module
