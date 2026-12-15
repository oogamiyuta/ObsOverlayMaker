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

    Public Function Clone() As OverlaySettings
        Return DirectCast(MemberwiseClone(), OverlaySettings)
    End Function

    ''' <summary>範囲外の値を丸め、不正な色は既定色へ戻す。</summary>
    Public Sub Normalize()
        If NoticeText Is Nothing Then NoticeText = ""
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
