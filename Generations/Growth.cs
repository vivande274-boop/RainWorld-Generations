using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using MoreSlugcats;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private ConfigEntry<int> adultCycles;

        [Serializable]
        private sealed class Offspring
        {
            public string id, parentA, parentB, mother;
            public int born, age, slotA, slotB;
            public bool adult, hasBonds;
            public float likeA, likeB;
        }

        private static Offspring NewChild(Family family, string id, int birth)
        {
            return new Offspring { id = id, born = birth, slotA = family.slotA, slotB = family.slotB, parentA = family.player, parentB = family.partner, mother = birth >= 0 ? family.carrier : null };
        }

        // The game serializer supports lists of strings but omitted a nested List<Offspring>.
        private static Offspring ReadChild(Family family, string id, out int index)
        {
            index = -1;
            if (family.growth == null) return null;
            for (int i = 0; i < family.growth.Count; i++)
            {
                var entry = JsonUtility.FromJson<Offspring>(family.growth[i]);
                if (entry != null && entry.id == id) { index = i; return entry; }
            }
            return null;
        }

        // Resolve an off-screen child on realization. Loading never increments age.
        private void CreatePlayer(On.Player.orig_ctor orig, Player player, AbstractCreature creature, World world)
        {
            Offspring child = null;
            int extra = 0;
            bool knownParent = false;
            if (world?.game?.IsStorySession == true && ModManager.MSC)
            {
                var record = Record(world.game.GetStorySession.saveState);
                if (record != null)
                {
                    try
                    {
                        var family = JsonUtility.FromJson<Family>(record.Substring(FamilyKey.Length));
                        var id = creature.ID.ToString();
                        if (family.version == 1)
                        {
                            // Native FRIENDS may reload a class-based adult as a pup.
                            // Only restore the exact parent that passed adult checks at conception.
                            if (family.partner == id && !string.IsNullOrEmpty(family.pregnancy) &&
                                creature.state is PlayerNPCState parent)
                            {
                                knownParent = true;
                                parent.forceFullGrown = true;
                                parent.isPup = false;
                            }
                            if (family.delivered == 0 && family.due > family.start && IsCarrier(family, creature))
                            {
                                int total = family.due - family.start;
                                int count = Mathf.Clamp(family.planned, 1, 3);
                                extra = Mathf.Clamp(Mathf.CeilToInt(count * ((family.elapsed + 1f) / total)), 1, count);
                            }
                            child = ReadChild(family, id, out _);
                            if (child != null && creature.state is PlayerNPCState state)
                            {
                                if (string.IsNullOrEmpty(child.mother) && family.litter.Contains(id))
                                    child.mother = family.carrier;
                                if (child.adult)
                                {
                                    state.forceFullGrown = true;
                                    state.isPup = false;
                                }
                            }
                        }
                    }
                    catch (Exception e) { Logger.LogWarning("Using native NPC state: " + e.Message); }
                }
            }
            orig(player, creature, world);
            AttachTraits(player, child, extra);
            // A class mod can save more pips than a restored vanilla NPC bar holds.
            if (knownParent && player.playerState.foodInStomach > player.MaxFoodInStomach)
                player.playerState.foodInStomach = player.MaxFoodInStomach;
        }

        private bool Grow(Family family, Night night, Dictionary<int, string> replacements)
        {
            if (family.growth == null) family.growth = new List<string>();
            int cycle = night.Save.cycleNumber;
            int limit = GrowthCycles;
            bool changed = false;
            foreach (var id in family.children)
            {
                var child = ReadChild(family, id, out int indexInFamily);
                if (child == null)
                {
                    // P4 stored the exact birth cycle only for its latest delivered litter.
                    bool known = family.delivered > 0 && family.litter.Contains(id);
                    child = NewChild(family, id, known ? family.delivered : -1);
                    indexInFamily = family.growth.Count;
                    family.growth.Add(JsonUtility.ToJson(child));
                    changed = true;
                }
                // Capture the P5 mother before a subsequent pregnancy replaces the litter.
                if (string.IsNullOrEmpty(child.mother) && family.litter.Contains(id) && !string.IsNullOrEmpty(family.carrier))
                {
                    child.mother = family.carrier;
                    family.growth[indexInFamily] = JsonUtility.ToJson(child);
                    changed = true;
                }
                if (child.adult)
                {
                    SaveBonds(night, child);
                    if (child.hasBonds)
                    {
                        family.growth[indexInFamily] = JsonUtility.ToJson(child);
                        changed = true;
                    }
                    continue;
                }
                if (child.born >= cycle) continue;
                var creature = night.Room.abstractRoom.creatures.Find(c => c.ID.ToString() == id);
                if (creature != null && !creature.state.alive) continue;
                child.age++;
                changed = true;
                child.adult = child.age >= limit;
                family.growth[indexInFamily] = JsonUtility.ToJson(child);
                if (!child.adult) continue;

                // Reuse the native serializer and same ID. The live body finishes this night as a pup.
                if (!(creature?.state is PlayerNPCState state)) continue;
                string prefix = creature.creatureTemplate.type + "<cA>" + id + "<cB>";
                int index = night.Save.pendingFriendCreatures.FindIndex(s => s.StartsWith(prefix, StringComparison.Ordinal));
                if (index < 0) continue;
                bool full = state.forceFullGrown, pup = state.isPup;
                try
                {
                    state.forceFullGrown = true;
                    state.isPup = false;
                    replacements[index] = SaveState.AbstractCreatureToStringStoryWorld(creature);
                }
                finally
                {
                    state.forceFullGrown = full;
                    state.isPup = pup;
                }
            }
            return changed;
        }
    }
}
