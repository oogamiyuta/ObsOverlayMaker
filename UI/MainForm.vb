Imports System.Drawing
Imports System.IO
Imports System.Text
Imports System.Windows.Forms

''' <summary>
''' メイン画面(無料版)。時計/お知らせテロップの見た目を選んで
''' OBSブラウザソース用HTMLを書き出す。
''' 有料版(ProMainForm)はこの画面を継承し、タブと書き出しを拡張する。
''' </summary>
Public Class MainForm
    Inherits Form

    Protected ReadOnly Tabs As New TabControl()
    Protected ReadOnly StatusLabel As New Label()

    Private ReadOnly _templateCombo As New ComboBox()
    Private ReadOnly _noticeText As New TextBox()
    Private ReadOnly _fontCombo As New ComboBox()
    Private ReadOnly _fontSize As New NumericUpDown()
    Private ReadOnly _textColorText As New TextBox()
    Private ReadOnly _bgColorText As New TextBox()
    Private ReadOnly _accentColorText As New TextBox()
    Private ReadOnly _bgOpacity As New NumericUpDown()
    Private ReadOnly _positionCombo As New ComboBox()
    Private ReadOnly _showDate As New CheckBox()
    Private ReadOnly _showSeconds As New CheckBox()
    Private ReadOnly _use24Hour As New CheckBox()
    Private ReadOnly _bold As New CheckBox()
    Private ReadOnly _cornerRadius As New NumericUpDown()
    Private ReadOnly _padding As New NumericUpDown()
    Private ReadOnly _width As New NumericUpDown()
    Private ReadOnly _previewPanel As New Panel()
    Private ReadOnly _previewLabel As New Label()
    Private ReadOnly _partCombo As New ComboBox()
    Private ReadOnly _showNamePlate As New CheckBox()
    Private ReadOnly _nameText As New TextBox()
    Private ReadOnly _subNameText As New TextBox()
    Private ReadOnly _showCountdown As New CheckBox()
    Private ReadOnly _countdownLabel As New TextBox()
    Private ReadOnly _countdownMinutes As New NumericUpDown()
    Private ReadOnly _countdownFinished As New TextBox()
    Private ReadOnly _showScroll As New CheckBox()
    Private ReadOnly _scrollText As New TextBox()
    Private ReadOnly _scrollSeconds As New NumericUpDown()
    Private ReadOnly _imagePath As New TextBox()
    Private ReadOnly _embedImage As New CheckBox()
    Private ReadOnly _imageWidth As New NumericUpDown()
    Private ReadOnly _imageInfo As New Label()
    Private ReadOnly _canvasCombo As New ComboBox()
    Private ReadOnly _showSafeArea As New CheckBox()
    Private ReadOnly _previewChecker As New CheckBox()
    Private ReadOnly _canvasPreview As New Panel()
    Private _canvasWidth As Integer = 1920
    Private _canvasHeight As Integer = 1080
    Private _loading As Boolean = True

    Public Sub New()
        Text = $"OBSオーバーレイ工房 ({EditionGate.DisplayName})"
        Width = 1060
        Height = 700
        MinimumSize = New Size(860, 600)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 10.0F)

        Tabs.Dock = DockStyle.Fill
        Dim basicPage As New TabPage("基本設定")
        basicPage.Controls.Add(BuildBasicPanel())
        Tabs.TabPages.Add(basicPage)
        Dim partsPage As New TabPage("部品・素材・プレビュー")
        partsPage.Controls.Add(BuildPartsPanel())
        Tabs.TabPages.Add(partsPage)

        Dim bottom As New Panel With {.Dock = DockStyle.Bottom, .Height = 92}
        Dim exportButton As New Button With {
            .Text = "HTMLを書き出す", .Width = 180, .Height = 40, .Left = 16, .Top = 12}
        AddHandler exportButton.Click, AddressOf OnExportClick
        Dim guideButton As New Button With {
            .Text = "OBSへの入れ方", .Width = 160, .Height = 40, .Left = 208, .Top = 12}
        AddHandler guideButton.Click, AddressOf OnGuideClick
        bottom.Controls.Add(exportButton)
        bottom.Controls.Add(guideButton)
        If Not EditionGate.IsPro Then
            Dim proButton As New Button With {
                .Text = "有料版の機能", .Width = 160, .Height = 40, .Left = 380, .Top = 12}
            AddHandler proButton.Click, AddressOf OnProGuideClick
            bottom.Controls.Add(proButton)
        End If
        StatusLabel.Left = 16
        StatusLabel.Top = 58
        StatusLabel.Width = 920
        StatusLabel.Text = "書き出したHTMLをOBSのブラウザソースで「ローカルファイル」として指定してください。"
        bottom.Controls.Add(StatusLabel)

        Controls.Add(Tabs)
        Controls.Add(bottom)

        ApplySettings(SettingsStore.LoadSettings())
        _loading = False
        UpdatePreview()
    End Sub

    Private Function BuildBasicPanel() As Control
        Dim panel As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True}
        Dim y = 16

        AddLabel(panel, "テンプレート", 16, y)
        _templateCombo.Left = 170 : _templateCombo.Top = y - 3 : _templateCombo.Width = 260
        _templateCombo.DropDownStyle = ComboBoxStyle.DropDownList
        _templateCombo.Items.AddRange(New Object() {"時計+お知らせ", "時計のみ", "お知らせのみ"})
        panel.Controls.Add(_templateCombo)
        y += 40

        AddLabel(panel, "お知らせ文", 16, y)
        _noticeText.Left = 170 : _noticeText.Top = y - 3 : _noticeText.Width = 560
        _noticeText.Height = 56 : _noticeText.Multiline = True
        _noticeText.ScrollBars = ScrollBars.Vertical
        panel.Controls.Add(_noticeText)
        y += 70

        AddLabel(panel, "フォント", 16, y)
        _fontCombo.Left = 170 : _fontCombo.Top = y - 3 : _fontCombo.Width = 300
        For Each family In FontFamily.Families
            _fontCombo.Items.Add(family.Name)
        Next
        panel.Controls.Add(_fontCombo)
        AddLabel(panel, "文字サイズ(px)", 500, y)
        SetupNumeric(_fontSize, 640, y, 12, 200)
        panel.Controls.Add(_fontSize)
        y += 40

        AddColorRow(panel, "文字色", _textColorText, y) : y += 40
        AddColorRow(panel, "背景色", _bgColorText, y)
        AddLabel(panel, "背景の不透明度(%)", 500, y)
        SetupNumeric(_bgOpacity, 680, y, 0, 100)
        panel.Controls.Add(_bgOpacity)
        y += 40
        AddColorRow(panel, "アクセント色", _accentColorText, y) : y += 40

        AddLabel(panel, "配置位置", 16, y)
        _positionCombo.Left = 170 : _positionCombo.Top = y - 3 : _positionCombo.Width = 220
        _positionCombo.DropDownStyle = ComboBoxStyle.DropDownList
        _positionCombo.Items.AddRange(New Object() {
            "左下", "左上", "上中央", "右上", "下中央", "右下"})
        panel.Controls.Add(_positionCombo)
        y += 40

        _showDate.Text = "日付を表示" : _showDate.Left = 170 : _showDate.Top = y : _showDate.Width = 130
        _showSeconds.Text = "秒を表示" : _showSeconds.Left = 310 : _showSeconds.Top = y : _showSeconds.Width = 110
        _use24Hour.Text = "24時間表記" : _use24Hour.Left = 430 : _use24Hour.Top = y : _use24Hour.Width = 130
        _bold.Text = "太字" : _bold.Left = 570 : _bold.Top = y : _bold.Width = 80
        panel.Controls.AddRange(New Control() {_showDate, _showSeconds, _use24Hour, _bold})
        y += 40

        AddLabel(panel, "角丸(px)", 16, y)
        SetupNumeric(_cornerRadius, 170, y, 0, 80) : panel.Controls.Add(_cornerRadius)
        AddLabel(panel, "余白(px)", 300, y)
        SetupNumeric(_padding, 420, y, 0, 80) : panel.Controls.Add(_padding)
        AddLabel(panel, "横幅(px、0=自動)", 540, y)
        SetupNumeric(_width, 700, y, 0, 1920) : panel.Controls.Add(_width)
        y += 48

        AddLabel(panel, "プレビュー(目安)", 16, y)
        _previewPanel.Left = 170 : _previewPanel.Top = y : _previewPanel.Width = 560
        _previewPanel.Height = 110
        _previewPanel.BorderStyle = BorderStyle.FixedSingle
        _previewLabel.Dock = DockStyle.Fill
        _previewLabel.TextAlign = ContentAlignment.MiddleLeft
        _previewPanel.Controls.Add(_previewLabel)
        panel.Controls.Add(_previewPanel)

        For Each control In New Control() {_templateCombo, _fontCombo, _positionCombo}
            AddHandler DirectCast(control, ComboBox).SelectedIndexChanged,
                Sub() If Not _loading Then UpdatePreview()
        Next
        AddHandler _noticeText.TextChanged, Sub() If Not _loading Then UpdatePreview()
        For Each box In New TextBox() {_textColorText, _bgColorText, _accentColorText}
            AddHandler box.TextChanged, Sub() If Not _loading Then UpdatePreview()
        Next
        For Each num In New NumericUpDown() {_fontSize, _bgOpacity, _cornerRadius, _padding, _width}
            AddHandler num.ValueChanged, Sub() If Not _loading Then UpdatePreview()
        Next
        For Each chk In New CheckBox() {_showDate, _showSeconds, _use24Hour, _bold}
            AddHandler chk.CheckedChanged, Sub() If Not _loading Then UpdatePreview()
        Next

        Return panel
    End Function

    ''' <summary>部品ライブラリ・画像埋め込み・解像度プレビューのタブ。</summary>
    Private Function BuildPartsPanel() As Control
        Dim panel As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True}
        Dim y = 16

        AddLabel(panel, "部品ライブラリ", 16, y)
        _partCombo.Left = 170 : _partCombo.Top = y - 3 : _partCombo.Width = 380
        _partCombo.DropDownStyle = ComboBoxStyle.DropDownList
        For Each part In PartLibrary.All()
            _partCombo.Items.Add(part.DisplayName)
        Next
        _partCombo.SelectedIndex = 2
        panel.Controls.Add(_partCombo)
        Dim applyPart As New Button With {
            .Text = "部品を適用", .Left = 566, .Top = y - 5, .Width = 130, .Height = 32}
        AddHandler applyPart.Click, AddressOf OnApplyPartClick
        panel.Controls.Add(applyPart)
        y += 44

        _showNamePlate.Text = "名前テロップ" : _showNamePlate.Left = 170 : _showNamePlate.Top = y : _showNamePlate.Width = 150
        panel.Controls.Add(_showNamePlate)
        AddLabel(panel, "名前", 330, y)
        _nameText.Left = 400 : _nameText.Top = y - 3 : _nameText.Width = 200
        panel.Controls.Add(_nameText)
        AddLabel(panel, "肩書き", 616, y)
        _subNameText.Left = 686 : _subNameText.Top = y - 3 : _subNameText.Width = 200
        panel.Controls.Add(_subNameText)
        y += 40

        _showCountdown.Text = "カウントダウン" : _showCountdown.Left = 170 : _showCountdown.Top = y : _showCountdown.Width = 150
        panel.Controls.Add(_showCountdown)
        AddLabel(panel, "ラベル", 330, y)
        _countdownLabel.Left = 400 : _countdownLabel.Top = y - 3 : _countdownLabel.Width = 160
        panel.Controls.Add(_countdownLabel)
        AddLabel(panel, "分数", 576, y)
        SetupNumeric(_countdownMinutes, 646, y, 1, 600)
        panel.Controls.Add(_countdownMinutes)
        AddLabel(panel, "終了時", 752, y)
        _countdownFinished.Left = 822 : _countdownFinished.Top = y - 3 : _countdownFinished.Width = 160
        panel.Controls.Add(_countdownFinished)
        y += 40

        _showScroll.Text = "告知スクロール" : _showScroll.Left = 170 : _showScroll.Top = y : _showScroll.Width = 150
        panel.Controls.Add(_showScroll)
        AddLabel(panel, "告知文", 330, y)
        _scrollText.Left = 400 : _scrollText.Top = y - 3 : _scrollText.Width = 340
        panel.Controls.Add(_scrollText)
        AddLabel(panel, "1周(秒)", 756, y)
        SetupNumeric(_scrollSeconds, 826, y, 5, 120)
        panel.Controls.Add(_scrollSeconds)
        y += 48

        AddLabel(panel, "埋め込み画像", 16, y)
        _imagePath.Left = 170 : _imagePath.Top = y - 3 : _imagePath.Width = 460
        panel.Controls.Add(_imagePath)
        Dim browse As New Button With {
            .Text = "画像を選ぶ", .Left = 646, .Top = y - 5, .Width = 110, .Height = 32}
        AddHandler browse.Click, AddressOf OnBrowseImageClick
        panel.Controls.Add(browse)
        y += 40
        _embedImage.Text = "Base64で単一HTMLへ埋め込む" : _embedImage.Left = 170 : _embedImage.Top = y : _embedImage.Width = 280
        panel.Controls.Add(_embedImage)
        AddLabel(panel, "表示幅(px、0=自動)", 466, y)
        SetupNumeric(_imageWidth, 640, y, 0, 1920)
        panel.Controls.Add(_imageWidth)
        y += 36
        _imageInfo.Left = 170 : _imageInfo.Top = y : _imageInfo.Width = 760
        _imageInfo.Text = "画像を選ぶと容量判定を表示します(大きすぎる場合は警告)。"
        panel.Controls.Add(_imageInfo)
        y += 44

        AddLabel(panel, "OBS解像度", 16, y)
        _canvasCombo.Left = 170 : _canvasCombo.Top = y - 3 : _canvasCombo.Width = 300
        _canvasCombo.DropDownStyle = ComboBoxStyle.DropDownList
        For Each preset In PreviewPresets.All()
            _canvasCombo.Items.Add(preset.ToString())
        Next
        panel.Controls.Add(_canvasCombo)
        _showSafeArea.Text = "セーフエリア表示" : _showSafeArea.Left = 486 : _showSafeArea.Top = y : _showSafeArea.Width = 170
        _previewChecker.Text = "透過チェッカー背景" : _previewChecker.Left = 666 : _previewChecker.Top = y : _previewChecker.Width = 190
        panel.Controls.Add(_showSafeArea)
        panel.Controls.Add(_previewChecker)
        y += 40

        AddLabel(panel, "配置プレビュー", 16, y)
        _canvasPreview.Left = 170 : _canvasPreview.Top = y : _canvasPreview.Width = 640
        _canvasPreview.Height = 300
        _canvasPreview.BorderStyle = BorderStyle.FixedSingle
        _canvasPreview.BackColor = Color.FromArgb(48, 48, 48)
        AddHandler _canvasPreview.Paint, AddressOf OnCanvasPreviewPaint
        panel.Controls.Add(_canvasPreview)
        Dim preflight As New Button With {
            .Text = "出力前チェック", .Left = 826, .Top = y, .Width = 150, .Height = 40}
        AddHandler preflight.Click, AddressOf OnPreflightClick
        panel.Controls.Add(preflight)

        For Each chk In New CheckBox() {_showNamePlate, _showCountdown, _showScroll,
                                          _embedImage, _showSafeArea, _previewChecker}
            AddHandler chk.CheckedChanged, Sub() If Not _loading Then UpdatePreview()
        Next
        For Each box In New TextBox() {_nameText, _subNameText, _countdownLabel,
                                       _countdownFinished, _scrollText, _imagePath}
            AddHandler box.TextChanged, Sub() If Not _loading Then UpdatePreview()
        Next
        For Each num In New NumericUpDown() {_countdownMinutes, _scrollSeconds, _imageWidth}
            AddHandler num.ValueChanged, Sub() If Not _loading Then UpdatePreview()
        Next
        AddHandler _canvasCombo.SelectedIndexChanged,
            Sub()
                If _loading OrElse _canvasCombo.SelectedIndex < 0 Then Return
                Dim preset = PreviewPresets.All()(_canvasCombo.SelectedIndex)
                _canvasWidth = preset.Width
                _canvasHeight = preset.Height
                UpdatePreview()
            End Sub

        Return panel
    End Function

    Private Sub OnApplyPartClick(sender As Object, e As EventArgs)
        If _partCombo.SelectedIndex < 0 Then Return
        Dim part = PartLibrary.All()(_partCombo.SelectedIndex)
        ApplySettings(PartLibrary.Apply(CollectSettings(), part.Id))
        UpdatePreview()
        StatusLabel.Text = $"部品「{part.DisplayName}」を適用しました。{part.Description}"
    End Sub

    Private Sub OnBrowseImageClick(sender As Object, e As EventArgs)
        Using dialog As New OpenFileDialog()
            dialog.Title = "埋め込む画像を選ぶ"
            dialog.Filter = "画像ファイル (*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.webp;*.bmp"
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            _imagePath.Text = dialog.FileName
            _embedImage.Checked = True
            UpdatePreview()
        End Using
    End Sub

    Private Sub OnPreflightClick(sender As Object, e As EventArgs)
        Dim issues = ExportPreflight.Check(CollectSettings(), GenerateHtml())
        StatusLabel.Text = ExportPreflight.FormatIssues(issues).Replace(vbLf, " / ")
        MessageBox.Show(Me, ExportPreflight.FormatIssues(issues), "出力前チェック",
                        MessageBoxButtons.OK,
                        If(ExportPreflight.HasErrors(issues),
                           MessageBoxIcon.Error, MessageBoxIcon.Information))
    End Sub

    ''' <summary>透過チェッカー背景+セーフエリア付きの配置プレビュー描画。</summary>
    Private Sub OnCanvasPreviewPaint(sender As Object, e As PaintEventArgs)
        Dim s = CollectSettings()
        Dim g = e.Graphics
        Dim frame = _canvasPreview.ClientRectangle
        Dim scale = PreviewPresets.FitScale(s.CanvasWidth, s.CanvasHeight,
                                            frame.Width - 16, frame.Height - 16)
        Dim canvasW = CInt(s.CanvasWidth * scale)
        Dim canvasH = CInt(s.CanvasHeight * scale)
        Dim originX = (frame.Width - canvasW) \ 2
        Dim originY = (frame.Height - canvasH) \ 2
        Dim canvasRect As New Rectangle(originX, originY, canvasW, canvasH)

        If s.PreviewChecker Then
            Dim cell = 14
            Dim row = 0
            Dim yy = originY
            While yy < originY + canvasH
                Dim col = 0
                Dim xx = originX
                While xx < originX + canvasW
                    Dim brushColor = If(PreviewPresets.CheckerCellIsDark(col, row),
                                        Color.FromArgb(170, 170, 170),
                                        Color.FromArgb(230, 230, 230))
                    Using brush As New SolidBrush(brushColor)
                        g.FillRectangle(brush, xx, yy,
                                        Math.Min(cell, originX + canvasW - xx),
                                        Math.Min(cell, originY + canvasH - yy))
                    End Using
                    xx += cell : col += 1
                End While
                yy += cell : row += 1
            End While
        Else
            g.FillRectangle(Brushes.Black, canvasRect)
        End If
        g.DrawRectangle(Pens.DimGray, canvasRect)

        If s.ShowSafeArea Then
            Dim safe = PreviewPresets.SafeArea(s.CanvasWidth, s.CanvasHeight, 5.0)
            Using pen As New Pen(Color.Red, 1.5F)
                pen.DashStyle = Drawing2D.DashStyle.Dash
                g.DrawRectangle(pen,
                                originX + CSng(safe.X * scale),
                                originY + CSng(safe.Y * scale),
                                CSng(safe.Width * scale),
                                CSng(safe.Height * scale))
            End Using
        End If

        Dim boxW = Math.Max(90, CInt(canvasW * 0.45))
        Dim boxH = Math.Max(36, CInt(canvasH * 0.18))
        Dim margin = Math.Max(6, CInt(24 * scale))
        Dim boxX = originX + margin
        Dim boxY = originY + canvasH - boxH - margin
        Select Case s.Position
            Case OverlayPosition.TopLeft
                boxY = originY + margin
            Case OverlayPosition.TopCenter
                boxX = originX + (canvasW - boxW) \ 2 : boxY = originY + margin
            Case OverlayPosition.TopRight
                boxX = originX + canvasW - boxW - margin : boxY = originY + margin
            Case OverlayPosition.BottomCenter
                boxX = originX + (canvasW - boxW) \ 2
            Case OverlayPosition.BottomRight
                boxX = originX + canvasW - boxW - margin
        End Select
        Using brush As New SolidBrush(ParseColor(s.BackgroundColor, Color.FromArgb(16, 24, 40)))
            g.FillRectangle(brush, boxX, boxY, boxW, boxH)
        End Using
        Using brush As New SolidBrush(ParseColor(s.AccentColor, Color.DeepSkyBlue))
            g.FillRectangle(brush, boxX, boxY, 5, boxH)
        End Using
        Dim caption = If(s.ShowNamePlate AndAlso s.NameText <> "", s.NameText,
                         If(s.Template <> TemplateKind.Notice, "12:34:56", s.NoticeText))
        Using brush As New SolidBrush(ParseColor(s.TextColor, Color.White))
            Using font As New Font("Yu Gothic UI", 11.0F, FontStyle.Bold)
                g.DrawString(caption, font, brush, boxX + 12, boxY + 8)
            End Using
        End Using
    End Sub

    Private Shared Sub AddLabel(panel As Panel, text As String, left As Integer, top As Integer)
        panel.Controls.Add(New Label With {
            .Text = text, .Left = left, .Top = top, .Width = 150, .AutoSize = False})
    End Sub

    Private Shared Sub SetupNumeric(num As NumericUpDown, left As Integer, top As Integer,
                                    minValue As Integer, maxValue As Integer)
        num.Left = left : num.Top = top - 3 : num.Width = 90
        num.Minimum = minValue : num.Maximum = maxValue
    End Sub

    Private Sub AddColorRow(panel As Panel, caption As String, box As TextBox, y As Integer)
        AddLabel(panel, caption & " (#RRGGBB)", 16, y)
        box.Left = 170 : box.Top = y - 3 : box.Width = 110
        panel.Controls.Add(box)
        Dim pick As New Button With {.Text = "色を選ぶ", .Left = 290, .Top = y - 5, .Width = 90, .Height = 28}
        AddHandler pick.Click,
            Sub()
                Using dialog As New ColorDialog()
                    Dim current = ParseColor(box.Text, Color.White)
                    dialog.Color = current
                    dialog.FullOpen = True
                    If dialog.ShowDialog(Me) = DialogResult.OK Then
                        box.Text = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}"
                    End If
                End Using
            End Sub
        panel.Controls.Add(pick)
    End Sub

    Protected Shared Function ParseColor(hex As String, fallback As Color) As Color
        If Not ColorUtil.IsValidHex(hex) Then Return fallback
        Dim s = ColorUtil.NormalizeHex(hex, "#FFFFFF")
        Return Color.FromArgb(
            Convert.ToInt32(s.Substring(1, 2), 16),
            Convert.ToInt32(s.Substring(3, 2), 16),
            Convert.ToInt32(s.Substring(5, 2), 16))
    End Function

    Protected Sub ApplySettings(s As OverlaySettings)
        s.Normalize()
        _templateCombo.SelectedIndex = TemplateToIndex(s.Template)
        _noticeText.Text = s.NoticeText
        _fontCombo.Text = s.FontFamily
        _fontSize.Value = s.FontSizePx
        _textColorText.Text = s.TextColor
        _bgColorText.Text = s.BackgroundColor
        _accentColorText.Text = s.AccentColor
        _bgOpacity.Value = s.BackgroundOpacity
        _positionCombo.SelectedIndex = PositionToIndex(s.Position)
        _showDate.Checked = s.ShowDate
        _showSeconds.Checked = s.ShowSeconds
        _use24Hour.Checked = s.Use24Hour
        _bold.Checked = s.Bold
        _cornerRadius.Value = s.CornerRadiusPx
        _padding.Value = s.PaddingPx
        _width.Value = s.WidthPx
        _showNamePlate.Checked = s.ShowNamePlate
        _nameText.Text = s.NameText
        _subNameText.Text = s.SubNameText
        _showCountdown.Checked = s.ShowCountdown
        _countdownLabel.Text = s.CountdownLabel
        _countdownMinutes.Value = s.CountdownMinutes
        _countdownFinished.Text = s.CountdownFinishedText
        _showScroll.Checked = s.ShowScroll
        _scrollText.Text = s.ScrollText
        _scrollSeconds.Value = s.ScrollSeconds
        _imagePath.Text = s.ImagePath
        _embedImage.Checked = s.EmbedImage
        _imageWidth.Value = s.ImageWidthPx
        _canvasWidth = s.CanvasWidth
        _canvasHeight = s.CanvasHeight
        _canvasCombo.SelectedIndex = PreviewPresets.IndexOfSize(s.CanvasWidth, s.CanvasHeight)
        _showSafeArea.Checked = s.ShowSafeArea
        _previewChecker.Checked = s.PreviewChecker
    End Sub

    Protected Function CollectSettings() As OverlaySettings
        Dim s As New OverlaySettings With {
            .Template = IndexToTemplate(_templateCombo.SelectedIndex),
            .NoticeText = _noticeText.Text,
            .FontFamily = _fontCombo.Text,
            .FontSizePx = CInt(_fontSize.Value),
            .TextColor = _textColorText.Text.Trim(),
            .BackgroundColor = _bgColorText.Text.Trim(),
            .AccentColor = _accentColorText.Text.Trim(),
            .BackgroundOpacity = CInt(_bgOpacity.Value),
            .Position = IndexToPosition(_positionCombo.SelectedIndex),
            .ShowDate = _showDate.Checked,
            .ShowSeconds = _showSeconds.Checked,
            .Use24Hour = _use24Hour.Checked,
            .Bold = _bold.Checked,
            .CornerRadiusPx = CInt(_cornerRadius.Value),
            .PaddingPx = CInt(_padding.Value),
            .WidthPx = CInt(_width.Value),
            .ShowNamePlate = _showNamePlate.Checked,
            .NameText = _nameText.Text,
            .SubNameText = _subNameText.Text,
            .ShowCountdown = _showCountdown.Checked,
            .CountdownLabel = _countdownLabel.Text,
            .CountdownMinutes = CInt(_countdownMinutes.Value),
            .CountdownFinishedText = _countdownFinished.Text,
            .ShowScroll = _showScroll.Checked,
            .ScrollText = _scrollText.Text,
            .ScrollSeconds = CInt(_scrollSeconds.Value),
            .ImagePath = _imagePath.Text.Trim(),
            .EmbedImage = _embedImage.Checked,
            .ImageWidthPx = CInt(_imageWidth.Value),
            .CanvasWidth = _canvasWidth,
            .CanvasHeight = _canvasHeight,
            .ShowSafeArea = _showSafeArea.Checked,
            .PreviewChecker = _previewChecker.Checked
        }
        s.Normalize()
        Return s
    End Function

    Private Shared Function TemplateToIndex(template As TemplateKind) As Integer
        Select Case template
            Case TemplateKind.Clock : Return 1
            Case TemplateKind.Notice : Return 2
            Case Else : Return 0
        End Select
    End Function

    Private Shared Function IndexToTemplate(index As Integer) As TemplateKind
        Select Case index
            Case 1 : Return TemplateKind.Clock
            Case 2 : Return TemplateKind.Notice
            Case Else : Return TemplateKind.ClockAndNotice
        End Select
    End Function

    Private Shared Function PositionToIndex(position As OverlayPosition) As Integer
        Select Case position
            Case OverlayPosition.TopLeft : Return 1
            Case OverlayPosition.TopCenter : Return 2
            Case OverlayPosition.TopRight : Return 3
            Case OverlayPosition.BottomCenter : Return 4
            Case OverlayPosition.BottomRight : Return 5
            Case Else : Return 0
        End Select
    End Function

    Private Shared Function IndexToPosition(index As Integer) As OverlayPosition
        Select Case index
            Case 1 : Return OverlayPosition.TopLeft
            Case 2 : Return OverlayPosition.TopCenter
            Case 3 : Return OverlayPosition.TopRight
            Case 4 : Return OverlayPosition.BottomCenter
            Case 5 : Return OverlayPosition.BottomRight
            Case Else : Return OverlayPosition.BottomLeft
        End Select
    End Function

    Protected Overridable Sub UpdatePreview()
        Dim s = CollectSettings()
        _previewPanel.BackColor = ParseColor(s.BackgroundColor, Color.FromArgb(16, 24, 40))
        _previewLabel.ForeColor = ParseColor(s.TextColor, Color.White)
        Try
            _previewLabel.Font = New Font(s.FontFamily, Math.Max(12.0F, s.FontSizePx * 0.55F),
                                          If(s.Bold, FontStyle.Bold, FontStyle.Regular))
        Catch
            _previewLabel.Font = New Font("Yu Gothic UI", 18.0F, FontStyle.Bold)
        End Try
        Dim lines As New List(Of String)()
        If s.Template <> TemplateKind.Notice Then
            lines.Add(DateTime.Now.ToString(If(s.ShowSeconds, "HH:mm:ss", "HH:mm")))
        End If
        If s.ShowNamePlate Then lines.Insert(0, s.NameText)
        If s.Template <> TemplateKind.Clock Then lines.Add(s.NoticeText)
        If s.ShowCountdown Then lines.Add($"{s.CountdownLabel} {s.CountdownMinutes}:00")
        If s.ShowScroll Then lines.Add(s.ScrollText)
        _previewLabel.Text = "  " & String.Join(vbLf & "  ", lines)
        If s.EmbedImage AndAlso IO.File.Exists(s.ImagePath) Then
            Dim embedded = ImageEmbedder.TryEmbed(s.ImagePath)
            _imageInfo.Text = If(embedded Is Nothing,
                                 "対応画像(PNG/JPEG/GIF/WebP/BMP)として読めません。",
                                 embedded.Message)
        ElseIf s.EmbedImage Then
            _imageInfo.Text = "埋め込む画像ファイルが見つかりません(素材欠落)。"
        Else
            _imageInfo.Text = "画像を選ぶと容量判定を表示します(大きすぎる場合は警告)。"
        End If
        _canvasPreview.Invalidate()
    End Sub

    ''' <summary>現在の画面設定から書き出すHTMLを作る(有料版で差し替え)。</summary>
    Protected Overridable Function GenerateHtml() As String
        Return HtmlGenerator.Generate(CollectSettings())
    End Function

    Protected Overridable Sub OnExportClick(sender As Object, e As EventArgs)
        Dim problems = CollectSettings().Validate()
        If problems.Count > 0 Then
            MessageBox.Show(Me, String.Join(vbLf, problems), "入力の確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim html = GenerateHtml()
        Dim issues = ExportPreflight.Check(CollectSettings(), html)
        If ExportPreflight.HasErrors(issues) Then
            MessageBox.Show(Me, ExportPreflight.FormatIssues(issues), "出力前チェック",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If
        If issues.Count > 0 Then
            Dim answer = MessageBox.Show(
                Me, ExportPreflight.FormatIssues(issues) & vbLf & vbLf & "このまま書き出しますか?",
                "出力前チェック", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
            If answer <> DialogResult.Yes Then Return
        End If
        Using dialog As New SaveFileDialog()
            dialog.Title = "オーバーレイHTMLの書き出し"
            dialog.Filter = "HTMLファイル (*.html)|*.html"
            dialog.FileName = "overlay.html"
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                File.WriteAllText(dialog.FileName, html, New UTF8Encoding(False))
                SettingsStore.SaveSettings(CollectSettings())
                StatusLabel.Text = $"書き出しました: {dialog.FileName}"
                MessageBox.Show(Me,
                    "書き出しました。" & vbLf &
                    "OBSでソース追加→ブラウザ→「ローカルファイル」にチェックして、" &
                    "このHTMLを指定してください。" & vbLf &
                    "幅と高さは1920x1080など配信解像度に合わせると配置が安定します。",
                    "書き出し完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, $"書き出しに失敗しました。{vbLf}{ex.Message}", "エラー",
                                MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

    Private Sub OnGuideClick(sender As Object, e As EventArgs)
        MessageBox.Show(Me,
            "1. このアプリで見た目を選んで「HTMLを書き出す」" & vbLf &
            "2. OBSの「ソース」下の+から「ブラウザ」を追加" & vbLf &
            "3. 「ローカルファイル」にチェックして書き出したHTMLを指定" & vbLf &
            "4. 幅1920・高さ1080(配信解像度)に設定" & vbLf &
            "5. 見た目を変えたらHTMLを書き出し直し、OBS側で再読み込み" & vbLf & vbLf &
            "生成HTMLは外部サイトへ接続しません。単体ファイルで動きます。",
            "OBSへの入れ方", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Sub OnProGuideClick(sender As Object, e As EventArgs)
        MessageBox.Show(Me,
            "有料版では次の機能が使えます。" & vbLf & vbLf &
            "・配信経過時間(ページ表示からの経過/開始時刻指定)" & vbLf &
            "・目標バー(現在値/目標値と進み具合のバー)" & vbLf &
            "・アニメーション付きテンプレート(フェード/スライド/脈動など)" & vbLf &
            "・プリセット保存/読込(見た目の組み合わせを名前で管理)" & vbLf &
            "・複数シーン分の一括書き出し(待機/配信中/休憩など)" & vbLf &
            "・プロジェクト保存とテンプレートJSON入出力・複製" & vbLf &
            "・配信中にスコアや曲名を更新できるライブデータ連携" & vbLf &
            "・OBS WebSocket連携でブラウザソースへワンクリック反映",
            "有料版の機能", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        SettingsStore.SaveSettings(CollectSettings())
        MyBase.OnFormClosing(e)
    End Sub

End Class
