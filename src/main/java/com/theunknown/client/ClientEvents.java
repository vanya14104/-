package com.theunknown.client;

import com.mojang.blaze3d.shaders.FogShape;
import com.mojang.blaze3d.systems.RenderSystem;
import com.theunknown.TheUnknown;
import com.theunknown.registry.ModSounds;
import com.theunknown.world.ModDimensions;
import com.theunknown.world.gen.Zone;
import net.minecraft.client.Minecraft;
import net.minecraft.client.gui.GuiGraphics;
import net.minecraft.client.renderer.FogRenderer;
import net.minecraft.core.Holder;
import net.minecraft.resources.ResourceLocation;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.level.biome.Biome;
import net.minecraftforge.api.distmarker.Dist;
import net.minecraftforge.client.event.ClientPlayerNetworkEvent;
import net.minecraftforge.client.event.RenderGuiEvent;
import net.minecraftforge.client.event.ViewportEvent;
import net.minecraftforge.client.event.sound.PlaySoundEvent;
import net.minecraftforge.event.TickEvent;
import net.minecraftforge.eventbus.api.SubscribeEvent;
import net.minecraftforge.fml.common.Mod;

@Mod.EventBusSubscriber(modid = TheUnknown.MODID, bus = Mod.EventBusSubscriber.Bus.FORGE, value = Dist.CLIENT)
public final class ClientEvents {
    private static final ResourceLocation VIGNETTE = new ResourceLocation(TheUnknown.MODID, "textures/gui/vignette.png");
    private static final ResourceLocation FACE = new ResourceLocation(TheUnknown.MODID, "textures/gui/jumpscare.png");

    private ClientEvents() {}

    @SubscribeEvent
    public static void onClientTick(TickEvent.ClientTickEvent e) {
        if (e.phase == TickEvent.Phase.END) ClientEffects.tick();
    }

    @SubscribeEvent
    public static void onLogout(ClientPlayerNetworkEvent.LoggingOut e) {
        ClientEffects.reset();
    }

    // ---------------------------------------------------------------- туман

    @SubscribeEvent
    public static void onRenderFog(ViewportEvent.RenderFog e) {
        Minecraft mc = Minecraft.getInstance();
        if (mc.level == null || mc.level.dimension() != ModDimensions.THE_EMPTY) return;
        Holder<Biome> biome = mc.level.getBiome(e.getCamera().getBlockPosition());
        float base;
        if (biome.is(Zone.FORGOTTEN_FOREST.biome)) base = 22.0F;
        else if (biome.is(Zone.BELOW.biome)) base = 26.0F;
        else if (biome.is(Zone.YELLOW_HALLS.biome)) base = 40.0F;
        else if (biome.is(Zone.DEAD_TOWN.biome)) base = 44.0F;
        else base = 56.0F;
        float far = Math.min(e.getFarPlaneDistance(), base * (1.0F - ClientEffects.fear / 250.0F));
        e.setNearPlaneDistance(e.getMode() == FogRenderer.FogMode.FOG_SKY ? 0.0F : far * 0.05F);
        e.setFarPlaneDistance(far);
        e.setFogShape(FogShape.SPHERE);
        e.setCanceled(true);
    }

    // ---------------------------------------------------------------- тишина

    @SubscribeEvent
    public static void onPlaySound(PlaySoundEvent e) {
        if (ClientEffects.silenceTicks <= 0 || e.getSound() == null) return;
        if (e.getSound().getSource() == SoundSource.MASTER) return; // звуки интерфейса
        if (e.getSound().getLocation().equals(ModSounds.JUMPSCARE.getId())) return;
        e.setSound(null);
    }

    // ---------------------------------------------------------------- экран

    @SubscribeEvent
    public static void onRenderGui(RenderGuiEvent.Post e) {
        GuiGraphics g = e.getGuiGraphics();
        int w = g.guiWidth();
        int h = g.guiHeight();

        float alpha = ClientEffects.fear / 100.0F * 0.75F;
        if (ClientEffects.hallucinationTicks > 0) {
            float t = ClientEffects.hallucinationTicks + e.getPartialTick();
            alpha += 0.35F + 0.25F * (float) Math.sin(t * 0.3F);
        }
        if (alpha > 0.02F) {
            RenderSystem.enableBlend();
            RenderSystem.defaultBlendFunc();
            g.setColor(1.0F, 1.0F, 1.0F, Math.min(alpha, 1.0F));
            g.blit(VIGNETTE, 0, 0, 0.0F, 0.0F, w, h, w, h);
            g.setColor(1.0F, 1.0F, 1.0F, 1.0F);
            RenderSystem.disableBlend();
        }

        if (ClientEffects.jumpscareTicks > 0) {
            Minecraft mc = Minecraft.getInstance();
            int size = (int) (h * 1.1F);
            int jx = mc.level != null ? mc.level.random.nextInt(9) - 4 : 0;
            int jy = mc.level != null ? mc.level.random.nextInt(9) - 4 : 0;
            g.fill(0, 0, w, h, 0xFF000000);
            g.blit(FACE, (w - size) / 2 + jx, (h - size) / 2 + jy, 0.0F, 0.0F, size, size, size, size);
        }
    }
}
