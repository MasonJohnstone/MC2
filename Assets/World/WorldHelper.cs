using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class World : MonoBehaviour
{
    void UpdateChunkDataCache()
    {
        HashSet<Vector3Int> requiredChunks = new HashSet<Vector3Int>();

        // Define the positions for chunks to be loaded within the load radius
        for (int x = -loadRadius; x <= loadRadius; x++)
        {
            for (int y = -loadRadius; y <= loadRadius; y++)
            {
                for (int z = -loadRadius; z <= loadRadius; z++)
                {
                    Vector3Int chunkPosition = playerChunkCoordinates + new Vector3Int(x, y, z);
                    requiredChunks.Add(chunkPosition);

                    // If not present, generate and cache in memory (no disk)
                    if (!ChunkCache.ContainsKey(chunkPosition))
                    {
                        var voxelMap = God.GenerateChunkVoxelMap(chunkPosition);
                        var chunk = new Chunk(voxelMap, chunkPosition, null);
                        ChunkCache[chunkPosition] = chunk;
                    }
                }
            }
        }

        // Collect chunks to unload from memory
        List<Vector3Int> chunksToUnload = new List<Vector3Int>();
        foreach (var kvp in ChunkCache)
        {
            if (!requiredChunks.Contains(kvp.Key))
                chunksToUnload.Add(kvp.Key);
        }

        // Remove them from the RAM cache
        foreach (var pos in chunksToUnload)
            ChunkCache.Remove(pos);
    }

    void UpdateRequiredChunkObjects()
    {
        List<Vector3Int> requiredChunks = new List<Vector3Int>();

        for (int x = -renderDistance; x <= renderDistance; x++)
        {
            for (int y = -renderDistance; y <= renderDistance; y++)
            {
                for (int z = -renderDistance; z <= renderDistance; z++)
                {
                    Vector3Int chunkPosition = playerChunkCoordinates + new Vector3Int(x, y, z);
                    requiredChunks.Add(chunkPosition);
                }
            }
        }

        // Sort by distance to player chunk
        requiredChunks.Sort((a, b) =>
            Vector3Int.Distance(playerChunkCoordinates, a).CompareTo(Vector3Int.Distance(playerChunkCoordinates, b))
        );

        requiredChunkPositions = requiredChunks;
    }

    IEnumerator ManageChunkObjectsCoroutine()
    {
        while (true)
        {
            List<Vector3Int> chunksToUnload = new List<Vector3Int>();

            // Mark chunk GameObjects that are no longer required
            foreach (var kvp in ChunkCache)
            {
                if (!requiredChunkPositions.Contains(kvp.Key))
                    chunksToUnload.Add(kvp.Key);
            }

            // Destroy at most one per iteration to avoid spikes (tweak if you want)
            foreach (var chunkCoordinate in chunksToUnload)
            {
                if (ChunkCache.TryGetValue(chunkCoordinate, out Chunk chunk))
                {
                    Destroy(chunk.Object);
                    ChunkCache.Remove(chunkCoordinate);
                    yield return null;
                }
            }

            int chunksCreated = 0;

            // Create required chunks up to a limit per tick, in proximity order
            foreach (var chunkCoordinate in requiredChunkPositions)
            {
                if (ChunkCache[chunkCoordinate].Object == null && chunksCreated < 1)
                {
                    float worldChunkSize = Chunk.Size * Voxel.Size;

                    GameObject chunkObject = Instantiate(chunkPrefab);
                    chunkObject.transform.position = new Vector3(
                        chunkCoordinate.x * worldChunkSize + Voxel.Size / 2f,
                        chunkCoordinate.y * worldChunkSize + Voxel.Size / 2f,
                        chunkCoordinate.z * worldChunkSize + Voxel.Size / 2f
                    );
                    chunkObject.name = $"Chunk_{chunkCoordinate}";

                    if (ChunkCache.TryGetValue(chunkCoordinate, out var data))
                    {
                        ChunkCache[chunkCoordinate].GenerateMesh();
                        ChunkCache[chunkCoordinate].Object = chunkObject;
                        chunksCreated++;
                    }

                    yield return null;
                }
            }

            yield return new WaitForSeconds(0.5f);
        }
    }

    public void UpdateChunk(Chunk chunk, Voxel[,,] voxelMap)
    {
        // Update the data for this chunk
        chunk.Update(voxelMap);

        // Refresh this chunk and all neighbors' render meshes + colliders
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    var pos = chunk.Coordinates + new Vector3Int(x, y, z);
                    RefreshChunkObject(pos);
                }
            }
        }
    }

    // Add this helper to WorldController
    void RefreshChunkObject(Vector3Int coordinates)
    {
        if (!ChunkCache.TryGetValue(coordinates, out var chunk) || chunk.Object == null) return;
        if (!ChunkCache.TryGetValue(coordinates, out var data)) return;

        // (Re)build the render mesh
        ChunkCache[coordinates].GenerateMesh();

        // Push that mesh onto the collider
        var mf = chunk.Object.GetComponent<MeshFilter>();
        var mc = chunk.Object.GetComponent<MeshCollider>();
        if (mc == null) mc = chunk.Object.AddComponent<MeshCollider>();

        // Force collider to update by clearing first
        mc.sharedMesh = null;
        if (mf != null && mf.sharedMesh != null)
            mc.sharedMesh = mf.sharedMesh;
    }

    public Voxel GetVoxelAtPosition(Vector3Int position)
    {
        return new Voxel();
    }

    public Chunk GetChunkAtPosition(Vector3Int chunkPosition)
    {
        ChunkCache.TryGetValue(chunkPosition, out var chunk);
        return chunk;
    }

    public static Vector3Int playerChunkCoordinates(Vector3 playerPosition)
    {
        return Chunk.PositionToCoordinates(playerPosition);
    }
}
