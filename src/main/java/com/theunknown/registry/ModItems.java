package com.theunknown.registry;

import com.theunknown.TheUnknown;
import net.minecraft.world.item.CreativeModeTabs;
import net.minecraft.world.item.Item;
import net.minecraftforge.common.ForgeSpawnEggItem;
import net.minecraftforge.event.BuildCreativeModeTabContentsEvent;
import net.minecraftforge.eventbus.api.SubscribeEvent;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.registries.DeferredRegister;
import net.minecraftforge.registries.ForgeRegistries;
import net.minecraftforge.registries.RegistryObject;

@Mod.EventBusSubscriber(modid = TheUnknown.MODID, bus = Mod.EventBusSubscriber.Bus.MOD)
public final class ModItems {
    public static final DeferredRegister<Item> ITEMS = DeferredRegister.create(ForgeRegistries.ITEMS, TheUnknown.MODID);

    public static final RegistryObject<Item> HEROBRINE_EGG = ITEMS.register("herobrine_spawn_egg",
            () -> new ForgeSpawnEggItem(ModEntities.HEROBRINE, 0x00AFAF, 0xFFFFFF, new Item.Properties()));
    public static final RegistryObject<Item> HEADLESS_EGG = ITEMS.register("headless_steve_spawn_egg",
            () -> new ForgeSpawnEggItem(ModEntities.HEADLESS_STEVE, 0x00AFAF, 0x3A2A1A, new Item.Properties()));
    public static final RegistryObject<Item> UNKNOWN_EGG = ITEMS.register("the_unknown_spawn_egg",
            () -> new ForgeSpawnEggItem(ModEntities.THE_UNKNOWN, 0x0A0A0A, 0x2A2A2A, new Item.Properties()));

    @SubscribeEvent
    public static void onCreativeTab(BuildCreativeModeTabContentsEvent e) {
        if (e.getTabKey() == CreativeModeTabs.SPAWN_EGGS) {
            e.accept(HEROBRINE_EGG);
            e.accept(HEADLESS_EGG);
            e.accept(UNKNOWN_EGG);
        }
    }

    private ModItems() {}
}
