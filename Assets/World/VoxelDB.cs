using UnityEngine;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public enum VoxelId : byte
{
    Air = 0,
    Stone = 1,
    Grass = 2,
    Dirt = 3,
    Glass = 4,
    Water = 5,
}

public readonly struct VoxelInfo
{
    public readonly bool Transparent;
    public readonly bool Collidable;

    public VoxelInfo(bool transparent, bool collidable)
    {
        Transparent = transparent;
        Collidable = collidable;
    }
}

public static class VoxelDB
{
    private static readonly VoxelInfo[] infos = new VoxelInfo[256];

    static VoxelDB()
    {
        // Initialize built-in voxel types
        infos[(byte)VoxelId.Air] = new VoxelInfo(transparent: true, collidable: false);
        infos[(byte)VoxelId.Stone] = new VoxelInfo(transparent: false, collidable: true);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref readonly VoxelInfo Get(byte id) => ref infos[id];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsTransparent(byte id) => infos[id].Transparent;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsCollidable(byte id) => infos[id].Collidable;
}

