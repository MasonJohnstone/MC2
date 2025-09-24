using System.Collections.Generic;
using UnityEngine;

public class NormalCubes
{
    // Optional per-vertex hook: (vertexIndex 0..25, currentLocal, neighborhood) -> newLocal
    // Set this from your code: normalCubes.PerVertex = (i, p, nbh) => { ... return p; };
    public System.Func<int, Vector3, bool[,,], Vector3> PerVertex;

    public void Generate(
        int vmx, int vmy, int vmz,
        bool[,,] neighborhood,
        IList<Vector3> vertList,
        IList<int> indexList)
    {
        if (neighborhood == null || neighborhood.GetLength(0) != 3) return;
        if (!neighborhood[1, 1, 1]) return;

        const float H = 0.25f;  // inner control half-extent

        // Build the 26 base control vertices (indices are fixed and commented)
        var local = new List<Vector3>(26)
        {
            // corners
            new Vector3(-H, -H, -H), //  0 c000
            new Vector3( H, -H, -H), //  1 c100
            new Vector3(-H,  H, -H), //  2 c010
            new Vector3( H,  H, -H), //  3 c110
            new Vector3(-H, -H,  H), //  4 c001
            new Vector3( H, -H,  H), //  5 c101
            new Vector3(-H,  H,  H), //  6 c011
            new Vector3( H,  H,  H), //  7 c111

            // X-edge midpoints (x=0)
            new Vector3( 0f, -H, -H), //  8  ez/ey layout names kept from earlier comments
            new Vector3( 0f,  H, -H), //  9
            new Vector3( 0f, -H,  H), // 10
            new Vector3( 0f,  H,  H), // 11

            // Y-edge midpoints (y=0)
            new Vector3(-H, 0f, -H), // 12
            new Vector3( H, 0f, -H), // 13
            new Vector3(-H, 0f,  H), // 14
            new Vector3( H, 0f,  H), // 15

            // Z-edge midpoints (z=0)
            new Vector3(-H, -H, 0f), // 16
            new Vector3( H, -H, 0f), // 17
            new Vector3(-H,  H, 0f), // 18
            new Vector3( H,  H, 0f), // 19

            // face centers
            new Vector3( H, 0f, 0f), // 20  +X center
            new Vector3(-H, 0f, 0f), // 21  -X center
            new Vector3(0f,  H, 0f), // 22  +Y center
            new Vector3(0f, -H, 0f), // 23  -Y center
            new Vector3(0f, 0f,  H), // 24  +Z center
            new Vector3(0f, 0f, -H), // 25  -Z center
        };

        // === Your per-vertex control: edit 'local[i]' however you like ===
        if (PerVertex != null)
        {
            for (int i = 0; i < local.Count; i++)
            {
                local[i] = PerVertex(i, local[i], neighborhood);
            }
        }

        // Push vertices (voxel-local; WorldController scales by voxelSize later)
        int baseIndex = vertList.Count;
        for (int i = 0; i < local.Count; i++)
            vertList.Add(new Vector3(vmx + local[i].x, vmy + local[i].y, vmz + local[i].z));

        // Index helper
        int Abs(int localIndex) => baseIndex + localIndex;

        // Aliases for readability (match comments above)
        int c000 = 0, c100 = 1, c010 = 2, c110 = 3, c001 = 4, c101 = 5, c011 = 6, c111 = 7;
        int ex_mymz = 8, ex_pymz = 9, ex_my_pz = 10, ex_py_pz = 11;
        int ey_mx_mz = 12, ey_px_mz = 13, ey_mx_pz = 14, ey_px_pz = 15;
        int ez_mx_my = 16, ez_px_my = 17, ez_mx_py = 18, ez_px_py = 19;
        int f_px = 20, f_mx = 21, f_py = 22, f_my = 23, f_pz = 24, f_mz = 25;

        // Fan helper (we keep your proven windings: +X, -Y, -Z flipped)
        void AddFacePizza(int center, int[] ring8, bool flip = false)
        {
            for (int i = 0; i < 8; i++)
            {
                int a = Abs(center);
                int b = Abs(ring8[i]);
                int c = Abs(ring8[(i + 1) % 8]);
                if (!flip) { indexList.Add(a); indexList.Add(b); indexList.Add(c); }
                else { indexList.Add(a); indexList.Add(c); indexList.Add(b); }
            }
        }

        // Rings (must match vertex indices above)
        AddFacePizza(f_px, new[] { c100, ez_px_my, c101, ey_px_pz, c111, ez_px_py, c110, ey_px_mz }, flip: true); // +X
        AddFacePizza(f_mx, new[] { c000, ez_mx_my, c001, ey_mx_pz, c011, ez_mx_py, c010, ey_mx_mz });            // -X
        AddFacePizza(f_py, new[] { c010, ez_mx_py, c011, ex_py_pz, c111, ez_px_py, c110, ex_pymz });            // +Y
        AddFacePizza(f_my, new[] { c001, ex_my_pz, c101, ez_px_my, c100, ex_mymz, c000, ez_mx_my }, flip: true); // -Y
        AddFacePizza(f_pz, new[] { c001, ex_my_pz, c101, ey_px_pz, c111, ex_py_pz, c011, ey_mx_pz });           // +Z
        AddFacePizza(f_mz, new[] { c000, ex_mymz, c100, ey_px_mz, c110, ex_pymz, c010, ey_mx_mz }, flip: true);  // -Z
    }
}
