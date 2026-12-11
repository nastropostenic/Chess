using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Chess.Chess;
using static Chess.Pieces;

namespace Chess
{
    public class PieceTypes
    {
        public class Pawn : Piece
        {
            public int Value = 1;
            public bool JustAfterTwoSpaces = false;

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
