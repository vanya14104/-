package com.theunknown;

import com.mojang.logging.LogUtils;
import com.theunknown.network.TUNetwork;
import com.theunknown.registry.ModEntities;
import com.theunknown.registry.ModItems;
import com.theunknown.registry.ModSounds;
import com.theunknown.registry.ModWorldgen;
import net.minecraftforge.eventbus.api.IEventBus;
import net.minecraftforge.fml.ModLoadingContext;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.fml.config.ModConfig;
import net.minecraftforge.fml.javafmlmod.FMLJavaModLoadingContext;
import org.slf4j.Logger;

@Mod(TheUnknown.MODID)
public class TheUnknown {
    public static final String MODID = "the_unknown";
    public static final Logger LOGGER = LogUtils.getLogger();

    public TheUnknown() {
        IEventBus modBus = FMLJavaModLoadingContext.get().getModEventBus();

        ModSounds.SOUNDS.register(modBus);
        ModEntities.ENTITIES.register(modBus);
        ModItems.ITEMS.register(modBus);
        ModWorldgen.CHUNK_GENERATORS.register(modBus);
        ModWorldgen.BIOME_SOURCES.register(modBus);

        TUNetwork.register();
        ModLoadingContext.get().registerConfig(ModConfig.Type.COMMON, TUConfig.SPEC);
        LOGGER.info("The Unknown: something is watching.");
    }
}
