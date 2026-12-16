Imports System.Globalization
Imports System.IO

''' <summary>Base64埋め込みした画像1件と容量の判定結果。</summary>
Public Class EmbeddedImage
    Public Property DataUri As String = ""
    Public Property MimeType As String = ""
    Public Property OriginalBytes As Long
    ''' <summary>Base64化後のおおよその文字数。</summary>
    Public Property EncodedBytes As Long
    ''' <summary>0=問題なし、1=容量警告、2=大きすぎる。</summary>
    Public Property WarningLevel As Integer
    Public Property Message As String = ""
End Class

''' <summary>
''' 画像を data: URI(Base64)へ変換して単一HTMLへ埋め込むためのロジック。
''' 対応形式はPNG/JPEG/GIF/WebP/BMP。形式は拡張子ではなく先頭バイトで判定する。
''' </summary>
Public Module ImageEmbedder

    ''' <summary>この容量を超えたら警告する(元画像バイト数)。</summary>
    Public Const WarnBytes As Long = 1500000
    ''' <summary>この容量を超えたら大きすぎると判定する(元画像バイト数)。</summary>
    Public Const TooLargeBytes As Long = 5000000

    Public Function TryEmbed(path As String) As EmbeddedImage
        Try
            If String.IsNullOrWhiteSpace(path) OrElse Not File.Exists(path) Then Return Nothing
            Return EmbedBytes(File.ReadAllBytes(path))
        Catch
            Return Nothing
        End Try
    End Function

    ''' <summary>画像バイト列を埋め込み用data URIへ。画像でなければNothing。</summary>
    Public Function EmbedBytes(bytes As Byte()) As EmbeddedImage
        If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
        Dim mime = DetectMimeType(bytes)
        If mime = "" Then Return Nothing
        Dim base64 = Convert.ToBase64String(bytes)
        Dim result As New EmbeddedImage With {
            .MimeType = mime,
            .OriginalBytes = bytes.LongLength,
            .EncodedBytes = base64.Length,
            .DataUri = $"data:{mime};base64,{base64}"
        }
        result.WarningLevel = WarningLevelFor(bytes.LongLength)
        result.Message = WarningMessage(bytes.LongLength)
        Return result
    End Function

    Public Function WarningLevelFor(originalBytes As Long) As Integer
        If originalBytes > TooLargeBytes Then Return 2
        If originalBytes > WarnBytes Then Return 1
        Return 0
    End Function

    Public Function WarningMessage(originalBytes As Long) As String
        Select Case WarningLevelFor(originalBytes)
            Case 2
                Return $"画像が大きすぎます({FormatBytes(originalBytes)})。" &
                       "HTMLが重くなりOBSの読み込みが遅くなるため、縮小やJPEG化を検討してください。"
            Case 1
                Return $"画像がやや大きいです({FormatBytes(originalBytes)})。" &
                       "単一HTMLの容量が増えます。必要なら縮小してください。"
            Case Else
                Return $"画像容量は問題ありません({FormatBytes(originalBytes)})。"
        End Select
    End Function

    Public Function FormatBytes(bytes As Long) As String
        If bytes < 1024 Then Return $"{bytes} B"
        If bytes < 1024 * 1024 Then
            Return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) & " KB"
        End If
        Return (bytes / 1024.0 / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) & " MB"
    End Function

    ''' <summary>先頭バイト(マジックナンバー)から画像形式を判定する。</summary>
    Public Function DetectMimeType(bytes As Byte()) As String
        If bytes Is Nothing Then Return ""
        If bytes.Length >= 8 AndAlso bytes(0) = &H89 AndAlso bytes(1) = &H50 AndAlso
           bytes(2) = &H4E AndAlso bytes(3) = &H47 Then Return "image/png"
        If bytes.Length >= 3 AndAlso bytes(0) = &HFF AndAlso bytes(1) = &HD8 AndAlso
           bytes(2) = &HFF Then Return "image/jpeg"
        If bytes.Length >= 6 AndAlso bytes(0) = &H47 AndAlso bytes(1) = &H49 AndAlso
           bytes(2) = &H46 Then Return "image/gif"
        If bytes.Length >= 12 AndAlso bytes(0) = &H52 AndAlso bytes(1) = &H49 AndAlso
           bytes(2) = &H46 AndAlso bytes(3) = &H46 AndAlso bytes(8) = &H57 AndAlso
           bytes(9) = &H45 AndAlso bytes(10) = &H42 AndAlso bytes(11) = &H50 Then
            Return "image/webp"
        End If
        If bytes.Length >= 2 AndAlso bytes(0) = &H42 AndAlso bytes(1) = &H4D Then
            Return "image/bmp"
        End If
        Return ""
    End Function

End Module
