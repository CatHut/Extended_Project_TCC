using UnityEngine;

namespace Unity.TinyCharacterController.Modifier
{
    /// <summary>
    /// Marks a 2D collider as a one-way platform for the 2D character components
    /// (CharacterBrain2D, GroundCheck2D, HeadContactCheck2D).
    ///
    /// The character passes through the platform from the sides and from below, and can stand on its top surface.
    /// The platform blocks the character only while the character's feet are above the top surface
    /// (minus <see cref="Tolerance"/>). The top surface is the top of the collider's bounds,
    /// so rotated platforms and slopes are not supported.
    ///
    /// Add this component to the GameObject that has the Collider2D.
    /// To make the character ride a moving one-way platform, also add MovePlatform to the platform
    /// and MoveWithPlatform to the character.
    /// Unity's PlatformEffector2D does not affect the 2D character components, because they use Physics2D queries,
    /// not the physics simulation.
    /// </summary>
    [AddComponentMenu("TCC/Gimmick/" + nameof(OneWayPlatform2D))]
    [DisallowMultipleComponent]
    public class OneWayPlatform2D : MonoBehaviour
    {
        /// <summary>
        /// How far below the top surface the character's feet can be and still stand on the platform.
        /// </summary>
        [SerializeField, Range(0f, 0.5f)]
        private float _tolerance = 0.05f;

        private Collider2D _collider;
        private float _previousTop;
        private bool _hasPreviousTop;

        /// <summary>
        /// How far below the top surface the character's feet can be and still stand on the platform.
        /// </summary>
        public float Tolerance
        {
            get => _tolerance;
            set => _tolerance = Mathf.Max(0f, value);
        }

        /// <summary>
        /// The height of the top surface (the top of the collider's bounds).
        /// </summary>
        public float Top => Collider != null ? Collider.bounds.max.y : transform.position.y;

        private Collider2D Collider
        {
            get
            {
                if (_collider == null)
                    TryGetComponent(out _collider);
                return _collider;
            }
        }

        /// <summary>
        /// True if a character whose feet are at <paramref name="feetY"/> stands on the platform
        /// instead of passing through it.
        ///
        /// The lower of the current top surface and the top surface at the end of the previous frame is used,
        /// so that the character does not fall through a platform that has just moved up into its feet.
        /// </summary>
        /// <param name="feetY">The height of the character's feet.</param>
        public bool CanStandOn(float feetY)
        {
            var top = Top;
            if (_hasPreviousTop)
                top = Mathf.Min(top, _previousTop);
            return feetY >= top - _tolerance;
        }

        /// <summary>
        /// Gets the enabled one-way platform of the collider.
        /// </summary>
        internal static bool TryGet(Collider2D collider, out OneWayPlatform2D platform)
        {
            return collider.TryGetComponent(out platform) && platform.isActiveAndEnabled;
        }

        private void OnEnable()
        {
            _hasPreviousTop = false;
        }

        private void LateUpdate()
        {
            // The bounds of a disabled collider are empty. Do not keep them as the previous top surface.
            var current = Collider;
            _hasPreviousTop = current != null && current.enabled;
            if (_hasPreviousTop)
                _previousTop = current.bounds.max.y;
        }
    }
}
