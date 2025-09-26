using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class World : MonoBehaviour
{
    // Player
    public GameObject playerPrefab;
    private GameObject player;
    private Vector3Int playerChunkCoordinates;

    // World
    int loadRadius = 10;
    int renderDistance = 9;

    // Chunk
    public GameObject chunkPrefab;
    //private Dictionary<Vector3Int, GameObject> chunkObjectCache = new Dictionary<Vector3Int, GameObject>();
    public Dictionary<Vector3Int, Chunk> ChunkCache = new Dictionary<Vector3Int, Chunk>();
    private List<Vector3Int> requiredChunkPositions = new List<Vector3Int>();

    void Awake()
    {
        Game.World = this;
    }
    void Start()
    {
        player = Instantiate(playerPrefab, new Vector3(0f, 0f, 0f), transform.rotation);
        player.GetComponent<PlayerController>().Init(this);
        playerChunkCoordinates = Chunk.PositionToCoordinates(player.transform.position);
        UpdateChunkDataCache();
        UpdateRequiredChunkObjects();
        StartCoroutine(ManageChunkObjectsCoroutine());
    }

    void Update()
    {
        var currentChunk = Chunk.PositionToCoordinates(player.transform.position);
        if (playerChunkCoordinates != currentChunk)
        {
            playerChunkCoordinates = currentChunk;
            UpdateChunkDataCache();
            UpdateRequiredChunkObjects();
        }
    }
}
