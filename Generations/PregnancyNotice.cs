using System;
using UnityEngine;
using RWCustom;

namespace Generations
{
    public sealed partial class Plugin
    {
        private string lastNotice;

        private void InitNotice(On.HUD.HUD.orig_InitSinglePlayerHud orig, HUD.HUD hud, RoomCamera camera)
        {
            orig(hud, camera);
            var game = camera.game;
            if (!ModManager.MSC || game?.IsStorySession != true || game.Players.Count == 0 ||
                !(hud.owner is Player player) || player.isNPC) return;
            var lang = hud.rainWorld.inGameTranslator.currentLanguage;
            bool chinese = lang == InGameTranslator.LanguageID.Chinese || lang == InGameTranslator.LanguageID.TraditionalChinese;
            hud.AddPart(tree = new FamilyTree(this, hud, game, chinese));
            var data = Record(game.GetStorySession.saveState);
            if (data == null) return;
            try
            {
                var f = JsonUtility.FromJson<Family>(data.Substring(FamilyKey.Length));
                if (f.version != 1 || f.delivered != 0 || f.elapsed != 0 || f.due <= f.start ||
                    string.IsNullOrEmpty(f.pregnancy) || f.pregnancy == lastNotice ||
                    string.IsNullOrEmpty(f.carrier)) return;
                bool self = f.carrier == f.player;
                string who = self ? PlayerName(Math.Max(1, f.slotA)) : (chinese ? "同伴" : "Companion");
                string text = chinese ? who + "的肚子似乎有点不一样" :
                    who + "'s belly feels a little different.";
                hud.AddPart(new PregnancyNotice(hud, player, who, text, () =>
                {
                    lastNotice = f.pregnancy;
                    Logger.LogInfo($"Pregnancy notice {who} / {text}");
                }));
            }
            catch (Exception ex) { Logger.LogWarning("Pregnancy notice skipped: " + ex.Message); }
        }

        private sealed class PregnancyNotice : HUD.HudPart
        {
            private readonly Player owner;
            private readonly FLabel title, message;
            private readonly FSprite background;
            private readonly Action shown;
            private int timer;

            public PregnancyNotice(HUD.HUD hud, Player owner, string who, string text, Action shown) : base(hud)
            {
                this.owner = owner;
                this.shown = shown;
                var container = hud.fContainers[1];
                float right = hud.rainWorld.screenSize.x - 42f;
                title = new FLabel(Custom.GetFont(), who) { anchorX = 1f, color = new Color(1f, 0.81f, 0.65f) };
                message = new FLabel(Custom.GetFont(), text) { anchorX = 1f };
                background = new FSprite("pixel") { color = Color.black, anchorX = 1f,
                    scaleX = message.textRect.width + 32f, scaleY = 68f };
                title.SetPosition(right, 103f);
                message.SetPosition(right, 77f);
                background.SetPosition(right + 16f, 90f);
                foreach (FNode node in new FNode[] { background, title, message })
                {
                    node.alpha = 0f;
                    container.AddChild(node);
                }
            }

            public override void Update()
            {
                if (owner.room == null || !owner.room.readyForAI || owner.room.game.GamePaused) return;
                if (++timer == 61) shown();
                if (timer >= 300) slatedForDeletion = true;
            }

            public override void Draw(float timeStacker)
            {
                float fade = Mathf.Clamp01(Mathf.Min(timer - 60, 300 - timer) / 20f);
                background.alpha = fade * 0.68f;
                title.alpha = message.alpha = fade;
            }

            public override void ClearSprites()
            {
                title.RemoveFromContainer();
                message.RemoveFromContainer();
                background.RemoveFromContainer();
            }
        }
    }
}
