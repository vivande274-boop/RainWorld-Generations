using MoreSlugcats;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private static bool Low(AbstractCreature child, AbstractCreature target)
        {
            if (target == null) return false;
            var rel = child.state.socialMemory.GetRelationship(target.ID);
            return rel == null || rel.like <= 0.5f || rel.tempLike <= 0.5f;
        }

        private static void Release(SlugNPCAI ai)
        {
            var tracker = ai.friendTracker;
            if (Low(ai.creature, tracker.friend?.abstractCreature))
            {
                tracker.friend = null;
                tracker.friendRel = null;
            }
            if (Low(ai.creature, ai.creature.abstractAI.followCreature))
                ai.creature.abstractAI.followCreature = null;
        }

        private void SocialUpdate(On.MoreSlugcats.SlugNPCAI.orig_Update orig, SlugNPCAI ai)
        {
            var cat = ai.cat;
            if (cat == null || !traits.TryGetValue(cat, out var t) || t.child?.adult != true)
            { orig(ai); return; }
            Release(ai);
            // Vanilla gives an unaccompanied pup +1 every shelter frame. An adult
            // may still regain affection by accepting a real gift.
            SocialMemory.Relationship rel = null;
            if (ai.friendTracker.friend == null && cat.room?.abstractRoom.shelter == true &&
                ai.friendTracker.giftOfferedToMe == null && cat.room.game.Players.Count == 1)
                rel = ai.creature.state.socialMemory.GetOrInitiateRelationship(cat.room.game.Players[0].ID);
            float like = rel?.like ?? 0f, temp = rel?.tempLike ?? 0f;
            orig(ai);
            if (rel != null)
            {
                rel.like = Mathf.Min(like, rel.like);
                rel.tempLike = Mathf.Min(temp, rel.tempLike);
            }
            Release(ai);
        }

        private void AbstractFollow(On.MoreSlugcats.SlugNPCAbstractAI.orig_AbstractBehavior orig,
            SlugNPCAbstractAI ai, int time)
        {
            if (ai.followCreature != null && ai.parent.state is PlayerNPCState st && st.forceFullGrown &&
                Low(ai.parent, ai.followCreature) && ai.parent.world.game.IsStorySession)
            {
                var save = ai.parent.world.game.GetStorySession.saveState;
                // Both debug and wild partners can occur in the family record.
                var data = Record(save);
                if (data != null && data.Contains("\"" + ai.parent.ID + "\"") &&
                    !save.unrecognizedSaveStrings.Contains(Marker + ai.parent.ID) &&
                    !save.unrecognizedSaveStrings.Contains(Wild + ai.parent.ID))
                    ai.followCreature = null;
            }
            orig(ai, time);
        }

        private bool Hit(On.Rock.orig_HitSomething orig, Rock rock, SharedPhysics.CollisionResult hit, bool eu)
        {
            var thrower = rock.thrownBy;
            var target = hit.obj as Player;
            bool result = orig(rock, hit, eu);
            if (!result || target == null || thrower == null || thrower == target ||
                !traits.TryGetValue(target, out var t) || t.child?.adult != true) return result;
            var rel = target.State.socialMemory.GetOrInitiateRelationship(thrower.abstractCreature.ID);
            rel.like = Mathf.Max(-1f, rel.like - 0.35f);
            rel.tempLike = Mathf.Max(-1f, rel.tempLike - 0.6f);
            if (target.abstractCreature.abstractAI.RealAI is SlugNPCAI ai) Release(ai);
            Logger.LogInfo($"Rock hit {t.child.id} by {thrower.abstractCreature.ID} like={rel.like} temp={rel.tempLike}");
            return result;
        }

        // Read social memory before vanilla sleep bonuses, then restore the same
        // relationship on the first realization of this abstract creature.
        private void CaptureBonds(Night n)
        {
            foreach (var c in n.Room.abstractRoom.creatures)
            {
                if (!(c.realizedCreature is Player p) || p.dead || !traits.TryGetValue(p, out var t) ||
                    t.child?.adult != true) continue;
                var child = t.child;
                child.likeA = c.state.socialMemory.GetLike(EntityID.FromString(child.parentA));
                child.likeB = c.state.socialMemory.GetLike(EntityID.FromString(child.parentB));
                n.bonds[child.id] = child;
            }
        }

        private static float Fade(float value) => value > 0 ? Mathf.Max(0, value - 0.05f) : value;

        private static void SaveBonds(Night n, Offspring child)
        {
            if (n.bonds.TryGetValue(child.id, out var live))
            {
                child.likeA = live.likeA;
                child.likeB = live.likeB;
                child.hasBonds = true;
            }
            if (!child.hasBonds) return;
            child.likeA = Fade(child.likeA);
            child.likeB = Fade(child.likeB);
        }

        private static void SetLike(SocialMemory memory, string id, float value)
        {
            var rel = memory.GetOrInitiateRelationship(EntityID.FromString(id));
            rel.like = rel.tempLike = Mathf.Clamp(value, -1, 1);
        }
    }
}
