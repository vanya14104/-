package com.theunknown.registry;

import com.mojang.serialization.Codec;
import com.theunknown.TheUnknown;
import com.theunknown.world.gen.ZoneBiomeSource;
import com.theunknown.world.gen.ZoneChunkGenerator;
import net.minecraft.core.registries.Registries;
import net.minecraft.world.level.biome.BiomeSource;
import net.minecraft.world.level.chunk.ChunkGenerator;
import net.minecraftforge.registries.DeferredRegister;

public final class ModWorldgen {
    public static final DeferredRegister<Codec<? extends ChunkGenerator>> CHUNK_GENERATORS =
            DeferredRegister.create(Registries.CHUNK_GENERATOR, TheUnknown.MODID);
    public static final DeferredRegister<Codec<? extends BiomeSource>> BIOME_SOURCES =
            DeferredRegister.create(Registries.BIOME_SOURCE, TheUnknown.MODID);

    static {
        CHUNK_GENERATORS.register("zones", () -> ZoneChunkGenerator.CODEC);
        BIOME_SOURCES.register("zones", () -> ZoneBiomeSource.CODEC);
    }

    private ModWorldgen() {}
}
