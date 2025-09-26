using UnityEngine;
using System.Collections.Generic;

public struct Voxel
{
    //global
    public static float Size = 1.0f;
    public static float Radius = 0.5f;
    
    // per
    public int id;

    public Voxel(int id)
    {
        this.id = id;
    }
    public static bool IsTransparent(byte id) => VoxelDB.IsTransparent(id);

    public static bool IsOccupied(Vector3Int voxelPosition)
    {
        return true;
    }



    public static void GenerateMesh
    (
        Vector3Int positionInChunk,
        bool[,,] adjacentOccupations,
        IList<Vector3> chunkVertices,
        IList<int> chunkTriangles
    )
    {
        static bool isNeighborOccupied(bool[,,] adjacentVoxelOccupations, int dx, int dy, int dz)
        {
            int x = dx + 1, y = dy + 1, z = dz + 1;
            return adjacentVoxelOccupations != null && adjacentVoxelOccupations.GetLength(0) == 3 && adjacentVoxelOccupations[x, y, z];
        }

        static float conditionalDeformation(bool condition) => condition ? Radius : 0f;

        if (adjacentOccupations == null || adjacentOccupations.GetLength(0) != 3) return;
        if (!adjacentOccupations[1, 1, 1]) return;

        // Neighbor shorthands (XYZ order) — defined for your future use; not used below.
        bool poo = isNeighborOccupied(adjacentOccupations, +1, 0, 0), noo = isNeighborOccupied(adjacentOccupations, -1, 0, 0);
        bool opo = isNeighborOccupied(adjacentOccupations, 0, +1, 0), ono = isNeighborOccupied(adjacentOccupations, 0, -1, 0);
        bool oop = isNeighborOccupied(adjacentOccupations, 0, 0, +1), oon = isNeighborOccupied(adjacentOccupations, 0, 0, -1);

        bool ppo = isNeighborOccupied(adjacentOccupations, +1, +1, 0), pno = isNeighborOccupied(adjacentOccupations, +1, -1, 0),
             npo = isNeighborOccupied(adjacentOccupations, -1, +1, 0), nno = isNeighborOccupied(adjacentOccupations, -1, -1, 0);

        bool pop = isNeighborOccupied(adjacentOccupations, +1, 0, +1), pon = isNeighborOccupied(adjacentOccupations, +1, 0, -1),
             nop = isNeighborOccupied(adjacentOccupations, -1, 0, +1), non = isNeighborOccupied(adjacentOccupations, -1, 0, -1);

        bool opp = isNeighborOccupied(adjacentOccupations, 0, +1, +1), opn = isNeighborOccupied(adjacentOccupations, 0, +1, -1),
             onp = isNeighborOccupied(adjacentOccupations, 0, -1, +1), onn = isNeighborOccupied(adjacentOccupations, 0, -1, -1);

        bool ppp = isNeighborOccupied(adjacentOccupations, +1, +1, +1), ppn = isNeighborOccupied(adjacentOccupations, +1, +1, -1),
             pnp = isNeighborOccupied(adjacentOccupations, +1, -1, +1), pnn = isNeighborOccupied(adjacentOccupations, +1, -1, -1),
             npp = isNeighborOccupied(adjacentOccupations, -1, +1, +1), npn = isNeighborOccupied(adjacentOccupations, -1, +1, -1),
             nnp = isNeighborOccupied(adjacentOccupations, -1, -1, +1), nnn = isNeighborOccupied(adjacentOccupations, -1, -1, -1);

        // Vertex index aliases using p/o/n naming (XYZ order)
        // Corners
        int v_nnn = 0, v_pnn = 1, v_npn = 2, v_ppn = 3;
        int v_nnp = 4, v_pnp = 5, v_npp = 6, v_ppp = 7;

        // Edge midpoints
        // x=0 (o??)
        int v_onn = 8, v_opn = 9, v_onp = 10, v_opp = 11;
        // y=0 (?o?)
        int v_non = 12, v_pon = 13, v_nop = 14, v_pop = 15;
        // z=0 (??o)
        int v_nno = 16, v_pno = 17, v_npo = 18, v_ppo = 19;

        // Face centers
        int v_poo = 20, v_noo = 21, v_opo = 22, v_ono = 23, v_oop = 24, v_oon = 25;


        var vertices = new Vector3[26];

        // corners
        vertices[v_nnn] = new Vector3(-Radius - conditionalDeformation(nnn || noo || nno || non), -Radius - conditionalDeformation(nnn || ono || nno || onn), -Radius - conditionalDeformation(nnn || oon || non || onn)); // corner:nnn - faces:noo,ono,oon - edges:nno,non,onn
        vertices[v_pnn] = new Vector3(Radius + conditionalDeformation(pnn || poo || pno || pon), -Radius - conditionalDeformation(pnn || ono || pno || onn), -Radius - conditionalDeformation(pnn || oon || pon || onn)); // corner:pnn - faces:poo,ono,oon - edges:pno,pon,onn
        vertices[v_npn] = new Vector3(-Radius - conditionalDeformation(npn || noo || npo || non), Radius + conditionalDeformation(npn || opo || npo || opn), -Radius - conditionalDeformation(npn || oon || non || opn)); // corner:npn - faces:noo,opo,oon - edges:npo,non,opn
        vertices[v_ppn] = new Vector3(Radius + conditionalDeformation(ppn || poo || ppo || pon), Radius + conditionalDeformation(ppn || opo || ppo || opn), -Radius - conditionalDeformation(ppn || oon || pon || opn)); // corner:ppn - faces:poo,opo,oon - edges:ppo,pon,opn
        vertices[v_nnp] = new Vector3(-Radius - conditionalDeformation(nnp || noo || nno || nop), -Radius - conditionalDeformation(nnp || ono || nno || onp), Radius + conditionalDeformation(nnp || oop || nop || onp)); // corner:nnp - faces:noo,ono,oop - edges:nno,nop,onp
        vertices[v_pnp] = new Vector3(Radius + conditionalDeformation(ppp || poo || ppo || pop), -Radius - conditionalDeformation(pnp || ono || pno || onp), Radius + conditionalDeformation(pnp || oop || pop || onp)); // corner:pnp - faces:poo,ono,oop - edges:pno,pop,onp
        vertices[v_npp] = new Vector3(-Radius - conditionalDeformation(npp || noo || npo || nop), Radius + conditionalDeformation(npp || opo || npo || opp), Radius + conditionalDeformation(npp || oop || nop || opp)); // corner:npp - faces:noo,opo,oop - edges:npo,nop,opp
        vertices[v_ppp] = new Vector3(Radius + conditionalDeformation(ppp || poo || ppo || pop), Radius + conditionalDeformation(ppp || opo || ppo || opp), Radius + conditionalDeformation(ppp || oop || pop || opp)); // corner:ppp - faces:poo,opo,oop - edges:ppo,pop,opp
        // x-edge midpoints (x=0 → o??)
        vertices[v_onn] = new Vector3(0f, -Radius - conditionalDeformation(onn || ono || pnn || nnn || pno || nno), -Radius - conditionalDeformation(onn || oon || pnn || nnn || pon || non)); // edge:onn - faces:oon,ono - corners:pnn,nnn - edges:pon,non,pno,nno
        vertices[v_opn] = new Vector3(0f, Radius + conditionalDeformation(opn || opo || ppn || npn || ppo || npo), -Radius - conditionalDeformation(opn || oon || ppn || npn || pon || non)); // edge:opn - faces:opo,oon - corners:ppn,npn - edges:pon,non,ppo,npo
        vertices[v_onp] = new Vector3(0f, -Radius - conditionalDeformation(onp || ono || nnp || pnp || nno || pno), Radius + conditionalDeformation(onp || oop || nnp || pnp || pop || nop)); // edge:onp - faces:ono,oop - corners:nnp,pnp - edges:pop,nop,nno,pno
        vertices[v_opp] = new Vector3(0f, Radius + conditionalDeformation(opp || opo || ppp || npp || ppo || npo), Radius + conditionalDeformation(opp || oop || ppp || npp || pop || nop)); // edge:opp - faces:opo,oop - corners:ppp,npp - edges:nop,pop,npo,ppo
        // y-edge midpoints (y=0 → ?o?)
        vertices[v_non] = new Vector3(-Radius - conditionalDeformation(non || noo || nnn || npn || npo || nno), 0f, -Radius - conditionalDeformation(non || oon || nnn || npn || opn || onn)); // edge:non - faces:noo,oon - corners:nnn,npn - edges:opn,onn,npo,nno
        vertices[v_pon] = new Vector3(Radius + conditionalDeformation(pon || poo || pnn || ppn || ppo || pno), 0f, -Radius - conditionalDeformation(pon || oon || pnn || ppn || opn || onn)); // edge:pon - faces:oon,poo - corners:pnn,ppn - edges:opn,onn,ppo,pno
        vertices[v_nop] = new Vector3(-Radius - conditionalDeformation(nop || noo || nnp || npp || npo || nno), 0f, Radius + conditionalDeformation(nop || oop || nnp || npp || opp || onp)); // edge:nop - faces:noo,oop - corners:nnp,npp - edges:opp,onp,npo,nno
        vertices[v_pop] = new Vector3(Radius + conditionalDeformation(pop || poo || pnp || ppp || ppo || pno), 0f, Radius + conditionalDeformation(pop || oop || pnp || ppp || opp || onp)); // edge:pop - faces:poo,oop - corners:pnp,ppp - edges:opp,onp,pno,ppo
        // z-edge midpoints (z=0 → ??o)
        vertices[v_nno] = new Vector3(-Radius - conditionalDeformation(nno || noo || nnn || nnp || nop || non), -Radius - conditionalDeformation(nno || ono || nnn || nnp || onp || onn), 0f); // edge:nno - faces:noo,ono - corners:nnn,nnp - edges:nop,non,onp,onn
        vertices[v_pno] = new Vector3(Radius + conditionalDeformation(pno || poo || pnn || pnp || pop || pon), -Radius - conditionalDeformation(pno || ono || pnn || pnp || onp || onn), 0f); // edge:pno - faces:poo,ono - corners:pnn,pnp - edges:pop,pon,onp,onn
        vertices[v_npo] = new Vector3(-Radius - conditionalDeformation(npo || noo || npn || npp || nop || non), Radius + conditionalDeformation(npo || opo || npn || npp || opp || opn), 0f); // edge:npo - faces:noo,opo - corners:npn,npp - edges:nop,non,opp,opn
        vertices[v_ppo] = new Vector3(Radius + conditionalDeformation(ppo || poo || ppn || ppp || pop || pon), Radius + conditionalDeformation(ppo || opo || ppn || ppp || opp || opn), 0f); // edge:ppo - faces:poo,opo - corners:ppn,ppp - edges:pop,pon,opp,opn
        // face centers
        vertices[v_poo] = new Vector3(Radius + conditionalDeformation(ppp || ppo || ppn || pop || poo || pon || pnp || pno || pnn), 0f, 0f);
        vertices[v_noo] = new Vector3(-Radius - conditionalDeformation(npp || npo || npn || nop || noo || non || nnp || nno || nnn), 0f, 0f);
        vertices[v_opo] = new Vector3(0f, Radius + conditionalDeformation(ppp || opp || npp || ppo || opo || npo || ppn || opn || npn), 0f);
        vertices[v_ono] = new Vector3(0f, -Radius - conditionalDeformation(nnn || nno || nnp || onn || ono || onp || pnn || pno || pnp), 0f);
        vertices[v_oop] = new Vector3(0f, 0f, Radius + conditionalDeformation(ppp || pop || pnp || opp || oop || onp || npp || nop || nnp));
        vertices[v_oon] = new Vector3(0f, 0f, -Radius - conditionalDeformation(nnn || non || npn || onn || oon || opn || pnn || pon || ppn));

        // Emit vertices (voxel-local + voxel index; scaled later by voxelSize)
        int baseIndex = chunkVertices.Count;
        for (int i = 0; i < 26; i++)
            chunkVertices.Add(new Vector3(positionInChunk.x + vertices[i].x, positionInChunk.y + vertices[i].y, positionInChunk.z + vertices[i].z));

        int Abs(int li) => baseIndex + li;

        void AddFacePizza(int center, int[] ring8, bool flip = false)
        {
            for (int k = 0; k < 8; k++)
            {
                int a = Abs(center), b = Abs(ring8[k]), c = Abs(ring8[(k + 1) % 8]);
                if (!flip) { chunkTriangles.Add(a); chunkTriangles.Add(b); chunkTriangles.Add(c); }
                else { chunkTriangles.Add(a); chunkTriangles.Add(c); chunkTriangles.Add(b); }
            }
        }

        // Face ring triangles using p/o/n vertex names
        // +X face (flip)
        AddFacePizza(v_poo, new[]
        {
                v_pnn, v_pno, v_pnp, v_pop, v_ppp, v_ppo, v_ppn, v_pon
            }, flip: true);
        // -X face
        AddFacePizza(v_noo, new[]
        {
                v_nnn, v_nno, v_nnp, v_nop, v_npp, v_npo, v_npn, v_non
            });
        // +Y face
        AddFacePizza(v_opo, new[]
        {
                v_npn, v_npo, v_npp, v_opp, v_ppp, v_ppo, v_ppn, v_opn
            });
        // -Y face (flip)
        AddFacePizza(v_ono, new[]
        {
                v_nnp, v_onp, v_pnp, v_pno, v_pnn, v_onn, v_nnn, v_nno
            }, flip: true);
        // +Z face
        AddFacePizza(v_oop, new[]
        {
                v_nnp, v_onp, v_pnp, v_pop, v_ppp, v_opp, v_npp, v_nop
            });
        // -Z face (flip)
        AddFacePizza(v_oon, new[]
        {
                v_nnn, v_onn, v_pnn, v_pon, v_ppn, v_opn, v_npn, v_non
            }, flip: true);
    }
}
