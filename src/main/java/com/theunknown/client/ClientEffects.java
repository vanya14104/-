package com.theunknown.client;

import com.theunknown.network.ClientEffectPacket;
import com.theunknown.registry.ModSounds;
import net.minecraft.client.Minecraft;
import net.minecraft.client.resources.sounds.SimpleSoundInstance;

/** Состояние клиентских эффектов: тишина, скример, страх, галлюцинация. */
public final class ClientEffects {
    public static int silenceTicks;
    public static int jumpscareTicks;
    public static int hallucinationTicks;
    public static float fear;

    private ClientEffects() {}

    public static void apply(byte type, int value) {
        Minecraft mc = Minecraft.getInstance();
        switch (type) {
            case ClientEffectPacket.SILENCE -> {
                silenceTicks = value;
                mc.getSoundManager().stop();
            }
            case ClientEffectPacket.JUMPSCARE -> {
                silenceTicks = 0;
                jumpscareTicks = value;
                mc.getSoundManager().play(SimpleSoundInstance.forUI(ModSounds.JUMPSCARE.get(), 1.0F, 1.0F));
            }
            case ClientEffectPacket.FEAR -> fear = value;
            case ClientEffectPacket.HALLUCINATION -> hallucinationTicks = value;
            default -> {}
        }
    }

    public static void tick() {
        if (silenceTicks > 0) silenceTicks--;
        if (jumpscareTicks > 0) jumpscareTicks--;
        if (hallucinationTicks > 0) hallucinationTicks--;
    }

    public static void reset() {
        silenceTicks = 0;
        jumpscareTicks = 0;
        hallucinationTicks = 0;
        fear = 0;
    }
}
