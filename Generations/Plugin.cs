using BepInEx;

namespace Generations
{
    [BepInDependency("chililisoup.nameyourfriends")]
    [BepInPlugin("rainworld.generations", "Generations", "0.6.3")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        private bool registered;
        private RainWorld rainWorld;

        private void OnEnable()
        {
            if (registered) return;
            On.RainWorld.OnModsInit += AfterModsInit;
            EnableTrust();
            EnablePopulation();
            EnableBirths();
            EnableTraits();
            registered = true;
            Logger.LogInfo("OnModsInit registered");
        }

        private void AfterModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld game)
        {
            orig(game);
            rainWorld = game;
            RegisterSettings();
            Logger.LogInfo($"OnModsInit completed | built for {RainWorld.GAME_VERSION_STRING} | MSC={ModManager.MSC}");
        }

        private void Update()
        {
            if (bond != null && rainWorld?.processManager?.currentMainLoop != bond.Adult.world?.game)
                bond = null;
            if (tree != null && rainWorld?.processManager?.currentMainLoop == tree.Game && !tree.Game.GamePaused)
            {
                if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.G)) tree.Toggle();
                if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.N)) tree.NextPage();
            }
            bool spawn = UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.F8);
            if (!spawn && !UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.F9)) return;
            var game = rainWorld?.processManager?.currentMainLoop as RainWorldGame;
            Logger.LogInfo(spawn ? SpawnAdult(game) : TrustStatus(game) + FamilyStatus(game));
        }

        private const string Marker = "GENERATIONS_P2<svB>";

        public static string SpawnAdult(RainWorldGame game)
        {
            if (!ModManager.MSC || game == null || !game.IsStorySession ||
                game.GamePaused || MeadowLobby() != null || game.Players.Count != 1)
                return "F8 requires active single-player MSC story";

            var player = game.Players[0].realizedCreature as Player;
            var room = player?.room;
            if (room == null || player.dead || player.inShortcut || !room.readyForAI)
                return "Wait for a living player in a ready room";

            var save = game.GetStorySession.saveState;
            var existing = save.unrecognizedSaveStrings.Find(s => s.StartsWith(Marker, System.StringComparison.Ordinal));
            if (existing != null) return "Already issued " + existing.Substring(Marker.Length);

            var pos = room.GetWorldCoordinate(player.mainBodyChunk.pos);
            return CreateAdult(room, pos, Marker);
        }

        private static string CreateAdult(Room room, WorldCoordinate pos, string marker)
        {
            var game = room.game;
            var save = game.GetStorySession.saveState;
            var template = StaticWorld.GetCreatureTemplate(MoreSlugcats.MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);
            var npc = new AbstractCreature(room.world, template, null, pos, game.GetNewID());
            if (!(npc.state is MoreSlugcats.PlayerNPCState state) ||
                !(npc.abstractAI is MoreSlugcats.SlugNPCAbstractAI))
                return "Unsupported SlugNPC state or AI";

            // Set before realization so Player constructs the adult body itself.
            state.forceFullGrown = true;
            state.isPup = false;
            npc.saveCreature = true;
            room.abstractRoom.AddEntity(npc);
            save.unrecognizedSaveStrings.Add(marker + npc.ID);
            npc.RealizeInRoom();
            return $"Spawn {npc.ID} room={room.abstractRoom.name} full={state.forceFullGrown} pup={state.isPup} ai={npc.abstractAI.RealAI?.GetType().Name}";
        }

        private void OnDisable()
        {
            if (!registered) return;
            On.RainWorld.OnModsInit -= AfterModsInit;
            tree?.ClearSprites();
            DisableTraits();
            DisableBirths();
            DisablePopulation();
            DisableTrust();
            registered = false;
            rainWorld = null;
            Logger.LogInfo("OnModsInit unregistered");
        }
    }
}
