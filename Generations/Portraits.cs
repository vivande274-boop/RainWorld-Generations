using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private static Lineage Ancestry(Family f)
        {
            var roots = new Lineage();
            if (f?.children != null)
                foreach (var id in f.children)
                {
                    var child = ReadChild(f, id, out _);
                    // Legacy saves without growth entries only identify the last litter.
                    if (child != null) roots.Add(id, child.parentA, child.parentB);
                    else if (f.litter?.Contains(id) == true) roots.Add(id, f.player, f.partner);
                }
            return roots;
        }

        [Serializable]
        private sealed class Portrait
        {
            public string id, encoded;
            public float r = 1, g = 1, b = 1;
            public Color Tint => new Color(r, g, b);
            public string Name => string.IsNullOrEmpty(encoded) ? null :
                Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
        }

        // NYF 1.1.1 exposes a public method on an internal class. Never modify its name table.
        private static MethodInfo getName;
        private static string FriendName(AbstractCreature cat)
        {
            if (getName == null)
                getName = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("NameYourFriends.CreatureExtensions"))
                    .FirstOrDefault(t => t != null)?.GetMethod("NYF_GetName", new[] { typeof(AbstractCreature) });
            return getName?.Invoke(null, new object[] { cat }) as string;
        }

        private static List<Portrait> PortraitList(Family f) =>
            f.portraits?.Select(x => JsonUtility.FromJson<Portrait>(x)).ToList() ?? new List<Portrait>();

        // Append only. A renamed or absent family member keeps the same fallback number.
        private static bool UpdatePortraits(Family f, RainWorldGame game, Room room)
        {
            try
            {
                var faces = PortraitList(f);
                var live = new Dictionary<string, AbstractCreature>();
                foreach (var ac in game.Players) live[ac.ID.ToString()] = ac;
                if (room != null)
                    foreach (var ac in room.abstractRoom.creatures)
                        if (ac.realizedCreature is Player) live[ac.ID.ToString()] = ac;
                void Include(string id)
                {
                    if (!string.IsNullOrEmpty(id) && !faces.Exists(p => p.id == id))
                        faces.Add(new Portrait { id = id });
                }
                if (string.IsNullOrEmpty(f.player))
                    foreach (var id in live.Keys) Include(id);
                Include(f.player);
                Include(f.partner);
                foreach (var id in f.children)
                {
                    var child = ReadChild(f, id, out _);
                    Include(child?.parentA);
                    Include(child?.parentB);
                    Include(id);
                }
                foreach (var face in faces)
                {
                    if (!live.TryGetValue(face.id, out var ac)) continue;
                    if (ac.realizedCreature is Player cat)
                    {
                        var color = cat.ShortCutColor();
                        face.r = color.r;
                        face.g = color.g;
                        face.b = color.b;
                    }
                    // Base64 keeps user-supplied save delimiters out of the story record.
                    string name = FriendName(ac);
                    face.encoded = string.IsNullOrWhiteSpace(name) ? "" :
                        Convert.ToBase64String(Encoding.UTF8.GetBytes(name.Trim()));
                }
                var result = faces.Select(p => JsonUtility.ToJson(p)).ToList();
                if (f.portraits != null && result.SequenceEqual(f.portraits)) return false;
                f.portraits = result;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Generations portrait lookup failed: " + ex.Message);
                return false;
            }
        }
    }
}
