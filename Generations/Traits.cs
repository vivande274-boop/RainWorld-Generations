using System;
using System.Runtime.CompilerServices;
using MoreSlugcats;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private sealed class Traits
        {
            public int food;
            public Offspring child;
            public float scale = 1;
        }
        private readonly ConditionalWeakTable<Player, Traits> traits = new ConditionalWeakTable<Player, Traits>();
        private readonly ConditionalWeakTable<SlugcatStats, Traits> adjusted = new ConditionalWeakTable<SlugcatStats, Traits>();

        private readonly ConditionalWeakTable<AbstractCreature, Offspring> realized = new ConditionalWeakTable<AbstractCreature, Offspring>();

        private int LitterSize(int free)
        {
            int low = Mathf.Clamp(minPups.Value, 1, 3);
            return Math.Min(free, rolls.Next(low, Mathf.Clamp(maxPups.Value, low, 3) + 1));
        }

        private void EnableTraits()
        {
            On.PlayerGraphics.DrawSprites += DrawChild;
            On.Player.SetMalnourished += Nutrition;
            On.Rock.HitSomething += Hit;
            On.MoreSlugcats.SlugNPCAI.Update += SocialUpdate;
            On.MoreSlugcats.SlugNPCAbstractAI.AbstractBehavior += AbstractFollow;
        }

        private void DisableTraits()
        {
            On.PlayerGraphics.DrawSprites -= DrawChild;
            On.Player.SetMalnourished -= Nutrition;
            On.Rock.HitSomething -= Hit;
            On.MoreSlugcats.SlugNPCAI.Update -= SocialUpdate;
            On.MoreSlugcats.SlugNPCAbstractAI.AbstractBehavior -= AbstractFollow;
        }

        private void AttachTraits(Player player, Offspring child, int food)
        {
            if (food == 0 && child == null) return;
            var t = new Traits { food = food, child = child };
            traits.Add(player, t);
            if (food > 0)
            {
                AdjustFood(player, t);
                Logger.LogInfo($"Pregnant {player.abstractCreature.ID} +{food} need={player.slugcatStats.foodToHibernate} max={player.MaxFoodInStomach}");
            }
            if (child == null) return;
            if (child.adult && !realized.TryGetValue(player.abstractCreature, out _))
            {
                realized.Add(player.abstractCreature, child);
                if (child.hasBonds)
                {
                    SetLike(player.State.socialMemory, child.parentA, child.likeA);
                    SetLike(player.State.socialMemory, child.parentB, child.likeB);
                }
            }
            // Use vanilla seed-derived size. Scale the whole pose, leaving collision and pathing alone.
            float size = Mathf.Clamp01(player.npcStats.Size);
            float progress = child.adult ? 1f : Mathf.Clamp01((float)child.age / GrowthCycles);
            t.scale = Mathf.Lerp(0.68f + size * 0.14f, 0.94f + size * 0.12f, progress);
            Logger.LogInfo($"Growth {child.id} age={child.age} adult={child.adult} scale={t.scale:F4} mother={child.mother}");
        }

        private int ExtraFood(Player p) => traits.TryGetValue(p, out var t) ? t.food : 0;

        private void Nutrition(On.Player.orig_SetMalnourished orig, Player p, bool hungry, bool creature)
        {
            orig(p, hungry, creature);
            if (traits.TryGetValue(p, out var t) && t.food > 0) AdjustFood(p, t);
        }

        private void AdjustFood(Player p, Traits t)
        {
            Apply(p.slugcatStats, t);
            if (!p.isNPC) Apply(p.abstractCreature.world.game.GetStorySession.characterStats, t);
        }

        private void Apply(SlugcatStats stats, Traits t)
        {
            if (stats == null || adjusted.TryGetValue(stats, out _)) return;
            adjusted.Add(stats, t);
            stats.foodToHibernate += t.food;
            stats.maxFood += t.food;
        }

        // Restore native values before the next draw. Some sprites keep scale between frames.
        private sealed class Pose
        {
            public FSprite[] sprites;
            public Vector2[] pos, scale;
        }
        private readonly ConditionalWeakTable<RoomCamera.SpriteLeaser, Pose> poses = new ConditionalWeakTable<RoomCamera.SpriteLeaser, Pose>();
        private void DrawChild(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics graphics,
            RoomCamera.SpriteLeaser leaser, RoomCamera camera, float time, Vector2 cam)
        {
            if (!(graphics.owner is Player p) || !traits.TryGetValue(p, out var t) || t.child == null)
            { orig(graphics, leaser, camera, time, cam); return; }
            var pose = poses.GetOrCreateValue(leaser);
            if (pose.sprites != null && pose.sprites == leaser.sprites)
            {
                for (int i = 0; i < pose.pos.Length; i++)
                {
                    var s = pose.sprites[i];
                    if (s == null) continue;
                    s.SetPosition(pose.pos[i]);
                    s.scaleX = pose.scale[i].x;
                    s.scaleY = pose.scale[i].y;
                }
            }
            orig(graphics, leaser, camera, time, cam);
            var sprites = leaser.sprites;
            if (sprites == null || sprites.Length == 0 || sprites[0] == null) return;
            if (sprites != pose.sprites)
            {
                pose.sprites = sprites;
                pose.pos = new Vector2[sprites.Length];
                pose.scale = new Vector2[sprites.Length];
            }
            var pivot = sprites[0].GetPosition();
            for (int i = 0; i < sprites.Length; i++)
            {
                var s = sprites[i];
                if (s == null) continue;
                pose.pos[i] = s.GetPosition();
                pose.scale[i] = new Vector2(s.scaleX, s.scaleY);
                s.SetPosition(pivot + (pose.pos[i] - pivot) * t.scale);
                s.scaleX *= t.scale;
                s.scaleY *= t.scale;
            }
        }
    }
}

