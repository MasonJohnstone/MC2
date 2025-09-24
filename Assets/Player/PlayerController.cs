using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    World worldController;
    PhysicsController physicsController;
    float tempGravity = 0.5f;
    public GameObject head;
    public GameObject graphics;
    public GameObject cam;

    float moveForce = 4f;
    float jumpForce = 12f;
    bool isAttemptingJump = false;

    float sensitivity = 2f;
    float xRotation = 0f;
    float yRotation = 0f;

    Vector3 groundNormal = Vector3.up;

    bool applyGravity = false;

    // Tweakables for interactions
    const float rayMaxDist = 8f;
    const float epsilon = 0.001f; // small nudge to select the intended voxel

    void Start()
    {
        physicsController = gameObject.GetComponent<PhysicsController>();
        physicsController.Init(0.6f, 1.8f, true, true, new Vector3(0f, 1f, 0f));
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void Init(World _worldController) => worldController = _worldController;
    public void Initialize(World _worldController) => worldController = _worldController;

    void Update()
    {
        // Mouse look
        yRotation += Input.GetAxisRaw("Mouse X") * sensitivity;
        xRotation -= Mathf.Clamp(Input.GetAxisRaw("Mouse Y") * sensitivity, -100f, 100f);
        graphics.transform.localEulerAngles = new Vector3(0f, yRotation, 0f);
        head.transform.localEulerAngles = new Vector3(xRotation, 0f, 0f);

        if (Input.GetKeyDown(KeyCode.Space)) isAttemptingJump = true;

        // BREAK block (LMB) — walk the grid until we hit a solid voxel
        if (Input.GetMouseButtonDown(0))
        {
            if (VoxelRaycast(head.transform.position + new Vector3(0f, 0.225f, 0f),
                             head.transform.forward, rayMaxDist,
                             out var hit))
            {
                // Remove the solid voxel we hit
                if (worldController.chunkDataCache.TryGetValue(hit.chunkPos, out var chunk))
                {
                    var map = chunk.voxelMap;
                    map[hit.local.x, hit.local.y, hit.local.z] = new Voxel { id = 0 };
                    worldController.UpdateChunk(chunk, map);
                }
            }
        }

        // PLACE block (RMB) — place in the empty cell just outside the hit face
        if (Input.GetMouseButtonDown(1))
        {
            if (VoxelRaycast(head.transform.position + new Vector3(0f, 0.225f, 0f),
                             head.transform.forward, rayMaxDist,
                             out var hit))
            {
                // Adjacent empty cell along the outgoing normal
                var placeGlobal = hit.globalIndex + NormalToStep(hit.normal); // integer global voxel index
                if (TryGlobalToChunkLocal(placeGlobal, out var cpos, out var loc))
                {
                    if (worldController.chunkDataCache.TryGetValue(cpos, out var chunk))
                    {
                        var map = chunk.voxelMap;
                        if (InLocalRange(loc))
                        {
                            if (map[loc.x, loc.y, loc.z].id == 0)
                            {
                                map[loc.x, loc.y, loc.z] = new Voxel { id = 1 };
                                worldController.UpdateChunk(chunk, map);
                            }
                        }
                    }
                }
            }
        }


        if (Input.GetKeyDown(KeyCode.G)) applyGravity = !applyGravity;
    }

    void FixedUpdate()
    {
        if (applyGravity) ApplyForce(Vector3.down * tempGravity, false, true);

        if (isAttemptingJump)
        {
            isAttemptingJump = false;
            if (physicsController.InContact) ApplyForce(Vector3.up * jumpForce, false, false);
        }

        if (Physics.CapsuleCast(
            transform.position + (Vector3.down * (1.8f / 2f - 0.6f / 2f)),
            transform.position + (Vector3.up * (1.8f / 2f - 0.6f / 2f)),
            0.6f / 2f, Vector3.down, out var ground, 0.11f))
        {
            groundNormal = ground.normal;
        }

        Vector3 moveVector = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) moveVector += GetMoveDirection(graphics.transform, groundNormal);
        if (Input.GetKey(KeyCode.S)) moveVector -= GetMoveDirection(graphics.transform, groundNormal);
        if (Input.GetKey(KeyCode.D)) moveVector += GetRightDirection(graphics.transform, groundNormal);
        if (Input.GetKey(KeyCode.A)) moveVector -= GetRightDirection(graphics.transform, groundNormal);
        if (Input.GetKey(KeyCode.Space)) moveVector += Vector3.up;
        if (Input.GetKey(KeyCode.LeftShift)) moveVector += Vector3.down;

        ApplyForce(moveVector.normalized * moveForce, true, false);
    }

    // ---------- Helpers ----------

    // Converts a world position to (chunk, local) indices safely.
    bool TryWorldToChunkLocal(Vector3 worldPos, out Vector3Int chunkPos, out Vector3Int local)
    {
        int cs = worldController.chunkSize;
        float vs = worldController.voxelSize;
        float chunkWorld = cs * vs;

        // chunk indices by floor division in world space
        int cx = Mathf.FloorToInt(worldPos.x / chunkWorld);
        int cy = Mathf.FloorToInt(worldPos.y / chunkWorld);
        int cz = Mathf.FloorToInt(worldPos.z / chunkWorld);
        chunkPos = new Vector3Int(cx, cy, cz);

        // world position of chunk origin
        Vector3 chunkOrigin = new Vector3(cx * chunkWorld, cy * chunkWorld, cz * chunkWorld);

        // local voxel coords (0..cs-1) using floor
        Vector3 localF = (worldPos - chunkOrigin) / vs;
        int lx = Mathf.FloorToInt(localF.x);
        int ly = Mathf.FloorToInt(localF.y);
        int lz = Mathf.FloorToInt(localF.z);

        // Guard: if something landed exactly on the positive boundary due to float,
        // clamp into the chunk (this shouldn't happen with the epsilon nudges)
        lx = Mathf.Clamp(lx, 0, cs - 1);
        ly = Mathf.Clamp(ly, 0, cs - 1);
        lz = Mathf.Clamp(lz, 0, cs - 1);

        local = new Vector3Int(lx, ly, lz);
        return true;
    }

    static bool InRange(Vector3Int v)
        => (uint)v.x < (uint)int.MaxValue // cheap unsigned check used with clamped values anyway
        && (uint)v.y < (uint)int.MaxValue
        && (uint)v.z < (uint)int.MaxValue;

    void ApplyForce(Vector3 force, bool useTraction, bool useFriction)
        => physicsController.ApplyForce(force, useTraction, useFriction);

    Vector3 GetMoveDirection(Transform player, Vector3 groundNormal)
        => Vector3.ProjectOnPlane(player.forward, groundNormal).normalized;

    Vector3 GetRightDirection(Transform player, Vector3 groundNormal)
        => Vector3.ProjectOnPlane(player.right, groundNormal).normalized;


    // ======== Voxel DDA ========

    struct GridHit
    {
        public bool hit;
        public Vector3Int globalIndex;   // integer voxel index in world grid coordinates
        public Vector3Int chunkPos;      // chunk index
        public Vector3Int local;         // 0..chunkSize-1 within chunk
        public Vector3 normal;           // face normal of the entered face (-/+X, -/+Y, -/+Z)
        public float distance;           // parametric distance along ray in world units
    }

    // Walks along the voxel grid; returns first solid voxel intersected.
    bool VoxelRaycast(Vector3 originWS, Vector3 dirWS, float maxDist, out GridHit hit)
    {
        hit = default;
        dirWS = dirWS.normalized;

        float vs = worldController.voxelSize;

        // Tiny nudge so we don't start exactly on a boundary
        originWS += dirWS * 1e-4f;

        // Convert to voxel space
        Vector3 originV = originWS / vs;     // voxel coords
        Vector3 dirV = dirWS / vs;        // voxel delta per meter -> per meter / vs == per voxel step

        Vector3Int v = FloorToInt(originV);

        Vector3 tDelta = new Vector3(
            dirV.x != 0f ? Mathf.Abs(1f / dirV.x) : float.PositiveInfinity,
            dirV.y != 0f ? Mathf.Abs(1f / dirV.y) : float.PositiveInfinity,
            dirV.z != 0f ? Mathf.Abs(1f / dirV.z) : float.PositiveInfinity
        );

        Vector3Int step = new Vector3Int(
            dirV.x > 0f ? 1 : (dirV.x < 0f ? -1 : 0),
            dirV.y > 0f ? 1 : (dirV.y < 0f ? -1 : 0),
            dirV.z > 0f ? 1 : (dirV.z < 0f ? -1 : 0)
        );

        Vector3 nextBoundary = new Vector3(
            step.x > 0 ? (v.x + 1) : v.x,
            step.y > 0 ? (v.y + 1) : v.y,
            step.z > 0 ? (v.z + 1) : v.z
        );

        Vector3 tMax = new Vector3(
            dirV.x != 0f ? (nextBoundary.x - originV.x) / dirV.x : float.PositiveInfinity,
            dirV.y != 0f ? (nextBoundary.y - originV.y) / dirV.y : float.PositiveInfinity,
            dirV.z != 0f ? (nextBoundary.z - originV.z) / dirV.z : float.PositiveInfinity
        );

        // March until we exceed maxDist (convert voxel t to meters)
        float maxT = maxDist / vs;

        // If starting inside solid
        if (TryGlobalToChunkLocal(v, out var cpos0, out var loc0) && IsSolid(cpos0, loc0))
        {
            hit = new GridHit { hit = true, globalIndex = v, chunkPos = cpos0, local = loc0, normal = Vector3.zero, distance = 0f };
            return true;
        }

        Vector3 lastStepNormal = Vector3.zero;

        while (true)
        {
            if (tMax.x < tMax.y)
            {
                if (tMax.x < tMax.z)
                {
                    v.x += step.x;
                    lastStepNormal = (step.x > 0) ? Vector3.left : Vector3.right;
                    if (tMax.x > maxT) break;
                    tMax.x += tDelta.x;
                }
                else
                {
                    v.z += step.z;
                    lastStepNormal = (step.z > 0) ? Vector3.back : Vector3.forward;
                    if (tMax.z > maxT) break;
                    tMax.z += tDelta.z;
                }
            }
            else
            {
                if (tMax.y < tMax.z)
                {
                    v.y += step.y;
                    lastStepNormal = (step.y > 0) ? Vector3.down : Vector3.up;
                    if (tMax.y > maxT) break;
                    tMax.y += tDelta.y;
                }
                else
                {
                    v.z += step.z;
                    lastStepNormal = (step.z > 0) ? Vector3.back : Vector3.forward;
                    if (tMax.z > maxT) break;
                    tMax.z += tDelta.z;
                }
            }

            if (TryGlobalToChunkLocal(v, out var cpos, out var loc) && IsSolid(cpos, loc))
            {
                float tVox = Mathf.Min(tMax.x, Mathf.Min(tMax.y, tMax.z)); // in voxel t
                float tMeters = tVox * vs;
                hit = new GridHit { hit = true, globalIndex = v, chunkPos = cpos, local = loc, normal = lastStepNormal, distance = tMeters };
                return true;
            }
        }

        return false;
    }


    // Converts a global integer voxel index -> (chunk, local)
    bool TryGlobalToChunkLocal(Vector3Int g, out Vector3Int chunkPos, out Vector3Int local)
    {
        int cs = worldController.chunkSize;

        // floor division handling for negatives
        int cx = DivFloor(g.x, cs);
        int cy = DivFloor(g.y, cs);
        int cz = DivFloor(g.z, cs);
        chunkPos = new Vector3Int(cx, cy, cz);

        int lx = Mod(g.x, cs);
        int ly = Mod(g.y, cs);
        int lz = Mod(g.z, cs);
        local = new Vector3Int(lx, ly, lz);
        return true;
    }

    // Is voxel solid?
    bool IsSolid(Vector3Int chunkPos, Vector3Int local)
    {
        if (!worldController.chunkDataCache.TryGetValue(chunkPos, out var chunk)) return false;
        var map = chunk.voxelMap;
        if (!InLocalRange(local)) return false;
        return map[local.x, local.y, local.z].id != 0;
    }

    // Map a hit normal to a 1-step integer offset
    Vector3Int NormalToStep(Vector3 n)
    {
        if (n.x > 0.5f) return new Vector3Int(1, 0, 0);
        if (n.x < -0.5f) return new Vector3Int(-1, 0, 0);
        if (n.y > 0.5f) return new Vector3Int(0, 1, 0);
        if (n.y < -0.5f) return new Vector3Int(0, -1, 0);
        if (n.z > 0.5f) return new Vector3Int(0, 0, 1);
        if (n.z < -0.5f) return new Vector3Int(0, 0, -1);
        return Vector3Int.zero;
    }

    // ======== Small math helpers ========

    static Vector3Int FloorToInt(Vector3 v) =>
        new Vector3Int(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z));

    static int DivFloor(int a, int b)
    {
        int q = a / b;
        int r = a % b;
        if ((r != 0) && ((r > 0) != (b > 0))) q--; // adjust toward -∞
        return q;
    }
    static int Mod(int a, int m)
    {
        int r = a % m;
        if (r < 0) r += m;
        return r;
    }

    static bool InLocalRange(Vector3Int v) =>
        v.x >= 0 && v.y >= 0 && v.z >= 0; // local indices are guaranteed < chunkSize by construction

}
