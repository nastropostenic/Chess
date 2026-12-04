using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SharpDX.DirectWrite;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing.Imaging.Effects;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices.Marshalling;
using System.Text.RegularExpressions;
using System.Threading.Tasks.Sources;
using static Chess.Chess;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace Chess
{
    public class Chess : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private Texture2D _background;
        private Texture2D _whitePawn;
        private Texture2D _blackPawn;
        private Texture2D _whiteBishop;
        private Texture2D _blackBishop;
        private Texture2D _whiteKnight;
        private Texture2D _blackKnight;
        private Texture2D _whiteRook;
        private Texture2D _blackRook;
        private Texture2D _whiteQueen;
        private Texture2D _blackQueen;
        private Texture2D _whiteKing;
        private Texture2D _blackKing;
        private Texture2D _captureCircle;

        const int BackgroundWidth = 640;
        const int BackgroundHeight = 640;

        public static List<Player> CurrentPlayers = new List<Player>();

        public static List<Square> Squares = new List<Square>();
        public static List<Square> OccupiedSquares = new List<Square>();

        public static List<Piece> OnBoardPieces = new List<Piece>();
        public static List<Piece> CapturedPieces = new List<Piece>();

        public static event EventHandler MoveMade;
        public static List<string> MoveHistory = new List<string>();

        public static Player White = new Player(Colours.White);
        public static Player Black = new Player(Colours.Black);

        public static void AddToMoveHistory(Piece piece, Square square, bool capture = false)
        {
            string pieceName = "";
            string takes = "";
            if (capture)
                takes = "x";
            switch (piece)
            {
                case Bishop:
                    pieceName = "B";
                    break;
                case Knight:
                    pieceName = "N";
                    break;
                case Rook:
                    pieceName = "R";
                    break;
                case Queen:
                    pieceName = "Q";
                    break;
                case King:
                    pieceName = "K";
                    break;
            }
            MoveHistory.Add($"{piece._Colour} {pieceName}{takes}{square._Letter}{square._Number}");
            Debug.WriteLine($"{piece._Colour} {pieceName}{takes}{square._Letter}{square._Number}");
        }

        private MouseState _CurrentMouseState;
        private MouseState _PreviousMouseState;
        private Square _SelectedSquare;

        public enum Colours
        {
            White = 1,
            Black = -1
        }

        public class Square
        {
            public char _Letter;
            public int _Number;
            public Vector2 _Position;
            public Piece OccupiedBy;

            public Square(char letter, int number)
            {
                _Letter = letter;
                _Number = number;
                _Position = new Vector2(BackgroundWidth / 8 * ((int)_Letter - 65), BackgroundHeight - BackgroundHeight / 8 * _Number);
            }
        }

        public class Player
        {
            public King King;
            public Colours _Colour;
            public bool turn = false;
            public List<Piece> Pieces = new List<Piece>();

            public Player(Colours colour)
            {
                _Colour = colour;
                if (_Colour == Colours.White)
                    turn = true;
            }
        }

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
                if (!this.player.turn)
                    return;
                bool canMove = false;
                foreach (Square capturableSquare in MoveableSquares)
                {
                    if (capturableSquare.Equals(square))
                        canMove = true;
                }

                if (!canMove)
                    return;

                bool captured = false;

                if (square.OccupiedBy != null)
                {
                    OnBoardPieces.Remove(square.OccupiedBy);
                    CapturedPieces.Add(square.OccupiedBy);
                    captured = true;
                }

                MoveableSquares.Clear();
                _OccupiedSquare.OccupiedBy = null;
                _OccupiedSquare = square;
                square.OccupiedBy = this;

                OnMoveMade();

                void OnMoveMade()
                {
                    MoveMade?.Invoke(this, EventArgs.Empty);
                }

                AddToMoveHistory(this, square, captured);

                foreach (Player currentPlayer in CurrentPlayers)
                    currentPlayer.turn = !currentPlayer.turn;

                if (!this.HasMoved)
                    this.HasMoved = true;
            }

            public (List<Square> MoveSquares, bool Check) CheckMoveableSquares()
            {
                List<Square> MoveSquares = MoveableSquares;
                List<Square> CheckSquares = new List<Square>();
                bool Check = false;
                foreach (Square square in Squares)
                {
                    if (MoveConditions.Any(check => check(square, _OccupiedSquare)) && square.OccupiedBy?._Colour != _OccupiedSquare.OccupiedBy?._Colour)
                        MoveSquares.Add(square);
                    if (this is King king)
                    {
                        foreach (Piece piece in OnBoardPieces)
                        {
                            if (piece._Colour == king._Colour)
                                continue;
                            foreach (Square capturableSquare in MoveSquares)
                                CheckSquares.Add(capturableSquare);
                        }
                    }
                }

                foreach (Square square in CheckSquares)
                    MoveSquares.Remove(square);

                foreach (Player currentPlayer in CurrentPlayers)
                {
                    if (this.player == currentPlayer)
                        continue;
                    foreach (Square square in MoveSquares)
                    {
                        if (square == currentPlayer.King._OccupiedSquare)
                        {
                            Check = true;
                            break;
                        }
                    }
                }

                // prevent from jumping over other pieces
                foreach (Square occupiedSquare in OccupiedSquares)
                {
                    if (occupiedSquare == _OccupiedSquare)
                        continue;

                    int letterDifference = (int)occupiedSquare._Letter - (int)_OccupiedSquare._Letter;
                    int numberDifference = occupiedSquare._Number - _OccupiedSquare._Number;

                    bool isStraight = (letterDifference == 0 || numberDifference == 0);
                    bool isDiagonal = (Math.Abs(letterDifference) == Math.Abs(numberDifference));
                    if (!isStraight && !isDiagonal)
                        continue;

                    int letterDirection = Math.Sign(letterDifference);
                    int numberDirection = Math.Sign(numberDifference);

                    for (int i = 1; i < 8; i++)
                    {
                        int targetLetter = (int)occupiedSquare._Letter + (letterDirection * i);
                        int targetNumber = occupiedSquare._Number + (numberDirection * i);

                        MoveSquares.RemoveAll(square => (int)square._Letter == targetLetter && square._Number == targetNumber);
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
                (target, occupied) => (target._Letter == occupied._Letter && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour * 2 && target.OccupiedBy == null && this.HasMoved == false),
                // move forward
                (target, occupied) => (target._Letter == occupied._Letter && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour && target.OccupiedBy == null),
                // capture diagonal
                (target, occupied) => Math.Abs(target._Letter - occupied._Letter) == 1 && target._Number == occupied._Number + (int)occupied.OccupiedBy._Colour && target.OccupiedBy != null,
            ];
            public Pawn(Square occupiedSquare, Colours colour) : base(occupiedSquare, colour) {}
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

        public Chess()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            _graphics.PreferredBackBufferWidth = BackgroundWidth;
            _graphics.PreferredBackBufferHeight = BackgroundHeight;
            _graphics.ApplyChanges();

            CurrentPlayers.Add(White);
            CurrentPlayers.Add(Black);

            // set up squres n algebraic notation
            for (int i = 0; i < 64; i++)
            {
                char letter = (char)(i / 8 + 65);
                int number = i % 8 + 1;
                Square notation = new Square(letter, number);
                Squares.Add(notation);
            }

            // set up pieces

            static void SetUpBackRank(Square square, Colours colour)
            {
                switch(square._Letter)
                {
                    case 'A' or 'H':
                        square.OccupiedBy = new Rook(square, colour);
                        break;
                    case 'B' or 'G':
                        square.OccupiedBy = new Knight(square, colour);
                        break;
                    case 'C' or 'F':
                        square.OccupiedBy = new Bishop(square, colour);
                        break;
                    case 'D':
                        square.OccupiedBy = new Queen(square, colour);
                        break;
                    case 'E':
                        King king = new King(square, colour);
                        square.OccupiedBy = king;
                        foreach (Player player in CurrentPlayers)
                        {
                            if (player._Colour == king._Colour)
                                player.King = king;
                        }
                        break;
                }
            }

            foreach (Square square in Squares)
            {
                if (square._Number == 1)
                    SetUpBackRank(square, Colours.White);
                else if (square._Number == 2)
                    square.OccupiedBy = new Pawn(square, Colours.White);
                else if (square._Number == 7)
                    square.OccupiedBy = new Pawn(square, Colours.Black);
                else if (square._Number == 8)
                    SetUpBackRank(square, Colours.Black);
            }

            foreach (Piece piece in OnBoardPieces)
            {
                var (moveableSquares, check) = piece.CheckMoveableSquares();
                piece.MoveableSquares = moveableSquares;
                foreach (Player player in CurrentPlayers)
                    if (player._Colour == piece._Colour)
                        piece.King = player.King;
            }

            MoveMade += (sender, e) =>
            {
                foreach (Player player in CurrentPlayers)
                {
                    player.King.InCheck = false;
                }
                foreach (Piece piece in OnBoardPieces)
                {
                    piece.HasMoved = true;
                    var (moveableSquares, check) = piece.CheckMoveableSquares();
                    foreach (Player player in CurrentPlayers)
                    {
                        if (player._Colour == piece._Colour)
                            continue;
                        if (check)
                        {
                            player.King.InCheck = true;
                        }
                    }
                    piece.MoveableSquares = moveableSquares;
                }
                foreach (Player player in CurrentPlayers)
                {
                    if (!player.King.InCheck)
                        continue;

                    foreach (Piece piece in OnBoardPieces)
                    {
                        if (piece._Colour == player._Colour)
                            continue;
                        Debug.WriteLine("x");
                        List<Square> RemoveSquares = new List<Square>();
                        //foreach (Square square in piece.MoveableSquares)
                        //{
                        //    Piece currentOccupied = square.OccupiedBy;
                        //    square.OccupiedBy = piece;

                        //    var (moveableSquares, check) = piece.CheckMoveableSquares();
                        //    if (check)
                        //        RemoveSquares.Add(square);
                        //}
                        //foreach (Square square in RemoveSquares)
                        //    piece.MoveableSquares.Remove(square);
                    }
                }
            };

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            _background = Content.Load<Texture2D>("background");
            _whitePawn = Content.Load<Texture2D>("wpawn");
            _blackPawn = Content.Load<Texture2D>("bpawn");
            _whiteBishop = Content.Load<Texture2D>("wbishop");
            _blackBishop = Content.Load<Texture2D>("bbishop");
            _whiteKnight = Content.Load<Texture2D>("wknight");
            _blackKnight = Content.Load<Texture2D>("bknight");
            _whiteRook = Content.Load<Texture2D>("wrook");
            _blackRook = Content.Load<Texture2D>("brook");
            _whiteQueen = Content.Load<Texture2D>("wqueen");
            _blackQueen = Content.Load<Texture2D>("bqueen");
            _whiteKing = Content.Load<Texture2D>("wking");
            _blackKing = Content.Load<Texture2D>("bking");
            _captureCircle = Content.Load<Texture2D>("circle");
        }

        protected override void Update(GameTime gameTime)
        {   
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            _PreviousMouseState = _CurrentMouseState;
            _CurrentMouseState = Mouse.GetState();

            foreach (Square square in Squares)
            {
                if (square.OccupiedBy != null && !OccupiedSquares.Contains(square))
                    OccupiedSquares.Add(square);
                else if (square.OccupiedBy == null && OccupiedSquares.Contains(square))
                    OccupiedSquares.Remove(square);
            }

            // select piece
            foreach (Square square in Squares)
            {
                if (!(new Rectangle(Convert.ToInt32(square._Position.X), Convert.ToInt32(square._Position.Y), BackgroundWidth / 8, BackgroundHeight / 8).Contains(_CurrentMouseState.Position)))
                    continue;
                if (!(_CurrentMouseState.LeftButton == ButtonState.Pressed && _PreviousMouseState.LeftButton == ButtonState.Released))
                    continue;

                if (_SelectedSquare == null || _SelectedSquare.OccupiedBy == null)
                {
                    _SelectedSquare = square;
                    continue;
                }
                _SelectedSquare.OccupiedBy.Move(square);
                _SelectedSquare = null;
            }

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue);

            _spriteBatch.Begin();

            _spriteBatch.Draw(
                _background,
                new Rectangle(0,0, BackgroundWidth, BackgroundHeight),
                Color.White
            );

            foreach (Piece piece in OnBoardPieces)
            {
                Texture2D pieceAndColour = _whitePawn;
                switch(piece)
                {
                    case Pawn:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whitePawn;
                        else
                            pieceAndColour = _blackPawn;
                        break;
                    case Bishop:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whiteBishop;
                        else
                            pieceAndColour = _blackBishop;
                        break;
                    case Knight:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whiteKnight;
                        else
                            pieceAndColour = _blackKnight;
                        break;
                    case Rook:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whiteRook;
                        else
                            pieceAndColour = _blackRook;
                        break;
                    case Queen:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whiteQueen;
                        else
                            pieceAndColour = _blackQueen;
                        break;
                    case King:
                        if (piece._Colour == Colours.White)
                            pieceAndColour = _whiteKing;
                        else
                            pieceAndColour = _blackKing;
                        break;
                }

                _spriteBatch.Draw(
                    pieceAndColour,
                    new Rectangle(Convert.ToInt32(piece._OccupiedSquare._Position.X), Convert.ToInt32(piece._OccupiedSquare._Position.Y), BackgroundWidth / 8, BackgroundHeight / 8),
                    Color.White
                );
            }

            // draw capture dots
            if (_SelectedSquare != null &&  _SelectedSquare.OccupiedBy != null)
            {
                foreach (Square capturableSquare in _SelectedSquare.OccupiedBy.MoveableSquares)
                {
                    _spriteBatch.Draw(
                        _captureCircle,
                        new Rectangle(Convert.ToInt32(capturableSquare._Position.X), Convert.ToInt32(capturableSquare._Position.Y), BackgroundWidth / 8, BackgroundHeight / 8),
                        Color.White
                    );
                }
            }

            _spriteBatch.End();

            base.Draw(gameTime);
        }
    }
}
