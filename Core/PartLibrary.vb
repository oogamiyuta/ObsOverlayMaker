''' <summary>テンプレート部品1件の定義(部品ライブラリ)。</summary>
Public Class OverlayPartDefinition
    Public Property Id As String = ""
    Public Property DisplayName As String = ""
    Public Property Description As String = ""
End Class

''' <summary>OBS解像度プリセット1件。</summary>
Public Class ResolutionPreset
    Public Property Name As String = ""
    Public Property Width As Integer
    Public Property Height As Integer
    Public Overrides Function ToString() As String
        Return $"{Name} ({Width}x{Height})"
    End Function
End Class

''' <summary>セーフエリアの矩形(キャンバス座標、px)。</summary>
Public Structure SafeAreaRect
    Public X As Double
    Public Y As Double
    Public Width As Double
    Public Height As Double
End Structure

''' <summary>
''' 名前テロップ・カウントダウン・告知スクロール等のテンプレート部品ライブラリと、
''' OBS解像度プリセット/セーフエリア計算。UIから独立したロジック。
''' </summary>
Public Module PartLibrary

    Public Function All() As List(Of OverlayPartDefinition)
        Return New List(Of OverlayPartDefinition) From {
            New OverlayPartDefinition With {.Id = "clock", .DisplayName = "時計のみ",
                .Description = "日付と時刻だけを表示します。"},
            New OverlayPartDefinition With {.Id = "notice", .DisplayName = "お知らせのみ",
                .Description = "お知らせテロップだけを表示します。"},
            New OverlayPartDefinition With {.Id = "clock-notice", .DisplayName = "時計+お知らせ",
                .Description = "時計の下にお知らせを表示します。"},
            New OverlayPartDefinition With {.Id = "nameplate", .DisplayName = "名前テロップ",
                .Description = "名前と肩書きのローワーサードを表示します。"},
            New OverlayPartDefinition With {.Id = "nameplate-notice", .DisplayName = "名前テロップ+お知らせ",
                .Description = "名前テロップとお知らせを並べます。"},
            New OverlayPartDefinition With {.Id = "countdown", .DisplayName = "カウントダウン",
                .Description = "開始までの残り時間を数えます。"},
            New OverlayPartDefinition With {.Id = "waiting", .DisplayName = "待機画面(カウントダウン+告知スクロール)",
                .Description = "待機画面向けに残り時間と流れる告知を出します。"},
            New OverlayPartDefinition With {.Id = "scroll", .DisplayName = "告知スクロール",
                .Description = "告知文を横へ流します。"},
            New OverlayPartDefinition With {.Id = "full", .DisplayName = "全部入り(名前+時計+お知らせ+スクロール)",
                .Description = "主要部品をまとめて表示します。"}
        }
    End Function

    Public Function Find(id As String) As OverlayPartDefinition
        Return All().FirstOrDefault(
            Function(p) String.Equals(p.Id, If(id, ""), StringComparison.OrdinalIgnoreCase))
    End Function

    ''' <summary>
    ''' 部品を適用した設定のコピーを返す。色・フォント等の見た目は保持し、
    ''' 表示する部品と空欄の既定文だけを差し替える。未知のidはそのまま返す。
    ''' </summary>
    Public Function Apply(settings As OverlaySettings, id As String) As OverlaySettings
        Dim s = settings.Clone()
        Select Case If(id, "").ToLowerInvariant()
            Case "clock"
                s.Template = TemplateKind.Clock
                s.ShowNamePlate = False : s.ShowCountdown = False : s.ShowScroll = False
            Case "notice"
                s.Template = TemplateKind.Notice
                s.ShowNamePlate = False : s.ShowCountdown = False : s.ShowScroll = False
            Case "clock-notice"
                s.Template = TemplateKind.ClockAndNotice
                s.ShowNamePlate = False : s.ShowCountdown = False : s.ShowScroll = False
            Case "nameplate"
                s.Template = TemplateKind.Notice
                s.NoticeText = If(String.IsNullOrWhiteSpace(s.NoticeText), "", s.NoticeText)
                s.ShowNamePlate = True : s.ShowCountdown = False : s.ShowScroll = False
            Case "nameplate-notice"
                s.Template = TemplateKind.Notice
                s.ShowNamePlate = True : s.ShowCountdown = False : s.ShowScroll = False
            Case "countdown"
                s.Template = TemplateKind.Notice
                s.ShowNamePlate = False : s.ShowCountdown = True : s.ShowScroll = False
            Case "waiting"
                s.Template = TemplateKind.ClockAndNotice
                s.ShowNamePlate = False : s.ShowCountdown = True : s.ShowScroll = True
            Case "scroll"
                s.Template = TemplateKind.Notice
                s.ShowNamePlate = False : s.ShowCountdown = False : s.ShowScroll = True
            Case "full"
                s.Template = TemplateKind.ClockAndNotice
                s.ShowNamePlate = True : s.ShowCountdown = False : s.ShowScroll = True
            Case Else
                Return s
        End Select
        If s.ShowNamePlate AndAlso String.IsNullOrWhiteSpace(s.NameText) Then
            s.NameText = "名前を入力"
        End If
        If s.ShowCountdown Then
            If String.IsNullOrWhiteSpace(s.CountdownLabel) Then s.CountdownLabel = "配信開始まで"
            If s.CountdownMinutes <= 0 Then s.CountdownMinutes = 5
            If String.IsNullOrWhiteSpace(s.CountdownFinishedText) Then
                s.CountdownFinishedText = "まもなく開始します"
            End If
        End If
        If s.ShowScroll AndAlso String.IsNullOrWhiteSpace(s.ScrollText) Then
            s.ScrollText = "告知文を入力してください"
        End If
        s.Normalize()
        Return s
    End Function

End Module

''' <summary>OBS解像度プリセットとセーフエリア/透過チェッカーの計算。</summary>
Public Module PreviewPresets

    Public Function All() As List(Of ResolutionPreset)
        Return New List(Of ResolutionPreset) From {
            New ResolutionPreset With {.Name = "フルHD横", .Width = 1920, .Height = 1080},
            New ResolutionPreset With {.Name = "HD横", .Width = 1280, .Height = 720},
            New ResolutionPreset With {.Name = "WQHD横", .Width = 2560, .Height = 1440},
            New ResolutionPreset With {.Name = "4K横", .Width = 3840, .Height = 2160},
            New ResolutionPreset With {.Name = "フルHD縦(Shorts等)", .Width = 1080, .Height = 1920},
            New ResolutionPreset With {.Name = "HD縦", .Width = 720, .Height = 1280},
            New ResolutionPreset With {.Name = "正方形", .Width = 1080, .Height = 1080}
        }
    End Function

    ''' <summary>幅・高さに一致するプリセットの位置。なければ-1。</summary>
    Public Function IndexOfSize(width As Integer, height As Integer) As Integer
        Dim presets = All()
        For i = 0 To presets.Count - 1
            If presets(i).Width = width AndAlso presets(i).Height = height Then Return i
        Next
        Return -1
    End Function

    ''' <summary>
    ''' セーフエリア矩形。marginPercentは上下左右それぞれの余白率
    ''' (タイトルセーフの目安は5%、アクションセーフは3.5%)。
    ''' </summary>
    Public Function SafeArea(canvasWidth As Integer, canvasHeight As Integer,
                             marginPercent As Double) As SafeAreaRect
        Dim margin = Math.Max(0, Math.Min(45, marginPercent)) / 100.0
        Dim x = canvasWidth * margin
        Dim y = canvasHeight * margin
        Return New SafeAreaRect With {
            .X = x, .Y = y,
            .Width = Math.Max(0, canvasWidth - x * 2),
            .Height = Math.Max(0, canvasHeight - y * 2)}
    End Function

    ''' <summary>透過チェッカー背景のセルが暗い側かどうか(市松模様)。</summary>
    Public Function CheckerCellIsDark(column As Integer, row As Integer) As Boolean
        Return ((column + row) Mod 2) <> 0
    End Function

    ''' <summary>キャンバスをプレビュー枠へ収める倍率(縦横比維持)。</summary>
    Public Function FitScale(canvasWidth As Integer, canvasHeight As Integer,
                             frameWidth As Integer, frameHeight As Integer) As Double
        If canvasWidth <= 0 OrElse canvasHeight <= 0 OrElse
           frameWidth <= 0 OrElse frameHeight <= 0 Then Return 1.0
        Return Math.Min(frameWidth / CDbl(canvasWidth), frameHeight / CDbl(canvasHeight))
    End Function

End Module
