package com.theunknown.entity;

import com.theunknown.horror.FearManager;
import com.theunknown.horror.SoundUtil;
import com.theunknown.registry.ModSounds;
import net.minecraft.core.BlockPos;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.util.Mth;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

/**
 * Высокая безликая фигура. Пока на неё не смотрят — рывками приближается.
 * Исчезает под взглядом. Если обернуться, когда она уже рядом, — скример.
 */
public class UnknownEntity extends WatcherEntity {
    /** Шанс скримера, когда игрок оборачивается и фигура рядом. Иначе она просто исчезает. */
    private static final float SCARE_CHANCE = 0.35F;

    private int stepCooldown = 40;
    private boolean harmless;

    public UnknownEntity(EntityType<? extends Monster> type, Level level) {
        super(type, level);
    }

    /** Галлюцинация: никогда не пугает скримером и не наносит урон. */
    public void setHarmless() {
        this.harmless = true;
        this.aggressive = false;
    }

    @Override
    protected void behave(ServerPlayer p, double dist, boolean inView, boolean staredAt) {
        getNavigation().stop();
        if (inView) {
            if (dist < 7.0D) {
                if (!harmless && (aggressive || random.nextFloat() < SCARE_CHANCE)) {
                    scare(p, aggressive ? 8.0F : 0.0F);
                } else {
                    SoundUtil.playNear(p, ModSounds.BREATH.get(), 0.9F, 0.6F);
                    FearManager.add(p, 10.0F);
                }
                vanish();
            } else if (watchedTicks > 40) {
                vanish();
            }
            return;
        }
        if (--stepCooldown > 0) return;
        stepCooldown = 30 + random.nextInt(50);
        double step = Math.min(dist - 3.5D, 5 + random.nextInt(6));
        if (step < 1.0D) return;
        Vec3 dir = p.position().subtract(position()).multiply(1.0D, 0.0D, 1.0D).normalize();
        Vec3 t = position().add(dir.scale(step));
        BlockPos s = findStandable(level(), Mth.floor(t.x), Mth.floor(t.z), p.getBlockY(), 4);
        if (s != null) {
            teleportTo(s.getX() + 0.5D, s.getY(), s.getZ() + 0.5D);
            if (random.nextFloat() < 0.3F) SoundUtil.playAt(p, ModSounds.BREATH.get(), getX(), getY() + 2.5D, getZ(), 0.6F, 0.6F);
        }
    }
}
