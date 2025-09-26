using UnityEngine;

public static class God
{
    static float terrainHeight = 100f;
    static float terrainFrequency = 0.05f;
    static float tunnelFrequency = 0.1f;
    static float tunnelThreshold = 0.5f;

    public static Voxel[,,] GenerateChunkVoxelMap(Vector3Int chunkPosition)
    {
        Voxel[,,] voxelMap = new Voxel[Chunk.Size, Chunk.Size, Chunk.Size];

        for (int x = 0; x < Chunk.Size; x++)
        {
            for (int z = 0; z < Chunk.Size; z++)
            {
                float globalX = (x + chunkPosition.x * Chunk.Size) * Voxel.Size;
                float globalZ = (z + chunkPosition.z * Chunk.Size) * Voxel.Size;
                float terrainHeightAtXZ = Mathf.PerlinNoise(globalX * terrainFrequency, globalZ * terrainFrequency) * terrainHeight;

                for (int y = 0; y < Chunk.Size; y++)
                {
                    float globalY = (y + chunkPosition.y * Chunk.Size) * Voxel.Size;

                    float heightDensity = Mathf.Clamp01((terrainHeightAtXZ - globalY) / terrainHeight);

                    float tunnelNoise = Mathf.PerlinNoise(globalX * tunnelFrequency, globalY * tunnelFrequency)
                                      * Mathf.PerlinNoise(globalY * tunnelFrequency, globalZ * tunnelFrequency)
                                      * Mathf.PerlinNoise(globalX * tunnelFrequency, globalZ * tunnelFrequency);

                    float tunnelDensity = Mathf.Clamp01((tunnelThreshold - tunnelNoise) / tunnelThreshold);
                    float noise = heightDensity * tunnelDensity;

                    int id = (noise > 0.5f) ? 1 : 0;
                    voxelMap[x, y, z] = new Voxel { id = id };
                }
            }
        }

        return voxelMap;
    }
}
