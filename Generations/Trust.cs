using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using MoreSlugcats;
using AIHooks = On.MoreSlugcats.SlugNPCAI;
using Gift = SocialEventRecognizer.OwnedItemOnGround;

namespace Generations
{
    public sealed partial class Plugin
    {
        private ConfigEntry<int> gain, threshold;
        private Bond bond;

        private void EnableTrust()
        {
            gain = Config.Bind("Trust", "FoodGain", 20, "Trust per consumed gift (minimum 1).");
            threshold = Config.Bind("Trust", "FollowThreshold", 60, "Trust needed to follow (minimum 1).");
            On.FriendTracker.Update += UpdateAdult;
            AIHooks.GiftRecieved += Received;
            On.Player.ObjectEaten += Eaten;
            On.Creature.Grab += Grab;
        }

        private void DisableTrust()
        {
            On.FriendTracker.Update -= UpdateAdult;
            AIHooks.GiftRecieved -= Received;
            On.Player.ObjectEaten -= Eaten;
            On.Creature.Grab -= Grab;
            bond = null;
        }

        private readonly ConditionalWeakTable<AbstractCreature, Bond> bonds = new ConditionalWeakTable<AbstractCreature, Bond>();
        private readonly ConditionalWeakTable<PhysicalObject, Player> held = new ConditionalWeakTable<PhysicalObject, Player>();
        private sealed class Bond
        {
            public readonly AbstractCreature Adult, Owner;
            public readonly SaveState Save;
            public readonly HashSet<string> Used = new HashSet<string>();

            public int Trust;
            public readonly bool Managed;
            private readonly string prefix;

            public Bond(AbstractCreature adult, AbstractCreature owner, SaveState save)
            {
                Adult = adult;
                Owner = owner;
                Save = save;
                Managed = save.unrecognizedSaveStrings.Contains(Marker + adult.ID) ||
                          save.unrecognizedSaveStrings.Contains(Wild + adult.ID);
                prefix = $"GENERATIONS_P3<svB>{adult.ID}|{owner.ID}|";
                var data = save.unrecognizedSaveStrings.Find(s => s.StartsWith(prefix, StringComparison.Ordinal));
                if (data == null) return;
                var parts = data.Substring(prefix.Length).Split('|');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int value) || value < 0) return;
                Trust = value;
                foreach (var id in parts[1].Split(',')) if (id.Length > 0) Used.Add(id);
            }

            public void Commit(string id, int amount)
            {
                Used.Add(id);
                Trust = (int)Math.Min(int.MaxValue, (long)Trust + amount);
                Save.unrecognizedSaveStrings.RemoveAll(s => s.StartsWith(prefix, StringComparison.Ordinal));
                Save.unrecognizedSaveStrings.Add(prefix + Trust + "|" + string.Join(",", Used));
            }
        }

        private Bond ForAdult(AbstractCreature adult, AbstractCreature owner = null)
        {
            if (!(adult?.realizedCreature is Player npc) || !(adult.state is PlayerState state) ||
                state.isPup || state.isGhost || (npc.isSlugpup && !state.forceFullGrown) ||
                (traits.TryGetValue(npc, out var t) && t.child != null && !t.child.adult)) return null;
            var game = adult.world?.game;
            if (!ModManager.MSC || game == null || !game.IsStorySession || game.Players.Count == 0 || (owner == null && game.Players.Count != 1) ||
                game.Players.Contains(adult) || (!npc.isNPC && !(state is PlayerNPCState) &&
                adult.creatureTemplate.type != CreatureTemplate.Type.Slugcat)) return null;
            var save = game.GetStorySession.saveState;
            owner = owner ?? game.Players[0];
            if (game.Players.Count > 1) return new Bond(adult, owner, save);
            if (bond?.Adult == adult && bond.Save == save && bond.Owner == game.Players[0]) return bond;
            if (bonds.TryGetValue(adult, out var cached))
            {
                if (cached.Save == save && cached.Owner == game.Players[0]) return bond = cached;
                bonds.Remove(adult);
            }
            bond = new Bond(adult, game.Players[0], save);
            bonds.Add(adult, bond);
            return bond;
        }

        private string TrustStatus(RainWorldGame game)
        {
            if (bond == null || game == null || bond.Adult.world?.game != game) return "No active adult";
            var ai = bond.Adult.abstractAI.RealAI;
            return $"NPC {bond.Adult.ID} trust={bond.Trust} threshold={threshold.Value} consumed={bond.Used.Count} friend={ai?.friendTracker?.friend?.abstractCreature.ID}";
        }

        private static bool Suitable(SlugNPCAI ai, PhysicalObject item)
        {
            return item is IPlayerEdible edible && ai.WantsToEatThis(item)
                && SlugcatStats.NourishmentOfObjectEaten(ai.cat.SlugCatClass, edible) > 0;
        }

        private void UpdateAdult(On.FriendTracker.orig_Update orig, FriendTracker tracker)
        {
            var ai = tracker.AI as SlugNPCAI;
            var b = ai == null ? null : ForAdult(ai.creature);
            if (b == null || !b.Managed) { orig(tracker); return; }
            var gift = tracker.giftOfferedToMe;
            if (gift != null && gift.owner?.abstractCreature == b.Owner &&
                (!Suitable(ai, gift.item) || b.Used.Contains(gift.item.abstractPhysicalObject.ID.ToString())))
            {
                tracker.giftOfferedToMe = null;
                var id = gift.item?.abstractPhysicalObject?.ID.ToString();
                Logger.LogInfo($"Rejected gift {id} duplicate={b.Used.Contains(id)} trust={b.Trust}");
            }

            // FriendTracker also processes gifts. Suppress only automatic selection.
            bool previous = tracker.followClosestFriend;
            if (b.Trust < Math.Max(1, threshold.Value))
            {
                tracker.followClosestFriend = false;
                tracker.friend = null;
                tracker.friendRel = null;
                if (ai.creature.abstractAI.followCreature == b.Owner) ai.creature.abstractAI.followCreature = null;
            }
            try { orig(tracker); }
            finally { tracker.followClosestFriend = previous; }
        }

        private void Received(AIHooks.orig_GiftRecieved orig, SlugNPCAI ai, Gift gift)
        {
            var b = ForAdult(ai.creature);
            if (b == null) { orig(ai, gift); return; }
            if (!b.Managed)
            {
                // Observe external companions without taking over their gift or follow AI.
                bool accepted = gift.owner?.abstractCreature == b.Owner && gift.offeredTo == ai.cat &&
                    gift.active && Suitable(ai, gift.item) &&
                    Array.Exists(ai.cat.grasps, g => g?.grabbed == gift.item);
                orig(ai, gift);
                if (accepted)
                {
                    held.Remove(gift.item);
                    held.Add(gift.item, ai.cat);
                }
                return;
            }
            if (gift.owner?.abstractCreature != b.Owner) { orig(ai, gift); return; }
            if (gift.offeredTo != ai.cat ||
                !gift.active || !Suitable(ai, gift.item)) return;
            var id = gift.item.abstractPhysicalObject.ID.ToString();
            if (b.Used.Contains(id)) return;
            foreach (var grasp in ai.cat.grasps)
            {
                if (grasp?.grabbed != gift.item) continue;
                orig(ai, gift);
                held.Remove(gift.item);
                held.Add(gift.item, ai.cat);
                Logger.LogInfo($"Accepted {id} trust={b.Trust}");
                break;
            }
        }

        // The recipient can drop and re-grab a fruit between bites.
        private bool Grab(On.Creature.orig_Grab orig, Creature who, PhysicalObject item, int slot,
            int chunk, Creature.Grasp.Shareability share, float dominance, bool equal, bool pacify)
        {
            bool taken = orig(who, item, slot, chunk, share, dominance, equal, pacify);
            if (taken && item != null &&
                held.TryGetValue(item, out var recipient) && recipient != who)
                held.Remove(item);
            return taken;
        }

        private void Eaten(On.Player.orig_ObjectEaten orig, Player player, IPlayerEdible edible)
        {
            var b = ForAdult(player.abstractCreature);
            var item = edible as PhysicalObject;
            bool valid = b != null && item != null && held.TryGetValue(item, out var recipient)
                && player == recipient && !player.dead
                && SlugcatStats.NourishmentOfObjectEaten(player.SlugCatClass, edible) > 0;
            orig(player, edible);
            if (!valid) return;
            held.Remove(item);
            var id = item.abstractPhysicalObject.ID.ToString();
            if (b.Used.Contains(id)) return;
            b.Commit(id, Math.Max(1, gain.Value));
            Logger.LogInfo($"Consumed {id} {TrustStatus(b.Adult.world.game)}");
        }
    }
}
