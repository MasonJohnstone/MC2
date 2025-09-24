using UnityEngine;
using System.Collections.Generic;

public struct Voxel
{
    //global
    public static float Size = 1.0f;
    
    // per
    public int id;
    public bool transparent;

    public Voxel(int id, bool transparent = false)
    {
        this.id = id;
        this.transparent = transparent;
    }
    public bool IsTransparent() => transparent;

    public static bool IsOccupied(Vector3Int voxelPosition)
    {
        return true;
    }

    public static class Mesh
    {
        const float voxelRadius = 0.5f;

        public enum V
        {
            // corners (8)
            C000 = 0, C100 = 1, C010 = 2, C110 = 3, C001 = 4, C101 = 5, C011 = 6, C111 = 7,
            // X-edge mids (4) x=0
            EX_MY_MZ = 8, EX_PY_MZ = 9, EX_MY_PZ = 10, EX_PY_PZ = 11,
            // Y-edge mids (4) y=0
            EY_MX_MZ = 12, EY_PX_MZ = 13, EY_MX_PZ = 14, EY_PX_PZ = 15,
            // Z-edge mids (4) z=0
            EZ_MX_MY = 16, EZ_PX_MY = 17, EZ_MX_PY = 18, EZ_PX_PY = 19,
            // face centers (6)
            F_PX = 20, F_MX = 21, F_PY = 22, F_MY = 23, F_PZ = 24, F_MZ = 25
        }

        static bool isAdjacentVoxelOccupied(bool[,,] adjacentVoxelOccupations, int dx, int dy, int dz)
        {
            int x = dx + 1, y = dy + 1, z = dz + 1;
            return adjacentVoxelOccupations != null && adjacentVoxelOccupations.GetLength(0) == 3 && adjacentVoxelOccupations[x, y, z];
        }

        static float If(bool cond, float val) => cond ? val : 0f;

        public static void Generate
        (
            Vector3Int voxelChunkPosition,
            bool[,,] adjacentVoxelOccupations,
            IList<Vector3> vertList,
            IList<int> indexList)
        {
            if (adjacentVoxelOccupations == null || adjacentVoxelOccupations.GetLength(0) != 3) return;
            if (!adjacentVoxelOccupations[1, 1, 1]) return;

            // Neighbor shorthands (XYZ order) — defined for your future use; not used below.
            bool poo = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, 0, 0), noo = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, 0, 0);
            bool opo = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, +1, 0), ono = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, -1, 0);
            bool oop = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, 0, +1), oon = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, 0, -1);

            bool ppo = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, +1, 0), pno = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, -1, 0),
                 npo = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, +1, 0), nno = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, -1, 0);

            bool pop = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, 0, +1), pon = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, 0, -1),
                 nop = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, 0, +1), non = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, 0, -1);

            bool opp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, +1, +1), opn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, +1, -1),
                 onp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, -1, +1), onn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, 0, -1, -1);

            bool ppp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, +1, +1), ppn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, +1, -1),
                 pnp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, -1, +1), pnn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, +1, -1, -1),
                 npp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, +1, +1), npn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, +1, -1),
                 nnp = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, -1, +1), nnn = isAdjacentVoxelOccupied(adjacentVoxelOccupations, -1, -1, -1);

            // Vertex index aliases using p/o/n naming (XYZ order)
            // Corners
            int v_nnn = (int)V.C000, v_pnn = (int)V.C100, v_npn = (int)V.C010, v_ppn = (int)V.C110;
            int v_nnp = (int)V.C001, v_pnp = (int)V.C101, v_npp = (int)V.C011, v_ppp = (int)V.C111;

            // Edge midpoints
            // x=0 (o??)
            int v_onn = (int)V.EX_MY_MZ, v_opn = (int)V.EX_PY_MZ, v_onp = (int)V.EX_MY_PZ, v_opp = (int)V.EX_PY_PZ;
            // y=0 (?o?)
            int v_non = (int)V.EY_MX_MZ, v_pon = (int)V.EY_PX_MZ, v_nop = (int)V.EY_MX_PZ, v_pop = (int)V.EY_PX_PZ;
            // z=0 (??o)
            int v_nno = (int)V.EZ_MX_MY, v_pno = (int)V.EZ_PX_MY, v_npo = (int)V.EZ_MX_PY, v_ppo = (int)V.EZ_PX_PY;

            // Face centers
            int v_poo = (int)V.F_PX, v_noo = (int)V.F_MX, v_opo = (int)V.F_PY, v_ono = (int)V.F_MY, v_oop = (int)V.F_PZ, v_oon = (int)V.F_MZ;


            var pos = new Vector3[26];

            // corners
            pos[v_nnn] = new Vector3(-voxelRadius - If(nnn || noo || nno || non, voxelRadius), -voxelRadius - If(nnn || ono || nno || onn, voxelRadius), -voxelRadius - If(nnn || oon || non || onn, voxelRadius)); // corner:nnn - faces:noo,ono,oon - edges:nno,non,onn
            pos[v_pnn] = new Vector3(voxelRadius + If(pnn || poo || pno || pon, voxelRadius), -voxelRadius - If(pnn || ono || pno || onn, voxelRadius), -voxelRadius - If(pnn || oon || pon || onn, voxelRadius)); // corner:pnn - faces:poo,ono,oon - edges:pno,pon,onn
            pos[v_npn] = new Vector3(-voxelRadius - If(npn || noo || npo || non, voxelRadius), voxelRadius + If(npn || opo || npo || opn, voxelRadius), -voxelRadius - If(npn || oon || non || opn, voxelRadius)); // corner:npn - faces:noo,opo,oon - edges:npo,non,opn
            pos[v_ppn] = new Vector3(voxelRadius + If(ppn || poo || ppo || pon, voxelRadius), voxelRadius + If(ppn || opo || ppo || opn, voxelRadius), -voxelRadius - If(ppn || oon || pon || opn, voxelRadius)); // corner:ppn - faces:poo,opo,oon - edges:ppo,pon,opn
            pos[v_nnp] = new Vector3(-voxelRadius - If(nnp || noo || nno || nop, voxelRadius), -voxelRadius - If(nnp || ono || nno || onp, voxelRadius), voxelRadius + If(nnp || oop || nop || onp, voxelRadius)); // corner:nnp - faces:noo,ono,oop - edges:nno,nop,onp
            pos[v_pnp] = new Vector3(voxelRadius + If(ppp || poo || ppo || pop, voxelRadius), -voxelRadius - If(pnp || ono || pno || onp, voxelRadius), voxelRadius + If(pnp || oop || pop || onp, voxelRadius)); // corner:pnp - faces:poo,ono,oop - edges:pno,pop,onp
            pos[v_npp] = new Vector3(-voxelRadius - If(npp || noo || npo || nop, voxelRadius), voxelRadius + If(npp || opo || npo || opp, voxelRadius), voxelRadius + If(npp || oop || nop || opp, voxelRadius)); // corner:npp - faces:noo,opo,oop - edges:npo,nop,opp
            pos[v_ppp] = new Vector3(voxelRadius + If(ppp || poo || ppo || pop, voxelRadius), voxelRadius + If(ppp || opo || ppo || opp, voxelRadius), voxelRadius + If(ppp || oop || pop || opp, voxelRadius)); // corner:ppp - faces:poo,opo,oop - edges:ppo,pop,opp

            // x-edge midpoints (x=0 → o??)
            pos[v_onn] = new Vector3(0f, -voxelRadius - If(onn || ono || pnn || nnn || pno || nno, voxelRadius), -voxelRadius - If(onn || oon || pnn || nnn || pon || non, voxelRadius)); // edge:onn - faces:oon,ono - corners:pnn,nnn - edges:pon,non,pno,nno
            pos[v_opn] = new Vector3(0f, voxelRadius + If(opn || opo || ppn || npn || ppo || npo, voxelRadius), -voxelRadius - If(opn || oon || ppn || npn || pon || non, voxelRadius)); // edge:opn - faces:opo,oon - corners:ppn,npn - edges:pon,non,ppo,npo
            pos[v_onp] = new Vector3(0f, -voxelRadius - If(onp || ono || nnp || pnp || nno || pno, voxelRadius), voxelRadius + If(onp || oop || nnp || pnp || pop || nop, voxelRadius)); // edge:onp - faces:ono,oop - corners:nnp,pnp - edges:pop,nop,nno,pno
            pos[v_opp] = new Vector3(0f, voxelRadius + If(opp || opo || ppp || npp || ppo || npo, voxelRadius), voxelRadius + If(opp || oop || ppp || npp || pop || nop, voxelRadius)); // edge:opp - faces:opo,oop - corners:ppp,npp - edges:nop,pop,npo,ppo

            // y-edge midpoints (y=0 → ?o?)
            pos[v_non] = new Vector3(-voxelRadius - If(non || noo || nnn || npn || npo || nno, voxelRadius), 0f, -voxelRadius - If(non || oon || nnn || npn || opn || onn, voxelRadius)); // edge:non - faces:noo,oon - corners:nnn,npn - edges:opn,onn,npo,nno
            pos[v_pon] = new Vector3(voxelRadius + If(pon || poo || pnn || ppn || ppo || pno, voxelRadius), 0f, -voxelRadius - If(pon || oon || pnn || ppn || opn || onn, voxelRadius)); // edge:pon - faces:oon,poo - corners:pnn,ppn - edges:opn,onn,ppo,pno
            pos[v_nop] = new Vector3(-voxelRadius - If(nop || noo || nnp || npp || npo || nno, voxelRadius), 0f, voxelRadius + If(nop || oop || nnp || npp || opp || onp, voxelRadius)); // edge:nop - faces:noo,oop - corners:nnp,npp - edges:opp,onp,npo,nno
            pos[v_pop] = new Vector3(voxelRadius + If(pop || poo || pnp || ppp || ppo || pno, voxelRadius), 0f, voxelRadius + If(pop || oop || pnp || ppp || opp || onp, voxelRadius)); // edge:pop - faces:poo,oop - corners:pnp,ppp - edges:opp,onp,pno,ppo

            // z-edge midpoints (z=0 → ??o)
            pos[v_nno] = new Vector3(-voxelRadius - If(nno || noo || nnn || nnp || nop || non, voxelRadius), -voxelRadius - If(nno || ono || nnn || nnp || onp || onn, voxelRadius), 0f); // edge:nno - faces:noo,ono - corners:nnn,nnp - edges:nop,non,onp,onn
            pos[v_pno] = new Vector3(voxelRadius + If(pno || poo || pnn || pnp || pop || pon, voxelRadius), -voxelRadius - If(pno || ono || pnn || pnp || onp || onn, voxelRadius), 0f); // edge:pno - faces:poo,ono - corners:pnn,pnp - edges:pop,pon,onp,onn
            pos[v_npo] = new Vector3(-voxelRadius - If(npo || noo || npn || npp || nop || non, voxelRadius), voxelRadius + If(npo || opo || npn || npp || opp || opn, voxelRadius), 0f); // edge:npo - faces:noo,opo - corners:npn,npp - edges:nop,non,opp,opn
            pos[v_ppo] = new Vector3(voxelRadius + If(ppo || poo || ppn || ppp || pop || pon, voxelRadius), voxelRadius + If(ppo || opo || ppn || ppp || opp || opn, voxelRadius), 0f); // edge:ppo - faces:poo,opo - corners:ppn,ppp - edges:pop,pon,opp,opn

            // face centers
            pos[v_poo] = new Vector3(voxelRadius + If(ppp || ppo || ppn || pop || poo || pon || pnp || pno || pnn, voxelRadius), 0f, 0f);
            pos[v_noo] = new Vector3(-voxelRadius - If(npp || npo || npn || nop || noo || non || nnp || nno || nnn, voxelRadius), 0f, 0f);
            pos[v_opo] = new Vector3(0f, voxelRadius + If(ppp || opp || npp || ppo || opo || npo || ppn || opn || npn, voxelRadius), 0f);
            pos[v_ono] = new Vector3(0f, -voxelRadius - If(nnn || nno || nnp || onn || ono || onp || pnn || pno || pnp, voxelRadius), 0f);
            pos[v_oop] = new Vector3(0f, 0f, voxelRadius + If(ppp || pop || pnp || opp || oop || onp || npp || nop || nnp, voxelRadius));
            pos[v_oon] = new Vector3(0f, 0f, -voxelRadius - If(nnn || non || npn || onn || oon || opn || pnn || pon || ppn, voxelRadius));

            // Emit vertices (voxel-local + voxel index; scaled later by voxelSize)
            int baseIndex = vertList.Count;
            for (int i = 0; i < 26; i++)
                vertList.Add(new Vector3(voxelChunkPosition.x + pos[i].x, voxelChunkPosition.y + pos[i].y, voxelChunkPosition.z + pos[i].z));

            int Abs(int li) => baseIndex + li;

            void AddFacePizza(int center, int[] ring8, bool flip = false)
            {
                for (int k = 0; k < 8; k++)
                {
                    int a = Abs(center), b = Abs(ring8[k]), c = Abs(ring8[(k + 1) % 8]);
                    if (!flip) { indexList.Add(a); indexList.Add(b); indexList.Add(c); }
                    else { indexList.Add(a); indexList.Add(c); indexList.Add(b); }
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
}


