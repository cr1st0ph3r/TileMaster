using Myra.Graphics2D.UI;
using System;
using TileMaster.Helper;

namespace TileMaster.UI
{
	public partial class DebugWindow
	{
        public SpinButton SPFramesPerSecond = new SpinButton();
        public SpinButton SPPlayerPositionX = new SpinButton();
        public SpinButton SPPlayerPositionY = new SpinButton();

        public Label LblCameraPosition = new Label();
        public Label LblMapSize = new Label();
        public Label LblPlayerGrid = new Label();
        public Label LblCursorGrid = new Label();
        public Label LblIsMoving = new Label();
        public Label LblPlayerVelocity = new Label();
        public Label LblPlayerInsideBlock = new Label();
        public Label LblPlayerLayer = new Label();
        public Label LblPlayerBiome = new Label();
        public Label LblPlayerSteppingOn = new Label();
        public Label LblPlayerOnChunk = new Label();
        public Label LblPlayerOnSolidGround = new Label();
        public Label LblMouseOnChunk = new Label();
        public Label LblMousePos = new Label();
        public Label LblMouseBlockIn = new Label();

        public Label LblTileId = new Label();
        public Label LblTileName = new Label();
        public Label LblTileLocalId = new Label();
        public Label LblTileGlobalId = new Label();
        public Label LblTileChunkId = new Label();
        public Label LblTileIsEdge = new Label();
        public Label LblTileIsSolid = new Label();
        public Label lblTextureId = new Label();

        /// <summary>One for each <see cref="TimedPart"/>, in the same order.</summary>
        private readonly Label[] _timingLabels = Array.ConvertAll(Enum.GetValues<TimedPart>(), _ => new Label());

        private const int MaxForcedEnemies = 500;
        private const int ForcedEnemiesStep = 10;

        private readonly Label _enemyCountLabel = new Label();
        private readonly CheckButton _forceEnemiesCheck = new CheckButton();
        private readonly Label _forceEnemiesLabel = new Label();
        private readonly HorizontalSlider _forceEnemiesSlider = new HorizontalSlider { Minimum = 0, Maximum = MaxForcedEnemies, Value = 100, HorizontalAlignment = HorizontalAlignment.Stretch };

        private readonly Game _game;

        /// <summary>Raised by the button for the <see cref="ItemBrowserWindow"/>.</summary>
        public event Action ItemsClicked;

        public DebugWindow(Game game)
		{
			_game = game;
			BuildUI();			
		}

        public void UpdateTimings(FrameTimings timings)
        {
            for (int i = 0; i < _timingLabels.Length; i++)
            {
                var part = (TimedPart)i;
                _timingLabels[i].Text = $"{GetTitle(part)}: {timings.GetSlowest(part):0.0} ms";
            }
        }

        public void UpdateEnemyCount(int count)
        {
            _enemyCountLabel.Text = $"Enemies alive: {count}";
        }

        /// <summary>The slider only counts while the check is on. Without it enemies appear as usual.</summary>
        private void ApplyForcedEnemies()
        {
            int count = (int)Math.Round(_forceEnemiesSlider.Value / ForcedEnemiesStep) * ForcedEnemiesStep;
            _forceEnemiesLabel.Text = $"Force enemies: {count}";
            _game.ForcedEnemyCount = _forceEnemiesCheck.IsChecked ? count : null;
        }

        private static string GetTitle(TimedPart part) => part switch
        {
            TimedPart.LoadChunks => "Load chunks",
            TimedPart.UnloadChunks => "Unload chunks",
            TimedPart.Light => "Light (thread)",
            TimedPart.GarbageCollection => "GC pause",
            _ => part.ToString()
        };

        public void UpdateDebugInfo(
            string cameraPos, string mapSize, string playerGrid, string cursorGrid,
            string isMoving, string velocity, string insideBlock, string layer, string biome,
            string steppingOn, string onChunk, string solidGround, string mouseChunk,
            string mousePos, string mouseBlock,
            TileMaster.Entity.Tiles.Tile block)
        {
            LblCameraPosition.Text = cameraPos;
            LblMapSize.Text = mapSize;
            LblPlayerGrid.Text = playerGrid;
            LblCursorGrid.Text = cursorGrid;
            LblIsMoving.Text = isMoving;
            LblPlayerVelocity.Text = velocity;
            LblPlayerInsideBlock.Text = insideBlock;
            LblPlayerLayer.Text = layer;
            LblPlayerBiome.Text = biome;
            LblPlayerSteppingOn.Text = steppingOn;
            LblPlayerOnChunk.Text = onChunk;
            LblPlayerOnSolidGround.Text = solidGround;
            LblMouseOnChunk.Text = mouseChunk;
            LblMousePos.Text = mousePos;
            LblMouseBlockIn.Text = mouseBlock;

            if (block != null)
            {
                LblTileId.Text = block.TileId.ToString();
                LblTileName.Text = block.Name;
                LblTileLocalId.Text = block.LocalId.ToString();
                LblTileGlobalId.Text = block.GlobalId.ToString();
                LblTileChunkId.Text = block.ChunkId.ToString();
                LblTileIsEdge.Text = block.IsEdgeTile.ToString();
                LblTileIsSolid.Text = block.IsSolid.ToString();
                lblTextureId.Text = block.TextureId.ToString();
            }
            else
            {
                LblTileId.Text = "N/A";
                LblTileName.Text = "N/A";
                LblTileLocalId.Text = "N/A";
                LblTileGlobalId.Text = "N/A";
                LblTileChunkId.Text = "N/A";
                LblTileIsEdge.Text = "N/A";
                LblTileIsSolid.Text = "N/A";
            }
        }
    }
}