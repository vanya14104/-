package com.theunknown.entity;

import com.theunknown.horror.FearManager;
import com.theunknown.horror.SoundUtil;
import com.theunknown.registry.ModSounds;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.level.Level;

/** Двигается только тогда, когда на него не смотрят. */
public class HeadlessSteveEntity extends WatcherEntity {

    public HeadlessSteveEntity(EntityType<? extends Monster> type, Level level) {
        super(type, level);
    }

    @Override
    protected void behave(ServerPlayer p, double dist, boolean inView, boolean staredAt) {
        if (inView) {
            getNavigation().stop();
            setDeltaMovement(0.0D, getDeltaMovement().y, 0.0D);
            if (watchedTicks > 140) vanish();
            return;
        }
        if (dist < 1.9D) {
            if (aggressive) {
                doHurtTarget(p);
                scare(p, 0.0F);
            } else {
                SoundUtil.playNear(p, ModSounds.BREATH.get(), 0.9F, 0.8F);
                FearManager.add(p, 12.0F);
            }
            vanish();
            return;
        }
        if (tickCount % 10 == 0) {
            getNavigation().moveTo(p, 1.2D);
        }
    }
}
