using UnityEngine;

namespace DarklightKnight
{
    /// <summary>
    /// Marker component for sunken dungeon chasm/pit tiles.
    /// Blocks ground walking (Player / ground enemies) via BoxCollider2D,
    /// while Projectile ignores ChasmPit so bullets fly cleanly over pits.
    /// </summary>
    public class ChasmPit : MonoBehaviour
    {
    }
}
