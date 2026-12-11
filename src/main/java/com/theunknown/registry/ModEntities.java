package com.theunknown.registry;

import com.theunknown.TheUnknown;
import com.theunknown.entity.HeadlessSteveEntity;
import com.theunknown.entity.HerobrineEntity;
import com.theunknown.entity.UnknownEntity;
import com.theunknown.entity.WatcherEntity;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.MobCategory;
import net.minecraftforge.event.entity.EntityAttributeCreationEvent;
import net.minecraftforge.eventbus.api.SubscribeEvent;
import net.minecraftforge.fml.common.Mod;
import net.minecraftforge.registries.DeferredRegister;
import net.minecraftforge.registries.ForgeRegistries;
import net.minecraftforge.registries.RegistryObject;

@Mod.EventBusSubscriber(modid = TheUnknown.MODID, bus = Mod.EventBusSubscriber.Bus.MOD)
public final class ModEntities {
    public static final DeferredRegister<EntityType<?>> ENTITIES =
            DeferredRegister.create(ForgeRegistries.ENTITY_TYPES, TheUnknown.MODID);

    public static final RegistryObject<EntityType<HerobrineEntity>> HEROBRINE = ENTITIES.register("herobrine",
            () -> EntityType.Builder.of(HerobrineEntity::new, MobCategory.MONSTER)
                    .sized(0.6F, 1.8F).fireImmune().clientTrackingRange(12).build("herobrine"));

    public static final RegistryObject<EntityType<HeadlessSteveEntity>> HEADLESS_STEVE = ENTITIES.register("headless_steve",
            () -> EntityType.Builder.of(HeadlessSteveEntity::new, MobCategory.MONSTER)
                    .sized(0.6F, 1.5F).fireImmune().clientTrackingRange(12).build("headless_steve"));

    public static final RegistryObject<EntityType<UnknownEntity>> THE_UNKNOWN = ENTITIES.register("the_unknown",
            () -> EntityType.Builder.of(UnknownEntity::new, MobCategory.MONSTER)
                    .sized(0.6F, 3.2F).fireImmune().clientTrackingRange(12).build("the_unknown"));

    @SubscribeEvent
    public static void onAttributes(EntityAttributeCreationEvent e) {
        e.put(HEROBRINE.get(), WatcherEntity.createAttributes().build());
        e.put(HEADLESS_STEVE.get(), WatcherEntity.createAttributes().build());
        e.put(THE_UNKNOWN.get(), WatcherEntity.createAttributes().build());
    }

    private ModEntities() {}
}
