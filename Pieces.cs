using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.VisualStyles;
using static Chess.Chess;
using static Chess.PieceTypes;

namespace Chess
{
    public class Pieces
    {
        public static event EventHandler MoveMade;
        public abstract class Piece
        {
            public Square _OccupiedSquare;
            public Colours _Colour;
            public Player player;
            public King King;

            public bool HasMoved = false;

            public List<Square> MoveableSquares = new List<Square>();

            public abstract Func<Square, Square, bool>[] MoveConditions { get; }

            public Piece(Square occupiedSquare, Colours colour)
            {
                OnBoardPieces.Add(this);
                _OccupiedSquare = occupiedSquare;
                _Colour = colour;
                foreach (Player player in CurrentPlayers.Where(player => player._Colour == this._Colour))
                {
                    this.player = player;
                    player.Pieces.Add(this);
                    if (this is King king)
                        { player.King = king; }
                }
            }

            public void Move(Square square, bool swapTurn = true)
            {
                Square captureSquare = square;
                bool canMove = false;
                foreach (Square capturableSquare in MoveableSquares.Where(capturableSquare => capturableSquare.Equals(square)))
                    { canMove = true; }

                if (!canMove)
                    { return; }

                foreach (Pawn anyPawn in OnBoardPieces.Where(piece => piece is Pawn anyPawn && anyPawn.JustAfterTwoSpaces))
                    { anyPawn.JustAfterTwoSpaces = false; }

                if (this is Pawn pawn)
                { 
                    if (!pawn.HasMoved && (square._Number == 4 || square._Number == 5))
                        { pawn.JustAfterTwoSpaces = true; }
                    if (square._Letter != pawn._OccupiedSquare._Letter && captureSquare.OccupiedBy == null)
                        { captureSquare = Squares.FirstOrDefault(findCaptureSquare => captureSquare._Letter == findCaptureSquare._Letter && findCaptureSquare._Number == captureSquare._Number - (int)pawn._Colour); }
                }
                else if (this is King king && Math.Abs(king._OccupiedSquare._Letter - square._Letter) > 1)
                {
                    if (square._Letter > king._OccupiedSquare._Letter)
                    {
                        square = Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'g');
                        king.player.Pieces.FirstOrDefault(rook => rook is Rook && rook._OccupiedSquare._Letter == 'h').Move(Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'f'), false);
                    }
                    else
                    {
                        square = Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'c');
                        king.player.Pieces.FirstOrDefault(rook => rook is Rook && rook._OccupiedSquare._Letter == 'a').Move(Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'd'), false);
                    }
                }

                bool captured = false;
                if (captureSquare.OccupiedBy != null)
                {
                    OnBoardPieces.Remove(captureSquare.OccupiedBy);
                    captureSquare.OccupiedBy.player.Pieces.Remove(square.OccupiedBy);
                    CapturedPieces.Add(captureSquare.OccupiedBy);
                    captured = true;
                }

                MoveableSquares.Clear();
                _OccupiedSquare.OccupiedBy = null;
                _OccupiedSquare = square;
                square.OccupiedBy = this;

                if (square.OccupiedBy != null && !OccupiedSquares.Contains(square))
                    { OccupiedSquares.Add(square); }
                else if (square.OccupiedBy == null && OccupiedSquares.Contains(square))
                    { OccupiedSquares.Remove(square); }

                OnMoveMade();

                void OnMoveMade()
                    { MoveMade?.Invoke(this, EventArgs.Empty); }

                AddToMoveHistory(this, square, captured);

                if (swapTurn)
                {
                    foreach (Player currentPlayer in CurrentPlayers)
                        { currentPlayer.turn = !currentPlayer.turn; }
                }

                if (!this.HasMoved)
                    { this.HasMoved = true; }
            }

            public (List<Square> MoveSquares, bool Check) CheckMoveableSquares()
            {
                List<Square> MoveSquares = new List<Square>();
                List<Square> CheckSquares = new List<Square>();
                bool Check = false;
                foreach (Square square in Squares)
                {
                    if (MoveConditions.Any(check => check(square, _OccupiedSquare)) && square.OccupiedBy?._Colour != _OccupiedSquare.OccupiedBy?._Colour)
                        { MoveSquares.Add(square); }
                }

                // prevent from jumping over other pieces
                foreach (Square occupiedSquare in Squares)
                {
                    if (occupiedSquare.OccupiedBy == null || occupiedSquare == _OccupiedSquare)
                        { continue; }

                    int letterDifference = (int)occupiedSquare._Letter - (int)_OccupiedSquare._Letter;
                    int numberDifference = occupiedSquare._Number - _OccupiedSquare._Number;

                    bool isStraight = (letterDifference == 0 || numberDifference == 0);
                    bool isDiagonal = (Math.Abs(letterDifference) == Math.Abs(numberDifference));
                    if (!isStraight && !isDiagonal)
                        { continue; }

                    int letterDirection = Math.Sign(letterDifference);
                    int numberDirection = Math.Sign(numberDifference);

                    for (int i = 1; i < 8; i++)
                    {
                        int targetLetter = (int)occupiedSquare._Letter + (letterDirection * i);
                        int targetNumber = occupiedSquare._Number + (numberDirection * i);

                        MoveSquares.RemoveAll(square => (int)square._Letter == targetLetter && square._Number == targetNumber);
                    }
                }

                if (this is Pawn pawn)
                {
                    foreach (Pawn enemyPawn in OnBoardPieces.Where(enemyPawn => enemyPawn is Pawn && enemyPawn._Colour != pawn._Colour))
                    {
                        if (enemyPawn._OccupiedSquare._Number != pawn._OccupiedSquare._Number 
                            || Math.Abs(enemyPawn._OccupiedSquare._Letter - pawn._OccupiedSquare._Letter) != 1
                            || !enemyPawn.JustAfterTwoSpaces)
                                { continue; }

                        MoveSquares.Add(Squares.FirstOrDefault(square => square._Letter == enemyPawn._OccupiedSquare._Letter && square._Number == enemyPawn._OccupiedSquare._Number + (int)pawn._Colour));
                    }
                }

                if (this is King king && !king.HasMoved)
                {
                    foreach (Piece rook in king.player.Pieces.OfType<Rook>())
                    {
                        if (rook.HasMoved)
                            { continue; }
                        bool isBlocked = false;
                        List<Square> castleSquares = new List<Square>();
                        int direction = Math.Sign((int)rook._OccupiedSquare._Letter - (int)king._OccupiedSquare._Letter);
                        foreach (Square square in Squares.Where(square => square._Number == king._OccupiedSquare._Number && ((int)square._Letter - (int)king._OccupiedSquare._Letter) * direction >= 0))
                        {
                            foreach (Piece piece in king.player.Enemy.Pieces.Where(piece => !(piece is King)))
                            {
                                var (moveableSquares, check) = piece.CheckMoveableSquares();
                                if (moveableSquares.Contains(square) && square.OccupiedBy != rook)
                                    { isBlocked = true; }
                            }
                            if (isBlocked)
                                { break; }
                            switch (square.OccupiedBy)
                            {
                                case Piece occupant when occupant == king:
                                    continue;
                                case Piece occupant when occupant == rook:
                                    break;
                                case Piece occupant when occupant != null:
                                    isBlocked = true;
                                    break;
                            }
                            castleSquares.Add(square);
                        }
                        if (isBlocked)
                            { continue; }
                        foreach (Square square in castleSquares)
                            { MoveSquares.Add(square); }
                    }
                }

                foreach (Square square in MoveSquares.Where(square => player.Enemy.King != null && square == player.Enemy.King._OccupiedSquare))
                {
                    Check = true;
                    break;
                }
                return (MoveSquares, Check);
            }
        }
    }
}
