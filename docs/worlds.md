# Worlds and saving

World files and sizes, autosave, the save format and the explored map.

## Worlds

START in the main menu leads to loading a saved world or creating a new one. Each world is a file in `SaveData`, `World 2.tlm` and so on; `map.tlm`, from before there could be several, is shown as World 1.

New worlds have one of the sizes in `WorldSize`. Each has twice the area of the one before, but huge has four times that of big:

| Size | Chunks | Tiles |
| --- | --- | --- |
| Small | 48 x 24 | 1536 x 768 |
| Medium | 72 x 32 | 2304 x 1024 |
| Big | 96 x 48 | 3072 x 1536 |
| Huge | 192 x 96 | 6144 x 3072 |

The surface is at the same height in all of them, so what larger worlds add is width and depth. Creating a big one takes about half a minute and 2 GB of memory. A huge one takes 5 GB and a few minutes, more if the computer has to swap memory to the disk. Playing takes little more than in a small one, because only the chunks around the player are loaded.

### Saving

The world is saved every 2 minutes of play (`Game.AutosaveTime`), and when leaving it. Each save has the chunks, the chests, the stations and the player as they were at the same moment (`WorldSnapshot`), so a crash can undo the last minutes but not duplicate or lose items. The time of the day, the weather and the [event](events.md) of the night are saved too. The snapshot is taken between two frames and written on another thread.

Chunks that changed and went out of range are kept in memory until the next save (`MapManager._unsavedChunks`); walking around never writes to the file. A save is written to a copy of the file, `World 2.tlm.tmp`, which replaces it once it is complete. An item carried by the cursor is saved as if it had been dropped.

The file stays open while chunks are loaded from it (`SaveDataManager._chunkArchive`), because opening it reads the list of all its chunks. Doing that for each chunk makes so much garbage that the game stutters each time the player walks into another one. It is closed when a save replaces it, or another world becomes the current one. When looking for a stutter, the debug window shows the longest pauses of the garbage collector as *GC pause*.

`WorldData.Version` is the version of the format. A world saved by a newer version than `SaveDataManager.CurrentVersion` is not opened.

## World Map

The map (M key) starts black. Tiles are revealed when they are on screen with some light on them, so dark caves have to be lit first, and they keep the look they had when they were last seen (`ExploredMap`). It is saved with the world, in the entry `explored.bin` of its file. In worlds from before the map was added, nothing is explored yet.
