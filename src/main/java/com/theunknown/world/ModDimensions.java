package com.theunknown.world;

import com.theunknown.TheUnknown;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.world.level.Level;

public final class ModDimensions {
    public static final ResourceKey<Level> THE_EMPTY =
            ResourceKey.create(Registries.DIMENSION, new ResourceLocation(TheUnknown.MODID, "the_empty"));

    private ModDimensions() {}
}
