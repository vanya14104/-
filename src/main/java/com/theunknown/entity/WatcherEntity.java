package com.theunknown.entity;

import com.theunknown.TUConfig;
import com.theunknown.horror.FearManager;
import com.theunknown.network.ClientEffectPacket;
import com.theunknown.network.TUNetwork;
import com.theunknown.registry.ModSounds;
import net.minecraft.core.BlockPos;
import net.minecraft.core.Direction;
import net.minecraft.core.particles.ParticleTypes;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvent;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.damagesource.DamageSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.Entity;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.ai.attributes.AttributeSupplier;
import net.minecraft.world.entity.ai.attributes.Attributes;
import net.minecraft.world.entity.monster.Monster;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;
import net.minecraft.world.phys.Vec3;

import javax.annotation.Nullable;
import java.util.UUID;

/**
 * Общая логика всех существ: выбирают игрока, следят за ним, знают, смотрит ли он на них,
 * исчезают, если их ударить, и не сохраняются в мире.
 */
public abstract class WatcherEntity extends Monster {
    protected int lifetime = 20 * 90;
    protected int watchedTicks;
    protected boolean aggressive;
    @Nullable
    protected UUID stalkedId;

    protected WatcherEntity(EntityType<? extends Monster> type, Level level) {
        super(type, level);
        this.xpReward = 0;
    }

    public static AttributeSupplier.Builder createAttributes() {
        return Monster.createMonsterAttributes()
                .add(Attributes.MAX_HEALTH, 200.0D)
                .add(Attributes.MOVEMENT_SPEED, 0.28D)
                .add(Attributes.ATTACK_DAMAGE, 6.0D)
                .add(Attributes.FOLLOW_RANGE, 128.0D)
                .add(Attributes.KNOCKBACK_RESISTANCE, 1.0D);
    }

    public void configure(ServerPlayer target, boolean aggressive, int lifetimeTicks) {
        this.stalkedId = target.getUUID();
        this.aggressive = aggressive;
        this.lifetime = lifetimeTicks;
    }

    @Override
    protected void registerGoals() {
        // Никаких обычных целей ИИ: поведение задаётся вручную в behave().
    }

    @Override
    protected void customServerAiStep() {
        super.customServerAiStep();
        if (--lifetime <= 0) {
            vanish();
            return;
        }
        ServerPlayer p = stalked();
        if (p == null) {
            Player near = level().getNearestPlayer(this, 96.0D);
            if (near instanceof ServerPlayer sp && !sp.isSpectator()) {
                stalkedId = sp.getUUID();
                p = sp;
            } else {
                vanish();
                return;
            }
        }

        lookAt(p, 360.0F, 360.0F);
        setYHeadRot(getYRot());
        yBodyRot = getYRot();

        double dist = distanceTo(p);
        boolean inView = isInView(p, this, 0.55D);
        boolean staredAt = isInView(p, this, Math.max(0.96D, 1.0D - 0.08D / Math.max(dist, 0.1D)));
        if (inView) {
            watchedTicks++;
            FearManager.add(p, 0.08F);
        } else {
            watchedTicks = 0;
        }
        behave(p, dist, inView, staredAt);
    }

    protected abstract void behave(ServerPlayer p, double dist, boolean inView, boolean staredAt);

    @Nullable
    protected ServerPlayer stalked() {
        if (stalkedId == null) return null;
        Player p = level().getPlayerByUUID(stalkedId);
        if (p instanceof ServerPlayer sp && sp.isAlive() && !sp.isSpectator() && sp.level() == level()) return sp;
        return null;
    }

    /** Скример: чёрный экран с лицом, звук, темнота. */
    protected void scare(ServerPlayer p, float damage) {
        if (TUConfig.JUMPSCARES.get()) {
            TUNetwork.send(p, ClientEffectPacket.JUMPSCARE, 16);
        }
        p.addEffect(new MobEffectInstance(MobEffects.DARKNESS, 100, 0, false, false));
        if (damage > 0) p.hurt(damageSources().mobAttack(this), damage);
        FearManager.add(p, 25.0F);
    }

    public void vanish() {
        if (level() instanceof ServerLevel sl) {
            sl.sendParticles(ParticleTypes.LARGE_SMOKE, getX(), getY() + getBbHeight() * 0.5D, getZ(),
                    18, 0.25D, getBbHeight() / 3.0D, 0.25D, 0.01D);
            sl.playSound(null, getX(), getY(), getZ(), ModSounds.VANISH.get(), SoundSource.HOSTILE,
                    0.5F, 0.8F + random.nextFloat() * 0.3F);
        }
        discard();
    }

    // ---------------------------------------------------------------- утилиты

    /** Смотрит ли игрок в сторону сущности (threshold — косинус угла) и видит ли её. */
    public static boolean isInView(Player p, Entity e, double threshold) {
        Vec3 look = p.getViewVector(1.0F).normalize();
        Vec3 to = new Vec3(e.getX() - p.getX(), e.getY(0.8D) - p.getEyeY(), e.getZ() - p.getZ());
        if (to.lengthSqr() < 1.0E-4D) return true;
        return look.dot(to.normalize()) > threshold && p.hasLineOfSight(e);
    }

    /** Ищет место, где сущность высотой height сможет стоять, около высоты aroundY. */
    @Nullable
    public static BlockPos findStandable(Level level, int x, int z, int aroundY, int height) {
        BlockPos probe = new BlockPos(x, aroundY, z);
        if (!level.hasChunkAt(probe)) return null;
        for (int dy = 4; dy >= -8; dy--) {
            BlockPos pos = new BlockPos(x, aroundY + dy, z);
            BlockPos below = pos.below();
            if (!level.getBlockState(below).isFaceSturdy(level, below, Direction.UP)) continue;
            if (!level.getFluidState(pos).isEmpty()) continue;
            boolean free = true;
            for (int h = 0; h < height; h++) {
                BlockPos check = pos.above(h);
                if (!level.getBlockState(check).getCollisionShape(level, check).isEmpty()) {
                    free = false;
                    break;
                }
            }
            if (free) return pos;
        }
        return null;
    }

    // ---------------------------------------------------------------- поведение сущности

    @Override
    public boolean hurt(DamageSource source, float amount) {
        boolean result = super.hurt(source, amount);
        if (!level().isClientSide && source.getEntity() instanceof Player) {
            vanish();
        }
        return result;
    }

    @Override
    public boolean shouldDespawnInPeaceful() {
        return false;
    }

    @Override
    public boolean removeWhenFarAway(double distanceToClosestPlayer) {
        return true;
    }

    @Override
    public boolean shouldBeSaved() {
        return false;
    }

    @Override
    public boolean isInWall() {
        return false;
    }

    @Override
    public boolean causeFallDamage(float distance, float multiplier, DamageSource source) {
        return false;
    }

    @Override
    public boolean isPushable() {
        return false;
    }

    @Override
    public boolean shouldRenderAtSqrDistance(double distance) {
        return distance < 200.0D * 200.0D;
    }

    @Nullable
    @Override
    protected SoundEvent getHurtSound(DamageSource source) {
        return null;
    }

    @Nullable
    @Override
    protected SoundEvent getDeathSound() {
        return null;
    }
}
