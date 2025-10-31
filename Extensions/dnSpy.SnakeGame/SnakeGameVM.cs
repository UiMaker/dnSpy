using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using dnSpy.Contracts.MVVM;

namespace dnSpy.SnakeGame {
	enum Direction {
		Up,
		Down,
		Left,
		Right
	}

	struct Position {
		public int X { get; set; }
		public int Y { get; set; }

		public Position(int x, int y) {
			X = x;
			Y = y;
		}

		public override bool Equals(object obj) {
			if (obj is Position other)
				return X == other.X && Y == other.Y;
			return false;
		}

		public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode();
	}

	sealed class SnakeGameVM : ViewModelBase {
		const int GridSize = 20;
		const int CellSize = 20;
		const int InitialSpeed = 150;

		readonly Canvas canvas;
		readonly DispatcherTimer gameTimer;
		readonly List<Position> snake;
		readonly Random random;

		Direction currentDirection;
		Direction nextDirection;
		Position food;
		bool isGameRunning;

		public int Score {
			get => score;
			set {
				if (score != value) {
					score = value;
					OnPropertyChanged(nameof(Score));
					if (score > HighScore) {
						HighScore = score;
					}
				}
			}
		}
		int score;

		public int HighScore {
			get => highScore;
			set {
				if (highScore != value) {
					highScore = value;
					OnPropertyChanged(nameof(HighScore));
				}
			}
		}
		int highScore;

		public bool IsGameOver {
			get => isGameOver;
			set {
				if (isGameOver != value) {
					isGameOver = value;
					OnPropertyChanged(nameof(IsGameOver));
				}
			}
		}
		bool isGameOver;

		public string GameOverText {
			get => gameOverText;
			set {
				if (gameOverText != value) {
					gameOverText = value;
					OnPropertyChanged(nameof(GameOverText));
				}
			}
		}
		string gameOverText;

		public bool IsEnabled { get; set; }
		public bool IsVisible { get; set; }

		public SnakeGameVM(Canvas canvas) {
			this.canvas = canvas;
			snake = new List<Position>();
			random = new Random();
			gameTimer = new DispatcherTimer();
			gameTimer.Tick += GameTimer_Tick;

			canvas.SizeChanged += Canvas_SizeChanged;
			canvas.Focusable = true;
			canvas.PreviewKeyDown += Canvas_KeyDown;

			InitializeGame();
		}

		void Canvas_SizeChanged(object sender, SizeChangedEventArgs e) {
			if (isGameRunning)
				DrawGame();
		}

		void Canvas_KeyDown(object sender, KeyEventArgs e) {
			if (!isGameRunning && e.Key == Key.Space) {
				StartNewGame();
				e.Handled = true;
				return;
			}

			if (!isGameRunning)
				return;

			switch (e.Key) {
			case Key.Up:
			case Key.W:
				if (currentDirection != Direction.Down)
					nextDirection = Direction.Up;
				break;
			case Key.Down:
			case Key.S:
				if (currentDirection != Direction.Up)
					nextDirection = Direction.Down;
				break;
			case Key.Left:
			case Key.A:
				if (currentDirection != Direction.Right)
					nextDirection = Direction.Left;
				break;
			case Key.Right:
			case Key.D:
				if (currentDirection != Direction.Left)
					nextDirection = Direction.Right;
				break;
			case Key.Space:
				if (isGameRunning)
					PauseGame();
				else
					ResumeGame();
				break;
			}
			e.Handled = true;
		}

		void InitializeGame() {
			Score = 0;
			IsGameOver = false;
			GameOverText = string.Empty;
			isGameRunning = false;

			snake.Clear();
			snake.Add(new Position(GridSize / 2, GridSize / 2));
			snake.Add(new Position(GridSize / 2 - 1, GridSize / 2));
			snake.Add(new Position(GridSize / 2 - 2, GridSize / 2));

			currentDirection = Direction.Right;
			nextDirection = Direction.Right;

			SpawnFood();
			DrawGame();

			GameOverText = "Press SPACE to start";
			IsGameOver = true;
		}

		void StartNewGame() {
			IsGameOver = false;
			GameOverText = string.Empty;
			isGameRunning = true;
			gameTimer.Interval = TimeSpan.FromMilliseconds(InitialSpeed);
			gameTimer.Start();
			canvas.Focus();
		}

		void PauseGame() {
			if (isGameRunning) {
				gameTimer.Stop();
				isGameRunning = false;
				GameOverText = "PAUSED - Press SPACE to resume";
				IsGameOver = true;
			}
		}

		void ResumeGame() {
			if (!isGameRunning && score > 0) {
				IsGameOver = false;
				GameOverText = string.Empty;
				isGameRunning = true;
				gameTimer.Start();
				canvas.Focus();
			}
		}

		void GameTimer_Tick(object sender, EventArgs e) {
			if (!isGameRunning)
				return;

			currentDirection = nextDirection;
			MoveSnake();
			CheckCollisions();
			DrawGame();
		}

		void MoveSnake() {
			var head = snake[0];
			Position newHead = head;

			switch (currentDirection) {
			case Direction.Up:
				newHead = new Position(head.X, head.Y - 1);
				break;
			case Direction.Down:
				newHead = new Position(head.X, head.Y + 1);
				break;
			case Direction.Left:
				newHead = new Position(head.X - 1, head.Y);
				break;
			case Direction.Right:
				newHead = new Position(head.X + 1, head.Y);
				break;
			}

			snake.Insert(0, newHead);

			if (newHead.Equals(food)) {
				Score += 10;
				SpawnFood();
				
				var currentInterval = gameTimer.Interval.TotalMilliseconds;
				if (currentInterval > 50) {
					gameTimer.Interval = TimeSpan.FromMilliseconds(currentInterval - 2);
				}
			}
			else {
				snake.RemoveAt(snake.Count - 1);
			}
		}

		void CheckCollisions() {
			var head = snake[0];

			if (head.X < 0 || head.X >= GridSize || head.Y < 0 || head.Y >= GridSize) {
				GameOver();
				return;
			}

			for (int i = 1; i < snake.Count; i++) {
				if (head.Equals(snake[i])) {
					GameOver();
					return;
				}
			}
		}

		void GameOver() {
			gameTimer.Stop();
			isGameRunning = false;
			IsGameOver = true;
			GameOverText = $"Game Over! Score: {Score}\nPress SPACE to restart";
		}

		void SpawnFood() {
			do {
				food = new Position(random.Next(0, GridSize), random.Next(0, GridSize));
			} while (snake.Contains(food));
		}

		void DrawGame() {
			canvas.Children.Clear();

			double actualCellWidth = canvas.ActualWidth / GridSize;
			double actualCellHeight = canvas.ActualHeight / GridSize;
			double cellSize = Math.Min(actualCellWidth, actualCellHeight);

			if (cellSize <= 0)
				cellSize = CellSize;

			foreach (var segment in snake) {
				var rect = new Rectangle {
					Width = cellSize - 2,
					Height = cellSize - 2,
					Fill = segment.Equals(snake[0]) ? Brushes.LimeGreen : Brushes.Green,
					Stroke = Brushes.DarkGreen,
					StrokeThickness = 1
				};
				Canvas.SetLeft(rect, segment.X * cellSize + 1);
				Canvas.SetTop(rect, segment.Y * cellSize + 1);
				canvas.Children.Add(rect);
			}

			var foodRect = new Ellipse {
				Width = cellSize - 2,
				Height = cellSize - 2,
				Fill = Brushes.Red,
				Stroke = Brushes.DarkRed,
				StrokeThickness = 1
			};
			Canvas.SetLeft(foodRect, food.X * cellSize + 1);
			Canvas.SetTop(foodRect, food.Y * cellSize + 1);
			canvas.Children.Add(foodRect);
		}

		public void Stop() {
			gameTimer?.Stop();
			isGameRunning = false;
		}

		public void Start() {
			canvas.Focus();
		}
	}
}
