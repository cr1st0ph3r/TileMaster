using Myra.Graphics2D.UI;
using System;

namespace TileMaster.UI
{
    partial class DebugWindow : Window
    {
        private void BuildUI()
        {
            Title = "Debug Info";
            Left = 395;
            Top = 210;

            //FPS
            var label2 = new Label();
            label2.Text = "FPS";

            var spinButton1 = SPFramesPerSecond;
            spinButton1.Value = 5;
            spinButton1.Width = 60;
            Grid.SetColumn(spinButton1, 1);

            //Player X
            var label3 = new Label();
            label3.Text = "Player X";
            Grid.SetRow(label3, 1);

            var spinButton2 = SPPlayerPositionX;
            spinButton2.Value = 5;
            spinButton2.Width = 60;
            Grid.SetColumn(spinButton2, 1);
            Grid.SetRow(spinButton2, 1);

            //Player Y
            var label4 = new Label();
            label4.Text = "Player Y";
            Grid.SetRow(label4, 2);

            var spinButton3 = SPPlayerPositionY;

            spinButton3.Value = 5;
            spinButton3.Width = 60;
            Grid.SetColumn(spinButton3, 1);
            Grid.SetRow(spinButton3, 2);

            //show chunk boundaries
            var showChunkBoundaries = new CheckButton
            { Content = new Label { Text = "Show Chunk Boundaries" } };
            Grid.SetColumn(showChunkBoundaries, 3);
            Grid.SetRow(showChunkBoundaries, 1);
            showChunkBoundaries.IsCheckedChanged += (s, a) =>
            {
                if (showChunkBoundaries.IsChecked)
                {
                    Global.MarkTilesOnTheEdge = true;
                }
                else
                {
                    Global.MarkTilesOnTheEdge = false;
                }
            };

            //button to perform action
            var rndActBtn = new Button();
            rndActBtn.Content = new Label { Text = "Perform Action" };
            Grid.SetRow(rndActBtn, 4);
            rndActBtn.Click += (s, a) => SetValue();




            var grid1 = new Grid();
            grid1.ColumnSpacing = 8;
            grid1.RowSpacing = 8;
            grid1.DefaultColumnProportion = new Proportion
            {
                Type = Myra.Graphics2D.UI.ProportionType.Auto,
            };
            grid1.DefaultRowProportion = new Proportion
            {
                Type = Myra.Graphics2D.UI.ProportionType.Auto,
            };

            // Row 0: FPS
            grid1.Widgets.Add(label2);
            grid1.Widgets.Add(spinButton1);

            // Row 1: Player X & Chunk Boundaries
            grid1.Widgets.Add(label3);
            grid1.Widgets.Add(spinButton2);
            grid1.Widgets.Add(showChunkBoundaries);

            // Row 2: Player Y
            grid1.Widgets.Add(label4);
            grid1.Widgets.Add(spinButton3);

            // Adding new debug labels
            int row = 3;
            void AddDebugLabel(string title, Label lbl) {
                var titleLbl = new Label { Text = title };
                Grid.SetRow(titleLbl, row);
                Grid.SetRow(lbl, row);
                Grid.SetColumn(lbl, 1);
                grid1.Widgets.Add(titleLbl);
                grid1.Widgets.Add(lbl);
                row++;
            }

            AddDebugLabel("Camera:", LblCameraPosition);
            AddDebugLabel("Map:", LblMapSize);
            AddDebugLabel("Player Grid:", LblPlayerGrid);
            AddDebugLabel("Cursor Grid:", LblCursorGrid);
            AddDebugLabel("Is Moving:", LblIsMoving);
            AddDebugLabel("Velocity:", LblPlayerVelocity);
            AddDebugLabel("Inside Block:", LblPlayerInsideBlock);
            AddDebugLabel("Layer:", LblPlayerLayer);
            AddDebugLabel("Biome:", LblPlayerBiome);
            AddDebugLabel("Stepping On:", LblPlayerSteppingOn);
            AddDebugLabel("On Chunk:", LblPlayerOnChunk);
            AddDebugLabel("Solid Ground:", LblPlayerOnSolidGround);
            AddDebugLabel("Mouse Chunk:", LblMouseOnChunk);
            AddDebugLabel("Mouse Pos:", LblMousePos);
            AddDebugLabel("Mouse Block:", LblMouseBlockIn);

            // Next to the others, because the window is already as tall as a small screen
            var timingHeader = new Label { Text = $"Slowest in {Helper.FrameTimings.Seconds} s" };
            Grid.SetRow(timingHeader, 3);
            Grid.SetColumn(timingHeader, 3);
            grid1.Widgets.Add(timingHeader);
            for (int i = 0; i < _timingLabels.Length; i++)
            {
                Grid.SetRow(_timingLabels[i], 4 + i);
                Grid.SetColumn(_timingLabels[i], 3);
                grid1.Widgets.Add(_timingLabels[i]);
            }

            // Enemies, for stress tests
            UpdateEnemyCount(0);
            _forceEnemiesCheck.Content = _forceEnemiesLabel;
            _forceEnemiesCheck.IsCheckedChanged += (s, a) => ApplyForcedEnemies();
            _forceEnemiesSlider.ValueChanged += (s, a) => ApplyForcedEnemies();
            ApplyForcedEnemies();
            int enemyRow = 5 + _timingLabels.Length;
            foreach (var widget in new Widget[] { _enemyCountLabel, _forceEnemiesCheck, _forceEnemiesSlider })
            {
                Grid.SetRow(widget, enemyRow++);
                Grid.SetColumn(widget, 3);
                grid1.Widgets.Add(widget);
            }

            // Tile Info Section
            var tileHeader = new Label { Text = "--- Tile Info ---", HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetRow(tileHeader, row);
            Grid.SetColumnSpan(tileHeader, 2);
            grid1.Widgets.Add(tileHeader);
            row++;

            AddDebugLabel("Tile ID:", LblTileId);
            AddDebugLabel("Name:", LblTileName);
            AddDebugLabel("Local ID:", LblTileLocalId);
            AddDebugLabel("Global ID:", LblTileGlobalId);
            AddDebugLabel("Chunk ID:", LblTileChunkId);
            AddDebugLabel("Is Edge:", LblTileIsEdge);
            AddDebugLabel("Is Solid:", LblTileIsSolid);
            AddDebugLabel("textureId:", lblTextureId);

            Grid.SetRow(rndActBtn, row);
            grid1.Widgets.Add(rndActBtn);

            var itemsButton = new Button { Content = new Label { Text = "Item List (I)" } };
            itemsButton.Click += (s, a) => ItemsClicked?.Invoke();
            // At the top, because small screens cut off the bottom of the window
            Grid.SetRow(itemsButton, 2);
            Grid.SetColumn(itemsButton, 3);
            grid1.Widgets.Add(itemsButton);

            var verticalStackPanel1 = new VerticalStackPanel();
            verticalStackPanel1.Spacing = 8;
            verticalStackPanel1.Widgets.Add(grid1);
            Content = verticalStackPanel1;
        }

        public void SetValue()
        {
            _game.GenericAction();
        }

    }
}
