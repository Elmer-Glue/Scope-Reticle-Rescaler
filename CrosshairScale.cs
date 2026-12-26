using RenderStackStructure.CrosshairFeatureStructure;

namespace ScopeReticleRescaler
{
    /// <summary>
    /// Adjustable scopes: the game renders ScopeReticle.Mesh in CrosshairFeature using its _scale field.
    /// The vanilla value is put back before the game writes it again and multiplied afterwards,
    /// so the multiplier can never stack, even if the game skips a write.
    /// </summary>
    internal static class CrosshairScale
    {
        private static CrosshairOpticController _controller;
        private static CrosshairFeature _feature;
        private static bool _applied;
        private static float _vanilla;
        private static float _written;

        public static void SetController(CrosshairOpticController controller)
        {
            _controller = controller;
            _feature = null;
        }

        private static CrosshairFeature Feature()
        {
            if (_feature == null) _feature = _controller?._feature?.TryCast<CrosshairFeature>();
            return _feature;
        }

        public static void Restore()
        {
            if (!_applied) return;
            _applied = false;
            var feature = Feature();
            // only undo our own write; anything else is already a fresh vanilla value
            if (feature != null && feature._scale == _written) feature._scale = _vanilla;
        }

        public static void Apply(float multiplier)
        {
            Restore();
            var feature = Feature();
            if (feature == null) return;
            _vanilla = feature._scale;
            _written = _vanilla * multiplier;
            feature._scale = _written;
            _applied = true;
        }

        /// <summary>Current state, for the log.</summary>
        public static string Describe()
        {
            return _applied ? "scale " + _vanilla.ToString("F4") + " -> " + _written.ToString("F4") : "not scaled";
        }
    }
}
