using System.Collections.Generic;
using UnityEngine;

namespace Unity.TinyCharacterController.Utility
{
    /// <summary>
    /// Component menu paths for the Physics2D support components.
    /// Same paths as the built-in components (MenuList is internal to the core assembly).
    /// </summary>
    internal static class Physics2DMenuList
    {
        public const string MenuBrain = "TCC/Brain/";
        public const string MenuCheck = "TCC/Check/";
    }

    /// <summary>
    /// Keeps the 2D colliders under the character so that queries can ignore them.
    /// </summary>
    internal sealed class OwnCollider2DCache
    {
        private readonly List<Collider2D> _colliders = new();

        /// <summary>
        /// Collects the 2D colliders under the owner, including inactive ones.
        /// </summary>
        public void Gather(Component owner)
        {
            _colliders.Clear();
            owner.GetComponentsInChildren(true, _colliders);
        }

        public bool Contains(Collider2D collider) => _colliders.Contains(collider);
    }

    /// <summary>
    /// Helpers shared by the Physics2D support components.
    /// </summary>
    internal static class Physics2DQueryUtility
    {
        /// <summary>
        /// Creates a filter that hits non-trigger colliders on the given layers.
        /// </summary>
        public static ContactFilter2D CreateEnvironmentFilter(LayerMask layer)
        {
            var filter = new ContactFilter2D
            {
                useTriggers = false,
            };
            filter.SetLayerMask(layer);
            return filter;
        }

        /// <summary>
        /// Finds the closest hit, ignoring the character's own colliders and hits that started overlapping
        /// (distance 0, which means the query started inside the collider).
        /// </summary>
        public static bool ClosestHit(RaycastHit2D[] hits, int count, float maxDistance,
            OwnCollider2DCache ownColliders, out RaycastHit2D closestHit)
        {
            return ClosestHit(hits, count, maxDistance, ownColliders, OneWayMode.Block, 0, out closestHit);
        }

        /// <summary>
        /// Finds the closest hit like <see cref="ClosestHit(RaycastHit2D[], int, float, OwnCollider2DCache, out RaycastHit2D)"/>,
        /// and treats one-way platforms (<see cref="Modifier.OneWayPlatform2D"/>) as the mode says.
        /// </summary>
        /// <param name="feetY">The height of the character's feet. Used by <see cref="OneWayMode.StandOnly"/>.</param>
        public static bool ClosestHit(RaycastHit2D[] hits, int count, float maxDistance,
            OwnCollider2DCache ownColliders, OneWayMode oneWayMode, float feetY, out RaycastHit2D closestHit)
        {
            var min = maxDistance;
            closestHit = default;
            var isHit = false;

            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.distance <= 0 || hit.distance > min ||
                    ownColliders.Contains(hit.collider))
                    continue;

                if (oneWayMode != OneWayMode.Block && IsPassedThrough(hit, oneWayMode, feetY))
                    continue;

                min = hit.distance;
                closestHit = hit;
                isHit = true;
            }

            return isHit;
        }

        /// <summary>
        /// True if the hit is a one-way platform that the character passes through.
        /// </summary>
        private static bool IsPassedThrough(in RaycastHit2D hit, OneWayMode oneWayMode, float feetY)
        {
            if (Modifier.OneWayPlatform2D.TryGet(hit.collider, out var platform) == false)
                return false;

            if (oneWayMode == OneWayMode.Ignore)
                return true;

            // Stand only on the top surface, and only while the feet are above it.
            return hit.normal.y <= 0 || platform.CanStandOn(feetY) == false;
        }
    }

    /// <summary>
    /// How a query treats one-way platforms (<see cref="Modifier.OneWayPlatform2D"/>).
    /// </summary>
    internal enum OneWayMode
    {
        /// <summary>Treat them as ordinary colliders.</summary>
        Block,

        /// <summary>Hit only their top surface, and only while the character's feet are above it.</summary>
        StandOnly,

        /// <summary>Ignore them.</summary>
        Ignore,
    }
}
