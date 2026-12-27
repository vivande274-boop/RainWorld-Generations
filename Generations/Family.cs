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
        private List<Seat> sleepers;
        private Night night;

        [Serializable]
        private sealed class Family
        {
            public int version = 1;
            public int planned, slotA, slotB;
            public string peerKey;
            public int lastCycle, start, due, elapsed, delivered;
            public string pregnancy, player, partner, carrier, shelter;
            public List<string> portraits = new List<string>();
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
            public Seat First, Second;
            public bool PlayerCarries;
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
            On.HUD.HUD.InitSinglePlayerHud += InitNotice;
            On.Player.ctor += CreatePlayer;
            On.ShelterDoor.DoorClosed += Closed;
            On.SaveState.SessionEnded += Ended;
            On.PlayerProgression.SaveWorldStateAndProgression += SaveNight;
        }

        private void DisableBirths()
        {
            On.HUD.HUD.InitSinglePlayerHud -= InitNotice;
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
            var old = sleepers;
            closingRoom = door.Broken ? null : door.room;
            sleepers = null;
            try
            {
                try { if (closingRoom != null) sleepers = Attendance(closingRoom); }
                catch (Exception ex) { Logger.LogWarning("Skipping unsupported co-op session: " + ex); }
                orig(door);
            }
            finally { closingRoom = previous; sleepers = old; }
        }

        private Night Snapshot(RainWorldGame game, SaveState save)
        {
            var room = closingRoom;
            if (!ModManager.MSC || room == null || room.game != game || !room.abstractRoom.shelter ||
                !game.IsStorySession || game.GetStorySession.saveState != save ||
                sleepers == null || sleepers.Count == 0) return null;
            var result = new Night { Room = room, Save = save, Before = save.cycleNumber };
            var record = Record(save);
            Family family = null;
            Lineage roots;
            try
            {
                if (record != null) family = JsonUtility.FromJson<Family>(record.Substring(FamilyKey.Length));
                roots = Ancestry(family);
            }
            catch (Exception ex) { Logger.LogWarning("Skipping damaged family: " + ex.Message); return null; }
            bool pending = family != null && family.delivered == 0 && !string.IsNullOrEmpty(family.pregnancy);
            result.First = sleepers[0];
            result.Player = result.First.Cat;
            if (pending)
            {
                var parent = sleepers.Find(s => !string.IsNullOrEmpty(family.peerKey)
                    ? s.Key == family.peerKey : s.Key == null && s.Cat.ID.ToString() == family.player);
                if (parent == null) { result.First = null; return result; }
                result.First = parent;
                result.Player = parent.Cat;
                if (family.slotB > 0 || family.carrier == family.player) return result;
            }
            else
            {
                // Uniformly choose one valid directed pair, even when both roles are enabled.
                int choices = 0;
                foreach (var a in sleepers)
                foreach (var b in sleepers)
                {
                    if (roots.Related(a.Cat.ID.ToString(), b.Cat.ID.ToString()) || !Allowed(a.Slot, true) || !Allowed(b.Slot, false)) continue;
                    if (rolls.Next(++choices) != 0) continue;
                    result.First = a;
                    result.Player = a.Cat;
                    result.Second = b;
                    result.PlayerCarries = true;
                }
                if (result.Second != null) return result;
            }

            // An online avatar can look like an NPC to another peer. Never use the NPC
            // fallback in Meadow, even when the lobby has only one local player.
            if (result.First.Key != null) return result;
            foreach (var seat in sleepers)
            {
                if (pending && seat != result.First) continue;
                int mode = options?.Carrier.Value ?? (playerCarries.Value ? 1 : 0);
                bool carry = mode != 0 && Allowed(seat.Slot, true);
                bool sire = mode != 1 && Allowed(seat.Slot, false);
                if (!pending && !carry && !sire) continue;
                foreach (var c in room.abstractRoom.creatures)
                {
                    if (game.Players.Contains(c) || !(c.realizedCreature is Player other) || other.room != room ||
                        other.dead || other.inShortcut || !c.state.alive || (!pending && roots.Related(seat.Cat.ID.ToString(), c.ID.ToString()))) continue;
                    if (pending && c.ID.ToString() != family.partner) continue;
                    var pair = ForAdult(c, seat.Cat);
                    if (pair == null) continue;
                    bool liked = c.state.socialMemory != null && !Low(c, seat.Cat);
                    if (!pending && (Malnourished(other) || (!liked && pair.Trust < Math.Max(1, threshold.Value)))) continue;
                    if (result.Pair != null && result.Pair.Trust >= pair.Trust) continue;
                    result.Pair = pair;
                    result.First = seat;
                    result.Player = seat.Cat;
                    result.PlayerCarries = carry && (!sire || ChoosePlayerCarrier());
                }
            }
            return result;
        }
        private static bool Malnourished(Player p) =>
            p.playerState is PlayerNPCState npc ? npc.Malnourished : p.Malnourished;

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
                    bool advanced = Advance(family, n, newborns);
                    bool renamed = !string.IsNullOrEmpty(family.pregnancy) && UpdatePortraits(family, n.Room.game, n.Room);
                    if (advanced || grew || renamed)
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
            if (n.First == null) return false;
            var adult = n.Second?.Cat ?? n.Pair?.Adult;
            bool together = adult != null && adult.state.alive &&
                adult.realizedCreature is Player companion && (n.Second != null || !Malnourished(companion));
            int free = Mathf.Clamp(familyLimit.Value, 2, 100) - 2 - f.children.Count;
            if (string.IsNullOrEmpty(f.pregnancy) || f.delivered > 0)
            {
                if (!together || free <= 0) return false;
                f.lastCycle = cycle;
                if (rolls.Next(100) >= Mathf.Clamp(chance.Value, 0, 100)) return true;
                f.pregnancy = Guid.NewGuid().ToString("N");
                f.player = owner;
                f.partner = adult.ID.ToString();
                f.slotA = n.First.Slot;
                f.slotB = n.Second?.Slot ?? 0;
                f.peerKey = n.First.Key;
                f.carrier = n.PlayerCarries ? owner : f.partner;
                f.planned = LitterSize(free);
                f.start = cycle;
                f.due = checked(cycle + PregnancyCycles);
                f.delivered = f.elapsed = 0;
                f.litter.Clear();
                f.shelter = n.Save.denPosition;
                return true;
            }
            if ((!string.IsNullOrEmpty(f.peerKey) ? f.peerKey != n.First.Key : owner != f.player) || f.due <= f.start || f.elapsed < 0 ||
                (f.carrier != f.player && (!together || adult.ID.ToString() != f.carrier))) return false;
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
