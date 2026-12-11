package com.theunknown.entity;

import com.theunknown.horror.FearManager;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

/** Стоит вдалеке и смотрит. Исчезает, если на него посмотреть или подойти. Очень редко — нападает. */
public class HerobrineEntity extends WatcherEntity {
    private int stareTicks;
    private int scareCountdown = -1;
    private double vanishDistance = 14.0D;

    public HerobrineEntity(EntityType<? extends Monster> type, Level level) {
        super(type, level);
    }

    /** Для силуэта в окне: он ближе обычного, поэтому не должен исчезать сразу. */
    public void setVanishDistance(double distance) {
        this.vanishDistance = distance;
    }

    @Override
    protected void behave(ServerPlayer p, double dist, boolean inView, boolean staredAt) {
        getNavigation().stop();
        if (scareCountdown > 0) {
            if (--scareCountdown == 0) vanish();
            return;
        }
        stareTicks = staredAt ? stareTicks + 1 : Math.max(0, stareTicks - 1);

        if (dist < vanishDistance || stareTicks > 14 || watchedTicks > 80) {
            FearManager.add(p, 6.0F);
            if (aggressive && dist > 3.0D) {
                // Мгновенно оказывается прямо перед лицом игрока.
                Vec3 look = p.getViewVector(1.0F).multiply(1.0D, 0.0D, 1.0D).normalize();
                Vec3 pos = p.position().add(look.scale(1.6D));
                teleportTo(pos.x, p.getY(), pos.z);
                lookAt(p, 360.0F, 360.0F);
                scare(p, 4.0F);
                scareCountdown = 12;
            } else {
                vanish();
            }
        }
    }
}
