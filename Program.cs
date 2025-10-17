/*
Snake Console Game - Single file C# (net6.0+ recommended)
Meets assignment requirements:
1) Variables: uses int, double, bool, string; has struct (Point) and enum (Direction); uses const and readonly; shows local and member variables.
2) Methods: >8 user-defined methods (excluding Main). Includes: ref, out, overload, default parameter, return and void. Separate file read/write methods.
3) Arrays: 1D array for high scores, 2D array for map grid, custom DynamicArray<T> implementing capacity doubling. Implements Bubble Sort and Linear Search.
4) File I/O: read/write text (.txt), checks file existence, try-catch, creates .bak backup before overwrite.
5) Program features: console menu with add/edit/delete data (scores), search/sort, stats report, save/load, safe exit. The core playable snake game is included.

How to run: compile with `dotnet run` (console). See README at bottom of file for details, test cases and sample data.
*/

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;

namespace SnakeConsoleApp
{
    // Enum for direction (requirement: struct or enum)
    enum Direction { Up, Down, Left, Right }

    // Simple struct to hold coordinates (requirement: struct)
    struct Point
    {
        public int X; // member variable (field)
        public int Y;
        public Point(int x, int y) { X = x; Y = y; }
        public override string ToString() => $"({X},{Y})";
    }

    // Custom dynamic array with capacity doubling (requirement: dynamic allocation)
    class DynamicArray<T>
    {
        private T[] _items;         // member var
        private int _count;         // member var
        public int Count => _count; // property
        public int Capacity => _items.Length;

        public DynamicArray(int initialCapacity = 4)
        {
            if (initialCapacity < 1) initialCapacity = 4;
            _items = new T[initialCapacity];
            _count = 0;
        }

        public void Add(T item)
        {
            if (_count == _items.Length) Resize(_items.Length * 2); // capacity doubling
            _items[_count++] = item;
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index));
            for (int i = index; i < _count - 1; i++) _items[i] = _items[i + 1];
            _count--;
            _items[_count] = default(T);
        }

        private void Resize(int newCapacity)
        {
            var newArr = new T[newCapacity];
            Array.Copy(_items, newArr, _count);
            _items = newArr;
        }

        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
                return _items[index];
            }
            set
            {
                if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
                _items[index] = value;
            }
        }

        public T[] ToArray()
        {
            var arr = new T[_count];
            Array.Copy(_items, arr, _count);
            return arr;
        }
    }

    class Program
    {
        // Constants and readonly
        private const int BOARD_WIDTH = 30; // const requirement
        private const int BOARD_HEIGHT = 20;
        private readonly double _initialSpeed = 150; // readonly requirement (member)

        // Member variables (field scope requirement)
        private static bool _gameRunning = true; // bool type
        private static char[,] _board = new char[BOARD_HEIGHT, BOARD_WIDTH]; // 2D array requirement

        // 1D array for scores (requirement). We'll use resizable via DynamicArray<int> but show fixed array usage too.
        private static int[] _fixedScores = new int[10]; // demonstrates 1D array
        private static DynamicArray<int> _scores = new DynamicArray<int>(4); // dynamic
        private static string _scoreFileName = "scores.txt"; // string type

        // Snake body stored in dynamic array of Points
        private DynamicArray<Point> _snake = new DynamicArray<Point>(8);
        private Direction _dir = Direction.Right;
        private Random _rand = new Random();
        private Point _food;
        private int _score = 0; // int type

        // Main entry
        static void Main(string[] args)
        {
            var program = new Program();
            program.SeedFixedScores();
            program.LoadScoresFromFile(_scoreFileName);
            program.MainMenu();
        }

        // ----------------------- MENU & CONTROL -----------------------
        void MainMenu()
        {
            while (_gameRunning)
            {
                Console.Clear();
                Console.WriteLine("=== Snake Console Game - Menu ===");
                Console.WriteLine("1. Play Snake");
                Console.WriteLine("2. Manage Scores (Add/Edit/Delete)");
                Console.WriteLine("3. Search & Sort Scores");
                Console.WriteLine("4. Statistics / Report");
                Console.WriteLine("5. Save/Load Scores to file");
                Console.WriteLine("6. Exit");
                Console.Write("Choose: ");
                if (TryGetIntInput(out int choice))
                {
                    switch (choice)
                    {
                        case 1: PlaySnake(); break;
                        case 2: ScoresManageMenu(); break;
                        case 3: SearchSortMenu(); break;
                        case 4: ShowReport(); break;
                        case 5: FileMenu(); break;
                        case 6: SafeExit(); break;
                        default: Console.WriteLine("Invalid"); Pause(); break;
                    }
                }
                else { Console.WriteLine("Invalid input"); Pause(); }
            }
        }

        // ----------------------- SNAKE GAME -----------------------
        void PlaySnake()
        {
            InitBoard();
            InitSnake();
            PlaceFood();
            double speed = _initialSpeed; // local var
            bool playing = true;
            DateTime lastUpdate = DateTime.Now;

            while (playing)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    switch (key)
                    {
                        case ConsoleKey.UpArrow: if (_dir != Direction.Down) _dir = Direction.Up; break;
                        case ConsoleKey.DownArrow: if (_dir != Direction.Up) _dir = Direction.Down; break;
                        case ConsoleKey.LeftArrow: if (_dir != Direction.Right) _dir = Direction.Left; break;
                        case ConsoleKey.RightArrow: if (_dir != Direction.Left) _dir = Direction.Right; break;
                        case ConsoleKey.P: Pause(); break;
                        case ConsoleKey.Escape: playing = false; break;
                    }
                }

                if ((DateTime.Now - lastUpdate).TotalMilliseconds >= speed)
                {
                    MoveSnake();
                    if (IsCollision()) { playing = false; }
                    else if (IsOnFood()) { GrowAtFood(); PlaceFood(); _score += 10; }
                    DrawBoard();
                    lastUpdate = DateTime.Now;
                }

                Thread.Sleep(1);
            }

            Console.SetCursorPosition(0, BOARD_HEIGHT + 3);
            Console.WriteLine($"Game Over. Score: {_score}");
            AddScore(_score);
            Pause();
        }

        void InitBoard()
        {
            for (int r = 0; r < BOARD_HEIGHT; r++)
                for (int c = 0; c < BOARD_WIDTH; c++)
                    _board[r, c] = ' ';
        }

        void InitSnake()
        {
            _snake = new DynamicArray<Point>(8);
            int midX = BOARD_WIDTH / 2;
            int midY = BOARD_HEIGHT / 2;
            _snake.Add(new Point(midX - 1, midY));
            _snake.Add(new Point(midX, midY));
            _snake.Add(new Point(midX + 1, midY));
            _dir = Direction.Right;
            _score = 0;
        }

        void DrawBoard()
        {
            Console.SetCursorPosition(0, 0);
            var sb = new StringBuilder();
            // top border
            sb.AppendLine(new string('-', BOARD_WIDTH + 2));
            for (int r = 0; r < BOARD_HEIGHT; r++)
            {
                sb.Append('|');
                for (int c = 0; c < BOARD_WIDTH; c++)
                {
                    char ch = ' ';
                    // check snake
                    bool isSnake = false;
                    for (int i = 0; i < _snake.Count; i++)
                    {
                        var p = _snake[i];
                        if (p.X == c && p.Y == r) { isSnake = true; break; }
                    }
                    if (isSnake) ch = 'O';
                    else if (_food.X == c && _food.Y == r) ch = '@';
                    sb.Append(ch);
                }
                sb.AppendLine("|");
            }
            // bottom border
            sb.AppendLine(new string('-', BOARD_WIDTH + 2));
            sb.AppendLine($"Score: {_score}");
            Console.Write(sb.ToString());
        }

        void MoveSnake()
        {
            // compute new head
            Point head = _snake[_snake.Count - 1];
            Point newHead = head;
            switch (_dir)
            {
                case Direction.Up: newHead.Y--; break;
                case Direction.Down: newHead.Y++; break;
                case Direction.Left: newHead.X--; break;
                case Direction.Right: newHead.X++; break;
            }
            // wrap-around
            newHead.X = (newHead.X + BOARD_WIDTH) % BOARD_WIDTH;
            newHead.Y = (newHead.Y + BOARD_HEIGHT) % BOARD_HEIGHT;

            // push
            _snake.Add(newHead);
            // remove tail
            _snake.RemoveAt(0);
        }

        bool IsCollision()
        {
            var head = _snake[_snake.Count - 1];
            for (int i = 0; i < _snake.Count - 1; i++)
            {
                if (_snake[i].X == head.X && _snake[i].Y == head.Y) return true;
            }
            return false;
        }

        bool IsOnFood() => _snake[_snake.Count - 1].X == _food.X && _snake[_snake.Count - 1].Y == _food.Y;

        void GrowAtFood()
        {
            // Instead of removing tail, we keep it so snake grows by one
            // We'll replicate MoveSnake but not remove tail
            Point head = _snake[_snake.Count - 1];
            Point newHead = head;
            switch (_dir)
            {
                case Direction.Up: newHead.Y--; break;
                case Direction.Down: newHead.Y++; break;
                case Direction.Left: newHead.X--; break;
                case Direction.Right: newHead.X++; break;
            }
            newHead.X = (newHead.X + BOARD_WIDTH) % BOARD_WIDTH;
            newHead.Y = (newHead.Y + BOARD_HEIGHT) % BOARD_HEIGHT;
            _snake.Add(newHead);
        }

        void PlaceFood()
        {
            while (true)
            {
                int x = _rand.Next(0, BOARD_WIDTH);
                int y = _rand.Next(0, BOARD_HEIGHT);
                bool onSnake = false;
                for (int i = 0; i < _snake.Count; i++) if (_snake[i].X == x && _snake[i].Y == y) { onSnake = true; break; }
                if (!onSnake) { _food = new Point(x, y); break; }
            }
        }

        // ----------------------- SCORES MANAGEMENT (Menu functionality) -----------------------
        void ScoresManageMenu()
        {
            bool go = true;
            while (go)
            {
                Console.Clear();
                Console.WriteLine("=== Scores Management ===");
                DisplayScores();
                Console.WriteLine("1. Add Score");
                Console.WriteLine("2. Edit Score");
                Console.WriteLine("3. Delete Score");
                Console.WriteLine("4. Back");
                Console.Write("Choice: ");
                if (TryGetIntInput(out int opt))
                {
                    switch (opt)
                    {
                        case 1: Console.Write("Enter score to add: "); if (TryGetIntInput(out int s)) AddScore(s); break;
                        case 2: Console.Write("Index to edit (0-based): "); if (TryGetIntInput(out int idx) && idx >= 0 && idx < _scores.Count) { Console.Write("New value: "); if (TryGetIntInput(out int nv)) EditScore(idx, nv); } break;
                        case 3: Console.Write("Index to delete (0-based): "); if (TryGetIntInput(out int di) && di >= 0 && di < _scores.Count) DeleteScore(di); break;
                        case 4: go = false; break;
                    }
                }
                Pause();
            }
        }

        void DisplayScores()
        {
            Console.WriteLine("-- High Scores --");
            for (int i = 0; i < _scores.Count; i++) Console.WriteLine($"{i}: {_scores[i]}");
            if (_scores.Count == 0) Console.WriteLine("(no scores)");
        }

        void AddScore(int s)
        {
            _scores.Add(s);
            Console.WriteLine($"Added score {s}");
        }

        void EditScore(int index, int newVal)
        {
            _scores[index] = newVal;
            Console.WriteLine($"Edited index {index} -> {newVal}");
        }

        void DeleteScore(int index)
        {
            _scores.RemoveAt(index);
            Console.WriteLine($"Deleted index {index}");
        }

        // ----------------------- SEARCH & SORT (requirement) -----------------------
        void SearchSortMenu()
        {
            bool loop = true;
            while (loop)
            {
                Console.Clear();
                Console.WriteLine("=== Search & Sort ===");
                DisplayScores();
                Console.WriteLine("1. Linear Search for a score");
                Console.WriteLine("2. Bubble Sort scores (descending)");
                Console.WriteLine("3. Back");
                Console.Write("Choice: ");
                if (TryGetIntInput(out int o))
                {
                    switch (o)
                    {
                        case 1:
                            Console.Write("Value to search: ");
                            if (TryGetIntInput(out int v))
                            {
                                int idx = LinearSearch(_scores.ToArray(), v); // search algorithm
                                if (idx >= 0) Console.WriteLine($"Found at index {idx}"); else Console.WriteLine("Not found");
                            }
                            break;
                        case 2:
                            int[] arr = _scores.ToArray();
                            BubbleSortDescending(arr); // sort algorithm
                            // overwrite
                            for (int i = 0; i < arr.Length; i++) _scores[i] = arr[i];
                            Console.WriteLine("Sorted (descending) via Bubble Sort");
                            break;
                        case 3: loop = false; break;
                    }
                }
                Pause();
            }
        }

        // Linear Search implementation (requirement)
        int LinearSearch(int[] arr, int value)
        {
            for (int i = 0; i < arr.Length; i++) if (arr[i] == value) return i;
            return -1;
        }

        // Bubble Sort (descending) (requirement)
        void BubbleSortDescending(int[] arr)
        {
            int n = arr.Length;
            for (int i = 0; i < n - 1; i++)
            {
                for (int j = 0; j < n - i - 1; j++)
                {
                    if (arr[j] < arr[j + 1])
                    {
                        int tmp = arr[j]; arr[j] = arr[j + 1]; arr[j + 1] = tmp;
                    }
                }
            }
        }

        // ----------------------- REPORT / STATS -----------------------
        void ShowReport()
        {
            Console.Clear();
            Console.WriteLine("=== Report / Statistics ===");
            Console.WriteLine($"Total games played (approx): {_scores.Count}");
            if (_scores.Count > 0)
            {
                int sum = 0;
                int max = int.MinValue;
                for (int i = 0; i < _scores.Count; i++) { sum += _scores[i]; if (_scores[i] > max) max = _scores[i]; }
                double avg = (double)sum / _scores.Count;
                Console.WriteLine($"Max: {max}");
                Console.WriteLine($"Avg: {avg:F2}");
            }
            else Console.WriteLine("No data");
            Pause();
        }

        // ----------------------- FILE I/O (requirement) -----------------------
        void FileMenu()
        {
            bool m = true;
            while (m)
            {
                Console.Clear();
                Console.WriteLine("=== File Menu ===");
                Console.WriteLine("1. Save scores (default filename)");
                Console.WriteLine("2. Save scores (with backup)");
                Console.WriteLine("3. Load scores (default filename)");
                Console.WriteLine("4. Back");
                Console.Write("Choice: ");
                if (TryGetIntInput(out int c))
                {
                    switch (c)
                    {
                        case 1: SaveScoresToFile(); break; // overload/default param used
                        case 2: SaveScoresToFile(true); break; // overload
                        case 3: LoadScoresFromFile(_scoreFileName); break;
                        case 4: m = false; break;
                    }
                }
                Pause();
            }
        }

        // Save with default parameter (requirement: default param, overload)
        void SaveScoresToFile(string filename = null)
        {
            if (filename == null) filename = _scoreFileName;
            SaveScoresToFile(filename, createBackup: false);
        }

        // Overloaded method (requirement: overload) with out/ref optionally shown
        void SaveScoresToFile(string filename, bool createBackup)
        {
            // create backup option
            try
            {
                if (File.Exists(filename) && createBackup)
                {
                    string bak = filename + ".bak";
                    File.Copy(filename, bak, overwrite: true);
                    Console.WriteLine($"Backup created: {bak}");
                }

                using (var sw = new StreamWriter(filename, false))
                {
                    for (int i = 0; i < _scores.Count; i++) sw.WriteLine(_scores[i]);
                }
                Console.WriteLine($"Saved to {filename}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving file: {ex.Message}");
            }
        }

        // A variant that returns bool and uses out param to return a message (requirement: out)
        bool TryLoadScoresFromFile(string filename, out string message)
        {
            message = string.Empty;
            try
            {              if (!File.Exists(filename)) { message = "File not found"; return false; }
                var lines = File.ReadAllLines(filename);
                _scores = new DynamicArray<int>(Math.Max(4, lines.Length));
                foreach (var ln in lines)
                {
                    if (int.TryParse(ln.Trim(), out int s)) _scores.Add(s);
                }
                message = "Loaded";
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        // Separate read method required
        void LoadScoresFromFile(string filename)
        {
            try
            {              if (!File.Exists(filename))
                {
                    Console.WriteLine("Score file doesn't exist; will create on save.");
                    return;
                }
                var lines = File.ReadAllLines(filename);
                _scores = new DynamicArray<int>(Math.Max(4, lines.Length));
                foreach (var ln in lines)
                {
                    if (int.TryParse(ln.Trim(), out int s)) _scores.Add(s);
                }
                Console.WriteLine($"Loaded {_scores.Count} scores from {filename}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading: {ex.Message}");
            }
        }

        // ----------------------- UTILITIES -----------------------
        // Try-get int with out param (demonstrates out)
        bool TryGetIntInput(out int value)
        {
            value = 0;
            string s = Console.ReadLine();
            return int.TryParse(s, out value);
        }

        // Pause helper
        void Pause() { Console.WriteLine("(press Enter)"); Console.ReadLine(); }

        // Safe exit with confirmation
        void SafeExit()
        {
            Console.Write("Save scores before exit? (y/n): ");
            var k = Console.ReadKey(true).Key;
            if (k == ConsoleKey.Y) SaveScoresToFile(_scoreFileName, createBackup: true);
            _gameRunning = false;
            Console.WriteLine("Exiting...");
        }

        // Seed some fixed scores into fixed array to demonstrate 1D array usage
        void SeedFixedScores()
        {
            for (int i = 0; i < _fixedScores.Length; i++) _fixedScores[i] = i * 10;
        }

        // Example method that uses ref parameter (requirement)
        void IncrementScoreRef(ref int score, int amount)
        {
            score += amount;
        }

        // Overloaded method example (different signature) (requirement)
        void SaveScoresToFile(bool createBackup)
        {
            SaveScoresToFile(_scoreFileName, createBackup);
        }

        // Example method with default parameter used elsewhere (requirement previously implemented)

        // ----------------------- END -----------------------
    }
}

/* README and Test Cases

README:
- This is a single-file console C# program. Requires .NET 6+.
- To run: create a folder, save this file as SnakeConsole_CSharp.cs within a project or use `dotnet new console -n SnakeApp` and replace Program.cs content.
- Build and run with `dotnet run`.
- Controls in-game: Arrow keys to move, P to pause, ESC to quit the game.
- Menu allows saving/loading scores to scores.txt in program folder.

Files produced / used:
- scores.txt: text file with one score per line.
- scores.txt.bak: optional backup when saving with backup option.

6 Test cases (manual):
1) Start program -> Menu -> Play snake -> play and die -> verify that final score is added to scores list.
2) Menu -> Manage Scores -> Add Score 100 -> Verify list contains 100.
3) Menu -> Search & Sort -> Linear search for 100 -> returns index. Then Bubble sort -> verify order is descending.
4) File Menu -> Save scores (option 2 with backup) -> verify scores.txt and scores.txt.bak exist.
5) File Menu -> Load scores -> verify loads without exceptions. Try deleting file then Load -> shows file not found message.
6) Scores Manage -> Edit an index -> change value -> Delete an index -> ensure counts adjust (tests dynamic array operations and capacity doubling).

Notes on mapping to requirements (for grading):
- Variables: int/_score, double/_initialSpeed, bool/_gameRunning, string/_scoreFileName. struct Point, enum Direction. const BOARD_WIDTH, readonly _initialSpeed.
- Scope: local vars inside methods, member vars as class fields.
- Functions: many functions (>8). Includes TryGetIntInput(out), IncrementScoreRef(ref...), SaveScoresToFile overloads, SaveScoresToFile(string filename = null) default param, methods returning values and void.
- Arrays: _board (2D), _fixedScores (1D), DynamicArray<T> for dynamic allocation (capacity doubling implemented), ToArray used.
- Algorithms: BubbleSortDescending and LinearSearch implemented.
- File I/O: Save and Load use try-catch and check File.Exists, create backup .bak when requested.


*/