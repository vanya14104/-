package com.theunknown.horror;

import net.minecraft.core.Holder;
import net.minecraft.core.registries.BuiltInRegistries;
import net.minecraft.network.protocol.game.ClientboundSoundPacket;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvent;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.phys.Vec3;

/** Звуки, которые слышит только один игрок. */
public final class SoundUtil {
    private SoundUtil() {}

    public static void playAt(ServerPlayer p, Holder<SoundEvent> sound, double x, double y, double z, float volume, float pitch) {
        p.connection.send(new ClientboundSoundPacket(sound, SoundSource.AMBIENT, x, y, z, volume, pitch, p.getRandom().nextLong()));
    }

    public static void playAt(ServerPlayer p, SoundEvent sound, double x, double y, double z, float volume, float pitch) {
        playAt(p, BuiltInRegistries.SOUND_EVENT.wrapAsHolder(sound), x, y, z, volume, pitch);
    }

    /** Прямо за спиной игрока. */
    public static void playNear(ServerPlayer p, SoundEvent sound, float volume, float pitch) {
        Vec3 back = behind(p, 1.2D);
        playAt(p, sound, back.x, p.getEyeY(), back.z, volume, pitch);
    }

    /** Точка позади игрока на расстоянии dist. */
    public static Vec3 behind(ServerPlayer p, double dist) {
        Vec3 look = p.getViewVector(1.0F).multiply(1.0D, 0.0D, 1.0D);
        if (look.lengthSqr() < 1.0E-4D) look = new Vec3(0.0D, 0.0D, 1.0D);
        return p.position().subtract(look.normalize().scale(dist));
    }
}
