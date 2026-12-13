using System.Collections.Generic;
using UnityEngine;

namespace DarklightKnight
{
    public enum RoomType
    {
        Start,
        Combat,
        Treasure,
        Shrine,
        Event,
        Exit
    }

    public enum DungeonDir
    {
        North,
        East,
        South,
        West
    }

    public static class DungeonDirExtensions
    {
        public static Vector2Int ToVector2Int(this DungeonDir dir)
        {
            switch (dir)
            {
                case DungeonDir.North: return Vector2Int.up;
                case DungeonDir.East: return Vector2Int.right;
                case DungeonDir.South: return Vector2Int.down;
                case DungeonDir.West: return Vector2Int.left;
                default: return Vector2Int.zero;
            }
        }

        public static DungeonDir Opposite(this DungeonDir dir)
        {
            switch (dir)
            {
                case DungeonDir.North: return DungeonDir.South;
                case DungeonDir.East: return DungeonDir.West;
                case DungeonDir.South: return DungeonDir.North;
                case DungeonDir.West: return DungeonDir.East;
                default: return dir;
            }
        }
    }

    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Vector3 Position { get; }
        bool CanInteract { get; }
        void Interact(PlayerController player, PlayerCombat combat);
    }

    public static class InteractableRegistry
    {
        public static readonly List<IInteractable> Active = new List<IInteractable>();

        public static void Register(IInteractable interactable)
        {
            if (interactable != null && !Active.Contains(interactable))
            {
                Active.Add(interactable);
            }
        }

        public static void Unregister(IInteractable interactable)
        {
            if (interactable != null)
            {
                Active.Remove(interactable);
            }
        }

        public static void Clear()
        {
            Active.Clear();
        }
    }
}
