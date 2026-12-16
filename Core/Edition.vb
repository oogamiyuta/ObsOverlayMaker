' 無料版/有料版の出し分け(無料版ビルド)。
' 無料版: 時計とお知らせテロップの基本テンプレートを色/フォント/サイズ等
' 選んでOBSブラウザソース用HTML/CSSを書き出す。
' 有料版(BOOTHで販売予定): 配信経過時間、目標バー、アニメーション付き
' テンプレート、プリセット保存/読込、複数シーン分一括書き出し。
' 有料版の実装はこのリポジトリには含まれず、無料版では案内表示のみ行う。
' 版はビルドで固定され、実行時の切替はない。

Public Enum Edition
    Free = 0
    Pro = 1
End Enum

Public Module EditionGate

    Public ReadOnly Property Current As Edition
        Get
            Return Edition.Free
        End Get
    End Property

    Public ReadOnly Property IsPro As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property DisplayName As String
        Get
            Return "無料版"
        End Get
    End Property

    ' --- 無料版で使えるもの ---
    Public ReadOnly Property CanUseClockTemplate As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanUseNoticeTemplate As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanExportHtml As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanUsePartLibrary As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanUsePreflightCheck As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanUseImageEmbed As Boolean
        Get
            Return True
        End Get
    End Property

    Public ReadOnly Property CanUsePreviewPresets As Boolean
        Get
            Return True
        End Get
    End Property

    ' --- 有料版のみ(無料版では案内表示だけ) ---
    Public ReadOnly Property CanUseElapsedTimer As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUseGoalBar As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUseAnimation As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUsePresets As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanExportScenes As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUseProjectSave As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUseLiveData As Boolean
        Get
            Return False
        End Get
    End Property

    Public ReadOnly Property CanUseObsWebSocket As Boolean
        Get
            Return False
        End Get
    End Property

End Module
