using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The few shapes a box cannot be: a gable, a trunk that tapers, a lump of leaves. Built in
    /// code and kept, so two trees of the same kind share one mesh instead of one each.
    /// </summary>
    public static class Meshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static bool Known(string key, out Mesh found) => Cache.TryGetValue(key, out found) && found != null;

        static Mesh Keep(string key, Mesh mesh)
        {
            mesh.name = "WW_" + key;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// A gable: the triangle that closes the end of a pitched roof. One unit wide and one
        /// unit high, so the object's own scale decides the real size.
        /// </summary>
        public static Mesh Gable()
        {
            Mesh found;
            if (Known("gable", out found)) return found;

            var mesh = new Mesh();

            var points = new[]
            {
                // Front face.
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0f, 0.5f, -0.5f),
                // Back face.
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0f, 0.5f, 0.5f)
            };

            var uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f)
            };

            var faces = new[]
            {
                0, 2, 1,       // front
                3, 4, 5,       // back
                0, 1, 4, 0, 4, 3,   // bottom
                1, 2, 5, 1, 5, 4,   // right slope
                2, 0, 3, 2, 3, 5    // left slope
            };

            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = faces;

            return Keep("gable", mesh);
        }

        /// <summary>
        /// A trunk: a cylinder that is thinner at the top than at the bottom, which is the one
        /// thing that keeps a tree from looking like a pipe. One unit tall, standing on zero.
        /// </summary>
        public static Mesh Trunk(float topShare, int sides = 10)
        {
            string key = "trunk_" + topShare.ToString("0.00") + "_" + sides;

            Mesh found;
            if (Known(key, out found)) return found;

            var mesh = new Mesh();

            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();

            for (int i = 0; i <= sides; i++)
            {
                float turn = i / (float)sides * Mathf.PI * 2f;
                float x = Mathf.Cos(turn);
                float z = Mathf.Sin(turn);

                points.Add(new Vector3(x * 0.5f, 0f, z * 0.5f));
                points.Add(new Vector3(x * 0.5f * topShare, 1f, z * 0.5f * topShare));

                uv.Add(new Vector2(i / (float)sides * 3f, 0f));
                uv.Add(new Vector2(i / (float)sides * 3f, 1f));
            }

            for (int i = 0; i < sides; i++)
            {
                int at = i * 2;

                faces.Add(at);
                faces.Add(at + 1);
                faces.Add(at + 2);

                faces.Add(at + 1);
                faces.Add(at + 3);
                faces.Add(at + 2);
            }

            // A cap on each end. A standing trunk never shows its foot, but a log lying on a
            // stack shows both, and an open end is a black star with the inside of the far
            // side in it. The caps get their own points on one spot of the picture, because
            // bark running across the end makes it look painted on instead of cut.
            for (int end = 0; end < 2; end++)
            {
                float y = end == 0 ? 0f : 1f;
                float share = end == 0 ? 1f : topShare;

                int middle = points.Count;
                points.Add(new Vector3(0f, y, 0f));
                uv.Add(new Vector2(0.5f, 0.5f));

                for (int i = 0; i <= sides; i++)
                {
                    float turn = i / (float)sides * Mathf.PI * 2f;

                    points.Add(new Vector3(Mathf.Cos(turn) * 0.5f * share, y,
                                           Mathf.Sin(turn) * 0.5f * share));
                    uv.Add(new Vector2(0.5f, 0.5f));
                }

                for (int i = 0; i < sides; i++)
                {
                    faces.Add(middle);
                    faces.Add(middle + (end == 0 ? i + 2 : i + 1));
                    faces.Add(middle + (end == 0 ? i + 1 : i + 2));
                }
            }

            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);

            return Keep(key, mesh);
        }

        /// <summary>
        /// A cone, standing on its base: one skirt of a fir. Rough around the edge, so a
        /// stack of them has branches and not steps.
        /// </summary>
        public static Mesh Cone(int sides = 11)
        {
            string key = "cone_" + sides;

            Mesh found;
            if (Known(key, out found)) return found;

            var mesh = new Mesh();

            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();

            points.Add(new Vector3(0f, 1f, 0f));
            uv.Add(new Vector2(0.5f, 1f));

            for (int i = 0; i <= sides; i++)
            {
                float turn = i / (float)sides * Mathf.PI * 2f;

                // Every second point drops a little, which is what makes a skirt of branches.
                float droop = i % 2 == 0 ? 0f : -0.08f;
                float reach = i % 2 == 0 ? 0.5f : 0.44f;

                points.Add(new Vector3(Mathf.Cos(turn) * reach, droop, Mathf.Sin(turn) * reach));
                uv.Add(new Vector2(i / (float)sides * 2f, 0f));
            }

            for (int i = 1; i <= sides; i++)
            {
                faces.Add(0);
                faces.Add(i + 1);
                faces.Add(i);
            }

            // The underside, so the sky does not shine through from below.
            int middle = points.Count;
            points.Add(new Vector3(0f, -0.02f, 0f));
            uv.Add(new Vector2(0.5f, 0.5f));

            for (int i = 1; i <= sides; i++)
            {
                faces.Add(middle);
                faces.Add(i);
                faces.Add(i + 1);
            }

            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);

            return Keep(key, mesh);
        }

        /// <summary>
        /// A lump: a ball with its points pushed in and out, which reads as a mass of leaves
        /// where a ball reads as a lollipop. The seed decides the shape and keeps it.
        /// </summary>
        public static Mesh Lump(int seed, float rough = 0.26f)
        {
            string key = "lump_" + seed + "_" + rough.ToString("0.00");

            Mesh found;
            if (Known(key, out found)) return found;

            // Unity's own ball, borrowed once and then let go.
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var source = ball.GetComponent<MeshFilter>().sharedMesh;

            var mesh = new Mesh();
            var points = source.vertices;

            for (int i = 0; i < points.Length; i++)
            {
                var at = points[i];

                // Three waves over the ball, which is enough to look grown and not dented.
                float push = Mathf.Sin(at.x * 7.3f + seed) * Mathf.Cos(at.y * 6.1f - seed) +
                             Mathf.Sin(at.z * 5.7f + seed * 0.5f);

                points[i] = at * (1f + push * rough * 0.5f);
            }

            mesh.vertices = points;
            mesh.uv = source.uv;
            mesh.triangles = source.triangles;

            Object.Destroy(ball);

            return Keep(key, mesh);
        }

        /// <summary>Hangs a built mesh on a new object, without a collider.</summary>
        public static GameObject Shape(Transform parent, string name, Mesh mesh, Vector3 at,
                                       Vector3 size, Material material, Quaternion? turn = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn ?? Quaternion.identity;
            go.transform.localScale = size;

            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            Materials.Tile(go, size);
            return go;
        }
    }
}
