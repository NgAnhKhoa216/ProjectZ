using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>An arm or leg that flies away and lies around for a while. Every computer has its own.</summary>
    internal static class Gib
    {
        private const float Seconds = 20f;

        // The same shape is cut out of a body only once.
        private static readonly Dictionary<(Mesh, Bone), Mesh> Shapes = new Dictionary<(Mesh, Bone), Mesh>();

        /// <param name="skin">The body that loses it.</param>
        /// <param name="joint">The shoulder or hip.</param>
        /// <param name="upper">Its bone. The one after it comes along.</param>
        /// <param name="way">Where it flies.</param>
        public static void Throw(SkinnedMeshRenderer skin, Transform joint, Bone upper, Vector3 way)
        {
            Mesh shape = ShapeOf(skin.sharedMesh, upper);
            var part = new GameObject("Limb") { layer = LooseProp.DebrisLayer };
            part.transform.SetPositionAndRotation(joint.position, joint.rotation);
            part.transform.localScale = joint.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = shape;
            part.AddComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
            var box = part.AddComponent<BoxCollider>();
            box.center = shape.bounds.center;
            box.size = shape.bounds.size;
            var body = part.AddComponent<Rigidbody>();
            body.mass = 6f;
            body.AddForce(way * Random.Range(1.5f, 3f) + Vector3.up * Random.Range(2f, 3.5f), ForceMode.VelocityChange);
            body.AddTorque(Random.insideUnitSphere * 9f, ForceMode.VelocityChange);
            Object.Destroy(part, Seconds);
        }

        private static Mesh ShapeOf(Mesh whole, Bone upper)
        {
            if (Shapes.TryGetValue((whole, upper), out Mesh known) && known != null) return known;
            // The bind pose moves the joint to the middle.
            Vector3 joint = whole.bindposes[(int)upper].GetColumn(3);
            BoneWeight[] weights = whole.boneWeights;
            Vector3[] corners = whole.vertices, normals = whole.normals;
            Vector2[] uvs = whole.uv;
            int[] all = whole.triangles;
            var vertices = new List<Vector3>();
            var turned = new List<Vector3>();
            var colors = new List<Vector2>();
            var triangles = new List<int>();
            foreach (int corner in all)
            {
                int bone = weights[corner].boneIndex0;
                if (bone != (int)upper && bone != (int)upper + 1) continue;
                triangles.Add(vertices.Count);
                vertices.Add(corners[corner] + joint);
                turned.Add(normals[corner]);
                colors.Add(uvs[corner]);
            }

            var shape = new Mesh { name = $"{whole.name} {upper}" };
            shape.SetVertices(vertices);
            shape.SetNormals(turned);
            shape.SetUVs(0, colors);
            shape.SetTriangles(triangles, 0);
            shape.RecalculateBounds();
            Shapes[(whole, upper)] = shape;
            return shape;
        }
    }
}
