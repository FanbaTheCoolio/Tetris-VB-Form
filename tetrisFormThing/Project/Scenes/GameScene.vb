Public Class GameScene
    Inherits Scene

#Region "Attributes"

#Region "Grid / Board"

    Private Const GRID_WIDTH As Integer = 9
    Private Const GRID_HEIGHT As Integer = 19
    Private board As New Board(GRID_WIDTH, GRID_HEIGHT)


#End Region


#Region "Tetromino System"

    Private currentTetromino As Tetromino
    Private tetrominoBag As New CyclicQueue(Of TetrominoType)(7)
    Private ReadOnly SPAWN_POSITION As New Block(5, 0)
    Private tetrominoGravityInterval As Integer = 1
    Private tetrominoGravityTimer As New Stopwatch()
    'Private tetrominoDelayCounter As Integer = 0


    Private ReadOnly dropTimes() As Double = {
    0.8,  ' Level 0
    0.72,
    0.63,
    0.55,
    0.47,
    0.38,
    0.3,
    0.22,
    0.13,
    0.1,
    0.08,
    0.08,
    0.08,
    0.07,
    0.07,
    0.07,
    0.05,
    0.05,
    0.05,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.03,
    0.02  ' Level 29+
}
#End Region


#Region "Input Handling"

    Private KeyRepeatInterval As Integer = 10
    Private KeyDelayCounter As Integer = 0

    Private softDropDebounce As Boolean = False
    Private softDropCounter As Integer = 0
    Private Const SOFT_DROP_INTERVAL As Integer = 5

#End Region


#Region "Game State"

    Private gameScore As Integer = 0
    Private heldPiece As TetrominoType = TetrominoType.None
    Private hasHeldThisTurn As Boolean = False
    Private completedLines As Integer = 0
    Private Const lineLevelupMultiple As Integer = 5
    Private level As Integer = 0
    Private linesNeededToLevelUp As Integer = lineLevelupMultiple
#End Region


#Region "Rendering / Layout"

    Private tileSize As Integer
    Private shouldDrawButtons As Boolean = True

    Private gridStartPositionX As Integer
    Private Const GRID_START_POSITION_Y As Integer = 0

    Private scorePosition As Block

    Private rightOfGridAnchor As New Block
    Private previewAnchorX As Integer
    Private previewAnchorY As Integer

    Private Const PREVIEW_BOX_SIZE As Integer = 4


    Private scoreSpacing As Integer
    Private previewSpacing As Integer


    Private ReadOnly BORDER_COLOUR As Color = Color.RebeccaPurple



#End Region



#End Region


    Public Sub New(screenWidth As Integer, screenHeight As Integer, sceneManager As SceneManager, audioManager As AudioManager)
        MyBase.New(screenWidth, screenHeight, sceneManager, audioManager)

        Randomize()
        RefillBag()
        KeyDelayCounter = 0

        tileSize = screenHeight / (GRID_HEIGHT + 1)
        scoreSpacing = tileSize / 2
        previewSpacing = tileSize / 2

        currentTetromino = New Tetromino(tetrominoBag.Dequeue, SPAWN_POSITION)



        gridStartPositionX = (screenWidth - (tileSize * GRID_WIDTH) - tileSize) / 2
        previewAnchorX = ((gridStartPositionX + ((GRID_WIDTH)) * tileSize) + (tileSize * 2))
        previewAnchorY = tileSize * 2



        Dim pauseButtonWidth As Integer = GetRelativeX(0.2)
        Dim pauseButtonHeight As Integer = GetRelativeY(0.08)

        Dim pauseButtonCentreX As Integer = GetRelativeX(0.025)
        Dim pauseButtonCentreY As Integer = GetRelativeY(0.05)


        buttons.Add(New ImageButton(
                    pauseButtonCentreX,
                    pauseButtonCentreY,
                    pauseButtonWidth,
                    pauseButtonHeight,
                    Image.FromFile(spritePause),
                    Sub() manager.ChangeScene(New PauseScene(screenWidth, screenHeight, manager, Me, audioManager)),
                    audioManager
                        ))



        scorePosition.X = pauseButtonCentreX
        scorePosition.Y = pauseButtonCentreY + (pauseButtonHeight + scoreSpacing)




        tetrominoGravityTimer.Start()
        audioManager.PlayMusic(MusicTrack.gameTrack)
    End Sub
    Public Sub ResetKeyDelay()
        KeyDelayCounter = KeyRepeatInterval
    End Sub

    Public Overrides Sub Update(keys As Dictionary(Of Integer, Boolean))
        HandleInput(keys)
        GameUpdate()
    End Sub
    Private Sub GameUpdate()
        'tetrominoDelayCounter += 1

        If tetrominoGravityTimer.Elapsed.TotalSeconds >= dropTimes(level) Or softDropDebounce Then
            If softDropDebounce Then
                gameScore += 1
            End If
            softDropDebounce = False


            If board.ShouldBeLocked(currentTetromino) Then
                LockPiece()
                Return
            End If

            currentTetromino.Update()
            tetrominoGravityTimer.Restart()
            'tetrominoDelayCounter = 0
        End If
    End Sub



#Region "Input & Movement"
    Private Sub HandleInput(keys As Dictionary(Of Integer, Boolean))
        If KeyDelayCounter >= KeyRepeatInterval Then

            If keys.ContainsKey(KeyCode.Q) AndAlso keys(KeyCode.Q) Then
                AttemptLeftRotation()
                KeyDelayCounter = 0
            End If
            If keys.ContainsKey(KeyCode.R) AndAlso keys(KeyCode.R) Or (keys.ContainsKey(KeyCode.UpArrow) AndAlso keys(KeyCode.UpArrow)) Then
                AttemptRightRotation()
                KeyDelayCounter = 0
            End If
            If (keys.ContainsKey(KeyCode.A) AndAlso keys(KeyCode.A)) Or (keys.ContainsKey(KeyCode.LeftArrow) AndAlso keys(KeyCode.LeftArrow)) Then
                AttemptLeftMovement()
                KeyDelayCounter = 0
            End If
            If (keys.ContainsKey(KeyCode.D) AndAlso keys(KeyCode.D)) Or (keys.ContainsKey(KeyCode.RightArrow) AndAlso keys(KeyCode.RightArrow)) Then
                AttemptRightMovement()
                KeyDelayCounter = 0
            End If
            If keys.ContainsKey(KeyCode.H) AndAlso keys(KeyCode.H) Then
                Hold()
                KeyDelayCounter = 0
            End If
            If keys.ContainsKey(KeyCode.Spacebar) AndAlso keys(KeyCode.Spacebar) Then
                HardDrop()
                KeyDelayCounter = 0
            End If
        Else
            KeyDelayCounter += 1
        End If

        If softDropCounter >= SOFT_DROP_INTERVAL Then
            If (keys.ContainsKey(KeyCode.S) AndAlso keys(KeyCode.S)) Or (keys.ContainsKey(KeyCode.DownArrow) AndAlso keys(KeyCode.DownArrow)) Then
                SoftDrop()
                softDropCounter = 0
            End If
        Else
            softDropCounter += 1
        End If
    End Sub
    Private Sub HardDrop()
        Dim totalCellsDropped As Integer = 0

        While Not board.ShouldBeLocked(currentTetromino)
            currentTetromino.Update()
            totalCellsDropped += 1
        End While

        gameScore += (totalCellsDropped * 2)
    End Sub

    Private Sub AttemptLeftMovement()

        Dim canMoveLeft As Boolean = True
        For Each relativePosition In currentTetromino.GetBlockRelativePositions
            Dim brickXPosition = currentTetromino.GetXPosition + relativePosition.X
            Dim brickYPosition = currentTetromino.GetYPosition + relativePosition.Y

            If Not board.IsValidPosition(brickXPosition - 1, brickYPosition) Then
                canMoveLeft = False
                Exit For
            End If
        Next
        If canMoveLeft Then
            currentTetromino.MovePiece(DirectionType.Left)
            audioManager.PlaySFX(SoundEffect.MovePiece)
        End If

    End Sub
    Private Sub AttemptRightMovement()
        Dim canMoveRight As Boolean = True
        For Each relativePosition In currentTetromino.GetBlockRelativePositions
            Dim brickXPosition = currentTetromino.GetXPosition + relativePosition.X
            Dim brickYPosition = currentTetromino.GetYPosition + relativePosition.Y

            If Not board.IsValidPosition(brickXPosition + 1, brickYPosition) Then
                canMoveRight = False
                Exit For
            End If
        Next
        If canMoveRight Then
            currentTetromino.MovePiece(DirectionType.Right)
            audioManager.PlaySFX(SoundEffect.MovePiece)
        End If

    End Sub
    Private Sub SoftDrop()
        audioManager.PlaySFX(SoundEffect.MovePiece)
        softDropDebounce = True
    End Sub
    Private Sub AttemptRightRotation()
        If currentTetromino.GetShapeType = TetrominoType.O_Piece Then Return

        Dim canRotateRight As Boolean = True


        For Each relativePosition In currentTetromino.GetPotentialRotation(DirectionType.Right)
            Dim brickXPosition = currentTetromino.GetXPosition + relativePosition.X
            Dim brickYPosition = currentTetromino.GetYPosition + relativePosition.Y

            If Not board.IsValidPosition(brickXPosition, brickYPosition) Then
                canRotateRight = False
            End If
        Next
        If canRotateRight Then
            currentTetromino.Rotate(DirectionType.Right)
            audioManager.PlaySFX(SoundEffect.RotatePiece)
            Exit Sub
        End If

    End Sub

    Private Sub AttemptLeftRotation()
        If currentTetromino.GetShapeType = TetrominoType.O_Piece Then Return

        Dim canRotateRight As Boolean = True


        For Each relativePosition In currentTetromino.GetPotentialRotation(DirectionType.Left)
            Dim brickXPosition = currentTetromino.GetXPosition + relativePosition.X
            Dim brickYPosition = currentTetromino.GetYPosition + relativePosition.Y

            If Not board.IsValidPosition(brickXPosition, brickYPosition) Then
                canRotateRight = False

            End If
        Next
        If canRotateRight Then
            currentTetromino.Rotate(DirectionType.Left)
            audioManager.PlaySFX(SoundEffect.RotatePiece)
            Exit Sub
        End If

    End Sub
    Public Overrides Sub HandleClick(mouseX As Integer, mouseY As Integer)
        For Each button In buttons
            button.HandleClick(mouseX, mouseY)
        Next
    End Sub


#End Region


#Region "Core Mechanics"
    Private Sub LockPiece()
        board.LockPiece(currentTetromino)
        Dim currentLinesCompleted = board.ClearLines()


        If currentLinesCompleted <> 0 Then
            completedLines += currentLinesCompleted
            audioManager.PlaySFX(SoundEffect.LineClear)
            UpdateGravity()
        End If


        AddScoreForLines(currentLinesCompleted)


        Dim upcomingPiece As TetrominoType = tetrominoBag.Peek
        If board.IsGameOver(upcomingPiece, SPAWN_POSITION) Then
            audioManager.PlaySFX(SoundEffect.GameOver)
            manager.ChangeScene(New GameOverScene(screenWidth, screenHeight, manager, gameScore, audioManager))
        Else
            SpawnNextTetrominoPiece()
        End If



        hasHeldThisTurn = False
    End Sub
    Private Sub UpdateGravity()

        If completedLines >= linesNeededToLevelUp Then
            linesNeededToLevelUp += lineLevelupMultiple
            If level < (dropTimes.Length - 1) Then
                level += 1
            End If
        End If

        Debug.WriteLine("Level : " & level)
        Debug.WriteLine("Drop time : " & dropTimes(level))
        Debug.WriteLine("Current lines cleared" & completedLines)
    End Sub
    Private Sub SpawnNextTetrominoPiece()
        currentTetromino = New Tetromino(tetrominoBag.Dequeue, SPAWN_POSITION)
        If tetrominoBag.IsEmpty Then
            RefillBag()
        End If
    End Sub
    Private Sub Hold()

        If hasHeldThisTurn Then Return


        If heldPiece = TetrominoType.None Then
            heldPiece = currentTetromino.GetShapeType

            SpawnNextTetrominoPiece()
        Else
            Dim temp As TetrominoType = currentTetromino.GetShapeType

            currentTetromino = New Tetromino(heldPiece, SPAWN_POSITION)
            heldPiece = temp
        End If

        hasHeldThisTurn = True
    End Sub
    Private Sub RefillBag()
        For Each piece As TetrominoType In [Enum].GetValues(GetType(TetrominoType))
            If piece <> TetrominoType.None Then
                tetrominoBag.Enqueue(piece)
            End If
        Next
        tetrominoBag.Randomise()
    End Sub

    Private Sub AddScoreForLines(linesCleared As Integer)
        Dim levelMultiplier = level + 1
        Select Case linesCleared
            Case 1 : gameScore += 100 * levelMultiplier
            Case 2 : gameScore += 300 * levelMultiplier
            Case 3 : gameScore += 500 * levelMultiplier
            Case 4 : gameScore += 800 * levelMultiplier
        End Select
    End Sub





#End Region


#Region "Rendering"

    Public Overrides Sub Draw(g As Graphics, mouseX As Integer, mouseY As Integer)
        g.Clear(Color.Black)
        DrawBorders(g)
        DrawLockedPieces(g)
        DrawCurrentPiece(g)
        DrawNextPiece(g)
        DrawScore(g)
        DrawHeldPiece(g)
        If shouldDrawButtons Then
            For Each button In buttons
                button.Draw(g, mouseX, mouseY)
            Next
        End If

    End Sub

    Public Sub SetShouldDrawButtons(shouldDrawButtons As Boolean)
        Me.shouldDrawButtons = shouldDrawButtons
    End Sub

    Private Sub DrawHeldPiece(g As Graphics)

    End Sub
    Private Sub DrawGhostPiece(g As Graphics)

    End Sub
    Private Sub DrawNextPiece(g As Graphics)

        Dim nextType = tetrominoBag.Peek()
        Dim previewTetromino = New Tetromino(nextType, SPAWN_POSITION)


        Dim minimumRelativeX As Integer = getMinimumRelativePositionX(previewTetromino)
        Dim pieceWidth = getMaximumRelativePositionX(previewTetromino) - minimumRelativeX + 1


        Dim offsetX = (PREVIEW_BOX_SIZE - pieceWidth) \ 2 - minimumRelativeX



        For Each block In previewTetromino.GetBlockRelativePositions
            Dim x = previewAnchorX + ((block.X + offsetX) * tileSize)
            Dim y = previewAnchorY + (block.Y * tileSize)

            g.FillRectangle(New SolidBrush(previewTetromino.GetTileColour), x, y, tileSize, tileSize)
            g.DrawRectangle(Pens.Black, x, y, tileSize, tileSize)
        Next


        Dim previewFont As Font = New Font("Consolas", 20, FontStyle.Bold)
        Dim labelString As String = "Preview"

        Dim previewLabelYPosition As Integer = previewAnchorY - (previewSpacing * 2)
        g.DrawString(labelString, previewFont, New SolidBrush(Color.Black), previewAnchorX, previewLabelYPosition)
    End Sub

    Private Sub DrawScore(g As Graphics)
        Dim scoreString As String = "Score : " & gameScore
        Dim scoreFont As Font = New Font("Consolas", 18, FontStyle.Bold)

        g.DrawString(scoreString, scoreFont, New SolidBrush(Color.Yellow), scorePosition.X, scorePosition.Y)
    End Sub
    Private Sub DrawBorders(g As Graphics)
        g.FillRectangle(New SolidBrush(BORDER_COLOUR), 0, 0, gridStartPositionX, screenHeight)
        g.FillRectangle(New SolidBrush(BORDER_COLOUR), gridStartPositionX + (tileSize * GRID_WIDTH) + tileSize, 0, screenWidth, screenHeight)
    End Sub
    Private Sub DrawCurrentPiece(g As Graphics)

        For Each relativePosition In currentTetromino.GetBlockRelativePositions
            Dim currentTileXPosition = gridStartPositionX + ((currentTetromino.GetXPosition + relativePosition.X) * tileSize)
            Dim currentTileYPosition = GRID_START_POSITION_Y + ((currentTetromino.GetYPosition + relativePosition.Y) * tileSize)
            g.FillRectangle(New SolidBrush(currentTetromino.GetTileColour), currentTileXPosition, currentTileYPosition, tileSize, tileSize)
            g.DrawRectangle(New Pen(Color.Black), currentTileXPosition, currentTileYPosition, tileSize, tileSize)
        Next


    End Sub
    Private Sub DrawLockedPieces(g As Graphics)
        For columns = 0 To GRID_HEIGHT
            For rows = 0 To GRID_WIDTH
                Dim currentTileXPosition = gridStartPositionX + (rows * tileSize)
                Dim currentTileYPosition = GRID_START_POSITION_Y + (columns * tileSize)
                g.DrawRectangle(Pens.Gray, currentTileXPosition, currentTileYPosition, tileSize, tileSize)
                If board.GetCell(rows, columns) <> TetrominoType.None Then
                    g.FillRectangle(New SolidBrush(SceneManager.GetTetrominoColour(board.GetCell(rows, columns))), currentTileXPosition, currentTileYPosition, tileSize, tileSize)
                    g.DrawRectangle(New Pen(Color.Black), currentTileXPosition, currentTileYPosition, tileSize, tileSize)
                End If
            Next
        Next
    End Sub
#End Region



End Class

