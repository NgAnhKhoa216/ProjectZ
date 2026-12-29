using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>What flies out of a bin or off a tree. Every computer has its own.</summary>
    internal static class Trash
    {
        private const int Pieces = 18;
        private const float Seconds = 25f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // Paper, bottles, cans, cardboard and bags: size and colour.
        private static readonly (Vector3 Size, Color Color)[] Kinds =
        {
            (new Vector3(0.22f, 0.015f, 0.28f), new Color(0.85f, 0.84f, 0.78f)),
            (new Vector3(0.07f, 0.24f, 0.07f), new Color(0.2f, 0.42f, 0.26f)),
            (new Vector3(0.08f, 0.12f, 0.08f), new Color(0.7f, 0.2f, 0.15f)),
            (new Vector3(0.24f, 0.13f, 0.18f), new Color(0.6f, 0.45f, 0.28f)),
            (new Vector3(0.28f, 0.24f, 0.26f), new Color(0.1f, 0.1f, 0.11f))
        };

        // Light wood and bark.
        private static readonly (Vector3 Size, Color Color)[] Chips =
        {
            (new Vector3(0.1f, 0.03f, 0.05f), new Color(0.85f, 0.68f, 0.44f)), (new Vector3(0.07f, 0.03f, 0.07f), new Color(0.75f, 0.56f, 0.34f)),
            (new Vector3(0.12f, 0.04f, 0.05f), new Color(0.36f, 0.27f, 0.2f))
        };

        /// <param name="place">Of the bin.</param>
        /// <param name="velocity">Of the car that hit it.</param>
        /// <param name="look">Lends its material.</param>
        public static void Throw(Vector3 place, Vector3 velocity, Renderer look) =>
            Scatter(Kinds, Pieces, place + Vector3.up * 0.5f, velocity, look, Seconds);

        /// <summary>What an axe strikes out of a tree.</summary>
        public static void ThrowChips(Vector3 place, Vector3 way, Renderer look) => Scatter(Chips, 7, place, way * 2f, look, 5f);

        private static void Scatter((Vector3 Size, Color Color)[] kinds, int count, Vector3 place, Vector3 velocity, Renderer look, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                (Vector3 size, Color color) = kinds[i % kinds.Length];
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Trash";
                piece.layer = LooseProp.DebrisLayer;
                piece.transform.SetPositionAndRotation(place + Random.insideUnitSphere * 0.25f, Random.rotation);
                piece.transform.localScale = size * Random.Range(0.8f, 1.2f);
                var renderer = piece.GetComponent<Renderer>();
                renderer.sharedMaterial = look.sharedMaterial;
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColor, color);
                renderer.SetPropertyBlock(block);
                var body = piece.AddComponent<Rigidbody>();
                body.mass = 0.3f;
                body.AddForce(velocity * Random.Range(0.3f, 0.9f) + Random.insideUnitSphere * 3f + Vector3.up * Random.Range(2.5f, 6f), ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * 14f, ForceMode.VelocityChange);
                Object.Destroy(piece, seconds);
            }
        }
    }
}
