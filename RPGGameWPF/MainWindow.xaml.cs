using RPGGameWPF.Models;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RPGGameWPF
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window
	{
		private Random rnd = new Random();
		private GameState state;
		private Border[,] cells;
		private TextBlock[,] cellText;
		private int MapW = 20;
		private int MapH = 12;
		private bool inGame;
		private DispatcherTimer tickTimer;

		public MainWindow()
		{
			InitializeComponent();
		}

		private void NewGame_Click(object sender, RoutedEventArgs e)
		{
			inGame = false;
			MenuPanel.Visibility = Visibility.Collapsed;
			ClassPanel.Visibility = Visibility.Visible;
			GamePanel.Visibility = Visibility.Collapsed;
        }

		private void Load_Click(object sender, RoutedEventArgs e)
		{
			//fájlból való betöltés
		}

		private void Exit_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}

		private void Warrior_Click(object sender, RoutedEventArgs e)
		{
			StartNewGame(HeroClass.Warrior);
		}

		private void Mage_Click(object sender, RoutedEventArgs e)
		{
			StartNewGame(HeroClass.Mage);
		}

		private void Archer_Click(object sender, RoutedEventArgs e)
		{
			StartNewGame(HeroClass.Archer);
		}

		private void StartNewGame(HeroClass cls)
		{
			int seed = rnd.Next(1, int.MaxValue);
			var map = new Map(MapW, MapH);
			map.GenerateRandom(seed);

			var hero = new Hero(cls, new Position(1, 1));
			state = new GameState(map, hero);

			SpawnEnemies(state, seed);
			SpawnChestsAndDrops(state, seed);
			BuildMapVisual();
			ShowGame();
			StartTimer();
			RenderAll();
		}

		private void BuildMapVisual()
		{
			if (state == null) return;

			MapGrid.Rows = state.Map.Height;
			MapGrid.Columns = state.Map.Width;

			MapGrid.Children.Clear();

			cells = new Border[state.Map.Width, state.Map.Height];
			cellText = new TextBlock[state.Map.Width, state.Map.Height];

            for (int y = 0; y < state.Map.Height; y++)
            {
                for (int x = 0; x < state.Map.Width; x++)
                {
                    var txt = new TextBlock
					{
						Text = "", //kezdetben üres
						FontSize = 20,
						HorizontalAlignment = HorizontalAlignment.Center,
						VerticalAlignment = VerticalAlignment.Center,
					};

					var border = new Border
					{
						BorderBrush = Brushes.Gray,
						BorderThickness = new Thickness(0.5),
						Child = txt,
						CornerRadius = new CornerRadius(4),
						Margin = new Thickness(1)
					};

					cells[x, y] = border;
					cellText[x, y] = txt;

					MapGrid.Children.Add(border);
                }
            }
        }
		
		private void StartTimer()
		{
			StopTimer();
			tickTimer = new DispatcherTimer();
			tickTimer.Interval = TimeSpan.FromMilliseconds(320);
			tickTimer.Tick += TickTimer_Tick;
			tickTimer.Start();
		}

		private void StopTimer()
		{
			if (tickTimer == null) return;
			tickTimer.Stop();
			tickTimer.Tick -= TickTimer_Tick;
			tickTimer = null;
		}

		private void TickTimer_Tick(object? sender, EventArgs e)
		{
			if (!inGame) return;
			if (state == null) return;
			if (state.IsGameOver) return;

			EnemyStep();
			RenderAll();
		}

		private void RenderAll()
		{
			if (state == null) return;

			if (cells == null || cellText == null) return;

            //végigmegyünk a teljes térképen és kirajzoljuk az alap csempéket
            for (int y = 0; y < state.Map.Height; y++)
            {
				//falak, kijárat, padló
                for (int x = 0; x < state.Map.Width; x++)
                {
					var tile = state.Map.Tiles[x, y].Type;
					cells[x, y].Background = tile switch
					{
						TileType.Wall => Brushes.DarkSlateGray, //fal
						TileType.Exit => Brushes.DarkSeaGreen, //kijárat
						_ => Brushes.Beige //sima padló
					};
					cellText[x, y].Text = "";
                }
			}

			//láda
			for (int i = 0; i < state.Chests.Count; i++)
			{
				var chest = state.Chests[i];

				if (!chest.Opened)
					cellText[chest.Pos.X, chest.Pos.Y].Text = "📦";

			}

			for (int i = 0; i < state.GroundDrops.Count; i++)
			{
				var d = state.GroundDrops[i];

				string icon = d.Item.Type switch
				{ 
					ItemType.Potion => "🍷",
					ItemType.Weapon => "⚔",
					ItemType.Armor => "🛡",
					_ => "?"
				};

				cellText[d.Pos.X, d.Pos.Y].Text = icon;
			}

			//enemy
			for (int i = 0; i < state.Enemies.Count; i++)
			{
				var en = state.Enemies[i];

				//ha már halott, nem rajzoljuk ki
				if (!en.IsAlive) continue;

				//típus alapján más más emojit jelenítünk meg
				cellText[en.Pos.X, en.Pos.Y].Text =
					en.Type == EnemyType.Goblin ? "👽" : "💀";
			}

			//karakter
			cellText[state.Player.Pos.X, state.Player.Pos.Y].Text = "🤓";

			//Életerő sáv frissítése
			HpBar.Maximum = state.Player.MaxHp;
			HpBar.Value = state.Player.Hp;

			//játékos neve
			HudTitle.Text = $"{state.Player.Name}";

			//statisztikák kiírása
			HudStats.Text =
				$"HP: {state.Player.Hp}/{state.Player.MaxHp}\n" +
				$"ATK: {state.Player.AttackTotal}\n" +
				$"DEF: {state.Player.DefenseTotal}\n" +
				$"Gold: {state.Gold}";

			//Aktív küldetés állapota
			QuestText.Text =
				$"Quest: {state.ActiveQuest.Title}\n" +
				$"Állás: {state.ActiveQuest.CurrentKills} / {state.ActiveQuest.TargetKills}";


		}
		private void SpawnChestsAndDrops(GameState st, int seed)
		{
			var r = new Random(seed + 999);

			int chestCount = 4;
            for (int i = 0; i < chestCount; i++)
            {
				Position p;
				do
				{
					p = new Position(r.Next(1, st.Map.Width - 1), r.Next(1, st.Map.Height - 1));
				} while (!st.Map.IsWalkable(p) || (p.X == 1 && p.Y == 1) || p.X == st.Map.ExitPos.X &
																		   p.Y == st.Map.ExitPos.Y
																		   || st.GetEnemyAt(p) != null);
				st.Chests.Add(new Chest(p));
			}
			int potions = 3;
            for (int i = 0; i < potions; i++)
            {
				Position p;
				do
				{
					p = new Position(r.Next(1, st.Map.Width - 1), r.Next(1, st.Map.Height - 1));
				} while (!st.Map.IsWalkable(p) || (p.X == 1 && p.Y == 1) || st.GetEnemyAt(p) != null || st.GetChestAt(p) != null );
				//még kell, hogy a ládára ne spawnoljon és enemyre se
				st.GroundDrops.Add(new GroundDrop(p, new PotionItem("Potion", ItemRarity.Common, 10)));
			}
        }
		private void SpawnEnemies(GameState st, int seed)
		{
			var r = new Random(seed + 123);
			int count = 3;

			for (int i = 0; i< count; i++)
			{
				EnemyType type = (r.NextDouble() < 0.65) ? EnemyType.Goblin : EnemyType.Skeleton;

				Position p;
				do
				{
					p = new Position(r.Next(1, st.Map.Width - 1), r.Next(1, st.Map.Height - 1));
				} while (!st.Map.IsWalkable(p) || (p.X == 1 && p.Y == 1) || p.X == st.Map.ExitPos.X &
																		   p.Y == st.Map.ExitPos.Y);
				st.Enemies.Add(new Enemy(type, p));
			}
		}

		private void EnemyStep()
		{
			if (state == null) return;

            for (int i = 0; i < state.Enemies.Count; i++)
            {
				var en = state.Enemies[i];
				if (!en.IsAlive) continue;

				var next = en.DecideNextStep(state.Map, state.Player.Pos);

				//ha az enemy oda ér hozzánk, akkor támadjon
				if(next.X == state.Player.Pos.X && next.Y == state.Player.Pos.Y)
				{
					EnemeyAttacksPlayer(en);
					continue;
				}

				if (state.GetEnemyAt(next) != null) continue;
				if (next.X == state.Map.ExitPos.X && next.Y == state.Map.ExitPos.Y)
				{
					en.Pos = next;
					continue;
				}
				en.Pos = next;
            }
        }

		private void EnemeyAttacksPlayer(Enemy enemy)
		{
			if (state == null) return;
			bool crit;
			int dmg = CombatSystem.DealDemage(enemy.BaseAttack, state.Player.DefenseTotal, rnd, out crit);
			state.Player.Hp = Math.Max(0, state.Player.Hp - dmg);
			
		}

		private void Window_KeyDown(object sender, KeyEventArgs e)
		{
			if (!inGame) return;
			if (state == null) return;
			if (state.IsGameOver) return;

			if (e.Key == Key.I)
			{
				//Inventory megjelenítés
				return;
			}

			if (e.Key == Key.S)
			{
				//SaveGame()
				return;
			}

			Direction? dir = e.Key switch
			{
				Key.Up => Direction.Up,
				Key.Down => Direction.Down,
				Key.Left => Direction.Left,
				Key.Right => Direction.Right,
				_ => null
			};

			if (dir == null) return;

			PlayerMove(dir.Value);
			RenderAll();
		}

		private void PlayerMove(Direction dir)
		{
			if (state == null) return;

			var (dx, dy) = dir switch
			{
				Direction.Up => (0, -1),
				Direction.Down => (0, 1),
				Direction.Left => (-1, 0),
				_ => (1,0)
			};

			var next = state.Player.Pos.Add(dx, dy);

			if (!state.Map.IsWalkable(next))
			{
				return;
			}

			var enemy = state.GetEnemyAt(next);
			if(enemy != null)
			{
				PlayerAttacksEnemy(enemy);
				if (enemy.IsAlive)
				{
					//enemy támad
				}
				return;
			}
			//drop felvétel
			var drop = state.GetDropAt(next);
			if (drop != null)
			{
				PicupDrop(drop);
			}

			if(next.X == state.Map.ExitPos.X && next.Y == state.Map.ExitPos.Y)
			{
				TryExit();
			}

			state.Player.Pos = next;
		}

		private void TryExit()
		{
			if(state == null) return;

			if (state.ActiveQuest.IsComplete)
			{
				GameOver(true);
				return;
			}

		}

		private void GameOver(bool win)
		{
			if (state == null) return;
			state.IsGameOver = true;
			state.IsWin = win;
			StopTimer();
			string msg = win ? "Gratulálok, győztél!" : "Sajnálom, vesztettél! Hp:0";
			RenderAll();
			MessageBox.Show(msg);
		}

		private void DropFromEnemy(Enemy enemy)
		{
			if (enemy == null) return;
			
			double roll = rnd.NextDouble();
			if(roll < 0.35)
			{
				var option = new PotionItem("Potion", ItemRarity.Common, 2);
				state.GroundDrops.Add(new GroundDrop(enemy.Pos, option));
				return;
			}

			if (roll < 0.6)
			{
				var weapon = new WeaponItem("Tőr", ItemRarity.Common, 2);
				state.GroundDrops.Add(new GroundDrop(enemy.Pos, weapon));
				return;
			}
			if(roll < 0.75)
			{
				var armor = new ArmorItem("Bőr páncél", ItemRarity.Common, 2);
				state.GroundDrops.Add(new GroundDrop(enemy.Pos, armor));
				return;
			}
		}

		private void PlayerAttacksEnemy(Enemy enemy)
		{
			if (state == null) return;

			bool crit;
			int demage = CombatSystem.DealDemage(state.Player.AttackTotal, enemy.BaseDefense, rnd, out crit);
			enemy.Hp = Math.Max(0, enemy.Hp - demage);

			if(!enemy.IsAlive)
			{
				state.ActiveQuest.AddKill();
				DropFromEnemy(enemy);
			}
		}

		private void PicupDrop(GroundDrop drop)
		{
			if (state == null) return;
			state.Player.Inventory.AddItem(drop.Item);
			state.GroundDrops.Remove(drop);
		}


		private void BackToMenu_Click(object sender, RoutedEventArgs e)
		{
			inGame = false;
			MenuPanel.Visibility = Visibility.Visible;
			ClassPanel.Visibility = Visibility.Collapsed;
			GamePanel.Visibility = Visibility.Collapsed;
		}

		private void ShowGame()
		{
			inGame = true;
			MenuPanel.Visibility = Visibility.Collapsed;
			ClassPanel.Visibility = Visibility.Collapsed;
			GamePanel.Visibility = Visibility.Visible;
		}

		
		private void Inventory_Click(object sender, RoutedEventArgs e)
		{
			OpenInventory();
		}

		private void OpenInventory()
		{
			if (state == null) return;
			var window = new InventoryWindow(state.Player, onChanged: RenderAll, onDropToGround: it =>
			{
				state.GroundDrops.Add(new GroundDrop(state.Player.Pos, it));
			});
			window.Owner = this;
			window.Show();
			RenderAll();

		}

	}
}