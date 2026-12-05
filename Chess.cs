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
using static Chess.Pieces;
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
                    var (moveableSquares, check) = piece.CheckMoveableSquares();
                    foreach (Player player in CurrentPlayers)
                    {
                        if (player._Colour == piece._Colour)
                            continue;
                        if (check)
                        {
                            player.King.InCheck = true;
                            break;
                        }
                    }
                    piece.MoveableSquares = moveableSquares;
                }
                foreach (Player player in CurrentPlayers)
                {
                    foreach (Piece piece in OnBoardPieces)
                    {
                        if (piece._Colour != player._Colour)
                            continue;
                        List<Square> RemoveSquares = new List<Square>();
                        foreach (Square square in piece.MoveableSquares)
                        {
                            Piece currentOccupied = square.OccupiedBy;
                            Square currentSquare = piece._OccupiedSquare;

                            currentSquare.OccupiedBy = null;

                            piece._OccupiedSquare = square;
                            square.OccupiedBy = piece;

                            foreach (Piece otherPiece in OnBoardPieces)
                            {
                                if (otherPiece._Colour == player._Colour)
                                    continue;
                                var (moveableSquares, check) = otherPiece.CheckMoveableSquares();
                                if (check)
                                    RemoveSquares.Add(square);
                            }
                            square.OccupiedBy = currentOccupied;
                            piece._OccupiedSquare = currentSquare;
                            currentSquare.OccupiedBy = piece;
                        }
                        foreach (Square square in RemoveSquares)
                        {
                            piece.MoveableSquares.Remove(square);
                        }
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
                else if (square.OccupiedBy != null && square.OccupiedBy._Colour == _SelectedSquare.OccupiedBy._Colour) 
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
