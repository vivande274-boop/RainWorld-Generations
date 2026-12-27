using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using JollyCoop;
using MoreSlugcats;

namespace Generations
{
    public sealed partial class Plugin
    {
        private sealed class Seat
        {
            public int Slot;
            public AbstractCreature Cat;
            public string Key;
        }

        private static string PlayerName(int slot)
        {
            var rw = RWCustom.Custom.rainWorld;
            if (slot >= 1 && slot <= 4 && rw.options?.jollyPlayerOptionsArray?.Length >= slot &&
                rw.options.jollyPlayerOptionsArray[slot - 1] != null)
                return JollyCustom.GetPlayerName(slot - 1);
            return rw.inGameTranslator.Translate("Player <p_n>").Replace("<p_n>", slot.ToString());
        }

        private bool Allowed(int slot, bool carry) => slot >= 1 && slot <= 4 &&
            (options == null || (carry ? options.Carry : options.Sire)[slot - 1].Value);

        // Jolly can revive or warp other players inside DoorClosed. Take attendance before that.
        private static bool Present(AbstractCreature ac, Room room) =>
            ac?.realizedCreature is Player p && p.room == room && !p.dead && !p.inShortcut &&
            !p.isNPC && !p.isSlugpup && !p.playerState.isPup && !p.playerState.isGhost &&
            !p.playerState.permaDead && ac.state.alive;

        private List<Seat> Attendance(Room room)
        {
            var game = room.game;
            if (!ModManager.MSC || !game.IsStorySession || !room.abstractRoom.shelter) return null;
            var seats = new List<Seat>();
            var lobby = MeadowLobby();
            if (lobby != null)
            {
                if (!ReadMeadow(lobby, room, seats)) return null;
            }
            else
            {
                if (game.Players.Count > 4 || (game.Players.Count > 1 && !ModManager.CoopAvailable)) return null;
                foreach (var ac in game.Players)
                {
                    if (!Present(ac, room)) continue;
                    int slot = ((PlayerState)ac.state).playerNumber + 1;
                    if (slot < 1 || slot > 4 || seats.Exists(s => s.Slot == slot)) return null;
                    seats.Add(new Seat { Cat = ac, Slot = slot });
                }
            }
            return seats;
        }

        // Optional Rain Meadow adapter. A missing assembly must not break standalone Jolly.
        private static FieldInfo lobbyField;
        private static bool checkedMeadow;
        private static object MeadowLobby()
        {
            if (!checkedMeadow)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    lobbyField = asm.GetType("RainMeadow.OnlineManager")?.GetField("lobby");
                    if (lobbyField != null) break;
                }
                checkedMeadow = true;
            }
            return lobbyField?.GetValue(null);
        }

        private static object Field(object obj, string name) => obj.GetType().GetField(name).GetValue(obj);

        private static string PeerKey(object peer)
        {
            var id = (string)peer.GetType().GetMethod("GetUniqueID").Invoke(peer, null);
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("Generations/" + id)), 0, 12).Replace("-", "");
        }

        // The host chooses the pair. Rain Meadow distributes the host's story save.
        // Refuse to roll if the lobby did not require this mod during its mod sync.
        private static bool ReadMeadow(object lobby, Room room, List<Seat> seats)
        {
            if (!(bool)lobby.GetType().GetProperty("isOwner").GetValue(lobby) ||
                Field(lobby, "gameMode").GetType().FullName != "RainMeadow.StoryGameMode" ||
                Array.IndexOf((string[])Field(lobby, "requiredmods"), "rainworld.generations") < 0) return false;
            var hostId = Convert.ToInt32(Field(Field(lobby, "owner"), "inLobbyId"));
            var ordered = new SortedDictionary<int, Seat>();
            foreach (var entry in (IEnumerable)Field(lobby, "playerAvatars"))
            {
                var peer = entry.GetType().GetProperty("Key").GetValue(entry);
                var id = entry.GetType().GetProperty("Value").GetValue(entry);
                var entity = id.GetType().GetMethod("FindEntity").Invoke(id, new object[] { true });
                int peerId = Convert.ToInt32(Field(peer, "inLobbyId"));
                int order = peerId == hostId ? -1 : peerId;
                if (ordered.ContainsKey(order)) return false;
                ordered.Add(order, new Seat { Cat = entity == null ? null : Field(entity, "apo") as AbstractCreature,
                    Key = PeerKey(peer) });
            }
            if (ordered.Count > 4 || !ordered.ContainsKey(-1)) return false;
            int slot = 0;
            foreach (var seat in ordered.Values)
            {
                seat.Slot = ++slot;
                if (Present(seat.Cat, room)) seats.Add(seat);
            }
            return true;
        }

        private static bool IsCarrier(Family f, AbstractCreature ac)
        {
            if (string.IsNullOrEmpty(f.peerKey)) return f.carrier == ac.ID.ToString();
            if (!(ac.state is PlayerState) || ac.state is PlayerNPCState) return false;
            var lobby = MeadowLobby();
            if (lobby == null) return false;
            var me = lobbyField.DeclaringType.GetField("mePlayer").GetValue(null);
            return me != null && PeerKey(me) == f.peerKey && ac.world.game.Players.Contains(ac);
        }
    }
}
