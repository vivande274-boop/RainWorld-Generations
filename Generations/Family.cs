using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using MoreSlugcats;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private const string FamilyKey = "GENERATIONS_P4<svB>";
        private ConfigEntry<int> chance, duration, minPups, maxPups, familyLimit;
        private ConfigEntry<bool> playerCarries;
        private readonly System.Random rolls = new System.Random();
        private Room closingRoom;
        private Night night;

        [Serializable]
        private sealed class Family
        {
            public int version = 1;
            public int planned;
            public int lastCycle, start, due, elapsed, delivered;
            public string pregnancy, player, partner, carrier, shelter;
            public List<string> growth = new List<string>();
            public List<string> children = new List<string>();
            public List<string> litter = new List<string>();
        }

        private sealed class Night
        {
            public Room Room;
            public SaveState Save;
            public int Before;
            public bool underfed;
            public readonly Dictionary<string, Offspring> bonds = new Dictionary<string, Offspring>();
            public AbstractCreature Player;
            public Bond Pair;
        }

        private void EnableBirths()
        {
            chance = Config.Bind("Family", "ChancePercent", 50, "Conception chance per eligible night (0-100).");
            duration = Config.Bind("Family", "Cycles", 10, "Successful sleeps after conception.");
            minPups = Config.Bind("Family", "MinimumLitter", 1, "Minimum litter size (1-3).");
            maxPups = Config.Bind("Family", "MaximumLitter", 3, "Maximum litter size (1-3).");
            familyLimit = Config.Bind("Family", "FamilyLimit", 6, "Parents and all recorded offspring.");
            playerCarries = Config.Bind("Family", "PlayerCarries", false, "Use player instead of adult partner for new pregnancies.");
            adultCycles = Config.Bind("Growth", "AdultCycles", 20, "Successful sleeps after birth until adulthood (minimum 1).");
            On.Player.ctor += CreatePlayer;
            On.ShelterDoor.DoorClosed += Closed;
            On.SaveState.SessionEnded += Ended;
            On.PlayerProgression.SaveWorldStateAndProgression += SaveNight;
        }

        private void DisableBirths()
        {
            On.Player.ctor -= CreatePlayer;
            On.ShelterDoor.DoorClosed -= Closed;
            On.SaveState.SessionEnded -= Ended;
            On.PlayerProgression.SaveWorldStateAndProgression -= SaveNight;
            closingRoom = null;
            night = null;
        }

        private void Closed(On.ShelterDoor.orig_DoorClosed orig, ShelterDoor door)
        {
            var previous = closingRoom;
            closingRoom = door.Broken ? null : door.room;
            try { orig(door); }
            finally { closingRoom = previous; }
        }

        private Night Snapshot(RainWorldGame game, SaveState save)
        {
            var room = closingRoom;
            if (!ModManager.MSC || room == null || room.game != game || !room.abstractRoom.shelter ||
                !game.IsStorySession || game.GetStorySession.saveState != save || game.Players.Count != 1)
                return null;
            var owner = game.Players[0];
            if (!(owner.realizedCreature is Player p) || p.dead || p.inShortcut || p.room != room ||
                p.isNPC || p.isSlugpup || p.playerState.isPup) return null;
            var result = new Night { Room = room, Player = owner, Save = save, Before = save.cycleNumber };
            string partner = null;
            var record = Record(save);
            if (record != null)
            {
                try
                {
                    var family = JsonUtility.FromJson<Family>(record.Substring(FamilyKey.Length));
                    if (family.delivered == 0 && !string.IsNullOrEmpty(family.pregnancy)) partner = family.partner;
                }
                catch (Exception ex) { Logger.LogWarning("Skipping damaged family: " + ex.Message); return null; }
            }
            foreach (var c in room.abstractRoom.creatures)
            {
                if (!(c.realizedCreature is Player other) || other.room != room ||
                    other.dead || other.inShortcut || !c.state.alive) continue;
                var pair = ForAdult(c);
                if (pair == null || (partner != null && c.ID.ToString() != partner)) continue;
                if (result.Pair == null || pair.Trust > result.Pair.Trust) result.Pair = pair;
            }
            return result;
        }

        private void Ended(On.SaveState.orig_SessionEnded orig, SaveState save, RainWorldGame game,
            bool survived, bool hungry)
        {
            var previous = night;
            night = survived && !hungry ? Snapshot(game, save) : null;
            var carrier = night?.Pair?.Adult.realizedCreature as Player;
            int charge = carrier == null ? 0 : ExtraFood(carrier);
            int before = carrier?.FoodInStomach ?? 0;
            try
            {
                // Native NPC CycleTick subtracts the vanilla ration after reloading FRIENDS.
                if (charge > 0)
                {
                    night.underfed = before < carrier.slugcatStats.foodToHibernate;
                    carrier.playerState.foodInStomach = Math.Max(0, before - charge);
                }
                if (night != null) CaptureBonds(night);
                orig(save, game, survived, hungry);
            }
            finally
            {
                if (charge > 0) carrier.playerState.foodInStomach = before;
                night = previous;
            }
        }

        private static string Record(SaveState save) =>
            save.unrecognizedSaveStrings.Find(s => s.StartsWith(FamilyKey, StringComparison.Ordinal));

        private static string FamilyStatus(RainWorldGame game)
        {
            if (game == null || !game.IsStorySession) return "";
            return " family=" + (Record(game.GetStorySession.saveState)?.Substring(FamilyKey.Length) ?? "none");
        }

        private bool SaveNight(On.PlayerProgression.orig_SaveWorldStateAndProgression orig,
            PlayerProgression progression, bool hungry)
        {
            var n = night;
            if (n == null || hungry || progression.currentSaveState != n.Save ||
                n.Save.cycleNumber != n.Before + 1 || n.Save.denPosition != n.Room.abstractRoom.name)
                return orig(progression, hungry);
            night = null;
            var old = Record(n.Save);
            var newborns = new List<string>();
            var replacements = new Dictionary<int, string>();
            string next = null;
            try
            {
                var family = old == null ? new Family() : JsonUtility.FromJson<Family>(old.Substring(FamilyKey.Length));
                if (family.version == 1 && family.lastCycle < n.Save.cycleNumber &&
                    family.children != null && family.litter != null)
                {
                    // Age existing children before adding this night's newborns.
                    bool grew = Grow(family, n, replacements);
                    if (Advance(family, n, newborns) || grew)
                    {
                        family.lastCycle = n.Save.cycleNumber;
                        next = FamilyKey + JsonUtility.ToJson(family);
                    }
                }
            }
            catch (Exception ex) { Logger.LogError("Family unchanged: " + ex); }
            if (next == null) return orig(progression, hungry);

            // One native save contains both the birth receipt and the FRIENDS payload.
            var fields = n.Save.unrecognizedSaveStrings;
            if (old != null) fields.Remove(old);
            fields.Add(next);
            // BringUpToDate captured NEXTID before the newborn IDs were allocated.
            int previousId = n.Save.nextIssuedID;
            if (newborns.Count > 0) n.Save.nextIssuedID = n.Room.game.nextIssuedId;
            var friends = n.Save.pendingFriendCreatures;
            var originals = new Dictionary<int, string>();
            foreach (var change in replacements)
            {
                originals.Add(change.Key, friends[change.Key]);
                friends[change.Key] = change.Value;
            }
            friends.AddRange(newborns);
            bool saved = false;
            try
            {
                saved = orig(progression, hungry);
                if (saved) Logger.LogInfo("Family saved " + next);
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    fields.Remove(next);
                    n.Save.nextIssuedID = previousId;
                    if (old != null) fields.Add(old);
                    foreach (var entry in originals) friends[entry.Key] = entry.Value;
                    foreach (var child in newborns) n.Save.pendingFriendCreatures.Remove(child);
                    Logger.LogWarning("Family save rolled back");
                }
            }
        }

        private bool Advance(Family f, Night n, List<string> newborns)
        {
            int cycle = n.Save.cycleNumber;
            string owner = n.Player.ID.ToString();
            var adult = n.Pair?.Adult;
            bool together = adult != null && adult.state.alive &&
                !((PlayerNPCState)adult.state).Malnourished;
            int free = Mathf.Clamp(familyLimit.Value, 2, 100) - 2 - f.children.Count;
            if (string.IsNullOrEmpty(f.pregnancy) || f.delivered > 0)
            {
                if (!together || free <= 0 || n.Pair.Trust < Math.Max(1, threshold.Value)) return false;
                f.lastCycle = cycle;
                if (rolls.Next(100) >= Mathf.Clamp(chance.Value, 0, 100)) return true;
                f.pregnancy = Guid.NewGuid().ToString("N");
                f.player = owner;
                f.partner = adult.ID.ToString();
                f.carrier = playerCarries.Value ? owner : f.partner;
                f.planned = LitterSize(free);
                f.start = cycle;
                f.due = checked(cycle + PregnancyCycles);
                f.delivered = f.elapsed = 0;
                f.litter.Clear();
                f.shelter = n.Save.denPosition;
                return true;
            }
            if (owner != f.player || f.due <= f.start || f.elapsed < 0 ||
                (f.carrier != owner && (!together || adult.ID.ToString() != f.carrier))) return false;
            if (n.underfed) return false;
            if (f.planned == 0) f.planned = LitterSize(Math.Max(free, 1));
            f.lastCycle = cycle;
            f.elapsed = Math.Min(f.due - f.start, f.elapsed + 1);
            if (f.elapsed < f.due - f.start || free <= 0) return true;

            int count = Math.Min(free, f.planned);
            var game = n.Room.game;
            var template = StaticWorld.GetCreatureTemplate(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);
            for (int i = 0; i < count; i++)
            {
                EntityID id;
                do { id = game.GetNewID(); }
                while (f.children.Contains(id.ToString()) || id.ToString() == f.partner || id == n.Player.ID);
                var pup = new AbstractCreature(game.world, template, null, n.Player.pos, id);
                var state = (PlayerNPCState)pup.state;
                state.forceFullGrown = false;
                state.isPup = true;
                pup.saveCreature = true;
                newborns.Add(SaveState.AbstractCreatureToStringStoryWorld(pup));
                f.growth.Add(JsonUtility.ToJson(NewChild(f, id.ToString(), cycle)));
                f.children.Add(id.ToString());
                f.litter.Add(id.ToString());
            }
            f.delivered = cycle;
            f.shelter = n.Save.denPosition;
            return true;
        }
    }
}
