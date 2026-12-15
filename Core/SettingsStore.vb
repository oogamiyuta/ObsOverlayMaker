Imports System.IO
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization

''' <summary>
''' 設定の保存先とJSON入出力。無料版と有料版で同じ場所を使う。
''' 保存に失敗してもアプリは止めない(次回起動時に既定値へ戻るだけ)。
''' </summary>
Public Module SettingsStore

    Public Function SettingsDirectory() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ObsOverlayMaker")
    End Function

    Public Function SettingsPath() As String
        Return Path.Combine(SettingsDirectory(), "settings.json")
    End Function

    Public Function CreateJsonOptions() As JsonSerializerOptions
        Dim options As New JsonSerializerOptions With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True
        }
        options.Converters.Add(New JsonStringEnumConverter())
        Return options
    End Function

    Public Function LoadSettings() As OverlaySettings
        Return LoadSettingsFrom(SettingsPath())
    End Function

    Public Function LoadSettingsFrom(path As String) As OverlaySettings
        Try
            If File.Exists(path) Then
                Dim json = File.ReadAllText(path, Encoding.UTF8)
                Dim loaded = JsonSerializer.Deserialize(Of OverlaySettings)(json, CreateJsonOptions())
                If loaded IsNot Nothing Then
                    loaded.Normalize()
                    Return loaded
                End If
            End If
        Catch
            ' 壊れた設定ファイルは既定値で上書きできるよう、ここでは握りつぶす。
        End Try
        Return New OverlaySettings()
    End Function

    Public Function SaveSettings(settings As OverlaySettings) As Boolean
        Return SaveSettingsTo(SettingsPath(), settings)
    End Function

    Public Function SaveSettingsTo(path As String, settings As OverlaySettings) As Boolean
        Try
            Dim dir = IO.Path.GetDirectoryName(path)
            If Not String.IsNullOrEmpty(dir) Then Directory.CreateDirectory(dir)
            Dim copy = settings.Clone()
            copy.Normalize()
            File.WriteAllText(path, JsonSerializer.Serialize(copy, CreateJsonOptions()),
                              New UTF8Encoding(False))
            Return True
        Catch
            Return False
        End Try
    End Function

End Module
