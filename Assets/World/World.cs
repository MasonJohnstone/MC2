using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class World : MonoBehaviour
{
    public GameObject playerPrefab;
    private GameObject player;
    private Vector3Int playerChunkPosition;

    public int chunkSize = 16;
    public float voxelSize = 0.2f;
    int loadRadius = 10;
    int renderDistance = 9;

    public GameObject chunkPrefab;
    private Dictionary<Vector3Int, GameObject> chunkObjectCache = new Dictionary<Vector3Int, GameObject>();
    public Dictionary<Vector3Int, Chunk> chunkDataCache = new Dictionary<Vector3Int, Chunk>();
    ChunkRenderer chunkRenderer;
    private List<Vector3Int> requiredChunkPositions = new List<Vector3Int>();

    void Start()
    {
        player = Instantiate(playerPrefab, new Vector3(0f, 0f, 0f), transform.rotation);
        player.GetComponent<PlayerController>().Init(this);
        chunkRenderer = new ChunkRenderer(this);

        // update stored player chunk pos
        playerChunkPosition = GetChunkPosition(player.transform.position);
        // update chunks to be loaded as runtime variables
        UpdateChunkDataCache();
        UpdateRequiredChunkObjects();
        StartCoroutine(ManageChunkObjectsCoroutine());
    }

    void Update()
    {
        // if player stored chunk pos different to actual chunk pos
        var currentChunk = GetChunkPosition(player.transform.position);
        if (playerChunkPosition != currentChunk)
        {
            // update stored player chunk pos
            playerChunkPosition = currentChunk;
            // update chunks to be loaded as runtime variables
            UpdateChunkDataCache();
            UpdateRequiredChunkObjects();
        }
    }

    public Vector3Int GetChunkPosition(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / (chunkSize * voxelSize));
        int y = Mathf.FloorToInt(position.y / (chunkSize * voxelSize));
        int z = Mathf.FloorToInt(position.z / (chunkSize * voxelSize));
        return new Vector3Int(x, y, z);
    }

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
                    Vector3Int chunkPosition = playerChunkPosition + new Vector3Int(x, y, z);
                    requiredChunks.Add(chunkPosition);

                    // If not present, generate and cache in memory (no disk)
                    if (!chunkDataCache.ContainsKey(chunkPosition))
                    {
                        var voxelMap = GenerateChunkVoxelMap(100f, 0.05f, 0.1f, 0.5f, chunkPosition);
                        var chunk = new Chunk(voxelMap, chunkPosition);
                        chunkDataCache[chunkPosition] = chunk;
                    }
                }
            }
        }

        // Collect chunks to unload from memory
        List<Vector3Int> chunksToUnload = new List<Vector3Int>();
        foreach (var kvp in chunkDataCache)
        {
            if (!requiredChunks.Contains(kvp.Key))
                chunksToUnload.Add(kvp.Key);
        }

        // Remove them from the RAM cache
        foreach (var pos in chunksToUnload)
            chunkDataCache.Remove(pos);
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
                    Vector3Int chunkPosition = playerChunkPosition + new Vector3Int(x, y, z);
                    requiredChunks.Add(chunkPosition);
                }
            }
        }

        // Sort by distance to player chunk
        requiredChunks.Sort((a, b) =>
            Vector3Int.Distance(playerChunkPosition, a).CompareTo(Vector3Int.Distance(playerChunkPosition, b))
        );

        requiredChunkPositions = requiredChunks;
    }

    IEnumerator ManageChunkObjectsCoroutine()
    {
        while (true)
        {
            List<Vector3Int> chunksToUnload = new List<Vector3Int>();

            // Mark chunk GameObjects that are no longer required
            foreach (var kvp in chunkObjectCache)
            {
                if (!requiredChunkPositions.Contains(kvp.Key))
                    chunksToUnload.Add(kvp.Key);
            }

            // Destroy at most one per iteration to avoid spikes (tweak if you want)
            foreach (var chunkPosition in chunksToUnload)
            {
                if (chunkObjectCache.TryGetValue(chunkPosition, out GameObject chunkObject))
                {
                    Destroy(chunkObject);
                    chunkObjectCache.Remove(chunkPosition);
                    yield return null;
                }
            }

            int chunksCreated = 0;

            // Create required chunks up to a limit per tick, in proximity order
            foreach (var chunkPosition in requiredChunkPositions)
            {
                if (!chunkObjectCache.ContainsKey(chunkPosition) && chunksCreated < 1)
                {
                    float worldChunkSize = chunkSize * voxelSize;

                    GameObject chunkObject = Instantiate(chunkPrefab);
                    chunkObject.transform.position = new Vector3(
                        chunkPosition.x * worldChunkSize + voxelSize / 2f,
                        chunkPosition.y * worldChunkSize + voxelSize / 2f,
                        chunkPosition.z * worldChunkSize + voxelSize / 2f
                    );
                    chunkObject.name = $"Chunk_{chunkPosition}";

                    if (chunkDataCache.TryGetValue(chunkPosition, out var data))
                    {
                        chunkRenderer.SetMeshData(data, chunkObject);
                        chunkObjectCache[chunkPosition] = chunkObject;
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
                    var pos = chunk.chunkPosition + new Vector3Int(x, y, z);
                    RefreshChunkObject(pos);
                }
            }
        }
    }

    // Add this helper to WorldController
    void RefreshChunkObject(Vector3Int pos)
    {
        if (!chunkObjectCache.TryGetValue(pos, out var go) || go == null) return;
        if (!chunkDataCache.TryGetValue(pos, out var data)) return;

        // (Re)build the render mesh
        chunkRenderer.SetMeshData(data, go);

        // Push that mesh onto the collider
        var mf = go.GetComponent<MeshFilter>();
        var mc = go.GetComponent<MeshCollider>();
        if (mc == null) mc = go.AddComponent<MeshCollider>();

        // Force collider to update by clearing first
        mc.sharedMesh = null;
        if (mf != null && mf.sharedMesh != null)
            mc.sharedMesh = mf.sharedMesh;
    }


    Voxel[,,] GenerateChunkVoxelMap(float terrainHeight, float terrainFrequency, float tunnelFrequency, float tunnelThreshold, Vector3Int chunkPosition)
    {
        Voxel[,,] voxelMap = new Voxel[chunkSize, chunkSize, chunkSize];

        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                float globalX = (x + chunkPosition.x * chunkSize) * voxelSize;
                float globalZ = (z + chunkPosition.z * chunkSize) * voxelSize;
                float terrainHeightAtXZ = Mathf.PerlinNoise(globalX * terrainFrequency, globalZ * terrainFrequency) * terrainHeight;

                for (int y = 0; y < chunkSize; y++)
                {
                    float globalY = (y + chunkPosition.y * chunkSize) * voxelSize;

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

    //Voxel[,,] GenerateChunkVoxelMap(float terrainHeight, float terrainFrequency, float tunnelFrequency, float tunnelThreshold, Vector3Int chunkPosition)
    //{
    //    Voxel[,,] voxelMap = new Voxel[chunkSize, chunkSize, chunkSize];

    //    for (int x = 0; x < chunkSize; x++)
    //    {
    //        for (int y = 0; y < chunkSize; y++)
    //        {
    //            for (int z = 0; z < chunkSize; z++)
    //            {
    //                // Place a single solid voxel at (1,1,1), all others empty
    //                int id = (x == 1 && y == 1 && z == 1) ? 1 : 0;
    //                voxelMap[x, y, z] = new Voxel { id = id };
    //            }
    //        }
    //    }

    //    return voxelMap;
    //}

    public Chunk GetChunkAtPosition(Vector3Int chunkPosition)
    {
        chunkDataCache.TryGetValue(chunkPosition, out var chunk);
        return chunk;
    }
}
