package com.theunknown.client;

import com.theunknown.TheUnknown;
import com.theunknown.client.render.HeadlessSteveRenderer;
import com.theunknown.client.render.HerobrineRenderer;
import com.theunknown.client.render.UnknownRenderer;
import com.theunknown.registry.ModEntities;
import net.minecraftforge.api.distmarker.Dist;
import net.minecraftforge.client.event.EntityRenderersEvent;
import net.minecraftforge.eventbus.api.SubscribeEvent;
import net.minecraftforge.fml.common.Mod;

@Mod.EventBusSubscriber(modid = TheUnknown.MODID, bus = Mod.EventBusSubscriber.Bus.MOD, value = Dist.CLIENT)
public final class ClientModEvents {
    private ClientModEvents() {}

    @SubscribeEvent
    public static void onRegisterRenderers(EntityRenderersEvent.RegisterRenderers e) {
        e.registerEntityRenderer(ModEntities.HEROBRINE.get(), HerobrineRenderer::new);
        e.registerEntityRenderer(ModEntities.HEADLESS_STEVE.get(), HeadlessSteveRenderer::new);
        e.registerEntityRenderer(ModEntities.THE_UNKNOWN.get(), UnknownRenderer::new);
    }
}
