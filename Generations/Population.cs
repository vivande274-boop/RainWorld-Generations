using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using MoreSlugcats;
using RWCustom;

namespace Generations
{
    public sealed partial class Plugin
    {
        private const string Wild = "GENERATIONS_WILD<svB>";
        private const string Decision = "GENERATIONS_P6<svB>";
        private ConfigEntry<int> spawnChance, regionLimit;

        private void EnablePopulation()
        {
            spawnChance = Config.Bind("Population", "ChancePercent", 20, "Adult encounter per region and cycle (0-100).");
            regionLimit = Config.Bind("Population", "RegionLimit", 3, "Living adult SlugNPCs per region. Zero disables encounters.");
            On.Room.ReadyForAI += Ready;
            On.RegionState.AdaptRegionStateToWorld += SaveWild;
            On.RegionState.AdaptWorldToRegionState += LoadWild;
        }

        private void DisablePopulation()
        {
            On.Room.ReadyForAI -= Ready;
            On.RegionState.AdaptRegionStateToWorld -= SaveWild;
            On.RegionState.AdaptWorldToRegionState -= LoadWild;
        }

        // RegionState restores non-shelter population into dens. SlugNPCs
        // default to -1 (never emerge). Return only our saved adults to the
        // native room list before realization. Players may still be loading.
        private void LoadWild(On.RegionState.orig_AdaptWorldToRegionState orig, RegionState region)
        {
            orig(region);
            var world = region.world;
            var fields = region.saveState?.unrecognizedSaveStrings;
            if (!ModManager.MSC || world?.game?.IsStorySession != true || MeadowLobby() != null || world.game.Players.Count > 1 ||
                fields == null || !fields.Exists(f => f.StartsWith(Wild, StringComparison.Ordinal))) return;
            foreach (var ar in world.abstractRooms)
            {
                for (int i = ar.entitiesInDens.Count - 1; i >= 0; i--)
                {
                    if (!(ar.entitiesInDens[i] is AbstractCreature c) || !(c.state is PlayerNPCState st) ||
                        !st.alive || !st.forceFullGrown || !fields.Contains(Wild + c.ID)) continue;
                    ar.MoveEntityOutOfDen(c);
                    Logger.LogInfo($"Restored {c.ID} in {ar.name}");
                }
            }
        }

        // SlugNPC templates opt out of population saves. FRIENDS owns co-sleepers,
        // and the gate transition owns creatures moving into the next world.
        private void SaveWild(On.RegionState.orig_AdaptRegionStateToWorld orig, RegionState region, int shelter, int gate)
        {
            orig(region, shelter, gate);
            var world = region.world;
            var save = region.saveState;
            if (!ModManager.MSC || save == null || world?.game?.IsStorySession != true ||
                MeadowLobby() != null || world.game.Players.Count != 1) return;
            var fields = save.unrecognizedSaveStrings;
            if (!fields.Exists(f => f.StartsWith(Wild, StringComparison.Ordinal))) return;
            void SaveOne(AbstractWorldEntity entity)
            {
                if (!(entity is AbstractCreature c) || !(c.state is PlayerNPCState st) ||
                    !st.forceFullGrown || !fields.Contains(Wild + c.ID)) return;
                string key = c.creatureTemplate.type + "<cA>" + c.ID + "<cB>";
                if (!st.alive || c.slatedForDeletion || c.pos.room == gate || !world.IsRoomInRegion(c.pos.room) ||
                    save.pendingFriendCreatures.Exists(s => s.StartsWith(key, StringComparison.Ordinal)) ||
                    region.savedPopulation.Exists(s => s.StartsWith(key, StringComparison.Ordinal))) return;
                var pos = c.pos;
                var ar = world.GetAbstractRoom(pos.room);
                if (ar == null || ar.nodes.Length == 0) return;
                if (pos.abstractNode < 0 || pos.abstractNode >= ar.nodes.Length) pos.abstractNode = 0;
                region.savedPopulation.Add(SaveState.AbstractCreatureToStringStoryWorld(c, pos));
            }
            foreach (var ar in world.abstractRooms)
            {
                foreach (var c in ar.creatures) SaveOne(c);
                foreach (var e in ar.entitiesInDens) SaveOne(e);
            }
        }

        private void Ready(On.Room.orig_ReadyForAI orig, Room room)
        {
            orig(room);
            try { Encounter(room); }
            catch (Exception e) { Logger.LogWarning("Skipping encounter in " + room.abstractRoom.name + ": " + e); }
        }

        // A retry from the previous save must not reroll the chance. Do not touch Unity's RNG.
        private static int RegionSeed(int seed, int cycle, string region)
        {
            unchecked
            {
                foreach (char c in region) seed = seed * 31 + c;
                return seed * 397 ^ cycle;
            }
        }

        private void Encounter(Room room)
        {
            var game = room.game;
            var world = room.world;
            if (!ModManager.MSC || game == null || !game.IsStorySession || MeadowLobby() != null || game.Players.Count != 1 ||
                world?.region == null || world.singleRoomWorld || game.world != world || !SuitableRoom(room)) return;
            var save = game.GetStorySession.saveState;
            string region = world.region.name;
            string prefix = Decision + region + "|";
            var fields = save.unrecognizedSaveStrings;
            string old = null;
            foreach (var field in fields)
            {
                if (!field.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (old != null || !int.TryParse(field.Substring(prefix.Length), out var last) ||
                    last < 0 || last >= save.cycleNumber) return;
                old = field;
            }
            var rng = new Random(RegionSeed(save.seed, save.cycleNumber, region));
            int roll = rng.Next(100);
            int count = CountAdults(world);
            bool spawn = count < regionLimit.Value && roll < EncounterChance;
            WorldCoordinate pos = default;
            if (spawn && !FindGround(room, rng, out pos)) return;
            // Consume both misses and cap hits. Never replay an issued ID from a marker.
            if (old != null) fields.Remove(old);
            fields.Add(prefix + save.cycleNumber);
            string result = spawn ? CreateAdult(room, pos, Wild) : "skip";
            Logger.LogInfo($"Encounter {region} cycle={save.cycleNumber} roll={roll} adults={count} {result}");
        }

        private static int CountAdults(World world)
        {
            var ids = new HashSet<EntityID>();
            void Count(AbstractWorldEntity entity)
            {
                if (entity is AbstractCreature c && c.state is PlayerNPCState st &&
                    st.alive && st.forceFullGrown && !st.isPup) ids.Add(c.ID);
            }
            for (int i = 0; i < world.NumberOfRooms; i++)
            {
                var ar = world.GetAbstractRoom(world.firstRoomIndex + i);
                if (ar == null) continue;
                foreach (var c in ar.creatures) Count(c);
                foreach (var entity in ar.entitiesInDens) Count(entity);
            }
            return ids.Count;
        }

        private static bool SuitableRoom(Room room)
        {
            var ar = room.abstractRoom;
            var settings = room.roomSettings;
            if (ar.shelter || ar.gate || ar.offScreenDen || ar.isAncientShelter || ar.isBattleArena ||
                ar.scavengerOutpost || ar.scavengerTrader || ar.exits == 0 || room.aimap == null ||
                room.world.rainCycle.TimeUntilRain < 1200 || settings.roomSpecificScript || settings.triggers.Count > 0 ||
                (settings.DangerType != RoomRain.DangerType.Rain && settings.DangerType != RoomRain.DangerType.None &&
                 settings.DangerType != RoomRain.DangerType.Flood && settings.DangerType != RoomRain.DangerType.FloodAndRain) ||
                ar.AttractionForCreature(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC) == AbstractRoom.CreatureRoomAttraction.Forbidden)
                return false;
            foreach (var obj in settings.placedObjects)
                if (obj.active && (obj.type == PlacedObject.Type.ZapCoil || obj.type == PlacedObject.Type.Corruption ||
                    obj.type == PlacedObject.Type.DeathFallFocus || obj.type == PlacedObject.Type.ARKillRect)) return false;
            return true;
        }

        private static bool FindGround(Room room, Random rng, out WorldCoordinate pos)
        {
            var template = StaticWorld.GetCreatureTemplate(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);
            pos = default;
            int matches = 0;
            // Reservoir sampling keeps just one candidate regardless of room size.
            for (int x = 2; x < room.TileWidth - 2; x++)
            for (int y = 3; y < room.TileHeight - 2; y++)
            {
                if (!room.GetTile(x, y - 1).Solid || room.GetTile(x, y).Solid) continue;
                bool safe = true;
                for (int dx = -1; dx <= 1 && safe; dx++)
                {
                    var floor = room.GetTile(x + dx, y - 1);
                    if (!floor.Solid || floor.wormGrass || floor.shortCut != 0) safe = false;
                    for (int dy = 0; dy <= 1; dy++)
                    {
                        var tile = room.GetTile(x + dx, y + dy);
                        if (tile.Terrain != Room.Tile.TerrainType.Air || tile.AnyWater || tile.wormGrass || tile.shortCut != 0)
                            safe = false;
                    }
                }
                var tilePos = new IntVector2(x, y);
                if (!safe || room.PointSubmerged(room.MiddleOfTile(tilePos)) ||
                    !room.aimap.TileAccessibleToCreature(tilePos, template) ||
                    !room.aimap.AnyExitReachableFromTile(tilePos, template)) continue;
                if (rng.Next(++matches) == 0) pos = new WorldCoordinate(room.abstractRoom.index, x, y, -1);
            }
            return matches > 0;
        }
    }
}
