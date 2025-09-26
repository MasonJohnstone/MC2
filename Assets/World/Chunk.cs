using UnityEngine;
using System.Collections.Generic;

public class Chunk
{
    // global
    public static int Size = 16;

    // per
    public Voxel[,,] Voxels;
    public Vector3Int Coordinates;
    public GameObject Object;

    public Chunk(Voxel[,,] Voxels, Vector3Int Coordinates, GameObject Object)
    {
        this.Voxels = Voxels;
        this.Coordinates = Coordinates;
        this.Object = Object;
    }
    
    public void Update(Voxel[,,] voxels)
    {
        this.Voxels = voxels;
    }

    public static Vector3Int PositionToCoordinates(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / (Chunk.Size * Voxel.Size));
        int y = Mathf.FloorToInt(position.y / (Chunk.Size * Voxel.Size));
        int z = Mathf.FloorToInt(position.z / (Chunk.Size * Voxel.Size));
        return new Vector3Int(x, y, z);
    }

    public void GenerateMesh()
    {
        List<Vector3> chunkVertices = new List<Vector3>();
        List<int> chunkTriangles = new List<int>();
        int offset = 0;
        
        for (int voxelPositionX = 0; voxelPositionX < Chunk.Size; voxelPositionX++)
        {
            for (int voxelPositionY = 0; voxelPositionY < Chunk.Size; voxelPositionY++)
            {
                for (int voxelPositionZ = 0; voxelPositionZ < Chunk.Size; voxelPositionZ++)
                {
                    bool[,,] neighborhood = new bool[3, 3, 3];
                    for (int offsetX = -1; offsetX <= 1; offsetX++)
                    {
                        for (int offsetY = -1; offsetY <= 1; offsetY++)
                        {
                            for (int offsetZ = -1; offsetZ <= 1; offsetZ++)
                            {
                                neighborhood[offsetX + 1, offsetY + 1, offsetZ + 1] = GetOccupation(voxelPositionX + offsetX, voxelPositionY + offsetY, voxelPositionZ + offsetZ);
                            }
                        }
                    }

                    // Per-voxel mesh accumulation
                    List<Vector3> cubeVertices = new List<Vector3>();
                    List<int> cubeTriangles = new List<int>();

                    // Call your NormalCubes with the 3x3x3 neighborhood
                    // Update your signature to something like:
                    //   void Generate(int x, int y, int z, bool[,,] neighborhood, List<Vector3> verts, List<int> tris)
                    Voxel.GenerateMesh(new Vector3Int(voxelPositionX, voxelPositionY, voxelPositionZ), neighborhood, cubeVertices, cubeTriangles);

                    // Scale vertices to world size
                    for (int i = 0; i < cubeVertices.Count; i++)
                        cubeVertices[i] *= Voxel.Size;

                    // Append to chunk buffers
                    chunkVertices.AddRange(cubeVertices);
                    for (int i = 0; i < cubeTriangles.Count; i++)
                        chunkTriangles.Add(cubeTriangles[i] + offset);

                    offset += cubeVertices.Count;
                }
            }
        }

        // Mesh setup
        MeshFilter meshFilter = Object.GetComponent<MeshFilter>() ?? Object.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = Object.GetComponent<MeshRenderer>() ?? Object.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.indexFormat = (chunkVertices.Count > 65000) ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(chunkVertices);
        mesh.SetTriangles(chunkTriangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.sharedMesh = mesh;

        // Collider
        // GOOD: respects Unity's fake-null
        var meshCollider = Object.GetComponent<MeshCollider>();
        if (!meshCollider)            // uses Unity's overloaded null
            meshCollider = Object.AddComponent<MeshCollider>();
    }

    bool GetOccupation(int x, int y, int z)
    {
        if (x >= 0 && x < Chunk.Size && y >= 0 && y < Chunk.Size && z >= 0 && z < Chunk.Size)
        {
            // Within bounds of this chunk
            Voxel voxel = Voxels[x, y, z];
            return voxel.id == 1;
        }
        else
        {
            // Which neighboring chunk to read from?
            Vector3Int neighborOffset = new Vector3Int(
                x < 0 ? -1 : x >= Chunk.Size ? 1 : 0,
                y < 0 ? -1 : y >= Chunk.Size ? 1 : 0,
                z < 0 ? -1 : z >= Chunk.Size ? 1 : 0
            );

            Vector3Int neighborPosition = Coordinates + neighborOffset;

            // If neighbor chunk exists, sample it
            if (Game.World.ChunkCache.TryGetValue(neighborPosition, out Chunk neighborChunk))
            {
                int localX = (x + Chunk.Size) % Chunk.Size;
                int localY = (y + Chunk.Size) % Chunk.Size;
                int localZ = (z + Chunk.Size) % Chunk.Size;

                Voxel voxel = neighborChunk.Voxels[localX, localY, localZ];
                return voxel.id == 1;
            }

            // If no neighbor chunk loaded, treat as empty
            return false;
        }
    }
}
