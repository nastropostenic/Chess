using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.VisualStyles;
using static Chess.Chess;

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

                if (colour == Colours.White)
                {
                    White.Pieces.Add(this);
                    player = White;
                }
                else
                {
                    Black.Pieces.Add(this);
                    player = Black;
                }
            }

            public void Move(Square square)
            {
                bool canMove = false;
                foreach (Square capturableSquare in MoveableSquares)
                {
                    if (capturableSquare.Equals(square))
                        { canMove = true; }
                }

                if (!canMove)
                    { return; }

                bool captured = false;

                if (this is King king)
                {
                    if (Math.Abs(king._OccupiedSquare._Letter - square._Letter) > 1)
                    { 
                        if (square._Letter > king._OccupiedSquare._Letter)
                        {
                            square = Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'g');
                            king.player.Pieces.FirstOrDefault(rook => rook._OccupiedSquare._Letter == 'h').Move(Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'f'));
                        }
                        else
                        {
                            square = Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'c');
                            king.player.Pieces.FirstOrDefault(rook => rook._OccupiedSquare._Letter == 'a').Move(Squares.FirstOrDefault(sqr => sqr._Number == king._OccupiedSquare._Number && sqr._Letter == 'd'));
                        }
                    }
                }

                if (square.OccupiedBy != null)
                {
                    OnBoardPieces.Remove(square.OccupiedBy);
                    square.OccupiedBy.player.Pieces.Remove(square.OccupiedBy);
                    CapturedPieces.Add(square.OccupiedBy);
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

                foreach (Player currentPlayer in CurrentPlayers)
                    { currentPlayer.turn = !currentPlayer.turn; }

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

                if (this is King king && !king.HasMoved)
                {
                    foreach (Piece rook in king.player.Pieces.OfType<Rook>())
                    {
                        if (rook.HasMoved)
                            { continue; }
                        bool isBlocked = false;
                        List<Square> castleSquares = new List<Square>();
                        int direction = Math.Sign((int)rook._OccupiedSquare._Letter - (int)king._OccupiedSquare._Letter);
                        foreach (Square square in Squares.Where(square =>
                            square._Number == king._OccupiedSquare._Number &&
                            ((int)square._Letter - (int)king._OccupiedSquare._Letter) * direction > 0 &&
                            ((int)square._Letter - (int)king._OccupiedSquare._Letter) * direction < 4))
                        {
                            switch (square.OccupiedBy)
                            {
                                case Piece occupant when occupant == king:
                                    continue;
                                case Piece occupant when occupant == rook:
                                    break;
                                case Piece occupant when occupant != null:
                                    isBlocked = true;
                                    continue;
                            }
                            castleSquares.Add(square);
                        }
                        if (isBlocked)
                            continue;
                        foreach (Square square in castleSquares)
                        {
                            MoveSquares.Add(square);
                        }
                    }
                }

                foreach (Square square in MoveSquares)
                {
                    if (player.Enemy.King != null && square == player.Enemy.King._OccupiedSquare)
                    {
                        Check = true;
                        break;
                    }
                }
                return (MoveSquares, Check);
            }
        }

        public class Pawn : Piece
        {
            public int Value = 1;

            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                // move forward 2 spaces
                (target, occupied) => target._Letter == occupied._Letter && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour * 2 && target.OccupiedBy == null && !this.HasMoved,
                // move forward
                (target, occupied) => (target._Letter == occupied._Letter && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour && target.OccupiedBy == null),
                // capture diagonal
                (target, occupied) => Math.Abs(target._Letter - occupied._Letter) == 1 && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour && target.OccupiedBy != null,
            ];
            public Pawn(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }

        public class Bishop : Piece
        {
            public int Value = 3;

            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                // move diagonal
                (target, occupied) => Math.Abs(target._Letter - occupied._Letter) == Math.Abs(target._Number - occupied._Number),
            ];
            public Bishop(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }

        public class Knight : Piece
        {
            public int Value = 3;

            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                // L shape
                (target, occupied) => Math.Abs((target._Letter - occupied._Letter) * (target._Number - occupied._Number)) == 2
            ];
            public Knight(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }

        public class Rook : Piece
        {
            public int Value = 5;

            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                // move up/down
                (target, occupied) => (target._Letter == occupied._Letter && target._Number != occupied._Number),
                // move left/right
                (target, occupied) => (target._Number == occupied._Number && target._Letter != occupied._Letter),
            ];
            public Rook(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }

        public class Queen : Piece
        {
            public int Value = 9;

            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                // move up/down
                (target, occupied) => (target._Letter == occupied._Letter && target._Number != occupied._Number),
                // move left/right
                (target, occupied) => (target._Number == occupied._Number && target._Letter != occupied._Letter),
                // move diagonal
                (target, occupied) => Math.Abs(target._Letter - occupied._Letter) == Math.Abs(target._Number - occupied._Number),
            ];
            public Queen(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }

        public class King : Piece
        {
            public bool InCheck = false;
            public override Func<Square, Square, bool>[] MoveConditions =>
            [
                (target, occupied) => (target._Letter == occupied._Letter || Math.Abs(target._Letter - occupied._Letter) == 1)
                && (target._Number == occupied._Number || Math.Abs(target._Number - occupied._Number) == 1)
            ];
            public King(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) { }
        }
    }
}
