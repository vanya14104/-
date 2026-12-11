package com.theunknown.world.gen;

import com.mojang.serialization.Codec;
import com.mojang.serialization.codecs.RecordCodecBuilder;
import net.minecraft.core.Holder;
import net.minecraft.world.level.biome.Biome;
import net.minecraft.world.level.biome.BiomeSource;
import net.minecraft.world.level.biome.Climate;

import java.util.stream.Stream;

/** Каждой зоне — свой биом (свой туман, небо и звуки). */
public class ZoneBiomeSource extends BiomeSource {
    public static final Codec<ZoneBiomeSource> CODEC = RecordCodecBuilder.create(i -> i.group(
            Biome.CODEC.fieldOf("fields").forGetter(s -> s.fields),
            Biome.CODEC.fieldOf("town").forGetter(s -> s.town),
            Biome.CODEC.fieldOf("halls").forGetter(s -> s.halls),
            Biome.CODEC.fieldOf("forest").forGetter(s -> s.forest),
            Biome.CODEC.fieldOf("below").forGetter(s -> s.below)
    ).apply(i, ZoneBiomeSource::new));

    private final Holder<Biome> fields, town, halls, forest, below;

    public ZoneBiomeSource(Holder<Biome> fields, Holder<Biome> town, Holder<Biome> halls,
                           Holder<Biome> forest, Holder<Biome> below) {
        this.fields = fields;
        this.town = town;
        this.halls = halls;
        this.forest = forest;
        this.below = below;
    }

    @Override
    protected Codec<? extends BiomeSource> codec() {
        return CODEC;
    }

    @Override
    protected Stream<Holder<Biome>> collectPossibleBiomes() {
        return Stream.of(fields, town, halls, forest, below);
    }

    @Override
    public Holder<Biome> getNoiseBiome(int qx, int qy, int qz, Climate.Sampler sampler) {
        return switch (Zone.at(qx << 2, qz << 2)) {
            case EMPTY_FIELDS -> fields;
            case DEAD_TOWN -> town;
            case YELLOW_HALLS -> halls;
            case FORGOTTEN_FOREST -> forest;
            case BELOW -> below;
        };
    }
}
