using UnityEngine;
using System.Collections.Generic;

public struct Chunk
{
    // global
    public static int Size;

    // per
    public Voxel[,,] voxelMap;
    public Vector3Int chunkPosition;

    public Chunk(Voxel[,,] voxelMap, Vector3Int chunkPosition)
    {
        this.voxelMap = voxelMap;
        this.chunkPosition = chunkPosition;
    }
    
    public void Update(Voxel[,,] voxelMap)
    {
        this.voxelMap = voxelMap;
    }


    public static class ChunkRenderer
    {
        public static void Generate(World world, Chunk chunkData, GameObject chunkObject)
        {
            List<Vector3> chunkVertices = new List<Vector3>();
            List<int> chunkTriangles = new List<int>();
            int offset = 0;

            int chunkSize = Chunk.Size;
            float voxelSize = Voxel.Size;

            bool GetOccupation(int x, int y, int z)
            {
                if (x >= 0 && x < chunkSize && y >= 0 && y < chunkSize && z >= 0 && z < chunkSize)
                {
                    // Within bounds of this chunk
                    Voxel voxel = chunkData.voxelMap[x, y, z];
                    return voxel.id == 1;
                }
                else
                {
                    // Which neighboring chunk to read from?
                    Vector3Int neighborOffset = new Vector3Int(
                        x < 0 ? -1 : x >= chunkSize ? 1 : 0,
                        y < 0 ? -1 : y >= chunkSize ? 1 : 0,
                        z < 0 ? -1 : z >= chunkSize ? 1 : 0
                    );

                    Vector3Int neighborPosition = chunkData.chunkPosition + neighborOffset;

                    // If neighbor chunk exists, sample it
                    if (world.chunkDataCache.TryGetValue(neighborPosition, out Chunk neighborChunk))
                    {
                        int localX = (x + chunkSize) % chunkSize;
                        int localY = (y + chunkSize) % chunkSize;
                        int localZ = (z + chunkSize) % chunkSize;

                        Voxel voxel = neighborChunk.voxelMap[localX, localY, localZ];
                        return voxel.id == 1;
                    }

                    // If no neighbor chunk loaded, treat as empty
                    return false;
                }
            }

            // Loop through all voxels in the voxel map
            for (int vmx = 0; vmx < chunkSize; vmx++)
            {
                for (int vmy = 0; vmy < chunkSize; vmy++)
                {
                    for (int vmz = 0; vmz < chunkSize; vmz++)
                    {
                        // Build a 3x3x3 neighborhood of occupancy around (vmx, vmy, vmz)
                        // neighborhood[1,1,1] is the current voxel; [0..2] are offsets -1..+1 in each axis
                        bool[,,] neighborhood = new bool[3, 3, 3];
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                for (int dz = -1; dz <= 1; dz++)
                                {
                                    neighborhood[dx + 1, dy + 1, dz + 1] = GetOccupation(vmx + dx, vmy + dy, vmz + dz);
                                }
                            }
                        }

                        // Per-voxel mesh accumulation
                        List<Vector3> cubeVertices = new List<Vector3>();
                        List<int> cubeTriangles = new List<int>();

                        // Call your NormalCubes with the 3x3x3 neighborhood
                        // Update your signature to something like:
                        //   void Generate(int x, int y, int z, bool[,,] neighborhood, List<Vector3> verts, List<int> tris)
                        Voxel.Mesh.Generate(new Vector3Int(vmx, vmy, vmz), neighborhood, cubeVertices, cubeTriangles);

                        // Scale vertices to world size
                        for (int i = 0; i < cubeVertices.Count; i++)
                            cubeVertices[i] *= voxelSize;

                        // Append to chunk buffers
                        chunkVertices.AddRange(cubeVertices);
                        for (int i = 0; i < cubeTriangles.Count; i++)
                            chunkTriangles.Add(cubeTriangles[i] + offset);

                        offset += cubeVertices.Count;
                    }
                }
            }

            // Mesh setup
            MeshFilter meshFilter = chunkObject.GetComponent<MeshFilter>() ?? chunkObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = chunkObject.GetComponent<MeshRenderer>() ?? chunkObject.AddComponent<MeshRenderer>();

            Mesh mesh = new Mesh();
            mesh.indexFormat = (chunkVertices.Count > 65000) ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(chunkVertices);
            mesh.SetTriangles(chunkTriangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            meshFilter.sharedMesh = mesh;

            // Collider
            // GOOD: respects Unity's fake-null
            var meshCollider = chunkObject.GetComponent<MeshCollider>();
            if (!meshCollider)            // uses Unity's overloaded null
                meshCollider = chunkObject.AddComponent<MeshCollider>();
        }
    }
}
