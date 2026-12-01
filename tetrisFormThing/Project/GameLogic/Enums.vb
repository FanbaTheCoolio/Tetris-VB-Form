Public Enum KeyCode
    LeftArrow = 37
    RightArrow = 39
    UpArrow = 38
    DownArrow = 40
    Space = 32
    R = 82
    Q = 81
    A = 65
    D = 68
    H = 72
    Spacebar = 32
    S = 83
End Enum
Public Enum PlayerAction
    LeftRotation
    RightRotation
    LeftMovement
    RightMovement
    SoftDrop
    Hold
    Pause
End Enum
Public Enum TetrominoType
    None
    I_Piece
    O_Piece
    T_Piece
    L_Piece
    J_Piece
    S_Piece
    Z_Piece
End Enum
Public Enum GameState
    StartMenu
    Ingame
    Pause
    GameOver
End Enum
Public Enum DirectionType
    Left
    Right
End Enum
Public Enum SoundEffect
    Rotate
    LineClear
    MovePiece
    RotatePiece
    HardDrop
    Hold
    GameOver
    ButtonClick
End Enum
Public Enum MusicTrack
    gameTrack
    titleTrack
    gameOverTrack
End Enum
Public Enum Rotation
    Spawn = 0
    Right = 1
    Reverse = 2
    Left = 3
End Enum