using UnityEngine;

namespace TheWorld
{
    public static class TheWorldFullscreenMesh
    {
        private static Mesh mesh;

        public static Mesh Mesh
        {
            get
            {
                if (mesh == null)
                {
                    mesh = new Mesh
                    {
                        name = "TheWorld_FullscreenPlane",
                        vertices = new[]
                        {
                            new Vector3(-0.5f, 0f, -0.5f),
                            new Vector3(-0.5f, 0f, 0.5f),
                            new Vector3(0.5f, 0f, 0.5f),
                            new Vector3(0.5f, 0f, -0.5f)
                        },
                        uv = new[]
                        {
                            new Vector2(0f, 0f),
                            new Vector2(0f, 1f),
                            new Vector2(1f, 1f),
                            new Vector2(1f, 0f)
                        },
                        triangles = new[] { 0, 1, 2, 0, 2, 3 }
                    };
                    mesh.RecalculateBounds();
                }

                return mesh;
            }
        }
    }
}
