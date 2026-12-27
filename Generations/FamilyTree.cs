using System;
using System.Collections.Generic;
using System.Linq;
using HUD;
using RWCustom;
using UnityEngine;

namespace Generations
{
    public sealed partial class Plugin
    {
        private FamilyTree tree;

        private sealed class FamilyTree : HudPart
        {
            private sealed class Branch
            {
                public string a, b, mother;
                public int slotA, slotB;
                public readonly List<Offspring> children = new List<Offspring>();
            }

            private readonly Plugin plugin;
            internal readonly RainWorldGame Game;
            private readonly bool zh;
            private readonly FContainer panel = new FContainer();
            private readonly List<Branch> pages = new List<Branch>();
            private List<Portrait> faces;
            private int page;
            private string summary;
            private static readonly Color Gold = new Color(1f, .83f, .55f);
            private static readonly Color Muted = new Color(.72f, .8f, .82f);

            public FamilyTree(Plugin plugin, HUD.HUD hud, RainWorldGame game, bool zh) : base(hud)
            {
                this.plugin = plugin;
                this.zh = zh;
                Game = game;
                panel.isVisible = false;
                hud.fContainers[1].AddChild(panel);
            }

            private void Label(string text, float x, float y, Color color, float width = 600, bool heading = false)
            {
                var label = new FLabel(heading ? Custom.GetDisplayFont() : Custom.GetFont(), text) { color = color };
                label.scale = Mathf.Min(1f, width / Mathf.Max(1f, label.textRect.width));
                label.SetPosition(x, y);
                panel.AddChild(label);
            }

            private void Rect(float x, float y, float w, float h, Color color)
            {
                var sprite = new FSprite("pixel") { color = color, alpha = color.a, scaleX = w, scaleY = h };
                sprite.SetPosition(x, y);
                panel.AddChild(sprite);
            }

            private void Cat(string id, int slot, float x, float y, string detail)
            {
                int index = faces.FindIndex(p => p.id == id);
                var face = index >= 0 ? faces[index] : new Portrait();
                string name = face.Name;
                var opts = hud.rainWorld.options.jollyPlayerOptionsArray;
                if (string.IsNullOrWhiteSpace(name) && slot > 0 && opts?.Length >= slot &&
                    !string.IsNullOrWhiteSpace(opts[slot - 1]?.customPlayerName)) name = PlayerName(slot);
                if (string.IsNullOrWhiteSpace(name)) name = index < 0 ? "?" : "slugcat" + (index + 1);
                var color = face.Tint;
                if (color.maxColorComponent < .25f) color = Color.Lerp(color, Color.white, .25f);
                var head = new FSprite("Kill_Slugcat") { color = color };
                head.scale = 42f / head.element.sourcePixelSize.y;
                head.SetPosition(x, y);
                panel.AddChild(head);
                Label(name, x, y - 38, Color.white, 143);
                if (!string.IsNullOrEmpty(detail)) Label(detail, x, y - 60, Gold, 143);
            }

            internal void Toggle()
            {
                if (panel.isVisible) { panel.isVisible = false; return; }
                pages.Clear();
                page = 0;
                try
                {
                    var data = Record(Game.GetStorySession.saveState);
                    var f = data == null ? new Family() : JsonUtility.FromJson<Family>(data.Substring(FamilyKey.Length));
                    UpdatePortraits(f, Game, (hud.owner as Player)?.room);
                    faces = PortraitList(f);
                    bool pending = !string.IsNullOrEmpty(f.pregnancy) && f.delivered == 0;
                    summary = pending ? (zh ? "妊娠 " : "Pregnancy ") + f.elapsed + " / " + (f.due - f.start)
                        : (f.delivered > 0 || f.children.Count > 0 ? (zh ? "已生产" : "Delivered") : (zh ? "尚无子代" : "No offspring yet"));
                    if (!string.IsNullOrEmpty(f.player))
                        pages.Add(new Branch { a = f.player, b = f.partner, mother = f.carrier,
                            slotA = Math.Max(1, f.slotA), slotB = f.slotB });
                    foreach (var id in f.children)
                    {
                        var c = ReadChild(f, id, out _) ?? NewChild(f, id, -1);
                        var group = pages.LastOrDefault(p => p.a == c.parentA && p.b == c.parentB &&
                            p.mother == c.mother && p.children.Count < 4);
                        if (group == null)
                        {
                            group = new Branch { a = c.parentA, b = c.parentB, mother = c.mother,
                                slotA = Math.Max(1, c.slotA), slotB = c.slotB };
                            pages.Add(group);
                        }
                        group.children.Add(c);
                    }
                    RenderPage();
                }
                catch (Exception ex)
                {
                    panel.RemoveAllChildren();
                    Label(zh ? "无法读取家谱" : "Family record unavailable", 0, 0, Color.white);
                    plugin.Logger.LogWarning("Family tree: " + ex);
                }
                panel.isVisible = true;
            }

            private int Count => Math.Max(1, pages.Count > 0 ? pages.Count : (faces.Count + 3) / 4);

            internal void NextPage()
            {
                if (!panel.isVisible || Count <= 1) return;
                page = (page + 1) % Count;
                RenderPage();
            }

            private void RenderPage()
            {
                panel.RemoveAllChildren();
                panel.SetPosition(hud.rainWorld.screenSize * .5f);
                Rect(0, 0, 696, 494, new Color(.05f, .075f, .09f, .95f));
                Label(zh ? "家谱" : "Family tree", 0, 207, Gold, 600, true);
                Label(page == 0 ? summary : (zh ? "家庭成员" : "Family members"), 0, 169, Muted);
                if (pages.Count == 0)
                {
                    var cats = faces.Skip(page * 4).Take(4).ToList();
                    for (int i = 0; i < cats.Count; i++)
                    {
                        string id = cats[i].id;
                        int slot = Game.Players.FindIndex(a => a.ID.ToString() == id) + 1;
                        Cat(id, slot, (i - (cats.Count - 1) * .5f) * 160, 26, null);
                    }
                }
                else
                {
                    var p = pages[page];
                    string carrier = zh ? "受孕方" : "Carrier";
                    Cat(p.a, p.slotA, -125, 115, p.a == p.mother ? carrier : null);
                    Cat(p.b, p.slotB, 125, 115, p.b == p.mother ? carrier : null);
                    Rect(-125, 25, 3, 26, Muted);
                    Rect(125, 25, 3, 26, Muted);
                    Rect(0, 12, 253, 3, Muted);
                    int n = p.children.Count;
                    if (n > 0)
                    {
                        Rect(0, -8, 3, 42, Muted);
                        Rect(0, -28, (n - 1) * 160 + 3, 3, Muted);
                    }
                    for (int i = 0; i < n; i++)
                    {
                        var c = p.children[i];
                        float x = (i - (n - 1) * .5f) * 160;
                        Rect(x, -43, 3, 32, Muted);
                        Cat(c.id, 0, x, -92, c.adult ? (zh ? "成年" : "Adult") :
                            (zh ? "幼崽 " : "Pup ") + c.age + " / " + plugin.GrowthCycles);
                    }
                }
                string hint = zh ? "G  关闭" : "G  Close";
                if (Count > 1) hint += (zh ? "     N  翻页  " : "     N  Next  ") + (page + 1) + "/" + Count;
                Label(hint, 0, -209, Muted);
            }

            public override void ClearSprites()
            {
                panel.RemoveFromContainer();
                if (plugin.tree == this) plugin.tree = null;
            }
        }
    }
}
