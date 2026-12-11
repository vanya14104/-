package com.theunknown.horror;

import com.theunknown.TUData;
import com.theunknown.TUConfig;
import com.theunknown.entity.WatcherEntity;
import com.theunknown.network.ClientEffectPacket;
import com.theunknown.network.TUNetwork;
import com.theunknown.registry.ModSounds;
import com.theunknown.world.EmptyManager;
import net.minecraft.nbt.CompoundTag;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.util.Mth;

/**
 * Скрытый уровень страха 0..100. Растёт в темноте, в THE EMPTY, рядом с существами и от событий,
 * медленно падает при свете и рядом с другими игроками. Влияет на частоту событий и существ,
 * на туман, затемнение краёв экрана и сердцебиение.
 */
public final class FearManager {
    private static final String KEY = "tu_fear";
    private static final String KEY_SENT = "tu_fear_sent";

    private FearManager() {}

    public static float get(ServerPlayer p) {
        return TUData.of(p).getFloat(KEY);
    }

    public static void set(ServerPlayer p, float value) {
        TUData.of(p).putFloat(KEY, Mth.clamp(value, 0.0F, 100.0F));
    }

    public static void add(ServerPlayer p, float delta) {
        if (!TUConfig.FEAR_ENABLED.get()) return;
        set(p, get(p) + delta);
    }

    /** Раз в секунду. */
    public static void tickPlayer(ServerPlayer p) {
        if (!TUConfig.FEAR_ENABLED.get()) return;
        boolean empty = EmptyManager.isInEmpty(p);
        float d = -0.06F;
        if (empty) d += 0.12F;
        if (p.level().getMaxLocalRawBrightness(p.blockPosition()) < 5) d += 0.06F;
        if (!empty && p.level().isNight()) d += 0.02F;
        if (!p.level().getEntitiesOfClass(WatcherEntity.class, p.getBoundingBox().inflate(48.0D)).isEmpty()) d += 0.25F;
        for (var other : p.level().players()) {
            if (other != p && other.distanceToSqr(p) < 256.0D) {
                d -= 0.1F;
                break;
            }
        }
        add(p, d);

        float fear = get(p);
        if (fear > 65.0F && p.getRandom().nextFloat() < (fear - 60.0F) / 80.0F) {
            SoundUtil.playAt(p, ModSounds.HEARTBEAT.get(), p.getX(), p.getEyeY(), p.getZ(),
                    0.35F + (fear - 65.0F) / 70.0F, 1.0F);
        }
        sync(p, false);
    }

    public static void sync(ServerPlayer p, boolean force) {
        CompoundTag d = TUData.of(p);
        float fear = get(p);
        if (force || Math.abs(d.getFloat(KEY_SENT) - fear) >= 1.0F) {
            d.putFloat(KEY_SENT, fear);
            TUNetwork.send(p, ClientEffectPacket.FEAR, Math.round(fear));
        }
    }
}
