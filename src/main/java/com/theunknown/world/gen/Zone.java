package com.theunknown.world.gen;

import com.theunknown.TheUnknown;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.world.level.biome.Biome;

public enum Zone {
    EMPTY_FIELDS("empty_fields"),
    DEAD_TOWN("dead_town"),
    YELLOW_HALLS("yellow_halls"),
    FORGOTTEN_FOREST("forgotten_forest"),
    BELOW("below");

    public final ResourceKey<Biome> biome;

    Zone(String id) {
        this.biome = ResourceKey.create(Registries.BIOME, new ResourceLocation(TheUnknown.MODID, id));
    }

    /** Размер одной зоны в блоках. */
    public static final int CELL = 176;

    /** Детерминированная раскладка зон по миру (одинаковая на сервере и для биомов). */
    public static Zone at(int x, int z) {
        // Слегка искривлённые границы — чтобы зоны не выглядели как шахматная доска.
        int wx = x + (int) (Math.sin(z * 0.013) * 18.0);
        int wz = z + (int) (Math.cos(x * 0.011) * 18.0);
        int cx = Math.floorDiv(wx, CELL);
        int cz = Math.floorDiv(wz, CELL);
        int r = (int) Math.floorMod(hash(cx, cz, 0x7E11L), 100L);
        if (r < 28) return EMPTY_FIELDS;
        if (r < 47) return DEAD_TOWN;
        if (r < 66) return YELLOW_HALLS;
        if (r < 84) return FORGOTTEN_FOREST;
        return BELOW;
    }

    public static long hash(int x, int z, long salt) {
        long h = salt * 0x9E3779B97F4A7C15L;
        h ^= x * 0xC2B2AE3D27D4EB4FL;
        h = Long.rotateLeft(h, 31) * 0x165667B19E3779F9L;
        h ^= z * 0x27D4EB2F165667C5L;
        h ^= h >>> 29;
        h *= 0xBF58476D1CE4E5B9L;
        h ^= h >>> 32;
        return h & Long.MAX_VALUE;
    }

    /** Число 0..99 для блока/ячейки. */
    public static int roll(int x, int z, long salt) {
        return (int) (hash(x, z, salt) % 100L);
    }
}
